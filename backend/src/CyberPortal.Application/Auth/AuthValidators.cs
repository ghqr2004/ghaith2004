using FluentValidation;

namespace CyberPortal.Application.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(2).MaximumLength(150);

        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required.")
            .Matches(@"^@?[a-zA-Z0-9._-]{3,32}$")
            .WithMessage("Username must be 3–32 characters using letters, numbers, '.', '_', or '-'.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Please provide a valid email address.")
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .MaximumLength(128)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special symbol.");

        RuleFor(x => x.Major)
            .MaximumLength(150)
            .When(x => x.Major is not null);

        RuleFor(x => x.PreferredLang)
            .Must(l => l is "en" or "ar")
            .WithMessage("Preferred language must be 'en' or 'ar'.");
    }
}

public sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(255);
        RuleFor(x => x.OtpCode)
            .NotEmpty()
            .Matches(@"^\d{6}$").WithMessage("OTP code must be exactly 6 digits.");
        RuleFor(x => x.RegistrationToken)
            .MaximumLength(4096)
            .When(x => !string.IsNullOrEmpty(x.RegistrationToken));
    }
}

public sealed class ResendOtpRequestValidator : AbstractValidator<ResendOtpRequest>
{
    public ResendOtpRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(255);
        RuleFor(x => x.RegistrationToken)
            .MaximumLength(4096)
            .When(x => !string.IsNullOrEmpty(x.RegistrationToken));
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class VerifyLogin2FaRequestValidator : AbstractValidator<VerifyLogin2FaRequest>
{
    public VerifyLogin2FaRequestValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty().MinimumLength(20).MaximumLength(2048);
        RuleFor(x => x.OtpCode)
            .NotEmpty()
            .Matches(@"^\d{6}$").WithMessage("OTP code must be exactly 6 digits.");
    }
}

public sealed class ResendLogin2FaRequestValidator : AbstractValidator<ResendLogin2FaRequest>
{
    public ResendLogin2FaRequestValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty().MinimumLength(20).MaximumLength(2048);
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MinimumLength(20).MaximumLength(512);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8).MaximumLength(128)
            .Matches(@"[A-Z]").WithMessage("New password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("New password must contain at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("New password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("New password must contain at least one special symbol.")
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must be different from current password.");
    }
}
