using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class RegularTests
{
    private static Regular Joy(RegularRoster roster) => roster.Find("joy")!;

    /// <summary>Puts a regular at the counter of an open stall and takes their order.</summary>
    private static RegularSuki Arrive(CustomerQueue queue, Regular regular)
    {
        var suki = new RegularSuki(regular);
        Assert.True(queue.TryAddCustomer(suki));
        Assert.True(queue.TakeOrder(suki));
        return suki;
    }

    /// <summary>
    /// Builds a plate for an order, steaming more siomai when the steamer
    /// runs out. Raw stock is added as needed; the stall must be open.
    /// </summary>
    private static Plate PlateFor(Stall stall, Order order, bool overcooked = false)
    {
        Plate plate = new Plate();

        for (int i = 0; i < order.SiomaiCount; i++)
        {
            if (!stall.AddSiomaiToPlate(plate))
            {
                stall.Inventory.AddStock("RawSiomai", Steamer.DefaultCapacity);
                stall.PerformPrepTask(stall.SteamTask);
                stall.Update(overcooked ? Steamer.DefaultOvercookTime : Steamer.DefaultCookingTime);
                Assert.True(stall.AddSiomaiToPlate(plate));
            }
        }

        for (int i = 0; i < order.CalamansiCount; i++)
            Assert.True(stall.AddCalamansiToPlate(plate));
        if (order.RequiresSoySauce)
            Assert.True(stall.AddSoySauceToPlate(plate));
        if (order.RequiresChiliSauce)
            Assert.True(stall.AddChiliSauceToPlate(plate));

        return plate;
    }

    private static (Stall Stall, DayManager Day, CustomerQueue Queue) OpenStall()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        return (stall, day, new CustomerQueue(day, stall));
    }

    // ---------- Who they are ----------

    [Fact]
    public void TheWeek_HasThreeDifferentRegulars_WithSixLinesEach()
    {
        RegularRoster roster = RegularRoster.CreateDefault();

        Assert.Equal(3, roster.Regulars.Count);
        Assert.Equal(new[] { "joy", "ben", "cora" }, roster.Regulars.Select(r => r.Id));
        Assert.Equal(3, roster.Regulars.Select(r => r.Name).Distinct().Count());
        Assert.All(roster.Regulars, r =>
        {
            Assert.Equal(Regular.MaxFriendship + 1, r.Lines.Count);
            Assert.Equal(r.Lines.Count, r.Lines.Distinct().Count());
            Assert.All(r.Lines, line => Assert.False(string.IsNullOrWhiteSpace(line)));
            Assert.Equal(0, r.Friendship);
            Assert.Equal(0, r.Visits);
        });
    }

    [Fact]
    public void ARegularVisit_IsACustomer_WithTheRegularsOwnNamePatienceOrderAndLine()
    {
        Regular joy = Joy(RegularRoster.CreateDefault());

        Customer visit = new RegularSuki(joy);

        Assert.Equal("Ate Joy", visit.Name);
        Assert.Equal(joy.Patience, visit.GetPatience());
        Assert.Equal(joy.Lines[0], visit.GetDialogue());

        Order order = visit.PlaceOrder();
        Assert.Equal((3, 1, true, false),
            (order.SiomaiCount, order.CalamansiCount, order.RequiresSoySauce, order.RequiresChiliSauce));
    }

    [Fact]
    public void ARegular_OrdersTheSameThing_EveryVisit()
    {
        foreach (Regular regular in RegularRoster.CreateDefault().Regulars)
        {
            Order first = regular.CreateOrder(), second = regular.CreateOrder();

            Assert.Equal(
                (first.SiomaiCount, first.CalamansiCount, first.RequiresSoySauce, first.RequiresChiliSauce),
                (second.SiomaiCount, second.CalamansiCount, second.RequiresSoySauce, second.RequiresChiliSauce));
        }
    }

    [Fact]
    public void ARegular_NeedsSixLines()
    {
        Assert.Throws<ArgumentException>(() =>
            new Regular("x", "X", "", 30f, () => new Order(2, 0, false, false), new[] { "only one" }));
    }

    // ---------- Friendship ----------

    [Fact]
    public void GoodService_RaisesFriendship_AndMovesTheDialogueOn()
    {
        var (stall, _, queue) = OpenStall();
        Regular joy = Joy(RegularRoster.CreateDefault());
        RegularSuki visit = Arrive(queue, joy);

        ServiceResult? result = queue.ServeCustomer(visit, PlateFor(stall, visit.CurrentOrder!));

        Assert.Equal(CustomerReaction.VerySatisfied, result!.Reaction);
        Assert.True(visit.RaisedFriendship);
        Assert.Equal(1, joy.Friendship);
        Assert.Equal(1, joy.Visits);
        Assert.Equal(joy.Lines[1], new RegularSuki(joy).GetDialogue());
    }

    [Fact]
    public void ARegular_PaysLikeAnyCustomer()
    {
        var (stall, day, queue) = OpenStall();
        RegularSuki visit = Arrive(queue, Joy(RegularRoster.CreateDefault()));

        queue.ServeCustomer(visit, PlateFor(stall, visit.CurrentOrder!));

        // 3 siomai at P10 plus the usual P5 tip for quick service.
        Assert.Equal(30m, day.DailyEarnings);
        Assert.Equal(5m, day.DailyTips);
        Assert.Equal(535m, stall.Wallet.Balance);
    }

    [Fact]
    public void AWrongOrder_CountsTheVisit_ButNotTheFriendship()
    {
        var (stall, _, queue) = OpenStall();
        Regular joy = Joy(RegularRoster.CreateDefault());
        RegularSuki visit = Arrive(queue, joy);

        // Two siomai instead of three.
        ServiceResult? result = queue.ServeCustomer(visit, PlateFor(stall, new Order(2, 1, true, false)));

        Assert.Equal(CustomerReaction.IncorrectOrder, result!.Reaction);
        Assert.False(visit.RaisedFriendship);
        Assert.Equal(0, joy.Friendship);
        Assert.Equal(1, joy.Visits);
    }

    [Fact]
    public void BadlyCookedSiomai_DoNotRaiseFriendship()
    {
        var (stall, _, queue) = OpenStall();
        Regular joy = Joy(RegularRoster.CreateDefault());
        stall.Update(35f);   // the opening batch overcooks (45 s)
        Assert.True(stall.DiscardOvercookedSiomai());
        RegularSuki visit = Arrive(queue, joy);

        ServiceResult? result = queue.ServeCustomer(
            visit, PlateFor(stall, visit.CurrentOrder!, overcooked: true));

        Assert.Equal(CustomerReaction.PoorCooking, result!.Reaction);
        Assert.Equal(0, joy.Friendship);
    }

    [Fact]
    public void ARegularWhoLeaves_IsNotCountedAsAVisit()
    {
        var (_, _, queue) = OpenStall();
        Regular joy = Joy(RegularRoster.CreateDefault());
        Arrive(queue, joy);

        queue.Update(joy.Patience);

        Assert.Equal(0, queue.Count);
        Assert.Equal(0, joy.Visits);
        Assert.Equal(0, joy.Friendship);
    }

    [Fact]
    public void Friendship_GoesUpToFive_AndEverySixLinesIsReachable()
    {
        var (stall, _, queue) = OpenStall();
        Regular joy = Joy(RegularRoster.CreateDefault());
        var heard = new List<string>();

        for (int visit = 0; visit < 7; visit++)
        {
            RegularSuki suki = Arrive(queue, joy);
            heard.Add(suki.GetDialogue());
            queue.ServeCustomer(suki, PlateFor(stall, suki.CurrentOrder!));   // 7 halves of the 8 used
            heard.Add(joy.CurrentLine);
        }

        Assert.Equal(Regular.MaxFriendship, joy.Friendship);
        Assert.True(joy.IsBestFriend);
        Assert.Equal(7, joy.Visits);
        Assert.Equal(joy.Lines.OrderBy(l => l), heard.Distinct().OrderBy(l => l));
    }

    [Fact]
    public void FiveGoodVisits_OneADayFromMondayToFriday_ReachTheSixthLine()
    {
        Stall stall = TestStalls.Create();
        DayManager day = TestStalls.OpenDay(stall);
        RegularRoster roster = RegularRoster.CreateDefault();
        var heardFromBen = new List<string>();

        for (int dayNumber = 1; dayNumber <= DayManager.TotalDays; dayNumber++)
        {
            if (dayNumber > 1)
            {
                TestStalls.RunOutTheClock(day);
                Assert.True(day.NextDay());
                TestStalls.FinishPrep(stall);
                Assert.True(day.OpenStall());
            }

            var queue = new CustomerQueue(day, stall);
            for (Regular? regular = roster.TakeNextVisitor(dayNumber);
                 regular != null;
                 regular = roster.TakeNextVisitor(dayNumber))
            {
                if (regular.Id != "ben")
                    continue;

                RegularSuki visit = Arrive(queue, regular);
                heardFromBen.Add(visit.GetDialogue());   // said when ordering
                queue.ServeCustomer(visit, PlateFor(stall, visit.CurrentOrder!));
            }
        }

        Regular ben = roster.Find("ben")!;
        Assert.Equal(5, ben.Visits);
        Assert.True(ben.IsBestFriend);
        Assert.Equal(ben.Lines.Take(5), heardFromBen);
        // The game shows the sixth line as soon as friendship reaches 5/5.
        Assert.Equal(ben.Lines[5], ben.CurrentLine);
    }

    // ---------- Visiting during the week ----------

    [Fact]
    public void EachRegular_VisitsOnceADay()
    {
        RegularRoster roster = RegularRoster.CreateDefault();

        var monday = new[] { roster.TakeNextVisitor(1), roster.TakeNextVisitor(1), roster.TakeNextVisitor(1) };

        Assert.Equal(3, monday.Select(r => r!.Id).Distinct().Count());
        Assert.Null(roster.TakeNextVisitor(1));
    }

    [Fact]
    public void ADifferentRegular_LeadsEachDay_AndAllComeBackTheNextDay()
    {
        RegularRoster roster = RegularRoster.CreateDefault();
        Regular mondayFirst = roster.TakeNextVisitor(1)!;

        Regular tuesdayFirst = roster.TakeNextVisitor(2)!;

        Assert.NotEqual(mondayFirst.Id, tuesdayFirst.Id);
        Assert.NotNull(roster.TakeNextVisitor(2));
        Assert.NotNull(roster.TakeNextVisitor(2));
        Assert.Null(roster.TakeNextVisitor(2));
    }

    [Fact]
    public void ARegular_IsTheSamePersonOnEveryDay_AndKeepsTheirFriendship()
    {
        var (stall, _, queue) = OpenStall();
        RegularRoster roster = RegularRoster.CreateDefault();
        Regular monday = roster.Find("ben")!;
        RegularSuki visit = Arrive(queue, monday);
        queue.ServeCustomer(visit, PlateFor(stall, visit.CurrentOrder!));

        Regular? tuesday = null;
        for (int i = 0; i < 3 && tuesday?.Id != "ben"; i++)
            tuesday = roster.TakeNextVisitor(2);

        Assert.Same(monday, tuesday);
        Assert.Equal(1, tuesday!.Friendship);
    }
}
