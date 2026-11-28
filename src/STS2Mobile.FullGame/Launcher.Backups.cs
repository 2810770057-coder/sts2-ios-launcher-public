using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// In-app Save Backups viewer, safe restore (always creates a before-restore safety backup first),
/// and backup deletion. Reachable from both Cloud saves and Tools.
/// </summary>
public partial class Launcher
{
    private bool _onBackups;
    private BackupsOrigin _backupsOrigin = BackupsOrigin.CloudSaves;
    private IReadOnlyList<SaveBackupEntry> _backupsList = [];
    private SaveBackupEntry? _selectedBackup;

    private void WireBackups()
    {
        _view.BackupsRequested += origin =>
        {
            _backupsOrigin = origin;
            _view.SetNotice(null);
            OpenBackupsAsync().FireAndForget("Save backups");
        };
        _view.BackupSelected += SelectBackup;
        _view.BackupRestoreRequested += () => RunAsync(null, "", _ => Task.CompletedTask, RestoreSelectedBackupAsync).FireAndForget("Restore backup");
        _view.BackupDeleteRequested += () => RunAsync(null, "", _ => Task.CompletedTask, DeleteSelectedBackupAsync).FireAndForget("Delete backup");
    }

    private bool BackupsBack()
    {
        if (!_onBackups) return false;
        _view.SetNotice(null);
        if (_selectedBackup != null)
        {
            _selectedBackup = null;
            _view.ShowBackups(_backupsList);
            return true;
        }
        _onBackups = false;
        if (_backupsOrigin == BackupsOrigin.CloudSaves) OpenCloudSavesAsync().FireAndForget("Cloud saves");
        else ShowTools();
        return true;
    }

    private async Task OpenBackupsAsync(bool preserveNotice = false)
    {
        _onBackups = true;
        _onCloudSaves = false;
        _selectedBackup = null;
        if (!preserveNotice) _view.SetNotice(null);

        string userRoot = ProjectSettings.GlobalizePath("user://");
        string? account = TryAccountId();
        if (account == null)
        {
            _backupsList = [];
            _view.ShowBackups(_backupsList);
            return;
        }
        try
        {
            _backupsList = await Task.Run(() => new SaveBackupStore(userRoot).List(account));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushError("Could not read save backups: " + error.Message);
            _backupsList = [];
            _view.SetNotice(Notice.Failure("Backups unavailable", "Local save backups could not be listed (" + error.GetType().Name + ")."));
        }
        _view.ShowBackups(_backupsList);
    }

    private void SelectBackup(string id)
    {
        _view.SetNotice(null);
        _selectedBackup = _backupsList.FirstOrDefault(entry => entry.Id == id);
        if (_selectedBackup != null) _view.ShowBackupDetail(_selectedBackup);
        else _view.ShowBackups(_backupsList);
    }

    private async Task RestoreSelectedBackupAsync(CancellationToken attempt)
    {
        if (_selectedBackup is not { } entry) return;
        string? account = TryAccountId();
        if (account == null)
        {
            _view.SetNotice(Notice.Failure("Cannot restore", "Sign in to Steam first so the app knows which account's saves to restore."));
            _view.ShowBackupDetail(entry);
            return;
        }

        string question = $"Restore \"{SaveBackupStore.DescribeKind(entry.Kind)}\" from {entry.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm}?\n"
            + "Your current saves are automatically backed up first so you can undo this at any time. Your device settings stay unchanged.";
        if (!await AskBackupConfirmAsync(question, "Restore backup", attempt))
        {
            _view.ShowBackupDetail(entry);
            return;
        }

        _view.ShowWorking("Backing up current saves and restoring...");
        string userRoot = ProjectSettings.GlobalizePath("user://");
        try
        {
            var result = await Task.Run(() => new SaveBackupStore(userRoot).Restore(account, entry.Id, DateTime.UtcNow), attempt);
            GD.Print($"Backup restored: {result.RestoredId} ({result.FilesRestored} files); safety backup {result.SafetyBackupId ?? "none"}.");
            string safety = result.SafetyBackupId != null ? " Your previous saves were saved as a new backup." : "";
            _view.SetNotice(Notice.Success("Backup restored",
                $"Restored {result.FilesRestored} {(result.FilesRestored == 1 ? "file" : "files")} from {SaveBackupStore.DescribeKind(entry.Kind)}.{safety}"));
            await OpenBackupsAsync(preserveNotice: true);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            GD.PushError("Backup restore failed: " + error);
            _view.SetNotice(Notice.Failure("Restore failed", $"The backup could not be restored ({error.GetType().Name}). Your current saves were left unchanged."));
            _view.ShowBackupDetail(entry);
        }
    }

    private async Task DeleteSelectedBackupAsync(CancellationToken attempt)
    {
        if (_selectedBackup is not { } entry) return;
        string question = $"Delete backup \"{SaveBackupStore.DescribeKind(entry.Kind)}\" from {entry.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm}?\n"
            + "This frees disk space and cannot be undone. Your live saves are not affected.";
        if (!await AskBackupConfirmAsync(question, "Delete backup", attempt))
        {
            _view.ShowBackupDetail(entry);
            return;
        }

        string userRoot = ProjectSettings.GlobalizePath("user://");
        try
        {
            await Task.Run(() => new SaveBackupStore(userRoot).Delete(entry.Id), attempt);
            GD.Print("Backup deleted: ", entry.Id);
            _view.SetNotice(Notice.Success("Backup deleted", $"Removed backup from {entry.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm}."));
            await OpenBackupsAsync(preserveNotice: true);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            GD.PushError("Backup delete failed: " + error);
            _view.SetNotice(Notice.Failure("Could not delete backup", error.Message));
            _view.ShowBackupDetail(entry);
        }
    }

    private async Task<bool> AskBackupConfirmAsync(string question, string confirmLabel, CancellationToken attempt)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Answered(bool first) => answer.TrySetResult(first);
        _view.ChoiceMade += Answered;
        try
        {
            _view.ShowChoice(question, confirmLabel, "Cancel", canGoBack: true, heading: "Save backups");
            return await answer.Task.WaitAsync(attempt);
        }
        finally { _view.ChoiceMade -= Answered; }
    }

    private int CountBackupsSync()
    {
        string? account = TryAccountId();
        if (account == null) return 0;
        try { return new SaveBackupStore(ProjectSettings.GlobalizePath("user://")).List(account).Count; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return 0; }
    }
}
