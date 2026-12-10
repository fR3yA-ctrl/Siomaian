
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
            capacity: 4,
            cookingTime: 10f,
            overcookTime: 20f);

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

        if (_returnedSiomai.Count > 0)
        {
            CookingState returnedState =
                _returnedSiomai.Dequeue();

            plate.AddSiomai(returnedState);

            return true;
        }

        if (!Steamer.TryTake(out CookingState state))
            return false;

        plate.AddSiomai(state);

        return true;
    }


    public bool AddCalamansiToPlate(Plate plate)
    {
        if (!CanAssemblePlates || plate.IsServed)
            return false;

        if (!Calamansi.TryConsume(1))
            return false;

        plate.AddCalamansi();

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

        return true;
    }

        public bool ReturnSoySauceFromPlate(Plate plate)
    {
        if (SoySauce.IsFull)
            return false;

        if (!plate.TryRemoveSoySauce())
            return false;

        SoySauce.Add(1);

        return true;
    }

    public bool ReturnChiliSauceFromPlate(Plate plate)
    {
        return plate.TryRemoveChiliSauce();
    }

    public bool AddChiliSauceToPlate(Plate plate)
    {
        if (!CanAssemblePlates ||
            plate.IsServed ||
            plate.HasChiliSauce)
        {
            return false;
        }

        // Chili sauce is unlimited.
        plate.AddChiliSauce();

        return true;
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
    }

    private readonly Queue<CookingState> _returnedSiomai
    = new();

    public int ReturnedSiomaiCount =>
    _returnedSiomai.Count;
}
