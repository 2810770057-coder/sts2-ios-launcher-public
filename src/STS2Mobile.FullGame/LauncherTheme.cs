using System;
using Godot;

namespace STS2Mobile.FullGame;

/// <summary>
/// Neutral iOS Dark design system for the launcher: colors, Apple HIG type scale, spacing tokens,
/// and Godot theme styles. Fonts are vendored under the SIL Open Font License in <c>fonts/</c>.
/// No game art, font or icon is used.
/// </summary>
public static class LauncherTheme
{
    // The portrait canvas is 1080 units wide, scaled to the device (~2.88 canvas units per iOS point on iPhone 11 Pro).
    public static readonly Vector2I PortraitCanvas = new(1080, 1920);

    /// <summary>Primary screen background: neutral obsidian black.</summary>
    public static readonly Color Canvas = new("0b0c0e");
    /// <summary>Inset grouped card, row and field surface: neutral elevated charcoal.</summary>
    public static readonly Color Surface = new("16171a");
    /// <summary>Pressed row state, secondary button fill, pill and track background.</summary>
    public static readonly Color SurfaceElevated = new("202227");
    /// <summary>Crisp hairline dividers and subtle card outlines.</summary>
    public static readonly Color Separator = new("2c2f36");
    /// <summary>Primary text: neutral crisp white.</summary>
    public static readonly Color Ink = new("f5f6f8");
    /// <summary>Secondary labels, descriptions, metadata and chevrons.</summary>
    public static readonly Color InkSecondary = new("a5aab4");
    /// <summary>Placeholders, waiting steps and quiet captions (WCAG AA >= 4.5:1 on Surface and SurfaceElevated).</summary>
    public static readonly Color InkTertiary = new("878c96");
    /// <summary>iOS Dark system blue: primary actions, navigation back, progress and focus.</summary>
    public static readonly Color Accent = new("0a84ff");
    /// <summary>Pressed primary button fill.</summary>
    public static readonly Color AccentPressed = new("006ae0");
    /// <summary>Subtle accent tint surface for informational callouts and active pills.</summary>
    public static readonly Color AccentTint = new("122238");
    /// <summary>iOS Dark system green: completed steps, active switches and success states.</summary>
    public static readonly Color Success = new("30d158");
    /// <summary>Subtle success tint surface.</summary>
    public static readonly Color SuccessTint = new("13261b");
    /// <summary>iOS Dark system red: destructive actions and failure notices.</summary>
    public static readonly Color Destructive = new("ff453a");
    /// <summary>Subtle destructive tint surface.</summary>
    public static readonly Color DestructiveTint = new("2b1517");
    /// <summary>Cool cyan-blue accent for neutral highlight badges.</summary>
    public static readonly Color Info = new("64d2ff");

    public const int LargeTitleSize = 84;
    public const int NavTitleSize = 46;
    public const int CardTitleSize = 52;
    public const int RowTitleSize = 44;
    public const int BodySize = 40;
    public const int SmallSize = 36;
    public const int CaptionSize = 32;
    public const int ButtonSize = 46;
    public const int StepSize = 40;

    public const float MinTouchTarget = 128;
    public const float TouchHeight = 140;
    public const float RowHeight = 148;
    public const int SidePadding = 48;
    public const int CardRadius = 32;
    public const int ButtonRadius = 30;
    public const int FieldRadius = 26;
    public const int PillRadius = 18;

    public const string PrimaryButton = "PrimaryButton";
    public const string CautionButton = "CautionButton";
    public const string DangerButton = "DangerButton";
    public const string DestructiveFillButton = "DestructiveFillButton";
    public const string QuietButton = "QuietButton";
    public const string AccentQuietButton = "AccentQuietButton";
    public const string RowButton = "RowButton";

    private static readonly Lazy<Fonts> Loaded = new(LoadFonts);

    public static Font Heading => Loaded.Value.Heading;
    public static Font Body => Loaded.Value.Body;
    public static Font BodyStrong => Loaded.Value.BodyStrong;
    public static Font Figures => Loaded.Value.Figures;

