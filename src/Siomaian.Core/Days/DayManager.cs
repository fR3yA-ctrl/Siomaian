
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

    private readonly Reputation _reputation = new();

    public int Reputation => _reputation.Value;

    public int CustomersServed { get; private set; }

    public decimal DailyEarnings { get; private set; }

    public decimal DailyTips { get; private set; }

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
    {
        if (serviceDuration <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(serviceDuration));

        _stall = stall;
        _serviceDuration = serviceDuration;

        TimeRemaining = serviceDuration;

        _stall.SetPhase(CurrentPhase);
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

        CurrentDay++;

        // Tutorial mistakes should not carry over.
        if (CurrentDay == 2)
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
