using System;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// Shown when the stall closes: the day's results from the core, then either
/// a Next Day button or, once the game has ended, the ending and a Restart
/// Game button. The text is filled in when the panel opens, so it keeps the
/// day's statistics even though DayManager.NextDay resets them later.
/// </summary>
public partial class DayEndPanel : ModalPanel
{
    private Label _title = null!;
    private Label _body = null!;
    private Button _nextDay = null!;
    private Button _restart = null!;

    public event Action? NextDayPressed;
    public event Action? RestartPressed;

    protected override void BuildContent()
    {
        _title = AddLabel(Content, "", 11);
        _body = AddLabel(Content, "");

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.Alignment = BoxContainer.AlignmentMode.Center;
        Content.AddChild(buttons);

        _nextDay = AddButton(buttons, "Next Day", () => NextDayPressed?.Invoke());
        _restart = AddButton(buttons, "Restart Game", () => RestartPressed?.Invoke());
    }

    /// <summary>Fills in the closing day's results and shows the panel.</summary>
    public void ShowSummary(DayManager day, Stall stall, string dayName)
    {
        _title.Text = day.Result switch
        {
            GameResult.Won => "You made it through the week!",
            GameResult.LostRent => "Game over: the rent went unpaid",
            GameResult.LostReputation => "Game over: your reputation ran out",
            _ => $"End of {dayName}",
        };

        _title.AddThemeColorOverride(
            "font_color",
            day.Result is GameResult.LostRent or GameResult.LostReputation ? Warning : Ink);

        string text =
            $"Day {day.CurrentDay}/{DayManager.TotalDays}: {dayName}\n" +
            $"Customers served: {day.CustomersServed}\n" +
            $"Revenue: P{day.DailyEarnings:0}   Tips: P{day.DailyTips:0}\n" +
            $"Reputation: {day.Reputation}/100\n";

        if (day.Result == GameResult.Won)
            text += $"Friday rent paid: P{DayManager.FridayRent:0}\n";
        else if (day.Result == GameResult.LostRent)
            text += $"Friday rent of P{DayManager.FridayRent:0} was more than you had.\n";

        text +=
            $"Wallet: P{stall.Wallet.Balance:0}\n" +
            $"Raw supplies: {stall.Inventory.GetQuantity("RawSiomai")} siomai, " +
            $"{stall.Inventory.GetQuantity("Calamansi")} calamansi, " +
            $"{stall.Inventory.GetQuantity("SoySauce")} soy";

        if (!day.IsGameOver && day.IsTutorial)
            text += "\nTutorial over: reputation resets to 100 tomorrow.";

        _body.Text = text;

        // Same conditions DayManager.NextDay checks.
        _nextDay.Visible = !day.IsGameOver && !day.IsFinalDay;

        // Never leave the player without a way forward.
        _restart.Visible = !_nextDay.Visible;

        Show();
    }
}
