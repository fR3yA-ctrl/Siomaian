using System;
using System.Collections.Generic;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// The supplier: lists each bundle the core's <see cref="SupplyShop"/> sells
/// with its price and the stock on hand, and buys through
/// <see cref="SupplyShop.Purchase"/>, which checks the phase and the wallet.
/// </summary>
public partial class ShopPanel : ModalPanel
{
    private readonly Dictionary<SupplyType, (Label Offer, Label Stock, Button Buy)> _rows = new();

    private Stall? _stall;
    private Label _wallet = null!;
    private Label _message = null!;

    /// <summary>Raised when the player closes the shop.</summary>
    public event Action? Closed;

    protected override void BuildContent()
    {
        AddLabel(Content, "Supplier", 11);
        _wallet = AddLabel(Content, "");

        foreach (SupplyType type in Enum.GetValues<SupplyType>())
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            Content.AddChild(row);

            Label offer = AddLabel(row, "");
            offer.CustomMinimumSize = new Vector2(150, 0);

            Label stock = AddLabel(row, "");
            stock.CustomMinimumSize = new Vector2(50, 0);

            Button buy = AddButton(row, "Buy", () => Buy(type));

            _rows[type] = (offer, stock, buy);
        }

        _message = AddLabel(Content, "");
        AddButton(Content, "Close", Close);
    }

    public void Open(Stall stall)
    {
        _stall = stall;
        _message.Text = "Bundles arrive straight away.";
        _message.AddThemeColorOverride("font_color", Ink);
        Refresh();
        Show();
    }

    public void Close()
    {
        if (!Visible)
            return;

        Hide();
        Closed?.Invoke();
    }

    private void Buy(SupplyType type)
    {
        if (_stall == null)
            return;

        SupplyShop shop = _stall.SupplyShop;
        SupplyItem item = shop.GetSupply(type);

        // The core spends the money and adds the stock, or refuses.
        PurchaseResult result = shop.Purchase(type);

        _message.Text = result switch
        {
            PurchaseResult.Success =>
                $"Bought {item.BundleQuantity} {item.Name}.",
            PurchaseResult.InsufficientFunds =>
                $"Not enough money for {item.Name} (P{item.BundlePrice:0}).",
            PurchaseResult.ShopClosed =>
                "The supplier only sells during Prep.",
            _ => $"Purchase failed: {result}.",
        };

        _message.AddThemeColorOverride(
            "font_color",
            result == PurchaseResult.Success ? Ink : Warning);

        Refresh();
    }

    /// <summary>Shows the current wallet, prices and stock.</summary>
    private void Refresh()
    {
        if (_stall == null)
            return;

        SupplyShop shop = _stall.SupplyShop;
        decimal balance = _stall.Wallet.Balance;

        _wallet.Text = $"Wallet: P{balance:0}";

        foreach ((SupplyType type, (Label offer, Label stock, Button buy)) in _rows)
        {
            SupplyItem item = shop.GetSupply(type);
            bool affordable = item.BundlePrice <= balance;

            offer.Text = $"{item.Name}: {item.BundleQuantity} for P{item.BundlePrice:0}";
            offer.AddThemeColorOverride("font_color", affordable ? Ink : Warning);

            stock.Text = $"Have {_stall.Inventory.GetQuantity(item.InventoryKey)}";

            buy.Disabled = !shop.IsOpen;
            buy.TooltipText = affordable ? "" : "Not enough money";
        }
    }
}
