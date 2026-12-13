using Microsoft.AspNetCore.Identity;

namespace GhaylGeo.Modules.Identity.Domain;

[GhaylGeo.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}