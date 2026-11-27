using System.Net;
using System.Numerics;
using System.Security.Cryptography;

using BaroBackend.Api.Metagame;
using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Domain.Metagame;
using BaroBackend.Domain.Metagame.Data.Catalog;
using BaroBackend.Infrastructure.Catalog;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BaroBackend.Api.Tests;

[Collection("api")]
public sealed class PlayerHeroEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();
    private readonly IHeroCatalog? heroCatalog = (factory.Services.GetService(typeof(IHeroCatalogProvider)) as IHeroCatalogProvider)?.GetObject();
    private readonly IResourceCatalog? resourceCatalog = (factory.Services.GetService(typeof(IResourceCatalogProvider)) as IResourceCatalogProvider)?.GetObject();

    private const string Hero1Id = "hero1";
    private const string CurrencyA = "currency_a";

    private async Task GrantHero(PlayerDto player, string heroId, int level = 1,
        bool usePessimisticConcurrency = false)
    {
        using var response = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerHeroesDevUnlockOneRoute(player.Id, usePessimisticConcurrency),
                new PlayerHeroDto(heroId, level),
                TestUtils.CreateIdempotentKeyHeaders());
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostDevUnlockHero_ExistingHero_HeroIsCreatedAtLocation(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);

        using var heroResponse = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerHeroesDevUnlockOneRoute(player.Id, usePessimisticConcurrency),
            new PlayerHeroDto(Hero1Id, 2),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.Created);
        var location = heroResponse.Headers.Location;
        Assert.NotNull(location);
        using var result = await client.GetAsync(location);
        var playerHero = await result.Content.ReadFromJsonAsync<PlayerHeroDto>();
        Assert.NotNull(playerHero);
        Assert.Equal(Hero1Id, playerHero.HeroId);
        Assert.Equal(2, playerHero.Level);
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostDevUnlockHero_NonExistingHero_Throws(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);

        const string NotHero1Id = "not_" + Hero1Id;
        var heroResponse = await client.PostAsJsonAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerHeroesDevUnlockOneRoute(player.Id, usePessimisticConcurrency),
            new PlayerHeroDto(NotHero1Id, 2),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostBuyUnlockHero_WithResources_HeroIsCreatedAtLocation(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);

        // Grant unlock cost
        Assert.NotNull(heroCatalog);
        var cost = heroCatalog.GetHeroById(Hero1Id)?.GetUnlockCost();
        Assert.NotNull(cost);
        await TestUtils.GrantCostToPlayer(client, player, cost, usePessimisticConcurrency);

        using var heroResponse = await client.PostAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBuyUnlockHeroRoute(player.Id, Hero1Id, usePessimisticConcurrency),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.Created);

        var location = heroResponse.Headers.Location;
        Assert.NotNull(location);
        using var result = await client.GetAsync(location);
        var playerHero = await result.Content.ReadFromJsonAsync<PlayerHeroDto>();
        Assert.NotNull(playerHero);
        Assert.Equal(Hero1Id, playerHero.HeroId);
        Assert.Equal(1, playerHero.Level);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();

        var ledgerChanges = await db.LedgerEntries
            .Where(e => e.Reason == Player.GetLedgerReasonBuyUnlockHero(Hero1Id))
            .Where(e => e.PlayerId == player.Id)
            .ToArrayAsync();
        BaroBackend.Domain.Tests.TestUtils.VerifyBuyHeroLedger(cost, Hero1Id, ledgerChanges);
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostBuyUnlockHero_WithoutResources_Fails(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);
        using var heroResponse = await client.PostAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBuyUnlockHeroRoute(player.Id, Hero1Id, usePessimisticConcurrency),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.UnprocessableContent);
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostLevelUpHero_WithResources_Succeeds(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);
        const int currentLevel = 3;
        await GrantHero(player, Hero1Id, currentLevel);

        // Grant level up cost
        Assert.NotNull(heroCatalog);
        var cost = heroCatalog?.GetHeroById(Hero1Id)?.GetLevelUpCost(currentLevel);
        Assert.NotNull(cost);
        await TestUtils.GrantCostToPlayer(client, player, cost, usePessimisticConcurrency);

        using var heroResponse = await client.PostAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBuyLevelUpHeroRoute(player.Id, Hero1Id, usePessimisticConcurrency),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.OK);

        using var result = await client.GetAsync(PlayerEndpoints.ResolvePlayerHeroRoute(player.Id, Hero1Id));
        var playerHero = await result.Content.ReadFromJsonAsync<PlayerHeroDto>();
        Assert.NotNull(playerHero);
        Assert.Equal(Hero1Id, playerHero.HeroId);
        Assert.Equal(currentLevel + 1, playerHero.Level);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaroDbContext>();

        var ledgerChanges = await db.LedgerEntries
            .Where(e => e.Reason == Player.GetLedgerReasonBuyLevelUpHero(Hero1Id))
            .Where(e => e.PlayerId == player.Id)
            .ToArrayAsync();
        BaroBackend.Domain.Tests.TestUtils.VerifyBuyHeroLedger(cost, Hero1Id, ledgerChanges, currentLevel + 1);
    }

    [Theory]
    [InlineData(true), InlineData(false)]
    public async Task PostBuyLevelUpHero_WithoutResources_Fails(bool usePessimisticConcurrency)
    {
        var player = await TestUtils.CreatePlayer(client);
        const int currentLevel = 3;
        await GrantHero(player, Hero1Id, currentLevel);

        // Grant unlock cost instead of level up cost, which is lower
        Assert.NotNull(heroCatalog);
        var cost = heroCatalog?.GetHeroById(Hero1Id)?.GetUnlockCost();
        await TestUtils.GrantCostToPlayer(client, player, cost, usePessimisticConcurrency);

        using var heroResponse = await client.PostAsyncWithHeaders(
            PlayerEndpoints.ResolvePlayerBuyLevelUpHeroRoute(player.Id, Hero1Id, usePessimisticConcurrency),
            TestUtils.CreateIdempotentKeyHeaders());
        await TestUtils.AssertStatusAsync(heroResponse, HttpStatusCode.UnprocessableContent);
    }

    [Fact]
    public async Task PostLevelUpHero_ConcurrentLevelUpDeterministic_Throws()
    {
        var player = await TestUtils.CreatePlayer(client);
        const int currentLevel = 3;
        await GrantHero(player, Hero1Id, currentLevel);

        // Grant level up cost
        Assert.NotNull(heroCatalog);
        Assert.NotNull(resourceCatalog);
        var cost = heroCatalog.GetHeroById(Hero1Id)?.GetLevelUpCost(currentLevel);
        await TestUtils.GrantCostToPlayer(client, player, cost);

        using var scopeA = factory.Services.CreateScope();
        using var scopeB = factory.Services.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<BaroDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<BaroDbContext>();

        var playerA = await dbA.Players.FirstOrDefaultAsync(p => p.Id == player.Id);
        var playerB = await dbB.Players.FirstOrDefaultAsync(p => p.Id == player.Id);
        Assert.NotNull(playerA);
        Assert.NotNull(playerB);

        var now = new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero);

        // First operation succeeds
        playerA.BuyLevelUpHero(Hero1Id, heroCatalog, resourceCatalog, now);
        await dbA.SaveChangesAsync();
        playerB.BuyLevelUpHero(Hero1Id, heroCatalog, resourceCatalog, now);

        // Assert
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => dbB.SaveChangesAsync());
    }

    [Theory]
    [InlineData(5, 30)]
    public async Task PostLevelUpHero_ConcurrentLevelUp_Throws(int loops, int concurrentTasks)
    {
        for (int i = 0; i < loops; ++i)
        {
            await PostLevelUpHero_ConcurrentLevelUp_Throws_Implementation(concurrentTasks);
        }
    }

    private async Task PostLevelUpHero_ConcurrentLevelUp_Throws_Implementation(int concurrentTasks)
    {
        var player = await TestUtils.CreatePlayer(client);
        const int currentLevel = 3;
        await GrantHero(player, Hero1Id, currentLevel);

        // Grant level up cost
        Assert.NotNull(heroCatalog);
        var cost = heroCatalog?.GetHeroById(Hero1Id)?.GetLevelUpCost(currentLevel);
        await TestUtils.GrantCostToPlayer(client, player, cost);

        var levelUpUri = PlayerEndpoints.ResolvePlayerBuyLevelUpHeroRoute(player.Id, Hero1Id);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, concurrentTasks).Select(
            async _ => 
            {
                await gate.Task;
                return await client.PostAsyncWithHeaders(levelUpUri,
                    TestUtils.CreateIdempotentKeyHeaders());
            })
            .ToList();
        gate.SetResult();
        var responses = await Task.WhenAll(tasks);
        Assert.Equal(1, responses.Count(a => a.StatusCode == HttpStatusCode.OK));

        foreach(var r in responses)
        {
            r.Dispose();
        }
    }
}
