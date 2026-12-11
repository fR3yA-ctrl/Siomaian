using System.Collections.Generic;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>What a station puts on a plate during service.</summary>
public enum Ingredient
{
    Siomai,
    Calamansi,
    SoySauce,
    ChiliSauce,
}

/// <summary>An ingredient drawn above the stall, held under the cursor or in flight.</summary>
public readonly record struct FloatingIngredient(Ingredient Kind, Vector2 Centre, CookingState State);

/// <summary>Where a flight lands. Until it does, that place doesn't show the ingredient yet.</summary>
public enum FlightEnd
{
    /// <summary>Back to a station that shows no count (soy bottle, chili jar), or a cancelled drag.</summary>
    Station,
    Boat,
    Tray,
    CalamansiBin,
}

/// <summary>
/// The temporary ingredient sprites of the service view: the one held under
/// the cursor while dragging and the ones flying between stations and boats.
///
/// Purely cosmetic. Every transfer has already happened in the core when a
/// flight starts, so nothing here delays or repeats a transaction; a flight
/// only hides its ingredient at the destination until it lands. Advanced by
/// MainView's _Process (so it stops while the game is paused) and cleared
/// whenever the game is paused, a day ends or a new game starts.
/// </summary>
public sealed class IngredientFlights
{
    public const float StationToBoatTime = 0.22f;
    public const float SteamerToTrayTime = 0.18f;
    public const float SteamerToTrayStagger = 0.025f;
    public const float ReturnTime = 0.18f;
    public const float CancelTime = 0.15f;

    // A flight rises this much at most in its middle, so it reads as a toss.
    private const float MaxArc = 10f;

    private sealed class Flight
    {
        public required Ingredient Kind { get; init; }
        public required CookingState State { get; init; }
        public required Vector2 From { get; init; }
        public required Vector2 To { get; init; }
        public required float Duration { get; init; }
        public required float Delay { get; init; }
        public required FlightEnd End { get; init; }
        public required int Slot { get; init; }
        public float Elapsed { get; set; }

        public bool Landed => Elapsed >= Delay + Duration;

        public Vector2 Position
        {
            get
            {
                float t = Mathf.Clamp((Elapsed - Delay) / Duration, 0f, 1f);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);   // ease out
                float arc = Mathf.Min(MaxArc, From.DistanceTo(To) * 0.15f) * 4f * t * (1f - t);
                return From.Lerp(To, eased) + new Vector2(0f, -arc);
            }
        }
    }

    private readonly List<Flight> _flights = new();

    /// <summary>The ingredient under the cursor while dragging, if any.</summary>
    public FloatingIngredient? Held { get; private set; }

    /// <summary>Shows <paramref name="kind"/> under the cursor.</summary>
    public void Hold(Ingredient kind, CookingState state, Vector2 at) =>
        Held = new FloatingIngredient(kind, at, state);

    public void MoveHeld(Vector2 at)
    {
        if (Held is FloatingIngredient held)
            Held = held with { Centre = at };
    }

    /// <summary>The held ingredient was placed where it was dropped: it just goes.</summary>
    public void DropHeld() => Held = null;

    /// <summary>The held ingredient wasn't used: it slides back to its station.</summary>
    public void ReturnHeld(Vector2 station)
    {
        if (Held is not FloatingIngredient held)
            return;

        Held = null;
        Launch(held.Kind, held.State, held.Centre, station, FlightEnd.Station, -1, CancelTime);
    }

    /// <summary>
    /// The held ingredient was added to a plate: it flies from the cursor to
    /// the boat. False when nothing was held.
    /// </summary>
    public bool LaunchHeld(Vector2 to, int slot)
    {
        if (Held is not FloatingIngredient held)
            return false;

        Held = null;
        Launch(held.Kind, held.State, held.Centre, to, FlightEnd.Boat, slot, StationToBoatTime);
        return true;
    }

    /// <summary>
    /// Starts a flight. <paramref name="delay"/> keeps it waiting at
    /// <paramref name="from"/> first, for a staggered batch.
    /// </summary>
    public void Launch(Ingredient kind, CookingState state, Vector2 from, Vector2 to,
                       FlightEnd end, int slot, float duration, float delay = 0f)
    {
        _flights.Add(new Flight
        {
            Kind = kind,
            State = state,
            From = from,
            To = to,
            Duration = Mathf.Max(0.01f, duration),
            Delay = Mathf.Max(0f, delay),
            End = end,
            Slot = slot,
        });
    }

    /// <summary>How many of <paramref name="kind"/> are still on their way to this place.</summary>
    public int Arriving(FlightEnd end, Ingredient kind, int slot = -1)
    {
        int count = 0;

        foreach (Flight flight in _flights)
        {
            if (flight.End == end && flight.Kind == kind && flight.Slot == slot)
                count++;
        }

        return count;
    }

    /// <summary>
    /// Takes back the latest <paramref name="kind"/> still flying to a boat,
    /// when the plate gave it back before it landed: where it is now.
    /// </summary>
    public bool TryRecall(Ingredient kind, int slot, out Vector2 at)
    {
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            Flight flight = _flights[i];

            if (flight.End == FlightEnd.Boat && flight.Kind == kind && flight.Slot == slot)
            {
                at = flight.Position;
                _flights.RemoveAt(i);
                return true;
            }
        }

        at = default;
        return false;
    }

    /// <summary>The boat's plate was served or thrown away: whatever was flying to it goes.</summary>
    public void CancelToBoat(int slot) =>
        _flights.RemoveAll(flight => flight.End == FlightEnd.Boat && flight.Slot == slot);

    /// <summary>Removes every temporary sprite at once.</summary>
    public void Clear()
    {
        _flights.Clear();
        Held = null;
    }

    public void Update(float delta)
    {
        foreach (Flight flight in _flights)
            flight.Elapsed += delta;

        _flights.RemoveAll(flight => flight.Landed);
    }

    /// <summary>Fills <paramref name="into"/> with what to draw: the flights, then the held one on top.</summary>
    public void Collect(List<FloatingIngredient> into)
    {
        into.Clear();

        foreach (Flight flight in _flights)
            into.Add(new FloatingIngredient(flight.Kind, flight.Position, flight.State));

        if (Held is FloatingIngredient held)
            into.Add(held);
    }
}
