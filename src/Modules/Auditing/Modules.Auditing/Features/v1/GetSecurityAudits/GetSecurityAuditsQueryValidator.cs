using FluentValidation;
using GhaylGeo.Modules.Auditing.Contracts.v1.GetSecurityAudits;
using GhaylGeo.Modules.Auditing.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Auditing.Features.v1.GetSecurityAudits;

public sealed class GetSecurityAuditsQueryValidator : AbstractValidator<GetSecurityAuditsQuery>
{
    public GetSecurityAuditsQueryValidator(IStringLocalizer<AuditingResources> localizer)
    {
        RuleFor(q => q)
            .Must(q => !q.FromUtc.HasValue || !q.ToUtc.HasValue || q.FromUtc <= q.ToUtc)
            .WithMessage(_ => localizer["Validation.DateRangeOrder"]);
    }
}
