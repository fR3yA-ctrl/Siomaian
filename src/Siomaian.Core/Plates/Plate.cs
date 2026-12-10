
using System.Collections.Generic;
using System.Linq;

namespace Siomaian.Core;

public class Plate
{
    private readonly List<CookingState> _siomai
        = new();

    public IReadOnlyList<CookingState> Siomai =>
        _siomai.AsReadOnly();

    public int SiomaiCount => _siomai.Count;

    public int CalamansiCount { get; private set; }

    public bool HasSoySauce { get; private set; }

    public bool HasChiliSauce { get; private set; }

    public bool IsServed { get; private set; }

    public bool IsProperlyCooked =>
        SiomaiCount > 0 &&
        _siomai.All(
            state => state == CookingState.Cooked);

    internal void AddSiomai(CookingState state)
    {
        _siomai.Add(state);
    }

    internal void AddCalamansi()
    {
        CalamansiCount++;
    }

    internal void AddSoySauce()
    {
        HasSoySauce = true;
    }

    internal void AddChiliSauce()
    {
        HasChiliSauce = true;
    }

    internal void MarkServed()
    {
        IsServed = true;
    }

    public bool MatchesOrder(
        int requiredSiomai,
        int requiredCalamansi,
        bool requiresSoySauce,
        bool requiresChiliSauce)
    {
        return SiomaiCount == requiredSiomai
            && CalamansiCount == requiredCalamansi
            && HasSoySauce == requiresSoySauce
            && HasChiliSauce == requiresChiliSauce;
    }
}
