using FluentValidation;
using GhaylGeo.Modules.Organizations.Contracts.v1;
using GhaylGeo.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Organizations.Features.v1.RevokeScopeGrant;

public sealed class RevokeScopeGrantCommandValidator : AbstractValidator<RevokeScopeGrantCommand>
{
    public RevokeScopeGrantCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
        RuleFor(x => x.RecordId).NotEmpty().WithName(localizer["Organizations.Field.RecordId"]);
    }
}
