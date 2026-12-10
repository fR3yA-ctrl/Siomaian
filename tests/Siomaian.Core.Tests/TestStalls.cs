using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// Shared setup for the tests: builds stalls and finishes prep so each test
/// only has to show the behavior it is about.
/// </summary>
internal static class TestStalls
{
    public static Stall Create(decimal startingMoney = 500m)
    {
        return new Stall(new Inventory(), new Wallet(startingMoney));
    }

    /// <summary>
    /// Stocks one day's supplies and does every prep task, so the stall
    /// is ready to open: 8 calamansi halves, 10 soy sauce, 4 cooked siomai.
    /// </summary>
    public static void FinishPrep(Stall stall)
    {
        stall.Inventory.AddStock("Calamansi", 4);
        stall.Inventory.AddStock("SoySauce", 10);
        stall.Inventory.AddStock("RawSiomai", 4);

        for (int i = 0; i < 4; i++)
        {
            stall.PerformPrepTask(stall.SliceTask);
        }

        // Refills 2 units a second, so 5 seconds fills all 10.
        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);

        // Cooked after 10 seconds.
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);
    }
}
