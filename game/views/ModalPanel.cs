using System;

using Godot;

namespace Siomaian.Views;

/// <summary>
/// Base class for the pop-up panels shown over the stall (the supplier shop
/// and the end-of-day summary). It covers the whole 480x270 screen with a
/// dimmer that stops every mouse click, so nothing behind it can be clicked,
/// and centres a paper-coloured panel. Derived panels add their rows to
/// <see cref="Content"/> in <see cref="BuildContent"/>.
/// </summary>
public partial class ModalPanel : Control
{
    // Same paper and ink colours as the order cards.
    protected static readonly Color Paper = new(0.98f, 0.97f, 0.93f);
    protected static readonly Color Ink = new(0.35f, 0.2f, 0.12f);
    protected static readonly Color Warning = new(0.8f, 0.2f, 0.15f);

    /// <summary>The panel's rows, top to bottom.</summary>
    protected VBoxContainer Content { get; private set; } = null!;

    public ModalPanel()
    {
        // Hidden until a derived panel opens it.
        Visible = false;
    }

    public override void _Ready()
    {
        // Cover the whole screen and swallow clicks, so the stall and
        // customers behind the panel can't be clicked.
        Position = Vector2.Zero;
        Size = new Vector2(480, 270);
        MouseFilter = MouseFilterEnum.Stop;

        var dimmer = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.45f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        dimmer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dimmer);

        var centre = new CenterContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
        };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centre);

        var style = new StyleBoxFlat
        {
            BgColor = Paper,
            BorderColor = Ink,
        };
        style.SetBorderWidthAll(1);
        style.SetContentMarginAll(8);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        centre.AddChild(panel);

        Content = new VBoxContainer();
        Content.AddThemeConstantOverride("separation", 3);
        panel.AddChild(Content);

        BuildContent();
    }

    /// <summary>Adds the panel's rows to <see cref="Content"/>.</summary>
    protected virtual void BuildContent()
    {
    }

    protected static Label AddLabel(Control parent, string text, int fontSize = 9)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", Ink);
        parent.AddChild(label);
        return label;
    }

    protected static Button AddButton(Control parent, string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 9);
        button.Pressed += onPressed;
        parent.AddChild(button);
        return button;
    }
}
