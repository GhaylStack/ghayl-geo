using GhaylGeo.Framework.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GhaylGeo.Modules.Geo.Data;

public sealed class GeoDbInitializer(GeoDbContext db) : IDbInitializer
{
    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);

    public Task SeedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
