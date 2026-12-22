using Rpg.Core.AI;
using Xunit;

namespace Rpg.Tests;

public sealed class BossChoreographyTests
{
    [Fact]
    public void PhaseAdvancement_IsMonotonic_HealingDoesNotRevert()
    {
        var choreographer = new BossEncounterChoreographer();

        var enterP2 = choreographer.Tick(hpRatio: 0.65f, dt: 0.1f, aliveTransitionAdds: 0);
        Assert.Equal(2, choreographer.CurrentPhase);
        Assert.Equal(BossChoreographyState.Telegraphing, choreographer.State);
        Assert.Contains(enterP2, a => a.Kind == BossTransitionActionKind.EmitTelegraph && a.Phase == 2);

        // Complete P2 telegraph -> channel -> early exit -> vulnerable -> combat
        choreographer.Tick(hpRatio: 1.0f, dt: 2.0f, aliveTransitionAdds: 2);
        choreographer.Tick(hpRatio: 1.0f, dt: 0.5f, aliveTransitionAdds: 0);
        choreographer.Tick(hpRatio: 1.0f, dt: 5.0f, aliveTransitionAdds: 0);

        Assert.Equal(2, choreographer.CurrentPhase);
        Assert.Equal(BossChoreographyState.Combat, choreographer.State);

        // Dropping back to 0.65 after healing must not re-trigger phase 2.
        var secondDrop = choreographer.Tick(hpRatio: 0.65f, dt: 0.1f, aliveTransitionAdds: 0);
        Assert.Empty(secondDrop);
        Assert.Equal(BossChoreographyState.Combat, choreographer.State);
    }

    [Fact]
    public void TransitionSequence_TelegraphHazardAddsEarlyClearVulnerableCombat()
    {
        var choreographer = new BossEncounterChoreographer();

        var start = choreographer.Tick(0.60f, 0.1f, aliveTransitionAdds: 0);
        Assert.Single(start);
        Assert.Equal(BossTransitionActionKind.EmitTelegraph, start[0].Kind);
        Assert.Equal("HZ_01", start[0].RefId);

        var channel = choreographer.Tick(0.60f, 1.5f, aliveTransitionAdds: 2);
        Assert.Equal(BossChoreographyState.TransitionChannel, choreographer.State);
        Assert.Contains(channel, a => a.Kind == BossTransitionActionKind.SpawnArenaHazard && a.RefId == "HZ_01");
        Assert.Contains(channel, a => a.Kind == BossTransitionActionKind.SpawnAddWave && a.RefId == "MON001" && a.Count == 2);

        // Clearing adds ends transition early and opens vulnerable window.
        var endEarly = choreographer.Tick(0.60f, 0.5f, aliveTransitionAdds: 0);
        Assert.Equal(BossChoreographyState.Vulnerable, choreographer.State);
        Assert.True(choreographer.IsVulnerable);
        Assert.Contains(endEarly, a => a.Kind == BossTransitionActionKind.EndTransition);
        Assert.Contains(endEarly, a => a.Kind == BossTransitionActionKind.OpenVulnerableWindow && a.DurationSeconds == 4.0f);

        // Vulnerable expires back to Combat.
        choreographer.Tick(0.60f, 4.0f, aliveTransitionAdds: 0);
        Assert.Equal(BossChoreographyState.Combat, choreographer.State);
        Assert.False(choreographer.IsVulnerable);
    }

    [Fact]
    public void TransitionChannel_EndsOnTimeoutEvenWithAddsAlive()
    {
        var choreographer = new BossEncounterChoreographer();
        choreographer.Tick(0.60f, 0.1f, aliveTransitionAdds: 0);
        choreographer.Tick(0.60f, 1.5f, aliveTransitionAdds: 2);

        var timedOut = choreographer.Tick(0.60f, 8.0f, aliveTransitionAdds: 2);
        Assert.Equal(BossChoreographyState.Vulnerable, choreographer.State);
        Assert.Contains(timedOut, a => a.Kind == BossTransitionActionKind.EndTransition);
        Assert.Contains(timedOut, a => a.Kind == BossTransitionActionKind.OpenVulnerableWindow);
    }

    [Fact]
    public void EnrageTriggersOnce_AndResetOnWipeRestoresInitialState()
    {
        var choreographer = new BossEncounterChoreographer(enrageSeconds: 10.0f);

        var enrage = choreographer.Tick(0.90f, 10.0f, aliveTransitionAdds: 0);
        Assert.True(choreographer.IsEnraged);
        Assert.Equal(BossChoreographyState.Enraged, choreographer.State);
        Assert.Single(enrage);
        Assert.Equal(BossTransitionActionKind.TriggerEnrage, enrage[0].Kind);

        var afterEnrage = choreographer.Tick(0.90f, 5.0f, aliveTransitionAdds: 0);
        Assert.Empty(afterEnrage);

        choreographer.Tick(0.30f, 0.1f, aliveTransitionAdds: 0);
        choreographer.ResetOnWipe();

        Assert.Equal(1, choreographer.CurrentPhase);
        Assert.Equal(BossChoreographyState.Combat, choreographer.State);
        Assert.Equal(0f, choreographer.EncounterElapsedSeconds);
        Assert.Equal(0f, choreographer.PhaseTimerSeconds);
        Assert.False(choreographer.IsEnraged);
        Assert.False(choreographer.IsDefeated);
    }
}
