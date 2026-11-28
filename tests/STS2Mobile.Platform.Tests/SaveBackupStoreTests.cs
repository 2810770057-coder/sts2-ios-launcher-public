using System.Security.Cryptography;
using System.Text;

namespace STS2Mobile.Platform.Tests;

public sealed class SaveBackupStoreTests : IDisposable
{
    private const string Account = "76561198000000001";
    private const string OtherAccount = "76561198000000002";
    private readonly string _sandbox = Directory.CreateTempSubdirectory("sts2-save-backups-").FullName;
    private readonly SaveImportStore _imports;
    private readonly SaveBackupStore _backups;

    public SaveBackupStoreTests()
    {
        _imports = new SaveImportStore(_sandbox);
        _backups = new SaveBackupStore(_sandbox);
        Put($"steam/{Account}/settings.save", "current settings");
        Put($"steam/{Account}/profile1/saves/progress.save", "live progress");
        Put($"steam/{Account}/modded/profile1/saves/progress.save", "live modded");
    }

    public void Dispose() => Directory.Delete(_sandbox, recursive: true);

    [Fact]
    public void ListsOnlyCurrentAccountBackupsNewestFirstAndSkipsPartials()
    {
        CreateSwitchBackup("20261101T100000Z-before-beta", Account, "beta-prev");
        CreateSwitchBackup("20261102T100000Z-before-unlock-all", OtherAccount, "other");
        Put("save-backups/20261103T100000Z-before-stable.partial/steam/" + Account + "/profile1/saves/progress.save", "partial");
        _imports.BackUpCloud(Account, [Save("profile1/saves/progress.save", "cloud copy")], new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc));

        var list = _backups.List(Account);
        Assert.Equal(2, list.Count);
        Assert.Equal(SaveBackupKind.BeforeCloudSend, list[0].Kind);
        Assert.Equal("20261104T120000Z-steam-cloud", list[0].Id);
        Assert.Equal(SaveBackupKind.BeforeSwitchToBeta, list[1].Kind);
        Assert.Equal("20261101T100000Z-before-beta", list[1].Id);
    }

    [Fact]
    public void RestoresSwitchBackupCreatesSafetyBackupAndKeepsDeviceSettings()
    {
        CreateSwitchBackup("20261101T100000Z-before-beta", Account, "older progress");
        Put($"save-backups/20261101T100000Z-before-beta/steam/{Account}/settings.save", "old settings");

        var result = _backups.Restore(Account, "20261101T100000Z-before-beta", new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc));
        Assert.Equal("20261110T080000Z-before-restore", result.SafetyBackupId);
        Assert.Equal("older progress", Read($"steam/{Account}/profile1/saves/progress.save"));
        Assert.Equal("current settings", Read($"steam/{Account}/settings.save"));
        Assert.Equal("live progress", Read($"save-backups/20261110T080000Z-before-restore/steam/{Account}/profile1/saves/progress.save"));
    }

    [Fact]
    public void RestoresCloudGetBackupWithImportManifest()
    {
        _imports.Stage(Account, [Save("profile1/saves/progress.save", "cloud downloaded")], "test", new DateTime(2026, 11, 2, 1, 0, 0, DateTimeKind.Utc));
        string backup = _imports.Apply(_imports.FindPending(Account)!, new DateTime(2026, 11, 2, 1, 0, 1, DateTimeKind.Utc));
        string backupId = Path.GetFileName(backup);
        Assert.Equal("cloud downloaded", Read($"steam/{Account}/profile1/saves/progress.save"));

        var result = _backups.Restore(Account, backupId, new DateTime(2026, 11, 2, 2, 0, 0, DateTimeKind.Utc));
        Assert.Equal(SaveBackupKind.BeforeCloudGet, _backups.List(Account).Single(b => b.Id == backupId).Kind);
        Assert.Equal("live progress", Read($"steam/{Account}/profile1/saves/progress.save"));
        Assert.False(File.Exists(Path.Combine(_sandbox, $"steam/{Account}/import-manifest.json")));
        Assert.NotNull(result.SafetyBackupId);
    }

    [Fact]
    public void RestoresCloudSendBackupAndUpdatesModdedMirror()
    {
        string backup = _imports.BackUpCloud(Account, [Save("profile1/saves/progress.save", "cloud original")], new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc));
        string backupId = Path.GetFileName(backup);

        var result = _backups.Restore(Account, backupId, new DateTime(2026, 11, 4, 13, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1, result.FilesRestored);
        Assert.Equal("cloud original", Read($"steam/{Account}/profile1/saves/progress.save"));
        Assert.Equal("cloud original", Read($"steam/{Account}/modded/profile1/saves/progress.save"));
    }

    [Fact]
    public void RestoresModdedSyncBackupWithoutTouchingStandardSaves()
    {
        string backup = _imports.CopySyncedToModded(Account, new DateTime(2026, 11, 3, 1, 0, 0, DateTimeKind.Utc))!;
        Assert.Equal("live progress", Read($"steam/{Account}/modded/profile1/saves/progress.save"));

        _backups.Restore(Account, Path.GetFileName(backup), new DateTime(2026, 11, 3, 2, 0, 0, DateTimeKind.Utc));
        Assert.Equal("live modded", Read($"steam/{Account}/modded/profile1/saves/progress.save"));
        Assert.Equal("live progress", Read($"steam/{Account}/profile1/saves/progress.save"));
    }

    [Fact]
    public void DeletesValidBackupAndRejectsPathTraversal()
    {
        CreateSwitchBackup("20261101T100000Z-before-beta", Account, "old");
        Assert.Throws<ArgumentException>(() => _backups.Delete("../steam"));
        Assert.Throws<ArgumentException>(() => _backups.Restore(Account, "../steam", DateTime.UtcNow));

        _backups.Delete("20261101T100000Z-before-beta");
        Assert.Empty(_backups.List(Account));
    }

    private void CreateSwitchBackup(string id, string account, string progress)
    {
        Put($"save-backups/{id}/steam/{account}/profile1/saves/progress.save", progress);
    }

    private void Put(string relative, string text)
    {
        string path = Path.Combine(_sandbox, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private string Read(string relative) => File.ReadAllText(Path.Combine(_sandbox, relative));

    private static StagedSave Save(string name, string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        return new(name, bytes, Convert.ToHexStringLower(SHA1.HashData(bytes)), 1_790_000_000);
    }
}
