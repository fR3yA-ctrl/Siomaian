using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// Shared setup for the tests: builds stalls and finishes prep so each test
/// only has to show the behavior it is about.
/// </summary>
internal static class TestStalls
{
    public const float ServiceDuration = 180f;

    public static Stall Create(decimal startingMoney = 500m)
    {
        return new Stall(new Inventory(), new Wallet(startingMoney));
    }

    /// <summary>Adds exactly one day's supplies: 4 calamansi, 10 soy sauce, 4 raw siomai.</summary>
    public static void StockOneDay(Stall stall)
    {
        stall.Inventory.AddStock("Calamansi", 4);
        stall.Inventory.AddStock("SoySauce", 10);
        stall.Inventory.AddStock("RawSiomai", 4);
    }

    /// <summary>
    /// Stocks one day's supplies and does every prep task, so the stall
    /// is ready to open: 8 calamansi halves, 10 soy sauce, 4 cooked siomai.
    /// </summary>
    public static void FinishPrep(Stall stall)
    {
        StockOneDay(stall);

        for (int i = 0; i < 4; i++)
        {
            stall.PerformPrepTask(stall.SliceTask);
        }

        // Refills 2 units a second, so 5 seconds fills all 10.
        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);

        // Cooked after 8 seconds; 10 leaves 35 s before it overcooks at 45.
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);
    }

    /// <summary>
    /// Does every prep task with whatever stock is already in the inventory
    /// (adds none): fills the bowl, the soy sauce and one batch of siomai.
    /// </summary>
    public static void FinishPrepWithStockOnHand(Stall stall)
    {
        for (int i = 0; i < 4; i++)
            stall.PerformPrepTask(stall.SliceTask);

        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);

        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);
    }

    /// <summary>A day that has finished prep and is in the Open phase.</summary>
    public static DayManager OpenDay(Stall stall)
    {
        DayManager day = new DayManager(stall, ServiceDuration);
        FinishPrep(stall);
        Assert.True(day.OpenStall());
        return day;
    }

    /// <summary>
    /// A day opened with no stock at all. Allowed, because running out of
    /// ingredients must not stop the player from going on.
    /// </summary>
    public static DayManager OpenWithoutStock(Stall stall)
    {
        DayManager day = new DayManager(stall, ServiceDuration);
        Assert.True(day.OpenStall());
        return day;
    }

    /// <summary>
    /// While open: empties the steamer onto a spare plate, then starts a
    /// new batch of 4, so the steamer holds raw siomai.
    /// </summary>
    public static void StartRawBatchWhileOpen(Stall stall)
    {
        Plate spare = new Plate();
        while (stall.AddSiomaiToPlate(spare)) { }

        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);
        Assert.Equal(CookingState.Raw, stall.Steamer.State);
    }

    /// <summary>Builds a plate while the stall is open; every addition must succeed.</summary>
    public static Plate BuildPlate(
        Stall stall, int siomai, int calamansi, bool soySauce, bool chili)
    {
        Plate plate = new Plate();
        for (int i = 0; i < siomai; i++)
            Assert.True(stall.AddSiomaiToPlate(plate));
        for (int i = 0; i < calamansi; i++)
            Assert.True(stall.AddCalamansiToPlate(plate));
        if (soySauce)
            Assert.True(stall.AddSoySauceToPlate(plate));
        if (chili)
            Assert.True(stall.AddChiliSauceToPlate(plate));
        return plate;
    }

    /// <summary>The plate for <see cref="TestCustomer.SimpleOrder"/>.</summary>
    public static Plate BuildSimplePlate(Stall stall) =>
        BuildPlate(stall, siomai: 2, calamansi: 1, soySauce: true, chili: false);

    /// <summary>Lets the timer run out with nobody waiting, closing the day.</summary>
    public static void RunOutTheClock(DayManager day)
    {
        day.Update(ServiceDuration, pendingCustomers: 0);
    }

    /// <summary>Closes the current day and plays empty days until Friday is open.</summary>
    public static void AdvanceToFridayOpen(Stall stall, DayManager day)
    {
        while (!day.IsFinalDay)
        {
            RunOutTheClock(day);
            Assert.True(day.NextDay());
            FinishPrep(stall);
            Assert.True(day.OpenStall());
        }
    }
}
