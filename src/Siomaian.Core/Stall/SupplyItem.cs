
using System;

namespace Siomaian.Core;

public enum SupplyType
{
    RawSiomai,
    Calamansi,
    SoySauce
}

public class SupplyItem
{
    public SupplyType Type { get; }

    public string Name { get; }

    public string InventoryKey { get; }

    public int BundleQuantity { get; }

    public decimal BundlePrice { get; }

    public decimal UnitPrice =>
        BundlePrice / BundleQuantity;

    public SupplyItem(
        SupplyType type,
        string name,
        string inventoryKey,
        int bundleQuantity,
        decimal bundlePrice)
    {
        if (bundleQuantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(bundleQuantity));

        if (bundlePrice <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(bundlePrice));

        Type = type;
        Name = name;
        InventoryKey = inventoryKey;
        BundleQuantity = bundleQuantity;
        BundlePrice = bundlePrice;
    }
}
