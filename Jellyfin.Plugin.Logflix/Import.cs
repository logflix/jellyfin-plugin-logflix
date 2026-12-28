using System.Collections.Immutable;

namespace Jellyfin.Plugin.Logflix;

/// <summary>An item the user played before.</summary>
/// <param name="At">When they last played it, or null when Jellyfin does not really know.</param>
public record Play(Guid ItemId, DateTimeOffset? At);

/// <summary>
/// Sends what a user played before. First as a preview, which only asks Logflix what is new there, and once they confirm
/// that, for real. It is kept with their account, so it goes on after a restart.
/// </summary>
public record Import(int Total, ImmutableList<Play> Remaining)
{
    public bool IsPreview { get; init; }

    public bool IsStopped { get; init; }

    /// <summary>What the preview found that Logflix does not have.</summary>
    public ImmutableList<Play> New { get; init; } = [];

    public int Added { get; init; }

    public int Unchanged { get; init; }

    /// <summary>The items that TMDB does not list.</summary>
    public ImmutableList<Guid> NotFound { get; init; } = [];

    public bool IsRunning => !Remaining.IsEmpty;

    public Import Stop() => this with { Remaining = [], IsStopped = true };

    /// <summary>The import of what the preview found, except what is no longer among the user's plays.</summary>
    public Import Confirm(IEnumerable<Play> plays)
    {
        var played = plays.Select(play => play.ItemId).ToHashSet();
        var remaining = New.RemoveAll(play => !played.Contains(play.ItemId));
        return this with { IsPreview = false, Total = remaining.Count, Remaining = remaining, New = [] };
    }

    /// <summary>Takes the plays off that have an answer. One to try again goes last, so that it holds up nothing.</summary>
    /// <param name="sent">The plays of one batch, which are the first remaining ones, with their status. It is null when the item is gone.</param>
    public Import After(IReadOnlyCollection<(Play Play, string? Status)> sent)
    {
        var plays = sent.ToLookup(play => play.Status, play => play.Play);
        return this with
        {
            Remaining = Remaining.RemoveRange(0, sent.Count).AddRange(plays["retry"]),
            New = IsPreview ? New.AddRange(plays["done"]) : New,
            Added = IsPreview ? 0 : Added + plays["done"].Count(),
            Unchanged = Unchanged + plays["unchanged"].Count(),
            NotFound = NotFound.AddRange(plays["unmatched"].Concat(plays["invalid"]).Select(play => play.ItemId)),
        };
    }
}
