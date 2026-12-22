using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Rpg.Api.Auth;
using Rpg.Api.Endpoints;
using Rpg.Api.Services;
using Rpg.Application.Contracts;
using Rpg.Application.Party;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class PartyAndEconomyTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;

    public PartyAndEconomyTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> CreateAuthenticatedClientAsync(string prefix)
    {
        var client = _factory.CreateClient();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        var res = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest($"{prefix}_{suffix}", $"{prefix}_{suffix}@example.com", "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    [Fact]
    public async Task Party_Invite_Accept_Leave_And_Leaderboard_Work()
    {
        var (clientA, _) = await CreateAuthenticatedClientAsync("ptyA");
        var (clientB, _) = await CreateAuthenticatedClientAsync("ptyB");
        using var _a = clientA;
        using var _b = clientB;

        var charA = await (await clientA.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("LeaderOne", "VANGUARD", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();
        var charB = await (await clientB.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("AllyTwo", "ARCANIST", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();

        var enterA = await (await clientA.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(charA!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>();
        var enterB = await (await clientB.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(charB!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>();

        // Invite -> auto-creates party
        var invRes = await clientA.PostAsJsonAsync("/api/v1/party/invite",
            new PartyInviteRequest(enterA!.InstanceId, charB!.Id));
        Assert.Equal(HttpStatusCode.OK, invRes.StatusCode);
        var invite = (await invRes.Content.ReadFromJsonAsync<PartyInviteDto>())!;

        // B sees pending invite & accepts
        var stateB = await clientB.GetFromJsonAsync<PartyStateDto>($"/api/v1/party/me?instanceId={enterB!.InstanceId}");
        Assert.Contains(stateB!.PendingInvites, i => i.InviteId == invite.InviteId);

        var accRes = await clientB.PostAsJsonAsync("/api/v1/party/respond",
            new PartyRespondRequest(enterB.InstanceId, invite.InviteId, true));
        Assert.Equal(HttpStatusCode.OK, accRes.StatusCode);
        var party = (await accRes.Content.ReadFromJsonAsync<PartyDto>())!;
        Assert.Equal(2, party.Members.Count);

        // Leave party
        var leaveRes = await clientB.PostAsJsonAsync("/api/v1/party/leave", new PartyInstanceRequest(enterB.InstanceId));
        Assert.Equal(HttpStatusCode.OK, leaveRes.StatusCode);

        // Leaderboard returns characters sorted by level
        var lb = await clientA.GetFromJsonAsync<List<LeaderboardEntryDto>>("/api/v1/leaderboard?sort=level&limit=10");
        Assert.NotNull(lb);
        Assert.True(lb!.Count >= 2);
        Assert.Equal(1, lb[0].Rank);
    }

    [Fact]
    public async Task SharedStash_And_PlayerMarket_TransferItems_And_Payouts()
    {
        var (clientA, _) = await CreateAuthenticatedClientAsync("ecoA");
        var (clientB, _) = await CreateAuthenticatedClientAsync("ecoB");
        using var _a = clientA;
        using var _b = clientB;

        // Same user A creates 2 characters to test shared account stash
        var charA1 = await (await clientA.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("SellerOne", "ASSASSIN", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();
        var charA2 = await (await clientA.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("AltTwo", "ARCANIST", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();
        var charB1 = await (await clientB.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("BuyerOne", "VANGUARD", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();

        var enterA1 = (await (await clientA.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(charA1!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;
        var enterA2 = (await (await clientA.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(charA2!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;
        var enterB1 = (await (await clientB.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(charB1!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        // Sandbox Lv.24 characters start with equipped gear and an empty bag; unequip MainHand first
        var uneqRes = await clientA.PostAsJsonAsync(
            $"/api/v1/instances/{enterA1.InstanceId}/inventory/unequip",
            new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, uneqRes.StatusCode);
        var uneqBody = (await uneqRes.Content.ReadFromJsonAsync<ActionBuildResponse>())!;
        Assert.NotEmpty(uneqBody.Build.BagItems);
        var stashTargetItem = uneqBody.Build.BagItems[0];

        // 1. Deposit on A1 -> Withdraw on A2
        var depRes = await clientA.PostAsJsonAsync(
            $"/api/v1/instances/{enterA1.InstanceId}/stash/deposit",
            new StashDepositRequest(stashTargetItem.InstanceId));
        Assert.Equal(HttpStatusCode.OK, depRes.StatusCode);

        var stashList = await clientA.GetFromJsonAsync<List<StashItemDto>>("/api/v1/stash");
        Assert.Contains(stashList!, s => s.DisplayName == stashTargetItem.DisplayName);
        var stashItem = stashList!.First(s => s.DisplayName == stashTargetItem.DisplayName);

        var wdRes = await clientA.PostAsJsonAsync(
            $"/api/v1/instances/{enterA2.InstanceId}/stash/withdraw",
            new StashWithdrawRequest(stashItem.Id));
        Assert.Equal(HttpStatusCode.OK, wdRes.StatusCode);
        var wdBody = (await wdRes.Content.ReadFromJsonAsync<EconomyActionResult>())!;
        Assert.Contains(wdBody.Build!.BagItems, i => i.DisplayName == stashTargetItem.DisplayName);

        // 2. List withdrawn item on Market from A2 for 1 Chaos Orb
        var listedItem = wdBody.Build.BagItems.First(i => i.DisplayName == stashTargetItem.DisplayName);
        var listRes = await clientA.PostAsJsonAsync(
            $"/api/v1/instances/{enterA2.InstanceId}/market/list",
            new CreateMarketListingRequest(listedItem.InstanceId, "Chaos", 1));
        Assert.Equal(HttpStatusCode.Created, listRes.StatusCode);

        var listings = await clientB.GetFromJsonAsync<List<MarketListingDto>>("/api/v1/market");
        var active = listings!.First(l => l.DisplayName == stashTargetItem.DisplayName && l.Status == "Active");

        // 3. Buyer B buys it
        int buyerChaosBefore = enterB1.Build.CurrencyStash.GetValueOrDefault("Chaos", 0);
        var buyRes = await clientB.PostAsJsonAsync(
            $"/api/v1/instances/{enterB1.InstanceId}/market/buy",
            new BuyMarketListingRequest(active.Id));
        Assert.Equal(HttpStatusCode.OK, buyRes.StatusCode);
        var buyBody = (await buyRes.Content.ReadFromJsonAsync<EconomyActionResult>())!;
        Assert.Equal(buyerChaosBefore - 1, buyBody.Build!.CurrencyStash["Chaos"]);
        Assert.Contains(buyBody.Build.BagItems, i => i.DisplayName == stashTargetItem.DisplayName);

        // 4. Seller A claims payout
        var payouts = await clientA.GetFromJsonAsync<List<PendingPayoutDto>>("/api/v1/market/payouts");
        Assert.Single(payouts!);
        Assert.Equal(1, payouts![0].Amount);

        var claimRes = await clientA.PostAsync($"/api/v1/instances/{enterA2.InstanceId}/market/claim-payouts", null);
        Assert.Equal(HttpStatusCode.OK, claimRes.StatusCode);

        var payoutsAfter = await clientA.GetFromJsonAsync<List<PendingPayoutDto>>("/api/v1/market/payouts");
        Assert.Empty(payoutsAfter!);
    }

    [Fact]
    public async Task AutoSave_PersistsBuildAndWorldChanges_WithoutManualSaveCall()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("autosave");
        using var _ = client;

        var character = (await (await client.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("AutoSaveHero", "VANGUARD", SandboxLevel24: true)))
            .Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var entered = (await (await client.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(character.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        var unequip = await client.PostAsJsonAsync(
            $"/api/v1/instances/{entered.InstanceId}/inventory/unequip",
            new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, unequip.StatusCode);

        var waypoint = await client.PostAsJsonAsync(
            $"/api/v1/instances/{entered.InstanceId}/world/waypoint",
            new WaypointRequest("AR02", 1));
        Assert.Equal(HttpStatusCode.OK, waypoint.StatusCode);

        var characters = await client.GetFromJsonAsync<List<CharacterSummaryDto>>("/api/v1/characters");
        Assert.NotNull(characters);
        Assert.Equal("AR02", characters!.Single(c => c.Id == character.Id).CurrentAreaId);
    }

    [Fact]
    public async Task Respawn_MovesPlayerToSafeWaypoint_AndClearsMonsterAggro()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("respawn");
        using var _ = client;

        var character = (await (await client.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("WaypointHero", "ASSASSIN", SandboxLevel24: true)))
            .Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var entered = (await (await client.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(character.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        var respawnRes = await client.PostAsync($"/api/v1/instances/{entered.InstanceId}/world/respawn", null);
        Assert.Equal(HttpStatusCode.OK, respawnRes.StatusCode);
        var res = (await respawnRes.Content.ReadFromJsonAsync<ActionWorldResponse>())!;

        static float Distance(Vec2Dto a, Vec2Dto b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        var checkpoint = res.MapTerrain.ActiveCheckpoint;
        Assert.True(Distance(res.WorldTick.Player.Position, checkpoint) < 0.1f,
            $"Player respawned {Distance(res.WorldTick.Player.Position, checkpoint):F2}m from the waypoint.");
        Assert.True(res.WorldTick.Player.Health >= res.WorldTick.Player.MaxHealth - 0.5f);

        foreach (var m in res.WorldTick.Monsters.Where(m => m.Health > 0))
        {
            Assert.True(Distance(m.Position, checkpoint) >= 13.5f,
                $"{m.Name} is only {Distance(m.Position, checkpoint):F2}m from the waypoint.");
        }

        Assert.True(res.WorldTick.Player.RespawnGraceRemainingSeconds >= 19.0f &&
                    res.WorldTick.Player.RespawnGraceRemainingSeconds <= 20.5f,
                    $"respawn grace reported {res.WorldTick.Player.RespawnGraceRemainingSeconds:F1}s.");
    }

    [Fact]
    public void RespawnGrace_Lasts20Seconds_AndEndsImmediatelyOnMove()
    {
        var session = new Rpg.Application.Session.GameSessionController();
        session.RespawnAtCheckpoint();

        Assert.True(session.Player.IsImmuneToDamage);
        Assert.True(session.RespawnGraceRemainingSeconds >= 19.9f,
            $"grace reported {session.RespawnGraceRemainingSeconds:F2}s right after respawn.");

        session.StepSimulationTicks(600);
        Assert.True(session.Player.IsImmuneToDamage);
        Assert.True(session.RespawnGraceRemainingSeconds > 9f,
            $"grace reported {session.RespawnGraceRemainingSeconds:F2}s after 10s standing still.");

        session.MoveTargetWorld = session.Player.Position + new System.Numerics.Vector2(3f, 0f);
        session.StepSimulationTicks(2);
        Assert.False(session.Player.IsImmuneToDamage);
        Assert.Equal(0f, session.RespawnGraceRemainingSeconds);

        session.RespawnAtCheckpoint();
        session.StepSimulationTicks(1260);
        Assert.False(session.Player.IsImmuneToDamage);
        Assert.Equal(0f, session.RespawnGraceRemainingSeconds);
    }
}