    /// <summary>Device noun for UI prose: "iPad" on iPad form factors, "iPhone" otherwise.</summary>
    public static string DeviceNoun()
    {
        string model = OS.GetModelName() ?? "";
        if (model.Contains("iPad", StringComparison.OrdinalIgnoreCase)) return "iPad";
        Vector2I screen = DisplayServer.ScreenGetSize();
        if (screen.X > 0 && screen.Y > 0)
        {
            float ratio = Math.Max(screen.X, screen.Y) / (float)Math.Min(screen.X, screen.Y);
            if (ratio < 1.55f) return "iPad";
        }
        return "iPhone";
    }

    /// <summary>The theme every launcher control inherits from its root.</summary>
    public static Theme Create()
    {
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = BodySize };

        theme.SetColor("font_color", "Label", Ink);

        theme.SetTypeVariation(PrimaryButton, "Button");
        theme.SetTypeVariation(CautionButton, "Button");
        theme.SetTypeVariation(DangerButton, "Button");
        theme.SetTypeVariation(DestructiveFillButton, "Button");
        theme.SetTypeVariation(QuietButton, "Button");
        theme.SetTypeVariation(AccentQuietButton, "Button");
        theme.SetTypeVariation(RowButton, "Button");

        StyleButton(theme, "Button", SurfaceElevated, Separator, Ink, ButtonSize, SurfaceElevated.Lerp(Ink, 0.08f));
        StyleButton(theme, PrimaryButton, Accent, Accent, Ink, ButtonSize, AccentPressed);
        StyleButton(theme, CautionButton, DestructiveTint, Destructive, Ink, ButtonSize, DestructiveTint.Lerp(Destructive, 0.28f), borderWidth: 3);
        StyleButton(theme, DangerButton, DestructiveTint, Destructive, Destructive, ButtonSize, DestructiveTint.Lerp(Destructive, 0.2f));
        StyleButton(theme, DestructiveFillButton, Destructive, Destructive, Ink, ButtonSize, Destructive.Lerp(Canvas, 0.25f));
        StyleQuiet(theme, QuietButton, InkSecondary, Ink);
        StyleQuiet(theme, AccentQuietButton, Accent, AccentPressed);
        StyleRow(theme);

        var field = Box(Surface, Separator, 2, FieldRadius, 32, 20);
        var focused = Box(Surface, Accent, 3, FieldRadius, 32, 20);
        theme.SetStylebox("normal", "LineEdit", field);
        theme.SetStylebox("focus", "LineEdit", focused);
        theme.SetStylebox("read_only", "LineEdit", field);
        theme.SetColor("font_color", "LineEdit", Ink);
        theme.SetColor("font_placeholder_color", "LineEdit", InkTertiary);
        theme.SetColor("caret_color", "LineEdit", Accent);
        theme.SetColor("selection_color", "LineEdit", AccentTint);
        theme.SetFontSize("font_size", "LineEdit", BodySize);

        theme.SetStylebox("background", "ProgressBar", Box(SurfaceElevated, Colors.Transparent, 0, 9, 0, 0));
        theme.SetStylebox("fill", "ProgressBar", Box(Accent, Colors.Transparent, 0, 9, 0, 0));

        // Thin neutral scrollbars matching iOS scroll indicators.
        var scrollEmpty = new StyleBoxEmpty();
        var grabber = Box(Separator, Colors.Transparent, 0, 5, 4, 4);
        var grabberHighlight = Box(InkTertiary, Colors.Transparent, 0, 5, 4, 4);
        theme.SetStylebox("scroll", "VScrollBar", scrollEmpty);
        theme.SetStylebox("scroll_focus", "VScrollBar", scrollEmpty);
        theme.SetStylebox("grabber", "VScrollBar", grabber);
        theme.SetStylebox("grabber_highlight", "VScrollBar", grabberHighlight);
        theme.SetStylebox("grabber_pressed", "VScrollBar", grabberHighlight);

        var sepLine = new StyleBoxFlat { BgColor = Separator, ContentMarginTop = 1, ContentMarginBottom = 1 };
        theme.SetStylebox("separator", "HSeparator", sepLine);
        theme.SetConstant("separation", "HSeparator", 2);

