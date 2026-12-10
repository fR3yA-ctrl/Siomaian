
using System;
using System.Collections.Generic;
using System.Linq;

namespace Siomaian.Core;

public class Stall
{
    public const decimal SiomaiPrice = 10m;

    public Inventory Inventory { get; }

    public Wallet Wallet { get; }

    public Steamer Steamer { get; }

    public Calamansi Calamansi { get; }

    public SoySauce SoySauce { get; }
    

    private readonly List<Condiment> _condiments;

    private readonly List<PrepTask> _prepTasks;

    private readonly HashSet<Plate> _activePlates = new();

    

    public IReadOnlyList<Condiment> Condiments =>
        _condiments.AsReadOnly();

    public IReadOnlyList<PrepTask> PrepTasks =>
        _prepTasks.AsReadOnly();



    public SliceCalamansiTask SliceTask { get; }

    public RefillSoySauceTask RefillTask { get; }

    public SteamSiomaiTask SteamTask { get; }

    // Kept in step with the day by DayManager.
    private DayPhase _phase = DayPhase.Prep;

    /// <summary>Prep tasks can be done during Prep and Open.</summary>
    public bool CanPrepare =>
        _phase == DayPhase.Prep || _phase == DayPhase.Open;

    /// <summary>Plates can only be put together while the stall is open.</summary>
    public bool CanAssemblePlates =>
        _phase == DayPhase.Open;
        
    public bool CanPurchaseSupplies =>
        _phase == DayPhase.Prep;

    public SupplyShop SupplyShop { get; }

    internal void SetPhase(DayPhase phase)
    {
        _phase = phase;
    }

    public Stall(
        Inventory inventory,
        Wallet wallet)
    {
        Inventory = inventory;
        Wallet = wallet;

        Steamer = new Steamer(
            capacity: Steamer.DefaultCapacity,
            cookingTime: Steamer.DefaultCookingTime,
            overcookTime: Steamer.DefaultOvercookTime);

        Calamansi = new Calamansi(8);
        SoySauce = new SoySauce(10);

        _condiments = new List<Condiment>
        {
            Calamansi,
            SoySauce
        };

        SliceTask = new SliceCalamansiTask(
            Inventory, Calamansi);

        RefillTask = new RefillSoySauceTask(
            Inventory, SoySauce);

        SteamTask = new SteamSiomaiTask(
            Inventory, Steamer);

        _prepTasks = new List<PrepTask>
        {
            SliceTask,
            RefillTask,
            SteamTask
        };
        
        SupplyShop = new SupplyShop(this);

    }

    public static Stall CreateNewGame()
    {
        Inventory inventory = new Inventory();

        // Free starting supplies from Mom or Tita.
        inventory.AddStock("RawSiomai", 40);
        inventory.AddStock("Calamansi", 10);
        inventory.AddStock("SoySauce", 20);

        Wallet wallet = new Wallet(500m);

        return new Stall(inventory, wallet);
    }

    public bool IsPrepComplete()
    {
        return _prepTasks.All(
            task => task.IsComplete());
    }

    public void PerformPrepTask(PrepTask task)
    {
        if (!CanPrepare || !_prepTasks.Contains(task))
            return;

        task.Perform();
    }

    /// <summary>
    /// Throws away an overcooked batch so the steamer can be used again.
    /// </summary>
    public bool DiscardOvercookedSiomai()
    {
        if (!CanPrepare)
            return false;

        return Steamer.TryDiscardOvercooked();
    }

