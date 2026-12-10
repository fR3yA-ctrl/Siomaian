using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class InventoryTests
{
    [Fact]
    public void UnknownItem_HasZeroQuantity()
    {
        Assert.Equal(0, new Inventory().GetQuantity("RawSiomai"));
    }

    [Fact]
    public void AddStock_AddsUpOverSeveralCalls()
    {
        Inventory inventory = new Inventory();

        inventory.AddStock("RawSiomai", 3);
        inventory.AddStock("RawSiomai", 2);

        Assert.Equal(5, inventory.GetQuantity("RawSiomai"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddStock_RejectsZeroOrNegative(int amount)
    {
        Inventory inventory = new Inventory();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.AddStock("RawSiomai", amount));
        Assert.Equal(0, inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void TryConsume_ExactAmount_Succeeds_AndLeavesZero()
    {
        Inventory inventory = new Inventory();
        inventory.AddStock("SoySauce", 4);

        Assert.True(inventory.TryConsume("SoySauce", 4));
        Assert.Equal(0, inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void TryConsume_MoreThanInStock_Fails_AndTakesNothing()
    {
        Inventory inventory = new Inventory();
        inventory.AddStock("SoySauce", 4);

        Assert.False(inventory.TryConsume("SoySauce", 5));
        Assert.Equal(4, inventory.GetQuantity("SoySauce"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void TryConsume_ZeroOrNegative_Fails_AndTakesNothing(int amount)
    {
        Inventory inventory = new Inventory();
        inventory.AddStock("SoySauce", 4);

        Assert.False(inventory.TryConsume("SoySauce", amount));
        Assert.Equal(4, inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void TryConsume_UnknownItem_Fails()
    {
        Assert.False(new Inventory().TryConsume("Gulaman", 1));
    }

    [Fact]
    public void Items_AreTrackedSeparately()
    {
        Inventory inventory = new Inventory();
        inventory.AddStock("Calamansi", 3);
        inventory.AddStock("RawSiomai", 3);

        inventory.TryConsume("Calamansi", 2);

        Assert.Equal(1, inventory.GetQuantity("Calamansi"));
        Assert.Equal(3, inventory.GetQuantity("RawSiomai"));
    }
}
