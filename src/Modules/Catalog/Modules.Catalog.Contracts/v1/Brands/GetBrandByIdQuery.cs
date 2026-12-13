using GhaylGeo.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
