using System;

using Godot;

namespace Siomaian.Views;

/// <summary>
/// The Escape-key pause menu: Resume and How to Play. It runs while the
/// rest of the game is paused, and Escape resumes too.
/// </summary>
public partial class PausePanel : ModalPanel
{
    public event Action? ResumePressed;
    public event Action? HowToPlayPressed;

    public PausePanel()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    protected override void BuildContent()
    {
        Label title = AddLabel(Content, "Paused", 11);
        title.HorizontalAlignment = HorizontalAlignment.Center;

        AddLabel(Content, "Cooking, customers and the clock are stopped.", 9);

        AddButton(Content, "Resume", () => ResumePressed?.Invoke());
        AddButton(Content, "How to Play", () => HowToPlayPressed?.Invoke());
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            ResumePressed?.Invoke();
        }
    }
}
