using System.Net;

using BaroBackend.Api.Metagame;
using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BaroBackend.Api.Tests;

[Collection("api")]
public sealed class PlayerEndpointsTests(ApiFactory factory)
{
    private const string CurrencyA = "currency_a";

    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task PostPlayer_NewPlayer_ReturnsPlayerAndCanBeFetched()
    {
        var name = TestUtils.UniquePlayerName();
        using var response = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute,
            new CreatePlayerDto(name),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(response, HttpStatusCode.Created);

        var location = response.Headers.Location;
        Assert.NotNull(location);
        using var result = await client.GetAsync(location);
        var response2 = await result.Content.ReadFromJsonAsync<PlayerDto>();
        Assert.NotNull(response2);
        Assert.Equal(name, response2.Name);
    }

    [Fact]
    public async Task PostPlayer_NewPlayer_ShortNameRejected()
    {
        var name = "bo";
        using var response = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute, 
            new CreatePlayerDto(name),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostPlayer_NewPlayer_LongNameRejected()
    {
        var name = "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF";
        using var response = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute,
            new CreatePlayerDto(name),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("ana", "ana")]
    [InlineData("bob", "Bob")]
    [InlineData("car", "CAR")]
    public async Task PostPlayer_DuplicatePlayer_Fails(string name1, string name2)
    {
        using var response1 = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute,
            new CreatePlayerDto(name1),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(response1, HttpStatusCode.Created);
        using var response2 = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.FullCreatePlayerRoute,
            new CreatePlayerDto(name2),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(response2, HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostModifications_SingleCurrencyToManyPlayers_AreDifferent(bool usePessimisticConcurrence)
    {
        var player1 = await TestUtils.CreatePlayer(client);
        var player2 = await TestUtils.CreatePlayer(client);

        using var responseModifyPlayer1 = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player1.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, 100),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyPlayer1, HttpStatusCode.OK);

        using var responseModifyPlayer2 = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player2.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, 50),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyPlayer2, HttpStatusCode.OK);

        var resourceAmounts1 = await client.GetFromJsonAsync<ResourceAndAmountDto[]>(
            PlayerEndpoints.ResolvePlayerBalancesRoute(player1.Id));
        Assert.NotNull(resourceAmounts1);

        var resourceAmounts2 = await client.GetFromJsonAsync<ResourceAndAmountDto[]>(
            PlayerEndpoints.ResolvePlayerBalancesRoute(player2.Id));
        Assert.NotNull(resourceAmounts2);

        var currency1 = resourceAmounts1.FirstOrDefault(r => r.ResourceId == CurrencyA);
        var currency2 = resourceAmounts1.FirstOrDefault(r => r.ResourceId == CurrencyA);
        Assert.NotNull(currency1);
        Assert.NotNull(currency2);
        Assert.Equal(100, currency1.Amount);
        Assert.Equal(100, currency2.Amount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostModifications_SingleCurrency_CanBeRetrievedBack(bool usePessimisticConcurrence)
    {
        var amount = 100;
        var player = await TestUtils.CreatePlayer(client);

        using var responseModify = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, amount),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModify, HttpStatusCode.OK);

        var resourceAmounts = await client.GetFromJsonAsync<ResourceAndAmountDto[]>(
            PlayerEndpoints.ResolvePlayerBalancesRoute(player.Id));
        Assert.NotNull(resourceAmounts);

        var currency = resourceAmounts.FirstOrDefault(r => r.ResourceId == CurrencyA);
        Assert.NotNull(currency);
        Assert.Equal(amount, currency.Amount);
    }

    [Theory]
    [InlineData(50, 25, true)]
    [InlineData(100, 200, true)]
    [InlineData(100, -50, true)]
    [InlineData(50, 25, false)]
    [InlineData(100, 200, false)]
    [InlineData(100, -50, false)]
    public async Task PostModifications_SingleCurrency_Accumulates(long a, long b, bool usePessimisticConcurrence)
    {
        var expected = a + b;
        var player = await TestUtils.CreatePlayer(client);

        using var responseModifyA = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, a),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyA, HttpStatusCode.OK);

        using var responseModifyB = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id),
            new ResourceAndAmountDto(CurrencyA, b),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyB, HttpStatusCode.OK);

        var resourceAmounts = await client.GetFromJsonAsync<ResourceAndAmountDto[]>(
            PlayerEndpoints.ResolvePlayerBalancesRoute(player.Id));
        Assert.NotNull(resourceAmounts);

        var currency = resourceAmounts.FirstOrDefault(r => r.ResourceId == CurrencyA);
        Assert.NotNull(currency);
        Assert.Equal(expected, currency.Amount);
    }

    [Theory]
    [InlineData(50, 75, true)]
    [InlineData(100, 200, true)]
    [InlineData(50, 75, false)]
    [InlineData(100, 200, false)]
    public async Task PostModifications_SingleCurrency_CantRemoveMoreThanYouHave(long a, long b, bool usePessimisticConcurrence)
    {
        Assert.True(b > a, "b > a");
        var player = await TestUtils.CreatePlayer(client);

        using var responseModifyA = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, a),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyA, HttpStatusCode.OK);

        using var responseModifyB = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, -b),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(responseModifyB, HttpStatusCode.BadRequest);

        var resourceAmounts = await client.GetFromJsonAsync<ResourceAndAmountDto[]>(
            PlayerEndpoints.ResolvePlayerBalancesRoute(player.Id));
        Assert.NotNull(resourceAmounts);

        var currency = resourceAmounts.FirstOrDefault(r => r.ResourceId == CurrencyA);
        Assert.NotNull(currency);
        Assert.Equal(a, currency.Amount);
    }

    [Theory]
    [InlineData(50, 75, 100, 125, 150, true)]
    [InlineData(100, 200, 300, 400, 500, true)]
    [InlineData(100, -20, 30, -40, -50, true)]
    [InlineData(50, 75, 100, 125, 150, false)]
    [InlineData(100, 200, 300, 400, 500, false)]
    [InlineData(100, -20, 30, -40, -50, false)]
    public async Task PostModifications_SingleCurrency_LedgerIsConsistent(
        long a, long b, long c, long d, long e, bool usePessimisticConcurrence)
    {
        var expected = a + b + c + d + e;
        var player = await TestUtils.CreatePlayer(client);

        foreach (var v in new[] { a, b, c, d, e })
        {
            using var responseModify = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBalanceDevModifyRoute(player.Id, usePessimisticConcurrence),
            new ResourceAndAmountDto(CurrencyA, v),
            TestUtils.CreateIdempotentKeyHeaders());
            await TestUtils.AssertStatusAsync(responseModify, HttpStatusCode.OK);
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();

        var sum = await db.LedgerEntries
            .Where(e => e.PlayerId == player.Id)
            .Select(e => e.Delta)
            .SumAsync();
        Assert.Equal(expected, sum);

        var lastEntry = await db.LedgerEntries
            .OrderBy(e => e.CreatedAt)
            .LastOrDefaultAsync();
        Assert.Equal(expected, lastEntry?.BalanceAfter);
    }
}
