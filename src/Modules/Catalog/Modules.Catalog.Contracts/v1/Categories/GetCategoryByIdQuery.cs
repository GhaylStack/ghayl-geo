using GhaylGeo.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Catalog.Contracts.v1.Categories;

public sealed record GetCategoryByIdQuery(Guid CategoryId) : IQuery<CategoryDto>;
