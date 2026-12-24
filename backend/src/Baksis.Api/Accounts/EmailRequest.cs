using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

/// <summary>The body of requests that only need to know which account.</summary>
public sealed record EmailRequest(string Email);

public sealed class EmailRequestValidator : AbstractValidator<EmailRequest>
{
    public EmailRequestValidator() =>
        RuleFor(request => request.Email).NotEmpty().MaximumLength(AccountRules.EmailMaxLength);
}
