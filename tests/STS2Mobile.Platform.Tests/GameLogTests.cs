namespace STS2Mobile.Platform.Tests;

public sealed class GameLogTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("game-log-").FullName;
    public void Dispose() => Directory.Delete(_root, true);

    private string Shared => Path.Combine(_root, "shared");

    [Fact]
    public void NoLogFromTheLaunchBeforeHasNothingToShare()
    {
        Assert.False(GameLog.HasLastLaunch(_root));
        Assert.Null(GameLog.CopyForSharing(_root, Shared));
    }

    [Fact]
    public void TheCopyIsNamedForTheLaunchAndReplacesAnEarlierCopy()
    {
        string log = Path.Combine(_root, GameLog.LastLaunchFile);
        File.WriteAllText(log, "first");
        File.SetLastWriteTime(log, new DateTime(2026, 11, 24, 9, 5, 0));
        GameLog.CopyForSharing(_root, Shared);
        File.WriteAllText(log, "second");
        File.SetLastWriteTime(log, new DateTime(2026, 11, 25, 14, 30, 0));

        string copy = GameLog.CopyForSharing(_root, Shared)!;

        Assert.Equal("game-log-2026-11-25-1430.txt", Path.GetFileName(copy));
        Assert.Equal("second", File.ReadAllText(copy));
        Assert.Equal([copy], Directory.GetFiles(Shared));
    }
}
