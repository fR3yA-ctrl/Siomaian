using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// A whole week played through the real APIs, to check that the balance
/// lets a careful player pay Friday's rent.
/// </summary>
public class WeekScenarioTests
{
    // A modest week: 8 customers a day. Each orders 3 siomai, 1 calamansi
    // half and soy sauce (about an average order), and is served quickly.
    private const int CustomersPerDay = 8;
    private const int SiomaiPerOrder = 3;

    private static Order AverageOrder() => new Order(SiomaiPerOrder, 1, true, false);

    [Fact]
    public void ModestCarefulWeek_PaysFridayRent_AndWins()
    {
        Stall stall = Stall.CreateNewGame();
        DayManager day = new DayManager(stall);   // 180-second days
        decimal spentOnSupplies = 0m;

        for (int dayNumber = 1; dayNumber <= DayManager.TotalDays; dayNumber++)
        {
            Assert.Equal(dayNumber, day.CurrentDay);

            spentOnSupplies += BuyWhatTheDayNeeds(stall);
            Prep(stall, day);
            Assert.True(day.OpenStall());

            CustomerQueue queue = new CustomerQueue(day, stall);
            for (int i = 0; i < CustomersPerDay; i++)
                ServeOneCustomer(stall, day, queue);

            Assert.Equal(CustomersPerDay, day.CustomersServed);
            Assert.Equal(240m, day.DailyEarnings);   // 8 × 3 × ₱10
            Assert.Equal(40m, day.DailyTips);        // 8 × ₱5
            Assert.Equal(100, day.Reputation);

            // Nobody else comes; the day runs out and closes.
            day.Update(day.TimeRemaining, pendingCustomers: queue.Count);
            Assert.Equal(DayPhase.Close, day.CurrentPhase);

            if (!day.IsFinalDay)
                Assert.True(day.NextDay());
        }

        Assert.Equal(GameResult.Won, day.Result);
        Assert.Equal(460m, spentOnSupplies);   // 4 siomai, 1 calamansi, 2 soy sauce bundles
        // ₱500 + 40 × (₱30 + ₱5 tip) − ₱460 supplies − ₱1,000 rent
        Assert.Equal(440m, stall.Wallet.Balance);
    }

    /// <summary>Buys a bundle of anything that would run short today. Returns the cost.</summary>
    private static decimal BuyWhatTheDayNeeds(Stall stall)
    {
        decimal before = stall.Wallet.Balance;

        if (stall.Inventory.GetQuantity("RawSiomai") < CustomersPerDay * SiomaiPerOrder)
            Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        // 4 whole calamansi fill the bowl with 8 halves.
        if (stall.Inventory.GetQuantity("Calamansi") < 4)
            Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.Calamansi));

        // The soy sauce container holds 10.
        if (stall.Inventory.GetQuantity("SoySauce") < 10)
            Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.SoySauce));

        return before - stall.Wallet.Balance;
    }

    private static void Prep(Stall stall, DayManager day)
    {
        while (!stall.SliceTask.IsComplete())
            stall.PerformPrepTask(stall.SliceTask);

        stall.PerformPrepTask(stall.RefillTask);
        stall.PerformPrepTask(stall.SteamTask);
        Assert.Equal(Steamer.DefaultCapacity, stall.Steamer.PieceCount);

        // Soy sauce fills in 5 s; the siomai cook in 8, then go to the tray.
        day.Update(Steamer.DefaultCookingTime, pendingCustomers: 0);
        Assert.Equal(Steamer.DefaultCapacity, stall.TransferCookedSiomaiToTray());

        Assert.True(stall.IsPrepComplete());
    }

    private static void ServeOneCustomer(Stall stall, DayManager day, CustomerQueue queue)
    {
        TestCustomer customer = new TestCustomer(AverageOrder(), patience: 75f);
        Assert.True(queue.TryAddCustomer(customer));
        Assert.True(queue.TakeOrder(customer));

        Plate plate = new Plate();
        for (int i = 0; i < SiomaiPerOrder; i++)
        {
            // When the tray runs out, steam the next batch while the customer
            // waits, then move it to the tray.
            if (stall.TraySiomaiCount == 0)
            {
                stall.PerformPrepTask(stall.SteamTask);
                // Same order as the game: the queue first, then the day.
                queue.Update(Steamer.DefaultCookingTime);
                day.Update(Steamer.DefaultCookingTime, pendingCustomers: queue.Count);
                Assert.Equal(Steamer.DefaultCapacity, stall.TransferCookedSiomaiToTray());
            }

            Assert.True(stall.AddTraySiomaiToPlate(plate));
        }
        Assert.True(stall.AddCalamansiToPlate(plate));
        Assert.True(stall.AddSoySauceToPlate(plate));

        ServiceResult? result = queue.ServeCustomer(customer, plate);

        Assert.NotNull(result);
        Assert.Equal(CustomerReaction.VerySatisfied, result.Reaction);
    }
}
