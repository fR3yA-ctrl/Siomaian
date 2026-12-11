using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class PrepTaskTests
{
    [Fact]
    public void StallHasThreePrepTasks_InOrder_WithNames()
    {
        Stall stall = TestStalls.Create();

        Assert.Collection(stall.PrepTasks,
            task => Assert.Equal("Slice Calamansi", task.Name),
            task => Assert.Equal("Refill Soy Sauce", task.Name),
            task => Assert.Equal("Steam Siomai", task.Name));
    }

    // ---------- Slice calamansi ----------

    [Fact]
    public void SliceCalamansi_ConsumesOneFruit_AndMakesTwoHalves()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("Calamansi", 3);

        stall.PerformPrepTask(stall.SliceTask);

        Assert.Equal(2, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(2, stall.Calamansi.Quantity);
    }

    [Fact]
    public void SliceCalamansi_WithNoFruit_DoesNothing()
    {
        Stall stall = TestStalls.Create();

        stall.PerformPrepTask(stall.SliceTask);

        Assert.Equal(0, stall.Calamansi.Quantity);
    }

    [Fact]
    public void SliceCalamansi_IsCompleteWhenTheBowlIsFull()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("Calamansi", 4);

        for (int i = 0; i < 3; i++)
            stall.PerformPrepTask(stall.SliceTask);
        Assert.False(stall.SliceTask.IsComplete());

        stall.PerformPrepTask(stall.SliceTask);
        Assert.True(stall.SliceTask.IsComplete());
    }

    [Fact]
    public void SliceCalamansi_WhenBowlIsFull_DoesNotUseMoreFruit()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("Calamansi", 6);
        for (int i = 0; i < 4; i++)
            stall.PerformPrepTask(stall.SliceTask);

        stall.PerformPrepTask(stall.SliceTask);

        Assert.Equal(2, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(8, stall.Calamansi.Quantity);
    }

    // ---------- Refill soy sauce ----------

    [Fact]
    public void RefillSoySauce_FillsTheContainerGradually()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 20);

        stall.PerformPrepTask(stall.RefillTask);

        // After 1 second: 2 units in, still refilling.
        stall.Update(1f);
        Assert.Equal(2, stall.SoySauce.Quantity);
        Assert.True(stall.RefillTask.IsRefilling);

        // After 4 more seconds: full (10), and refilling stops by itself.
        stall.Update(4f);
        Assert.True(stall.SoySauce.IsFull);
        Assert.False(stall.RefillTask.IsRefilling);
        Assert.Equal(10, stall.Inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void RefillSoySauce_KeepsPartProgressBetweenFrames()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 10);
        stall.PerformPrepTask(stall.RefillTask);

        stall.Update(0.25f);
        Assert.Equal(0, stall.SoySauce.Quantity);

        stall.Update(0.25f);
        Assert.Equal(1, stall.SoySauce.Quantity);
    }

    [Fact]
    public void RefillSoySauce_StartingTwice_DoesNotDoubleTheSpeed()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 10);

        stall.PerformPrepTask(stall.RefillTask);
        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(1f);

        Assert.Equal(2, stall.SoySauce.Quantity);
        Assert.Equal(8, stall.Inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void RefillSoySauce_StopsWhenStockRunsOut()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 3);
        stall.PerformPrepTask(stall.RefillTask);

        stall.Update(5f);

        Assert.Equal(3, stall.SoySauce.Quantity);
        Assert.False(stall.RefillTask.IsRefilling);
        Assert.Equal(0, stall.Inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void RefillSoySauce_WhenFull_DoesNotStart()
    {
        Stall stall = TestStalls.Create();
        stall.SoySauce.Add(10);

        stall.PerformPrepTask(stall.RefillTask);

        Assert.False(stall.RefillTask.IsRefilling);
    }

    // ---------- Steam siomai ----------

    [Fact]
    public void SteamFor8Seconds_SiomaiIsCooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        stall.Update(7f);
        Assert.Equal(CookingState.Raw, stall.Steamer.State);

        stall.Update(1f);
        Assert.Equal(CookingState.Cooked, stall.Steamer.State);
    }

    [Fact]
    public void SteamFor45Seconds_SiomaiIsOvercooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        stall.Update(44f);
        Assert.Equal(CookingState.Cooked, stall.Steamer.State);   // still safe

        stall.Update(1f);

        Assert.Equal(CookingState.Overcooked, stall.Steamer.State);
    }

    [Fact]
    public void SteamSiomai_LoadsAtMostTheSteamersCapacity()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 10);

        stall.PerformPrepTask(stall.SteamTask);

        Assert.Equal(8, stall.Steamer.PieceCount);
        Assert.Equal(2, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void SteamSiomai_WithNoStockAtAll_DoesNotStart_ButCountsAsDone()
    {
        Stall stall = TestStalls.Create();

        stall.PerformPrepTask(stall.SteamTask);

        Assert.False(stall.Steamer.IsRunning);
        Assert.True(stall.SteamTask.IsComplete());   // nothing left to steam
    }

    [Fact]
    public void SteamSiomai_CookedPartialBatch_IsDone_EvenWithRawStockLeft()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 2);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);
        stall.Inventory.AddStock("RawSiomai", 10);   // more stock turns up afterwards

        Assert.Equal(2, stall.Steamer.PieceCount);
        Assert.True(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void SteamSiomai_EmptySteamer_WithRawStockLeft_IsNotDone()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 1);

        Assert.False(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void SteamSiomai_PartialBatch_IsNotDoneUntilCooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 3);

        stall.PerformPrepTask(stall.SteamTask);

        Assert.Equal(3, stall.Steamer.PieceCount);
        Assert.False(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void RefillSoySauce_IsNotDone_WhileStockRemainsAndThereIsRoom()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 10);
        stall.PerformPrepTask(stall.RefillTask);

        stall.Update(1f);

        Assert.False(stall.RefillTask.IsComplete());
    }

    [Fact]
    public void SliceCalamansi_BowlWithRoomForOnlyOneHalf_CountsAsDone()
    {
        // An odd-sized bowl ends with 1 free space, and a fruit makes 2 halves.
        Inventory inventory = new Inventory();
        inventory.AddStock("Calamansi", 10);
        Calamansi bowl = new Calamansi(7);
        SliceCalamansiTask task = new SliceCalamansiTask(inventory, bowl);

        for (int i = 0; i < 3; i++)
            task.Perform();

        Assert.Equal(6, bowl.Quantity);
        Assert.True(task.IsComplete());
    }

    [Fact]
    public void SteamSiomai_StartingAgainWhileSteaming_DoesNotUseMoreStock()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 12);
        stall.PerformPrepTask(stall.SteamTask);   // loads 8

        stall.PerformPrepTask(stall.SteamTask);

        Assert.Equal(4, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void SteamSiomai_IsCompleteOnlyWhileCooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        Assert.False(stall.SteamTask.IsComplete());   // raw

        stall.Update(10f);
        Assert.True(stall.SteamTask.IsComplete());    // cooked

        stall.Update(35f);                            // 45 s in the steamer
        Assert.False(stall.SteamTask.IsComplete());   // overcooked
    }

    // ---------- Gameplay issues: can prep get stuck? ----------
    // Prep has to finish before the stall can open, and there is no way to
    // buy more stock yet. If prep can never finish, the game is stuck.

    [Fact]
    public void ShortOnRawSiomai_PrepCanStillBeFinished()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 3);

        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);

        // All the stock there is has been steamed and is cooked.
        Assert.True(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void ShortOnCalamansi_PrepCanStillBeFinished()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("Calamansi", 3);

        for (int i = 0; i < 3; i++)
            stall.PerformPrepTask(stall.SliceTask);

        // Every fruit there is has been sliced.
        Assert.True(stall.SliceTask.IsComplete());
    }

    [Fact]
    public void ShortOnSoySauce_PrepCanStillBeFinished()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("SoySauce", 5);

        stall.PerformPrepTask(stall.RefillTask);
        stall.Update(5f);

        // All the soy sauce there is has been poured in.
        Assert.True(stall.RefillTask.IsComplete());
    }

    [Fact]
    public void OvercookedDuringPrep_DiscardingThenSteamingAgainLetsPrepFinish()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 16);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(45f);   // left too long: overcooked

        Assert.True(stall.DiscardOvercookedSiomai());
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(10f);

        Assert.True(stall.SteamTask.IsComplete());
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void OvercookedBatch_IsNotReplacedWithoutDiscarding()
    {
        // Discarding is a manual step: steaming again on top of an
        // overcooked batch does nothing and uses no stock.
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 16);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(45f);

        stall.PerformPrepTask(stall.SteamTask);

        Assert.Equal(CookingState.Overcooked, stall.Steamer.State);
        Assert.Equal(8, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.False(stall.SteamTask.IsComplete());
    }

    [Fact]
    public void OvercookedWithNoStockLeft_DiscardingStillLetsPrepFinish()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);
        stall.Update(45f);

        stall.DiscardOvercookedSiomai();

        Assert.True(stall.SteamTask.IsComplete());
    }
}
