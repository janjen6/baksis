using Baksis.Application.Accounts;
using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record ChangeProfileRequest(string DisplayName);

public sealed class ChangeProfileRequestValidator : AbstractValidator<ChangeProfileRequest>
{
    public ChangeProfileRequestValidator()
    {
        RuleFor(request => request.DisplayName).NotEmpty().MaximumLength(AccountRules.DisplayNameMaxLength);
    }
}
