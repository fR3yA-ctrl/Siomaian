using System;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// The menu shown when the game starts, over the stall: New Game, Continue
/// (only when there is a save to resume), How to Play and Exit. When a save
/// could be continued, New Game first asks before replacing it.
/// </summary>
public partial class MainMenuPanel : ModalPanel
{
    private VBoxContainer _menu = null!;
    private VBoxContainer _confirm = null!;
    private Button _continue = null!;
    private Label _saveInfo = null!;
    private Label _confirmText = null!;
    private GameCheckpoint? _resumable;

    /// <summary>
    /// Start a new game. True when the player agreed to replace a saved game
    /// that could have been continued.
    /// </summary>
    public event Action<bool>? NewGamePressed;
    public event Action? ContinuePressed;
    public event Action? HowToPlayPressed;

    public MainMenuPanel()
    {
        // Shown while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
    }

    protected override void BuildContent()
    {
        Label title = AddLabel(Content, "Siomaian", 16);
        title.HorizontalAlignment = HorizontalAlignment.Center;

        Label subtitle = AddLabel(Content, "Keep the siomai stall going for one school week.", 9);
        subtitle.HorizontalAlignment = HorizontalAlignment.Center;

        _menu = new VBoxContainer();
        _menu.AddThemeConstantOverride("separation", 3);
        Content.AddChild(_menu);

        AddButton(_menu, "New Game", OnNewGame);
        _continue = AddButton(_menu, "Continue", () => ContinuePressed?.Invoke());
        AddButton(_menu, "How to Play", () => HowToPlayPressed?.Invoke());
        AddButton(_menu, "Exit", () => GetTree().Quit());

        _saveInfo = AddLabel(_menu, "", 8);
        _saveInfo.HorizontalAlignment = HorizontalAlignment.Center;

        // Asked only when New Game would replace a game that can be continued.
        _confirm = new VBoxContainer { Visible = false };
        _confirm.AddThemeConstantOverride("separation", 3);
        Content.AddChild(_confirm);

        _confirmText = AddLabel(_confirm, "");
        _confirmText.HorizontalAlignment = HorizontalAlignment.Center;
        _confirmText.AddThemeColorOverride("font_color", Warning);

        AddButton(_confirm, "Start Over", () => NewGamePressed?.Invoke(true));
        AddButton(_confirm, "Cancel", ShowMenu);
    }

    /// <summary>
    /// Shows the menu. Continue is enabled only for a save that can be
    /// resumed; <paramref name="note"/> can explain why it isn't.
    /// </summary>
    public void Open(GameCheckpoint? resumable, string? note = null)
    {
        _resumable = resumable;
        _continue.Disabled = resumable == null;

        _saveInfo.Text = note ?? (resumable == null
            ? "No saved game to continue."
            : $"Saved game: day {resumable.Day} of {DayManager.TotalDays}, " +
              $"wallet P{resumable.Wallet:0}.");

        ShowMenu();
        Show();
    }

    private void OnNewGame()
    {
        if (_resumable == null)
        {
            NewGamePressed?.Invoke(false);
            return;
        }

        _confirmText.Text =
            $"Starting over replaces your saved game\n" +
            $"(day {_resumable.Day} of {DayManager.TotalDays}, wallet P{_resumable.Wallet:0}).\n" +
            "Start a new game?";

        _menu.Hide();
        _confirm.Show();
    }

    private void ShowMenu()
    {
        _confirm.Hide();
        _menu.Show();
    }
}
