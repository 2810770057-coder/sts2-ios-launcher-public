using System.Globalization;

namespace STS2Mobile.Platform;

/// <summary>
/// The game's log from the launch before this one, which <c>native/gpu_watch.mm</c> keeps at each launch since the engine overwrites
/// its log as it starts. A mod's author asks for it first, and the game's own ways to it need a keyboard or a desktop.
/// </summary>
public static class GameLog
{
    public const string LastLaunchFile = "full-game-previous.log";

    public static bool HasLastLaunch(string documents) => File.Exists(Path.Combine(documents, LastLaunchFile));

    /// <summary>
    /// A copy named for when that launch last wrote to it, as text a mail or notes app opens, in <paramref name="folder"/>, which holds
    /// only the newest copy. Null when there is no log from the launch before.
    /// </summary>
    public static string? CopyForSharing(string documents, string folder)
    {
        string log = Path.Combine(documents, LastLaunchFile);
        if (!File.Exists(log)) return null;
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        string copy = Path.Combine(folder, $"game-log-{File.GetLastWriteTime(log).ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture)}.txt");
        File.Copy(log, copy);
        return copy;
    }
}
