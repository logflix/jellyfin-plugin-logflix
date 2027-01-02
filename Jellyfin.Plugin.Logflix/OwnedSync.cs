using System.Collections.Immutable;

namespace Jellyfin.Plugin.Logflix;

/// <summary>
/// Marks what is in the user's libraries as owned on Logflix. It sends each item once, so that a mark they remove there
/// does not come back. Users who did not turn it on have none.
/// </summary>
public record OwnedSync
{
    /// <summary>Whether it runs as soon as Logflix can be reached.</summary>
    public bool IsDue { get; init; } = true;

    /// <summary>The items that Logflix took.</summary>
    public ImmutableHashSet<Guid> Sent { get; init; } = [];
}
