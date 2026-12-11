using System;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// The Escape-key pause menu: Resume, How to Play and Main Menu. It runs
/// while the rest of the game is paused, and Escape resumes too. Main Menu
/// first warns that today's progress will be lost.
/// </summary>
public partial class PausePanel : ModalPanel
{
    private VBoxContainer _menu = null!;
    private VBoxContainer _confirm = null!;
    private Label _confirmText = null!;

    public event Action? ResumePressed;
    public event Action? HowToPlayPressed;

    /// <summary>The player confirmed leaving for the main menu.</summary>
    public event Action? MainMenuPressed;

    public PausePanel()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    protected override void BuildContent()
    {
        Label title = AddLabel(Content, "Paused", 11);
        title.HorizontalAlignment = HorizontalAlignment.Center;

        _menu = new VBoxContainer();
        _menu.AddThemeConstantOverride("separation", 3);
        Content.AddChild(_menu);

        AddLabel(_menu, "Cooking, customers and the clock are stopped.", 9);

        AddButton(_menu, "Resume", () => ResumePressed?.Invoke());
        AddButton(_menu, "How to Play", () => HowToPlayPressed?.Invoke());
        AddButton(_menu, "Main Menu", ShowConfirm);

        _confirm = new VBoxContainer { Visible = false };
        _confirm.AddThemeConstantOverride("separation", 3);
        Content.AddChild(_confirm);

        _confirmText = AddLabel(_confirm, "");
        _confirmText.HorizontalAlignment = HorizontalAlignment.Center;
        _confirmText.AddThemeColorOverride("font_color", Warning);

        AddButton(_confirm, "Confirm", () => MainMenuPressed?.Invoke());
        AddButton(_confirm, "Cancel", ShowMenu);
    }

    /// <summary>
    /// Shows the pause menu. <paramref name="autosave"/> is the checkpoint
    /// Continue would load, if any, so the warning can say what is kept.
    /// </summary>
    public void Open(GameCheckpoint? autosave)
    {
        _confirmText.Text =
            "Return to the main menu?\n" +
            "Today's progress is not saved and will be lost.\n" +
            (autosave == null
                ? "There is no autosave yet, so this game ends here."
                : $"Your autosave is kept: Continue starts day {autosave.Day} of {DayManager.TotalDays} again.");

        ShowMenu();
        Show();
    }

    private void ShowConfirm()
    {
        _menu.Hide();
        _confirm.Show();
    }

    private void ShowMenu()
    {
        _confirm.Hide();
        _menu.Show();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible)
            return;

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();

            // Escape backs out of the warning first, then resumes.
            if (_confirm.Visible)
                ShowMenu();
            else
                ResumePressed?.Invoke();
        }
    }
}
