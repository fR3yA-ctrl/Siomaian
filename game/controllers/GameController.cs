using Siomaian.Core;

namespace Siomaian.Controllers;

public class GameController
{
    public Stall Stall { get; }

    public DayManager DayManager { get; }

    public CustomerQueue CustomerQueue { get; }

    public GameController()
    {
        Stall = Stall.CreateNewGame();

        DayManager = new DayManager(Stall);

        CustomerQueue = new CustomerQueue(
            DayManager,
            Stall);
    }

    public void Update(float deltaTime)
    {
        // Customers must update before the day timer.
        CustomerQueue.Update(deltaTime);

        DayManager.Update(
            deltaTime,
            CustomerQueue.Count);
    }
}