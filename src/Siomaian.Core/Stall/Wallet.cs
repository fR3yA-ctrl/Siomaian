
using System;

namespace Siomaian.Core;

public class Wallet
{
    public decimal Balance { get; private set; }


    public Wallet(decimal startingMoney = 500m)
    {
        if (startingMoney < 0)
            throw new ArgumentOutOfRangeException(
                nameof(startingMoney));

        Balance = startingMoney;
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(amount));

        Balance += amount;
    }

    public bool TrySpend(decimal amount)
    {
        if (amount <= 0 || amount > Balance)
            return false;

        Balance -= amount;

        return true;
    }
}
