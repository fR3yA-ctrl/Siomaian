using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class DayManagerTests
{
    private const float ServiceDuration = TestStalls.ServiceDuration;

    // ---------- Starting state ----------

    [Fact]
    public void NewGame_StartsOnMondayPrep_AsTheTutorial()
    {
        DayManager day = new DayManager(TestStalls.Create(), ServiceDuration);

        Assert.Equal(1, day.CurrentDay);
        Assert.Equal(DayPhase.Prep, day.CurrentPhase);
        Assert.Equal(GameResult.InProgress, day.Result);
        Assert.Equal(100, day.Reputation);
        Assert.Equal(ServiceDuration, day.TimeRemaining);
        Assert.True(day.IsTutorial);
        Assert.False(day.IsFinalDay);
        Assert.False(day.CanAcceptCustomers);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-30f)]
    public void Constructor_RejectsZeroOrNegativeServiceTime(float duration)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DayManager(TestStalls.Create(), duration));
    }

    // ---------- Prep → Open ----------

    [Fact]
    public void OpenWithoutPrep_StallRefusesToOpen()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall);
        TestStalls.StockOneDay(stall);   // supplies there, but not prepped

        bool opened = day.OpenStall();

        Assert.False(opened);
        Assert.Equal(DayPhase.Prep, day.CurrentPhase);
    }

    [Fact]
    public void OpenAfterPrep_Opens_AndAcceptsCustomers()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        TestStalls.FinishPrep(stall);
        var phases = new List<DayPhase>();
        day.PhaseChanged += phases.Add;

        Assert.True(day.OpenStall());

        Assert.Equal(DayPhase.Open, day.CurrentPhase);
        Assert.True(day.CanAcceptCustomers);
        Assert.Equal(new[] { DayPhase.Open }, phases);
    }

    [Fact]
    public void OpenTwice_SecondTimeIsRefused()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());

        Assert.False(day.OpenStall());
    }

    [Fact]
    public void DuringPrep_TheSteamerKeepsCooking_ButTheTimerDoesNot()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        stall.Inventory.AddStock("RawSiomai", 4);
        stall.PerformPrepTask(stall.SteamTask);

        day.Update(10f, pendingCustomers: 0);

        Assert.Equal(CookingState.Cooked, stall.Steamer.State);
        Assert.Equal(ServiceDuration, day.TimeRemaining);
    }

    [Theory]
    [InlineData(-1f, 0)]
    [InlineData(1f, -1)]
    public void Update_RejectsNegativeInput(float deltaTime, int pending)
    {
        DayManager day = new DayManager(TestStalls.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() => day.Update(deltaTime, pending));
    }

    // ---------- Open → Close ----------

    [Fact]
    public void WhileOpen_TheTimerCountsDown()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());

        day.Update(60f, pendingCustomers: 0);

        Assert.Equal(120f, day.TimeRemaining);
        Assert.Equal(DayPhase.Open, day.CurrentPhase);
    }

    [Fact]
    public void TimerReachesZero_StopsAcceptingNewCustomers()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());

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
        DayManager day = TestStalls.OpenDay(TestStalls.Create());
        day.Update(ServiceDuration, pendingCustomers: 1);

        bool dayEnded = false;
        day.DayEnded += () => dayEnded = true;

        // The last customer leaves.
        day.Update(0f, pendingCustomers: 0);

        Assert.Equal(DayPhase.Close, day.CurrentPhase);
        Assert.True(dayEnded);
    }

    [Fact]
    public void AfterClose_UpdatesChangeNothing_AndTheDayEndsOnlyOnce()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());
        int dayEndedCount = 0;
        day.DayEnded += () => dayEndedCount++;

        TestStalls.RunOutTheClock(day);
        day.Update(30f, pendingCustomers: 0);
        day.Update(30f, pendingCustomers: 0);

        Assert.Equal(DayPhase.Close, day.CurrentPhase);
        Assert.Equal(1, dayEndedCount);
    }

    // ---------- Close → next day ----------

    [Fact]
    public void NextDay_IsRefusedBeforeTheDayCloses()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);

        Assert.False(day.NextDay());   // in Prep

        TestStalls.FinishPrep(stall);
        day.OpenStall();
        Assert.False(day.NextDay());   // in Open

        Assert.Equal(1, day.CurrentDay);
    }

    [Fact]
    public void NextDay_StartsATuesdayPrep_WithFreshDailyTotals()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        day.RecordSale(40m, 5m);
        TestStalls.RunOutTheClock(day);
        var phases = new List<DayPhase>();
        day.PhaseChanged += phases.Add;

        Assert.True(day.NextDay());

        Assert.Equal(2, day.CurrentDay);
        Assert.Equal(DayPhase.Prep, day.CurrentPhase);
        Assert.Equal(new[] { DayPhase.Prep }, phases);
        Assert.False(day.IsTutorial);
        Assert.Equal(0, day.CustomersServed);
        Assert.Equal(0m, day.DailyEarnings);
        Assert.Equal(0m, day.DailyTips);
        Assert.Equal(ServiceDuration, day.TimeRemaining);
        Assert.True(stall.Calamansi.IsEmpty);       // prep starts over
        Assert.True(stall.SoySauce.IsEmpty);
        Assert.False(stall.Steamer.IsRunning);
        Assert.Equal(545m, stall.Wallet.Balance);   // money carries over
    }

    [Fact]
    public void NextDay_AfterFriday_IsRefused()
    {
        Stall stall = TestStalls.Create(startingMoney: 2000m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);
        TestStalls.RunOutTheClock(day);

        Assert.False(day.NextDay());
        Assert.Equal(DayManager.TotalDays, day.CurrentDay);
    }

    // ---------- Sales ----------

    [Fact]
    public void RecordSale_CountsTheCustomer_AndPutsMoneyInTheWallet()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);

        day.RecordSale(30m, 5m);

        Assert.Equal(1, day.CustomersServed);
        Assert.Equal(30m, day.DailyEarnings);
        Assert.Equal(5m, day.DailyTips);
        Assert.Equal(535m, stall.Wallet.Balance);
    }

    [Fact]
    public void RecordSale_OfNothing_CountsTheCustomer_AndAddsNoMoney()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);

        day.RecordSale(0m, 0m);

        Assert.Equal(1, day.CustomersServed);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, -1)]
    public void RecordSale_RejectsNegativeAmounts_AndChangesNothing(int earnings, int tip)
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);

        Assert.Throws<ArgumentOutOfRangeException>(() => day.RecordSale(earnings, tip));

        Assert.Equal(0, day.CustomersServed);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void RecordSale_OutsideOpen_IsIgnored()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = new DayManager(stall, ServiceDuration);

        day.RecordSale(30m, 5m);   // still in Prep

        Assert.Equal(0, day.CustomersServed);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void RecordSale_AfterTimeIsUp_StillWorksForWaitingCustomers()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        day.Update(ServiceDuration, pendingCustomers: 1);

        day.RecordSale(20m, 0m);

        Assert.Equal(1, day.CustomersServed);
        Assert.Equal(520m, stall.Wallet.Balance);
    }

    // ---------- Reputation and the tutorial ----------

    [Fact]
    public void Reputation_NeverGoesAbove100()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());

        day.ChangeReputation(+25);

        Assert.Equal(100, day.Reputation);
    }

    [Fact]
    public void Reputation_OutsideOpen_IsIgnored()
    {
        DayManager day = new DayManager(TestStalls.Create());

        day.ChangeReputation(-30);   // still in Prep

        Assert.Equal(100, day.Reputation);
    }

    [Fact]
    public void Tutorial_CannotBeLost_ReputationStopsAt1()
    {
        DayManager day = TestStalls.OpenDay(TestStalls.Create());

        day.ChangeReputation(-500);

        Assert.Equal(1, day.Reputation);
        Assert.Equal(GameResult.InProgress, day.Result);
        Assert.Equal(DayPhase.Open, day.CurrentPhase);
    }

    [Fact]
    public void Day2_StartsWithFullReputation_WhateverHappenedInTheTutorial()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        day.ChangeReputation(-500);   // tutorial floor: 1
        TestStalls.RunOutTheClock(day);

        day.NextDay();

        Assert.Equal(100, day.Reputation);
    }

    [Fact]
    public void AfterDay2_ReputationCarriesOver()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        day.ChangeReputation(-20);
        TestStalls.RunOutTheClock(day);

        day.NextDay();

        Assert.Equal(3, day.CurrentDay);
        Assert.Equal(80, day.Reputation);
    }

    [Fact]
    public void AfterTheTutorial_ReputationZero_LosesTheGame()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        int dayEndedCount = 0;
        day.DayEnded += () => dayEndedCount++;

        day.ChangeReputation(-100);

        Assert.Equal(0, day.Reputation);
        Assert.Equal(GameResult.LostReputation, day.Result);
        Assert.Equal(DayPhase.Close, day.CurrentPhase);
        Assert.Equal(1, dayEndedCount);
    }

    [Fact]
    public void AfterGameOver_NothingElseHappens()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        day.ChangeReputation(-100);   // game over

        Assert.True(day.IsGameOver);
        Assert.False(day.NextDay());
        Assert.False(day.OpenStall());
        Assert.False(day.CanServeCustomers);
        Assert.False(stall.CanAssemblePlates);
        day.RecordSale(50m, 0m);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    // ---------- Rent ----------

    [Fact]
    public void ClosingMondayToThursday_DoesNotChargeRent()
    {
        Stall stall = TestStalls.Create(startingMoney: 1500m);
        DayManager day = TestStalls.OpenDay(stall);

        TestStalls.RunOutTheClock(day);

        Assert.Equal(1500m, stall.Wallet.Balance);
        Assert.Equal(GameResult.InProgress, day.Result);
    }

    [Fact]
    public void FridayWithEnoughMoney_PaysRentAndWins()
    {
        Stall stall = TestStalls.Create(startingMoney: 1500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);

        TestStalls.RunOutTheClock(day);

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(GameResult.Won, day.Result);
    }

    [Fact]
    public void FridayWithExactlyTheRent_PaysItAndWins()
    {
        Stall stall = TestStalls.Create(startingMoney: DayManager.FridayRent);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);

        TestStalls.RunOutTheClock(day);

        Assert.Equal(0m, stall.Wallet.Balance);
        Assert.Equal(GameResult.Won, day.Result);
    }

    [Fact]
    public void FridayWithoutEnoughMoney_LosesOnRent()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);

        TestStalls.RunOutTheClock(day);

        // Can't pay, so nothing is taken and the game is lost.
        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(GameResult.LostRent, day.Result);
    }

    [Fact]
    public void SalesDuringTheWeek_PayFridaysRent()
    {
        // ₱500 to start + ₱100 of sales a day for 5 days = exactly ₱1,000.
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);

        while (true)
        {
            day.RecordSale(100m, 0m);
            TestStalls.RunOutTheClock(day);
            if (day.IsFinalDay)
                break;
            day.NextDay();
            TestStalls.FinishPrep(stall);
            day.OpenStall();
        }

        Assert.Equal(GameResult.Won, day.Result);
        Assert.Equal(0m, stall.Wallet.Balance);
    }

    [Fact]
    public void LosingReputationOnFriday_EndsTheGame_WithoutChargingRent()
    {
        Stall stall = TestStalls.Create(startingMoney: 1500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.AdvanceToFridayOpen(stall, day);

        day.ChangeReputation(-100);

        Assert.Equal(GameResult.LostReputation, day.Result);
        Assert.Equal(1500m, stall.Wallet.Balance);
    }

    // ---------- The stall follows the day's phase ----------

    [Fact]
    public void StallAllowsPrepAndPlating_ByPhase()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);

        // Prep: prep only.
        Assert.True(stall.CanPrepare);
        Assert.False(stall.CanAssemblePlates);

        // Open: both.
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        Assert.True(stall.CanPrepare);
        Assert.True(stall.CanAssemblePlates);

        // Close: neither.
        TestStalls.RunOutTheClock(day);
        Assert.False(stall.CanPrepare);
        Assert.False(stall.CanAssemblePlates);

        // Next day's Prep: prep only again.
        day.NextDay();
        Assert.True(stall.CanPrepare);
        Assert.False(stall.CanAssemblePlates);
    }

    [Fact]
    public void PlatingDuringPrep_IsRefused_SoTheStallCanStillOpen()
    {
        // Taking siomai out before opening used to leave the steamer
        // short, so prep could never finish.
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        TestStalls.FinishPrep(stall);

        Assert.False(stall.AddSiomaiToPlate(new Plate()));

        Assert.Equal(4, stall.Steamer.PieceCount);
        Assert.True(day.OpenStall());
    }

    // ---------- Running out of stock never blocks the game ----------

    [Fact]
    public void WithNoStockAtAll_TheStallCanStillOpen()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);

        Assert.True(day.OpenStall());
    }

    [Fact]
    public void ShortOnEverything_PrepFinishesWithWhatThereIs_AndOpens()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);
        stall.Inventory.AddStock("Calamansi", 2);
        stall.Inventory.AddStock("SoySauce", 3);
        stall.Inventory.AddStock("RawSiomai", 2);

        stall.PerformPrepTask(stall.SliceTask);
        stall.PerformPrepTask(stall.SliceTask);
        stall.PerformPrepTask(stall.RefillTask);
        stall.PerformPrepTask(stall.SteamTask);
        day.Update(10f, pendingCustomers: 0);   // refill and steam both finish

        Assert.True(day.OpenStall());
        Assert.Equal(4, stall.Calamansi.Quantity);
        Assert.Equal(3, stall.SoySauce.Quantity);
        Assert.Equal(2, stall.Steamer.PieceCount);
    }

    [Fact]
    public void OutOfStockMidWeek_TheNextDayCanStillOpen()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);   // uses up all the stock
        TestStalls.RunOutTheClock(day);
        day.NextDay();

        Assert.True(day.OpenStall());
        Assert.Equal(2, day.CurrentDay);
    }
}
