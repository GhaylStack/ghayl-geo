using System.Diagnostics;
using System.Net;
using GhaylGeo.Framework.Core.Context;
using GhaylGeo.Framework.Core.Exceptions;
using GhaylGeo.Framework.Eventing.Abstractions;
using GhaylGeo.Framework.Quota;
using GhaylGeo.Framework.Shared.Quota;
using GhaylGeo.Framework.Storage.Services;
using GhaylGeo.Modules.Files.Contracts.Events;
using GhaylGeo.Modules.Files.Contracts.v1.Commands;
using GhaylGeo.Modules.Files.Contracts.v1.DTOs;
using GhaylGeo.Modules.Files.Data;
using GhaylGeo.Modules.Files.Domain;
using GhaylGeo.Modules.Files.Features.v1.Internal;
using GhaylGeo.Modules.Files.Localization;
using GhaylGeo.Modules.Files.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GhaylGeo.Modules.Files.Features.v1.FinalizeUpload;

public sealed partial class FinalizeUploadCommandHandler(
    FilesDbContext db,
    IStorageService storage,
    IFileScanner scanner,
    IQuotaService quotas,
    IOutboxWriter outbox,
    ICurrentUser currentUser,
    FileStorageRelocator relocator,
    ILogger<FinalizeUploadCommandHandler> logger,
    FileAccessPolicyRegistry? policies = null)
    : ICommandHandler<FinalizeUploadCommand, FileAssetDto>
{
    public async ValueTask<FileAssetDto> Handle(FinalizeUploadCommand cmd, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        var tenantId = currentUser.GetTenant() ?? throw new UnauthorizedException("invalid tenant")
            .Localized("Error.InvalidTenant");
        var userId = currentUser.GetUserId().ToString();

        var asset = await db.FileAssets
            .FirstOrDefaultAsync(f => f.Id == cmd.FileAssetId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("file not found").Localized<FilesResources>("Files.FileNotFound");

        if (!string.Equals(asset.CreatedByUserId, userId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("not your pending file").Localized<FilesResources>("Files.NotYourPendingFile");
        }
        if (policies?.Resolve(asset.OwnerType) is { RequiresPrivateFiles: true } policy &&
            !await policy.CanAttachAsync(asset.OwnerId, userId, cancellationToken).ConfigureAwait(false))
            throw new ForbiddenException();
        if (asset.Status != FileAssetStatus.PendingUpload)
        {
            throw new CustomException("file already finalized", (IEnumerable<string>?)null, HttpStatusCode.Conflict)
                .Localized<FilesResources>("Files.AlreadyFinalized");
        }

        var head = await storage.HeadObjectAsync(asset.StorageKey, cancellationToken).ConfigureAwait(false)
            ?? throw new CustomException("upload not received", (IEnumerable<string>?)null, HttpStatusCode.Conflict)
                .Localized<FilesResources>("Files.UploadNotReceived");

        // Allow declared+1% slack (S3 may differ slightly on multipart). Reject larger sizes.
        var maxAllowed = asset.SizeBytes + Math.Max(1024L, asset.SizeBytes / 100);
        if (head.SizeBytes > maxAllowed)
        {
            await storage.RemoveAsync(asset.StorageKey, cancellationToken).ConfigureAwait(false);
            db.FileAssets.Remove(asset);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            throw new CustomException(
                $"uploaded size ({head.SizeBytes}) exceeds declared ({asset.SizeBytes})",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest)
                .Localized<FilesResources>("Files.UploadedSizeExceedsDeclared", head.SizeBytes, asset.SizeBytes);
        }

        if (!string.Equals(head.ContentType, asset.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            await storage.RemoveAsync(asset.StorageKey, cancellationToken).ConfigureAwait(false);
            db.FileAssets.Remove(asset);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            throw new CustomException(
                "uploaded content-type mismatch",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest)
                .Localized<FilesResources>("Files.ContentTypeMismatch");
        }

        string? stagingKey = null;
        if (policies?.Resolve(asset.OwnerType) is Contracts.IFileContentPolicy content)
        {
            // A signed PUT can remain valid after finalization. Validate a server-only copy and
            // reference that exact key, never the client-writable staging location.
            stagingKey = asset.StorageKey;
            var sealedKey = StorageKeyBuilder.Build(tenantId, asset.OwnerType, asset.Id,
                Guid.NewGuid().ToString("N") + Path.GetExtension(asset.FileName), DateTimeOffset.UtcNow, Visibility.Private);
            await storage.CopyAsync(stagingKey, sealedKey, cancellationToken).ConfigureAwait(false);
            var file = await storage.DownloadAsync(sealedKey, cancellationToken).ConfigureAwait(false)
                ?? throw new CustomException("Missing upload", (IEnumerable<string>?)null, HttpStatusCode.Conflict);
            await using var stream = file.Stream;
            if (file.ContentType != asset.ContentType || file.ContentLength != head.SizeBytes || head.SizeBytes != asset.SizeBytes ||
                !await content.AcceptAsync(asset.ContentType, head.SizeBytes, stream, cancellationToken).ConfigureAwait(false))
            {
                await storage.RemoveAsync(sealedKey, cancellationToken).ConfigureAwait(false);
                await storage.RemoveAsync(stagingKey, cancellationToken).ConfigureAwait(false);
                db.FileAssets.Remove(asset);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                throw new CustomException("Invalid file", (IEnumerable<string>?)null, HttpStatusCode.BadRequest)
                    .Localized<FilesResources>("Files.ContentTypeMismatch");
            }
            asset.RelocateStorage(sealedKey);
        }

        var scanResult = await scanner.ScanAsync(asset.StorageKey, cancellationToken).ConfigureAwait(false);
        asset.MarkAvailable(head.SizeBytes, scanResult);

        // Debit quota with the actual bytes. Refunded on hard purge by PurgeDeletedFilesJob.
        await quotas.RecordAsync(tenantId, QuotaResource.StorageBytes, head.SizeBytes, cancellationToken).ConfigureAwait(false);

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (stagingKey is not null)
        {
            try { await storage.RemoveAsync(stagingKey, cancellationToken).ConfigureAwait(false); }
            catch (Exception ex) when (ex is not OperationCanceledException) { LogCleanupDeferred(logger, ex, asset.Id); }
        }

        var correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString();

        // Outbox rather than the bus: a crash between the SaveChanges above and delivery would
        // otherwise leave the file marked available with no consumer ever told about it.
        await outbox.AddAsync(new FileFinalizedIntegrationEvent(
            Id: Guid.NewGuid(),
            OccurredOnUtc: DateTime.UtcNow,
            TenantId: tenantId,
            CorrelationId: correlationId,
            Source: "Files",
            FileAssetId: asset.Id,
            OwnerType: asset.OwnerType,
            OwnerId: asset.OwnerId,
            ContentType: asset.ContentType,
            SizeBytes: asset.SizeBytes,
            FinalStatus: (int)asset.Status), cancellationToken).ConfigureAwait(false);

        // Uploads presigned before visibility lived in the key (#1410) finalize at a key without a
        // visibility root; move them now so a public file is actually readable under public/.
        if (asset.Status == FileAssetStatus.Available
            && !StorageKeyBuilder.IsUnderVisibilityRoot(asset.StorageKey, asset.Visibility))
        {
            asset = await TryMoveUnderVisibilityRootAsync(asset, cancellationToken).ConfigureAwait(false);
        }

        return FileAssetMapper.ToDto(asset);
    }

    // Best-effort: the finalize above is already committed, so a failed move must not turn into an error
    // for a file that is Available (a retried finalize would only get 409). The file stays at its legacy
    // key: a public one is moved by MigrateLegacyPublicFileKeysJob on its next run; a private one stays
    // there, which is safe because no bucket policy grants anonymous read outside public/*.
    private async Task<FileAsset> TryMoveUnderVisibilityRootAsync(FileAsset asset, CancellationToken cancellationToken)
    {
        try
        {
            return await relocator.ApplyAsync(
                asset.Id,
                a => a.Status == FileAssetStatus.Available
                    && !StorageKeyBuilder.IsUnderVisibilityRoot(a.StorageKey, a.Visibility),
                cancellationToken).ConfigureAwait(false) ?? asset;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogMoveDeferred(logger, ex, asset.Id, asset.StorageKey);
            return asset;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unable to remove staging object for {FileAssetId}")]
    private static partial void LogCleanupDeferred(ILogger logger, Exception exception, Guid fileAssetId);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "[Files] finalized file {FileAssetId} but could not move it from legacy key {StorageKey}; it stays there until the legacy-key migration moves it")]
    private static partial void LogMoveDeferred(ILogger logger, Exception exception, Guid fileAssetId, string storageKey);
}
