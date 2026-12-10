using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Siomaian.Core;

/// <summary>One regular's saved progress.</summary>
public sealed record RegularProgress(string Id, int Friendship, int Visits);

/// <summary>A game rebuilt from a checkpoint, at the start (Prep) of the saved day.</summary>
public sealed record RestoredGame(Stall Stall, DayManager DayManager, RegularRoster Regulars);

/// <summary>
/// The end-of-day save: everything that lasts from one day to the next, and
/// nothing that only exists during a day (customers, plates, the steamer,
/// prepared condiments: all cleared before the next day anyway).
///
/// Taken once a day has closed. While the week goes on, it describes the
/// start of the next day: day number, wallet, raw stock, the reputation the
/// next day starts with, the week's totals and each regular's friendship.
/// Once the game has ended, it records the result and cannot be resumed.
/// Sales, purchases and rent are already in the wallet, so resuming never
/// repeats them.
/// </summary>
public sealed class GameCheckpoint
{
    /// <summary>Written into every save; other versions are refused.</summary>
    public const int CurrentVersion = 1;

    private static readonly string[] InventoryKeys = { "RawSiomai", "Calamansi", "SoySauce" };

    /// <summary>The day to resume, or, once the game has ended, the last day played.</summary>
    public int Day { get; }

    public GameResult Result { get; }

    public decimal Wallet { get; }

    public int Reputation { get; }

    public IReadOnlyDictionary<string, int> Inventory { get; }

    public int WeekCustomersServed { get; }

    public decimal WeekEarnings { get; }

    public decimal WeekTips { get; }

    public IReadOnlyList<RegularProgress> Regulars { get; }

    /// <summary>Only a game still in progress can be continued.</summary>
    public bool CanResume => Result == GameResult.InProgress;

    private GameCheckpoint(
        int day, GameResult result, decimal wallet, int reputation,
        IReadOnlyDictionary<string, int> inventory,
        int weekCustomersServed, decimal weekEarnings, decimal weekTips,
        IReadOnlyList<RegularProgress> regulars)
    {
        Day = day;
        Result = result;
        Wallet = wallet;
        Reputation = reputation;
        Inventory = inventory;
        WeekCustomersServed = weekCustomersServed;
        WeekEarnings = weekEarnings;
        WeekTips = weekTips;
        Regulars = regulars;
    }

    /// <summary>The checkpoint for a day that has just closed.</summary>
    public static GameCheckpoint FromClosedDay(DayManager day, Stall stall, RegularRoster regulars)
    {
        if (day.CurrentPhase != DayPhase.Close)
            throw new InvalidOperationException("Only a closed day can be saved.");

        bool ended = day.IsGameOver;

        return new GameCheckpoint(
            day: ended ? day.CurrentDay : day.CurrentDay + 1,
            result: day.Result,
            wallet: stall.Wallet.Balance,
            reputation: ended ? day.Reputation : day.ReputationForNextDay,
            inventory: InventoryKeys.ToDictionary(key => key, key => stall.Inventory.GetQuantity(key)),
            weekCustomersServed: day.WeekCustomersServed,
            weekEarnings: day.WeekEarnings,
            weekTips: day.WeekTips,
            regulars: regulars.Regulars
                .Select(r => new RegularProgress(r.Id, r.Friendship, r.Visits))
                .ToList());
    }

    /// <summary>Rebuilds the stall, day and regulars at the start of the saved day.</summary>
    public RestoredGame Restore(float serviceDuration = 180f)
    {
        if (!CanResume)
            throw new InvalidOperationException("A finished game can't be continued.");

        var inventory = new Inventory();
        foreach ((string key, int quantity) in Inventory)
        {
            if (quantity > 0)
                inventory.AddStock(key, quantity);
        }

        var stall = new Stall(inventory, new Wallet(Wallet));

        DayManager dayManager = DayManager.Resume(
            stall, Day, Reputation,
            WeekCustomersServed, WeekEarnings, WeekTips,
            serviceDuration);

        RegularRoster roster = RegularRoster.CreateDefault();
        foreach (RegularProgress progress in Regulars)
            roster.Find(progress.Id)?.Restore(progress.Friendship, progress.Visits);

        return new RestoredGame(stall, dayManager, roster);
    }

    // ------------------------------------------------------------- JSON

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // Nullable fields, so a missing field is noticed instead of read as 0.
    private sealed class SaveFile
    {
        public int? Version { get; set; }
        public int? Day { get; set; }
        public string? Result { get; set; }
        public decimal? Wallet { get; set; }
        public int? Reputation { get; set; }
        public Dictionary<string, int>? Inventory { get; set; }
        public WeekFile? Week { get; set; }
        public List<RegularFile>? Regulars { get; set; }
    }

