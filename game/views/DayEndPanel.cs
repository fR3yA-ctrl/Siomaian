using System;
using System.Linq;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// Shown when the stall closes: the day's results from the core, then either
/// a Next Day button or, once the game has ended, the ending, the week's
/// totals, a Restart Game button and a Main Menu button. The text is filled in when the panel
/// opens, so it keeps the day's statistics even though DayManager.NextDay
/// resets them later. Every number comes from the core.
/// </summary>
public partial class DayEndPanel : ModalPanel
{
    private Label _title = null!;
    private Label _body = null!;
    private Button _nextDay = null!;
    private Button _restart = null!;
    private Button _mainMenu = null!;

    public event Action? NextDayPressed;
    public event Action? RestartPressed;
    public event Action? MainMenuPressed;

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
        _mainMenu = AddButton(buttons, "Main Menu", () => MainMenuPressed?.Invoke());
    }

    /// <summary>
    /// Fills in the closing day's results (or, once the game is over, the
    /// week's) and shows the panel. <paramref name="saved"/> says whether
    /// the end-of-day save was written.
    /// </summary>
    public void ShowSummary(DayManager day, Stall stall, string dayName,
                            RegularRoster regulars, bool saved)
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

        string text = day.IsGameOver
            ? WeekSummary(day, stall, regulars)
            : DaySummary(day, stall, dayName, regulars);

        text += !saved
            ? "\nThe game could not be saved."
            : day.IsGameOver ? "\nResult saved." : "\nProgress saved.";

        _body.Text = text;

        // Same conditions DayManager.NextDay checks.
        _nextDay.Visible = !day.IsGameOver && !day.IsFinalDay;

        // Never leave the player without a way forward.
        _restart.Visible = !_nextDay.Visible;

        // Victory or defeat: the result is already saved, so nothing is lost.
        _mainMenu.Visible = day.IsGameOver;

        Show();
    }

    private static string DaySummary(DayManager day, Stall stall, string dayName, RegularRoster regulars)
    {
        string text =
            $"Day {day.CurrentDay}/{DayManager.TotalDays}: {dayName}\n" +
            $"Customers served: {day.CustomersServed}\n" +
            $"Revenue: P{day.DailyEarnings:0}   Tips: P{day.DailyTips:0}\n" +
            $"Reputation: {day.Reputation}/100\n";

        text +=
            $"Wallet: P{stall.Wallet.Balance:0}\n" +
            $"Raw supplies: {stall.Inventory.GetQuantity("RawSiomai")} siomai, " +
            $"{stall.Inventory.GetQuantity("Calamansi")} calamansi, " +
            $"{stall.Inventory.GetQuantity("SoySauce")} soy";

        text += "\n" + Friendships(regulars);

        if (day.IsTutorial)
            text += "\nTutorial over: reputation resets to 100 tomorrow.";

        return text;
    }

    /// <summary>The whole week, from the core's running totals.</summary>
    private static string WeekSummary(DayManager day, Stall stall, RegularRoster regulars)
    {
        string rent = day.Result switch
        {
            GameResult.Won => $"Rent paid: P{day.RentPaid:0}",
            GameResult.LostRent => $"Rent of P{DayManager.FridayRent:0} was more than you had.",
            _ => "Rent: not reached (the week ended early)",
        };

        return
            $"Week summary (ended on day {day.CurrentDay} of {DayManager.TotalDays})\n" +
            $"Customers served: {day.WeekCustomersServed}\n" +
            $"Sales: P{day.WeekEarnings:0}   Tips: P{day.WeekTips:0}\n" +
            $"{rent}\n" +
            $"Final wallet: P{stall.Wallet.Balance:0}\n" +
            $"Final reputation: {day.Reputation}/100\n" +
            Friendships(regulars);
    }

    private static string Friendships(RegularRoster regulars) =>
        "Friendship: " + string.Join(", ",
            regulars.Regulars.Select(r => $"{r.Name} {r.Friendship}/{Regular.MaxFriendship}"));
}
