using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class SteamerTests
{
    [Fact]
    public void DefaultSteamer_Holds8_CooksAt8_OvercooksAt45()
    {
        Steamer steamer = new Steamer();

        Assert.Equal(8, steamer.Capacity);
        Assert.Equal(8f, steamer.CookingTime);
        Assert.Equal(45f, steamer.OvercookTime);
    }

    [Theory]
    [InlineData(0, 10f, 20f)]   // no capacity
    [InlineData(4, 0f, 20f)]    // no cooking time
    [InlineData(4, 10f, 10f)]   // overcooks the moment it cooks
    [InlineData(4, 10f, 5f)]    // overcooks before it cooks
    public void Constructor_RejectsInvalidSettings(
        int capacity, float cookingTime, float overcookTime)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Steamer(capacity, cookingTime, overcookTime));
    }

    [Fact]
    public void NewSteamer_IsEmptyAndNotRunning()
    {
        Steamer steamer = new Steamer();

        Assert.Equal(0, steamer.PieceCount);
        Assert.False(steamer.IsRunning);
    }

    [Fact]
    public void Start_LoadsPieces_AsRaw()
    {
        Steamer steamer = new Steamer();

        steamer.Start(4);

        Assert.Equal(4, steamer.PieceCount);
        Assert.True(steamer.IsRunning);
        Assert.Equal(CookingState.Raw, steamer.State);
    }

    [Fact]
    public void Start_WhileOccupied_Throws()
    {
        Steamer steamer = new Steamer();
        steamer.Start(2);

        Assert.Throws<InvalidOperationException>(() => steamer.Start(2));
        Assert.Equal(2, steamer.PieceCount);
    }

    [Fact]
    public void Start_AFullBatchOf8_Fits_AndCooksTogether()
    {
        Steamer steamer = new Steamer();

        steamer.Start(Steamer.DefaultCapacity);
        steamer.Update(8f);

        Assert.Equal(8, steamer.PieceCount);
        Assert.Equal(CookingState.Cooked, steamer.State);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Start_WithZeroOrOverCapacity_Throws(int amount)
    {
        Steamer steamer = new Steamer();

        Assert.Throws<ArgumentOutOfRangeException>(() => steamer.Start(amount));
    }

    [Theory]
    [InlineData(0f, CookingState.Raw)]
    [InlineData(7.9f, CookingState.Raw)]
    [InlineData(8f, CookingState.Cooked)]
    [InlineData(44.9f, CookingState.Cooked)]
    [InlineData(45f, CookingState.Overcooked)]
    [InlineData(90f, CookingState.Overcooked)]
    public void State_FollowsTheCookingThresholds(float seconds, CookingState expected)
    {
        Steamer steamer = new Steamer();
        steamer.Start(4);

        steamer.Update(seconds);

        Assert.Equal(expected, steamer.State);
    }

    [Fact]
    public void Update_WhenEmpty_DoesNotCountTime()
    {
        Steamer steamer = new Steamer();

        steamer.Update(30f);

        Assert.Equal(0f, steamer.ElapsedTime);
    }

    [Fact]
    public void Update_RejectsNegativeTime()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Steamer().Update(-1f));
    }

    [Fact]
    public void TryTake_WhenEmpty_Fails()
    {
        Assert.False(new Steamer().TryTake(out _));
    }

    [Fact]
    public void TryTake_GivesOnePiece_InItsCurrentState()
    {
        Steamer steamer = new Steamer();
        steamer.Start(4);
        steamer.Update(10f);

        Assert.True(steamer.TryTake(out CookingState state));
        Assert.Equal(CookingState.Cooked, state);
        Assert.Equal(3, steamer.PieceCount);
    }

    [Fact]
    public void TryTake_LastPiece_EmptiesAndResetsTheSteamer()
    {
        Steamer steamer = new Steamer();
        steamer.Start(1);
        steamer.Update(12f);

        steamer.TryTake(out _);

        Assert.False(steamer.IsRunning);
        Assert.Equal(0f, steamer.ElapsedTime);
    }

    [Fact]
    public void TryDiscardOvercooked_ThrowsAwayAnOvercookedBatch()
    {
        Steamer steamer = new Steamer();
        steamer.Start(4);
        steamer.Update(45f);

        Assert.True(steamer.TryDiscardOvercooked());
        Assert.Equal(0, steamer.PieceCount);
        Assert.False(steamer.IsRunning);
    }

    [Theory]
    [InlineData(0f)]    // raw
    [InlineData(10f)]   // cooked
    public void TryDiscardOvercooked_KeepsABatchThatIsNotOvercooked(float seconds)
    {
        Steamer steamer = new Steamer();
        steamer.Start(4);
        steamer.Update(seconds);

        Assert.False(steamer.TryDiscardOvercooked());
        Assert.Equal(4, steamer.PieceCount);
    }

    [Fact]
    public void TryDiscardOvercooked_WhenEmpty_Fails()
    {
        Assert.False(new Steamer().TryDiscardOvercooked());
    }

    [Fact]
    public void Clear_EmptiesTheSteamer()
    {
        Steamer steamer = new Steamer();
        steamer.Start(4);
        steamer.Update(5f);

        steamer.Clear();

        Assert.Equal(0, steamer.PieceCount);
        Assert.Equal(0f, steamer.ElapsedTime);
    }
}
