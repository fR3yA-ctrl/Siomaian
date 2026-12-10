using Godot;

using Siomaian.Core;

namespace Siomaian.Controllers;

/// <summary>
/// The one save file in Godot's user data folder
/// (user://siomaian_save.json). The core decides what goes in it
/// (<see cref="GameCheckpoint"/>) and how it is written safely
/// (<see cref="CheckpointFile"/>); this only supplies the path and reports
/// problems in Godot's output.
/// </summary>
public static class SaveStore
{
    private const string SavePath = "user://siomaian_save.json";

    private static string FullPath => ProjectSettings.GlobalizePath(SavePath);

    /// <summary>
    /// The saved checkpoint, or null when there is none or it can't be used
    /// (unreadable, corrupted or from another version). Never throws.
    /// </summary>
    public static GameCheckpoint? Load()
    {
        if (CheckpointFile.TryRead(FullPath, out GameCheckpoint? checkpoint, out string error))
            return checkpoint;

        // A missing file is normal (no game saved yet); anything else is worth a note.
        if (Godot.FileAccess.FileExists(SavePath))
            GD.PushWarning($"[Save] Ignoring the save file: {error}");

        return null;
    }

    /// <summary>A checkpoint that Continue can resume, or null.</summary>
    public static GameCheckpoint? LoadResumable()
    {
        GameCheckpoint? checkpoint = Load();
        return checkpoint is { CanResume: true } ? checkpoint : null;
    }

    /// <summary>
    /// Writes the checkpoint. A failed save keeps the previous one.
    /// Returns false if it couldn't be written.
    /// </summary>
    public static bool Save(GameCheckpoint checkpoint)
    {
        if (CheckpointFile.Write(FullPath, checkpoint, out string error))
            return true;

        GD.PushWarning($"[Save] {error}");
        return false;
    }

    /// <summary>Removes the save, so it can no longer be continued. False if it couldn't be.</summary>
    public static bool Delete()
    {
        if (CheckpointFile.Delete(FullPath, out string error))
            return true;

        GD.PushWarning($"[Save] {error}");
        return false;
    }
}
