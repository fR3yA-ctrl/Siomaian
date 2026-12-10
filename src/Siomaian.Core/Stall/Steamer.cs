
using System;

namespace Siomaian.Core;

public enum CookingState
{
    Raw,
    Cooked,
    Overcooked
}

public class Steamer
{
    // The stall's steamer: 8 pieces, cooked after 8 seconds, overcooked
    // 45 seconds after the batch went in (a 37-second window to serve).
    public const int DefaultCapacity = 8;
    public const float DefaultCookingTime = 8f;
    public const float DefaultOvercookTime = 45f;

    public int Capacity { get; }

    public int PieceCount { get; private set; }

    public float CookingTime { get; }

    public float OvercookTime { get; }

    public float ElapsedTime { get; private set; }

    public bool IsRunning => PieceCount > 0;


    public CookingState State
    {
        get
        {
            if (ElapsedTime >= OvercookTime)
                return CookingState.Overcooked;

            if (ElapsedTime >= CookingTime)
                return CookingState.Cooked;

            return CookingState.Raw;
        }
    }

    public Steamer(
        int capacity = DefaultCapacity,
        float cookingTime = DefaultCookingTime,
        float overcookTime = DefaultOvercookTime)
    {
        if (capacity <= 0 ||
            cookingTime <= 0 ||
            overcookTime <= cookingTime)
        {
            throw new ArgumentOutOfRangeException();
        }

        Capacity = capacity;
        CookingTime = cookingTime;
        OvercookTime = overcookTime;
    }

    public void Start(int amount)
    {
        if (PieceCount > 0)
            throw new InvalidOperationException(
                "The steamer is already occupied.");

        if (amount <= 0 || amount > Capacity)
            throw new ArgumentOutOfRangeException(
                nameof(amount));

        PieceCount = amount;
        ElapsedTime = 0f;
    }

    public void Update(float deltaTime)
    {
        if (deltaTime < 0)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime));

        if (IsRunning)
        {
            ElapsedTime += deltaTime;
        }
    }

    public bool TryTake(out CookingState state)
    {
        state = State;

        if (PieceCount == 0)
            return false;

        PieceCount--;

        if (PieceCount == 0)
            Clear();

        return true;
    }

    /// <summary>
    /// Throws away an overcooked batch so a new one can be started.
    /// A raw or cooked batch can't be thrown away.
    /// </summary>
    public bool TryDiscardOvercooked()
    {
        if (PieceCount == 0 ||
            State != CookingState.Overcooked)
        {
            return false;
        }

        Clear();

        return true;
    }

    public void Clear()
    {
        PieceCount = 0;
        ElapsedTime = 0f;
    }
}
