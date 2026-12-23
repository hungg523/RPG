using System.Numerics;
using Rpg.Application.Runtime;
using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Items;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class GhostMonsterRegressionTests
{
    [Fact]
    public void MirroredFieldSession_SpawnsZeroLocalMonstersAndHazards_AndDealsNoGhostDamage()
    {
        var session = new GameSessionController(seed: 20261223UL)
        {
            IsRealTimeMode = true,
            ActiveFieldZoneId = Guid.NewGuid()
        };

        // Fresh field entry
        session.EnterArea("AR02", tier: 1);
        Assert.True(session.IsMirroredFieldSession);
        Assert.Empty(session.ActiveMonsters);
        Assert.Empty(session.HazardSystem.Zones);

        float startHp = session.Player.Health;
        double startLastDmg = session.Player.LastDamageTakenAt;
        session.StepSimulationTicks(180);

        Assert.Equal(startLastDmg, session.Player.LastDamageTakenAt);
        Assert.True(session.Player.Health >= startHp);
        Assert.Empty(session.ActiveMonsters);
        Assert.Empty(session.FloatingNumbers);
        Assert.Empty(session.VisualPings);

        // Re-entry simulates town-portal return / waypoint revisit
        session.EnterArea("AR02", tier: 1);
        Assert.Empty(session.ActiveMonsters);
        Assert.Empty(session.HazardSystem.Zones);

        float hpAfterReentry = session.Player.Health;
        session.StepSimulationTicks(180);
        Assert.Equal(startLastDmg, session.Player.LastDamageTakenAt);
        Assert.True(session.Player.Health >= hpAfterReentry);
        Assert.Empty(session.FloatingNumbers);
        Assert.Empty(session.VisualPings);
    }

    [Fact]
    public async Task SharedFieldZoneActor_NeverFreezesWhenHit_AndDeliversRealDamageToOccupant()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var occupantId = Guid.NewGuid();
        var damagedEvents = new List<GameSessionController.ExternalPlayerDamageEvent>();

        await using var zone = new SharedFieldZoneActor(
            FieldZoneRegistry.BuildOwnerKey(null, occupantId),
            partyId: null,
            ownerCharacterId: occupantId,
            channelId: "ch-01",
            areaId: "AR02",
            tier: 1,
            areaSeed: 551234UL,
            catalog: catalog);

        zone.OnOccupantDamaged = (cid, evt) =>
        {
            if (cid == occupantId) damagedEvents.Add(evt);
        };
        zone.StartLoop();

        var playerSession = new GameSessionController(seed: 99001UL, catalog: catalog)
        {
            IsRealTimeMode = true,
            ActiveFieldZoneId = zone.ZoneId
        };
        playerSession.EnterArea("AR02", 1);
        playerSession.ClearRespawnGrace();

        zone.JoinOccupant(occupantId, playerSession.Player.Position);
        zone.UpdateOccupantState(occupantId, playerSession.Player.Position, isAlive: true, isImmuneToDamage: false);

        // Place a high-damage monster directly in melee range so a dummy Lv.1 proxy player would die fast.
        await zone.ExecuteAsync(s =>
        {
            s.ActiveMonsters.Clear();
            var tmpl = s.Catalog.Monsters["MON001"];
            var mob = MonsterEntity.CreateScaled(tmpl, 10, playerSession.Player.Position + new Vector2(1.0f, 0f), 42);
            mob.State = MonsterAiState.Chase;
            mob.RegisterThreat(s.Player.Id, 50f, s.Clock.ElapsedSeconds);
            s.ActiveMonsters.Add(mob);
            return true;
        });

        // Drive 300 ticks deterministically inside the zone while keeping the proxy target healthy.
        await zone.ExecuteAsync(s =>
        {
            for (int i = 0; i < 300; i++)
            {
                s.Player.Position = playerSession.Player.Position;
                s.Player.IsImmuneToDamage = false;
                s.Player.Health = s.Player.MaxHealth;
                s.Player.EnergyShield = s.Player.MaxEnergyShield;
                s.StepSimulationTicks(1);
            }
            Assert.True(s.Player.IsAlive);
            return true;
        });

        Assert.NotEmpty(damagedEvents);
        Assert.Contains(damagedEvents, e => e.IsAttack && e.RawDamage > 0f);

        // Immune occupant (respawn grace) takes 0 damage.
        float fullHp = playerSession.Player.Health;
        playerSession.GrantRespawnGrace(20f);
        playerSession.ApplyExternalDamage(damagedEvents[0]);
        Assert.Equal(fullHp, playerSession.Player.Health);

        // Non-immune occupant takes real mitigated damage and receives floating text.
        playerSession.ClearRespawnGrace();
        foreach (var evt in damagedEvents.Take(5))
        {
            playerSession.ApplyExternalDamage(evt);
        }
        Assert.True(playerSession.Player.Health < fullHp);
        Assert.NotEmpty(playerSession.FloatingNumbers);
    }

    [Fact]
    public async Task SharedFieldZoneActor_ExecutesRealSkillAndDot_EmitsVisibleVfx_AndFiresZoneRewards()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var charId = Guid.NewGuid();
        var rewards = new List<GameSessionController.ExternalKillRewardEvent>();

        await using var zone = new SharedFieldZoneActor(
            FieldZoneRegistry.BuildOwnerKey(null, charId),
            partyId: null,
            ownerCharacterId: charId,
            channelId: "ch-01",
            areaId: "AR02",
            tier: 1,
            areaSeed: 778899UL,
            catalog: catalog);

        zone.OnZoneReward = (_, reward) => rewards.Add(reward);
        zone.StartLoop();

        var playerSession = new GameSessionController(seed: 12345UL, catalog: catalog)
        {
            IsRealTimeMode = true,
            ActiveFieldZoneId = zone.ZoneId
        };
        playerSession.EnterArea("AR02", 1);
        playerSession.SkillBar[1] = ("SKL001", ["SUP001", "SUP002"]);

        // Place a single visible monster right beside the player in the zone.
        var (monsterId, monsterPos, maxHp) = await zone.ExecuteAsync(s =>
        {
            s.ActiveMonsters.Clear();
            var tmpl = s.Catalog.Monsters["MON001"];
            var mob = MonsterEntity.CreateScaled(tmpl, 1, playerSession.Player.Position + new Vector2(2.0f, 0f), 77);
            mob.Combatant.Health = 120f;
            s.ActiveMonsters.Add(mob);
            return (mob.Combatant.Id, mob.Combatant.Position, mob.Combatant.MaxHealth);
        });

        // Player consumes cooldown/mana locally without touching local monsters (none exist).
        var prep = playerSession.PrepareAndConsumeMirroredSkillCast(1, monsterPos, standStill: true, targetIsMonster: true);
        Assert.True(prep.Success);
        Assert.Empty(playerSession.ActiveMonsters);
        Assert.Empty(playerSession.VisualPings);

        // Zone executes the real skill against the visible monster.
        var execRes = await zone.ExecutePlayerSkillAsync(
            prep.CasterSnapshot!,
            prep.Skill!,
            prep.Composed!,
            prep.AimPosition,
            prep.WeaponAverageDamage,
            monsterId);

        Assert.True(execRes.Success);
        Assert.Contains(monsterId, execRes.AffectedTargetIds);
        Assert.NotNull(zone.LatestSnapshot);
        Assert.NotNull(zone.LatestSnapshot!.FloatingNumbers);
        Assert.NotEmpty(zone.LatestSnapshot.FloatingNumbers!);
        Assert.NotNull(zone.LatestSnapshot.VisualPings);
        Assert.NotEmpty(zone.LatestSnapshot.VisualPings!);

        // Every floating number emitted by the cast is anchored near the visible monster position.
        foreach (var fn in zone.LatestSnapshot.FloatingNumbers!)
        {
            var fnPos = new Vector2(fn.Position.X, fn.Position.Y);
            Assert.True(Vector2.Distance(fnPos, monsterPos) <= 4.0f,
                $"Floating number '{fn.Text}' at {fnPos} was detached from visible monster at {monsterPos}");
        }

        // Force monster to die from a follow-up cast and verify OnZoneReward fires cleanly.
        await zone.ExecuteAsync(s =>
        {
            var mob = s.ActiveMonsters.First(m => m.Combatant.Id == monsterId);
            if (mob.Combatant.IsAlive) mob.Combatant.Health = 1f;
            return true;
        });

        var prepKill = playerSession.PrepareAndConsumeMirroredSkillCast(1, monsterPos, standStill: true, targetIsMonster: true);
        // If skill is still on cooldown, advance player clock briefly.
        if (!prepKill.Success)
        {
            playerSession.StepSimulationTicks(120);
            prepKill = playerSession.PrepareAndConsumeMirroredSkillCast(1, monsterPos, standStill: true, targetIsMonster: true);
        }
        Assert.True(prepKill.Success);

        await zone.ExecutePlayerSkillAsync(
            prepKill.CasterSnapshot!,
            prepKill.Skill!,
            prepKill.Composed!,
            prepKill.AimPosition,
            prepKill.WeaponAverageDamage,
            monsterId);

        Assert.NotEmpty(rewards);
        Assert.Contains(rewards, r => r.MonsterTemplateId == "MON001" && r.XpReward > 0);

        long xpBefore = playerSession.Progression.ExperienceTotal;
        playerSession.ApplyExternalKillReward(rewards[0], isPartyShare: false);
        Assert.True(playerSession.Progression.ExperienceTotal > xpBefore);
        Assert.True(maxHp > 0f);
    }

    [Fact]
    public void ApplyExternalKillReward_BossKillRecordsBossAndUnlocksExit()
    {
        var session = new GameSessionController(seed: 31415UL)
        {
            IsRealTimeMode = true,
            ActiveFieldZoneId = Guid.NewGuid()
        };

        session.EnterArea("AR02", tier: 1);
        var map = session.WorldMap.CurrentArea!;
        string bossId = map.BossId ?? "SB02";
        long xpBefore = session.Progression.ExperienceTotal;
        int chaosBefore = session.CurrencyStash.GetValueOrDefault(CurrencyOrbType.Chaos);
        int ironBefore = session.ComponentStash.GetValueOrDefault("MAT_IRONSHARD");

        var reward = new GameSessionController.ExternalKillRewardEvent(
            MonsterTemplateId: bossId,
            IsBoss: true,
            IsMiniBoss: false,
            MonsterTags: ["Boss"],
            XpReward: 500,
            MonsterLevel: 10,
            Position: session.Player.Position,
            Currencies: new Dictionary<CurrencyOrbType, int> { [CurrencyOrbType.Chaos] = 1 },
            Components: new Dictionary<string, int> { ["MAT_IRONSHARD"] = 2 },
            UnlockedGemIds: [],
            UnlockedLoreIds: ["LRE010"]);

        session.ApplyExternalKillReward(reward, isPartyShare: false);

        Assert.Contains(bossId, session.WorldMap.KilledBossIds);
        Assert.True(session.Progression.ExperienceTotal > xpBefore);
        Assert.Equal(chaosBefore + 1, session.CurrencyStash.GetValueOrDefault(CurrencyOrbType.Chaos));
        Assert.Equal(ironBefore + 2, session.ComponentStash.GetValueOrDefault("MAT_IRONSHARD"));
        Assert.Contains("LRE010", session.UnlockedLoreIds);
        if (map.Exits.Count > 0)
        {
            Assert.True(session.WorldMap.CanUseExit(map.Exits[0], session.Catalog.Acts));
        }
    }

    [Fact]
    public void RespawnAtCheckpoint_PreservesNonBossMonsterPositions_AndOnlyNudgesCheckpointCampers()
    {
        var session = new GameSessionController(seed: 20261224UL);
        session.EnterArea("AR02", tier: 1);
        var map = session.WorldMap.CurrentMapInstance!;
        var checkpoint = session.WorldMap.ActiveCheckpoint;

        var nonBosses = session.ActiveMonsters
            .Where(m => m.Combatant.IsAlive && m.Template.Kind != CombatantKind.Boss)
            .Take(2)
            .ToList();
        Assert.Equal(2, nonBosses.Count);

        var distant = nonBosses[0];
        var camper = nonBosses[1];

        var distantLivePos = map.FindNearestWalkablePosition(checkpoint + new Vector2(18f, 4f), maxSearchRadius: 10f);
        distant.SpawnPosition = checkpoint + new Vector2(28f, -6f);
        distant.Combatant.Position = distantLivePos;
        distant.Combatant.Health = MathF.Max(1f, distant.Combatant.MaxHealth * 0.55f);
        distant.State = MonsterAiState.Chase;
        float expectedHp = distant.Combatant.Health;

        var camperPos = map.FindNearestWalkablePosition(checkpoint + new Vector2(2.5f, 0f), maxSearchRadius: 4f);
        camper.Combatant.Position = camperPos;
        camper.State = MonsterAiState.Chase;
        float camperDistBefore = Vector2.Distance(camperPos, checkpoint);

        session.RespawnAtCheckpoint();

        // Distant non-boss monster keeps its live position and HP (never teleports back to SpawnPosition).
        Assert.Equal(distantLivePos, distant.Combatant.Position);
        Assert.NotEqual(distant.SpawnPosition, distant.Combatant.Position);
        Assert.Equal(expectedHp, distant.Combatant.Health, 2);
        Assert.Equal(MonsterAiState.Idle, distant.State);

        // Checkpoint camper is nudged safely onto a walkable tile further from checkpoint and loses aggro.
        Assert.True(Vector2.Distance(camper.Combatant.Position, checkpoint) >= camperDistBefore);
        Assert.True(map.IsFootprintWalkable(camper.Combatant.Position, session.WorldMap.IsBossDoorLocked));
        Assert.Equal(MonsterAiState.Idle, camper.State);
    }

    [Fact]
    public async Task SharedFieldZoneActor_SoloRespawn_PreservesMovedMonsterPositionsInInstanceSnapshot()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var charId = Guid.NewGuid();

        await using var zone = new SharedFieldZoneActor(
            FieldZoneRegistry.BuildOwnerKey(null, charId),
            partyId: null,
            ownerCharacterId: charId,
            channelId: "ch-01",
            areaId: "AR02",
            tier: 1,
            areaSeed: 882211UL,
            catalog: catalog);
        zone.StartLoop();

        var (monsterId, spawnPos, livePos, checkpoint) = await zone.ExecuteAsync(s =>
        {
            var cp = s.WorldMap.ActiveCheckpoint;
            var map = s.WorldMap.CurrentMapInstance!;
            var mob = s.ActiveMonsters.First(m => m.Combatant.IsAlive && m.Template.Kind != CombatantKind.Boss);
            var originalSpawn = cp + new Vector2(30f, 0f);
            var movedPos = map.FindNearestWalkablePosition(cp + new Vector2(18f, 0f), maxSearchRadius: 10f);
            mob.SpawnPosition = originalSpawn;
            mob.Combatant.Position = movedPos;
            mob.State = MonsterAiState.Chase;
            return (mob.Combatant.Id, originalSpawn, movedPos, cp);
        });

        await zone.PushMonstersFromCheckpointAsync(checkpoint, fullReset: true);

        var snap = zone.LatestSnapshot;
        Assert.NotNull(snap);
        var dto = snap!.Monsters.FirstOrDefault(m => m.Id == monsterId);
        Assert.NotNull(dto);
        Assert.Equal(livePos.X, dto!.Position.X, 2);
        Assert.Equal(livePos.Y, dto.Position.Y, 2);
        Assert.NotEqual(spawnPos.X, dto.Position.X);
        Assert.Equal("Idle", dto.AiState);
    }
}
