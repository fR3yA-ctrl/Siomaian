using System.Text.Json.Nodes;

using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// The end-of-day save: what it stores, how a game resumes from it and how
/// bad save files are refused.
/// </summary>
public class CheckpointTests
{
    /// <summary>A whole game in the core, as GameController holds it.</summary>
    private sealed class Game
    {
        public Stall Stall { get; init; } = Stall.CreateNewGame();
        public DayManager Day { get; init; } = null!;
        public RegularRoster Regulars { get; init; } = RegularRoster.CreateDefault();
        public CustomerQueue Queue { get; init; } = null!;

        public static Game New()
        {
            Stall stall = Stall.CreateNewGame();
            DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
            return new Game { Stall = stall, Day = day, Queue = new CustomerQueue(day, stall) };
        }

        public static Game From(RestoredGame restored) => new()
        {
            Stall = restored.Stall,
            Day = restored.DayManager,
            Regulars = restored.Regulars,
            Queue = new CustomerQueue(restored.DayManager, restored.Stall),
        };

        public GameCheckpoint Checkpoint() => GameCheckpoint.FromClosedDay(Day, Stall, Regulars);

        /// <summary>Preps with the stock on hand and opens.</summary>
        public void PrepAndOpen()
        {
            TestStalls.FinishPrepWithStockOnHand(Stall);
            Assert.True(Day.OpenStall());
        }

        /// <summary>Serves Ate Joy her usual order (3 siomai: P30 and a P5 tip).</summary>
        public void ServeJoy()
        {
            var joy = new RegularSuki(Regulars.Find("joy")!);
            Assert.True(Queue.TryAddCustomer(joy));
            Assert.True(Queue.TakeOrder(joy));
            Plate plate = TestStalls.BuildPlate(Stall, 3, 1, soySauce: true, chili: false);
            Assert.Equal(CustomerReaction.VerySatisfied, Queue.ServeCustomer(joy, plate)!.Reaction);
        }

        public void Close() => TestStalls.RunOutTheClock(Day);
    }

    /// <summary>
    /// Monday: buy a bundle of calamansi (P20), prep, serve Ate Joy (+P35), close.
    /// </summary>
    private static Game PlayMonday()
    {
        Game game = Game.New();
        Assert.Equal(PurchaseResult.Success, game.Stall.SupplyShop.Purchase(SupplyType.Calamansi));
        game.PrepAndOpen();
        game.ServeJoy();
        game.Close();
        return game;
    }

    private static GameCheckpoint RoundTrip(GameCheckpoint checkpoint)
    {
        Assert.True(GameCheckpoint.TryParse(checkpoint.ToJson(), out GameCheckpoint? read, out string error), error);
        return read!;
    }

    // ---------- Taking a checkpoint ----------

    [Fact]
    public void OnlyAClosedDay_CanBeSaved()
    {
        Game game = Game.New();
        Assert.Throws<InvalidOperationException>(() => game.Checkpoint());   // Prep

        game.PrepAndOpen();
        Assert.Throws<InvalidOperationException>(() => game.Checkpoint());   // Open
    }

    [Fact]
    public void MondaysCheckpoint_DescribesTuesdayMorning()
    {
        Game game = PlayMonday();

        GameCheckpoint checkpoint = game.Checkpoint();

        Assert.True(checkpoint.CanResume);
        Assert.Equal(2, checkpoint.Day);
        Assert.Equal(515m, checkpoint.Wallet);                     // 500 - 20 + 35
        Assert.Equal(100, checkpoint.Reputation);
        Assert.Equal(32, checkpoint.Inventory["RawSiomai"]);       // 40 - one batch of 8
        Assert.Equal(16, checkpoint.Inventory["Calamansi"]);       // 10 + 10 - 4 sliced
        Assert.Equal(10, checkpoint.Inventory["SoySauce"]);        // 20 - 10 poured
        Assert.Equal((1, 30m, 5m),
            (checkpoint.WeekCustomersServed, checkpoint.WeekEarnings, checkpoint.WeekTips));
        Assert.Contains(new RegularProgress("joy", 1, 1), checkpoint.Regulars);
        Assert.Contains(new RegularProgress("ben", 0, 0), checkpoint.Regulars);
    }

    [Fact]
    public void MondaysPracticeReputation_IsSavedReset_JustAsNextDayResetsIt()
    {
        Game game = Game.New();
        game.PrepAndOpen();
        game.Day.ChangeReputation(-40);
        game.Close();

        GameCheckpoint checkpoint = game.Checkpoint();
        game.Day.NextDay();

        Assert.Equal(100, checkpoint.Reputation);
        Assert.Equal(game.Day.Reputation, checkpoint.Reputation);
    }

    [Fact]
    public void LaterDays_SaveTheReputationAsItIs()
    {
        Game game = PlayMonday();
        game.Day.NextDay();
        game.PrepAndOpen();
        game.Day.ChangeReputation(-7);
        game.Close();

        Assert.Equal(93, game.Checkpoint().Reputation);
        Assert.Equal(3, game.Checkpoint().Day);
    }

    // ---------- Resuming ----------

