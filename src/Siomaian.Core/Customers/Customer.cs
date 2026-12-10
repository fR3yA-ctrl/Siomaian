
using System;

namespace Siomaian.Core;

public enum CustomerState
{
    Arrived,
    Waiting,
    Served,
    Left
}

public enum CustomerReaction
{
    VerySatisfied,
    Satisfied,
    IncorrectOrder,
    PoorCooking,
    IncorrectAndPoorCooking,
    Impatient
}

public record ServiceResult(
    CustomerReaction Reaction,
    decimal Payment,
    decimal Tip,
    int ReputationChange
);

public abstract class Customer
{
    public string Name { get; }

    public Order? CurrentOrder { get; private set; }

    public CustomerState State { get; private set; }
        = CustomerState.Arrived;

    public const float OrderWaitDuration = 40f;

    public float RemainingOrderWait { get; private set; }
        = OrderWaitDuration;

    public bool IsWaitingToOrder =>
        State == CustomerState.Arrived;

    public int OrderWaitPercentage =>
        IsWaitingToOrder
            ? (int)Math.Clamp(
                RemainingOrderWait / OrderWaitDuration * 100f,
                0f,
                100f)
            : 0;


    public bool UpdateOrderWait(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime));

        if (!IsWaitingToOrder)
            return false;

        RemainingOrderWait = Math.Max(
            0f,
            RemainingOrderWait - deltaTime);

        if (RemainingOrderWait == 0)
        {
            LeaveWithoutOrdering();

            return true;
        }

        return false;
    }


    public float RemainingPatience { get; private set; }

    public int PatiencePercentage =>
        (int)Math.Clamp(
            RemainingPatience / GetPatience() * 100f,
            0f,
            100f);

    public bool HasLeft =>
        State == CustomerState.Left;

    public bool IsWaiting =>
        State == CustomerState.Waiting;

    protected Customer(string name)
    {
        Name = name;
    }

    public abstract float GetPatience();

    public abstract Order PlaceOrder();

    public abstract string GetDialogue();

    public virtual ServiceResult ReactToOrder(Plate plate)
    {
        return EvaluateOrder(plate);
    }

    
    public bool TakeOrder()
    {
        if (State != CustomerState.Arrived ||
            RemainingOrderWait <= 0)
        {
            return false;
        }

        CurrentOrder = PlaceOrder();

        RemainingPatience = GetPatience();

        RemainingOrderWait = 0f;

        State = CustomerState.Waiting;

        return true;
    }


    public bool Update(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime));

        if (!IsWaiting)
            return false;

        RemainingPatience = Math.Max(
            0f,
            RemainingPatience - deltaTime);

        if (RemainingPatience == 0)
        {
            State = CustomerState.Left;

            // True means the customer just left.
            return true;
        }

        return false;
    }

    protected ServiceResult EvaluateOrder(Plate plate)
    {
        if (CurrentOrder == null || !IsWaiting)
            throw new InvalidOperationException(
                "Customer has no active order.");

        bool correct =
            CurrentOrder.MatchesPlate(plate);

        bool properlyCooked =
            plate.IsProperlyCooked;

        bool servedQuickly =
            RemainingPatience >= GetPatience() / 2f;

        int payableQuantity = Math.Min(
            CurrentOrder.SiomaiCount,
            plate.SiomaiCount);

        decimal payment = CurrentOrder.Items
            .Take(payableQuantity)
            .Sum(item => item.Price);

        if (!correct && !properlyCooked)
        {
            return new ServiceResult(
                CustomerReaction.IncorrectAndPoorCooking,
                payment,
                0m,
                -10);
        }

        if (!correct)
        {
            return new ServiceResult(
                CustomerReaction.IncorrectOrder,
                payment,
                0m,
                -5);
        }

        if (!properlyCooked)
        {
            return new ServiceResult(
                CustomerReaction.PoorCooking,
                payment,
                0m,
                -5);
        }

        if (servedQuickly)
        {
            return new ServiceResult(
                CustomerReaction.VerySatisfied,
                payment,
                5m,
                2);
        }

        return new ServiceResult(
            CustomerReaction.Satisfied,
            payment,
            0m,
            1);
    }

    internal void MarkServed()
    {
        State = CustomerState.Served;
    }

    /// <summary>Used at closing time for a customer who never got to order.</summary>
    internal void LeaveWithoutOrdering()
    {
        if (State == CustomerState.Arrived)
            State = CustomerState.Left;
    }
}
