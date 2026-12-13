using Finbuckle.MultiTenant;
using System.Security.Claims;
using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Framework.Shared.Persistence;
using GhaylGeo.Modules.Geo.Data;
using GhaylGeo.Modules.Geo.Features.v1;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Geo.Tests;

public sealed class IsolationTests
{
    [Fact]
    public async Task Tenant_filters_and_revision_checks_prevent_lost_updates()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(ct);
        var options = new DbContextOptionsBuilder<GeoDbContext>().UseSqlite(connection).Options;
        var environment = Substitute.For<IHostEnvironment>();
        var settings = Options.Create(new DatabaseOptions());
        var tenant = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        tenant.MultiTenantContext.Returns(new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("a", "a")));
        var other = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        other.MultiTenantContext.Returns(new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("b", "b")));

        await using var first = new GeoDbContext(tenant, options, settings, environment);
        await first.Database.EnsureCreatedAsync(ct);
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var service = new WorkspaceService(first, tenant, http);
        var unauthorized = await service.ApplyAsync(0, (_, _) => true, ct);
        Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(unauthorized);
        http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "test"), new Claim("tenant", "a")], "test"));
        await service.ApplyAsync(0, (_, _) => true, ct);
        Assert.Equal(1L, (await first.Workspaces.SingleAsync(ct)).Revision);

        await using var second = new GeoDbContext(other, options, settings, environment);
        Assert.False(await second.Workspaces.AnyAsync(ct));
        var wrong = new WorkspaceService(second, other, http);
        Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(await wrong.ReadAsync(ct));
        Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(
            await wrong.ApplyAsync(0, (_, _) => true, ct));
        Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(await wrong.ExportAsync(null, ct));
        Assert.False(await second.Workspaces.AnyAsync(ct));
        var original = http.HttpContext.User;
        http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "test"), new Claim("tenant", "b")], "test"));
        var stale = await wrong.ApplyAsync(1, (_, _) => true, ct);
        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(stale).StatusCode);
        Assert.False(await second.Workspaces.AnyAsync(ct));

        http.HttpContext.User = original;
        await using var concurrent = new GeoDbContext(tenant, options, settings, environment);
        var old = await concurrent.Workspaces.SingleAsync(ct);
        await service.ApplyAsync(1, (_, _) => true, ct);
        old.Revision++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => concurrent.SaveChangesAsync(ct));
    }
}
