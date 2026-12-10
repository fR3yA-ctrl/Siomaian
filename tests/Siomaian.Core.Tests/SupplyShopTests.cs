using Siomaian.Core;

namespace Siomaian.Core.Tests;

public class SupplyShopTests
{
    private static Stall NewGame() => Stall.CreateNewGame();

    // ---------- Catalog ----------

    [Theory]
    [InlineData(SupplyType.RawSiomai, "RawSiomai", 20, 100)]
    [InlineData(SupplyType.Calamansi, "Calamansi", 10, 20)]
    [InlineData(SupplyType.SoySauce, "SoySauce", 20, 20)]
    public void Catalog_HasTheBundleSizesAndPrices(
        SupplyType type, string key, int quantity, int price)
    {
        SupplyItem item = TestStalls.Create().SupplyShop.GetSupply(type);

        Assert.Equal(type, item.Type);
        Assert.Equal(key, item.InventoryKey);
        Assert.Equal(quantity, item.BundleQuantity);
        Assert.Equal((decimal)price, item.BundlePrice);
        Assert.Equal((decimal)price / quantity, item.UnitPrice);
    }

    [Fact]
    public void Catalog_ListsExactlyTheThreeSupplies()
    {
        var types = TestStalls.Create().SupplyShop.Catalog.Select(item => item.Type);

        Assert.Equal(
            new[] { SupplyType.RawSiomai, SupplyType.Calamansi, SupplyType.SoySauce },
            types.Order());
    }

    [Fact]
    public void GetSupply_UnknownType_ThrowsArgumentOutOfRange()
    {
        SupplyShop shop = TestStalls.Create().SupplyShop;

        Assert.Throws<ArgumentOutOfRangeException>(() => shop.GetSupply((SupplyType)99));
    }

    [Fact]
    public void GetTotalCost_UnknownType_ThrowsArgumentOutOfRange()
    {
        SupplyShop shop = TestStalls.Create().SupplyShop;

        Assert.Throws<ArgumentOutOfRangeException>(() => shop.GetTotalCost((SupplyType)99));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    public void SupplyItem_RejectsZeroOrNegativeBundles(int quantity, int price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SupplyItem(SupplyType.RawSiomai, "x", "RawSiomai", quantity, price));
    }

    [Fact]
    public void Catalog_KeysMatchWhatPrepUses()
    {
        // Buying must give stock the prep tasks can actually use.
        Stall stall = TestStalls.Create(startingMoney: 1000m);
        foreach (SupplyType type in Enum.GetValues<SupplyType>())
            Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(type));

        TestStalls.FinishPrepWithStockOnHand(stall);

        Assert.True(stall.IsPrepComplete());
        Assert.Equal(12, stall.Inventory.GetQuantity("RawSiomai"));   // a full batch of 8 steamed
        Assert.Equal(6, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(10, stall.Inventory.GetQuantity("SoySauce"));
    }

    // ---------- Buying ----------

