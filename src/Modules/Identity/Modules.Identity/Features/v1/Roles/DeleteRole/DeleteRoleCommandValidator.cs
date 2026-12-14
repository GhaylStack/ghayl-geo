using FluentValidation;
using GhaylGeo.Framework.Core.Localization;
using GhaylGeo.Modules.Identity.Contracts.v1.Roles.DeleteRole;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Identity.Features.v1.Roles.DeleteRole;

public sealed class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(_ => localizer["Validation.RoleIdRequired"]);
    }
}