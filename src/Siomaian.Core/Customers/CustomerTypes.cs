
using System;

namespace Siomaian.Core;

public class StudentCustomer : Customer
{
    public StudentCustomer()
        : base("Student")
    {
    }

    public override float GetPatience()
    {
        return 75f;
    }

    public override Order PlaceOrder()
    {
        Random random = Random.Shared;

        return new Order(
            siomaiCount: random.Next(2, 5),
            calamansiCount: random.Next(0, 2),
            requiresSoySauce: random.NextDouble() < 0.8,
            requiresChiliSauce: random.NextDouble() < 0.5);
    }

    public override string GetDialogue()
    {
        return "Ate, order ko!";
    }
}


public class ManongCustomer : Customer
{
    public ManongCustomer()
        : base("Manong")
    {
    }

    public override float GetPatience()
    {
        return 90f;
    }

    public override Order PlaceOrder()
    {
        Random random = Random.Shared;

        return new Order(
            siomaiCount: random.Next(3, 5),
            calamansiCount: 1,
            requiresSoySauce: true,
            requiresChiliSauce: random.NextDouble() < 0.7);
    }

    public override string GetDialogue()
    {
        return "Maayong adlaw, inday!";
    }
}


public class RushedWorker : Customer
{
    public RushedWorker()
        : base("Rushed Worker")
    {
    }

    public override float GetPatience()
    {
        return 45f;
    }

    public override Order PlaceOrder()
    {
        Random random = Random.Shared;

        return new Order(
            siomaiCount: random.Next(2, 4),
            calamansiCount: random.Next(0, 2),
            requiresSoySauce: random.NextDouble() < 0.7,
            requiresChiliSauce: random.NextDouble() < 0.3);
    }

    public override string GetDialogue()
    {
        return "Dali lang, please. Nagdali ko.";
    }
}
