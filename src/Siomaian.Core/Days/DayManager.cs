
using System;

namespace Siomaian.Core;

public enum DayPhase
{
    Prep,
    Open,
    Close
}

public enum GameResult
{
    InProgress,
    Won,
    LostReputation,
    LostRent
}

public class DayManager
{
    public const int TotalDays = 5;
    public const decimal FridayRent = 1000m;

    private readonly Stall _stall;
    private readonly float _serviceDuration;

    public int CurrentDay { get; private set; } = 1;

    public DayPhase CurrentPhase { get; private set; }
        = DayPhase.Prep;

    public GameResult Result { get; private set; }
        = GameResult.InProgress;

    public float TimeRemaining { get; private set; }

    private readonly Reputation _reputation;

    public int Reputation => _reputation.Value;

    public int CustomersServed { get; private set; }

    public decimal DailyEarnings { get; private set; }

    public decimal DailyTips { get; private set; }

    // Totals for the whole week, kept across days (and in the save file).

    public int WeekCustomersServed { get; private set; }

    public decimal WeekEarnings { get; private set; }

    public decimal WeekTips { get; private set; }

    /// <summary>The rent taken from the wallet: only once Friday is won.</summary>
    public decimal RentPaid =>
        Result == GameResult.Won ? FridayRent : 0m;

    /// <summary>
    /// The reputation the next day starts with: the same, except that
    /// Monday's practice score is reset to full (as <see cref="NextDay"/> does).
    /// </summary>
    public int ReputationForNextDay =>
        IsTutorial ? Siomaian.Core.Reputation.Maximum : Reputation;

    public bool IsTutorial => CurrentDay == 1;

    public bool IsFinalDay => CurrentDay == TotalDays;

    public bool IsGameOver =>
        Result != GameResult.InProgress;

    public bool CanAcceptCustomers =>
        CurrentPhase == DayPhase.Open &&
        TimeRemaining > 0 &&
        !IsGameOver;

    public event Action<DayPhase>? PhaseChanged;

    public event Action? DayEnded;

    public DayManager(
        Stall stall,
        float serviceDuration = 180f)
        : this(stall, serviceDuration, day: 1,
               reputation: Siomaian.Core.Reputation.Maximum)
    {
    }

    private DayManager(
        Stall stall,
        float serviceDuration,
        int day,
        int reputation)
    {
        if (serviceDuration <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(serviceDuration));

        _stall = stall;
        _serviceDuration = serviceDuration;

        CurrentDay = day;
        _reputation = new Reputation(reputation);

        TimeRemaining = serviceDuration;

        _stall.SetPhase(CurrentPhase);
    }

    /// <summary>
    /// A day manager at the start (Prep) of a saved day, with the week's
    /// totals so far. Only a checkpoint resumes a game, and checkpoints are
    /// taken after a day closes, so the day is Tuesday or later.
    /// </summary>
    internal static DayManager Resume(
        Stall stall,
        int day,
        int reputation,
        int weekCustomersServed,
        decimal weekEarnings,
        decimal weekTips,
        float serviceDuration = 180f)
    {
        if (day < 2 || day > TotalDays)
            throw new ArgumentOutOfRangeException(nameof(day));

        if (reputation < 1 || reputation > Siomaian.Core.Reputation.Maximum)
            throw new ArgumentOutOfRangeException(nameof(reputation));

        if (weekCustomersServed < 0 || weekEarnings < 0 || weekTips < 0)
            throw new ArgumentOutOfRangeException(nameof(weekCustomersServed));

        return new DayManager(stall, serviceDuration, day, reputation)
        {
            WeekCustomersServed = weekCustomersServed,
            WeekEarnings = weekEarnings,
            WeekTips = weekTips,
        };
    }

    public bool OpenStall()
    {
        if (CurrentPhase != DayPhase.Prep ||
            IsGameOver ||
            !_stall.IsPrepComplete())
        {
            return false;
        }

        TimeRemaining = _serviceDuration;
        ChangePhase(DayPhase.Open);

        return true;
    }

    public void Update(
        float deltaTime,
        int pendingCustomers)
    {
        if (deltaTime < 0 || pendingCustomers < 0)
            throw new ArgumentOutOfRangeException();

        if (IsGameOver ||
            CurrentPhase == DayPhase.Close)
        {
            return;
        }

        // Equipment can operate during Prep and Open.
        _stall.Update(deltaTime);

        if (CurrentPhase != DayPhase.Open)
            return;

        TimeRemaining = Math.Max(
            0f,
            TimeRemaining - deltaTime);

        // Finish remaining customers before closing.
        if (TimeRemaining == 0 &&
            pendingCustomers == 0)
        {
            CloseStall();
        }
    }

    public bool CanServeCustomers =>
        CurrentPhase == DayPhase.Open &&
        !IsGameOver;

    public void RecordSale(decimal earnings, decimal tip)
    {
        if (!CanServeCustomers)
            return;

        if (earnings < 0 || tip < 0)
            throw new ArgumentOutOfRangeException();

        CustomersServed++;
        DailyEarnings += earnings;
        DailyTips += tip;

        WeekCustomersServed++;
        WeekEarnings += earnings;
        WeekTips += tip;

        // The money goes into the wallet, so it can pay Friday's rent.
        decimal total = earnings + tip;
        if (total > 0)
            _stall.Wallet.Deposit(total);
    }

    
    public void ChangeReputation(int amount)
    {
        if (IsGameOver ||
            CurrentPhase != DayPhase.Open)
        {
            return;
        }

        _reputation.Change(
            amount,
            protectedMode: IsTutorial);

        if (_reputation.IsDepleted)
        {
            Result = GameResult.LostReputation;

            ChangePhase(DayPhase.Close);

            DayEnded?.Invoke();
        }
    }


    private void CloseStall()
    {
        if (CurrentPhase != DayPhase.Open)
            return;

        if (IsFinalDay)
        {
            Result = _stall.Wallet.TrySpend(FridayRent)
                ? GameResult.Won
                : GameResult.LostRent;
        }

        ChangePhase(DayPhase.Close);

        DayEnded?.Invoke();
    }

    public bool NextDay()
    {
        if (CurrentPhase != DayPhase.Close ||
            IsGameOver ||
            IsFinalDay)
        {
            return false;
        }

        // Tutorial mistakes should not carry over (see ReputationForNextDay).
        bool endingTutorial = IsTutorial;

        CurrentDay++;

        if (endingTutorial)
        {
            _reputation.Reset();
        }

        CustomersServed = 0;
        DailyEarnings = 0;
        DailyTips = 0;
        TimeRemaining = _serviceDuration;

        _stall.ResetPreparation();

        ChangePhase(DayPhase.Prep);

        return true;
    }

    private void ChangePhase(DayPhase phase)
    {
        CurrentPhase = phase;

        // The stall uses the phase to allow or refuse prep and plating.
        _stall.SetPhase(phase);

        PhaseChanged?.Invoke(phase);
    }
}
