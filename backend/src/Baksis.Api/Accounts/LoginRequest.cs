using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record LoginRequest(string Email, string Password);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().MaximumLength(AccountRules.EmailMaxLength);
        RuleFor(request => request.Password).NotEmpty().MaximumLength(AccountRules.PasswordMaxLength);
    }
}
