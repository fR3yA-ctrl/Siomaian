
using System;
using System.Collections.Generic;

namespace Siomaian.Core;

public class Inventory
{
    private readonly Dictionary<string, int> _stock
        = new();


    public int GetQuantity(string item)
    {
        return _stock.TryGetValue(item, out int quantity)
            ? quantity
            : 0;
    }

    public void AddStock(string item, int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(amount));

        _stock[item] = checked(
            GetQuantity(item) + amount);
    }

    public bool TryConsume(string item, int amount)
    {
        if (amount <= 0)
            return false;

        if (GetQuantity(item) < amount)
            return false;

        _stock[item] -= amount;

        return true;
    }





}
