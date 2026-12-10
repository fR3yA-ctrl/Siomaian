
using System;

namespace Siomaian.Core;

public class Reputation
{
    public const int Maximum = 100;

    public int Value { get; private set; }

    public bool IsDepleted => Value == 0;

    public Reputation(int startingValue = 100)
    {
        Value = Math.Clamp(
            startingValue,
            0,
            Maximum);
    }

    public void Change(
        int amount,
        bool protectedMode = false)
    {
        int minimum = protectedMode ? 1 : 0;

        Value = (int)Math.Clamp(
            (long)Value + amount,
            minimum,
            Maximum);
    }

        public void Reset()
    {
        Value = Maximum;
    }
}
