using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class CustomerQueueTests
{
    private const float ServiceDuration = TestStalls.ServiceDuration;

    private static (Stall stall, DayManager day, CustomerQueue queue) OpenStallWithQueue()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        return (stall, day, new CustomerQueue(day, stall));
    }

    private static TestCustomer AddOrderingCustomer(CustomerQueue queue, float patience = 30f)
    {
        TestCustomer customer = new TestCustomer(patience: patience);
        Assert.True(queue.TryAddCustomer(customer));
        Assert.True(queue.TakeOrder(customer));
        return customer;
    }

    // ---------- Arriving ----------

    [Fact]
    public void AtMostThreeCustomers_AtOnce()
    {
        var (_, _, queue) = OpenStallWithQueue();

        for (int i = 0; i < CustomerQueue.MaximumCustomers; i++)
            Assert.True(queue.TryAddCustomer(new TestCustomer()));

        Assert.True(queue.IsFull);
        Assert.False(queue.TryAddCustomer(new TestCustomer()));
        Assert.Equal(3, queue.Count);
    }

    [Fact]
    public void NoCustomers_BeforeTheStallOpens()
    {
        Stall stall = TestStalls.Create();
        DayManager day = new DayManager(stall, ServiceDuration);   // still Prep
        CustomerQueue queue = new CustomerQueue(day, stall);

        Assert.False(queue.TryAddCustomer(new TestCustomer()));
    }

    [Fact]
    public void NoNewCustomers_AfterTheTimerRunsOut()
    {
        var (_, day, queue) = OpenStallWithQueue();
        AddOrderingCustomer(queue);

        day.Update(ServiceDuration, pendingCustomers: queue.Count);

        Assert.Equal(DayPhase.Open, day.CurrentPhase);   // still serving
        Assert.False(queue.TryAddCustomer(new TestCustomer()));
    }

    [Fact]
    public void SameCustomer_CannotJoinTwice()
    {
        var (_, _, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);

        Assert.False(queue.TryAddCustomer(customer));
        Assert.Equal(1, queue.Count);
    }

    [Fact]
    public void ServedCustomer_CannotComeBack()
    {
        var (stall, _, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);
        queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall));

        Assert.False(queue.TryAddCustomer(customer));
    }

    // ---------- Ordering and patience ----------

    [Fact]
    public void TakeOrder_OnlyForCustomersInTheQueue()
    {
        var (_, _, queue) = OpenStallWithQueue();
        TestCustomer outsider = new TestCustomer();

        Assert.False(queue.TakeOrder(outsider));
        Assert.Equal(CustomerState.Arrived, outsider.State);
    }

    [Fact]
    public void CustomerWhoHasNotOrdered_WaitsUpTo20Seconds()
    {
        var (_, _, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);

        queue.Update(19.9f);
        Assert.Equal(CustomerState.Arrived, customer.State);
        Assert.True(queue.TakeOrder(customer));   // still in time
    }

    [Fact]
    public void CustomerWhoHasNotOrdered_LeavesAfter20Seconds_FreeingTheirPlace()
    {
        var (stall, _, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.TryAddCustomer(new TestCustomer());
        queue.TryAddCustomer(new TestCustomer());
        Assert.True(queue.IsFull);

        queue.Update(Customer.OrderWaitDuration);

        Assert.True(customer.HasLeft);
        Assert.Equal(0, queue.Count);
        Assert.True(queue.TryAddCustomer(new TestCustomer()));
        Assert.False(queue.TakeOrder(customer));   // too late
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void WaitingTooLongToOrder_Costs3Reputation_AndNoMoney()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        queue.TryAddCustomer(new TestCustomer());

        queue.Update(Customer.OrderWaitDuration);

        Assert.Equal(97, day.Reputation);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void TheTwoTimers_RunIndependently()
    {
        // A never orders (20 s order wait). B orders straight away (30 s patience).
        var (_, day, queue) = OpenStallWithQueue();
        TestCustomer a = new TestCustomer();
        queue.TryAddCustomer(a);
        TestCustomer b = AddOrderingCustomer(queue, patience: 30f);

        queue.Update(20f);
        Assert.True(a.HasLeft);
        Assert.True(b.IsWaiting);
        Assert.Equal(10f, b.RemainingPatience);
        Assert.Equal(97, day.Reputation);   // -3 for A only

        queue.Update(10f);
        Assert.True(b.HasLeft);
        Assert.Equal(92, day.Reputation);   // -5 for B
    }

    [Fact]
    public void OrderingInTime_StopsTheOrderWait_SoOnlyPatienceCounts()
    {
        var (_, day, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer(patience: 30f);
        queue.TryAddCustomer(customer);
        queue.Update(19f);
        queue.TakeOrder(customer);

        queue.Update(15f);   // past the 20 s order wait in total

        Assert.True(customer.IsWaiting);
        Assert.Equal(100, day.Reputation);
    }

    [Fact]
    public void OrderWaitAndClosing_AtTheSameMoment_ClosingWins_NoPenalty()
    {
        var (_, day, queue) = OpenStallWithQueue();
        day.Update(ServiceDuration - 20f, pendingCustomers: 0);   // 20 s left
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);                          // 20 s order wait

        queue.Update(20f);

        Assert.True(customer.HasLeft);
        Assert.Equal(100, day.Reputation);
        day.Update(20f, pendingCustomers: queue.Count);
        Assert.Equal(DayPhase.Close, day.CurrentPhase);
    }

    [Fact]
    public void OrderWaitEndingJustBeforeClosing_InTheSameUpdate_StillCosts3()
    {
        var (_, day, queue) = OpenStallWithQueue();
        day.Update(ServiceDuration - 30f, pendingCustomers: 0);   // 30 s left
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        queue.Update(15f);                                        // order wait: 5 s left
        day.Update(15f, pendingCustomers: queue.Count);           // service: 15 s left

        queue.Update(15f);   // the wait runs out at 5 s, closing at 15 s

        Assert.True(customer.HasLeft);
        Assert.Equal(97, day.Reputation);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Update_RejectsInvalidTime(float deltaTime)
    {
        var (_, _, queue) = OpenStallWithQueue();

        Assert.Throws<ArgumentOutOfRangeException>(() => queue.Update(deltaTime));
    }

    [Fact]
    public void TakeOrder_IsRefused_OnceTheTimerHasRunOut()
    {
        var (_, day, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);
        AddOrderingCustomer(queue);   // keeps the day open

        day.Update(ServiceDuration, pendingCustomers: queue.Count);

        Assert.False(queue.TakeOrder(customer));
        Assert.Equal(CustomerState.Arrived, customer.State);
    }

    [Fact]
    public void CustomerWhoRunsOutOfPatience_Leaves_PaysNothing_CostsReputation()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue, patience: 10f);

        queue.Update(10f);

        Assert.True(customer.HasLeft);
        Assert.Equal(0, queue.Count);
        Assert.Equal(95, day.Reputation);
        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(0, day.CustomersServed);
    }

    // ---------- Closing time ----------

    [Fact]
    public void ExistingCustomers_CanStillBeServed_AfterTheTimerRunsOut()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);
        day.Update(ServiceDuration, pendingCustomers: queue.Count);

        Assert.NotNull(queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall)));

        day.Update(0f, pendingCustomers: queue.Count);
        Assert.Equal(DayPhase.Close, day.CurrentPhase);
    }

    [Fact]
    public void AtClosingTime_CustomersWhoNeverOrdered_GoHome_WithoutPenalty()
    {
        var (_, day, queue) = OpenStallWithQueue();
        TestCustomer ordered = AddOrderingCustomer(queue);
        TestCustomer neverOrdered = new TestCustomer();
        queue.TryAddCustomer(neverOrdered);
        day.Update(ServiceDuration, pendingCustomers: queue.Count);

        queue.Update(0f);

        Assert.True(neverOrdered.HasLeft);
        Assert.Same(ordered, Assert.Single(queue.Customers));
        Assert.Equal(100, day.Reputation);
    }

    [Fact]
    public void CustomerWhoNeverOrdered_CannotStopTheDayFromClosing()
    {
        var (_, day, queue) = OpenStallWithQueue();
        queue.TryAddCustomer(new TestCustomer());

        day.Update(ServiceDuration, pendingCustomers: queue.Count);
        Assert.Equal(DayPhase.Open, day.CurrentPhase);   // still one pending

        queue.Update(0.1f);
        day.Update(0f, pendingCustomers: queue.Count);

        Assert.Equal(DayPhase.Close, day.CurrentPhase);
    }

    // ---------- Serving and paying ----------

    [Fact]
    public void Serving_PaysOnce_AndRecordsTheSale()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);
        Plate plate = TestStalls.BuildSimplePlate(stall);

        ServiceResult? result = queue.ServeCustomer(customer, plate);

        Assert.NotNull(result);
        Assert.Equal(CustomerReaction.VerySatisfied, result.Reaction);
        Assert.Equal(525m, stall.Wallet.Balance);   // ₱20 + ₱5 tip, once
        Assert.Equal(20m, day.DailyEarnings);
        Assert.Equal(5m, day.DailyTips);
        Assert.Equal(1, day.CustomersServed);
        Assert.Equal(CustomerState.Served, customer.State);
        Assert.True(plate.IsServed);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void SameCustomer_CannotBeServedOrChargedTwice()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);
        queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall));

        Assert.Null(queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall)));

        Assert.Equal(525m, stall.Wallet.Balance);
        Assert.Equal(1, day.CustomersServed);
    }

    [Fact]
    public void SamePlate_CannotBeServedTwice()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer first = AddOrderingCustomer(queue);
        TestCustomer second = AddOrderingCustomer(queue);
        Plate plate = TestStalls.BuildSimplePlate(stall);
        queue.ServeCustomer(first, plate);

        Assert.Null(queue.ServeCustomer(second, plate));

        Assert.True(second.IsWaiting);
        Assert.Equal(525m, stall.Wallet.Balance);
        Assert.Equal(1, day.CustomersServed);
    }

    [Fact]
    public void ShortPlate_PaysOnlyForTheSiomaiGiven_AndCostsReputation()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);   // ordered 2
        Plate shortPlate = TestStalls.BuildPlate(stall, 1, 1, soySauce: true, chili: false);

        ServiceResult? result = queue.ServeCustomer(customer, shortPlate);

        Assert.Equal(CustomerReaction.IncorrectOrder, result!.Reaction);
        Assert.Equal(510m, stall.Wallet.Balance);
        Assert.Equal(10m, day.DailyEarnings);
        Assert.Equal(95, day.Reputation);
    }

    [Fact]
    public void WrongCondiments_RightSiomaiCount_StillPaysForTheSiomai()
    {
        var (stall, day, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);
        Plate wrong = TestStalls.BuildPlate(stall, 2, 0, soySauce: false, chili: true);

        ServiceResult? result = queue.ServeCustomer(customer, wrong);

        Assert.Equal(CustomerReaction.IncorrectOrder, result!.Reaction);
        Assert.Equal(520m, stall.Wallet.Balance);
        Assert.Equal(0m, day.DailyTips);
        Assert.Equal(95, day.Reputation);
    }

    [Fact]
    public void EmptyPlate_IsRefused()
    {
        var (stall, _, queue) = OpenStallWithQueue();
        TestCustomer customer = AddOrderingCustomer(queue);

        Assert.Null(queue.ServeCustomer(customer, new Plate()));

        Assert.True(customer.IsWaiting);
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void CustomerWhoHasNotOrdered_CannotBeServed()
    {
        var (stall, _, queue) = OpenStallWithQueue();
        TestCustomer customer = new TestCustomer();
        queue.TryAddCustomer(customer);

        Assert.Null(queue.ServeCustomer(customer, TestStalls.BuildSimplePlate(stall)));
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void CustomerOutsideTheQueue_CannotBeServed()
    {
        var (stall, _, queue) = OpenStallWithQueue();
        TestCustomer outsider = new TestCustomer();
        outsider.TakeOrder();

        Assert.Null(queue.ServeCustomer(outsider, TestStalls.BuildSimplePlate(stall)));
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    // ---------- Reputation and losing ----------

    [Fact]
    public void Tutorial_LeavingCustomers_CannotLoseTheGame()
    {
        var (_, day, queue) = OpenStallWithQueue();

        for (int i = 0; i < 25; i++)   // 25 × -5 = -125
        {
            AddOrderingCustomer(queue, patience: 1f);
            queue.Update(1f);
        }

        Assert.Equal(1, day.Reputation);
        Assert.False(day.IsGameOver);
    }

    [Fact]
    public void AfterTheTutorial_LosingAllReputation_EndsTheGame_AndEmptiesTheQueue()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);
        day.NextDay();
        TestStalls.FinishPrep(stall);
        day.OpenStall();
        CustomerQueue queue = new CustomerQueue(day, stall);
        day.ChangeReputation(-95);   // 5 left
        AddOrderingCustomer(queue, patience: 1f);
        AddOrderingCustomer(queue, patience: 1f);

        queue.Update(1f);   // the first to leave takes it to 0

        Assert.Equal(GameResult.LostReputation, day.Result);
        Assert.Equal(0, queue.Count);
        Assert.False(queue.TryAddCustomer(new TestCustomer()));
    }
}
