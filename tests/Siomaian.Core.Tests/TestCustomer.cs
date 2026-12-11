using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// A customer with a fixed order and patience, so results can be checked
/// exactly. The real customer types pick random orders.
/// </summary>
internal sealed class TestCustomer : Customer
{
    private readonly Order _order;
    private readonly float _patience;

    public TestCustomer(Order? order = null, float patience = 30f)
        : base("Test customer")
    {
        _order = order ?? SimpleOrder();
        _patience = patience;
    }

    /// <summary>2 siomai, 1 calamansi, soy sauce, no chili: ₱20.</summary>
    public static Order SimpleOrder() => new Order(2, 1, true, false);

    public override float GetPatience() => _patience;

    public override Order PlaceOrder() => _order;

    public override string GetDialogue() => "Test";
}
