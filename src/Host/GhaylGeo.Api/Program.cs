using GhaylGeo.Api;
using GhaylGeo.Framework.Eventing;
using GhaylGeo.Framework.Web;
using GhaylGeo.Framework.Web.Modules;
using GhaylGeo.Modules.Auditing;
using GhaylGeo.Modules.Identity;
using GhaylGeo.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using GhaylGeo.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylGeo.Modules.Multitenancy;
using GhaylGeo.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using GhaylGeo.Modules.Webhooks;
using GhaylGeo.Modules.Billing;
using GhaylGeo.Modules.Geo;
using GhaylGeo.Modules.Catalog;
using GhaylGeo.Modules.Organizations;
using GhaylGeo.Modules.Workflows;
using GhaylGeo.Modules.Reporting;
using GhaylGeo.Modules.Tickets;
using GhaylGeo.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
DevelopmentSettings.AddLocalOverride(builder);

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");

    // Password-reset / confirmation links are built from this; without it those flows can only 500.
    // Absolute http(s) only: on Unix, Uri.TryCreate also accepts "/path" as a file:// URI.
    if (!Uri.TryCreate(config["FrontendOptions:DefaultOrigin"], UriKind.Absolute, out Uri? defaultOrigin)
        || (defaultOrigin.Scheme != Uri.UriSchemeHttp && defaultOrigin.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Missing required configuration 'FrontendOptions:DefaultOrigin' in Production: set it to your dashboard URL, e.g. \"https://app.example.com\".");
    }
}

builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(GhaylGeo.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(GhaylGeo.Modules.Auditing.Persistence.AuditDbContext),
        typeof(GhaylGeo.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(GhaylGeo.Modules.Webhooks.WebhooksModule),
        typeof(GhaylGeo.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(GhaylGeo.Modules.Billing.BillingModule),
        typeof(GhaylGeo.Modules.Geo.Contracts.GeoContractsMarker),
        typeof(GhaylGeo.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(GhaylGeo.Modules.Organizations.Contracts.OrganizationsContractsMarker),
        typeof(GhaylGeo.Modules.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(GhaylGeo.Modules.Reporting.Contracts.ReportingContractsMarker),
        typeof(GhaylGeo.Modules.Geo.GeoModule),
        typeof(GhaylGeo.Modules.Catalog.CatalogModule),
        typeof(GhaylGeo.Modules.Organizations.OrganizationsModule),
        typeof(GhaylGeo.Modules.Workflows.WorkflowsModule),
        typeof(GhaylGeo.Modules.Reporting.ReportingModule),
        typeof(GhaylGeo.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(GhaylGeo.Modules.Tickets.TicketsModule),
        typeof(GhaylGeo.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(GhaylGeo.Modules.Files.FilesModule),
        typeof(GhaylGeo.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(GhaylGeo.Modules.Chat.ChatModule),
        typeof(GhaylGeo.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(GhaylGeo.Modules.Notifications.NotificationsModule)];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(GhaylGeo.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(GeoModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(OrganizationsModule).Assembly,
    typeof(WorkflowsModule).Assembly,
    typeof(ReportingModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(GhaylGeo.Modules.Chat.ChatModule).Assembly,
    typeof(GhaylGeo.Modules.Notifications.NotificationsModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

// The transactional outbox is framework infrastructure with exactly one owner
// (EventingDbContext), so the host registers it once for every module (issue #1349).
builder.Services.AddEventingCore(builder.Configuration);

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<GhaylGeo.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/GhaylGeo.DbMigrator/README.md.

var app = builder.Build();

app.UseHeroMultiTenantDatabases();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("GhaylGeo")
   .AllowAnonymous();
await app.RunAsync();
