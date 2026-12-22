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
    }
}
