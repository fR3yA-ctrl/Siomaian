
using System;
using System.Collections.Generic;

namespace Siomaian.Core;

public enum PurchaseResult
{
    Success,
    ShopClosed,
    InvalidSupply,
    InvalidQuantity,
    InsufficientFunds,
    StockLimitExceeded
}

public class SupplyShop
{
    private readonly Stall _stall;

    private readonly Dictionary<SupplyType, SupplyItem>
        _catalog = new()
    {
        {
            SupplyType.RawSiomai,
            new SupplyItem(
                SupplyType.RawSiomai,
                "Homemade Siomai",
                "RawSiomai",
                20,
                100m)
        },
        {
            SupplyType.Calamansi,
            new SupplyItem(
                SupplyType.Calamansi,
                "Fresh Calamansi",
                "Calamansi",
                10,
                20m)
        },
        {
            SupplyType.SoySauce,
            new SupplyItem(
                SupplyType.SoySauce,
                "Soy Sauce",
                "SoySauce",
                20,
                20m)
        }
    };

    public IReadOnlyCollection<SupplyItem> Catalog =>
        _catalog.Values;

    public bool IsOpen => _stall.CanPurchaseSupplies;

    internal SupplyShop(Stall stall)
    {
        _stall = stall;
    }

    public SupplyItem GetSupply(SupplyType type)
    {
        if (!_catalog.TryGetValue(type, out SupplyItem? item))
        {
            throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Unknown supply type.");
        }

        return item;
    }

    public decimal GetTotalCost(
        SupplyType type,
        int bundleCount = 1)
    {
        if (bundleCount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(bundleCount));

        SupplyItem item = GetSupply(type);

        return item.BundlePrice * bundleCount;
    }

    public PurchaseResult Purchase(
        SupplyType type,
        int bundleCount = 1)
    {
        // Purchases are only available during Prep.
        if (!IsOpen)
            return PurchaseResult.ShopClosed;

        if (bundleCount <= 0)
            return PurchaseResult.InvalidQuantity;

        if (!_catalog.TryGetValue(
            type, out SupplyItem? item))
        {
            return PurchaseResult.InvalidSupply;
        }

        long totalQuantity =
            (long)item.BundleQuantity * bundleCount;

        int currentQuantity =
            _stall.Inventory.GetQuantity(
                item.InventoryKey);

        // Prevent integer overflow in inventory.
        if (totalQuantity >
            int.MaxValue - (long)currentQuantity)
        {
            return PurchaseResult.StockLimitExceeded;
        }

        decimal totalCost =
            item.BundlePrice * bundleCount;

        if (!_stall.Wallet.TrySpend(totalCost))
        {
            return PurchaseResult.InsufficientFunds;
        }

        // Supplies arrive immediately.
        _stall.Inventory.AddStock(
            item.InventoryKey,
            (int)totalQuantity);

        return PurchaseResult.Success;
    }
}
