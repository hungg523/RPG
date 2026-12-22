using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rpg.Api.Auth;
using Rpg.Api.Endpoints;
using Rpg.Api.Services;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class Wave0SecurityAndContractTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;
    public Wave0SecurityAndContractTests(ApiTestFactory factory) => _factory = factory;

    private async Task<(HttpClient Client, AuthResponse Auth)> CreateUserAsync(string prefix)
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
    public async Task DeleteCharacter_NonOwner_DoesNotEvictOnlinePlayersInstance()
    {
        var (owner, _) = await CreateUserAsync("own");
        var (attacker, _) = await CreateUserAsync("atk");
        using (owner) using (attacker)
        {
            var create = await owner.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("Victim", "ASHWALKER_MALE"));
            var character = (await create.Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
            var enter = await owner.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(character.Id, "ch-01"));
            var entered = (await enter.Content.ReadFromJsonAsync<EnterWorldResponse>())!;

            var del = await attacker.DeleteAsync($"/api/v1/characters/{character.Id}");
            Assert.Equal(HttpStatusCode.Forbidden, del.StatusCode);

            var state = await owner.GetAsync($"/api/v1/instances/{entered.InstanceId}/state");
            Assert.Equal(HttpStatusCode.OK, state.StatusCode);
        }
    }

    [Fact]
    public async Task CreateCharacter_DuplicateNameConcurrent_Returns409Not500()
    {
        var (client, _) = await CreateUserAsync("dupchar");
        using (client)
        {
            var results = await Task.WhenAll(
                client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("SameName", "ASHWALKER_MALE")),
                client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("SameName", "ASHWALKER_MALE")));
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        }
    }

    [Fact]
    public async Task AuthRefresh_ConcurrentRequests_OnlyOneSucceeds()
    {
        var (client, auth) = await CreateUserAsync("ref");
        using (client)
        {
            var anon = _factory.CreateClient();
            using (anon)
            {
                var results = await Task.WhenAll(
                    anon.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequest(auth.RefreshToken)),
                    anon.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequest(auth.RefreshToken)));
                Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
                Assert.Single(results, r => r.StatusCode == HttpStatusCode.Unauthorized);
            }
        }
    }

    [Fact]
    public async Task AdminCheckpoint_And_Announce_ReturnJsonBody()
    {
        var (client, _) = await CreateUserAsync("adm");
        using (client)
        {
            var promote = await client.PostAsync("/api/v1/admin/dev/promote-self", null);
            Assert.Equal(HttpStatusCode.OK, promote.StatusCode);
            // Re-login to get Admin JWT
            var me = await client.GetFromJsonAsync<UserProfileDto>("/api/v1/auth/me");
            var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(me!.Username, "StrongPass!123"));
            var adminAuth = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);

            var cp = await client.PostAsync("/api/v1/admin/db/checkpoint", null);
            Assert.Equal(HttpStatusCode.OK, cp.StatusCode);
            var cpBody = await cp.Content.ReadAsStringAsync();
            Assert.False(string.IsNullOrWhiteSpace(cpBody));
            using var _ = JsonDocument.Parse(cpBody);

            var ann = await client.PostAsJsonAsync("/api/v1/admin/events/announce", new { title = "Test", message = "Hello" });
            Assert.Equal(HttpStatusCode.Accepted, ann.StatusCode);
            var annBody = await ann.Content.ReadAsStringAsync();
            Assert.False(string.IsNullOrWhiteSpace(annBody));
            using var __ = JsonDocument.Parse(annBody);
        }
    }

    [Fact]
    public async Task NpcTalk_ReturnsServerFilteredLines_NoSpoilerLeak()
    {
        var (client, _) = await CreateUserAsync("npc");
        using (client)
        {
            var create = await client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("Listener", "ASHWALKER_MALE"));
            var ch = (await create.Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
            var enter = await client.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(ch.Id, "ch-01"));
            var entered = (await enter.Content.ReadFromJsonAsync<EnterWorldResponse>())!;

            var talk = await client.PostAsync($"/api/v1/instances/{entered.InstanceId}/npcs/NPC_ROOK/talk", null);
            Assert.Equal(HttpStatusCode.OK, talk.StatusCode);
            var doc = JsonDocument.Parse(await talk.Content.ReadAsStringAsync());
            Assert.True(doc.RootElement.TryGetProperty("lines", out var linesEl), "Response must include filtered lines.");
            var voiceCodes = linesEl.EnumerateArray().Select(x => x.GetProperty("voiceCode").GetString()).ToList();
            Assert.DoesNotContain("ROK_3", voiceCodes);
        }
    }

    [Fact]
    public async Task CharacterSave_OptimisticRowVersion_RejectsStaleWriter()
    {
        var (client, _) = await CreateUserAsync("rowver");
        using (client)
        {
            var create = await client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("Versioned", "ASHWALKER_MALE"));
            var ch = (await create.Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
            var me = await client.GetFromJsonAsync<UserProfileDto>("/api/v1/auth/me");

            var persistence = _factory.Services.GetRequiredService<CharacterPersistenceService>();
            var loaded = await persistence.LoadCharacterAsync(me!.Id, ch.Id);
            Assert.True(loaded.Success);
            int v1 = loaded.Value!.RowVersion;

            bool firstSave = await persistence.SaveCharacterStateAsync(ch.Id, loaded.Value.SaveModel, loaded.Value.Archetype, expectedRowVersion: v1);
            Assert.True(firstSave);

            bool staleSave = await persistence.SaveCharacterStateAsync(ch.Id, loaded.Value.SaveModel, loaded.Value.Archetype, expectedRowVersion: v1);
            Assert.False(staleSave);
        }
    }
}
