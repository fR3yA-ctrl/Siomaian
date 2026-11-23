using Godot;

namespace Siomaian.Views;

/// <summary>
/// TEMPORARY setup smoke test. Proves that C# compiles and runs inside Godot.
/// It will be replaced by the real main scene after the design check.
/// </summary>
public partial class MainView : Node2D
{
    public override void _Ready()
    {
        var label = GetNode<Label>("StatusLabel");
        label.Text = "C# is running in Godot " + (string)Engine.GetVersionInfo()["string"];
        GD.Print("[Siomaian] MainView ready.");
    }
}
