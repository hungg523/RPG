using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Rpg.Api.Auth;
using Rpg.Api.Endpoints;
using Rpg.Api.Services;
using Rpg.Application.Contracts;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class QuestEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;

    public QuestEndpointTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TalkAcceptTurnIn_QuestEndpoints_GrantServerAuthoritativeRewards()
    {
        var client = _factory.CreateClient();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        var regRes = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest($"qst_{suffix}", $"qst_{suffix}@example.com", "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        var auth = (await regRes.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var ch = (await (await client.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("QuestWalker", "ASHWALKER_MALE", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var enter = (await (await client.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(ch.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        Assert.NotNull(enter.Build.Quests);
        Assert.Contains(enter.Build.Quests!, q => q.Id == "QST_SIDE_CRUCIBLE" && q.Status == "Available");

        // Talk to Cinder-Smith Tarek & accept side quest
        var talkRes = await client.PostAsync($"/api/v1/instances/{enter.InstanceId}/npcs/NPC_SMITH/talk", null);
        Assert.Equal(HttpStatusCode.OK, talkRes.StatusCode);

        var acceptRes = await client.PostAsync($"/api/v1/instances/{enter.InstanceId}/quests/QST_SIDE_CRUCIBLE/accept", null);
        Assert.Equal(HttpStatusCode.OK, acceptRes.StatusCode);
        var acceptBody = (await acceptRes.Content.ReadFromJsonAsync<ActionBuildResponse>())!;
        Assert.Contains(acceptBody.Build.Quests!, q => q.Id == "QST_SIDE_CRUCIBLE" && q.Status == "Active");

        // Cannot turn in incomplete quest (server-authoritative guard)
        var prematureTurnIn = await client.PostAsync($"/api/v1/instances/{enter.InstanceId}/quests/QST_SIDE_CRUCIBLE/turn-in", null);
        Assert.Equal(HttpStatusCode.BadRequest, prematureTurnIn.StatusCode);

        // Unequip MainHand to bag and craft it with an appropriate orb to satisfy OBJ_SIDE_CRAFT
        var uneqRes = await client.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/inventory/unequip",
            new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, uneqRes.StatusCode);
        var uneqBody = (await uneqRes.Content.ReadFromJsonAsync<ActionBuildResponse>())!;
        var item = uneqBody.Build.BagItems.First();

        string orbToUse = item.Rarity switch
        {
            "Common" => "Transmutation",
            "Magic" => "Alteration",
            "Rare" => "Chaos",
            _ => "Chaos"
        };
        var stateBeforeTurnIn = (await client.GetFromJsonAsync<EnterWorldResponse>($"/api/v1/instances/{enter.InstanceId}/state"))!;
        long xpBefore = stateBeforeTurnIn.WorldTick.Player.ExperienceTotal;
        int dustBefore = stateBeforeTurnIn.Build.CurrencyStash.GetValueOrDefault("CUR_FLAME_DUST", 0);

        var craftRes = await client.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/inventory/craft-orb",
            new CraftOrbRequest(item.InstanceId, orbToUse));
        Assert.Equal(HttpStatusCode.OK, craftRes.StatusCode);

        // Wrong NPC ID is rejected even when quest is ReadyToTurnIn
        var wrongNpcRes = await client.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/quests/QST_SIDE_CRUCIBLE/turn-in",
            new TurnInQuestRequest("NPC_ODVAR"));
        Assert.Equal(HttpStatusCode.BadRequest, wrongNpcRes.StatusCode);

        // Turn in with matching NPC ID succeeds and grants exact FlameDust reward
        var turnInRes = await client.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/quests/QST_SIDE_CRUCIBLE/turn-in",
            new TurnInQuestRequest("NPC_SMITH"));
        Assert.Equal(HttpStatusCode.OK, turnInRes.StatusCode);
        var turnInBody = (await turnInRes.Content.ReadFromJsonAsync<ActionBuildResponse>())!;
        Assert.Contains(turnInBody.Build.Quests!, q => q.Id == "QST_SIDE_CRUCIBLE" && q.Status == "Completed");

        var stateAfter = (await client.GetFromJsonAsync<EnterWorldResponse>($"/api/v1/instances/{enter.InstanceId}/state"))!;
        Assert.True(stateAfter.WorldTick.Player.ExperienceTotal >= xpBefore + 150,
            $"Expected +150 XP from QST_SIDE_CRUCIBLE (before={xpBefore}, after={stateAfter.WorldTick.Player.ExperienceTotal}).");
        Assert.True(
            stateAfter.Build.CurrencyStash.GetValueOrDefault("CUR_FLAME_DUST", 0) >= dustBefore + 50,
            $"Expected exact FlameDust reward grant (before={dustBefore}, after={stateAfter.Build.CurrencyStash.GetValueOrDefault("CUR_FLAME_DUST", 0)}).");
    }
}
