using GhaylGeo.Framework.Core.Context;
using System.Text.Json;
using Mediator;
using GhaylGeo.Modules.Files.Contracts.v1.DTOs;
using GhaylGeo.Modules.Files.Contracts.v1.Queries;

using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Modules.Geo.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using GhaylGeo.Modules.Geo.Contracts.Authorization;
using GhaylGeo.Modules.Organizations.Contracts;

namespace GhaylGeo.Modules.Geo.Features.v1;

internal sealed class WorkspaceService(
    GeoDbContext db,
    IMultiTenantContextAccessor<AppTenantInfo> tenant,
    ICurrentUser user,
    IOrganizationAccess? access = null,
    IOrganizationParticipants? participants = null, GeoRequest? request = null, IMediator? mediator = null)
{
    private readonly string? _tenantId = tenant.MultiTenantContext.TenantInfo?.Id;

    private Guid _unit;

    private async Task<bool> AllowedAsync(string permission, CancellationToken ct)
    {
        if (request?.Unit is not string value) return true; // Explicit tenant-wide register.
        if (!Guid.TryParse(value, out _unit) || _unit == Guid.Empty || access is null || participants is null)
            return false;
        return await participants.IsActiveUnitAsync(_unit, ct).ConfigureAwait(false)
            && await access.CanAccessAsync(_unit, GeoPermissions.View, ct).ConfigureAwait(false)
            && (permission == GeoPermissions.View || await access.CanAccessAsync(_unit, permission, ct).ConfigureAwait(false));
    }

    private string? ScopedActor()
    {
        if (!user.IsAuthenticated() || string.IsNullOrWhiteSpace(_tenantId) ||
            !string.Equals(_tenantId, db.TenantInfo?.Id, StringComparison.Ordinal) ||
            !string.Equals(_tenantId, user.GetTenant(), StringComparison.Ordinal))
            return null;
        var actor = user.GetUserId();
        return actor == Guid.Empty ? null : actor.ToString();
    }

    private Task<WorkspaceRow?> LoadAsync(CancellationToken ct) =>
        db.Workspaces.SingleOrDefaultAsync(row => row.TenantId == _tenantId && row.UnitId == _unit, ct);

    private static Workspace Decode(WorkspaceRow? row) => row is null
        ? new Workspace()
        : JsonSerializer.Deserialize<Workspace>(row.Payload) ?? throw new JsonException();

    internal async Task<IResult> FieldAccessAsync(CancellationToken ct)
    {
        var actor = ScopedActor();
        if (actor is null || !await AllowedAsync(GeoPermissions.Inspect, ct).ConfigureAwait(false)
            || !await AllowedAsync(GeoPermissions.Export, ct).ConfigureAwait(false)) return Results.Forbid();
        return Results.Ok(new { tenant = _tenantId, actor, unit = request?.Unit ?? "" });
    }

    internal async Task<IResult> ReadAsync(CancellationToken ct)
    {
        if (ScopedActor() is null || !await AllowedAsync(GeoPermissions.View, ct).ConfigureAwait(false)) return Results.Forbid();
        var row = await LoadAsync(ct).ConfigureAwait(false);
        return Results.Ok(new { revision = row?.Revision ?? 0, data = Decode(row) });
    }

    internal async Task<IResult> ExportAsync(string? condition, CancellationToken ct, string? category = null, string? q = null)
    {
        if (ScopedActor() is null || !await AllowedAsync(GeoPermissions.Export, ct).ConfigureAwait(false)) return Results.Forbid();
        if (category?.Length > 80 || q?.Length > 140) return Results.BadRequest();
        if (condition is not (null or "good" or "repair" or "unknown")) return Results.BadRequest();
        var row = await LoadAsync(ct).ConfigureAwait(false);
        return Results.Json(Decode(row).Export(condition, category, q), contentType: "application/geo+json");
    }

    private static IResult? Replay(UpdateWorkspace? inspection, string actor, WorkspaceRow? row, Workspace state)
    {
        if (inspection?.RequestId is not Guid key || state.Inspections.Find(i => i.RequestId == key) is not { } previous)
            return null;
        if (previous.Author != actor || previous.AssetId != inspection.Id || previous.Condition != inspection.Condition
            || previous.Note != inspection.Note?.Trim() || previous.Attachment != inspection.Attachment)
            return Results.Conflict();
        return Results.Ok(new { revision = row!.Revision, data = state });
    }

    internal async Task<IResult> ApplyAsync(long revision, Func<Workspace, string, bool>? edit, CancellationToken ct, string permission = GeoPermissions.Manage,
        UpdateWorkspace? inspection = null, ImportWorkspace? batch = null)
    {
        var actor = ScopedActor();
        if (actor is null || string.IsNullOrWhiteSpace(_tenantId) || !await AllowedAsync(permission, ct).ConfigureAwait(false)) return Results.Forbid();
        var row = await LoadAsync(ct).ConfigureAwait(false);
        var state = Decode(row);
        if (Replay(inspection, actor, row, state) is { } replay) return replay;
        if ((row?.Revision ?? 0) != revision) return Results.Conflict();
        if (inspection?.Attachment is Guid fileId)
        {
            if (mediator is null || !state.Assets.Exists(a => a.Id == inspection.Id)) return Results.Forbid();
            var file = await mediator.Send(new GetFileMetadataQuery(fileId), ct).ConfigureAwait(false);
            if (file.OwnerType != "GeoAsset" || file.OwnerId != inspection.Id || file.CreatedByUserId != actor ||
                file.Visibility != Visibility.Private || file.Status != FileAssetStatus.Available ||
                file.ContentType is not ("image/jpeg" or "image/png") || file.SizeBytes is < 16 or > 5_242_880)
                return Results.UnprocessableEntity();
        }
        if (batch is not null)
        {
            int invalidRow = state.Import(batch.Collection, actor);
            if (invalidRow != 0) return Results.UnprocessableEntity(new { invalidRow });
        }
        else if (edit is null || !edit(state, actor)) return Results.UnprocessableEntity();
        var payload = JsonSerializer.Serialize(state);
        if (payload.Length > 4_000_000) return Results.UnprocessableEntity();
        if (row is null)
        {
            row = new WorkspaceRow { UnitId = _unit, TenantId = _tenantId, Payload = payload };
            db.Workspaces.Add(row);
        }
        row.Payload = payload;
        row.Revision++;
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { row.Revision, data = state });
        }
        catch (DbUpdateConcurrencyException)
        {
            if (inspection?.RequestId is null) return Results.Conflict();
            // A simultaneous retry can race the first commit. Only acknowledge an identical persisted visit.
            db.Entry(row).State = EntityState.Detached;
            var committed = await LoadAsync(ct).ConfigureAwait(false);
            return Replay(inspection, actor, committed, Decode(committed)) ?? Results.Conflict();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two sessions attempted the first insert for this tenant.
            return Results.Conflict();
        }
    }
}
