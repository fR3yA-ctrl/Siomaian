using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class DayManagerTests
{
    private const float ServiceDuration = 180f;

    [Fact]
    public void OpenWithoutPrep_StallRefusesToOpen()
    {
        DayManager day = new DayManager(TestStalls.Create());

        bool opened = day.OpenStall();

        Assert.False(opened);
        Assert.Equal(DayPhase.Prep, day.CurrentPhase);
    }

    [Fact]
    public void TimerReachesZero_StopsAcceptingNewCustomers()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        TestStalls.FinishPrep(stall);
        day.OpenStall();

        // Time runs out while 1 customer is still waiting.
        day.Update(ServiceDuration, pendingCustomers: 1);

        Assert.Equal(0f, day.TimeRemaining);
        Assert.False(day.CanAcceptCustomers);
        // The stall stays open so that customer can still be served.
        Assert.Equal(DayPhase.Open, day.CurrentPhase);
        Assert.True(day.CanServeCustomers);
    }

    [Fact]
    public void RemainingCustomersFinish_DayEntersClose()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        day.Update(ServiceDuration, pendingCustomers: 1);

        bool dayEnded = false;
        day.DayEnded += () => dayEnded = true;

        // The last customer leaves.
        day.Update(0f, pendingCustomers: 0);

        Assert.Equal(DayPhase.Close, day.CurrentPhase);
        Assert.True(dayEnded);
    }

    [Fact]
    public void FridayWithEnoughMoney_PaysRentAndWins()
    {
        Stall stall = TestStalls.Create(startingMoney: 1500m);
        DayManager day = new DayManager(stall, ServiceDuration);

        PlayUntilFridayCloses(stall, day);

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(GameResult.Won, day.Result);
    }

    [Fact]
    public void FridayWithoutEnoughMoney_LosesOnRent()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = new DayManager(stall, ServiceDuration);

        PlayUntilFridayCloses(stall, day);

        // Can't pay, so nothing is taken and the game is lost.
        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(GameResult.LostRent, day.Result);
    }

    /// <summary>Plays Monday to Friday with no customers.</summary>
    private static void PlayUntilFridayCloses(Stall stall, DayManager day)
    {
        while (true)
        {
            TestStalls.FinishPrep(stall);
            Assert.True(day.OpenStall());
            day.Update(ServiceDuration, pendingCustomers: 0);

            if (day.IsFinalDay)
                break;

            Assert.True(day.NextDay());
        }

        Assert.Equal(DayManager.TotalDays, day.CurrentDay);
        Assert.Equal(DayPhase.Close, day.CurrentPhase);
    }
}
