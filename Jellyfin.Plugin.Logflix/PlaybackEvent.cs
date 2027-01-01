using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Something a user did, in the shape Logflix expects.</summary>
public record PlaybackEvent
{
    public const string Finished = "finished";
    public const string Stopped = "stopped";
    public const string Favorite = "favorite";
    public const string MarkedPlayed = "markedPlayed";
    public const string Imported = "imported";
    public const string ImportPreview = "importPreview";
    public const string Owned = "owned";

    /// <summary>Pairs the event with its answer.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public required string Type { get; init; }

    public required MediaItem Item { get; init; }

    /// <summary>What the plugin calls the title in the user's status. Logflix does not get it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }

    /// <summary>When it happened, in the server's local time: Logflix takes the diary's day from it. Null for an import without a date, and for what is in a library.</summary>
    public required DateTimeOffset? At { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? PositionSeconds { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? RuntimeSeconds { get; init; }
}

/// <summary>A movie or show by its TMDB ID, or an episode by its show's and its numbers.</summary>
public record MediaItem
{
    public required string MediaType { get; init; }

    public int? TmdbId { get; init; }

    public int? ShowTmdbId { get; init; }

    public string? ShowImdbId { get; init; }

    public string? ShowTvdbId { get; init; }

    public int? SeasonNumber { get; init; }

    public int? EpisodeNumber { get; init; }

    public string? ImdbId { get; init; }

    public string? TvdbId { get; init; }
}
