using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class NpcCanonTests
{
    private static readonly string[] AllowedVoices = ["V0", "V1", "V2", "V3", "V4", "V5"];
    private static readonly string[] BannedTerms = ["Wraeclast", "Exile", "Oriath", "Malakor", "Cairn", "Monolith", "Map Device", "Flame Elementium"];

    [Fact]
    public void DefaultNpcs_HaveUniqueIdsValidVoicesAndNoTrademarks()
    {
        var npcs = NpcCatalog.DefaultNpcs;
        Assert.Equal(10, npcs.Count);
        Assert.Equal(npcs.Count, npcs.Select(n => n.Id).Distinct(StringComparer.Ordinal).Count());

        foreach (var npc in npcs)
        {
            Assert.StartsWith("AR", npc.AreaId);
            Assert.NotEmpty(npc.Lines);
            foreach (var line in npc.Lines)
            {
                Assert.Contains(line.VoiceCode, AllowedVoices);
                foreach (string banned in BannedTerms)
                {
                    Assert.DoesNotContain(banned, line.Text, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Fact]
    public void NewTowns_HaveTwoCivicNpcsEach()
    {
        Assert.Equal(2, NpcCatalog.GetByArea("AR15").Count);
        Assert.Equal(2, NpcCatalog.GetByArea("AR16").Count);
    }

    [Fact]
    public void HearthfallHub_HasAllFourCivicNpcs_AndIlvaraEndsMidSentence()
    {
        var hub = NpcCatalog.GetByArea("AR04");
        Assert.Equal(4, hub.Count);
        Assert.Contains(hub, n => n.Id == "NPC_ODVAR");
        Assert.Contains(hub, n => n.Id == "NPC_ROOK");
        Assert.Contains(hub, n => n.Id == "NPC_ASSAYER");
        Assert.Contains(hub, n => n.Id == "NPC_SMITH");

        var ilvara = NpcCatalog.GetByArea("AR02").Single(n => n.Id == "NPC_ILVARA_LECTERN");
        Assert.EndsWith("—", ilvara.Lines[^1].Text);
    }
}
