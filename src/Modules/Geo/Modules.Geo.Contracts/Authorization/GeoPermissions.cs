using GhaylGeo.Framework.Shared.Constants;

namespace GhaylGeo.Modules.Geo.Contracts.Authorization;

public static class GeoPermissions
{
    public const string Resource = "Geo.Workspace";
    public const string View = $"Permissions.{Resource}.View";
    public const string Manage = $"Permissions.{Resource}.Manage";
    public const string Inspect = $"Permissions.{Resource}.Inspect";
    public const string Export = $"Permissions.{Resource}.Export";

    public static IReadOnlyList<GhaylPermission> All { get; } =
    [
        new("View Geo workspace", "View", Resource),
        new("Manage Geo workspace", "Manage", Resource),
        new("Inspect Geo workspace", "Inspect", Resource),
        new("Export Geo workspace", "Export", Resource)
    ];
}
