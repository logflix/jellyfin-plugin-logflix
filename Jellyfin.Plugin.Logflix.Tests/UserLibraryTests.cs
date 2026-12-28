using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public class UserLibraryTests
{
    [Fact]
    public void TitlesPlayedWithinAMinuteWereMarkedByHand()
    {
        var evening = new DateTimeOffset(2026, 12, 28, 20, 0, 0, TimeSpan.FromHours(-3));
        DateTimeOffset?[] played = [null, evening, evening.AddMinutes(25), evening.AddMinutes(25).AddSeconds(1), evening.AddMinutes(25).AddSeconds(2), evening.AddMinutes(50)];

        var plays = UserLibrary.WithoutClicks([.. played.Select(at => new Play(Guid.NewGuid(), at))]);

        Assert.Equal([null, evening, null, null, null, evening.AddMinutes(50)], plays.Select(play => play.At));
    }
}
