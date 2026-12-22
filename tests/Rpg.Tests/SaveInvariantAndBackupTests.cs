using Xunit;
using Rpg.Core.Save;

namespace Rpg.Tests;

public sealed class SaveInvariantAndBackupTests
{
    [Fact]
    public void ValidModelHasNoIssues()
    {
        var report = SaveInvariantRunner.Run(new SaveModel());

        Assert.False(report.HasHardErrors);
        Assert.Empty(report.Issues);
    }

    [Theory]
    [InlineData("format")]
    [InlineData("name")]
    [InlineData("tick")]
    [InlineData("level")]
    [InlineData("clock")]
    public void StructuralViolationsAreHardErrors(string violation)
    {
        var model = new SaveModel();
        switch (violation)
        {
            case "format": model.FormatVersion = 999; break;
            case "name": model.CharacterName = " "; break;
            case "tick": model.TickCount = -1; break;
            case "level": model.Level = 0; break;
            case "clock": model.GameClockSeconds = -1; break;
        }

        Assert.True(SaveInvariantRunner.Run(model).HasHardErrors);
    }

    [Fact]
    public void SoftViolationsWarnAndAutoRepair()
    {
        var model = new SaveModel
        {
            CurrentAreaId = "UNKNOWN",
            HighestEndgameTierUnlocked = 9,
            KilledBossIds = ["boss-a", "boss-a"]
        };
        model.ComponentCounts["component-a"] = -2;
        var expectedCodes = new[]
        {
            "component_count_negative", "unknown_current_area", "duplicate_killed_boss", "endgame_tier_out_of_range"
        };

        var report = SaveInvariantRunner.Run(model, new HashSet<string> { "AR01" });
        Assert.False(report.HasHardErrors);
        Assert.Equal(expectedCodes.OrderBy(code => code), report.Issues.Select(issue => issue.Code).OrderBy(code => code));

        var repaired = SaveInvariantRunner.Run(model, new HashSet<string> { "AR01" }, autoRepair: true);
        Assert.False(repaired.HasHardErrors);
        Assert.Equal(0, model.ComponentCounts["component-a"]);
        Assert.Single(model.KilledBossIds);
        Assert.Equal(4, model.HighestEndgameTierUnlocked);
    }

    [Fact]
    public void PreMigrationBackupIsDeterministicAndPruned()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"rpg-save-backup-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            string savePath = Path.Combine(directory, "slot1.save");
            Assert.Null(SaveBackupPolicy.CreatePreMigrationBackup(savePath, 1, 5));
            File.WriteAllText(savePath, "save-data");

            string first = SaveBackupPolicy.CreatePreMigrationBackup(savePath, 1, 5)!;
            Assert.Equal(savePath + ".v1.t5.pre-mig.bak", first);
            Assert.Equal("save-data", File.ReadAllText(first));

            for (int tick = 1; tick <= 7; tick++) SaveBackupPolicy.CreatePreMigrationBackup(savePath, 1, tick);
            string[] backups = Directory.GetFiles(directory, "slot1.save.v*.t*.pre-mig.bak");
            Assert.Equal(5, backups.Length);
            Assert.DoesNotContain(savePath + ".v1.t1.pre-mig.bak", backups);
            Assert.DoesNotContain(savePath + ".v1.t2.pre-mig.bak", backups);
            Assert.Contains(savePath + ".v1.t7.pre-mig.bak", backups);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
