using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// The serving tray: cooked batches move into it from the steamer, put-back
/// siomai join it, and plates are built from it.
/// </summary>
public class ServingTrayTests
{
    /// <summary>Steams one batch from the stock on hand and lets it cook.</summary>
    private static void SteamAndCook(Stall stall)
    {
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(Steamer.DefaultCookingTime);
        Assert.Equal(CookingState.Cooked, stall.Steamer.State);
    }

    /// <summary>Every siomai the stall has: raw stock, steamer, tray and the given plates.</summary>
    private static int AllSiomai(Stall stall, params Plate[] plates) =>
        stall.Inventory.GetQuantity("RawSiomai")
        + stall.Steamer.PieceCount
        + stall.TraySiomaiCount
        + plates.Sum(p => p.SiomaiCount);

    /// <summary>Slices calamansi and fills the soy sauce, so only the siomai decide prep.</summary>
    private static void PrepCondiments(Stall stall)
    {
        stall.Inventory.AddStock("Calamansi", 4);
        stall.Inventory.AddStock("SoySauce", 10);
        for (int i = 0; i < 4; i++)
            stall.PerformPrepTask(stall.SliceTask);
        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);
    }

    // ---------- Moving a cooked batch ----------

    [Fact]
    public void TheTray_Holds16()
    {
        Assert.Equal(16, Stall.TrayCapacity);
        Assert.Equal(16, TestStalls.Create().TrayAvailableSpace);
    }

    [Fact]
    public void CookedBatch_MovesIntoTheTray_AndEmptiesTheSteamer()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 8);
        SteamAndCook(stall);

        Assert.Equal(8, stall.TransferCookedSiomaiToTray());

        Assert.Equal(0, stall.Steamer.PieceCount);
        Assert.False(stall.Steamer.IsRunning);
        Assert.Equal(8, stall.TraySiomaiCount);
        Assert.All(stall.TraySiomai, state => Assert.Equal(CookingState.Cooked, state));
    }

    [Fact]
    public void RawBatch_CannotBeMoved()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 8);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(7f);

        Assert.Equal(0, stall.TransferCookedSiomaiToTray());

        Assert.Equal(8, stall.Steamer.PieceCount);
        Assert.Equal(7f, stall.Steamer.ElapsedTime);
        Assert.Equal(0, stall.TraySiomaiCount);
    }

    [Fact]
    public void OvercookedBatch_CannotBeMoved()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 8);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(Steamer.DefaultOvercookTime);

        Assert.Equal(0, stall.TransferCookedSiomaiToTray());

        Assert.Equal(8, stall.Steamer.PieceCount);
        Assert.Equal(0, stall.TraySiomaiCount);
    }

    [Fact]
    public void EmptySteamer_MovesNothing()
    {
        Stall stall = TestStalls.Create();

        Assert.Equal(0, stall.TransferCookedSiomaiToTray());
        Assert.Equal(0, stall.TraySiomaiCount);
    }

    [Fact]
    public void Moving_WorksWhileOpen_ButNotAfterClose()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);   // 4 cooked in the steamer

        Assert.Equal(4, stall.TransferCookedSiomaiToTray());

        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(Steamer.DefaultCookingTime);
        TestStalls.RunOutTheClock(day);

        Assert.Equal(0, stall.TransferCookedSiomaiToTray());
        Assert.Equal(4, stall.Steamer.PieceCount);
    }

    [Fact]
    public void OnceTheSteamerIsEmpty_AnotherBatchCanBeSteamed()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 16);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();

        stall.PerformPrepTask(stall.SteamTask);

        Assert.Equal(8, stall.Steamer.PieceCount);
        Assert.Equal(CookingState.Raw, stall.Steamer.State);
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    // ---------- Capacity and partial moves ----------

    [Fact]
    public void FullTray_TakesNothing_AndTheBatchStaysInTheSteamer()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 24);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();
        Assert.True(stall.IsTrayFull);
        SteamAndCook(stall);

        Assert.Equal(0, stall.TransferCookedSiomaiToTray());

        Assert.Equal(16, stall.TraySiomaiCount);
        Assert.Equal(8, stall.Steamer.PieceCount);
    }

    [Fact]
    public void PartialMove_FillsTheTray_AndTheRestKeepCookingInTheSteamer()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 24);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();                  // tray 16/16
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);                                   // third batch cooked, 10 s in
        Assert.True(day.OpenStall());
        Plate plate = new Plate();
        for (int i = 0; i < 3; i++)
            Assert.True(stall.AddTraySiomaiToPlate(plate));  // tray 13/16

        Assert.Equal(3, stall.TransferCookedSiomaiToTray());

        Assert.True(stall.IsTrayFull);
        Assert.Equal(5, stall.Steamer.PieceCount);
        Assert.Equal(10f, stall.Steamer.ElapsedTime);         // not restarted
        Assert.Equal(CookingState.Cooked, stall.Steamer.State);

        // The pieces left behind still overcook; the tray's never do.
        day.Update(35f, pendingCustomers: 0);
        Assert.Equal(CookingState.Overcooked, stall.Steamer.State);
        Assert.All(stall.TraySiomai, state => Assert.Equal(CookingState.Cooked, state));
    }

    [Fact]
    public void ReturningToAFullTray_IsRefused_AndThePlateKeepsItsSiomai()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 24);
        SteamAndCook(stall);
        Assert.True(day.OpenStall());
        Plate plate = TestStalls.BuildPlate(stall, 2, 0, false, false);   // from the steamer
        stall.TransferCookedSiomaiToTray();                               // tray 6
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();                               // tray 14
        SteamAndCook(stall);
        Assert.Equal(2, stall.TransferCookedSiomaiToTray());              // tray 16, 6 left in the steamer
        Assert.True(stall.IsTrayFull);

        Assert.False(stall.ReturnSiomaiFromPlate(plate));

        Assert.Equal(2, plate.SiomaiCount);
        Assert.Equal(16, stall.TraySiomaiCount);
    }

    // ---------- Cooking quality ----------

    [Fact]
    public void SiomaiInTheTray_NeverOvercook()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 8);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();
        Assert.True(day.OpenStall());

        day.Update(170f, pendingCustomers: 0);   // far past the 45-second overcook time
        Plate plate = new Plate();
        Assert.True(stall.AddTraySiomaiToPlate(plate));

        Assert.Equal(CookingState.Cooked, plate.Siomai[0]);
        Assert.True(plate.IsProperlyCooked);
    }

    [Fact]
    public void ReturnedSiomai_JoinTheSameTray_KeepingTheirState_AfterTheOthers()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);                       // 4 cooked in the steamer
        Plate overcooked = new Plate();
        stall.Update(35f);                               // the steamer overcooks
        Assert.True(stall.AddSiomaiToPlate(overcooked)); // straight from the steamer
        Assert.True(stall.DiscardOvercookedSiomai());
        TestStalls.StartRawBatchWhileOpen(stall);
        stall.Update(Steamer.DefaultCookingTime);
        stall.TransferCookedSiomaiToTray();              // 4 cooked in the tray

        Assert.True(stall.ReturnSiomaiFromPlate(overcooked));

        Assert.Equal(
            new[] { CookingState.Cooked, CookingState.Cooked, CookingState.Cooked,
                    CookingState.Cooked, CookingState.Overcooked },
            stall.TraySiomai);
    }

    // ---------- Building plates ----------

    [Fact]
    public void AddTraySiomai_NeverTakesFromTheSteamer()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);                       // 4 cooked, tray empty
        Plate plate = new Plate();

        Assert.False(stall.AddTraySiomaiToPlate(plate));

        Assert.Equal(0, plate.SiomaiCount);
        Assert.Equal(4, stall.Steamer.PieceCount);
    }

    [Fact]
    public void AddTraySiomai_TakesThemInTheOrderTheyArrived()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.TransferCookedSiomaiToTray();
        Plate plate = new Plate();

        Assert.True(stall.AddTraySiomaiToPlate(plate));

        Assert.Equal(3, stall.TraySiomaiCount);
        Assert.Equal(CookingState.Cooked, plate.Siomai[0]);
    }

    [Fact]
    public void AddTraySiomai_IsRefusedDuringPrep()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 8);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();

        Assert.False(stall.AddTraySiomaiToPlate(new Plate()));
        Assert.Equal(8, stall.TraySiomaiCount);
    }

    // ---------- Nothing is created or lost ----------

    [Fact]
    public void MovingPlatingAndReturning_NeverCreateOrLoseSiomai()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 20);
        Assert.Equal(20, AllSiomai(stall));

        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();
        Assert.Equal(20, AllSiomai(stall));

        SteamAndCook(stall);
        Assert.True(day.OpenStall());
        Plate a = new Plate(), b = new Plate();
        for (int i = 0; i < 3; i++)
            stall.AddTraySiomaiToPlate(a);
        stall.AddTraySiomaiToPlate(b);
        Assert.Equal(20, AllSiomai(stall, a, b));

        stall.ReturnSiomaiFromPlate(a);
        stall.TransferCookedSiomaiToTray();
        Assert.Equal(20, AllSiomai(stall, a, b));
        Assert.Equal(4, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(0, stall.Steamer.PieceCount);
        Assert.Equal(13, stall.TraySiomaiCount);
    }

    // ---------- Prep and the next day ----------

    [Fact]
    public void MovingTheBatchToTheTray_StillLetsTheStallOpen_WithRawStockLeft()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 20);
        SteamAndCook(stall);
        Assert.True(stall.IsPrepComplete());

        stall.TransferCookedSiomaiToTray();

        Assert.Equal(0, stall.Steamer.PieceCount);
        Assert.Equal(12, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.True(stall.SteamTask.IsComplete());
        Assert.True(day.OpenStall());
    }

    [Fact]
    public void WithNothingSteamed_AndRawStockLeft_PrepIsNotDone()
    {
        Stall stall = TestStalls.Create();
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 8);

        Assert.False(stall.SteamTask.IsComplete());
        Assert.False(stall.IsPrepComplete());
    }

    [Fact]
    public void ARawBatch_StillHoldsUpPrep_EvenWithSiomaiInTheTray()
    {
        Stall stall = TestStalls.Create();
        PrepCondiments(stall);
        stall.Inventory.AddStock("RawSiomai", 16);
        SteamAndCook(stall);
        stall.TransferCookedSiomaiToTray();

        stall.PerformPrepTask(stall.SteamTask);   // raw

        Assert.False(stall.SteamTask.IsComplete());
        stall.Update(Steamer.DefaultCookingTime);
        Assert.True(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void TheNextDay_StartsWithAnEmptyTray()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        stall.TransferCookedSiomaiToTray();
        Assert.Equal(4, stall.TraySiomaiCount);
        TestStalls.RunOutTheClock(day);

        Assert.True(day.NextDay());

        Assert.Equal(0, stall.TraySiomaiCount);
        Assert.Equal(Stall.TrayCapacity, stall.TrayAvailableSpace);
    }
}
