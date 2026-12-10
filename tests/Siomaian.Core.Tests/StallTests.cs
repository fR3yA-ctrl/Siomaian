using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class StallTests
{
    [Fact]
    public void NewStall_HasItsEquipmentAndCondiments()
    {
        Stall stall = TestStalls.Create();

        Assert.Equal(8, stall.Steamer.Capacity);
        Assert.Equal(8f, stall.Steamer.CookingTime);
        Assert.Equal(45f, stall.Steamer.OvercookTime);
        Assert.Equal(8, stall.Calamansi.Capacity);
        Assert.Equal(10, stall.SoySauce.Capacity);
        Assert.Collection(stall.Condiments,
            c => Assert.Same(stall.Calamansi, c),
            c => Assert.Same(stall.SoySauce, c));
    }

    [Fact]
    public void PrepTaskList_CannotBeChangedFromOutside()
    {
        Stall stall = TestStalls.Create();
        var asList = (IList<PrepTask>)stall.PrepTasks;

        Assert.Throws<NotSupportedException>(() => asList.Add(stall.SliceTask));
    }

    // ---------- Prep completion ----------

    [Fact]
    public void NewStall_WithStock_IsNotPrepared()
    {
        Stall stall = TestStalls.Create();
        TestStalls.StockOneDay(stall);

        Assert.False(stall.IsPrepComplete());
    }

    [Fact]
    public void NewStall_WithNoStockAtAll_CountsAsPrepared()
    {
        // Nothing can be prepped, and that must not block the game.
        Assert.True(TestStalls.Create().IsPrepComplete());
    }

    [Fact]
    public void AllPrepDone_IsPrepared()
    {
        Stall stall = TestStalls.Create();

        TestStalls.FinishPrep(stall);

        Assert.True(stall.IsPrepComplete());
    }

    [Fact]
    public void OnePrepTaskMissing_IsNotPrepared()
    {
        Stall stall = TestStalls.Create();
        TestStalls.StockOneDay(stall);
        for (int i = 0; i < 4; i++)
            stall.PerformPrepTask(stall.SliceTask);
        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);
        // Siomai never steamed.

        Assert.False(stall.IsPrepComplete());
    }

    [Fact]
    public void PerformPrepTask_IgnoresAnotherStallsTask()
    {
        Stall mine = TestStalls.Create();
        Stall other = TestStalls.Create();
        other.Inventory.AddStock("Calamansi", 4);

        mine.PerformPrepTask(other.SliceTask);

        Assert.Equal(0, other.Calamansi.Quantity);
        Assert.Equal(4, other.Inventory.GetQuantity("Calamansi"));
    }

    [Fact]
    public void Update_RejectsNegativeTime()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TestStalls.Create().Update(-0.1f));
    }

    // ---------- What each phase allows ----------

    [Fact]
    public void DuringPrep_PlatingIsRefused_AndNothingIsUsedUp()
    {
        Stall stall = TestStalls.Create();
        TestStalls.FinishPrep(stall);   // no DayManager: the stall is in Prep
        Plate plate = new Plate();

        Assert.False(stall.CanAssemblePlates);
        Assert.False(stall.AddSiomaiToPlate(plate));
        Assert.False(stall.AddCalamansiToPlate(plate));
        Assert.False(stall.AddSoySauceToPlate(plate));
        Assert.False(stall.AddChiliSauceToPlate(plate));

        Assert.Equal(4, stall.Steamer.PieceCount);
        Assert.Equal(8, stall.Calamansi.Quantity);
        Assert.Equal(10, stall.SoySauce.Quantity);
        Assert.Equal(0, plate.SiomaiCount);
        Assert.False(plate.HasChiliSauce);
    }

    [Fact]
    public void WhileOpen_PrepCanStillBeDone()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);

        TestStalls.StartRawBatchWhileOpen(stall);

        Assert.True(stall.CanPrepare);
        Assert.True(stall.Steamer.IsRunning);
    }

    [Fact]
    public void AfterClose_PrepAndPlatingAreRefused()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        stall.AddCalamansiToPlate(new Plate());   // bowl 8 → 7, room to slice
        TestStalls.RunOutTheClock(day);
        stall.Inventory.AddStock("Calamansi", 1);

        stall.PerformPrepTask(stall.SliceTask);

        Assert.False(stall.CanPrepare);
        Assert.Equal(7, stall.Calamansi.Quantity);
        Assert.Equal(1, stall.Inventory.GetQuantity("Calamansi"));
        Assert.False(stall.AddChiliSauceToPlate(new Plate()));
    }

    // ---------- Discarding overcooked siomai ----------

    [Fact]
    public void DiscardOvercooked_DuringPrep_EmptiesTheSteamer()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(45f);

        Assert.True(stall.DiscardOvercookedSiomai());
        Assert.False(stall.Steamer.IsRunning);
    }

    [Fact]
    public void DiscardOvercooked_WhileOpen_IsAllowed()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        day.Update(35f, pendingCustomers: 0);   // 45 s in the steamer

        Assert.True(stall.DiscardOvercookedSiomai());
    }

    [Fact]
    public void DiscardOvercooked_AfterClose_IsRefused()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);   // siomai overcook while open

        Assert.False(stall.DiscardOvercookedSiomai());
        Assert.Equal(4, stall.Steamer.PieceCount);
    }

    [Fact]
    public void DiscardOvercooked_KeepsACookedBatch()
    {
        Stall stall = TestStalls.Create();
        TestStalls.FinishPrep(stall);

        Assert.False(stall.DiscardOvercookedSiomai());
        Assert.Equal(4, stall.Steamer.PieceCount);
    }

    // ---------- Building plates (while open) ----------

    [Fact]
    public void AddSiomai_FromEmptySteamer_Fails()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenWithoutStock(stall);
        Plate plate = new Plate();

        Assert.False(stall.AddSiomaiToPlate(plate));
        Assert.Equal(0, plate.SiomaiCount);
    }

    [Fact]
    public void AddSiomai_BeforeItIsCooked_GivesRawSiomai()
    {
        // Allowed on purpose: undercooked siomai lowers satisfaction.
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestStalls.StartRawBatchWhileOpen(stall);
        Plate plate = new Plate();

        Assert.True(stall.AddSiomaiToPlate(plate));
        Assert.Equal(CookingState.Raw, plate.Siomai[0]);
    }

    [Fact]
    public void AddSiomai_TakesFromTheSteamerOneAtATime()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        for (int i = 0; i < 4; i++)
            Assert.True(stall.AddSiomaiToPlate(plate));
        Assert.False(stall.AddSiomaiToPlate(plate));

        Assert.Equal(4, plate.SiomaiCount);
        Assert.Equal(0, stall.Steamer.PieceCount);
    }

    [Fact]
    public void AddCalamansi_WhenBowlIsEmpty_Fails()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenWithoutStock(stall);
        Plate plate = new Plate();

        Assert.False(stall.AddCalamansiToPlate(plate));
        Assert.Equal(0, plate.CalamansiCount);
    }

    [Fact]
    public void AddCalamansi_CanAddSeveralHalves()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        stall.AddCalamansiToPlate(plate);
        stall.AddCalamansiToPlate(plate);

        Assert.Equal(2, plate.CalamansiCount);
        Assert.Equal(6, stall.Calamansi.Quantity);
    }

    [Fact]
    public void AddSoySauce_WhenEmpty_Fails()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenWithoutStock(stall);
        Plate plate = new Plate();

        Assert.False(stall.AddSoySauceToPlate(plate));
        Assert.False(plate.HasSoySauce);
    }

    [Fact]
    public void AddSoySauce_Twice_OnlyUsesOne()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        Assert.True(stall.AddSoySauceToPlate(plate));
        Assert.False(stall.AddSoySauceToPlate(plate));

        Assert.Equal(9, stall.SoySauce.Quantity);
    }

    [Fact]
    public void AddChiliSauce_NeedsNoStock_ButOnlyOncePerPlate()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenWithoutStock(stall);
        Plate plate = new Plate();

        Assert.True(stall.AddChiliSauceToPlate(plate));
        Assert.False(stall.AddChiliSauceToPlate(plate));
        Assert.True(plate.HasChiliSauce);
    }

    // ---------- Price and end of day ----------

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10)]
    [InlineData(4, 40)]
    public void CalculatePrice_Is10PesosEach(int siomai, int expectedPesos)
    {
        Assert.Equal((decimal)expectedPesos, TestStalls.Create().CalculatePrice(siomai));
    }

    [Fact]
    public void CalculatePrice_RejectsNegativeCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TestStalls.Create().CalculatePrice(-1));
    }

    [Fact]
    public void ResetPreparation_EmptiesPrep_ButKeepsStockAndMoney()
    {
        Stall stall = TestStalls.Create(startingMoney: 750m);
        TestStalls.FinishPrep(stall);
        stall.Inventory.AddStock("RawSiomai", 5);
        stall.Inventory.AddStock("SoySauce", 6);
        stall.PerformPrepTask(stall.RefillTask);   // no effect: already full

        stall.ResetPreparation();

        Assert.True(stall.Calamansi.IsEmpty);
        Assert.True(stall.SoySauce.IsEmpty);
        Assert.False(stall.Steamer.IsRunning);
        Assert.False(stall.RefillTask.IsRefilling);
        Assert.Equal(5, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(750m, stall.Wallet.Balance);
    }
}
