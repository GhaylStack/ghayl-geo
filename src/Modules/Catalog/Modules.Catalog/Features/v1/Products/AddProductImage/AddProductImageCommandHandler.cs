using GhaylGeo.Framework.Core.Exceptions;
using GhaylGeo.Modules.Catalog.Contracts.Dtos;
using GhaylGeo.Modules.Catalog.Contracts.v1.Products.AddProductImage;
using GhaylGeo.Modules.Catalog.Data;
using GhaylGeo.Modules.Catalog.Localization;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylGeo.Modules.Catalog.Features.v1.Products.AddProductImage;

public sealed class AddProductImageCommandHandler(CatalogDbContext dbContext)
    : ICommandHandler<AddProductImageCommand, ProductImageDto>
{
    public async ValueTask<ProductImageDto> Handle(AddProductImageCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var product = await dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == command.ProductId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Product {command.ProductId} not found.")
                .Localized<CatalogResources>("Catalog.ProductNotFound", command.ProductId);

        var image = product.AddImage(command.FileAssetId, command.Url);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ProductImageDto(image.Id, image.FileAssetId, image.Url, image.IsThumbnail, image.SortOrder, image.CreatedAtUtc);
    }
}