    [Theory]
    [InlineData(SupplyType.RawSiomai, "RawSiomai", 20, 400)]
    [InlineData(SupplyType.Calamansi, "Calamansi", 10, 480)]
    [InlineData(SupplyType.SoySauce, "SoySauce", 20, 480)]
    public void Purchase_TakesTheMoney_AndStockArrivesAtOnce(
        SupplyType type, string key, int quantity, int balanceAfter)
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(type));

        Assert.Equal((decimal)balanceAfter, stall.Wallet.Balance);
        Assert.Equal(quantity, stall.Inventory.GetQuantity(key));
    }

    [Fact]
    public void Purchase_SeveralBundles_AtOnce()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        Assert.Equal(PurchaseResult.Success,
            stall.SupplyShop.Purchase(SupplyType.RawSiomai, bundleCount: 3));

        Assert.Equal(60, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(200m, stall.Wallet.Balance);
    }

    [Fact]
    public void Purchase_AddsToStockAlreadyThere()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        stall.Inventory.AddStock("Calamansi", 3);

        stall.SupplyShop.Purchase(SupplyType.Calamansi);

        Assert.Equal(13, stall.Inventory.GetQuantity("Calamansi"));
    }

    [Fact]
    public void Purchase_TakesTheMoneyOnce_PerCall()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        stall.SupplyShop.Purchase(SupplyType.SoySauce);
        stall.SupplyShop.Purchase(SupplyType.SoySauce);

        Assert.Equal(460m, stall.Wallet.Balance);
        Assert.Equal(40, stall.Inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void Purchase_WithExactlyEnoughMoney_LeavesZero()
    {
        Stall stall = TestStalls.Create(startingMoney: 100m);

        Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.Equal(0m, stall.Wallet.Balance);
    }

    [Fact]
    public void Purchase_OneCentavoShort_FailsAndChangesNothing()
    {
        Stall stall = TestStalls.Create(startingMoney: 99.99m);

        Assert.Equal(PurchaseResult.InsufficientFunds,
            stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.Equal(99.99m, stall.Wallet.Balance);
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void Purchase_MoreBundlesThanAffordable_BuysNoneOfThem()
    {
        // ₱500 covers 5 bundles of siomai, not 6. No partial purchase.
        Stall stall = TestStalls.Create(startingMoney: 500m);

        Assert.Equal(PurchaseResult.InsufficientFunds,
            stall.SupplyShop.Purchase(SupplyType.RawSiomai, bundleCount: 6));

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Purchase_ZeroOrNegativeBundles_IsRefused(int bundles)
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        Assert.Equal(PurchaseResult.InvalidQuantity,
            stall.SupplyShop.Purchase(SupplyType.Calamansi, bundles));

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(0, stall.Inventory.GetQuantity("Calamansi"));
    }

    [Fact]
    public void Purchase_UnknownSupply_IsRefused()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        Assert.Equal(PurchaseResult.InvalidSupply,
            stall.SupplyShop.Purchase((SupplyType)99));

        Assert.Equal(500m, stall.Wallet.Balance);
    }

    // ---------- Overflow ----------

    [Fact]
    public void Purchase_ThatWouldOverflowStock_IsRefused_AndChangesNothing()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        stall.Inventory.AddStock("RawSiomai", int.MaxValue - 19);   // room for 19

        Assert.Equal(PurchaseResult.StockLimitExceeded,
            stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(int.MaxValue - 19, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void Purchase_UpToExactlyTheStockLimit_Succeeds()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        stall.Inventory.AddStock("RawSiomai", int.MaxValue - 20);   // room for 20

        Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.Equal(int.MaxValue, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void Purchase_HugeBundleCount_IsRefused_WithoutOverflowing()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);

        PurchaseResult result = stall.SupplyShop.Purchase(SupplyType.RawSiomai, int.MaxValue);

        Assert.NotEqual(PurchaseResult.Success, result);
        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void GetTotalCost_IsBundlePriceTimesCount_EvenForHugeCounts()
    {
        SupplyShop shop = TestStalls.Create().SupplyShop;

        Assert.Equal(40m, shop.GetTotalCost(SupplyType.SoySauce, 2));
        Assert.Equal(100m * int.MaxValue, shop.GetTotalCost(SupplyType.RawSiomai, int.MaxValue));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void GetTotalCost_RejectsZeroOrNegativeBundles(int bundles)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TestStalls.Create().SupplyShop.GetTotalCost(SupplyType.SoySauce, bundles));
    }

    [Fact]
    public void Inventory_AddStock_ThatWouldOverflow_Throws_AndKeepsTheOldAmount()
    {
        Inventory inventory = new Inventory();
        inventory.AddStock("RawSiomai", int.MaxValue);

        Assert.Throws<OverflowException>(() => inventory.AddStock("RawSiomai", 1));

        Assert.Equal(int.MaxValue, inventory.GetQuantity("RawSiomai"));
    }

    // ---------- Only during Prep ----------

    [Fact]
    public void Shop_IsOpenInPrep_ClosedInOpenAndClose_OpenAgainNextPrep()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        Assert.True(stall.SupplyShop.IsOpen);

        TestStalls.FinishPrep(stall);
        day.OpenStall();
        Assert.False(stall.SupplyShop.IsOpen);

        TestStalls.RunOutTheClock(day);
        Assert.False(stall.SupplyShop.IsOpen);

        day.NextDay();
        Assert.True(stall.SupplyShop.IsOpen);
    }

    [Fact]
    public void Purchase_WhileOpen_IsRefused_AndChangesNothing()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        TestStalls.OpenDay(stall);

        Assert.Equal(PurchaseResult.ShopClosed, stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void Purchase_AfterClose_IsRefused()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = TestStalls.OpenDay(stall);
        TestStalls.RunOutTheClock(day);

        Assert.Equal(PurchaseResult.ShopClosed, stall.SupplyShop.Purchase(SupplyType.SoySauce));
        Assert.Equal(500m, stall.Wallet.Balance);
    }

    [Fact]
    public void ShopClosed_IsReportedBeforeOtherProblems()
    {
        Stall stall = TestStalls.Create(startingMoney: 0m);
        TestStalls.OpenDay(stall);

        Assert.Equal(PurchaseResult.ShopClosed,
            stall.SupplyShop.Purchase(SupplyType.RawSiomai, bundleCount: -1));
    }

    // ---------- Regression: buying after a partial batch ----------

    [Fact]
    public void BuyingSiomaiAfterAPartialCookedBatch_KeepsPrepFinished()
    {
        // 3 raw siomai only: steam them, then buy a bundle during the same
        // Prep. Prep used to become unfinished, forcing the player to wait
        // for the batch to overcook and throw it away.
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        stall.Inventory.AddStock("RawSiomai", 3);
        stall.Inventory.AddStock("Calamansi", 4);
        stall.Inventory.AddStock("SoySauce", 10);
        TestStalls.FinishPrepWithStockOnHand(stall);
        Assert.Equal(3, stall.Steamer.PieceCount);
        Assert.True(stall.IsPrepComplete());

        Assert.Equal(PurchaseResult.Success, stall.SupplyShop.Purchase(SupplyType.RawSiomai));

        Assert.True(stall.SteamTask.IsComplete());
        Assert.True(day.OpenStall());
        Assert.Equal(3, stall.Steamer.PieceCount);                     // nothing thrown away
        Assert.Equal(20, stall.Inventory.GetQuantity("RawSiomai"));    // bundle kept for later
    }

    // ---------- Carry-over ----------

    [Fact]
    public void UnusedRawSupplies_CarryOverToTheNextDay()
    {
        Stall stall = TestStalls.Create(startingMoney: 500m);
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        stall.SupplyShop.Purchase(SupplyType.RawSiomai);   // 20
        stall.SupplyShop.Purchase(SupplyType.Calamansi);   // 10
        stall.SupplyShop.Purchase(SupplyType.SoySauce);    // 20
        TestStalls.FinishPrepWithStockOnHand(stall);       // uses 8, 4, 10
        day.OpenStall();
        TestStalls.RunOutTheClock(day);

        day.NextDay();

        Assert.Equal(12, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(6, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(10, stall.Inventory.GetQuantity("SoySauce"));
        Assert.Equal(360m, stall.Wallet.Balance);   // ₱140 spent once; nothing refunded or charged again
    }

    // ---------- Starting a game ----------

    [Fact]
    public void NewGame_Starts_With500_AndTheFreeSupplies()
    {
        Stall stall = NewGame();

        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(40, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(10, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(20, stall.Inventory.GetQuantity("SoySauce"));
    }

    [Fact]
    public void NewGame_HasNothingPreppedYet_AndTheShopIsOpen()
    {
        Stall stall = NewGame();

        Assert.True(stall.Calamansi.IsEmpty);
        Assert.True(stall.SoySauce.IsEmpty);
        Assert.False(stall.Steamer.IsRunning);
        Assert.False(stall.IsPrepComplete());
        Assert.True(stall.SupplyShop.IsOpen);
    }

    [Fact]
    public void NewGame_CanPrepAndOpenTheFirstDay_WithTheFreeSupplies()
    {
        Stall stall = NewGame();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);

        TestStalls.FinishPrepWithStockOnHand(stall);

        Assert.True(day.OpenStall());
        Assert.Equal(500m, stall.Wallet.Balance);
        Assert.Equal(Steamer.DefaultCapacity, stall.Steamer.PieceCount);   // a full first batch
        Assert.Equal(32, stall.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void NewGames_DoNotShareState()
    {
        Stall first = NewGame();
        Stall second = NewGame();

        first.SupplyShop.Purchase(SupplyType.RawSiomai);

        Assert.Equal(500m, second.Wallet.Balance);
        Assert.Equal(40, second.Inventory.GetQuantity("RawSiomai"));
    }

    [Fact]
    public void StallConstructor_GivesNoFreeSupplies()
    {
        Stall stall = new Stall(new Inventory(), new Wallet());

        Assert.Equal(0, stall.Inventory.GetQuantity("RawSiomai"));
        Assert.Equal(0, stall.Inventory.GetQuantity("Calamansi"));
        Assert.Equal(0, stall.Inventory.GetQuantity("SoySauce"));
    }
}
