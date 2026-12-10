using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class PlateTests
{
    [Fact]
    public void AssemblePlate_UsesUpTheMatchingSupplies()
    {
        Stall stall = TestStalls.Create();
        TestStalls.FinishPrep(stall);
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
        TestStalls.FinishPrep(stall);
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

    [Fact]
    public void CorrectPlate_MatchesTheOrder()
    {
        // The other side of the test above, so we know MatchesOrder
        // can return true at all.
        Stall stall = TestStalls.Create();
        TestStalls.FinishPrep(stall);
        Plate plate = new Plate();

        stall.AddSiomaiToPlate(plate);
        stall.AddSiomaiToPlate(plate);
        stall.AddSiomaiToPlate(plate);
        stall.AddCalamansiToPlate(plate);
        stall.AddSoySauceToPlate(plate);

        Assert.True(plate.MatchesOrder(3, 1, true, false));
    }
}
