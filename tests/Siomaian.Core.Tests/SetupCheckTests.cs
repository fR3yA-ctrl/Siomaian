using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>
/// TEMPORARY. Proves the test project can see Siomaian.Core.
/// Delete together with SetupCheck.
/// </summary>
public class SetupCheckTests
{
    [Fact]
    public void Describe_ReportsThatCoreIsLinked()
    {
        string text = SetupCheck.Describe();

        Assert.StartsWith("Siomaian.Core is linked", text);
    }
}
