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
        // Done when the bowl has no room for another fruit's two halves,
        // or there is no fruit left to slice.
        return _calamansi.AvailableSpace < 2
            || _inventory.GetQuantity("Calamansi") == 0;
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
        // Done when the container is full, or there is no soy sauce
        // left to pour in.
        return _soySauce.IsFull
            || _inventory.GetQuantity("SoySauce") == 0;
    }
}

// ========================================
// STEAMING SIOMAI
// ========================================

public class SteamSiomaiTask : PrepTask
{
    private readonly Inventory _inventory;
    private readonly Steamer _steamer;

    // How many siomai wait in the serving tray (none if there is no tray).
    private readonly Func<int> _traySiomaiCount;

    public SteamSiomaiTask(
        Inventory inventory,
        Steamer steamer,
        Func<int>? traySiomaiCount = null)
        : base("Steam Siomai")
    {
        _inventory = inventory;
        _steamer = steamer;
        _traySiomaiCount = traySiomaiCount ?? (() => 0);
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
        // An empty steamer is fine once cooked siomai wait in the serving
        // tray, or when there is nothing left to steam.
        if (_steamer.PieceCount == 0)
        {
            return _traySiomaiCount() > 0
                || _inventory.GetQuantity("RawSiomai") == 0;
        }

        // Any properly cooked batch counts as prepared.
        return _steamer.State == CookingState.Cooked;
    }
}
