using System;
using System.IO;

namespace Siomaian.Core;

/// <summary>
/// Reads, writes and removes a checkpoint file at a given path. Nothing here
/// throws for a file problem: callers get false and the reason.
///
/// A save is written to "path.tmp" first and only then moved over the old
/// file, so a failed or interrupted save never damages the previous
/// checkpoint.
/// </summary>
public static class CheckpointFile
{
    private static string TemporaryPath(string path) => path + ".tmp";

    /// <summary>The checkpoint at <paramref name="path"/>, if there is a usable one.</summary>
    public static bool TryRead(string path, out GameCheckpoint? checkpoint, out string error)
    {
        checkpoint = null;

        try
        {
            if (!File.Exists(path))
            {
                error = "There is no save file.";
                return false;
            }

            return GameCheckpoint.TryParse(File.ReadAllText(path), out checkpoint, out error);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = $"The save file could not be read: {e.Message}";
            return false;
        }
    }

    /// <summary>Saves the checkpoint, replacing the old file only once the new one is complete.</summary>
    public static bool Write(string path, GameCheckpoint checkpoint, out string error)
    {
        string temporary = TemporaryPath(path);

        try
        {
            string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            File.WriteAllText(temporary, checkpoint.ToJson());
            File.Move(temporary, path, overwrite: true);

            error = "";
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = $"The game could not be saved: {e.Message}";
            TryDeleteFile(temporary);
            return false;
        }
    }

    /// <summary>
    /// Removes the save (and any half-written one), so it can't be continued.
    /// True when no save file is left.
    /// </summary>
    public static bool Delete(string path, out string error)
    {
        TryDeleteFile(TemporaryPath(path));

        try
        {
            if (File.Exists(path))
                File.Delete(path);

            error = "";
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = $"The old save could not be removed: {e.Message}";
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Leaving a stray temporary file behind is harmless.
        }
    }
}
