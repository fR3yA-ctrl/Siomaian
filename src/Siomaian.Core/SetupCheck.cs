namespace Siomaian.Core;

/// <summary>
/// TEMPORARY setup check. Proves that the game (view layer) and the test
/// project can both call code in Siomaian.Core. Delete it once the first real
/// game-logic class exists (after the design check).
/// </summary>
public static class SetupCheck
{
    public static string Describe() =>
        $"Siomaian.Core is linked (.NET {Environment.Version})";
}