    [Fact]
    public void Resuming_MatchesPressingNextDay()
    {
        Game played = PlayMonday();
        GameCheckpoint checkpoint = RoundTrip(played.Checkpoint());
        played.Day.NextDay();

        Game resumed = Game.From(checkpoint.Restore(TestStalls.ServiceDuration));

        Assert.Equal(played.Day.CurrentDay, resumed.Day.CurrentDay);
        Assert.Equal(DayPhase.Prep, resumed.Day.CurrentPhase);
        Assert.Equal(GameResult.InProgress, resumed.Day.Result);
        Assert.Equal(played.Day.Reputation, resumed.Day.Reputation);
        Assert.Equal(played.Stall.Wallet.Balance, resumed.Stall.Wallet.Balance);
        foreach (string key in new[] { "RawSiomai", "Calamansi", "SoySauce" })
            Assert.Equal(played.Stall.Inventory.GetQuantity(key), resumed.Stall.Inventory.GetQuantity(key));
        Assert.Equal(
            (played.Day.WeekCustomersServed, played.Day.WeekEarnings, played.Day.WeekTips),
            (resumed.Day.WeekCustomersServed, resumed.Day.WeekEarnings, resumed.Day.WeekTips));
        Assert.Equal((0, 0m, 0m), (resumed.Day.CustomersServed, resumed.Day.DailyEarnings, resumed.Day.DailyTips));
        Assert.Equal(TestStalls.ServiceDuration, resumed.Day.TimeRemaining);
    }

    [Fact]
    public void AResumedDay_StartsWithNothingPrepared_AndTheShopOpen()
    {
        Game resumed = Game.From(PlayMonday().Checkpoint().Restore());

        Assert.Equal(0, resumed.Stall.Steamer.PieceCount);
        Assert.Equal(0, resumed.Stall.TraySiomaiCount);
        Assert.True(resumed.Stall.Calamansi.IsEmpty);
        Assert.True(resumed.Stall.SoySauce.IsEmpty);
        Assert.False(resumed.Stall.IsPrepComplete());
        Assert.True(resumed.Stall.SupplyShop.IsOpen);
    }

    [Fact]
    public void RegularsKeepTheirFriendship_AfterResuming()
    {
        Game resumed = Game.From(RoundTrip(PlayMonday().Checkpoint()).Restore());

        Regular joy = resumed.Regulars.Find("joy")!;
        Assert.Equal((1, 1), (joy.Friendship, joy.Visits));
        Assert.Equal(joy.Lines[1], new RegularSuki(joy).GetDialogue());

        resumed.PrepAndOpen();
        resumed.ServeJoy();
        Assert.Equal((2, 2), (joy.Friendship, joy.Visits));
    }

    [Fact]
    public void AResumedGame_KeepsAddingToTheWeeksTotals()
    {
        Game resumed = Game.From(PlayMonday().Checkpoint().Restore());

        resumed.PrepAndOpen();
        resumed.ServeJoy();

        Assert.Equal((2, 60m, 10m),
            (resumed.Day.WeekCustomersServed, resumed.Day.WeekEarnings, resumed.Day.WeekTips));
        Assert.Equal((1, 30m, 5m),
            (resumed.Day.CustomersServed, resumed.Day.DailyEarnings, resumed.Day.DailyTips));
    }

    [Fact]
    public void ResumingOnFriday_ChargesTheRentOnce_WhenFridayCloses()
    {
        // Play to Thursday's close, earning nothing but keeping the P500.
        Game game = Game.New();
        while (game.Day.CurrentDay < 4)
        {
            game.PrepAndOpen();
            game.Close();
            Assert.True(game.Day.NextDay());
        }
        game.PrepAndOpen();
        game.Stall.Wallet.Deposit(700m);   // say Thursday went very well
        game.Close();
        decimal saved = game.Stall.Wallet.Balance;

        Game friday = Game.From(RoundTrip(game.Checkpoint()).Restore());
        Assert.Equal(5, friday.Day.CurrentDay);
        Assert.Equal(saved, friday.Stall.Wallet.Balance);   // nothing charged on loading

        friday.Stall.Inventory.AddStock("RawSiomai", 8);
        friday.PrepAndOpen();
        friday.Close();

        Assert.Equal(GameResult.Won, friday.Day.Result);
        Assert.Equal(saved - DayManager.FridayRent, friday.Stall.Wallet.Balance);
        Assert.Equal(DayManager.FridayRent, friday.Day.RentPaid);
    }

    // ---------- Finished games ----------

    [Fact]
    public void AFinishedWeek_IsSaved_ButCannotBeContinued()
    {
        Game game = Game.New();
        game.Stall.Wallet.Deposit(1000m);
        game.PrepAndOpen();
        TestStalls.AdvanceToFridayOpen(game.Stall, game.Day);
        game.Close();
        Assert.Equal(GameResult.Won, game.Day.Result);

        GameCheckpoint checkpoint = RoundTrip(game.Checkpoint());

        Assert.False(checkpoint.CanResume);
        Assert.Equal(GameResult.Won, checkpoint.Result);
        Assert.Equal(5, checkpoint.Day);
        Assert.Equal(500m, checkpoint.Wallet);
        Assert.Throws<InvalidOperationException>(() => checkpoint.Restore());
    }

