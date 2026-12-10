
using System;

namespace Siomaian.Core;

public abstract class PrepTask
{
    public string Name { get; }

    protected PrepTask(string name)
    {
        Name = name;
    }

    public abstract void Perform();

    public abstract bool IsComplete();

    public virtual void Update(float deltaTime)
    {
    }
}


// ========================================
// CALAMANSI
// ========================================

public class SliceCalamansiTask : PrepTask
{
    private readonly Inventory _inventory;
    private readonly Calamansi _calamansi;

    public SliceCalamansiTask(
        Inventory inventory,
        Calamansi calamansi)
        : base("Slice Calamansi")
    {
        _inventory = inventory;
        _calamansi = calamansi;
    }

    public override void Perform()
{
    if (_calamansi.IsFull)
        return;

    if (_inventory.TryConsume("Calamansi", 1))
    {
        _calamansi.Add(2);
    }
}

    public override bool IsComplete()
    {
        return _calamansi.IsFull;
    }
}


// ========================================
// SOY SAUCE
// ========================================

public class RefillSoySauceTask : PrepTask
{
    private readonly Inventory _inventory;
    private readonly SoySauce _soySauce;

    private const float RefillRate = 2f;

    private float _progress;

    public bool IsRefilling { get; private set; }

    public RefillSoySauceTask(
        Inventory inventory,
        SoySauce soySauce)
        : base("Refill Soy Sauce")
    {
        _inventory = inventory;
        _soySauce = soySauce;
    }

    public override void Perform()
    {
        if (!_soySauce.IsFull)
        {
            IsRefilling = true;
        }
    }

    public void StopRefilling()
    {
        IsRefilling = false;
        _progress = 0f;
    }

    public override void Update(float deltaTime)
    {
        if (!IsRefilling)
            return;

        _progress += deltaTime * RefillRate;

        while (_progress >= 1f &&
               !_soySauce.IsFull)
        {
            if (!_inventory.TryConsume("SoySauce", 1))
            {
                StopRefilling();
                return;
            }

            _soySauce.Add(1);
            _progress -= 1f;
        }

        if (_soySauce.IsFull)
            StopRefilling();
    }

    public override bool IsComplete()
    {
        return _soySauce.IsFull;
    }
}


// ========================================
// STEAMING SIOMAI
// ========================================

public class SteamSiomaiTask : PrepTask
{
    private readonly Inventory _inventory;
    private readonly Steamer _steamer;

    public SteamSiomaiTask(
        Inventory inventory,
        Steamer steamer)
        : base("Steam Siomai")
    {
        _inventory = inventory;
        _steamer = steamer;
    }

    public override void Perform()
    {
        if (_steamer.IsRunning ||
            _steamer.PieceCount > 0)
        {
            return;
        }

        int available =
            _inventory.GetQuantity("RawSiomai");

        int amount = Math.Min(
            available,
            _steamer.Capacity);

        if (amount <= 0)
            return;

        if (_inventory.TryConsume("RawSiomai", amount))
        {
            _steamer.Start(amount);
        }
    }

    public override bool IsComplete()
    {
        return _steamer.PieceCount == _steamer.Capacity
            && _steamer.State == CookingState.Cooked;
    }
}
