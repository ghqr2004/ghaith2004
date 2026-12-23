using System.Security.Cryptography;
using CyberPortal.Application.Auth;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CyberPortal.Infrastructure.Security;

public sealed class AuthService(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IEmailSender emailSender,
    ICurrentUserService currentUser,
    IAuditLogger auditLogger,
    IOptions<AuthOptions> authOptions) : IAuthService
{
    private static readonly HashSet<string> ReservedUsernames = new(StringComparer.OrdinalIgnoreCase)
    {
        "@owner", "@admin", "@superadmin", "@system", "@root", "@moderator", "@support"
    };

    private readonly AuthOptions _auth = authOptions.Value;

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (!emailSender.IsConfigured && !_auth.DemoOtpEnabled)
        {
            throw new BadRequestException(
                "Email verification service is not configured yet on the server. Please configure Brevo, Resend, or SMTP email settings.",
                "خدمة إرسال رمز التحقق عبر البريد الإلكتروني غير مُعدّة على الخادم بعد. يرجى إضافة إعدادات البريد (Brevo أو Resend أو SMTP).");
        }

        var username = NormalizeUsername(request.Username);
        var email = request.Email.Trim().ToLowerInvariant();

        if (ReservedUsernames.Contains(username))
        {
            throw new ConflictAppException(
                "This @username is reserved.",
                "اسم المستخدم @username محجوز ولا يمكن تسجيله.");
        }

        var exists = await db.Users.AnyAsync(
            u => u.Username == username || u.Email == email, ct);
        if (exists)
        {
            throw new ConflictAppException(
                "An account with this email or @username already exists.",
                "يوجد حساب مسجل مسبقاً بهذا البريد الإلكتروني أو @username.");
        }

        // Verify Student role exists before sending email, WITHOUT inserting the user yet.
        var roleExists = await db.Roles.AnyAsync(r => r.Name == RoleNames.Student, ct);
        if (!roleExists)
        {
            throw new InvalidOperationException("Default Student role is missing. Run database seed first.");
        }

        var fullName = request.FullName.Trim();
        var major = string.IsNullOrWhiteSpace(request.Major) ? null : request.Major.Trim();
        var lang = request.PreferredLang == "ar" ? "ar" : "en";
        var rawOtp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        var emailSent = await emailSender.SendOtpEmailAsync(
            email, fullName, rawOtp, "verify_email", lang, ct);

        if (!emailSent && !_auth.DemoOtpEnabled)
        {
            throw new BadRequestException(
                "Could not send verification email right now. Please check your email address or try again later.",
                "تعذّر إرسال رمز التحقق إلى بريدك الإلكتروني حالياً. يرجى التأكد من صحة البريد أو المحاولة لاحقاً.");
        }

        var pendingData = new PendingRegistrationData(
            FullName: fullName,
            Username: username,
            Email: email,
            PasswordHash: passwordHasher.Hash(request.Password),
            Major: major,
            PreferredLang: lang,
            OtpHash: tokenService.HashSecret(rawOtp));

        var pendingToken = tokenService.GeneratePendingRegistrationToken(pendingData, _auth.OtpExpiryMinutes);

        // User is NOT saved in the database until they verify the 6-digit email code!
        return new RegisterResponse(
            UserId: null,
            Username: username,
            Email: email,
            RequiresEmailVerification: true,
            DemoOtpCode: !emailSent && _auth.DemoOtpEnabled ? rawOtp : null,
            EmailSent: emailSent,
            RegistrationToken: pendingToken.Token,
            ExpiresAt: pendingToken.ExpiresAt);
    }

    public async Task<AuthResponse> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default)
    {
        // Primary flow: create the account in PostgreSQL ONLY after the email OTP is verified.
        if (!string.IsNullOrWhiteSpace(request.RegistrationToken))
        {
            var pending = tokenService.ValidatePendingRegistrationToken(request.RegistrationToken)
                ?? throw new BadRequestException(
                    "Verification session expired or invalid. Please register again.",
                    "انتهت صلاحية جلسة التحقق أو أنها غير صالحة. يرجى إعادة إدخال بيانات التسجيل.");

            var providedPendingHash = tokenService.HashSecret(request.OtpCode.Trim());
            if (!tokenService.FixedTimeEquals(providedPendingHash, pending.OtpHash))
            {
                throw new BadRequestException(
                    "Invalid confirmation code.",
                    "رمز التأكيد غير صحيح.");
            }

            var alreadyExists = await db.Users.AnyAsync(
                u => u.Username == pending.Username || u.Email == pending.Email, ct);
            if (alreadyExists)
            {
                throw new ConflictAppException(
                    "An account with this email or @username already exists.",
                    "يوجد حساب مسجل مسبقاً بهذا البريد الإلكتروني أو @username.");
            }

            var studentRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.Student, ct)
                ?? throw new InvalidOperationException("Default Student role is missing. Run database seed first.");

            var now = DateTimeOffset.UtcNow;
            var newUser = new User
            {
                FullName = pending.FullName,
                Username = pending.Username,
                Email = pending.Email,
                PasswordHash = pending.PasswordHash,
                Major = pending.Major,
                PreferredLang = pending.PreferredLang,
                IsEmailVerified = true,
                IsActive = true,
                LastLoginAt = now
            };
            newUser.UserRoles.Add(new UserRole { RoleId = studentRole.Id });
            db.Users.Add(newUser);
            await db.SaveChangesAsync(ct);

            await auditLogger.LogAsync(
                "AUTH_REGISTER_VERIFIED", "User", newUser.Id.ToString(),
                actorUserId: newUser.Id,
                metadata: new { username = newUser.Username },
                cancellationToken: ct);

            var hydratedUser = await db.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
                .FirstAsync(u => u.Id == newUser.Id, ct);

            return await IssueTokenPairAsync(hydratedUser, ct);
        }

        // Legacy fallback for any previously created unverified user already stored in DB.
        var user = await FindUserWithRolesAsync(request.Identifier, ct)
            ?? throw new NotFoundAppException(
                "Account not found.",
                "الحساب غير موجود.");

        if (user.IsEmailVerified)
        {
            return await IssueTokenPairAsync(user, ct);
        }

        var otp = await db.OtpCodes
            .Where(o => o.UserId == user.Id && o.Purpose == OtpPurpose.VerifyEmail && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (otp is null || otp.IsExpired)
        {
            throw new BadRequestException(
                "Verification code is missing or expired. Please request a new code.",
                "رمز التأكيد غير صالح أو منتهي الصلاحية. يرجى طلب رمز جديد.");
        }

        if (otp.Attempts >= _auth.MaxOtpAttempts)
        {
            throw new BadRequestException(
                "Maximum verification attempts exceeded. Please request a new code.",
                "تم تجاوز الحد الأقصى لمحاولات التحقق. يرجى طلب رمز جديد.");
        }

        var providedHash = tokenService.HashSecret(request.OtpCode.Trim());
        if (!tokenService.FixedTimeEquals(providedHash, otp.CodeHash))
        {
            otp.Attempts++;
            await db.SaveChangesAsync(ct);
            throw new BadRequestException(
                "Invalid confirmation code.",
                "رمز التأكيد غير صحيح.");
        }

        otp.ConsumedAt = DateTimeOffset.UtcNow;
        user.IsEmailVerified = true;
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync(
            "AUTH_OTP_VERIFIED", "User", user.Id.ToString(),
            actorUserId: user.Id,
            cancellationToken: ct);

        return await IssueTokenPairAsync(user, ct);
    }

    public async Task<ResendOtpResult> ResendOtpAsync(ResendOtpRequest request, CancellationToken ct = default)
    {
        if (!emailSender.IsConfigured && !_auth.DemoOtpEnabled)
        {
            throw new BadRequestException(
                "Email verification service is not configured yet on the server.",
                "خدمة إرسال رمز التحقق عبر البريد الإلكتروني غير مُعدّة على الخادم بعد.");
        }

        // Primary stateless flow: reissue a fresh OTP + signed pending registration token without touching DB.
        if (!string.IsNullOrWhiteSpace(request.RegistrationToken))
        {
            var pending = tokenService.ValidatePendingRegistrationToken(request.RegistrationToken)
                ?? throw new BadRequestException(
                    "Verification session expired or invalid. Please register again.",
                    "انتهت صلاحية جلسة التحقق أو أنها غير صالحة. يرجى إعادة إدخال بيانات التسجيل.");

            var nextOtp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var sent = await emailSender.SendOtpEmailAsync(
                pending.Email, pending.FullName, nextOtp, "verify_email", pending.PreferredLang, ct);

            if (!sent && !_auth.DemoOtpEnabled)
            {
                throw new BadRequestException(
                    "Could not send verification email right now. Please try again later.",
                    "تعذّر إرسال رمز التحقق إلى بريدك الإلكتروني حالياً. يرجى المحاولة لاحقاً.");
            }

            var updatedPending = pending with { OtpHash = tokenService.HashSecret(nextOtp) };
            var nextToken = tokenService.GeneratePendingRegistrationToken(updatedPending, _auth.OtpExpiryMinutes);

            return new ResendOtpResult(
                DemoOtpCode: !sent && _auth.DemoOtpEnabled ? nextOtp : null,
                EmailSent: sent,
                RegistrationToken: nextToken.Token,
                ExpiresAt: nextToken.ExpiresAt);
        }

        var user = await FindUserWithRolesAsync(request.Identifier, ct);
        if (user is null || user.IsEmailVerified)
        {
            // Avoid account enumeration.
            return new ResendOtpResult(null, false);
        }

        var activeOtps = await db.OtpCodes
            .Where(o => o.UserId == user.Id && o.Purpose == OtpPurpose.VerifyEmail && o.ConsumedAt == null)
            .ToListAsync(ct);
        foreach (var old in activeOtps)
        {
            old.ConsumedAt = DateTimeOffset.UtcNow;
        }

        var (_, rawOtp) = CreateOtpEntity(user.Id, OtpPurpose.VerifyEmail);
        await db.SaveChangesAsync(ct);

        var emailSent = await emailSender.SendOtpEmailAsync(
            user.Email, user.FullName, rawOtp, "verify_email", user.PreferredLang, ct);

        if (!emailSent && !_auth.DemoOtpEnabled)
        {
            // Avoid leaving an unverified account stranded when email delivery fails.
            db.Users.Remove(user);
            await db.SaveChangesAsync(ct);
            throw new BadRequestException(
                "Could not send verification email right now. Please check your email address or try again later.",
                "تعذّر إرسال رمز التحقق إلى بريدك الإلكتروني حالياً. يرجى التأكد من صحة البريد أو المحاولة لاحقاً.");
        }

        await auditLogger.LogAsync(
            "AUTH_OTP_RESENT", "User", user.Id.ToString(),
            actorUserId: user.Id,
            metadata: new { emailSent },
            cancellationToken: ct);

        return new ResendOtpResult(
            DemoOtpCode: !emailSent && _auth.DemoOtpEnabled ? rawOtp : null,
            EmailSent: emailSent);
    }

    public async Task<LoginChallengeResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await FindUserWithRolesAsync(request.Identifier, ct);
        if (user is null)
        {
            await auditLogger.LogAsync(
                "AUTH_LOGIN_FAILED", "User", null,
                metadata: new { reason = "user_not_found" },
                cancellationToken: ct);
            throw new UnauthorizedAppException(
                "Invalid credentials.",
                "بيانات الدخول غير صحيحة.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenAppException(
                "This account has been deactivated. Contact the site administrator.",
                "تم تعطيل هذا الحساب. يرجى التواصل مع إدارة الموقع.");
        }

        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > DateTimeOffset.UtcNow)
        {
            var remainingMin = Math.Max(1, (int)Math.Ceiling((user.LockoutUntil.Value - DateTimeOffset.UtcNow).TotalMinutes));
            throw new UnauthorizedAppException(
                $"Account temporarily locked due to repeated failed attempts. Try again in {remainingMin} minute(s).",
                $"تم قفل الحساب مؤقتاً بسبب محاولات دخول فاشلة متكررة. حاول بعد {remainingMin} دقيقة.");
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= _auth.MaxFailedLogins)
            {
                user.LockoutUntil = DateTimeOffset.UtcNow.AddMinutes(_auth.LockoutMinutes);
                user.FailedLoginAttempts = 0;
                await db.SaveChangesAsync(ct);
                await auditLogger.LogAsync(
                    "AUTH_LOCKED_OUT", "User", user.Id.ToString(),
                    actorUserId: user.Id,
                    metadata: new { lockoutMinutes = _auth.LockoutMinutes },
                    cancellationToken: ct);
                throw new UnauthorizedAppException(
                    $"Account locked for {_auth.LockoutMinutes} minutes due to repeated failed attempts.",
                    $"تم قفل الحساب لمدة {_auth.LockoutMinutes} دقيقة بسبب محاولات دخول فاشلة متكررة.");
            }

            await db.SaveChangesAsync(ct);
            await auditLogger.LogAsync(
                "AUTH_LOGIN_FAILED", "User", user.Id.ToString(),
                actorUserId: user.Id,
                metadata: new { attempts = user.FailedLoginAttempts },
                cancellationToken: ct);
            throw new UnauthorizedAppException(
                "Invalid credentials.",
                "بيانات الدخول غير صحيحة.");
        }

        if (!user.IsEmailVerified)
        {
            throw new ForbiddenAppException(
                "Please verify your account using the 6-digit OTP code before signing in.",
                "يرجى تفعيل حسابك باستخدام رمز التأكيد المكوّن من 6 أرقام قبل تسجيل الدخول.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;

        if (_auth.LoginTwoFactorEnabled)
        {
            return await CreateAndSendLogin2FaChallengeAsync(user, "AUTH_LOGIN_2FA_CHALLENGE", ct);
        }

        user.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var response = await IssueTokenPairAsync(user, ct);
        await auditLogger.LogAsync(
            "AUTH_LOGIN", "User", user.Id.ToString(),
            actorUserId: user.Id,
            cancellationToken: ct);

        return new LoginChallengeResponse(
            RequiresTwoFactor: false,
            TwoFactorSentViaEmail: false,
            MaskedEmail: MaskEmail(user.Email),
            Auth: response);
    }

    public async Task<AuthResponse> VerifyLogin2FaAsync(VerifyLogin2FaRequest request, CancellationToken ct = default)
    {
        var challenge = tokenService.ValidateTwoFactorChallengeToken(request.ChallengeToken)
            ?? throw new UnauthorizedAppException(
                "Verification session expired or invalid. Please sign in again.",
                "انتهت صلاحية جلسة التحقق أو أنها غير صالحة. يرجى تسجيل الدخول مجدداً.");

        var otp = await db.OtpCodes
            .FirstOrDefaultAsync(
                o => o.Id == challenge.OtpId &&
                     o.UserId == challenge.UserId &&
                     o.Purpose == OtpPurpose.Login2Fa &&
                     o.ConsumedAt == null,
                ct);

        if (otp is null || otp.IsExpired)
        {
            throw new BadRequestException(
                "Verification code is missing or expired. Please request a new code.",
                "رمز التحقق غير صالح أو منتهي الصلاحية. يرجى طلب رمز جديد.");
        }

        if (otp.Attempts >= _auth.MaxOtpAttempts)
        {
            throw new BadRequestException(
                "Maximum verification attempts exceeded. Please request a new code.",
                "تم تجاوز الحد الأقصى لمحاولات التحقق. يرجى طلب رمز جديد.");
        }

        var providedHash = tokenService.HashSecret(request.OtpCode.Trim());
        if (!tokenService.FixedTimeEquals(providedHash, otp.CodeHash))
        {
            otp.Attempts++;
            await db.SaveChangesAsync(ct);
            await auditLogger.LogAsync(
                "AUTH_LOGIN_2FA_FAILED", "User", challenge.UserId.ToString(),
                actorUserId: challenge.UserId,
                metadata: new { attempts = otp.Attempts },
                cancellationToken: ct);
            throw new BadRequestException(
                "Invalid verification code.",
                "رمز التحقق غير صحيح.");
        }

        var user = await db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == challenge.UserId, ct)
            ?? throw new UnauthorizedAppException("Account not found.", "الحساب غير موجود.");

        if (!user.IsActive)
        {
            throw new ForbiddenAppException(
                "This account has been deactivated. Contact the site administrator.",
                "تم تعطيل هذا الحساب. يرجى التواصل مع إدارة الموقع.");
        }

        otp.ConsumedAt = DateTimeOffset.UtcNow;
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var response = await IssueTokenPairAsync(user, ct);
        await auditLogger.LogAsync(
            "AUTH_LOGIN_2FA_VERIFIED", "User", user.Id.ToString(),
            actorUserId: user.Id,
            cancellationToken: ct);

        return response;
    }

    public async Task<LoginChallengeResponse> ResendLogin2FaAsync(ResendLogin2FaRequest request, CancellationToken ct = default)
    {
        var challenge = tokenService.ValidateTwoFactorChallengeToken(request.ChallengeToken)
            ?? throw new UnauthorizedAppException(
                "Verification session expired or invalid. Please sign in again.",
                "انتهت صلاحية جلسة التحقق أو أنها غير صالحة. يرجى تسجيل الدخول مجدداً.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == challenge.UserId, ct)
            ?? throw new UnauthorizedAppException("Account not found.", "الحساب غير موجود.");

        if (!user.IsActive)
        {
            throw new ForbiddenAppException(
                "This account has been deactivated. Contact the site administrator.",
                "تم تعطيل هذا الحساب. يرجى التواصل مع إدارة الموقع.");
        }

        return await CreateAndSendLogin2FaChallengeAsync(user, "AUTH_LOGIN_2FA_RESENT", ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var tokenHash = tokenService.HashSecret(request.RefreshToken);
        var stored = await db.RefreshTokens
            .Include(rt => rt.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (stored is null)
        {
            throw new UnauthorizedAppException(
                "Invalid refresh token.",
                "رمز التحديث غير صالح.");
        }

        // Reuse Detection: a revoked refresh token being presented again may indicate token theft!
        if (stored.IsRevoked)
        {
            await RevokeAllUserTokensAsync(stored.UserId, ct);
            await auditLogger.LogAsync(
                "AUTH_REFRESH_REUSE_DETECTED", "RefreshToken", stored.Id.ToString(),
                actorUserId: stored.UserId,
                metadata: new { action = "revoked_all_sessions" },
                cancellationToken: ct);
            throw new UnauthorizedAppException(
                "Refresh token reuse detected. All active sessions were revoked for security.",
                "تم رصد إعادة استخدام غير مصرح لرمز التحديث. تم إنهاء جميع الجلسات لحماية حسابك.");
        }

        if (stored.IsExpired || !stored.User.IsActive)
        {
            stored.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAppException(
                "Session expired. Please sign in again.",
                "انتهت صلاحية الجلسة. يرجى تسجيل الدخول مرة أخرى.");
        }

        var nextRefresh = tokenService.GenerateRefreshToken();
        var nextEntity = new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = nextRefresh.TokenHash,
            ExpiresAt = nextRefresh.ExpiresAt,
            CreatedByIp = currentUser.IpAddress,
            UserAgent = currentUser.UserAgent
        };
        db.RefreshTokens.Add(nextEntity);

        stored.RevokedAt = DateTimeOffset.UtcNow;
        stored.ReplacedByTokenId = nextEntity.Id;
        await db.SaveChangesAsync(ct);

        var (roles, permissions) = ExtractRbac(stored.User);
        var access = tokenService.GenerateAccessToken(
            stored.User.Id, stored.User.Username, stored.User.Email, roles, permissions);

        return new AuthResponse(
            access.Token,
            access.ExpiresAt,
            nextRefresh.RawToken,
            nextRefresh.ExpiresAt,
            MapUserDto(stored.User, roles, permissions));
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = tokenService.HashSecret(request.RefreshToken);
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash, ct);
            if (stored is not null && !stored.IsRevoked)
            {
                stored.RevokedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
                await auditLogger.LogAsync(
                    "AUTH_LOGOUT", "User", stored.UserId.ToString(),
                    actorUserId: stored.UserId,
                    cancellationToken: ct);
            }
        }
    }

    public async Task LogoutAllAsync(Guid userId, CancellationToken ct = default)
    {
        await RevokeAllUserTokensAsync(userId, ct);
        await auditLogger.LogAsync(
            "AUTH_LOGOUT_ALL", "User", userId.ToString(),
            actorUserId: userId,
            cancellationToken: ct);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BadRequestException(
                "Current password is incorrect.",
                "كلمة المرور الحالية غير صحيحة.");
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        await RevokeAllUserTokensAsync(userId, ct);
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync(
            "AUTH_PASSWORD_CHANGED", "User", user.Id.ToString(),
            actorUserId: user.Id,
            cancellationToken: ct);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        var (roles, permissions) = ExtractRbac(user);
        return MapUserDto(user, roles, permissions);
    }

    public async Task<IReadOnlyList<ActiveSessionDto>> GetActiveSessionsAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var rows = await db.RefreshTokens
            .AsNoTracking()
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > now)
            .OrderByDescending(rt => rt.CreatedAt)
            .Take(25)
            .Select(rt => new { rt.Id, rt.UserAgent, rt.CreatedByIp, rt.CreatedAt, rt.ExpiresAt })
            .ToListAsync(ct);

        return rows.Select(r => new ActiveSessionDto(
            r.Id,
            SummarizeUserAgent(r.UserAgent),
            MaskIp(r.CreatedByIp),
            r.CreatedAt,
            r.ExpiresAt)).ToList();
    }

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct = default)
    {
        var token = await db.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Id == sessionId && rt.UserId == userId && rt.RevokedAt == null, ct)
            ?? throw new NotFoundAppException("Session not found or already revoked.", "الجلسة غير موجودة أو منتهية بالفعل.");

        token.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync(
            "AUTH_SESSION_REVOKED", "RefreshToken", sessionId.ToString(),
            actorUserId: userId,
            cancellationToken: ct);
    }

    private static string SummarizeUserAgent(string? ua)
    {
        if (string.IsNullOrWhiteSpace(ua)) return "Unknown Device";
        var browser = ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase) ? "Edge"
            : ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) ? "Chrome"
            : ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase) ? "Firefox"
            : ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase) ? "Safari"
            : "Browser";
        var os = ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase) ? "iPhone"
            : ua.Contains("iPad", StringComparison.OrdinalIgnoreCase) ? "iPad"
            : ua.Contains("Android", StringComparison.OrdinalIgnoreCase) ? "Android"
            : ua.Contains("Windows", StringComparison.OrdinalIgnoreCase) ? "Windows"
            : ua.Contains("Macintosh", StringComparison.OrdinalIgnoreCase) || ua.Contains("Mac OS", StringComparison.OrdinalIgnoreCase) ? "macOS"
            : ua.Contains("Linux", StringComparison.OrdinalIgnoreCase) ? "Linux"
            : "Device";
        return $"{browser} • {os}";
    }

    private static string? MaskIp(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) return null;
        if (ip.Contains('.'))
        {
            var parts = ip.Split('.');
            if (parts.Length == 4) return $"{parts[0]}.{parts[1]}.***.***";
        }
        if (ip.Contains(':'))
        {
            var parts = ip.Split(':');
            return parts.Length >= 2 ? $"{parts[0]}:{parts[1]}::***" : "***";
        }
        return "***";
    }

    private async Task<LoginChallengeResponse> CreateAndSendLogin2FaChallengeAsync(
        User user,
        string auditAction,
        CancellationToken ct)
    {
        var activeOtps = await db.OtpCodes
            .Where(o => o.UserId == user.Id && o.Purpose == OtpPurpose.Login2Fa && o.ConsumedAt == null)
            .ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var old in activeOtps)
        {
            old.ConsumedAt = now;
        }

        var (otp, rawOtp) = CreateOtpEntity(user.Id, OtpPurpose.Login2Fa);
        await db.SaveChangesAsync(ct);

        var emailSent = await emailSender.SendOtpEmailAsync(
            user.Email, user.FullName, rawOtp, "login_2fa", user.PreferredLang, ct);

        if (!emailSent && !_auth.DemoOtpEnabled)
        {
            throw new BadRequestException(
                "Unable to send verification code to your email right now. Please try again later.",
                "تعذّر إرسال رمز التحقق إلى بريدك الإلكتروني حالياً. يرجى المحاولة لاحقاً.");
        }

        var challenge = tokenService.GenerateTwoFactorChallengeToken(user.Id, otp.Id, _auth.OtpExpiryMinutes);

        await auditLogger.LogAsync(
            auditAction, "User", user.Id.ToString(),
            actorUserId: user.Id,
            metadata: new { emailSent, expiresAt = challenge.ExpiresAt },
            cancellationToken: ct);

        return new LoginChallengeResponse(
            RequiresTwoFactor: true,
            TwoFactorSentViaEmail: emailSent,
            MaskedEmail: MaskEmail(user.Email),
            ChallengeToken: challenge.Token,
            ExpiresAt: challenge.ExpiresAt,
            DemoOtpCode: !emailSent && _auth.DemoOtpEnabled ? rawOtp : null);
    }

    private (OtpCode Entity, string RawCode) CreateOtpEntity(Guid userId, OtpPurpose purpose)
    {
        var rawCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var entity = new OtpCode
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Purpose = purpose,
            CodeHash = tokenService.HashSecret(rawCode),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(_auth.OtpExpiryMinutes),
            Attempts = 0
        };
        db.OtpCodes.Add(entity);
        return (entity, rawCode);
    }

    private static string MaskEmail(string email)
    {
        var atIndex = email.IndexOf('@');
        if (atIndex <= 1) return "***";
        var local = email[..atIndex];
        var domain = email[atIndex..];
        var visiblePrefix = local.Length <= 3 ? local[..1] : local[..2];
        var visibleSuffix = local.Length >= 6 ? local[^1..] : string.Empty;
        return $"{visiblePrefix}***{visibleSuffix}{domain}";
    }

    private async Task<User?> FindUserWithRolesAsync(string identifier, CancellationToken ct)
    {
        var raw = identifier.Trim().ToLowerInvariant();
        var asUsername = NormalizeUsername(raw);

        return await db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Email == raw || u.Username == asUsername, ct);
    }

    private async Task<AuthResponse> IssueTokenPairAsync(User user, CancellationToken ct)
    {
        var (roles, permissions) = ExtractRbac(user);
        var access = tokenService.GenerateAccessToken(user.Id, user.Username, user.Email, roles, permissions);
        var refresh = tokenService.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refresh.TokenHash,
            ExpiresAt = refresh.ExpiresAt,
            CreatedByIp = currentUser.IpAddress,
            UserAgent = currentUser.UserAgent
        });
        await db.SaveChangesAsync(ct);

        return new AuthResponse(
            access.Token,
            access.ExpiresAt,
            refresh.RawToken,
            refresh.ExpiresAt,
            MapUserDto(user, roles, permissions));
    }

    private async Task RevokeAllUserTokensAsync(Guid userId, CancellationToken ct)
    {
        var active = await db.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var rt in active)
        {
            rt.RevokedAt = now;
        }
        await db.SaveChangesAsync(ct);
    }

    private static (string[] Roles, string[] Permissions) ExtractRbac(User user)
    {
        var roles = user.UserRoles
            .Select(ur => ur.Role.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToArray();

        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToArray();

        return (roles, permissions);
    }

    private static CurrentUserDto MapUserDto(User user, string[] roles, string[] permissions) =>
        new(
            user.Id,
            user.FullName,
            user.Username,
            user.Email,
            user.Major,
            user.PreferredLang,
            user.IsEmailVerified,
            roles,
            permissions,
            user.LastLoginAt);

    private static string NormalizeUsername(string raw)
    {
        var cleaned = raw.Trim().ToLowerInvariant().TrimStart('@');
        return "@" + cleaned;
    }
}
