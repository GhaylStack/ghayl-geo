using GhaylGeo.Framework.Core.Context;
using GhaylGeo.Framework.Storage.Services;
using GhaylGeo.Modules.Auditing.Contracts;
using GhaylGeo.Modules.Files.Contracts;
using GhaylGeo.Modules.Files.Contracts.v1.DTOs;
using GhaylGeo.Modules.Files.Data;
using GhaylGeo.Modules.Files.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace GhaylGeo.Modules.Files.Features.v1.GetFileDownloadUrl;

internal static class GetPrivateEvidenceEndpoint
{
    internal static RouteHandlerBuilder MapGetPrivateEvidenceEndpoint(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/{id:guid}/evidence", DownloadAsync)
            .NoAuditBody().WithName("DownloadPrivateEvidence").RequireAuthorization();

    private static async Task<IResult> DownloadAsync(Guid id, FilesDbContext db, FileAccessPolicyRegistry policies,
        ICurrentUser user, IStorageService storage, HttpResponse response, CancellationToken ct)
    {
        response.Headers.CacheControl = "private, no-store";
        response.Headers.XContentTypeOptions = "nosniff";
        var file = await db.FileAssets.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, ct).ConfigureAwait(false);
        if (file is null || file.Visibility != Visibility.Private || file.Status != FileAssetStatus.Available ||
            file.SizeBytes is < 16 or > 5_242_880 || policies.Resolve(file.OwnerType) is not IFileContentPolicy policy)
            return Results.NotFound();

        var context = new FileAccessContext(id, file.OwnerType, file.OwnerId, file.CreatedByUserId, (int)file.Visibility);
        if (!await policy.CanDownloadAsync(context, user.GetUserId().ToString(), ct).ConfigureAwait(false))
            return Results.NotFound();

        var obj = await storage.DownloadAsync(file.StorageKey, ct).ConfigureAwait(false);
        if (obj is null) return Results.NotFound();
        await using var stream = obj.Stream;
        if (obj.ContentLength != file.SizeBytes || obj.ContentType != file.ContentType) return Results.NotFound();
        var bytes = new byte[file.SizeBytes];
        await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        // Legacy uploads also have to meet the current image policy.
        using var copy = new MemoryStream(bytes, writable: false);
        if (!await policy.AcceptAsync(file.ContentType, bytes.Length, copy, ct).ConfigureAwait(false))
            return Results.NotFound();
        return Results.File(bytes, file.ContentType, file.ContentType == "image/png" ? "evidence.png" : "evidence.jpg");
    }
}
