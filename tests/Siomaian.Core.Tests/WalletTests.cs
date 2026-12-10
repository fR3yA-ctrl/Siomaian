using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class WalletTests
{
    [Fact]
    public void NewWallet_StartsWith500ByDefault()
    {
        Assert.Equal(500m, new Wallet().Balance);
    }

    [Fact]
    public void NewWallet_CanStartAtZero()
    {
        Assert.Equal(0m, new Wallet(0m).Balance);
    }

    [Fact]
    public void NewWallet_RejectsNegativeStartingMoney()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-1m));
    }

    [Fact]
    public void Deposit_AddsToTheBalance()
    {
        Wallet wallet = new Wallet(100m);

        wallet.Deposit(25.50m);

        Assert.Equal(125.50m, wallet.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Deposit_RejectsZeroOrNegative(int amount)
    {
        Wallet wallet = new Wallet(100m);

        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Deposit(amount));
        Assert.Equal(100m, wallet.Balance);
    }

    [Fact]
    public void TrySpend_ExactBalance_Succeeds_AndLeavesZero()
    {
        Wallet wallet = new Wallet(1000m);

        Assert.True(wallet.TrySpend(1000m));
        Assert.Equal(0m, wallet.Balance);
    }

    [Fact]
    public void TrySpend_MoreThanBalance_Fails_AndTakesNothing()
    {
        Wallet wallet = new Wallet(999.99m);

        Assert.False(wallet.TrySpend(1000m));
        Assert.Equal(999.99m, wallet.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void TrySpend_ZeroOrNegative_Fails_AndTakesNothing(int amount)
    {
        Wallet wallet = new Wallet(100m);

        Assert.False(wallet.TrySpend(amount));
        Assert.Equal(100m, wallet.Balance);
    }
}
