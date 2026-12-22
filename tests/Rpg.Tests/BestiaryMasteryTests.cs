using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class BestiaryMasteryTests
{
    [Fact]
    public void KillThresholdsUnlockIntelAndCappedBonuses()
    {
        var tracker = new BestiaryMasteryTracker();
        for (int i = 0; i < 4; i++) Assert.False(tracker.RecordKill("wolf"));
        Assert.True(tracker.RecordKill("wolf"));
        Assert.Equal(BestiaryIntelLevel.WeaknessesRevealed, tracker.GetEntry("wolf").IntelLevel);
        Assert.True(tracker.GetEntry("wolf").WeaknessIntelUnlocked);
        Assert.Empty(tracker.GetModifiersAgainst("wolf"));

        for (int i = 5; i < 19; i++) Assert.False(tracker.RecordKill("wolf"));
        Assert.True(tracker.RecordKill("wolf"));
        Assert.True(tracker.GetEntry("wolf").TacticalIntelUnlocked);
        var tier2 = Assert.Single(tracker.GetModifiersAgainst("wolf"));
        Assert.Equal(ModifierType.DamageMultiplier, tier2.Type);
        Assert.Equal(ModifierMode.Increased, tier2.Mode);
        Assert.Equal(0.03f, tier2.Value);

        for (int i = 20; i < 49; i++) Assert.False(tracker.RecordKill("wolf"));
        Assert.True(tracker.RecordKill("wolf"));
        Assert.Equal(BestiaryIntelLevel.Mastered, tracker.GetEntry("wolf").IntelLevel);
        Assert.Equal(0.05f, tracker.GetModifiersAgainst("wolf")[0].Value);
        Assert.Equal(0.02f, tracker.GetModifiersAgainst("wolf")[1].Value);
    }

    [Fact]
    public void KillCountsRoundTripAndClampNegativeValues()
    {
        var tracker = new BestiaryMasteryTracker();
        tracker.RestoreKillCounts(new Dictionary<string, int> { ["wolf"] = 7, ["bear"] = -3, [" "] = 9 });
        var exported = tracker.ExportKillCounts();
        Assert.Equal(7, exported["wolf"]);
        Assert.Equal(0, exported["bear"]);
        Assert.False(exported.ContainsKey(" "));

        var restored = new BestiaryMasteryTracker();
        restored.RestoreKillCounts(exported);
        Assert.Equal(exported, restored.ExportKillCounts());
    }

    [Fact]
    public void EventBusKillEventsRecordMonsterId()
    {
        var tracker = new BestiaryMasteryTracker();
        var events = new EventBus(new GameClock());
        using (tracker.AttachToEventBus(events))
        {
            events.Publish(new CombatEvent(CombatEventKind.OnKill, Guid.Empty, Guid.Empty, RefId: "wolf"));
            Assert.Equal(1, tracker.GetEntry("wolf").KillCount);
        }
    }
}
