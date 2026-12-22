using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Rpg.Api.Auth;
using Rpg.Api.Services;

namespace Rpg.Api.Endpoints;

public static class CharacterEndpoints
{
    public static RouteGroupBuilder MapCharacterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/characters")
            .WithTags("Characters")
            .RequireAuthorization()
            .RequireRateLimiting("api");

        group.MapGet("/", async (
            ClaimsPrincipal user,
            CharacterPersistenceService service,
            CancellationToken ct) =>
        {
            var userId = user.GetRequiredUserId();
            var list = await service.ListCharactersAsync(userId, ct);
            return Results.Ok(list);
        })
        .Produces<IReadOnlyList<CharacterSummaryDto>>(200);

        group.MapPost("/", async (
            ClaimsPrincipal user,
            [FromBody] CreateCharacterRequest req,
            CharacterPersistenceService service,
            CancellationToken ct) =>
        {
            var userId = user.GetRequiredUserId();
            var res = await service.CreateCharacterAsync(userId, req, ct);
            return res.Success
                ? Results.Created($"/api/v1/characters/{res.Value!.Id}", res.Value)
                : Results.Problem(title: "Character creation failed", detail: res.ErrorMessage, statusCode: res.StatusCode);
        })
        .Produces<CharacterSummaryDto>(201)
        .ProducesProblem(400)
        .ProducesProblem(409);

        group.MapDelete("/{characterId:guid}", async (
            Guid characterId,
            ClaimsPrincipal user,
            CharacterPersistenceService service,
            GameInstanceManager instances,
            CancellationToken ct) =>
        {
            var userId = user.GetRequiredUserId();
            var ownership = await service.VerifyOwnershipAsync(userId, characterId, ct);
            if (!ownership.Success)
                return Results.Problem(title: "Delete failed", detail: ownership.ErrorMessage, statusCode: ownership.StatusCode);

            await instances.EvictCharacterIfActiveAsync(characterId, saveBeforeEvict: false, ct);
            var res = await service.DeleteCharacterAsync(userId, characterId, ct);
            return res.Success
                ? Results.NoContent()
                : Results.Problem(title: "Delete failed", detail: res.ErrorMessage, statusCode: res.StatusCode);
        })
        .Produces(204)
        .ProducesProblem(403)
        .ProducesProblem(404);

        return group;
    }
}
