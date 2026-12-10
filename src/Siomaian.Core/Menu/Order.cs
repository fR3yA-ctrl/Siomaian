
using System;
using System.Collections.Generic;
using System.Linq;

namespace Siomaian.Core;

public class Order
{
    private readonly List<MenuItem> _items = new();

    public IReadOnlyList<MenuItem> Items =>
        _items.AsReadOnly();

    public int SiomaiCount => _items.Count;

    public int CalamansiCount { get; }

    public bool RequiresSoySauce { get; }

    public bool RequiresChiliSauce { get; }

    public decimal TotalPrice =>
        _items.Sum(item => item.Price);

    public Order(
        int siomaiCount,
        int calamansiCount,
        bool requiresSoySauce,
        bool requiresChiliSauce)
    {
        if (siomaiCount < 2 || siomaiCount > 4)
            throw new ArgumentOutOfRangeException(
                nameof(siomaiCount));

        if (calamansiCount < 0)
            throw new ArgumentOutOfRangeException(
                nameof(calamansiCount));

        for (int i = 0; i < siomaiCount; i++)
        {
            _items.Add(new PorkSiomai());
        }

        CalamansiCount = calamansiCount;
        RequiresSoySauce = requiresSoySauce;
        RequiresChiliSauce = requiresChiliSauce;
    }

    public bool MatchesPlate(Plate plate)
    {
        return plate.MatchesOrder(
            SiomaiCount,
            CalamansiCount,
            RequiresSoySauce,
            RequiresChiliSauce);
    }
}
