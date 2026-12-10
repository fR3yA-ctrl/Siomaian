using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class PlateTests
{
    [Fact]
    public void NewPlate_IsEmpty_AndNotServed()
    {
        Plate plate = new Plate();

        Assert.Equal(0, plate.SiomaiCount);
        Assert.Equal(0, plate.CalamansiCount);
        Assert.False(plate.HasSoySauce);
        Assert.False(plate.HasChiliSauce);
        Assert.False(plate.IsServed);
        Assert.False(plate.IsProperlyCooked);   // nothing on it
    }

    [Fact]
    public void AssemblePlate_UsesUpTheMatchingSupplies()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        stall.AddSiomaiToPlate(plate);
        stall.AddSiomaiToPlate(plate);
        stall.AddCalamansiToPlate(plate);
        stall.AddSoySauceToPlate(plate);
        stall.AddChiliSauceToPlate(plate);

        // Supplies went down: 4 → 2 siomai, 8 → 7 halves, 10 → 9 soy sauce.
        Assert.Equal(2, stall.Steamer.PieceCount);
        Assert.Equal(7, stall.Calamansi.Quantity);
        Assert.Equal(9, stall.SoySauce.Quantity);

        // And the plate has what was added.
        Assert.Equal(2, plate.SiomaiCount);
        Assert.Equal(1, plate.CalamansiCount);
        Assert.True(plate.HasSoySauce);
        Assert.True(plate.HasChiliSauce);
    }

    [Fact]
    public void IncorrectPlate_DoesNotMatchTheOrder()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        // Order: 3 siomai, 1 calamansi, soy sauce. Plate: 2 siomai, no soy sauce.
        stall.AddSiomaiToPlate(plate);
        stall.AddSiomaiToPlate(plate);
        stall.AddCalamansiToPlate(plate);

        bool matches = plate.MatchesOrder(
            requiredSiomai: 3,
            requiredCalamansi: 1,
            requiresSoySauce: true,
            requiresChiliSauce: false);

        Assert.False(matches);
    }

    /// <summary>
    /// The plate always holds 2 siomai, 1 calamansi and soy sauce, no chili.
    /// Only the exact order matches; one thing off in any field doesn't.
    /// </summary>
    [Theory]
    [InlineData(2, 1, true, false, true)]    // exact order
    [InlineData(3, 1, true, false, false)]   // one siomai short
    [InlineData(1, 1, true, false, false)]   // one siomai too many
    [InlineData(2, 2, true, false, false)]   // calamansi short
    [InlineData(2, 0, true, false, false)]   // calamansi not wanted
    [InlineData(2, 1, false, false, false)]  // soy sauce not wanted
    [InlineData(2, 1, true, true, false)]    // chili missing
    public void MatchesOrder_OnlyForTheExactOrder(
        int siomai, int calamansi, bool soySauce, bool chili, bool expected)
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();
        stall.AddSiomaiToPlate(plate);
        stall.AddSiomaiToPlate(plate);
        stall.AddCalamansiToPlate(plate);
        stall.AddSoySauceToPlate(plate);

        Assert.Equal(expected, plate.MatchesOrder(siomai, calamansi, soySauce, chili));
    }

    [Fact]
    public void CookedSiomai_IsProperlyCooked()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = new Plate();

        stall.AddSiomaiToPlate(plate);

        Assert.True(plate.IsProperlyCooked);
    }

    [Fact]
    public void OvercookedSiomai_IsNotProperlyCooked()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.Update(35f);   // 45 seconds in total: overcooked
        Plate plate = new Plate();

        stall.AddSiomaiToPlate(plate);

        Assert.Equal(CookingState.Overcooked, plate.Siomai[0]);
        Assert.False(plate.IsProperlyCooked);
    }

    [Fact]
    public void RawSiomai_IsNotProperlyCooked()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestStalls.StartRawBatchWhileOpen(stall);
        Plate plate = new Plate();

        stall.AddSiomaiToPlate(plate);

        Assert.False(plate.IsProperlyCooked);
    }
}