    [Fact]
    public void AGameLostOnReputation_CannotBeContinued()
    {
        Game game = PlayMonday();
        game.Day.NextDay();
        game.PrepAndOpen();
        game.Day.ChangeReputation(-100);
        Assert.Equal(GameResult.LostReputation, game.Day.Result);

        GameCheckpoint checkpoint = RoundTrip(game.Checkpoint());

        Assert.False(checkpoint.CanResume);
        Assert.Equal(GameResult.LostReputation, checkpoint.Result);
        Assert.Equal(0, checkpoint.Reputation);
        Assert.Equal(2, checkpoint.Day);
    }

    // ---------- The save file ----------

    [Fact]
    public void TheSaveFile_IsVersionedJson_WithReadableFields()
    {
        JsonObject json = JsonNode.Parse(PlayMonday().Checkpoint().ToJson())!.AsObject();

        Assert.Equal(GameCheckpoint.CurrentVersion, (int)json["version"]!);
        Assert.Equal(2, (int)json["day"]!);
        Assert.Equal("InProgress", (string)json["result"]!);
        Assert.Equal(515m, (decimal)json["wallet"]!);
        Assert.Equal(32, (int)json["inventory"]!["RawSiomai"]!);
        Assert.Equal(1, (int)json["week"]!["customersServed"]!);
        Assert.Equal(3, json["regulars"]!.AsArray().Count);
    }

    [Fact]
    public void ARoundTrip_KeepsEveryValue()
    {
        GameCheckpoint original = PlayMonday().Checkpoint();

        GameCheckpoint read = RoundTrip(original);

        Assert.Equal(original.ToJson(), read.ToJson());
    }

    [Fact]
    public void RegularsMissingFromTheFile_StartAsStrangers()
    {
        JsonObject json = JsonNode.Parse(PlayMonday().Checkpoint().ToJson())!.AsObject();
        json["regulars"] = new JsonArray();

        Assert.True(GameCheckpoint.TryParse(json.ToJsonString(), out GameCheckpoint? checkpoint, out _));
        RestoredGame restored = checkpoint!.Restore();

        Assert.All(restored.Regulars.Regulars, r => Assert.Equal(0, r.Friendship));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json at all")]
    [InlineData("{\"version\": 1, \"day\": ")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void UnreadableFiles_AreRefused(string text)
    {
        Assert.False(GameCheckpoint.TryParse(text, out GameCheckpoint? checkpoint, out string error));
        Assert.Null(checkpoint);
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData("version", "2")]
    [InlineData("version", "null")]
    [InlineData("day", "1")]                // a game in progress resumes on Tuesday or later
    [InlineData("day", "6")]
    [InlineData("day", "2.5")]
    [InlineData("result", "\"Winning\"")]
    [InlineData("result", "\"1\"")]
    [InlineData("result", "null")]
    [InlineData("wallet", "-1")]
    [InlineData("wallet", "\"lots\"")]
    [InlineData("reputation", "0")]         // a game in progress has reputation left
    [InlineData("reputation", "101")]
    [InlineData("inventory", "null")]
    [InlineData("inventory", "{\"RawSiomai\": -3}")]
    [InlineData("inventory", "{\"Gold\": 3}")]
    [InlineData("week", "null")]
    [InlineData("week", "{\"customersServed\": 1, \"sales\": 30, \"tips\": -5}")]
    [InlineData("week", "{\"customersServed\": 1, \"sales\": 30}")]
    [InlineData("regulars", "null")]
    [InlineData("regulars", "[{\"id\": \"zed\", \"friendship\": 0, \"visits\": 0}]")]
    [InlineData("regulars", "[{\"id\": \"joy\", \"friendship\": 1, \"visits\": 1}, {\"id\": \"joy\", \"friendship\": 1, \"visits\": 1}]")]
    [InlineData("regulars", "[{\"id\": \"joy\", \"friendship\": 3, \"visits\": 2}]")]
    [InlineData("regulars", "[{\"id\": \"joy\", \"friendship\": 6, \"visits\": 9}]")]
    [InlineData("regulars", "[{\"id\": \"joy\", \"friendship\": 0, \"visits\": -1}]")]
    public void ImpossibleValues_AreRefused(string field, string value)
    {
        JsonObject json = JsonNode.Parse(PlayMonday().Checkpoint().ToJson())!.AsObject();
        json[field] = JsonNode.Parse(value);

        Assert.False(GameCheckpoint.TryParse(json.ToJsonString(), out GameCheckpoint? checkpoint, out string error));
        Assert.Null(checkpoint);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void AMissingField_IsRefused()
    {
        foreach (string field in new[] { "version", "day", "result", "wallet", "reputation", "inventory", "week", "regulars" })
        {
            JsonObject json = JsonNode.Parse(PlayMonday().Checkpoint().ToJson())!.AsObject();
            json.Remove(field);

            Assert.False(GameCheckpoint.TryParse(json.ToJsonString(), out _, out _), field);
        }
    }
}
