using FluentValidation;

namespace Baksis.Api.Admin;

public sealed record PageRequest(int Page = 1, int PageSize = 20);

public sealed class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        RuleFor(request => request.Page).InclusiveBetween(1, 1_000_000);

        // Without an upper limit one request could load the whole table.
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}
