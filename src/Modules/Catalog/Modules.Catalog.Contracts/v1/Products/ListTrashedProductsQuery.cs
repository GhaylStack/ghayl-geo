using GhaylGeo.Framework.Shared.Persistence;
using GhaylGeo.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Catalog.Contracts.v1.Products;

public sealed record ListTrashedProductsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<ProductDto>>;
