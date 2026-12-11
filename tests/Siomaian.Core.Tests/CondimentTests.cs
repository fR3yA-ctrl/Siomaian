using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class CondimentTests
{
    [Fact]
    public void Subclasses_AreCondiments_WithTheirOwnNames()
    {
        Condiment calamansi = new Calamansi(8);
        Condiment soySauce = new SoySauce(10);

        Assert.Equal("Calamansi", calamansi.Name);
        Assert.Equal("Soy Sauce", soySauce.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_RejectsZeroOrNegativeCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoySauce(capacity));
    }

    [Fact]
    public void NewCondiment_IsEmpty()
    {
        SoySauce soySauce = new SoySauce(10);

        Assert.Equal(0, soySauce.Quantity);
        Assert.True(soySauce.IsEmpty);
        Assert.False(soySauce.IsFull);
        Assert.Equal(10, soySauce.AvailableSpace);
    }

    [Fact]
    public void Add_FillsUpToCapacity()
    {
        SoySauce soySauce = new SoySauce(10);

        soySauce.Add(10);

        Assert.True(soySauce.IsFull);
        Assert.Equal(0, soySauce.AvailableSpace);
    }

    [Fact]
    public void Add_NeverGoesPastCapacity()
    {
        SoySauce soySauce = new SoySauce(10);
        soySauce.Add(8);

        soySauce.Add(5);

        Assert.Equal(10, soySauce.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Add_RejectsZeroOrNegative(int amount)
    {
        SoySauce soySauce = new SoySauce(10);

        Assert.Throws<ArgumentOutOfRangeException>(() => soySauce.Add(amount));
    }

    [Fact]
    public void TryConsume_AllOfIt_LeavesItEmpty()
    {
        Calamansi calamansi = new Calamansi(8);
        calamansi.Add(3);

        Assert.True(calamansi.TryConsume(3));
        Assert.True(calamansi.IsEmpty);
    }

    [Fact]
    public void TryConsume_MoreThanThereIs_Fails_AndTakesNothing()
    {
        Calamansi calamansi = new Calamansi(8);
        calamansi.Add(3);

        Assert.False(calamansi.TryConsume(4));
        Assert.Equal(3, calamansi.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryConsume_ZeroOrNegative_Fails(int amount)
    {
        Calamansi calamansi = new Calamansi(8);
        calamansi.Add(3);

        Assert.False(calamansi.TryConsume(amount));
        Assert.Equal(3, calamansi.Quantity);
    }

    [Fact]
    public void Clear_EmptiesIt()
    {
        Calamansi calamansi = new Calamansi(8);
        calamansi.Add(8);

        calamansi.Clear();

        Assert.True(calamansi.IsEmpty);
    }
}
