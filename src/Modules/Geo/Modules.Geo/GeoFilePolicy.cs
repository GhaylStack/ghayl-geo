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
    IOrganizationAccess access, IOrganizationParticipants units, EvidenceScanner scanner) : IFileAccessPolicy, IFileContentPolicy
{
    public string OwnerType => "GeoAsset";
    public bool RequiresPrivateFiles => true;

    public Task<bool> CanAttachAsync(Guid? ownerId, string currentUserId, CancellationToken cancellationToken) =>
        AllowedAsync(ownerId, currentUserId, true, cancellationToken);

    public Task<bool> CanReadAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken) =>
        ReadAsync(context, currentUserId, allowUnboundOwner: true, cancellationToken);

    public Task<bool> CanDownloadAsync(FileAccessContext context, string userId, CancellationToken cancellationToken) =>
        ReadAsync(context, userId, allowUnboundOwner: false, cancellationToken);

    private async Task<bool> ReadAsync(FileAccessContext context, string userId, bool allowUnboundOwner, CancellationToken cancellationToken)
    {
        if (context.Visibility != 1 || !await AllowedAsync(context.OwnerId, userId, false, cancellationToken).ConfigureAwait(false))
            return false;
        // The uploader needs metadata to bind the file to a new inspection.
        if (allowUnboundOwner && context.CreatedByUserId == userId) return true;
        var bound = JsonSerializer.Serialize(new
        {
            Inspections = new[] { new { AssetId = context.OwnerId, Attachment = context.FileAssetId } }
        });
        return await db.Workspaces.AnyAsync(row => row.TenantId == caller.GetTenant() &&
            EF.Functions.JsonContains(row.Payload, bound), cancellationToken).ConfigureAwait(false);
    }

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

    public Task<bool> AcceptAsync(string type, long length, Stream stream, CancellationToken cancellationToken) =>
        EvidenceImage.AcceptAsync(type, length, stream, cancellationToken, scanner);
}
