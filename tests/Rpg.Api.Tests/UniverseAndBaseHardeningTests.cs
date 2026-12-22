using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rpg.Api.Auth;
using Rpg.Api.Services;
using Rpg.Api.Endpoints;
using Rpg.Api.Modules.Kernel;
using Rpg.Application.Contracts;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class UniverseAndBaseHardeningTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;
    public UniverseAndBaseHardeningTests(ApiTestFactory factory) => _factory = factory;

    private async Task<(HttpClient Client, AuthResponse Auth)> CreateUserAsync(string prefix)
    {
        var client = _factory.CreateClient();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest($"{prefix}_{suffix}", $"{prefix}_{suffix}@example.com", "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    private static async Task<(CharacterSummaryDto Character, EnterWorldResponse Entered)> CreateCharacterAsync(HttpClient client, string name)
    {
        var create = await client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest(name, "VANGUARD", SandboxLevel24: true));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var character = (await create.Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var enter = await client.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(character.Id, "ch-01"));
        Assert.Equal(HttpStatusCode.OK, enter.StatusCode);
        return (character, (await enter.Content.ReadFromJsonAsync<EnterWorldResponse>())!);
    }

    private static async Task<Guid> UnequipAndGetItemAsync(HttpClient client, Guid instanceId)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/instances/{instanceId}/inventory/unequip", new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ActionBuildResponse>())!.Build.BagItems[0].InstanceId;
    }

    [Fact]
    public async Task Market_ConcurrentBuy_OnlyOneSucceeds_ZeroDupe()
    {
        var (seller, _) = await CreateUserAsync("mkSeller"); var (buyer1, _) = await CreateUserAsync("mkBuyer1"); var (buyer2, _) = await CreateUserAsync("mkBuyer2");
        using (seller) using (buyer1) using (buyer2)
        {
            var (_, se) = await CreateCharacterAsync(seller, "Seller"); var (_, b1) = await CreateCharacterAsync(buyer1, "BuyerOne"); var (_, b2) = await CreateCharacterAsync(buyer2, "BuyerTwo");
            var itemId = await UnequipAndGetItemAsync(seller, se.InstanceId);
            Assert.Equal(HttpStatusCode.Created, (await seller.PostAsJsonAsync($"/api/v1/instances/{se.InstanceId}/market/list", new CreateMarketListingRequest(itemId, "Chaos", 1))).StatusCode);
            var listings = await buyer1.GetFromJsonAsync<JsonElement[]>("/api/v1/market");
            var listingId = listings!.Single(x => x.GetProperty("status").GetString() == "Active" && x.GetProperty("sellerCharacterName").GetString() == "Seller").GetProperty("id").GetGuid();
            var results = await Task.WhenAll(
                buyer1.PostAsJsonAsync($"/api/v1/instances/{b1.InstanceId}/market/buy", new BuyMarketListingRequest(listingId)),
                buyer2.PostAsJsonAsync($"/api/v1/instances/{b2.InstanceId}/market/buy", new BuyMarketListingRequest(listingId)));
            Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK);
            Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
            Assert.Single(await seller.GetFromJsonAsync<JsonElement[]>("/api/v1/market/payouts") ?? []);
        }
    }

    [Fact]
    public async Task Stash_ConcurrentWithdraw_OnlyOneSucceeds_ZeroDupe()
    {
        var (client, _) = await CreateUserAsync("stashRace"); using (client)
        {
            var (_, a) = await CreateCharacterAsync(client, "StashOne"); var (_, b) = await CreateCharacterAsync(client, "StashTwo");
            var itemId = await UnequipAndGetItemAsync(client, a.InstanceId);
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/instances/{a.InstanceId}/stash/deposit", new StashDepositRequest(itemId))).StatusCode);
            var stash = await client.GetFromJsonAsync<JsonElement[]>("/api/v1/stash"); var stashId = stash!.Single().GetProperty("id").GetGuid();
            var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsJsonAsync($"/api/v1/instances/{b.InstanceId}/stash/withdraw", new StashWithdrawRequest(stashId))));
            Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK);
            Assert.Single(results, x => x.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict);
        }
    }

    [Fact]
    public async Task Payouts_ConcurrentClaim_CreditsOrbsOnce()
    {
        var (seller, _) = await CreateUserAsync("paySeller"); var (buyer, _) = await CreateUserAsync("payBuyer"); using (seller) using (buyer)
        {
            var (_, s) = await CreateCharacterAsync(seller, "PayoutSeller"); var (_, b) = await CreateCharacterAsync(buyer, "PayoutBuyer");
            var itemId = await UnequipAndGetItemAsync(seller, s.InstanceId);
            await seller.PostAsJsonAsync($"/api/v1/instances/{s.InstanceId}/market/list", new CreateMarketListingRequest(itemId, "Chaos", 1));
            var listing = (await buyer.GetFromJsonAsync<JsonElement[]>("/api/v1/market"))!.Single(x => x.GetProperty("status").GetString() == "Active" && x.GetProperty("sellerCharacterName").GetString() == "PayoutSeller").GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.OK, (await buyer.PostAsJsonAsync($"/api/v1/instances/{b.InstanceId}/market/buy", new BuyMarketListingRequest(listing))).StatusCode);
            var before = await seller.GetFromJsonAsync<JsonElement[]>("/api/v1/market/payouts"); Assert.Single(before!);
            var claims = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => seller.PostAsync($"/api/v1/instances/{s.InstanceId}/market/claim-payouts", null)));
            Assert.All(claims, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
            Assert.Empty(await seller.GetFromJsonAsync<JsonElement[]>("/api/v1/market/payouts") ?? []);
            var claimBodies = await Task.WhenAll(claims.Select(x => x.Content.ReadFromJsonAsync<EconomyActionResult>()));
            var creditedBuild = claimBodies.Single(x => x?.Build != null)!.Build!;
            Assert.Equal(before![0].GetProperty("amount").GetInt32(), creditedBuild.CurrencyStash.GetValueOrDefault("Chaos", 0) - s.Build.CurrencyStash.GetValueOrDefault("Chaos", 0));
        }
    }

    [Fact]
    public async Task EnterWorld_ConcurrentRequests_ReturnsSingleInstance()
    {
        var (client, _) = await CreateUserAsync("enterRace"); using (client)
        {
            var create = await client.PostAsJsonAsync("/api/v1/characters", new CreateCharacterRequest("SingleFlight", "VANGUARD", SandboxLevel24: true));
            var character = (await create.Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
            var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(character.Id, "ch-01"))));
            Assert.All(responses, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
            var entered = await Task.WhenAll(responses.Select(x => x.Content.ReadFromJsonAsync<EnterWorldResponse>()));
            Assert.Equal(entered[0]!.InstanceId, entered[1]!.InstanceId);
        }
    }

    [Fact]
    public async Task AdminOps_DeepHealth_DbAudit_And_LiveEvents_WorkWithRbac()
    {
        string username = $"adm_{Guid.NewGuid().ToString("N")[..8]}"; using var client = _factory.CreateClient();
        {
            var register = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(username, $"{username}@example.com", "StrongPass!123"));
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
            var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>())!;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/health/deep")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/events")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/v1/admin/dev/promote-self", null)).StatusCode);
            var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(username, "StrongPass!123"));
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var adminAuth = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
            var health = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/health/deep");
            Assert.True(health.GetProperty("canConnect").GetBoolean());
            Assert.Equal("ok", health.GetProperty("quickCheck").GetString());
            var modules = health.GetProperty("modules").EnumerateArray().Select(x => x.GetString()).ToArray();
            foreach (string module in new[] { "identity", "characters", "world-runtime", "party", "economy", "live-events", "admin-ops" }) Assert.Contains(module, modules);
            var audit = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/db/audit-saves");
            Assert.Equal(0, audit.GetProperty("hardErrorCount").GetInt32());
            var now = DateTimeOffset.UtcNow;
            var created = await client.PostAsJsonAsync("/api/v1/admin/events", new Rpg.Api.Modules.LiveEvents.CreateLiveEventRequest(
                $"ua6_{Guid.NewGuid():N}", "UA-6 Bonus XP", "Integration test event", "BonusXp", 2f, now.AddMinutes(-1), now.AddHours(1)));
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            var evt = await created.Content.ReadFromJsonAsync<JsonElement>(); var id = evt.GetProperty("id").GetGuid();
            Assert.Contains(await client.GetFromJsonAsync<JsonElement[]>("/api/v1/events/active") ?? [], x => x.GetProperty("id").GetGuid() == id);
            Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync($"/api/v1/admin/events/{id}/toggle", new Rpg.Api.Modules.LiveEvents.ToggleLiveEventRequest(false))).StatusCode);
            Assert.DoesNotContain(await client.GetFromJsonAsync<JsonElement[]>("/api/v1/events/active") ?? [], x => x.GetProperty("id").GetGuid() == id);
        }
    }

    [Fact]
    public void UniverseModuleRegistry_EnforcesIsolationAndUniquePrefixes()
    {
        var dup = new[] { new TestModule("a", 1, ["same"]), new TestModule("b", 2, ["SAME"]) };
        Assert.Throws<InvalidOperationException>(() => new RpgApiModuleRegistry(dup));
        Assert.Throws<InvalidOperationException>(() => new RpgApiModuleRegistry([new TestModule("a", 1, [], ["b"]), new TestModule("b", 2, [], ["a"])]));
        var registry = new RpgApiModuleRegistry([new TestModule("identity", 1), new TestModule("world-runtime", 2, [], ["identity"]), new TestModule("live-events", 3, ["ev_"], ["world-runtime"])], ["live-events"]);
        Assert.Equal(new[] { "identity", "world-runtime" }, registry.OrderedModules.Select(x => x.ModuleId));
    }

    private sealed class TestModule(string id, int order, IReadOnlyList<string>? prefixes = null, IReadOnlyList<string>? dependencies = null) : IRpgApiModule
    {
        public string ModuleId => id; public string Version => "test"; public int Order => order;
        public IReadOnlyList<string> OwnedTablePrefixes => prefixes ?? []; public IReadOnlyList<string> Dependencies => dependencies ?? [];
        public void RegisterServices(IServiceCollection services, IConfiguration configuration) { }
        public void MapEndpoints(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app) { }
    }
}
