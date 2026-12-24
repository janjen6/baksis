using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record RegisterRequest(string Email, string Password, string DisplayName);

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(AccountRules.EmailMaxLength);
        RuleFor(request => request.Password).NotEmpty()
            .Length(AccountRules.PasswordMinLength, AccountRules.PasswordMaxLength);
        RuleFor(request => request.DisplayName).NotEmpty().MaximumLength(AccountRules.DisplayNameMaxLength);
    }
}