    public void Update(float deltaTime)
    {
        if (deltaTime < 0)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime));

        Steamer.Update(deltaTime);

        foreach (PrepTask task in _prepTasks)
        {
            task.Update(deltaTime);
        }
    }


    public bool AddSiomaiToPlate(Plate plate)
    {
        if (!CanAssemblePlates || plate.IsServed)
            return false;

        // Siomai put back from a plate are used first.
        if (_returnedSiomai.Count > 0)
        {
            CookingState returnedState =
                _returnedSiomai.Dequeue();

            plate.AddSiomai(returnedState);

            _activePlates.Add(plate);

            return true;
        }

        if (!Steamer.TryTake(out CookingState state))
        return false;

        plate.AddSiomai(state);

        _activePlates.Add(plate);

        return true;
    }


    
    public bool AddCalamansiToPlate(Plate plate)
    {
        if (!CanAssemblePlates || plate.IsServed)
            return false;

        if (!Calamansi.TryConsume(1))
            return false;

        plate.AddCalamansi();

        _activePlates.Add(plate);

        return true;
    }

    public bool AddSoySauceToPlate(Plate plate)
    {
        if (!CanAssemblePlates ||
            plate.IsServed ||
            plate.HasSoySauce)
        {
            return false;
        }

        if (!SoySauce.TryConsume(1))
            return false;

        plate.AddSoySauce();

        _activePlates.Add(plate);

        return true;
    }

    public bool AddChiliSauceToPlate(Plate plate)
    {
        if (!CanAssemblePlates ||
            plate.IsServed ||
            plate.HasChiliSauce)
        {
            return false;
        }

        plate.AddChiliSauce();

        _activePlates.Add(plate);

        return true;
    }


    // ---------- Putting items back from a plate (Open only) ----------
    // A served plate can't be changed (Plate checks IsServed), and each
    // item goes back to where it came from, so nothing is duplicated.

    /// <summary>
    /// Puts the last siomai on the plate back, keeping its cooking state.
    /// It is the next one used by AddSiomaiToPlate.
    /// </summary>
    public bool ReturnSiomaiFromPlate(Plate plate)
    {
        if (!CanAssemblePlates)
            return false;

        if (!plate.TryRemoveSiomai(
                plate.SiomaiCount - 1,
                out CookingState state))
        {
            return false;
        }

        _returnedSiomai.Enqueue(state);

        return true;
    }

    public bool ReturnCalamansiFromPlate(Plate plate)
    {
        if (!CanAssemblePlates || Calamansi.IsFull)
            return false;

        if (!plate.TryRemoveCalamansi())
            return false;

        Calamansi.Add(1);

        return true;
    }

    public bool ReturnSoySauceFromPlate(Plate plate)
    {
        if (!CanAssemblePlates || SoySauce.IsFull)
            return false;

        if (!plate.TryRemoveSoySauce())
            return false;

        SoySauce.Add(1);

        return true;
    }

    public bool ReturnChiliSauceFromPlate(Plate plate)
    {
        if (!CanAssemblePlates)
            return false;

        // Chili sauce is unlimited, so nothing goes back into stock.
        return plate.TryRemoveChiliSauce();
    }

    
    public decimal CalculatePrice(int siomaiCount)
    {
        if (siomaiCount < 0)
            throw new ArgumentOutOfRangeException(
                nameof(siomaiCount));

        return siomaiCount * SiomaiPrice;
    }

    public void ResetPreparation()
    {
        RefillTask.StopRefilling();

        Calamansi.Clear();
        SoySauce.Clear();
        Steamer.Clear();

        _returnedSiomai.Clear();

        foreach (Plate plate in _activePlates)
        {
            EmptyPlate(plate);
        }

        _activePlates.Clear();
    }

    private readonly Queue<CookingState> _returnedSiomai
    = new();

    public int ReturnedSiomaiCount =>
    _returnedSiomai.Count;

    public IReadOnlyList<CookingState> ReturnedSiomai =>
    Array.AsReadOnly(_returnedSiomai.ToArray());

    public bool DiscardReturnedSiomai(int index)
    {
        if (!CanAssemblePlates ||
            index < 0 ||
            index >= _returnedSiomai.Count)
        {
            return false;
        }

        CookingState[] pieces =
            _returnedSiomai.ToArray();

        _returnedSiomai.Clear();

        for (int i = 0; i < pieces.Length; i++)
        {
            if (i != index)
            {
                _returnedSiomai.Enqueue(pieces[i]);
            }
        }

        return true;
    }

    private void EmptyPlate(Plate plate)
    {
        if (plate.IsServed)
            return;

        while (plate.SiomaiCount > 0)
        {
            plate.TryRemoveSiomai(0, out _);
        }

        while (plate.CalamansiCount > 0)
        {
            plate.TryRemoveCalamansi();
        }

        plate.TryRemoveSoySauce();
        plate.TryRemoveChiliSauce();
    }


    public bool DiscardPlate(Plate plate)
    {
        if (!CanAssemblePlates || plate.IsServed)
            return false;

        EmptyPlate(plate);

        return true;
    }

    

}
