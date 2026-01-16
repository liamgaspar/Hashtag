using System.Drawing;

namespace Hashtag.UI;

/// <summary>
/// Centralized theme system for consistent UI styling across the application.
/// </summary>
public static class Theme
{
    // Primary colors
    public static Color Primary { get; } = Color.FromArgb(0, 120, 212);
    public static Color PrimaryLight { get; } = Color.FromArgb(0, 144, 255);
    public static Color PrimaryDark { get; } = Color.FromArgb(0, 90, 158);

    // Background colors
    public static Color Background { get; } = Color.FromArgb(250, 250, 250);
    public static Color BackgroundAlt { get; } = Color.White;
    public static Color BackgroundHover { get; } = Color.FromArgb(235, 243, 255);
    public static Color BackgroundSelected { get; } = Color.FromArgb(210, 230, 255);
    public static Color BackgroundPanel { get; } = Color.FromArgb(245, 245, 245);

    // Text colors
    public static Color TextPrimary { get; } = Color.FromArgb(32, 32, 32);
    public static Color TextSecondary { get; } = Color.FromArgb(96, 96, 96);
    public static Color TextMuted { get; } = Color.FromArgb(144, 144, 144);
    public static Color TextOnPrimary { get; } = Color.White;

    // Border colors
    public static Color Border { get; } = Color.FromArgb(220, 220, 220);
    public static Color BorderLight { get; } = Color.FromArgb(235, 235, 235);
    public static Color BorderFocus { get; } = Color.FromArgb(0, 120, 212);

    // Status colors
    public static Color Success { get; } = Color.FromArgb(16, 124, 16);
    public static Color Warning { get; } = Color.FromArgb(255, 185, 0);
    public static Color Error { get; } = Color.FromArgb(196, 43, 28);
    public static Color Info { get; } = Color.FromArgb(0, 120, 212);

    // Canvas colors
    public static Color CanvasBackground { get; } = Color.White;
    public static Color CanvasGrid { get; } = Color.FromArgb(240, 240, 240);
    public static Color SelectionBorder { get; } = Color.DodgerBlue;
    public static Color SelectionHandle { get; } = Color.White;
    public static Color AlignmentGuide { get; } = Color.FromArgb(128, Color.Crimson);

    // Toolbar colors
    public static Color ToolbarBackground { get; } = Color.FromArgb(248, 248, 248);
    public static Color ToolbarBorder { get; } = Color.FromArgb(230, 230, 230);

    // Card colors
    public static Color CardBackground { get; } = Color.White;
    public static Color CardHover { get; } = Color.FromArgb(248, 251, 255);
    public static Color CardBorder { get; } = Color.FromArgb(230, 230, 230);

    // Fonts
    public static Font TitleFont { get; } = new("Segoe UI Semibold", 14f);
    public static Font SubtitleFont { get; } = new("Segoe UI", 11f);
    public static Font BodyFont { get; } = new("Segoe UI", 9f);
    public static Font SmallFont { get; } = new("Segoe UI", 8f);
    public static Font ButtonFont { get; } = new("Segoe UI", 9f);

    // Spacing
    public static int PaddingSmall { get; } = 4;
    public static int PaddingMedium { get; } = 8;
    public static int PaddingLarge { get; } = 16;
    public static int BorderRadius { get; } = 4;

    // Sizes
    public static Size CardSize { get; } = new(200, 260);
    public static Size ThumbnailSize { get; } = new(140, 160);
    public static int ToolbarHeight { get; } = 48;

    /// <summary>
    /// Creates a styled button with consistent appearance.
    /// </summary>
    public static void ApplyButtonStyle(Button button, bool isPrimary = false)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.Font = ButtonFont;
        button.Cursor = Cursors.Hand;

        if (isPrimary)
        {
            button.BackColor = Primary;
            button.ForeColor = TextOnPrimary;
            button.FlatAppearance.BorderColor = PrimaryDark;
            button.FlatAppearance.MouseOverBackColor = PrimaryLight;
            button.FlatAppearance.MouseDownBackColor = PrimaryDark;
        }
        else
        {
            button.BackColor = BackgroundAlt;
            button.ForeColor = TextPrimary;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = BackgroundHover;
            button.FlatAppearance.MouseDownBackColor = BackgroundSelected;
        }
    }

    /// <summary>
    /// Creates a styled panel with consistent appearance.
    /// </summary>
    public static void ApplyPanelStyle(Panel panel, bool hasBorder = true)
    {
        panel.BackColor = BackgroundAlt;
        if (hasBorder)
        {
            panel.BorderStyle = BorderStyle.FixedSingle;
        }
    }

    /// <summary>
    /// Creates a styled toolbar panel.
    /// </summary>
    public static void ApplyToolbarStyle(Panel toolbar)
    {
        toolbar.BackColor = ToolbarBackground;
        toolbar.Height = ToolbarHeight;
        toolbar.Padding = new Padding(PaddingMedium);
    }

    /// <summary>
    /// Creates a styled card control.
    /// </summary>
    public static void ApplyCardStyle(Control card)
    {
        card.BackColor = CardBackground;
        card.Cursor = Cursors.Hand;

        card.MouseEnter += (_, _) => card.BackColor = CardHover;
        card.MouseLeave += (_, _) => card.BackColor = CardBackground;
    }

    /// <summary>
    /// Creates a styled label.
    /// </summary>
    public static void ApplyLabelStyle(Label label, LabelType type = LabelType.Body)
    {
        label.ForeColor = type switch
        {
            LabelType.Title => TextPrimary,
            LabelType.Subtitle => TextSecondary,
            LabelType.Muted => TextMuted,
            _ => TextPrimary
        };

        label.Font = type switch
        {
            LabelType.Title => TitleFont,
            LabelType.Subtitle => SubtitleFont,
            LabelType.Small => SmallFont,
            _ => BodyFont
        };
    }

    /// <summary>
    /// Creates styled selection graphics resources.
    /// </summary>
    public static Pen CreateSelectionPen() => new(SelectionBorder, 1.5f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Solid };
    public static Pen CreateAlignmentGuidePen() => new(AlignmentGuide, 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
    public static SolidBrush CreateHandleBrush() => new(SelectionHandle);
    public static Pen CreateHandleBorderPen() => new(SelectionBorder, 1f);
}

/// <summary>
/// Types of labels for styling purposes.
/// </summary>
public enum LabelType
{
    Title,
    Subtitle,
    Body,
    Small,
    Muted
}
