
using System;

namespace Siomaian.Core;

public abstract class Condiment
{
    public string Name { get; }

    public int Capacity { get; }

    public int Quantity { get; private set; }

    public int AvailableSpace => Capacity - Quantity;

    public bool IsFull => Quantity == Capacity;

    public bool IsEmpty => Quantity == 0;

    protected Condiment(string name, int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(capacity));

        Name = name;
        Capacity = capacity;
    }

    public void Add(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(amount));

        Quantity += Math.Min(amount, AvailableSpace);
    }

    public bool TryConsume(int amount)
    {
        if (amount <= 0 || amount > Quantity)
            return false;

        Quantity -= amount;

        return true;
    }

    public void Clear()
    {
        Quantity = 0;
    }
}

public class Calamansi : Condiment
{
    public Calamansi(int capacity)
        : base("Calamansi", capacity)
    {
    }
}

public class SoySauce : Condiment
{
    public SoySauce(int capacity)
        : base("Soy Sauce", capacity)
    {
    }
}
