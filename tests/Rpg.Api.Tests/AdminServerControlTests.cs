using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Rpg.Api.Auth;
using Rpg.Api.Endpoints;
using Rpg.Api.Services;
using Rpg.Application.Contracts;
using Xunit;

namespace Rpg.Api.Tests;

public sealed class AdminServerControlTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;

    public AdminServerControlTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task StopAndStartServer_EnforcesMaintenanceMode_AndDrainsActiveInstances()
    {
        string suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create regular player and enter world so an active instance exists
        var playerClient = _factory.CreateClient();
        var playerReg = await playerClient.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest($"plr_{suffix}", $"plr_{suffix}@example.com", "StrongPass!123"));
        Assert.Equal(HttpStatusCode.Created, playerReg.StatusCode);
        var playerAuth = (await playerReg.Content.ReadFromJsonAsync<AuthResponse>())!;
        playerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", playerAuth.AccessToken);

        // Non-admin cannot stop server
        var forbiddenRes = await playerClient.PostAsJsonAsync("/api/v1/admin/server/stop", new ServerStopRequestDto("nope", true));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        var ch = (await (await playerClient.PostAsJsonAsync("/api/v1/characters",
            new CreateCharacterRequest("MaintHero", "ASHWALKER_MALE"))).Content.ReadFromJsonAsync<CharacterSummaryDto>())!;
        var enterRes = await playerClient.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(ch.Id, "ch-01"));
        Assert.Equal(HttpStatusCode.OK, enterRes.StatusCode);

        // 2. Register and promote admin, then re-login for Admin JWT
        var adminClient = _factory.CreateClient();
        string adminUser = $"adm_{suffix}";
        string adminPass = "StrongPass!123";
        var adminReg = await adminClient.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(adminUser, $"{adminUser}@example.com", adminPass));
        Assert.Equal(HttpStatusCode.Created, adminReg.StatusCode);
        var adminRegAuth = (await adminReg.Content.ReadFromJsonAsync<AuthResponse>())!;
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminRegAuth.AccessToken);

        var promoteRes = await adminClient.PostAsync("/api/v1/admin/dev/promote-self", null);
        Assert.Equal(HttpStatusCode.OK, promoteRes.StatusCode);

        var adminLogin = await adminClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(adminUser, adminPass));
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = (await adminLogin.Content.ReadFromJsonAsync<AuthResponse>())!;
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);

        try
        {
            // 3. Stop server for maintenance with drainInstances = true
            var stopRes = await adminClient.PostAsJsonAsync(
                "/api/v1/admin/server/stop",
                new ServerStopRequestDto("Patch deploy", DrainInstances: true));
            Assert.Equal(HttpStatusCode.OK, stopRes.StatusCode);
            var stopBody = (await stopRes.Content.ReadFromJsonAsync<ServerControlActionResponseDto>())!;
            Assert.False(stopBody.Server.IsAcceptingPlayers);
            Assert.Equal("Maintenance", stopBody.Server.Status);
            Assert.Equal("Patch deploy", stopBody.Server.Reason);
            Assert.True(stopBody.DrainedInstances >= 1);

            // Public status endpoint reports Maintenance
            var pubStatus = await playerClient.GetFromJsonAsync<ServerStatusDto>("/api/v1/server/status");
            Assert.NotNull(pubStatus);
            Assert.False(pubStatus!.IsAcceptingPlayers);
            Assert.Equal("Maintenance", pubStatus.Status);

            // Regular player is blocked with 503 on characters & instance enter
            var blockedChars = await playerClient.GetAsync("/api/v1/characters");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, blockedChars.StatusCode);
            var blockedEnter = await playerClient.PostAsJsonAsync("/api/v1/instances/enter", new EnterInstanceRequest(ch.Id, "ch-01"));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, blockedEnter.StatusCode);

            // Admin remains able to query admin status
            var adminStatusRes = await adminClient.GetAsync("/api/v1/admin/server/status");
            Assert.Equal(HttpStatusCode.OK, adminStatusRes.StatusCode);
        }
        finally
        {
            // 4. Always restore server to Online so sibling tests are never impacted
            var startRes = await adminClient.PostAsync("/api/v1/admin/server/start", null);
            Assert.Equal(HttpStatusCode.OK, startRes.StatusCode);
            var startBody = (await startRes.Content.ReadFromJsonAsync<ServerControlActionResponseDto>())!;
            Assert.True(startBody.Server.IsAcceptingPlayers);
            Assert.Equal("Online", startBody.Server.Status);
        }

        // Regular player can access characters again after restart
        var restoredChars = await playerClient.GetAsync("/api/v1/characters");
        Assert.Equal(HttpStatusCode.OK, restoredChars.StatusCode);
    }
}
