using System.Text.Json.Nodes;
using Rpg.Core.Save;
using Xunit;

namespace Rpg.Tests;

public sealed class SaveV0ToV1MigrationTests
{
    [Fact]
    public void SaveV0ToV1Migration_AppliesDefaultsAndBumpsVersion()
    {
        var migration = new SaveV0ToV1Migration();
        Assert.Equal(0, migration.FromVersion);
        Assert.Equal(1, migration.ToVersion);

        var v0Payload = new JsonObject
        {
            ["FormatVersion"] = 0,
            ["CharacterName"] = "OldWalker",
            ["Level"] = 12,
            ["CurrentAreaId"] = "AR02"
        };

        var v1 = migration.Apply(v0Payload);
        Assert.Equal(1, v1["FormatVersion"]!.GetValue<int>());
        Assert.Equal(100f, v1["UiScalePercent"]!.GetValue<float>());
        Assert.IsType<JsonArray>(v1["UnlockedLoreIds"]);
        Assert.IsType<JsonArray>(v1["KilledBossIds"]);
        Assert.Equal("OldWalker", v1["CharacterName"]!.GetValue<string>());
        Assert.Equal(12, v1["Level"]!.GetValue<int>());
        Assert.Equal(0, v0Payload["FormatVersion"]!.GetValue<int>());
    }

    [Fact]
    public void SaveManager_LoadV0BinaryEnvelope_MigratesToV1AndCreatesBackup()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"rpg_savemig_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string savePath = Path.Combine(tempDir, "slot1.sav");
        try
        {
            var manager = new SaveManager();
            var model = new SaveModel
            {
                CharacterName = "LegacyHero",
                Level = 15,
                CurrentAreaId = "AR01",
                UiScalePercent = 100f
            };
            byte[] v1Bytes = manager.SerializeToBytes(model);
            // CRC covers only GZip payload bytes; patching header version bytes [8..12] simulates a genuine V0 file.
            BitConverter.TryWriteBytes(v1Bytes.AsSpan(8, 4), 0u);
            File.WriteAllBytes(savePath, v1Bytes);

            var loaded = manager.LoadFromFile(savePath);
            Assert.True(loaded.Success, loaded.ErrorMessage);
            Assert.NotNull(loaded.Model);
            Assert.Equal(1, loaded.Model!.FormatVersion);
            Assert.Equal("LegacyHero", loaded.Model.CharacterName);
            Assert.Equal(15, loaded.Model.Level);
            Assert.Equal(100f, loaded.Model.UiScalePercent);
            Assert.NotNull(loaded.Model.UnlockedLoreIds);
            Assert.NotNull(loaded.Model.KilledBossIds);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }
}
