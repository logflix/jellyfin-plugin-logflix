using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using NSubstitute;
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

    [Fact]
    public void MarksOnlyWhatIsUnplayedAndSaysThatItIsAnImport()
    {
        var user = new User("alice", "test", "test");
        var day = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var (users, library, userData) = (Substitute.For<IUserManager>(), Substitute.For<ILibraryManager>(), Substitute.For<IUserDataManager>());
        users.GetUserById(user.Id).Returns(user);
        Guid Add(UserItemData data)
        {
            var movie = new Movie { Id = Guid.NewGuid() };
            library.GetItemById(movie.Id).Returns(movie);
            userData.GetUserData(user, movie).Returns(data);
            return movie.Id;
        }

        var stopped = new UserItemData { Key = "1", PlaybackPositionTicks = 5, LastPlayedDate = day.UtcDateTime.AddDays(2) };
        var undated = new UserItemData { Key = "2" };
        var played = new UserItemData { Key = "3", Played = true, PlayCount = 3 };
        Play[] plays = [new(Add(stopped), day), new(Add(undated), null), new(Add(played), day), new(Guid.NewGuid(), day)];

        new UserLibrary(users, library, userData).MarkPlayed(user.Id, plays, TestContext.Current.CancellationToken);

        Assert.Equal((true, 1, 0L, day.UtcDateTime.AddDays(2)), (stopped.Played, stopped.PlayCount, stopped.PlaybackPositionTicks, stopped.LastPlayedDate!.Value));
        Assert.True(undated.Played);
        Assert.Null(undated.LastPlayedDate);
        Assert.Equal(3, played.PlayCount);
        var reasons = userData.ReceivedCalls().Where(call => call.GetMethodInfo().Name == nameof(IUserDataManager.SaveUserData)).Select(call => call.GetArguments()[3]);
        Assert.Equal([UserDataSaveReason.Import, UserDataSaveReason.Import], reasons);
    }
}
