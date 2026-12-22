using FluentValidation;

namespace Baksis.Api.Accounts;

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator() => RuleFor(request => request.RefreshToken).NotEmpty().MaximumLength(100);
}
