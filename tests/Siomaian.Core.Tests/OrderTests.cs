using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class MenuItemTests
{
    [Fact]
    public void PorkSiomai_IsAMenuItem_AtTheStallPrice()
    {
        MenuItem item = new PorkSiomai();

        Assert.Equal("Pork Siomai", item.Name);
        Assert.Equal(Stall.SiomaiPrice, item.Price);
        Assert.Equal(10m, item.Price);
    }
}

public class OrderTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Order_HoldsOnePorkSiomaiPerPiece_AndCosts10Each(int siomai)
    {
        Order order = new Order(siomai, 1, true, false);

        Assert.Equal(siomai, order.SiomaiCount);
        Assert.Equal(siomai, order.Items.Count);
        Assert.All(order.Items, item => Assert.IsType<PorkSiomai>(item));
        Assert.Equal(siomai * 10m, order.TotalPrice);
    }

    [Fact]
    public void Order_KeepsItsCondiments()
    {
        Order order = new Order(3, 2, false, true);

        Assert.Equal(2, order.CalamansiCount);
        Assert.False(order.RequiresSoySauce);
        Assert.True(order.RequiresChiliSauce);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    public void Order_RejectsSiomaiCountsOutside2To4(int siomai)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Order(siomai, 0, false, false));
    }

    [Fact]
    public void Order_RejectsNegativeCalamansi()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Order(2, -1, false, false));
    }

    [Fact]
    public void OrderItems_CannotBeChangedFromOutside()
    {
        Order order = TestCustomer.SimpleOrder();
        var asList = (IList<MenuItem>)order.Items;

        Assert.Throws<NotSupportedException>(() => asList.Add(new PorkSiomai()));
        Assert.Equal(20m, order.TotalPrice);
    }

    [Fact]
    public void MatchesPlate_TrueForTheExactPlate()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);

        Plate plate = TestStalls.BuildSimplePlate(stall);

        Assert.True(TestCustomer.SimpleOrder().MatchesPlate(plate));
    }

    [Fact]
    public void MatchesPlate_FalseWhenAnythingDiffers()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);

        Plate plate = TestStalls.BuildPlate(stall, 2, 1, soySauce: true, chili: true);

        Assert.False(TestCustomer.SimpleOrder().MatchesPlate(plate));
    }
}
