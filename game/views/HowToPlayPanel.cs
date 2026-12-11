using System;

using Godot;

namespace Siomaian.Views;

/// <summary>
/// How to Play: a few short pages about the goal and the controls. Opened
/// from the main menu and the pause menu, and on its own at the start of a
/// new game as Monday's tutorial. It runs while the game is paused, so
/// reading it never uses up service time or patience.
/// </summary>
public partial class HowToPlayPanel : ModalPanel
{
    private static readonly (string Title, string Body)[] Pages =
    {
        ("Your goal",
         "Run the siomai stall from Monday to Friday.\n" +
         "When Friday closes, the P1,000 rent comes out of your wallet.\n" +
         "You lose if you can't pay it, or if your reputation reaches 0.\n" +
         "Monday is practice: your reputation can't run out there,\n" +
         "and it goes back to 100 on Tuesday.\n" +
         "Each day: prepare, open and serve, then close.\n" +
         "Your progress saves automatically at the end of every day."),

        ("Before opening",
         "Shop: buy raw siomai, calamansi and soy sauce (before opening only).\n" +
         "Steamer: click it to steam up to 8 siomai. They cook in 8 seconds.\n" +
         "When it shows READY, click it again to move them to the serving\n" +
         "tray (holds 16). Siomai in the tray never burn; siomai left in\n" +
         "the steamer burn 45 seconds after they went in.\n" +
         "Click a BURNT batch to throw it away.\n" +
         "Calamansi bin: click it to slice a calamansi into two halves.\n" +
         "Soy bottle: hold the mouse button on it to refill.\n" +
         "Click Open Stall when everything is ready."),

        ("Serving",
         "Left-click a customer to take their order. Their card shows it.\n" +
         "Fill their paper boat: left-click the serving tray, calamansi bin,\n" +
         "soy bottle or chili jar to add one to the selected order,\n" +
         "or drag from them straight onto any boat.\n" +
         "Left-click a boat to serve it.\n" +
         "The steamer works the same while open: steam, move, throw away.\n" +
         "Right-click the calamansi bin or soy bottle to restock them."),

        ("Mistakes, patience and regulars",
         "Right-click a boat to put one item back (condiments first).\n" +
         "Shift+right-click a boat to throw its plate away.\n" +
         "Shift+right-click the tray to throw away its next siomai.\n" +
         "Take each order within 40 seconds, and serve it before the\n" +
         "patience bar runs out, or you lose reputation.\n" +
         "Correct, quick service earns tips and reputation.\n" +
         "Ate Joy, Kuya Ben and Ma'am Cora come by every day (gold card).\n" +
         "Serve them well to become friends. Press Esc to pause."),
    };

    private Label _title = null!;
    private Label _body = null!;
    private Label _pageNumber = null!;
    private Button _back = null!;
    private Button _next = null!;
    private Button _close = null!;
    private int _page;
    private bool _tutorial;

    /// <summary>Raised when the player closes the panel.</summary>
    public event Action? Closed;

    public HowToPlayPanel()
    {
        // Works while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
    }

    protected override void BuildContent()
    {
        _title = AddLabel(Content, "", 11);
        _body = AddLabel(Content, "");
        _pageNumber = AddLabel(Content, "", 8);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.Alignment = BoxContainer.AlignmentMode.Center;
        Content.AddChild(buttons);

        _back = AddButton(buttons, "Back", () => ShowPage(_page - 1));
        _next = AddButton(buttons, "Next", () => ShowPage(_page + 1));
        _close = AddButton(buttons, "Close", Finish);
    }

    /// <summary>
    /// Opens on the first page. As Monday's tutorial the first title welcomes
    /// the player and the last button starts the day.
    /// </summary>
    public void Open(bool tutorial)
    {
        _tutorial = tutorial;
        ShowPage(0);
        Show();
    }

    private void ShowPage(int page)
    {
        _page = Mathf.Clamp(page, 0, Pages.Length - 1);

        (string title, string body) = Pages[_page];
        _title.Text = _tutorial && _page == 0 ? "Monday tutorial: " + title : title;
        _body.Text = body;
        _pageNumber.Text = $"Page {_page + 1} of {Pages.Length}";

        bool last = _page == Pages.Length - 1;
        _back.Disabled = _page == 0;
        _next.Visible = !last;
        _close.Text = _tutorial ? (last ? "Start Monday" : "Skip") : "Close";
    }

    private void Finish()
    {
        Hide();
        Closed?.Invoke();
    }
}
