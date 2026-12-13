using FluentValidation;
using GhaylGeo.Framework.Core.Localization;
using GhaylGeo.Modules.Identity.Contracts.v1.Users.ToggleUserStatus;
using Microsoft.Extensions.Localization;

namespace GhaylGeo.Modules.Identity.Features.v1.Users.ToggleUserStatus;

public sealed class ToggleUserStatusCommandValidator : AbstractValidator<ToggleUserStatusCommand>
{
    public ToggleUserStatusCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(_ => localizer["Validation.UserIdRequired"]);
    }
}