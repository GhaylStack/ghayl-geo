using FluentValidation;
using GhaylGeo.Modules.Organizations.Contracts.v1;
using GhaylGeo.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Organizations.Features.v1.MoveUnit;

public sealed class MoveUnitCommandValidator : AbstractValidator<MoveUnitCommand>
{
    public MoveUnitCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
    }
}
