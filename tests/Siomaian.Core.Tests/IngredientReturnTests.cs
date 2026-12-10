using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>Putting siomai and condiments back from a plate before serving.</summary>
public class IngredientReturnTests
{
    // ---------- Siomai ----------

    [Fact]
    public void ReturnSiomai_TakesItOffThePlate_AndIsUsedNext()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 2, 0, false, false);

        Assert.True(stall.ReturnSiomaiFromPlate(plate));
        Assert.Equal(1, plate.SiomaiCount);
        Assert.Equal(1, stall.ReturnedSiomaiCount);

        // The next siomai comes from the returned one, not the steamer.
        stall.AddSiomaiToPlate(new Plate());
        Assert.Equal(0, stall.ReturnedSiomaiCount);
        Assert.Equal(2, stall.Steamer.PieceCount);
    }

    [Fact]
    public void ReturnedSiomai_KeepsItsCookingState()
    {
        // Returned while cooked; the steamer then overcooks. It stays cooked.
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 1, 0, false, false);
        stall.Update(35f);   // 45 s in the steamer
        Assert.Equal(CookingState.Overcooked, stall.Steamer.State);

        stall.ReturnSiomaiFromPlate(plate);
        Plate next = new Plate();
        stall.AddSiomaiToPlate(next);

        Assert.Equal(CookingState.Cooked, next.Siomai[0]);
    }

    [Fact]
    public void ReturnedOvercookedSiomai_StaysOvercooked()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.Update(35f);   // 45 s in the steamer: overcooked
        Plate plate = TestStalls.BuildPlate(stall, 1, 0, false, false);

        stall.ReturnSiomaiFromPlate(plate);
        Plate next = new Plate();
        stall.AddSiomaiToPlate(next);

        Assert.Equal(CookingState.Overcooked, next.Siomai[0]);
    }

    [Fact]
    public void ReturnSiomai_FromAnEmptyPlate_Fails()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);

        Assert.False(stall.ReturnSiomaiFromPlate(new Plate()));
        Assert.Equal(0, stall.ReturnedSiomaiCount);
    }

    [Fact]
    public void ReturnedSiomai_AreClearedAtTheEndOfTheDay()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        stall.ReturnSiomaiFromPlate(TestStalls.BuildPlate(stall, 1, 0, false, false));
        TestStalls.RunOutTheClock(day);

        day.NextDay();

        Assert.Equal(0, stall.ReturnedSiomaiCount);
    }

    // ---------- Calamansi ----------

    [Fact]
    public void ReturnCalamansi_GoesBackInTheBowl()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 2, false, false);

        Assert.True(stall.ReturnCalamansiFromPlate(plate));

        Assert.Equal(1, plate.CalamansiCount);
        Assert.Equal(7, stall.Calamansi.Quantity);
    }

    [Fact]
    public void ReturnCalamansi_CannotBeDoneTwiceForOneHalf()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 1, false, false);
        stall.AddCalamansiToPlate(new Plate());   // bowl 8 → 6

        Assert.True(stall.ReturnCalamansiFromPlate(plate));
        Assert.False(stall.ReturnCalamansiFromPlate(plate));

        Assert.Equal(7, stall.Calamansi.Quantity);
    }

    [Fact]
    public void ReturnCalamansi_IntoAFullBowl_Fails_AndThePlateKeepsIt()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 1, false, false);
        stall.Calamansi.Add(1);   // bowl full again

        Assert.False(stall.ReturnCalamansiFromPlate(plate));

        Assert.Equal(1, plate.CalamansiCount);
        Assert.Equal(8, stall.Calamansi.Quantity);
    }

    // ---------- Soy sauce and chili ----------

    [Fact]
    public void ReturnSoySauce_GoesBackInTheContainer()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 0, true, false);

        Assert.True(stall.ReturnSoySauceFromPlate(plate));

        Assert.False(plate.HasSoySauce);
        Assert.Equal(10, stall.SoySauce.Quantity);
    }

    [Fact]
    public void ReturnSoySauce_FromAPlateWithout_DoesNotAddAny()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestStalls.BuildPlate(stall, 0, 0, true, false);   // container 10 → 9

        Assert.False(stall.ReturnSoySauceFromPlate(new Plate()));

        Assert.Equal(9, stall.SoySauce.Quantity);
    }

    [Fact]
    public void ReturnSoySauce_IntoAFullContainer_Fails_AndThePlateKeepsIt()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 0, true, false);
        stall.SoySauce.Add(1);   // full again

        Assert.False(stall.ReturnSoySauceFromPlate(plate));

        Assert.True(plate.HasSoySauce);
        Assert.Equal(10, stall.SoySauce.Quantity);
    }

    [Fact]
    public void ReturnChiliSauce_TakesItOff_OnlyOnce()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 0, 0, false, true);

        Assert.True(stall.ReturnChiliSauceFromPlate(plate));
        Assert.False(stall.ReturnChiliSauceFromPlate(plate));

        Assert.False(plate.HasChiliSauce);
    }

    // ---------- Throwing things away ----------

    [Fact]
    public void DiscardReturnedSiomai_RemovesOnlyTheChosenOne_InOrder()
    {
        // Return a cooked one, then an overcooked one. Throw away the first.
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate cooked = TestStalls.BuildPlate(stall, 1, 0, false, false);
        stall.Update(35f);   // the rest of the steamer overcooks (45 s)
        Plate overcooked = TestStalls.BuildPlate(stall, 1, 0, false, false);
        stall.ReturnSiomaiFromPlate(cooked);
        stall.ReturnSiomaiFromPlate(overcooked);
        Assert.Equal(new[] { CookingState.Cooked, CookingState.Overcooked }, stall.ReturnedSiomai);

        Assert.True(stall.DiscardReturnedSiomai(0));

        Assert.Equal(new[] { CookingState.Overcooked }, stall.ReturnedSiomai);
    }

    [Fact]
    public void DiscardReturnedSiomai_CanThrowAwayAnOvercookedOne()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.Update(35f);   // 45 s in the steamer: overcooked
        stall.ReturnSiomaiFromPlate(TestStalls.BuildPlate(stall, 1, 0, false, false));

        Assert.True(stall.DiscardReturnedSiomai(0));

        Assert.Equal(0, stall.ReturnedSiomaiCount);
        Plate next = TestStalls.BuildPlate(stall, 1, 0, false, false);
        Assert.Equal(2, stall.Steamer.PieceCount);   // came from the steamer
        Assert.Single(next.Siomai);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void DiscardReturnedSiomai_WithABadIndex_Fails(int index)
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.ReturnSiomaiFromPlate(TestStalls.BuildPlate(stall, 1, 0, false, false));

        Assert.False(stall.DiscardReturnedSiomai(index));
        Assert.Equal(1, stall.ReturnedSiomaiCount);
    }

    [Fact]
    public void DiscardReturnedSiomai_AfterClose_IsRefused()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        stall.ReturnSiomaiFromPlate(TestStalls.BuildPlate(stall, 1, 0, false, false));
        TestStalls.RunOutTheClock(day);

        Assert.False(stall.DiscardReturnedSiomai(0));
        Assert.Equal(1, stall.ReturnedSiomaiCount);
    }

    [Fact]
    public void DiscardPlate_EmptiesIt_WithoutPuttingAnythingBack()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 2, 1, true, true);

        Assert.True(stall.DiscardPlate(plate));

        Assert.Equal(0, plate.SiomaiCount);
        Assert.Equal(0, plate.CalamansiCount);
        Assert.False(plate.HasSoySauce);
        Assert.False(plate.HasChiliSauce);
        Assert.Equal(2, stall.Steamer.PieceCount);
        Assert.Equal(0, stall.ReturnedSiomaiCount);
        Assert.Equal(7, stall.Calamansi.Quantity);
        Assert.Equal(9, stall.SoySauce.Quantity);
    }

    [Fact]
    public void DiscardPlate_ServedOrAfterClose_IsRefused()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        CustomerQueue queue = new CustomerQueue(day, stall);
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.TakeOrder(customer);
        Plate served = TestStalls.BuildSimplePlate(stall);
        queue.ServeCustomer(customer, served);
        Plate unserved = TestStalls.BuildPlate(stall, 1, 0, false, false);

        Assert.False(stall.DiscardPlate(served));
        Assert.Equal(2, served.SiomaiCount);

        TestStalls.RunOutTheClock(day);
        Assert.False(stall.DiscardPlate(unserved));
        Assert.Equal(1, unserved.SiomaiCount);
    }

    // ---------- Plates left over from yesterday ----------
    // At the end of a day the steamer, bowl and soy sauce are emptied.
    // A plate the player kept should not be a way around that.

    private static (Stall stall, DayManager day, Plate oldPlate) KeepAPlateOvernight()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        Plate oldPlate = TestStalls.BuildSimplePlate(stall);   // never served
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        Assert.True(day.OpenStall());
        return (stall, day, oldPlate);
    }

    [Fact]
    public void YesterdaysPlate_CannotAddToTodaysStock()
    {
        var (stall, _, oldPlate) = KeepAPlateOvernight();
        stall.AddCalamansiToPlate(new Plate());   // bowl 8 → 7, room for one

        stall.ReturnCalamansiFromPlate(oldPlate);
        stall.ReturnSiomaiFromPlate(oldPlate);

        Assert.Equal(7, stall.Calamansi.Quantity);
        Assert.Equal(0, stall.ReturnedSiomaiCount);
    }

    [Fact]
    public void YesterdaysPlate_CannotBeSoldToday()
    {
        var (stall, day, oldPlate) = KeepAPlateOvernight();
        CustomerQueue queue = new CustomerQueue(day, stall);
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.TakeOrder(customer);

        queue.ServeCustomer(customer, oldPlate);

        Assert.Equal(0, day.CustomersServed);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void YesterdaysPlate_IsEmptiedOvernight_AndCanBeUsedAgain()
    {
        var (stall, _, oldPlate) = KeepAPlateOvernight();

        Assert.Equal(0, oldPlate.SiomaiCount);
        Assert.Equal(0, oldPlate.CalamansiCount);
        Assert.False(oldPlate.HasSoySauce);

        Assert.True(stall.AddSiomaiToPlate(oldPlate));   // reusable today
        Assert.Equal(CookingState.Cooked, oldPlate.Siomai[0]);
    }

    [Fact]
    public void ServedPlate_IsLeftAsItWas_Overnight()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        CustomerQueue queue = new CustomerQueue(day, stall);
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.TakeOrder(customer);
        Plate served = TestStalls.BuildSimplePlate(stall);
        queue.ServeCustomer(customer, served);
        TestStalls.RunOutTheClock(day);

        day.NextDay();

        Assert.Equal(2, served.SiomaiCount);   // a record of what was served
        Assert.True(served.IsServed);
    }

    // ---------- When returns are refused ----------

    [Fact]
    public void ServedPlate_CannotGiveAnythingBack()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        CustomerQueue queue = new CustomerQueue(day, stall);
        TestCustomer customer = new TestCustomer(
            new Order(2, 1, requiresSoySauce: true, requiresChiliSauce: true));
        queue.TryAddCustomer(customer);
        queue.TakeOrder(customer);
        Plate plate = TestStalls.BuildPlate(stall, 2, 1, true, true);
        queue.ServeCustomer(customer, plate);

        Assert.False(stall.ReturnSiomaiFromPlate(plate));
        Assert.False(stall.ReturnCalamansiFromPlate(plate));
        Assert.False(stall.ReturnSoySauceFromPlate(plate));
        Assert.False(stall.ReturnChiliSauceFromPlate(plate));

        Assert.Equal(2, plate.SiomaiCount);
        Assert.Equal(0, stall.ReturnedSiomaiCount);
        Assert.Equal(7, stall.Calamansi.Quantity);
        Assert.Equal(9, stall.SoySauce.Quantity);
    }

    [Fact]
    public void AfterClose_NothingCanBeReturned()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildPlate(stall, 1, 1, true, true);

        TestStalls.RunOutTheClock(day);

        Assert.False(stall.ReturnSiomaiFromPlate(plate));
        Assert.False(stall.ReturnCalamansiFromPlate(plate));
        Assert.False(stall.ReturnSoySauceFromPlate(plate));
        Assert.False(stall.ReturnChiliSauceFromPlate(plate));

        Assert.Equal(1, plate.SiomaiCount);
        Assert.Equal(1, plate.CalamansiCount);
        Assert.True(plate.HasSoySauce);
        Assert.True(plate.HasChiliSauce);
    }
}
