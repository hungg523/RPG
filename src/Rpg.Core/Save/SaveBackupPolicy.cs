namespace Rpg.Core.Save;

public static class SaveBackupPolicy
{
    public static string? CreatePreMigrationBackup(string saveFilePath, int formatVersion, long tickCount, int maxBackups = 5)
    {
        if (!File.Exists(saveFilePath)) return null;

        string backupPath = $"{saveFilePath}.v{formatVersion}.t{Math.Max(0, tickCount)}.pre-mig.bak";
        File.Copy(saveFilePath, backupPath, overwrite: true);

        string directory = Path.GetDirectoryName(saveFilePath) ?? Directory.GetCurrentDirectory();
        string pattern = $"{Path.GetFileName(saveFilePath)}.v*.t*.pre-mig.bak";
        string[] backups = Directory.GetFiles(directory, pattern)
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();
        int keep = Math.Max(1, maxBackups);
        foreach (string oldBackup in backups.Take(Math.Max(0, backups.Length - keep))) File.Delete(oldBackup);
        return backupPath;
    }
}
