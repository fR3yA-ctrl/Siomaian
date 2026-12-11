using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class CustomerTests
{
    // Orders are random, so the range checks look at many of them.
    private const int Samples = 500;

    // ---------- The three customer types ----------

    [Fact]
    public void CustomerTypes_HaveTheirPatience()
    {
        Assert.Equal(75f, new StudentCustomer().GetPatience());
        Assert.Equal(90f, new ManongCustomer().GetPatience());
        Assert.Equal(45f, new RushedWorker().GetPatience());
    }

    [Theory]
    [InlineData("Student", 75f)]
    [InlineData("Manong", 90f)]
    [InlineData("Rushed Worker", 45f)]
    public void CustomerTypes_StayUntilTheirPatienceRunsOut_ThenLeave(string name, float patience)
    {
        Customer customer = name switch
        {
            "Student" => new StudentCustomer(),
            "Manong" => new ManongCustomer(),
            _ => new RushedWorker(),
        };
        Assert.Equal(name, customer.Name);
        customer.TakeOrder();

        // Whole seconds keep the float arithmetic exact.
        Assert.False(customer.Update(patience - 1f));     // 1 s left: still waiting
        Assert.True(customer.IsWaiting);

        Assert.True(customer.Update(1f));                 // just left
        Assert.True(customer.HasLeft);
    }

    [Fact]
    public void CustomerTypes_HaveNamesAndDialogue()
    {
        Customer[] customers = { new StudentCustomer(), new ManongCustomer(), new RushedWorker() };

        Assert.Equal(new[] { "Student", "Manong", "Rushed Worker" },
            customers.Select(c => c.Name));
        Assert.All(customers, c => Assert.False(string.IsNullOrWhiteSpace(c.GetDialogue())));
    }

    [Fact]
    public void Student_Orders2To4Siomai_And0To1Calamansi()
    {
        var orders = Enumerable.Range(0, Samples)
            .Select(_ => new StudentCustomer().PlaceOrder()).ToList();

        Assert.Equal(new[] { 2, 3, 4 }, orders.Select(o => o.SiomaiCount).Distinct().Order());
        Assert.All(orders, o => Assert.InRange(o.CalamansiCount, 0, 1));
    }

    [Fact]
    public void Manong_Orders3To4Siomai_AlwaysWithCalamansiAndSoySauce()
    {
        var orders = Enumerable.Range(0, Samples)
            .Select(_ => new ManongCustomer().PlaceOrder()).ToList();

        Assert.Equal(new[] { 3, 4 }, orders.Select(o => o.SiomaiCount).Distinct().Order());
        Assert.All(orders, o =>
        {
            Assert.Equal(1, o.CalamansiCount);
            Assert.True(o.RequiresSoySauce);
        });
    }

    [Fact]
    public void RushedWorker_Orders2To3Siomai_And0To1Calamansi()
    {
        var orders = Enumerable.Range(0, Samples)
            .Select(_ => new RushedWorker().PlaceOrder()).ToList();

        Assert.Equal(new[] { 2, 3 }, orders.Select(o => o.SiomaiCount).Distinct().Order());
        Assert.All(orders, o => Assert.InRange(o.CalamansiCount, 0, 1));
    }

    // ---------- Ordering and patience ----------

    [Fact]
    public void NewCustomer_HasArrived_WithoutAnOrder()
    {
        TestCustomer customer = new TestCustomer();

        Assert.Equal(CustomerState.Arrived, customer.State);
        Assert.Null(customer.CurrentOrder);
        Assert.False(customer.IsWaiting);
    }

    [Fact]
    public void Patience_DoesNotRun_BeforeTheOrderIsTaken()
    {
        TestCustomer customer = new TestCustomer(patience: 30f);

        Assert.False(customer.Update(1000f));

        Assert.Equal(CustomerState.Arrived, customer.State);
        Assert.Equal(0f, customer.RemainingPatience);
    }

    [Fact]
    public void TakeOrder_StartsWaiting_WithFullPatience()
    {
        TestCustomer customer = new TestCustomer(patience: 30f);

        Assert.True(customer.TakeOrder());

        Assert.True(customer.IsWaiting);
        Assert.NotNull(customer.CurrentOrder);
        Assert.Equal(30f, customer.RemainingPatience);
        Assert.Equal(100, customer.PatiencePercentage);
    }

    [Fact]
    public void TakeOrder_Twice_KeepsTheFirstOrder()
    {
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();
        Order first = customer.CurrentOrder!;
        customer.Update(10f);

        Assert.False(customer.TakeOrder());

        Assert.Same(first, customer.CurrentOrder);
        Assert.Equal(20f, customer.RemainingPatience);   // not reset
    }

    [Fact]
    public void Patience_RunsDown_ThenTheCustomerLeavesOnce()
    {
        TestCustomer customer = new TestCustomer(patience: 30f);
        customer.TakeOrder();

        Assert.False(customer.Update(29f));
        Assert.Equal(3, customer.PatiencePercentage);

        Assert.True(customer.Update(1f));    // just left
        Assert.True(customer.HasLeft);
        Assert.False(customer.Update(1f));   // already gone
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Update_RejectsInvalidTime(float deltaTime)
    {
        TestCustomer customer = new TestCustomer();

        Assert.Throws<ArgumentOutOfRangeException>(() => customer.Update(deltaTime));
    }

    // ---------- Waiting to order (40 seconds) ----------

    [Fact]
    public void NewCustomer_HasTheFullOrderWait()
    {
        TestCustomer customer = new TestCustomer();

        Assert.True(customer.IsWaitingToOrder);
        Assert.Equal(Customer.OrderWaitDuration, customer.RemainingOrderWait);
        Assert.Equal(100, customer.OrderWaitPercentage);
    }

    [Fact]
    public void OrderWait_JustBefore40Seconds_StillThere()
    {
        TestCustomer customer = new TestCustomer();

        Assert.Equal(40f, Customer.OrderWaitDuration);
        Assert.False(customer.UpdateOrderWait(39.9f));

        Assert.True(customer.IsWaitingToOrder);
        Assert.True(customer.TakeOrder());
    }

    [Fact]
    public void OrderWait_At40Seconds_LeavesOnce_AndCanNoLongerOrder()
    {
        TestCustomer customer = new TestCustomer();

        Assert.True(customer.UpdateOrderWait(40f));    // just left
        Assert.False(customer.UpdateOrderWait(1f));    // already gone

        Assert.True(customer.HasLeft);
        Assert.Equal(0, customer.OrderWaitPercentage);
        Assert.False(customer.TakeOrder());
        Assert.Null(customer.CurrentOrder);
    }

    [Fact]
    public void TakingTheOrder_StopsTheOrderWait()
    {
        TestCustomer customer = new TestCustomer();
        customer.UpdateOrderWait(5f);

        customer.TakeOrder();

        Assert.False(customer.IsWaitingToOrder);
        Assert.Equal(0, customer.OrderWaitPercentage);
        Assert.False(customer.UpdateOrderWait(100f));   // no effect now
        Assert.True(customer.IsWaiting);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void UpdateOrderWait_RejectsInvalidTime(float deltaTime)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new TestCustomer().UpdateOrderWait(deltaTime));
    }

    // ---------- Payment per siomai ----------

    [Fact]
    public void ShortPlate_PaysOnlyForTheSiomaiOnIt()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer(new Order(3, 0, false, false));
        customer.TakeOrder();
        Plate plate = TestStalls.BuildPlate(stall, 1, 0, false, false);

        ServiceResult result = customer.ReactToOrder(plate);

        Assert.Equal(10m, result.Payment);
        Assert.Equal(CustomerReaction.IncorrectOrder, result.Reaction);
    }

    [Fact]
    public void FullPlate_PaysTheOrdersMenuPrice()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Order order = new Order(4, 0, false, false);
        TestCustomer customer = new TestCustomer(order);
        customer.TakeOrder();

        ServiceResult result = customer.ReactToOrder(
            TestStalls.BuildPlate(stall, 4, 0, false, false));

        Assert.Equal(order.TotalPrice, result.Payment);
        Assert.Equal(order.Items.Sum(item => item.Price), result.Payment);
    }

    [Fact]
    public void ExtraSiomai_AreNotPaidFor()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer(new Order(2, 0, false, false));
        customer.TakeOrder();
        Plate plate = TestStalls.BuildPlate(stall, 4, 0, false, false);

        ServiceResult result = customer.ReactToOrder(plate);

        Assert.Equal(20m, result.Payment);
    }

    // ---------- Reacting to a plate ----------

    [Fact]
    public void ReactToOrder_WithoutAnOrder_Throws()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        Plate plate = TestStalls.BuildSimplePlate(stall);

        Assert.Throws<InvalidOperationException>(
            () => new TestCustomer().ReactToOrder(plate));
    }

    [Fact]
    public void RightPlate_Cooked_ServedQuickly_IsVerySatisfied_WithATip()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer(patience: 30f);
        customer.TakeOrder();
        customer.Update(15f);   // exactly half the patience left still counts as quick

        ServiceResult result = customer.ReactToOrder(TestStalls.BuildSimplePlate(stall));

        Assert.Equal(new ServiceResult(CustomerReaction.VerySatisfied, 20m, 5m, +2), result);
    }

    [Fact]
    public void RightPlate_Cooked_ServedSlowly_IsSatisfied_WithoutATip()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer(patience: 30f);
        customer.TakeOrder();
        customer.Update(16f);

        ServiceResult result = customer.ReactToOrder(TestStalls.BuildSimplePlate(stall));

        Assert.Equal(new ServiceResult(CustomerReaction.Satisfied, 20m, 0m, +1), result);
    }

    [Fact]
    public void WrongCondiments_PaysForTheSiomai_NoTip_LosesReputation()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();
        Plate plate = TestStalls.BuildPlate(stall, 2, 0, soySauce: true, chili: false);

        ServiceResult result = customer.ReactToOrder(plate);

        Assert.Equal(new ServiceResult(CustomerReaction.IncorrectOrder, 20m, 0m, -5), result);
    }

    [Fact]
    public void RightPlate_Overcooked_IsPoorCooking()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.Update(35f);   // 45 s in the steamer: overcooked
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();

        ServiceResult result = customer.ReactToOrder(TestStalls.BuildSimplePlate(stall));

        Assert.Equal(new ServiceResult(CustomerReaction.PoorCooking, 20m, 0m, -5), result);
    }

    [Fact]
    public void RightPlate_Raw_IsPoorCooking()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestStalls.StartRawBatchWhileOpen(stall);
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();

        ServiceResult result = customer.ReactToOrder(TestStalls.BuildSimplePlate(stall));

        Assert.Equal(CustomerReaction.PoorCooking, result.Reaction);
    }

    [Fact]
    public void WrongPlate_AndOvercooked_LosesMoreReputation()
    {
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        stall.Update(35f);   // 45 s in the steamer: overcooked
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();
        Plate plate = TestStalls.BuildPlate(stall, 3, 1, soySauce: true, chili: false);

        ServiceResult result = customer.ReactToOrder(plate);

        Assert.Equal(new ServiceResult(CustomerReaction.IncorrectAndPoorCooking, 20m, 0m, -10), result);
    }

    [Fact]
    public void ReactToOrder_ChangesNothing_OnItsOwn()
    {
        // Only CustomerQueue.ServeCustomer serves and charges.
        Stall stall = TestStalls.Create();
        TestStalls.OpenDay(stall);
        TestCustomer customer = new TestCustomer();
        customer.TakeOrder();
        Plate plate = TestStalls.BuildSimplePlate(stall);

        customer.ReactToOrder(plate);

        Assert.True(customer.IsWaiting);
        Assert.False(plate.IsServed);
        Assert.Equal(500m, stall.Wallet.Balance);
    }
}
