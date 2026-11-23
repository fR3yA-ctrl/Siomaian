using Godot;
using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// TEMPORARY setup smoke test. Proves that C# runs inside Godot and that
/// the game can call the plain C# logic library (Siomaian.Core).
/// It will be replaced by the real main scene after the design check.
/// </summary>
public partial class MainView : Node2D
{
    public override void _Ready()
    {
        string message = "C# is running in Godot " + (string)Engine.GetVersionInfo()["string"]
                       + "\n" + SetupCheck.Describe();

        GetNode<Label>("StatusLabel").Text = message;
        GD.Print("[Siomaian] " + message.Replace("\n", " | "));
    }
}
