using GhaylGeo.Modules.Files.Contracts.v1.DTOs;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Modules.Identity.Domain;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using Microsoft.AspNetCore.Identity;

using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Integration.Tests.Tests.Geo;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class GeoWorkspaceHttpTests(GhaylWebApplicationFactory factory)
{
    private const string Prefix = "/api/v1/geo";
    private readonly GhaylWebApplicationFactory _factory = factory;
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task Field_access_requires_all_three_current_unit_grants()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await OrganizationScenario.UnitAsync(admin, await OrganizationScenario.TypeAsync(admin));
        var grants = new[] { "Permissions.Geo.Workspace.View", "Permissions.Geo.Workspace.Inspect", "Permissions.Geo.Workspace.Export" };
        var (userId, email) = await new OrganizationScenario(_factory).CreateUserAsync(admin, grants);
        using var member = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var endpoint = $"{Prefix}/field-access?unit={unit}";
        var last = Guid.Empty;
        foreach (var permission in grants)
        {
            (await member.GetAsync(endpoint)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            last = await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/grants",
                new { id = unit, userId, permission, includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1) });
        }
        var allowed = await member.GetFromJsonAsync<JsonElement>(endpoint);
        allowed.GetProperty("actor").GetGuid().ShouldBe(userId);
        allowed.GetProperty("unit").GetGuid().ShouldBe(unit);
        allowed.GetProperty("tenant").GetString().ShouldBe(TestConstants.RootTenantId);
        (await admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{last}/revoke", null)).EnsureSuccessStatusCode();
        (await member.GetAsync(endpoint)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await member.GetAsync($"{Prefix}/workspace?unit={unit}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Unit_import_private_photo_retry_and_revocation()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await OrganizationScenario.UnitAsync(admin, await OrganizationScenario.TypeAsync(admin));
        var scope = $"?unit={unit}";
        const string view = "Permissions.Geo.Workspace.View";
        var (userId, email) = await new OrganizationScenario(_factory).CreateUserAsync(admin, view);
        using var viewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var read = Prefix + "/workspace" + scope;
        var field = Prefix + "/field-access" + scope;
        (await admin.GetAsync(field)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await viewer.GetAsync(field)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await viewer.GetAsync(read)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var grant = await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/grants",
            new { id = unit, userId, permission = view, includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddMinutes(-1) });
        (await viewer.GetAsync(read)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await viewer.GetAsync(field)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var code = Guid.NewGuid().ToString("N");
        var feature = new { type = "Feature", properties = new { code, label = "مرفق", category = "Facilities" },
            geometry = new { type = "Point", coordinates = new[] { 58.4059m, 23.588m } } };
        var batch = new { revision = 0, collection = new { type = "FeatureCollection", features = new[] { feature, feature } } };
        var import = Prefix + "/import" + scope;
        (await viewer.PostAsJsonAsync(import, batch)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var invalid = await admin.PostAsJsonAsync(import, batch);
        invalid.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("invalidRow").GetInt32().ShouldBe(2);
        var saved = await admin.PostAsJsonAsync(import, new { revision = 0, collection = new { type = "FeatureCollection", features = new[] { feature } } });
        saved.EnsureSuccessStatusCode();
        var id = (await saved.DeserializeAsync<JsonElement>()).GetProperty("data").GetProperty("assets")[0].GetProperty("id").GetGuid();
        (await admin.GetStringAsync(Prefix + "/workspace")).ShouldNotContain(code);
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAFUlEQVQI12NkYPjPwMDAwMDAxAADABErAQPyz1XMAAAAAElFTkSuQmCC");
        const string files = "/api/v1/files";
        if (Environment.GetEnvironmentVariable("Geo__EvidenceScanner") is { Length: > 0 } engine)
            _factory.Services.GetRequiredService<IConfiguration>()["Geo:EvidenceScanner"].ShouldBe(engine);
        var photo = new { ownerType = "GeoAsset", ownerId = id, fileName = "point.png", contentType = "image/png",
            sizeBytes = bytes.Length, visibility = 1, category = "Image" };
        (await viewer.PostAsJsonAsync(files + "/upload-url", photo)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsJsonAsync(files + "/upload-url", photo with { visibility = 0 })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var raw = new HttpClient();
        async Task<Guid> Upload(byte[] body, HttpStatusCode expected)
        {
            var response = await admin.PostAsJsonAsync(files + "/upload-url", photo with { sizeBytes = body.Length });
            response.EnsureSuccessStatusCode();
            var ticket = await response.DeserializeAsync<PresignedUploadResponse>();
            using var content = new ByteArrayContent(body);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            (await raw.PutAsync(ticket.UploadUrl, content)).EnsureSuccessStatusCode();
            (await admin.PostAsync($"{files}/{ticket.FileAssetId}/finalize", null)).StatusCode.ShouldBe(expected);
            if (expected == HttpStatusCode.OK)
            {
                // A stale writer can still PUT to the staging key. The approved copy must stay unchanged.
                using var stale = new ByteArrayContent(new byte[body.Length]);
                stale.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                (await raw.PutAsync(ticket.UploadUrl, stale)).EnsureSuccessStatusCode();
            }
            return ticket.FileAssetId;
        }
        await Upload(new byte[bytes.Length], HttpStatusCode.BadRequest);
        await Upload(bytes[..^1], HttpStatusCode.BadRequest);
        await Upload(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAC3RFWHRDb21tZW50AEdQU7mGBZEAAAAVSURBVAjXY2Rg+M/AwMDAwMDEAAMAESsBA/LPVcwAAAAASUVORK5CYII="), HttpStatusCode.BadRequest);
        var attachment = await Upload(bytes, HttpStatusCode.OK);
        var url = $"{files}/{attachment}/evidence";
        (await viewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await viewer.GetAsync($"{files}/{attachment}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await admin.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var command = new { revision = 1, id, requestId = Guid.NewGuid(), condition = "repair", note = "فحص", attachment };
        var update = Prefix + "/update" + scope;
        (await viewer.PostAsJsonAsync(update, command)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var foreignUnit = await OrganizationScenario.UnitAsync(admin, await OrganizationScenario.TypeAsync(admin));
        using var foreign = await admin.PostAsJsonAsync($"{Prefix}/manage?unit={foreignUnit}",
            new { revision = 0, code = "Wrong", label = "Other", category = "Site", longitude = 58, latitude = 23 });
        foreign.EnsureSuccessStatusCode();
        var foreignId = (await foreign.DeserializeAsync<JsonElement>()).GetProperty("data").GetProperty("assets")[0].GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"{Prefix}/update?unit={foreignUnit}", command with { id = foreignId }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var attempts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => admin.PostAsJsonAsync(update, command)));
        foreach (var attempt in attempts) attempt.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync(update, command)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync(update, command with { note = "changed" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var state = await viewer.GetFromJsonAsync<JsonElement>(read);
        state.GetProperty("data").GetProperty("inspections").GetArrayLength().ShouldBe(1);
        var export = Prefix + "/export" + scope + "&category=Facilities&condition=repair&q=مرفق";
        var output = await admin.GetStringAsync(export);
        output.ShouldContain(code);
        output.ShouldNotContain(attachment.ToString());
        (await admin.GetStringAsync(export + "x")).ShouldNotContain(code);
        var move = new { id, revision = 2, longitude = 59m, latitude = 23m, reason = "Verified position" };
        var relocate = Prefix + "/relocate" + scope;
        (await viewer.PostAsJsonAsync(relocate, move)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsJsonAsync(relocate, move)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync(relocate, move with { latitude = 24m })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var moved = await viewer.GetFromJsonAsync<JsonElement>(read);
        moved.GetProperty("data").GetProperty("changes")[0].GetProperty("previousLongitude").GetDecimal().ShouldBe(58.4059m);
        (await viewer.GetAsync($"{files}/{attachment}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var download = await viewer.GetAsync(url);
        download.EnsureSuccessStatusCode();
        download.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await download.Content.ReadAsByteArrayAsync()).ShouldBe(bytes);
        (await viewer.GetAsync($"{files}/{attachment}")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{grant}/revoke", null)).EnsureSuccessStatusCode();
        (await viewer.GetAsync(read)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await viewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await viewer.GetAsync($"{files}/{attachment}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await admin.GetByteArrayAsync(url)).ShouldBe(bytes);
    }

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
