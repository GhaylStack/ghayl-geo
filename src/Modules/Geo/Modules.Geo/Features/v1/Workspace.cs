namespace GhaylGeo.Modules.Geo.Features.v1;

internal sealed record ManageWorkspace(long Revision, string Code, string Label, string Category,
    decimal? Longitude, decimal? Latitude);
internal sealed record UpdateWorkspace(long Revision, Guid Id, string Condition, string Note);
internal sealed record Asset(Guid Id, string Code, string Label, string Category, decimal Longitude, decimal Latitude);
internal sealed record Inspection(Guid AssetId, string Condition, string Note, string Author, DateTimeOffset Recorded);

internal sealed class Workspace
{
    public List<Asset> Assets { get; init; } = [];
    public List<Inspection> Inspections { get; init; } = [];

    private static bool Valid(string? value, int limit) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Contains('\0');

    internal bool Manage(ManageWorkspace command, string actor)
    {
        if (Assets.Count >= 1000 || string.IsNullOrWhiteSpace(actor) ||
            !Valid(command.Code, 40) || !Valid(command.Label, 140) || !Valid(command.Category, 80) ||
            command.Longitude is not (>= -180 and <= 180) || command.Latitude is not (>= -90 and <= 90))
            return false;
        string code = command.Code.Trim();
        if (Assets.Exists(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))) return false;
        Assets.Add(new(Guid.NewGuid(), code, command.Label.Trim(), command.Category.Trim(),
            command.Longitude.Value, command.Latitude.Value));
        return true;
    }

    internal bool Update(UpdateWorkspace command, string actor)
    {
        if (Inspections.Count >= 3000 || string.IsNullOrWhiteSpace(actor) ||
            !Assets.Exists(x => x.Id == command.Id) || command.Condition is not ("good" or "repair") ||
            !Valid(command.Note, 300)) return false;
        Inspections.Add(new(command.Id, command.Condition, command.Note.Trim(), actor, DateTimeOffset.UtcNow));
        return true;
    }

    internal object Export(string? condition)
    {
        var latest = Inspections.GroupBy(x => x.AssetId).ToDictionary(g => g.Key, g => g.Last().Condition);
        return new
        {
            type = "FeatureCollection",
            features = Assets
                .Where(x => condition is null || latest.GetValueOrDefault(x.Id, "unknown") == condition)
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
