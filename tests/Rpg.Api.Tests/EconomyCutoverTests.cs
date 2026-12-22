using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Rpg.Api.Auth;
using Rpg.Api.Data;
using Rpg.Api.Endpoints;
using Rpg.Api.Services;
using Rpg.Application.Contracts;
using Rpg.Core.Items;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class EconomyCutoverTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;

    public EconomyCutoverTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterAsync(string prefix)
    {
        var client = _factory.CreateClient();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        string user = $"{prefix}_{suffix}";
        string email = $"{user}@example.com";
        var res = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(user, email, "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    [Fact]
    public async Task CanonicalCurrencyListing_AppliesBurnFee_AndExposesAdminSummary()
    {
        var (seller, sellerAuth) = await RegisterAsync("econS");
        var (buyer, _) = await RegisterAsync("econB");
        using var _s = seller;
        using var _b = buyer;

        var sellerChar = await (await seller.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("AshSeller", "ASHWALKER_MALE", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();
        var buyerChar = await (await buyer.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("AshBuyer", "ASHWALKER_FEMALE", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>();

        var se = (await (await seller.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(sellerChar!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;
        var be = (await (await buyer.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(buyerChar!.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        var uneqRes = await seller.PostAsJsonAsync(
            $"/api/v1/instances/{se.InstanceId}/inventory/unequip",
            new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, uneqRes.StatusCode);
        var uneqBody = (await uneqRes.Content.ReadFromJsonAsync<ActionBuildResponse>())!;
        Guid itemId = uneqBody.Build.BagItems.First().InstanceId;
        var listRes = await seller.PostAsJsonAsync(
            $"/api/v1/instances/{se.InstanceId}/market/list",
            new CreateMarketListingRequest(itemId, FlameCrystalEconomy.IdSunderingEmber, 2));
        Assert.Equal(HttpStatusCode.Created, listRes.StatusCode);

        var listings = await buyer.GetFromJsonAsync<List<MarketListingDto>>("/api/v1/market");
        var active = listings!.Single(l => l.SellerUserId == sellerAuth.User.Id && l.Status == "Active");
        Assert.Equal(FlameCrystalEconomy.IdSunderingEmber, active.PriceOrbType);

        var buyRes = await buyer.PostAsJsonAsync(
            $"/api/v1/instances/{be.InstanceId}/market/buy",
            new BuyMarketListingRequest(active.Id));
        Assert.Equal(HttpStatusCode.OK, buyRes.StatusCode);

        // Gross 2 units -> ceil(2*3%) = 1 burn fee -> net seller payout = 1 unit
        var payouts = await seller.GetFromJsonAsync<List<PendingPayoutDto>>("/api/v1/market/payouts");
        var payout = Assert.Single(payouts!, p => p.OrbType == FlameCrystalEconomy.IdSunderingEmber);
        Assert.Equal(1, payout.Amount);

        // Promote seller to Admin and inspect economy summary + MarketBurn audit entry
        Assert.Equal(HttpStatusCode.OK, (await seller.PostAsync("/api/v1/admin/dev/promote-self", null)).StatusCode);
        var login = await seller.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(sellerAuth.User.Username, "StrongPass!123"));
        var adminAuth = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        seller.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);

        var summary = await seller.GetFromJsonAsync<EconomySummaryDto>("/api/v1/admin/economy/summary");
        Assert.NotNull(summary);
        Assert.True(summary!.SoldListings >= 1);
        Assert.Equal(3, summary.BurnFeePercent);
        Assert.True(summary.TotalBurnedFlameDust >= 25L); // 1 Sundering Ember = 25 Flame Dust

        var audit = await seller.GetFromJsonAsync<List<EconomyAuditLogDto>>("/api/v1/admin/economy/audit?limit=50");
        Assert.Contains(audit!, a => a.ActionType == "MarketBurn" && a.ReferenceId == active.Id && a.OrbDelta == -1);
    }
}
