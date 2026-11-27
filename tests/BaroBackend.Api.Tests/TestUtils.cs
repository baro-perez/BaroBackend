using System.Net;

using BaroBackend.Api.Idempotency;
using BaroBackend.Api.Metagame;
using BaroBackend.Api.Metagame.EndpointDtos;

namespace BaroBackend.Api.Tests;

public static class TestUtils
{

    public static Dictionary<string, string> CreateIdempotentKeyHeaders()
    {
        return new() { [IdempotencyHelpers.IdempotentKey] = Guid.CreateVersion7().ToString() };
    }

    public static async Task<HttpResponseMessage> PostAsyncWithHeaders(
        this HttpClient client,
        string route,
        Dictionary<string, string> headers)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, route);

        foreach (var kv in headers)
        {
            request.Headers.Add(kv.Key, kv.Value);
        }

        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> PostAsJsonAsyncWithHeaders(
        this HttpClient client,
        string route, object body, 
        Dictionary<string, string> headers)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, route)
        {
            Content = JsonContent.Create(body),
        };

        foreach (var kv in headers)
        {
            request.Headers.Add(kv.Key, kv.Value);
        }

        return await client.SendAsync(request);
    }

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

        using var playerResponse = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute,
            new CreatePlayerDto(name),
            CreateIdempotentKeyHeaders());
        var player = await playerResponse.Content.ReadFromJsonAsync<PlayerDto>();
        Assert.NotNull(player);
        return player;
    }

    /// <summary>
    /// Helper
    /// </summary>
    public static async Task GrantCostToPlayer(HttpClient client, PlayerDto player, 
        Domain.Metagame.Data.Cost? cost, bool usePessimisticConcurrency = false)
    {
        Assert.NotNull(cost);
        foreach (var resource in cost.Resources)
        {
            using var response = await client.PostAsJsonAsyncWithHeaders(
                PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrency),
                new ResourceAndAmountDto(resource.ResourceId, resource.Amount),
                CreateIdempotentKeyHeaders());
        }
    }
}
