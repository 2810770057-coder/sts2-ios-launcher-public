using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

public enum BackupsOrigin
{
    CloudSaves,
    Tools,
}

/// <summary>
/// In-app Save Backups list and detail/restore screen, reachable from both Cloud saves and Tools.
/// </summary>
public sealed partial class LauncherView
{
    public const string BackupsButtonLabel = "Save backups";
    public const string RestoreBackupLabel = "Restore this backup";
    public const string DeleteBackupLabel = "Delete backup";

    private VBoxContainer _backupsSection = null!;
    private Button _backupRestore = null!;
    private Button _backupDelete = null!;

    public event Action<BackupsOrigin>? BackupsRequested;
    public event Action<string>? BackupSelected;
    public event Action? BackupRestoreRequested;
    public event Action? BackupDeleteRequested;

    private Control[] CreateBackupControls(VBoxContainer page, VBoxContainer actions)
    {
        _backupsSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _backupsSection.AddThemeConstantOverride("separation", 28);
        page.AddChild(_backupsSection);

        _backupRestore = MakePrimaryAction(RestoreBackupLabel, () => BackupRestoreRequested?.Invoke());
        _backupDelete = MakeDangerAction(DeleteBackupLabel, () => BackupDeleteRequested?.Invoke());
        foreach (Button button in new[] { _backupRestore, _backupDelete })
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
        }
        return [_backupsSection, _backupRestore, _backupDelete];
    }

    public void ShowBackups(IReadOnlyList<SaveBackupEntry> backups)
    {
        _dynamicButtons.Clear();
        ClearChildren(_backupsSection);

        if (backups.Count == 0)
        {
            var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            card.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX: 36, padY: 36));
            var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation", 14);
            col.AddChild(LauncherIcons.Badge(LauncherIconKind.Backup, LauncherTheme.SurfaceElevated, LauncherTheme.InkSecondary, 88, 46));
            col.AddChild(LauncherTheme.Text("No backups yet", LauncherTheme.BodyStrong, LauncherTheme.RowTitleSize, LauncherTheme.Ink));
            var desc = LauncherTheme.Text(
                "Backups are created automatically before every Cloud Get, Cloud Send, game branch switch, Unlock all, and Restore.",
                LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
            desc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(desc);
            card.AddChild(col);
            _backupsSection.AddChild(card);
        }
        else
        {
            var section = LauncherControls.Section($"Available backups ({backups.Count})", out var rows,
                "Restoring any backup automatically saves a copy of your current saves first, so you can always go back.");
            for (int i = 0; i < backups.Count; i++)
            {
                var entry = backups[i];
                if (i > 0) rows.AddChild(LauncherControls.InsetDivider(134));
                string id = entry.Id;
                string title = SaveBackupStore.DescribeKind(entry.Kind);
                string subtitle = $"{entry.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm} - {entry.Profiles} {(entry.Profiles == 1 ? "profile" : "profiles")}, {entry.FinishedRuns} runs";
                string size = FormatBackupSize(entry.TotalBytes);
                var (well, glyph) = BackupIconStyle(entry.Kind);
                var row = LauncherControls.MakeGroupedRow(
                    id, title, subtitle, size, LauncherTheme.InkSecondary,
                    LauncherIconKind.Backup, well, glyph, disclosure: true, destructive: false,
                    () => BackupSelected?.Invoke(id), out var rowBtn);
                rows.AddChild(row);
                _dynamicButtons.Add(rowBtn);
            }
            _backupsSection.AddChild(section);
        }

        Show(null, "", form: false, navTitle: "Save backups", visible: [_backupsSection, _back]);
    }

    public void ShowBackupDetail(SaveBackupEntry entry)
    {
        _dynamicButtons.Clear();
        ClearChildren(_backupsSection);

        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX: 34, padY: 30));
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 18);

        var title = LauncherTheme.Text(SaveBackupStore.DescribeKind(entry.Kind), LauncherTheme.BodyStrong, LauncherTheme.CardTitleSize, LauncherTheme.Ink);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(title);
        box.AddChild(LauncherTheme.Text(entry.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            LauncherTheme.Figures, LauncherTheme.SmallSize, LauncherTheme.InkSecondary));

        var stats = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        stats.AddThemeConstantOverride("separation", 16);
        stats.AddChild(StatCell("Files", entry.Files.ToString()));
        stats.AddChild(StatCell("Profiles", entry.Profiles.ToString()));
        stats.AddChild(StatCell("Size", FormatBackupSize(entry.TotalBytes)));
        box.AddChild(stats);

        string device = LauncherTheme.DeviceNoun();
        string note = entry.Kind switch
        {
            SaveBackupKind.BeforeCloudSend =>
                $"This backup holds the Steam Cloud files that were replaced during a Send. Restoring puts them back on this {device}; use Send afterward if you also want to push them to Steam Cloud.",
            SaveBackupKind.BeforeModdedSync =>
                $"Restoring replaces only your modded saves folder. Your standard saves and settings on this {device} stay untouched.",
            _ =>
                $"Restoring replaces the saves on this {device} while keeping your settings. Your current saves are backed up first.",
        };
        var body = LauncherTheme.Text(note, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddThemeConstantOverride("line_spacing", 8);
        box.AddChild(body);

        card.AddChild(box);
        _backupsSection.AddChild(card);

        Show(null, "", form: false, navTitle: "Backup details", visible: [_backupsSection, _backupRestore, _backupDelete, _back]);
    }

    private static (Color Well, Color Glyph) BackupIconStyle(SaveBackupKind kind) => kind switch
    {
        SaveBackupKind.BeforeCloudGet or SaveBackupKind.BeforeCloudSend => (LauncherTheme.AccentTint, LauncherTheme.Info),
        SaveBackupKind.BeforeUnlockAll => (LauncherTheme.DestructiveTint, LauncherTheme.Destructive),
        SaveBackupKind.BeforeRestore => (LauncherTheme.SuccessTint, LauncherTheme.Success),
        _ => (LauncherTheme.SurfaceElevated, LauncherTheme.InkSecondary),
    };

    private static string FormatBackupSize(long bytes) => bytes >= 1 << 20
        ? (bytes / (double)(1 << 20)).ToString("0.#", CultureInfo.InvariantCulture) + " MB"
        : Math.Max(1, bytes >> 10).ToString(CultureInfo.InvariantCulture) + " KB";
}