    private sealed class WeekFile
    {
        public int? CustomersServed { get; set; }
        public decimal? Sales { get; set; }
        public decimal? Tips { get; set; }
    }

    private sealed class RegularFile
    {
        public string? Id { get; set; }
        public int? Friendship { get; set; }
        public int? Visits { get; set; }
    }

    public string ToJson() => JsonSerializer.Serialize(new SaveFile
    {
        Version = CurrentVersion,
        Day = Day,
        Result = Result.ToString(),
        Wallet = Wallet,
        Reputation = Reputation,
        Inventory = new Dictionary<string, int>(Inventory),
        Week = new WeekFile
        {
            CustomersServed = WeekCustomersServed,
            Sales = WeekEarnings,
            Tips = WeekTips,
        },
        Regulars = Regulars
            .Select(r => new RegularFile { Id = r.Id, Friendship = r.Friendship, Visits = r.Visits })
            .ToList(),
    }, JsonOptions);

    /// <summary>
    /// Reads a save file. Returns false, with the reason, for anything that
    /// isn't a complete, sensible version-1 save: the caller then treats it
    /// as no save at all.
    /// </summary>
    public static bool TryParse(string? json, out GameCheckpoint? checkpoint, out string error)
    {
        checkpoint = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "The save file is empty.";
            return false;
        }

        SaveFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SaveFile>(json, JsonOptions);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException)
        {
            error = $"The save file is not valid JSON: {e.Message}";
            return false;
        }

        if (file == null)
        {
            error = "The save file is empty.";
            return false;
        }

        error = Validate(file);
        if (error.Length > 0)
            return false;

        GameResult result = Enum.Parse<GameResult>(file.Result!);

        var inventory = InventoryKeys.ToDictionary(
            key => key,
            key => file.Inventory!.TryGetValue(key, out int quantity) ? quantity : 0);

        var regulars = file.Regulars!
            .Select(r => new RegularProgress(r.Id!, r.Friendship!.Value, r.Visits!.Value))
            .ToList();

        checkpoint = new GameCheckpoint(
            file.Day!.Value, result, file.Wallet!.Value, file.Reputation!.Value, inventory,
            file.Week!.CustomersServed!.Value, file.Week.Sales!.Value, file.Week.Tips!.Value,
            regulars);

        return true;
    }

    /// <summary>The first problem with the file, or "" if there is none.</summary>
    private static string Validate(SaveFile file)
    {
        if (file.Version != CurrentVersion)
            return $"Unsupported save version: {file.Version?.ToString() ?? "missing"}.";

        if (file.Result == null ||
            !Enum.TryParse(file.Result, ignoreCase: false, out GameResult result) ||
            !Enum.IsDefined(result) ||
            file.Result != result.ToString())
        {
            return "The game result is missing or unknown.";
        }

        bool inProgress = result == GameResult.InProgress;

        // A game in progress resumes on Tuesday or later; a finished one
        // records the day it ended.
        int firstDay = inProgress ? 2 : 1;
        if (file.Day is not int day || day < firstDay || day > DayManager.TotalDays)
            return "The day is missing or out of range.";

        if (file.Wallet is not decimal wallet || wallet < 0)
            return "The wallet is missing or negative.";

        int lowestReputation = inProgress ? 1 : 0;
        if (file.Reputation is not int reputation ||
            reputation < lowestReputation ||
            reputation > Siomaian.Core.Reputation.Maximum)
        {
            return "The reputation is missing or out of range.";
        }

        if (file.Inventory == null)
            return "The inventory is missing.";

        foreach ((string key, int quantity) in file.Inventory)
        {
            if (!InventoryKeys.Contains(key))
                return $"Unknown inventory item: {key}.";

            if (quantity < 0)
                return $"Negative stock of {key}.";
        }

        if (file.Week is not { CustomersServed: >= 0, Sales: >= 0, Tips: >= 0 })
            return "The week's totals are missing or negative.";

        if (file.Regulars == null)
            return "The regulars are missing.";

        RegularRoster known = RegularRoster.CreateDefault();
        var seen = new HashSet<string>();

        foreach (RegularFile regular in file.Regulars)
        {
            if (regular.Id == null || known.Find(regular.Id) == null)
                return $"Unknown regular: {regular.Id ?? "missing"}.";

            if (!seen.Add(regular.Id))
                return $"Regular {regular.Id} is saved twice.";

            if (regular.Visits is not int visits || visits < 0)
                return $"Regular {regular.Id} has missing or negative visits.";

            // Each friendship point comes from a visit.
            if (regular.Friendship is not int friendship ||
                friendship < 0 ||
                friendship > Regular.MaxFriendship ||
                friendship > visits)
            {
                return $"Regular {regular.Id} has an impossible friendship level.";
            }
        }

        return "";
    }
}
