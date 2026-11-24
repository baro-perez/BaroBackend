using System.Net;

using BaroBackend.Api.Metagame;
using BaroBackend.Api.Metagame.EndpointDtos;

namespace BaroBackend.Api.Tests;

public static class TestUtils
{
    public static string UniquePlayerName()
    {
        return "p" + Guid.NewGuid().ToString("N")[..10];
    }

    public static async Task AssertStatusAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Expected {expected} but got {(int)response.StatusCode} {response.StatusCode}.\n{body}");
        }
    }

    /// <summary>
    /// Helper
    /// </summary>
    public static async Task<PlayerDto> CreatePlayer(HttpClient client, string? name = null)
    {
        if (string.IsNullOrEmpty(name))
        {
            name = UniquePlayerName();
        }

        using var playerResponse = await client.PostAsJsonAsync(
            PlayerEndpoints.FullCreatePlayerRoute,
            RequestDto.Create(Guid.CreateVersion7(), new CreatePlayerDto(name)));
        var player = await playerResponse.Content.ReadFromJsonAsync<PlayerDto>();
        Assert.NotNull(player);
        return player;
    }

    /// <summary>
    /// Helper
    /// </summary>
    public static async Task GrantCostToPlayer(HttpClient client, PlayerDto player, Domain.Metagame.Data.Cost? cost)
    {
        Assert.NotNull(cost);
        foreach (var resource in cost.Resources)
        {
            using var response = await client.PostAsJsonAsync(
                PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id),
                RequestDto.Create(Guid.CreateVersion7(), new ResourceAndAmountDto(resource.ResourceId, resource.Amount)));
        }
    }
}
