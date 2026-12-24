using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().MaximumLength(AccountRules.EmailMaxLength);
        RuleFor(request => request.Code).NotEmpty().MaximumLength(20);
        RuleFor(request => request.NewPassword).NotEmpty()
            .Length(AccountRules.PasswordMinLength, AccountRules.PasswordMaxLength);
    }
}
