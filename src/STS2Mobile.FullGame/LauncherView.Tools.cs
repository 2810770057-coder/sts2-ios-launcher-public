using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Launcher;

namespace STS2Mobile.FullGame;

/// <summary>
/// Tools screen (Unlock all + Save backups shortcut) and About screen (app identity, privacy summary,
/// confirmation-gated Steam Store link, and third-party license table).
/// </summary>
public sealed partial class LauncherView
{
    private VBoxContainer _toolsSection = null!;
    private VBoxContainer _aboutSection = null!;
    private Button _unlockAll = null!;
    private Button _cancelUnlockAll = null!;

    public event Action? ToolsRequested;
    public event Action? UnlockAllRequested;
    public event Action? UnlockAllCancelRequested;
    public event Action? AboutRequested;
    public event Action? StorePageRequested;

    private Control[] CreateToolsControls(VBoxContainer page, VBoxContainer actions)
    {
        _toolsSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _toolsSection.AddThemeConstantOverride("separation", 28);
        page.AddChild(_toolsSection);

        _aboutSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _aboutSection.AddThemeConstantOverride("separation", 28);
        page.AddChild(_aboutSection);

        _unlockAll = MakePrimaryAction(ToolsScreen.UnlockLabel, () => UnlockAllRequested?.Invoke());
        _cancelUnlockAll = MakeSecondaryAction(ToolsScreen.CancelQueuedLabel, () => UnlockAllCancelRequested?.Invoke());
        foreach (Button button in new[] { _unlockAll, _cancelUnlockAll })
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
            actions.MoveChild(button, _deleteGame.GetIndex());
        }
        return [_toolsSection, _aboutSection, _unlockAll, _cancelUnlockAll];
    }

    public void ShowTools(UnlockAllState state, int backupCount = 0)
    {
        _dynamicButtons.Clear();
        ClearChildren(_toolsSection);

        // Unlock all card
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX: 34, padY: 30));
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 16);

        var header = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        header.AddThemeConstantOverride("separation", 12);
        var title = LauncherTheme.Text("Unlock all", LauncherTheme.BodyStrong, LauncherTheme.CardTitleSize, LauncherTheme.Ink);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(title);
        var (pillText, pillFill, pillFg) = state switch
        {
            UnlockAllState.Queued => ("Queued", LauncherTheme.AccentTint, LauncherTheme.Info),
            UnlockAllState.Unavailable => ("Unavailable", LauncherTheme.SurfaceElevated, LauncherTheme.InkTertiary),
            _ => ("Ready", LauncherTheme.SuccessTint, LauncherTheme.Success),
        };
        header.AddChild(LauncherControls.Pill(pillText, pillFill, pillFg));
        box.AddChild(header);

        string device = LauncherTheme.DeviceNoun();
        string statusText = ToolsScreen.Status(state, device);
        var body = LauncherTheme.Text(statusText, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddThemeConstantOverride("line_spacing", 8);
        box.AddChild(body);
        card.AddChild(box);
        _toolsSection.AddChild(card);

        // Save backups shortcut group
        var recovery = LauncherControls.Section("Recovery", out var recRows);
        var backupsRow = LauncherControls.MakeGroupedRow(
            BackupsButtonLabel,
            "Save backups",
            "Restore a backup from before Unlock all, Cloud sync, or a version switch",
            backupCount == 0 ? "None" : $"{backupCount} saved",
            backupCount > 0 ? LauncherTheme.InkSecondary : LauncherTheme.InkTertiary,
            LauncherIconKind.Backup, LauncherTheme.SurfaceElevated, LauncherTheme.Ink,
            disclosure: true, destructive: false,
            () => BackupsRequested?.Invoke(BackupsOrigin.Tools), out var backupsBtn);
        recRows.AddChild(backupsRow);
        _dynamicButtons.Add(backupsBtn);
        _toolsSection.AddChild(recovery);

        var visible = new List<Control> { _toolsSection };
        if (state == UnlockAllState.Offered) visible.Add(_unlockAll);
        if (state == UnlockAllState.Queued) visible.Add(_cancelUnlockAll);
        visible.Add(_back);
        Show(null, "", form: false, navTitle: ToolsScreen.Heading, visible: visible.ToArray(), logOverride: statusText);
    }

    public void ShowAbout((string Version, string Build)? version)
    {
        _dynamicButtons.Clear();
        ClearChildren(_aboutSection);

        // App identity card
        var idCard = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        idCard.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX: 34, padY: 30));
        var idBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        idBox.AddThemeConstantOverride("separation", 14);
        var top = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        top.AddThemeConstantOverride("separation", 14);
        var appTitle = LauncherTheme.Text(AppName, LauncherTheme.Heading, 64, LauncherTheme.Ink);
        appTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        top.AddChild(appTitle);
        if (version is { } known)
            top.AddChild(LauncherControls.Pill($"v{known.Version} ({known.Build})", LauncherTheme.SurfaceElevated, LauncherTheme.InkSecondary));
        idBox.AddChild(top);
        var fanNote = LauncherTheme.Text(
            "An unofficial fan project, not made or endorsed by Mega Crit. This app holds none of the game: it downloads Slay the Spire 2 from Steam after you sign in with an account that owns it.",
            LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        fanNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        fanNote.AddThemeConstantOverride("line_spacing", 8);
        idBox.AddChild(fanNote);
        idCard.AddChild(idBox);
        _aboutSection.AddChild(idCard);

        // Privacy & Network card
        var privacy = LauncherControls.Section("Privacy & network", out var privRows);
        var privPad = new MarginContainer();
        privPad.AddThemeConstantOverride("margin_left", 32);
        privPad.AddThemeConstantOverride("margin_right", 32);
        privPad.AddThemeConstantOverride("margin_top", 24);
        privPad.AddThemeConstantOverride("margin_bottom", 24);
        var privText = LauncherTheme.Text(
            $"Connects only to Steam and Steam Cloud storage, to Mega Crit for the game's own requests, and to relays you explicitly approve for mods. Sends no logs, screenshots or usage data. Your password goes only to Steam and is not stored; sign-in tokens stay in this {LauncherTheme.DeviceNoun()}'s Keychain.",
            LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        privText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        privText.AddThemeConstantOverride("line_spacing", 8);
        privPad.AddChild(privText);
        privRows.AddChild(privPad);
        _aboutSection.AddChild(privacy);

        // Store link group
        var links = LauncherControls.Section("Links", out var linkRows);
        var storeRow = LauncherControls.MakeGroupedRow(
            AboutScreen.StoreLabel,
            AboutScreen.StoreLabel,
            "Opens store.steampowered.com in Safari after confirmation",
            null, null,
            LauncherIconKind.ExternalLink, LauncherTheme.AccentTint, LauncherTheme.Info,
            disclosure: true, destructive: false,
            () => StorePageRequested?.Invoke(), out var storeBtn);
        linkRows.AddChild(storeRow);
        _dynamicButtons.Add(storeBtn);
        _aboutSection.AddChild(links);

        // Third-party notices table
        var licenses = LauncherControls.Section(AboutScreen.NoticesHeading, out var licRows, AboutScreen.NoticesFooter);
        for (int i = 0; i < AboutScreen.Notices.Count; i++)
        {
            if (i > 0) licRows.AddChild(LauncherControls.InsetDivider(32));
            var (component, license) = AboutScreen.Notices[i];
            var pad = new MarginContainer();
            pad.AddThemeConstantOverride("margin_left", 32);
            pad.AddThemeConstantOverride("margin_right", 32);
            pad.AddThemeConstantOverride("margin_top", 18);
            pad.AddThemeConstantOverride("margin_bottom", 18);
            var line = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            line.AddThemeConstantOverride("separation", 20);
            var compLbl = LauncherTheme.Text(component, LauncherTheme.Body, LauncherTheme.CaptionSize, LauncherTheme.Ink);
            compLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            compLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.AddChild(compLbl);
            var termLbl = LauncherTheme.Text(license, LauncherTheme.Figures, LauncherTheme.CaptionSize, LauncherTheme.InkSecondary);
            termLbl.HorizontalAlignment = HorizontalAlignment.Right;
            termLbl.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            line.AddChild(termLbl);
            pad.AddChild(line);
            licRows.AddChild(pad);
        }
        _aboutSection.AddChild(licenses);

        Show(null, "", form: false, navTitle: AboutScreen.Heading, visible: [_aboutSection, _back], logOverride: AboutScreen.Status(version, LauncherTheme.DeviceNoun()));
    }
}
