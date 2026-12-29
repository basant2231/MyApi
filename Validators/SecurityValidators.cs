using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

internal static class PasswordRules
{
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password123!", "Password123!", "Qwerty123456!", "Admin123456!",
        "Welcome12345!", "P@ssword1234", "1234567890Aa!", "Test12345678!"
    };

    public static bool IsNotCommon(string password) => !CommonPasswords.Contains(password);
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters.")
            .MaximumLength(60).WithMessage("Username must not exceed 60 characters.")
            .Matches(@"^[a-zA-Z0-9_]+$").WithMessage("Username can only contain letters, numbers, and underscores.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(254).WithMessage("Email must not exceed 254 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(12).WithMessage("Password must be at least 12 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.")
            .Must(PasswordRules.IsNotCommon).WithMessage("Password is too common. Choose a stronger password.");
    }
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(12).WithMessage("Password must be at least 12 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.")
            .Must(PasswordRules.IsNotCommon).WithMessage("Password is too common. Choose a stronger password.")
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must differ from current password.");
    }
}

public class SetNrpCodeRequestValidator : AbstractValidator<SetNrpCodeRequest>
{
    public SetNrpCodeRequestValidator()
    {
        RuleFor(x => x.NationalNrpCode)
            .NotEmpty().WithMessage("National NRP code is required.")
            .Length(6, 40).WithMessage("National NRP code must be between 6 and 40 characters.")
            .Matches(@"^[A-Za-z0-9\-]+$").WithMessage("National NRP code may only contain letters, digits, and hyphens.");
    }
}
