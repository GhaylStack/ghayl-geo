using FluentValidation;
using GhaylGeo.Framework.Core.Localization;
using GhaylGeo.Framework.Web.Validation;
using GhaylGeo.Modules.Multitenancy.Contracts.v1.GetTenants;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Multitenancy.Features.v1.GetTenants;

public sealed class GetTenantsQueryValidator : AbstractValidator<GetTenantsQuery>
{
    public GetTenantsQueryValidator(IStringLocalizer<SharedResources> localizer)
    {
        Include(new PagedQueryValidator<GetTenantsQuery>(localizer));
    }
}