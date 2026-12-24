using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record ConfirmEmailRequest(string Email, string Code);

public sealed class ConfirmEmailRequestValidator : AbstractValidator<ConfirmEmailRequest>
{
    public ConfirmEmailRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().MaximumLength(AccountRules.EmailMaxLength);
        RuleFor(request => request.Code).NotEmpty().MaximumLength(20);
    }
}
