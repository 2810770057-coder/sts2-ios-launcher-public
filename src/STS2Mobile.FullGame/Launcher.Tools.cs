using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using STS2Mobile.GamePatcher;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// The Tools screen's Unlock all, backed up and queued here and applied by the game when it starts next (STS2Mobile.GameHost's
/// UnlockAllApplier), and the About screen.
/// </summary>
public partial class Launcher
{
    private void WireTools()
    {
        _view.ToolsRequested += ShowTools;
        _view.UnlockAllRequested += () => RunAsync(null, "", _ => Task.CompletedTask, QueueUnlockAllAsync).FireAndForget("Unlock all");
        _view.UnlockAllCancelRequested += CancelUnlockAll;
        _view.AboutRequested += () => _view.ShowAbout(AppAbout.Version());
        _view.StorePageRequested += () =>
        {
            if (!AppAbout.RequestStorePage()) GD.Print("The Steam Store page could not be offered.");
        };
    }

    /// <summary>A game prepared without the patch that applies Unlock all would never apply it, so it is not offered.</summary>
    private static UnlockAllState UnlockAllNow =>
        UnlockAllRequest.IsQueued(LauncherFolder) ? UnlockAllState.Queued
        : Installed?.Skipped.Any(patch => patch.Name == UnlockAllPatch.Name) == true ? UnlockAllState.Unavailable
        : UnlockAllState.Offered;

    private void ShowTools()
    {
        _onCloudSaves = false;
        _onBackups = false;
        _view.ShowTools(UnlockAllNow, CountBackupsSync());
    }

    /// <summary>Asks first, then backs up the saves and queues Unlock all, ending on the Tools screen with how it went. Cancel changes nothing.</summary>
    private async Task QueueUnlockAllAsync(CancellationToken attempt)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Answered(bool first) => answer.TrySetResult(first);
        _view.ChoiceMade += Answered;
        try
        {
            _view.ShowChoice(ToolsScreen.QuestionFor(LauncherTheme.DeviceNoun()), ToolsScreen.ConfirmLabel, ToolsScreen.KeepLabel, canGoBack: true, heading: ToolsScreen.Heading);
            if (!await answer.Task.WaitAsync(attempt))
            {
                ShowTools();
                return;
            }
        }
        finally { _view.ChoiceMade -= Answered; }
        _view.ShowWorking(ToolsScreen.Working);
        try
        {
            string? backup = await Task.Run(() => SaveBackup.Copy(ProjectSettings.GlobalizePath("user://"), SaveBackup.BeforeUnlockAll, DateTime.UtcNow), attempt);
            UnlockAllRequest.Queue(LauncherFolder);
            GD.Print($"Unlock all queued; saves backed up to {(backup == null ? "nothing (no saves)" : Path.GetFileName(backup))}.");
            _view.SetNotice(ToolsScreen.Queued(backup));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushError("Unlock all was not queued: " + error);
            _view.SetNotice(ToolsScreen.NotQueued(error));
        }
        ShowTools();
    }

    private void CancelUnlockAll()
    {
        try
        {
            UnlockAllRequest.Cancel(LauncherFolder);
            GD.Print("Unlock all cancelled.");
            _view.SetNotice(ToolsScreen.Cancelled);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushError("Unlock all could not be cancelled: " + error);
            _view.SetNotice(ToolsScreen.NotCancelled);
        }
        ShowTools();
    }
}