        return theme;
    }

    public static Label Text(string text, Font font, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    public static Godot.Button MakeButton(string text, string variation, Action pressed)
    {
        var button = new Godot.Button
        {
            Text = text,
            ThemeTypeVariation = variation,
            CustomMinimumSize = new Vector2(0, TouchHeight),
            MouseFilter = Control.MouseFilterEnum.Pass,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.Pressed += pressed;
        return button;
    }

    public static StyleBoxFlat CardBox(Color? fill = null, Color? border = null, int borderWidth = 2, int radius = CardRadius, int padX = 36, int padY = 28) =>
        Box(fill ?? Surface, border ?? Separator, borderWidth, radius, padX, padY);

    public static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int radius, int padX = 28, int padY = 16) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = borderWidth,
        BorderWidthTop = borderWidth,
        BorderWidthRight = borderWidth,
        BorderWidthBottom = borderWidth,
        CornerRadiusTopLeft = radius,
        CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius,
        CornerRadiusBottomRight = radius,
        ContentMarginLeft = padX,
        ContentMarginRight = padX,
        ContentMarginTop = padY,
        ContentMarginBottom = padY,
        AntiAliasing = true,
        AntiAliasingSize = 1.5f,
    };

    /// <summary>Falls back to the engine font if bundled fonts did not import.</summary>
    private static Fonts LoadFonts()
    {
        Font Load(string name)
        {
            var font = ResourceLoader.Exists(name) ? ResourceLoader.Load<FontFile>(name) : null;
            if (font == null) GD.PushWarning("Launcher font missing, using the engine's: " + name);
            return font ?? ThemeDB.FallbackFont;
        }
        Font body = Load("res://fonts/AtkinsonHyperlegibleNext.ttf");
        Font figures = Load("res://fonts/AtkinsonHyperlegibleMono.ttf");
        return new Fonts(Weight(body, 700), Weight(body, 400), Weight(body, 650), Weight(figures, 450));
    }

    private static Font Weight(Font font, int weight)
    {
        if (font is not FontFile) return font;
        long tag = TextServerManager.GetPrimaryInterface().NameToTag("wght");
        return new FontVariation { BaseFont = font, VariationOpentype = new Godot.Collections.Dictionary { { tag, weight } } };
    }

    private static void StyleButton(Theme theme, string type, Color fill, Color border, Color text, int size, Color pressedFill, int borderWidth = 2)
    {
        int width = border == fill ? 0 : borderWidth;
        var normal = Box(fill, border, width, ButtonRadius, 32, 18);
        var pressed = Box(pressedFill, border == fill ? pressedFill : border, width, ButtonRadius, 32, 18);
        var disabled = Box(SurfaceElevated, Separator, 2, ButtonRadius, 32, 18);
        theme.SetStylebox("normal", type, normal);
        theme.SetStylebox("hover", type, normal);
        theme.SetStylebox("pressed", type, pressed);
        theme.SetStylebox("hover_pressed", type, pressed);
        theme.SetStylebox("disabled", type, disabled);
        theme.SetStylebox("focus", type, new StyleBoxEmpty());
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, type, text);
        theme.SetColor("font_disabled_color", type, InkTertiary);
        theme.SetFont("font", type, BodyStrong);
        theme.SetFontSize("font_size", type, size);
    }

    private static void StyleQuiet(Theme theme, string type, Color color, Color pressed)
    {
        var none = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" })
            theme.SetStylebox(state, type, none);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color" })
            theme.SetColor(state, type, color);
        theme.SetColor("font_pressed_color", type, pressed);
        theme.SetColor("font_hover_pressed_color", type, pressed);
        theme.SetColor("font_disabled_color", type, InkTertiary);
        theme.SetFont("font", type, BodyStrong);
        theme.SetFontSize("font_size", type, ButtonSize);
    }

    private static void StyleRow(Theme theme)
    {
        StyleBoxFlat Row(Color fill) => new()
        {
            BgColor = fill,
            ContentMarginLeft = 0,
            ContentMarginRight = 0,
            ContentMarginTop = 0,
            ContentMarginBottom = 0,
        };
        theme.SetStylebox("normal", RowButton, Row(Colors.Transparent));
        theme.SetStylebox("hover", RowButton, Row(Colors.Transparent));
        theme.SetStylebox("pressed", RowButton, Row(SurfaceElevated));
        theme.SetStylebox("hover_pressed", RowButton, Row(SurfaceElevated));
        theme.SetStylebox("focus", RowButton, new StyleBoxEmpty());
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, RowButton, Colors.Transparent);
        theme.SetFont("font", RowButton, BodyStrong);
        theme.SetFontSize("font_size", RowButton, 1);
    }

    private sealed record Fonts(Font Heading, Font Body, Font BodyStrong, Font Figures);
}
