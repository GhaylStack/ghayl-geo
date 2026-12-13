using System.Text.Json;

namespace GhaylGeo.Modules.Geo.Features.v1;

internal sealed record ManageWorkspace(long Revision, string Code, string Label, string Category,
    decimal? Longitude, decimal? Latitude);
internal sealed record RelocateAsset(long Revision, Guid Id, decimal? Longitude, decimal? Latitude, string Reason);
internal sealed record LocationChange(Guid AssetId, decimal PreviousLongitude, decimal PreviousLatitude,
    decimal Longitude, decimal Latitude, string Reason, string Author, DateTimeOffset Recorded);
internal sealed record ImportWorkspace(long Revision, JsonElement Collection);
internal sealed record UpdateWorkspace(long Revision, Guid Id, string Condition, string Note,
    Guid? RequestId = null, Guid? Attachment = null);
internal sealed record Asset(Guid Id, string Code, string Label, string Category, decimal Longitude, decimal Latitude, string? Author = null, DateTimeOffset? Created = null);
internal sealed record Inspection(Guid AssetId, string Condition, string Note, string Author, DateTimeOffset Recorded, Guid? RequestId = null, Guid? Attachment = null);

internal sealed class Workspace
{
    public List<LocationChange> Changes { get; init; } = [];
    public List<Asset> Assets { get; init; } = [];
    public List<Inspection> Inspections { get; init; } = [];

    private static bool Valid(string? value, int limit) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Contains('\0', StringComparison.Ordinal);

    internal bool Manage(ManageWorkspace command, string actor)
    {
        if (Assets.Count >= 1000 || string.IsNullOrWhiteSpace(actor) ||
            !Valid(command.Code, 40) || !Valid(command.Label, 140) || !Valid(command.Category, 80) ||
            command.Longitude is not (>= -180 and <= 180) || command.Latitude is not (>= -90 and <= 90))
            return false;
        string code = command.Code.Trim();
        if (Assets.Exists(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))) return false;
        Assets.Add(new(Guid.NewGuid(), code, command.Label.Trim(), command.Category.Trim(),
            command.Longitude.Value, command.Latitude.Value, actor, DateTimeOffset.UtcNow));
        return true;
    }

    internal bool Relocate(RelocateAsset command, string actor)
    {
        var index = Assets.FindIndex(a => a.Id == command.Id);
        if (index < 0 || Changes.Count >= 1000 || string.IsNullOrWhiteSpace(actor) || !Valid(command.Reason, 300) ||
            command.Longitude is not (>= -180 and <= 180) || command.Latitude is not (>= -90 and <= 90))
            return false;
        var asset = Assets[index];
        if (asset.Longitude == command.Longitude && asset.Latitude == command.Latitude) return false;
        Changes.Add(new(asset.Id, asset.Longitude, asset.Latitude, command.Longitude.Value, command.Latitude.Value,
            command.Reason.Trim(), actor, DateTimeOffset.UtcNow));
        Assets[index] = asset with { Longitude = command.Longitude.Value, Latitude = command.Latitude.Value };
        return true;
    }

    internal int Import(JsonElement collection, string actor)
    {
        static JsonElement Get(JsonElement item, string name) =>
            item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value) ? value : default;
        static string Text(JsonElement item) => item.ValueKind == JsonValueKind.String ? item.GetString()! : string.Empty;
        var features = Get(collection, "features");
        if (Text(Get(collection, "type")) != "FeatureCollection" || features.ValueKind != JsonValueKind.Array
            || features.GetArrayLength() is < 1 or > 1000 || Assets.Count + features.GetArrayLength() > 1000)
            return -1;

        var staged = new Workspace { Assets = [.. Assets] };
        int row = 0;
        foreach (var item in features.EnumerateArray())
        {
            row++;
            var properties = Get(item, "properties");
            var geometry = Get(item, "geometry");
            var xy = Get(geometry, "coordinates");
            if (Text(Get(item, "type")) != "Feature" || Text(Get(geometry, "type")) != "Point"
                || xy.ValueKind != JsonValueKind.Array || xy.GetArrayLength() != 2
                || xy[0].ValueKind != JsonValueKind.Number || xy[1].ValueKind != JsonValueKind.Number
                || !xy[0].TryGetDecimal(out var x) || !xy[1].TryGetDecimal(out var y)
                || !staged.Manage(new(0, Text(Get(properties, "code")), Text(Get(properties, "label")),
                    Text(Get(properties, "category")), x, y), actor)) return row;
        }
        Assets.AddRange(staged.Assets.Skip(Assets.Count));
        return 0;
    }

    internal bool Update(UpdateWorkspace command, string actor)
    {
        if (Inspections.Count >= 3000 || string.IsNullOrWhiteSpace(actor) ||
            !Assets.Exists(x => x.Id == command.Id) || command.Condition is not ("good" or "repair") ||
            command.RequestId == Guid.Empty ||
            (command.RequestId.HasValue && Inspections.Exists(x => x.RequestId == command.RequestId)) ||
            command.Attachment == Guid.Empty ||
            !Valid(command.Note, 300)) return false;
        Inspections.Add(new(command.Id, command.Condition, command.Note.Trim(), actor, DateTimeOffset.UtcNow,
            command.RequestId, command.Attachment));
        return true;
    }

    internal object Export(string? condition, string? category = null, string? q = null)
    {
        var latest = Inspections.GroupBy(x => x.AssetId).ToDictionary(g => g.Key, g => g.Last().Condition);
        return new
        {
            type = "FeatureCollection",
            features = Assets
                .Where(x => condition is null || latest.GetValueOrDefault(x.Id, "unknown") == condition)
                .Where(x => category is null || x.Category == category)
                .Where(x => string.IsNullOrWhiteSpace(q) || x.Code.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)
                    || x.Label.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase))
                .Select(x => new
                {
                    type = "Feature",
                    id = x.Id,
                    geometry = new { type = "Point", coordinates = new[] { x.Longitude, x.Latitude } },
                    properties = new
                    {
                        code = x.Code, label = x.Label, category = x.Category,
                        condition = latest.GetValueOrDefault(x.Id, "unknown")
                    }
                }).ToArray()
        };
    }
}
