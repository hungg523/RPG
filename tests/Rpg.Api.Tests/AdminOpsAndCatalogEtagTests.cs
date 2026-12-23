using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rpg.Api.Auth;
using Rpg.Api.Data;
using Rpg.Api.Endpoints;
using Rpg.Api.Modules.WorldRuntime;
using Rpg.Api.Services;
using Rpg.Application.Contracts;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class AdminOpsAndCatalogEtagTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiTestFactory _factory;

    public AdminOpsAndCatalogEtagTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterAsync(string prefix)
    {
        var client = _factory.CreateClient();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        string username = $"{prefix}_{suffix}";
        var res = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(username, $"{username}@example.com", "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterAdminAsync(string prefix)
    {
        var (client, reg) = await RegisterAsync(prefix);
        var promo = await client.PostAsync("/api/v1/admin/dev/promote-self", null);
        Assert.Equal(HttpStatusCode.OK, promo.StatusCode);

        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(reg.User.Username, "StrongPass!123"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var adminAuth = (await loginRes.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        return (client, adminAuth);
    }

    [Fact]
    public async Task CatalogAndNpcs_EmitContentHashEtag_AndReturn304OnIfNoneMatch()
    {
        using var client = _factory.CreateClient();

        var catRes = await client.GetAsync("/api/v1/catalog");
        Assert.Equal(HttpStatusCode.OK, catRes.StatusCode);
        Assert.NotNull(catRes.Headers.ETag);
        var dto = (await catRes.Content.ReadFromJsonAsync<CatalogResponseDto>(JsonOpts))!;
        Assert.False(string.IsNullOrWhiteSpace(dto.ContentHash));
        Assert.Equal($"\"{dto.ContentHash}\"", catRes.Headers.ETag!.Tag);

        using var req304 = new HttpRequestMessage(HttpMethod.Get, "/api/v1/catalog");
        req304.Headers.IfNoneMatch.Add(catRes.Headers.ETag!);
        var cat304 = await client.SendAsync(req304);
        Assert.Equal(HttpStatusCode.NotModified, cat304.StatusCode);

        using var npcReq304 = new HttpRequestMessage(HttpMethod.Get, "/api/v1/npcs");
        npcReq304.Headers.IfNoneMatch.Add(catRes.Headers.ETag!);
        var npc304 = await client.SendAsync(npcReq304);
        Assert.Equal(HttpStatusCode.NotModified, npc304.StatusCode);
    }

    [Fact]
    public async Task AdminOps_EnforcesRoleGuards_AndSupportsFullServerManagementFlow()
    {
        var (playerClient, playerAuth) = await RegisterAsync("admTarget");
        var (adminClient, adminAuth) = await RegisterAdminAsync("admLead");
        using var _p = playerClient;
        using var _a = adminClient;

        // 1. Non-admin is forbidden on new AdminOps routes.
        Assert.Equal(HttpStatusCode.Forbidden, (await playerClient.GetAsync("/api/v1/admin/instances")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await playerClient.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await playerClient.GetAsync("/api/v1/admin/catalog/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await playerClient.GetAsync("/api/v1/admin/economy/listings")).StatusCode);

        // 2. Catalog Overview exposes frozen catalog, 30 MonsterMods, 12 RarePacks, 12 MapModifiers.
        var overview = (await adminClient.GetFromJsonAsync<AdminCatalogOverviewDto>("/api/v1/admin/catalog/overview", JsonOpts))!;
        Assert.True(overview.IsFrozen);
        Assert.True(overview.ValidationPassed);
        Assert.False(string.IsNullOrWhiteSpace(overview.ContentHash));
        Assert.Equal(30, overview.Counts.MonsterMods);
        Assert.Equal(12, overview.Counts.RarePacks);
        Assert.Equal(12, overview.Counts.MapModifiers);
        Assert.Equal(44, overview.Counts.Affixes);
        Assert.NotNull(overview.Affixes);
        Assert.Equal(44, overview.Affixes!.Count);
        Assert.Contains(overview.Affixes, a => a.Id == "AFX_ALL_RES" && !string.IsNullOrWhiteSpace(a.TierSummary));
        Assert.Contains(overview.MonsterMods, m => m.Id == "MM30" && m.RewardBonusMultiplier >= 0.6f);

        // 3. Player creates character, enters world, lists an item on marketplace.
        var ch = (await (await playerClient.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("OpsHero", "ARCANIST", SandboxLevel24: true))).Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var enter = (await (await playerClient.PostAsJsonAsync("/api/v1/instances/enter",
            new EnterInstanceRequest(ch.Id, "ch-01"))).Content.ReadFromJsonAsync<EnterWorldResponse>())!;

        var uneq = await playerClient.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/inventory/unequip",
            new UnequipSlotRequest("MainHand"));
        Assert.Equal(HttpStatusCode.OK, uneq.StatusCode);
        var bagItem = (await uneq.Content.ReadFromJsonAsync<ActionBuildResponse>())!.Build.BagItems.First();

        var listRes = await playerClient.PostAsJsonAsync(
            $"/api/v1/instances/{enter.InstanceId}/market/list",
            new CreateMarketListingRequest(bagItem.InstanceId, "CUR_SUNDERING_EMBER", 5));
        Assert.Equal(HttpStatusCode.Created, listRes.StatusCode);

        // 4. Admin inspects active instances, saves, and drains single instance.
        var instances = (await adminClient.GetFromJsonAsync<List<AdminInstanceDetailDto>>("/api/v1/admin/instances", JsonOpts))!;
        Assert.Contains(instances, i => i.InstanceId == enter.InstanceId && i.CharacterName == "OpsHero");

        var saveRes = await adminClient.PostAsync($"/api/v1/admin/instances/{enter.InstanceId}/save", null);
        Assert.Equal(HttpStatusCode.OK, saveRes.StatusCode);
        var saveBody = (await saveRes.Content.ReadFromJsonAsync<AdminActionResultDto>(JsonOpts))!;
        Assert.True(saveBody.Success);

        var drainRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/admin/instances/{enter.InstanceId}/drain",
            new AdminReasonRequestDto("Routine check"));
        Assert.Equal(HttpStatusCode.OK, drainRes.StatusCode);

        // 5. Admin inspects users, blocks self-demotion, promotes & demotes target, and kicks target.
        var users = (await adminClient.GetFromJsonAsync<List<AdminUserSummaryDto>>(
            $"/api/v1/admin/users?search={Uri.EscapeDataString(playerAuth.User.Username)}", JsonOpts))!;
        Assert.Contains(users, u => u.UserId == playerAuth.User.Id && u.CharacterCount >= 1);

        var selfDemote = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{adminAuth.User.Id}/role",
            new AdminUpdateUserRoleRequestDto("Player"));
        Assert.Equal(HttpStatusCode.BadRequest, selfDemote.StatusCode);

        var promoteRes = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{playerAuth.User.Id}/role",
            new AdminUpdateUserRoleRequestDto("Admin"));
        Assert.Equal(HttpStatusCode.OK, promoteRes.StatusCode);
        var demoteRes = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{playerAuth.User.Id}/role",
            new AdminUpdateUserRoleRequestDto("Player"));
        Assert.Equal(HttpStatusCode.OK, demoteRes.StatusCode);

        var kickRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/admin/users/{playerAuth.User.Id}/kick",
            new AdminReasonRequestDto("Session reset"));
        Assert.Equal(HttpStatusCode.OK, kickRes.StatusCode);

        // 6. Admin inspects active market listing, cancels & returns to seller stash, verifies audit filter.
        var listings = (await adminClient.GetFromJsonAsync<List<AdminMarketListingDto>>(
            "/api/v1/admin/economy/listings?status=Active", JsonOpts))!;
        var targetListing = listings.First(l => l.SellerUserId == playerAuth.User.Id);

        var cancelRes = await adminClient.PostAsync($"/api/v1/admin/economy/listings/{targetListing.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);

        var auditRows = (await adminClient.GetFromJsonAsync<List<EconomyAuditLogDto>>(
            "/api/v1/admin/economy/audit?actionType=AdminCancelListing", JsonOpts))!;
        Assert.Contains(auditRows, r => r.ReferenceId == targetListing.Id && r.ActionType == "AdminCancelListing");
    }
}
