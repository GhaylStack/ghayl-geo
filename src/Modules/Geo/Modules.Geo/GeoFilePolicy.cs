using System.Text.Json;
using GhaylGeo.Framework.Core.Context;
using GhaylGeo.Modules.Files.Contracts;
using GhaylGeo.Modules.Geo.Contracts.Authorization;
using GhaylGeo.Modules.Geo.Data;
using GhaylGeo.Modules.Identity.Contracts.Services;
using GhaylGeo.Modules.Organizations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace GhaylGeo.Modules.Geo;

internal sealed class GeoFilePolicy(GeoDbContext db, ICurrentUser caller, IUserPermissionService permissions,
    IOrganizationAccess access, IOrganizationParticipants units) : IFileAccessPolicy, IFileContentPolicy
{
    public string OwnerType => "GeoAsset";
    public bool RequiresPrivateFiles => true;

    public Task<bool> CanAttachAsync(Guid? ownerId, string currentUserId, CancellationToken cancellationToken) =>
        AllowedAsync(ownerId, currentUserId, true, cancellationToken);

    public Task<bool> CanReadAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken) =>
        context.Visibility == 1 ? AllowedAsync(context.OwnerId, currentUserId, false, cancellationToken) : Task.FromResult(false);

    public Task<bool> CanDeleteAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public Task<bool> CanChangeVisibilityAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    private async Task<bool> AllowedAsync(Guid? asset, string user, bool write, CancellationToken ct)
    {
        if (asset is null || !caller.IsAuthenticated() || caller.GetUserId().ToString() != user ||
            string.IsNullOrWhiteSpace(caller.GetTenant()) || caller.GetTenant() != db.TenantInfo?.Id ||
            !await permissions.HasPermissionAsync(user, GeoPermissions.View, ct).ConfigureAwait(false) ||
            (write && !await permissions.HasPermissionAsync(user, GeoPermissions.Inspect, ct).ConfigureAwait(false)))
            return false;

        var match = JsonSerializer.Serialize(new { Assets = new[] { new { Id = asset } } });
        var unit = await db.Workspaces.Where(row => row.TenantId == caller.GetTenant() &&
            EF.Functions.JsonContains(row.Payload, match)).Select(row => (Guid?)row.UnitId)
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if (!unit.HasValue) return false;
        return unit == Guid.Empty || (await units.IsActiveUnitAsync(unit.Value, ct).ConfigureAwait(false)
            && await access.CanAccessAsync(unit.Value, GeoPermissions.View, ct).ConfigureAwait(false)
            && (!write || await access.CanAccessAsync(unit.Value, GeoPermissions.Inspect, ct).ConfigureAwait(false)));
    }

    public async Task<bool> AcceptAsync(string type, long length, Stream stream, CancellationToken cancellationToken)
    {
        if (length is < 16 or > 5_242_880 || type is not ("image/jpeg" or "image/png")) return false;
        var header = new byte[16];
        if (await stream.ReadAtLeastAsync(header, 16, false, cancellationToken).ConfigureAwait(false) != 16) return false;
        return type == "image/jpeg"
            ? header[0] == 255 && header[1] == 216 && header[2] == 255
            : header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                && header.AsSpan(12, 4).SequenceEqual("IHDR"u8);
    }
}
