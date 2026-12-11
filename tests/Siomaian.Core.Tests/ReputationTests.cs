using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class ReputationTests
{
    [Fact]
    public void NewReputation_Is100()
    {
        Reputation reputation = new Reputation();

        Assert.Equal(100, reputation.Value);
        Assert.False(reputation.IsDepleted);
    }

    [Theory]
    [InlineData(150, 100)]
    [InlineData(-5, 0)]
    [InlineData(40, 40)]
    public void StartingValue_IsKeptBetween0And100(int start, int expected)
    {
        Assert.Equal(expected, new Reputation(start).Value);
    }

    [Fact]
    public void Change_NeverGoesAbove100()
    {
        Reputation reputation = new Reputation(95);

        reputation.Change(+20);

        Assert.Equal(100, reputation.Value);
    }

    [Fact]
    public void Change_ToZero_IsDepleted()
    {
        Reputation reputation = new Reputation(10);

        reputation.Change(-25);

        Assert.Equal(0, reputation.Value);
        Assert.True(reputation.IsDepleted);
    }

    [Fact]
    public void ProtectedMode_StopsAt1_AndIsNotDepleted()
    {
        Reputation reputation = new Reputation(10);

        reputation.Change(-25, protectedMode: true);

        Assert.Equal(1, reputation.Value);
        Assert.False(reputation.IsDepleted);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void HugeLoss_DoesNotOverflow(bool protectedMode, int expected)
    {
        Reputation reputation = new Reputation(50);

        reputation.Change(int.MinValue, protectedMode);

        Assert.Equal(expected, reputation.Value);
    }

    [Fact]
    public void HugeGain_DoesNotOverflow()
    {
        Reputation reputation = new Reputation(50);

        reputation.Change(int.MaxValue);

        Assert.Equal(100, reputation.Value);
    }
}
