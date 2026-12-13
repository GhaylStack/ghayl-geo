using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Modules.Identity.Domain;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using Microsoft.AspNetCore.Identity;

using System.Text.Json;

namespace Integration.Tests.Tests.Geo;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class GeoWorkspaceHttpTests(GhaylWebApplicationFactory factory)
{
    private const string Prefix = "/api/v1/geo";
    private readonly GhaylWebApplicationFactory _factory = factory;
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task Persisted_workspace_requires_grants_and_never_crosses_tenants()
    {
        using var anonymous = _factory.CreateClient();
        anonymous.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        var unauthorized = await anonymous.GetAsync(Prefix + "/workspace");
        unauthorized.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var admin = await _auth.CreateRootAdminClientAsync();
        var before = await admin.GetFromJsonAsync<JsonElement>(Prefix + "/workspace");
        long revision = before.GetProperty("revision").GetInt64();
        var code = Guid.NewGuid().ToString("N")[..8];
        var command = new { revision, code, label = "مركز مسقط", category = "Public", longitude = 58.4059m, latitude = 23.588m };
        var create = await admin.PostAsJsonAsync(Prefix + "/manage", command);
        create.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stale = await admin.PostAsJsonAsync(Prefix + "/manage", command);
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        using var viewer = await CreateUserClientWithPermissionsAsync("reader", "Permissions.Geo.Workspace.View");
        var persisted = await viewer.GetFromJsonAsync<JsonElement>(Prefix + "/workspace");
        persisted.GetProperty("revision").GetInt64().ShouldBe(revision + 1);
        var record = persisted.GetProperty("data").GetProperty("assets").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == code);
        Guid id = record.GetProperty("id").GetGuid();
        var forbidden = await viewer.PostAsJsonAsync(Prefix + "/manage", command);
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var denied = await viewer.GetAsync(Prefix + "/export");
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var observation = await admin.PostAsJsonAsync(Prefix + "/update",
            new { revision = revision + 1, id, condition = "repair", note = "ملاحظة" });
        observation.StatusCode.ShouldBe(HttpStatusCode.OK);
        var output = await admin.GetStringAsync(Prefix + "/export?condition=repair");
        output.ShouldContain(code);

        var tenant = $"iso-{code}";
        var email = $"admin-{code}@example.com";
        await CreateTenantAsync(admin, tenant, email);
        await TenantProvisioningWait.WaitForProvisioningAsync(admin, tenant);
        using var other = await CreateTenantAdminClientWithRetryAsync(email, TestConstants.DefaultPassword, tenant);
        var isolated = await other.GetFromJsonAsync<JsonElement>(Prefix + "/workspace");
        isolated.GetProperty("revision").GetInt64().ShouldBe(0L);
        isolated.GetProperty("data").GetProperty("assets").GetArrayLength().ShouldBe(0);
        var foreign = await other.PostAsJsonAsync(Prefix + "/update",
            new { revision = 0, id, condition = "good", note = "Foreign" });
        foreign.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var export = await other.GetStringAsync(Prefix + "/export");
        export.ShouldNotContain(code);
    }

    private async Task<HttpClient> CreateUserClientWithPermissionsAsync(string handlePrefix, params string[] permissions)
    {
        using var adminClient = await _auth.CreateRootAdminClientAsync();
        var uniqueId = Guid.NewGuid().ToString("N")[..8];

        var role = await CreateRoleAsync(adminClient, $"GeoRole-{uniqueId}");
        await SetRolePermissionsAsync(adminClient, role.Id, permissions);

        var (email, password, userId) = await CreateActiveUserAsync($"{handlePrefix}-{uniqueId}");
        await AssignRoleAsync(adminClient, userId, role.Name);

        return await _auth.CreateAuthenticatedClientAsync(email, password);
    }

    private static async Task<RoleDto> CreateRoleAsync(HttpClient adminClient, string name)
    {
        var response = await adminClient.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/roles", new
        {
            id = string.Empty,
            name,
            description = "Geo workspace viewer"
        });
        return await response.DeserializeAsync<RoleDto>();
    }

    private static async Task SetRolePermissionsAsync(HttpClient adminClient, string roleId, string[] permissions)
    {
        var response = await adminClient.PutAsJsonAsync(
            $"{TestConstants.IdentityBasePath}/{roleId}/permissions", new
            {
                roleId,
                permissions
            });
        response.StatusCode.ShouldBe(HttpStatusCode.OK,
            $"Set role permissions failed: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task AssignRoleAsync(HttpClient adminClient, string userId, string roleName)
    {
        var response = await adminClient.PostAsJsonAsync(
            $"{TestConstants.IdentityBasePath}/users/{userId}/roles", new
            {
                userId,
                userRoles = new[]
                {
                    new { roleName, enabled = true }
                }
            });
        response.StatusCode.ShouldBe(HttpStatusCode.OK,
            $"Assign role failed: {await response.Content.ReadAsStringAsync()}");
    }

    /// <summary>
    /// Seeds a confirmed + active user directly via UserManager. The Finbuckle tenant context is
    /// set INLINE because it is AsyncLocal; an awaited helper would lose it.
    /// </summary>
    private async Task<(string Email, string Password, string UserId)> CreateActiveUserAsync(string handle)
    {
        const string password = TestConstants.DefaultPassword;
        var email = $"{handle}@example.com";

        using var scope = _factory.Services.CreateScope();

        var tenant = await scope.ServiceProvider
            .GetRequiredService<IMultiTenantStore<AppTenantInfo>>()
            .GetAsync(TestConstants.RootTenantId);
        scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>()
            .MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<GhaylUser>>();
        var user = new GhaylUser
        {
            FirstName = "Geo",
            LastName = "Probe",
            Email = email,
            UserName = handle,
            EmailConfirmed = true,
            IsActive = true,
        };

        var result = await userManager.CreateAsync(user, password);
        result.Succeeded.ShouldBeTrue(
            $"Seeding active user failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        return (email, password, user.Id);
    }

    private async Task<HttpClient> CreateTenantAdminClientWithRetryAsync(
        string email, string password, string tenant, int maxRetries = 30)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                return await _auth.CreateAuthenticatedClientAsync(email, password, tenant);
            }
            catch (HttpRequestException) when (i < maxRetries - 1)
            {
                await Task.Delay(1000);
            }
        }

        return await _auth.CreateAuthenticatedClientAsync(email, password, tenant);
    }

    private static async Task CreateTenantAsync(HttpClient rootClient, string tenantId, string adminEmail)
    {
        var response = await rootClient.PostAsJsonAsync(TestConstants.TenantsBasePath, new
        {
            id = tenantId,
            name = $"Tenant {tenantId}",
            connectionString = (string?)null,
            adminEmail,
            adminPassword = TestConstants.DefaultPassword,
            issuer = $"{tenantId}.issuer"
        });
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.Created, $"Create tenant failed: {body}");
    }
}
