using Siomaian.Core;

namespace Siomaian.Core.Tests;

/// <summary>Writing, reading and removing the save file on disk.</summary>
public sealed class CheckpointFileTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "siomaian-tests-" + Guid.NewGuid().ToString("N"));

    private string SavePath => Path.Combine(_folder, "save.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>A real checkpoint: Monday played, closed with <paramref name="extraMoney"/> earned.</summary>
    private static GameCheckpoint MondayCheckpoint(decimal extraMoney = 0m)
    {
        Stall stall = Stall.CreateNewGame();
        DayManager day = new DayManager(stall, TestStalls.ServiceDuration);
        TestStalls.FinishPrepWithStockOnHand(stall);
        Assert.True(day.OpenStall());
        if (extraMoney > 0)
            stall.Wallet.Deposit(extraMoney);
        TestStalls.RunOutTheClock(day);
        return GameCheckpoint.FromClosedDay(day, stall, RegularRoster.CreateDefault());
    }

    [Fact]
    public void AWrittenSave_ReadsBackTheSame_AndLeavesNoTemporaryFile()
    {
        GameCheckpoint checkpoint = MondayCheckpoint();

        Assert.True(CheckpointFile.Write(SavePath, checkpoint, out string error), error);

        Assert.True(CheckpointFile.TryRead(SavePath, out GameCheckpoint? read, out _));
        Assert.Equal(checkpoint.ToJson(), read!.ToJson());
        Assert.False(File.Exists(SavePath + ".tmp"));
    }

    [Fact]
    public void ANewSave_ReplacesTheOldOne()
    {
        CheckpointFile.Write(SavePath, MondayCheckpoint(), out _);

        Assert.True(CheckpointFile.Write(SavePath, MondayCheckpoint(extraMoney: 100m), out _));

        CheckpointFile.TryRead(SavePath, out GameCheckpoint? read, out _);
        Assert.Equal(600m, read!.Wallet);
    }

    [Fact]
    public void AFailedSave_KeepsThePreviousCheckpoint()
    {
        CheckpointFile.Write(SavePath, MondayCheckpoint(), out _);
        // Block the temporary file: a folder already has its name.
        Directory.CreateDirectory(SavePath + ".tmp");

        Assert.False(CheckpointFile.Write(SavePath, MondayCheckpoint(extraMoney: 100m), out string error));

        Assert.NotEmpty(error);
        Assert.True(CheckpointFile.TryRead(SavePath, out GameCheckpoint? read, out _));
        Assert.Equal(500m, read!.Wallet);
    }

    [Fact]
    public void NoFile_MeansNoSave()
    {
        Assert.False(CheckpointFile.TryRead(SavePath, out GameCheckpoint? read, out string error));
        Assert.Null(read);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void ACorruptedFile_MeansNoSave()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SavePath, "{ \"version\": 1, \"day\": 3, \"wal");

        Assert.False(CheckpointFile.TryRead(SavePath, out GameCheckpoint? read, out _));
        Assert.Null(read);
    }

    [Fact]
    public void Deleting_RemovesTheSave_SoItCannotBeContinued()
    {
        CheckpointFile.Write(SavePath, MondayCheckpoint(), out _);
        File.WriteAllText(SavePath + ".tmp", "half a save");

        Assert.True(CheckpointFile.Delete(SavePath, out _));

        Assert.False(File.Exists(SavePath));
        Assert.False(File.Exists(SavePath + ".tmp"));
        Assert.False(CheckpointFile.TryRead(SavePath, out _, out _));
    }

    [Fact]
    public void Deleting_WhenThereIsNoSave_IsFine()
    {
        Assert.True(CheckpointFile.Delete(SavePath, out string error));
        Assert.Empty(error);
    }
}
