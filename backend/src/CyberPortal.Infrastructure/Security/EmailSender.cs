using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberPortal.Infrastructure.Security;

public sealed class EmailSender(
    IOptions<EmailOptions> emailOptions,
    IOptions<AuthOptions> authOptions,
    ILogger<EmailSender> logger) : IEmailSender
{
    private static readonly HttpClient ResendHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    private readonly EmailOptions _email = emailOptions.Value;
    private readonly AuthOptions _auth = authOptions.Value;

    private bool HasBrevo =>
        !string.IsNullOrWhiteSpace(_email.BrevoApiKey) &&
        !string.IsNullOrWhiteSpace(_email.FromAddress);

    private bool HasResend =>
        !string.IsNullOrWhiteSpace(_email.ResendApiKey) &&
        !string.IsNullOrWhiteSpace(_email.FromAddress);

    private bool HasSmtp =>
        !string.IsNullOrWhiteSpace(_email.SmtpHost) &&
        !string.IsNullOrWhiteSpace(_email.SmtpUser) &&
        !string.IsNullOrWhiteSpace(_email.SmtpPassword);

    public bool IsConfigured => HasBrevo || HasResend || HasSmtp;

    public async Task<bool> SendOtpEmailAsync(
        string toEmail,
        string recipientName,
        string otpCode,
        string purpose,
        string preferredLang,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return false;
        }

        var isLogin2Fa = string.Equals(purpose, "login_2fa", StringComparison.OrdinalIgnoreCase);
        var isAr = string.Equals(preferredLang, "ar", StringComparison.OrdinalIgnoreCase);

        var subject = isLogin2Fa
            ? (isAr ? "رمز التحقق الثنائي (2FA) لتسجيل الدخول" : "Your Login Verification Code (2FA)")
            : (isAr ? "رمز تأكيد حسابك — بوابة الأمن السيبراني" : "Verify Your Account — Cybersecurity Portal");

        var htmlBody = BuildHtmlEmail(recipientName, otpCode, isLogin2Fa, isAr, _auth.OtpExpiryMinutes);
        var textBody = BuildPlainTextEmail(recipientName, otpCode, isLogin2Fa, isAr, _auth.OtpExpiryMinutes);

        if (HasBrevo)
        {
            return await SendViaBrevoAsync(toEmail, recipientName, subject, htmlBody, textBody, cancellationToken);
        }

        if (HasResend)
        {
            return await SendViaResendAsync(toEmail, subject, htmlBody, textBody, cancellationToken);
        }

        return await SendViaSmtpAsync(toEmail, subject, htmlBody, textBody, cancellationToken);
    }

    private async Task<bool> SendViaBrevoAsync(
        string toEmail,
        string recipientName,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
            request.Headers.Add("api-key", _email.BrevoApiKey.Trim());
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Content = JsonContent.Create(new
            {
                sender = new
                {
                    name = string.IsNullOrWhiteSpace(_email.FromName) ? "University Cybersecurity Portal" : _email.FromName.Trim(),
                    email = _email.FromAddress.Trim()
                },
                to = new[]
                {
                    new
                    {
                        email = toEmail,
                        name = string.IsNullOrWhiteSpace(recipientName) ? toEmail : recipientName.Trim()
                    }
                },
                subject,
                htmlContent = htmlBody,
                textContent = textBody
            });

            using var response = await ResendHttp.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Brevo email delivery failed (HTTP {Status}): {Body}", (int)response.StatusCode, body);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Brevo email delivery threw an exception.");
            return false;
        }
    }

    private async Task<bool> SendViaResendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken ct)
    {
        try
        {
            var fromHeader = string.IsNullOrWhiteSpace(_email.FromName)
                ? _email.FromAddress.Trim()
                : $"{_email.FromName.Trim()} <{_email.FromAddress.Trim()}>";

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _email.ResendApiKey.Trim());
            request.Content = JsonContent.Create(new
            {
                from = fromHeader,
                to = new[] { toEmail },
                subject,
                html = htmlBody,
                text = textBody
            });

            using var response = await ResendHttp.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Resend email delivery failed (HTTP {Status}): {Body}", (int)response.StatusCode, body);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Resend email delivery threw an exception.");
            return false;
        }
    }

    private async Task<bool> SendViaSmtpAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken ct)
    {
        try
        {
            var fromAddress = string.IsNullOrWhiteSpace(_email.FromAddress)
                ? _email.SmtpUser.Trim()
                : _email.FromAddress.Trim();

            using var message = new MailMessage
            {
                From = new MailAddress(fromAddress, _email.FromName, Encoding.UTF8),
                Subject = subject,
                SubjectEncoding = Encoding.UTF8,
                Body = htmlBody,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(toEmail));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(textBody, Encoding.UTF8, "text/plain"));

            using var client = new SmtpClient(_email.SmtpHost.Trim(), _email.SmtpPort)
            {
                EnableSsl = _email.SmtpEnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_email.SmtpUser.Trim(), _email.SmtpPassword),
                Timeout = 12000
            };

            await client.SendMailAsync(message, ct);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SMTP email delivery threw an exception.");
            return false;
        }
    }

    private static string BuildPlainTextEmail(
        string recipientName,
        string otpCode,
        bool isLogin2Fa,
        bool isAr,
        int expiryMinutes)
    {
        if (isAr)
        {
            var title = isLogin2Fa ? "رمز التحقق الثنائي لتسجيل الدخول" : "رمز تأكيد إنشاء الحساب";
            return $"مرحباً {recipientName}،\n\n{title}: {otpCode}\n\nالرمز صالح لمدة {expiryMinutes} دقائق.\nلا تشارك هذا الرمز مع أي شخص.\n\nبوابة التوعية بالأمن السيبراني";
        }

        var enTitle = isLogin2Fa ? "Your 2FA login verification code" : "Your account verification code";
        return $"Hello {recipientName},\n\n{enTitle}: {otpCode}\n\nThis code expires in {expiryMinutes} minutes.\nDo not share this code with anyone.\n\nUniversity Cybersecurity Awareness Portal";
    }

    private static string BuildHtmlEmail(
        string recipientName,
        string otpCode,
        bool isLogin2Fa,
        bool isAr,
        int expiryMinutes)
    {
        var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "Student" : recipientName.Trim());
        var safeCode = WebUtility.HtmlEncode(otpCode);
        var dir = isAr ? "rtl" : "ltr";
        var align = isAr ? "right" : "left";

        var heading = isAr
            ? (isLogin2Fa ? "🔐 رمز التحقق الثنائي (2FA)" : "✅ تأكيد بريدك الإلكتروني")
            : (isLogin2Fa ? "🔐 Two-Factor Login Code (2FA)" : "✅ Verify Your Email Address");

        var intro = isAr
            ? (isLogin2Fa
                ? $"مرحباً <strong>{safeName}</strong>، استخدم الرمز التالي لإتمام تسجيل الدخول إلى حسابك:"
                : $"مرحباً <strong>{safeName}</strong>، استخدم الرمز التالي لتفعيل حسابك في بوابة الأمن السيبراني:")
            : (isLogin2Fa
                ? $"Hello <strong>{safeName}</strong>, use the code below to complete your sign-in:"
                : $"Hello <strong>{safeName}</strong>, use the code below to verify your account:");

        var expiryNote = isAr
            ? $"صلاحية الرمز: <strong>{expiryMinutes} دقائق</strong>"
            : $"Code expires in: <strong>{expiryMinutes} minutes</strong>";

        var warning = isAr
            ? "إذا لم تكن أنت من طلب هذا الرمز، فتجاهل هذه الرسالة وقم بتغيير كلمة المرور فوراً. لا تشارك هذا الرمز مع أي شخص."
            : "If you did not request this code, ignore this email and change your password immediately. Never share this code with anyone.";

        return $$"""
        <!DOCTYPE html>
        <html lang="{{(isAr ? "ar" : "en")}}" dir="{{dir}}">
        <body style="margin:0;padding:24px;background:#0b1120;font-family:Arial,sans-serif;color:#e2e8f0;">
          <div style="max-width:520px;margin:0 auto;background:#111827;border:1px solid #1e293b;border-radius:16px;padding:28px;text-align:{{align}};">
            <div style="font-size:13px;color:#38bdf8;font-weight:bold;margin-bottom:8px;">
              University Cybersecurity Awareness Portal
            </div>
            <h2 style="margin:0 0 12px 0;color:#f8fafc;font-size:20px;">{{heading}}</h2>
            <p style="margin:0 0 20px 0;font-size:14px;line-height:1.6;color:#cbd5e1;">{{intro}}</p>
            <div style="text-align:center;background:#0f172a;border:1px dashed #38bdf8;border-radius:12px;padding:18px;margin-bottom:18px;">
              <span style="font-size:32px;font-weight:800;letter-spacing:8px;color:#38bdf8;font-family:Consolas,monospace;" dir="ltr">{{safeCode}}</span>
            </div>
            <p style="margin:0 0 14px 0;font-size:13px;color:#94a3b8;text-align:center;">{{expiryNote}}</p>
            <p style="margin:0;font-size:12px;line-height:1.6;color:#fca5a5;background:rgba(248,113,113,0.1);border:1px solid rgba(248,113,113,0.25);border-radius:8px;padding:10px 12px;">
              {{warning}}
            </p>
          </div>
        </body>
        </html>
        """;
    }
}
