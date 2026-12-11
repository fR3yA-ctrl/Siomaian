using Siomaian.Core;

namespace Siomaian.Controllers;

/// <summary>
/// Owns one game: the core stall, day, customer queue and the week's
/// regulars. A new controller is a new game; <see cref="Resume"/> continues
/// from an end-of-day checkpoint.
/// </summary>
public class GameController
{
    public Stall Stall { get; }

    public DayManager DayManager { get; }

    public CustomerQueue CustomerQueue { get; }

    public RegularRoster Regulars { get; }

    /// <summary>A new game: Monday's Prep with the free starting supplies.</summary>
    public GameController()
        : this(Stall.CreateNewGame(), null, RegularRoster.CreateDefault())
    {
    }

    private GameController(Stall stall, DayManager? dayManager, RegularRoster regulars)
    {
        Stall = stall;
        DayManager = dayManager ?? new DayManager(Stall);
        Regulars = regulars;
        CustomerQueue = new CustomerQueue(
            DayManager,
            Stall);
    }

    /// <summary>Continues a saved game at the start of its saved day.</summary>
    public static GameController Resume(GameCheckpoint checkpoint)
    {
        RestoredGame restored = checkpoint.Restore();

        return new GameController(restored.Stall, restored.DayManager, restored.Regulars);
    }

    /// <summary>The end-of-day save for the day that has just closed.</summary>
    public GameCheckpoint CreateCheckpoint() =>
        GameCheckpoint.FromClosedDay(DayManager, Stall, Regulars);

    public void Update(float deltaTime)
    {
        // Customers must update before the day timer.
        CustomerQueue.Update(deltaTime);

        DayManager.Update(
            deltaTime,
            CustomerQueue.Count);
    }
}
