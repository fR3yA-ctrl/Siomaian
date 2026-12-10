using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class PrepTaskTests
{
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
    public void SteamFor10Seconds_SiomaiIsCooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        stall.Update(9f);
        Assert.Equal(CookingState.Raw, stall.Steamer.State);

        stall.Update(1f);
        Assert.Equal(CookingState.Cooked, stall.Steamer.State);
    }

    [Fact]
    public void SteamFor20Seconds_SiomaiIsOvercooked()
    {
        Stall stall = TestStalls.Create();
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        stall.Update(20f);

        Assert.Equal(CookingState.Overcooked, stall.Steamer.State);
    }
}
