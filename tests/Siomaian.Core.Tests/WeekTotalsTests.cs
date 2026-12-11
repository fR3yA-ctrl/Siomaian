using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>The week's running totals, used by the week summary and the save.</summary>
public class WeekTotalsTests
{
    private static void ServeOne(Stall stall, CustomerQueue queue)
    {
        var customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.TakeOrder(customer);
        queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall));   // P20 + P5 tip
    }

    [Fact]
    public void ANewWeek_StartsWithNothing()
    {
        DayManager day = new DayManager(TestStalls.Create());

        Assert.Equal((0, 0m, 0m, 0m), (day.WeekCustomersServed, day.WeekEarnings, day.WeekTips, day.RentPaid));
    }

    [Fact]
    public void WeekTotals_AddUpAcrossDays_WhileDailyOnesReset()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        ServeOne(stall, new CustomerQueue(day, stall));
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();

        ServeOne(stall, new CustomerQueue(day, stall));

        Assert.Equal((1, 20m, 5m), (day.CustomersServed, day.DailyEarnings, day.DailyTips));
        Assert.Equal((2, 40m, 10m), (day.WeekCustomersServed, day.WeekEarnings, day.WeekTips));
    }

    [Fact]
    public void RentPaid_IsTheRent_OnlyOnceTheWeekIsWon()
    {
        Stall stall = TestStalls.Create(startingMoney: 1500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);
        Assert.Equal(0m, day.RentPaid);

        TestStalls.RunOutTheClock(day);

        Assert.Equal(GameResult.Won, day.Result);
        Assert.Equal(DayManager.FridayRent, day.RentPaid);
    }

    [Fact]
    public void RentPaid_IsNothing_WhenTheRentCouldNotBePaid()
    {
        Stall stall = TestStalls.Create(startingMoney: 0m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);

        TestStalls.RunOutTheClock(day);

        Assert.Equal(GameResult.LostRent, day.Result);
        Assert.Equal(0m, day.RentPaid);
    }

    [Fact]
    public void ReputationForNextDay_IsFullAfterMonday_AndUnchangedLater()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        day.ChangeReputation(-30);
        Assert.Equal(100, day.ReputationForNextDay);

        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        day.ChangeReputation(-30);

        Assert.Equal(70, day.ReputationForNextDay);
    }
}
