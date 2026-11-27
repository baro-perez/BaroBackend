using BaroBackend.Api.Idempotency;
using BaroBackend.Api.Metagame.EndpointDtos;
using BaroBackend.Domain.Metagame;
using BaroBackend.Infrastructure.Catalog;
using BaroBackend.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Npgsql;

namespace BaroBackend.Api.Metagame;

public static class PlayerEndpoints
{
    public const string BasePath = "/players";
    public const string FullCreatePlayerRoute = BasePath + "/";
    public const string PlayerIdParameter = "{playerId:guid}";
    public const string GetPlayerRoute = "/" + PlayerIdParameter;

    public const string BalanceSuffix = "/balances";
    public const string GetBalancesRoute = GetPlayerRoute + BalanceSuffix;
    public const string ResourceIdParameter = "{resourceId:minlength(1)}";
    public const string GetBalanceRoute = GetBalancesRoute + "/" + ResourceIdParameter;
    public const string DevModifySuffix = "/dev-modify";

    public const string HeroesSuffix = "/heroes";
    public const string GetHeroesRoute = GetPlayerRoute + HeroesSuffix;
    public const string HeroIdParameter = "{heroId:minlength(1)}";
    public const string GetHeroRoute = GetHeroesRoute + "/" + HeroIdParameter;
    public const string UnlockSuffix = "/unlock";
    public const string GetUnlockHeroRoute = GetHeroRoute + UnlockSuffix;
    public const string LevelUpSuffix = "/level-up";
    public const string GetLevelUpHeroRoute = GetHeroRoute + LevelUpSuffix;
    public const string DevUnlockOneSuffix = "/dev-unlock";
    public const string DevUnlockAllSuffix = "/dev-unlockall";

    public const string DevToolContext = "dev_tool";
    public const string PessimisticConcurrencySuffix = "-pessimistic";

    #region ResolveXRoute

    public static string ResolvePlayerRoute(Guid playerId)
    {
        return ResolvePlayerRoute(playerId.ToString());
    }
    public static string ResolvePlayerRoute(string playerId)
    {
        return $"{BasePath}/{playerId}";
    }
    public static string ResolvePlayerBalancesRoute(Guid playerId)
    {
        return ResolvePlayerBalancesRoute(playerId.ToString());
    }

    public static string ResolvePlayerBalancesRoute(string playerId)
    {
        return $"{ResolvePlayerRoute(playerId)}{BalanceSuffix}";
    }

    public static string ResolvePlayerBalanceRoute(Guid playerId, string resourceId)
    {
        return ResolvePlayerBalanceRoute(playerId.ToString(), resourceId);
    }

    public static string ResolvePlayerBalanceRoute(string playerId, string resourceId)
    {
        return $"{ResolvePlayerBalancesRoute(playerId)}/{resourceId}";
    }

    public static string ResolvePlayerHeroesRoute(Guid playerId)
    {
        return ResolvePlayerHeroesRoute(playerId.ToString());
    }
    public static string ResolvePlayerHeroesRoute(string playerId)
    {
        return $"{ResolvePlayerRoute(playerId)}{HeroesSuffix}";
    }


    public static string ResolvePlayerHeroRoute(Guid playerId, string heroId)
    {
        return ResolvePlayerHeroRoute(playerId.ToString(), heroId);
    }
    public static string ResolvePlayerHeroRoute(string playerId, string heroId)
    {
        return $"{ResolvePlayerHeroesRoute(playerId)}/{heroId}";
    }

    public static string ResolvePlayerBuyUnlockHeroRoute(Guid playerId, string heroId, bool usePessimisticConcurrency = false)
    {
        return ResolvePlayerBuyUnlockHeroRoute(playerId.ToString(), heroId, usePessimisticConcurrency);
    }
    public static string ResolvePlayerBuyUnlockHeroRoute(string playerId, string heroId, bool usePessimisticConcurrency = false)
    {
        var pessimisticSuffix = usePessimisticConcurrency ? PessimisticConcurrencySuffix : string.Empty;
        return $"{ResolvePlayerHeroRoute(playerId, heroId)}{UnlockSuffix}{pessimisticSuffix}";
    }

    public static string ResolvePlayerBuyLevelUpHeroRoute(Guid playerId, string heroId, bool usePessimisticConcurrency = false)
    {
        return ResolvePlayerBuyLevelUpHeroRoute(playerId.ToString(), heroId, usePessimisticConcurrency);
    }
    public static string ResolvePlayerBuyLevelUpHeroRoute(string playerId, string heroId, bool usePessimisticConcurrency = false)
    {
        var pessimisticSuffix = usePessimisticConcurrency ? PessimisticConcurrencySuffix : string.Empty;
        return $"{ResolvePlayerHeroRoute(playerId, heroId)}{LevelUpSuffix}{pessimisticSuffix}";
    }

    public static string ResolvePlayerBalanceDevModifyRoute(Guid playerId, bool usePessimisticConcurrency = false)
    {
        return ResolvePlayerBalanceDevModifyRoute(playerId.ToString(), usePessimisticConcurrency);
    }
    public static string ResolvePlayerBalanceDevModifyRoute(string playerId, bool usePessimisticConcurrency = false)
    {
        var pessimisticSuffix = usePessimisticConcurrency ? PessimisticConcurrencySuffix : string.Empty;
        return $"{ResolvePlayerRoute(playerId)}{BalanceSuffix}{DevModifySuffix}{pessimisticSuffix}";
    }

    public static string ResolvePlayerHeroesDevUnlockAllRoute(Guid playerId, bool usePessimisticConcurrency = false)
    {
        return ResolvePlayerHeroesDevUnlockAllRoute(playerId.ToString(), usePessimisticConcurrency);
    }
    public static string ResolvePlayerHeroesDevUnlockAllRoute(string playerId, bool usePessimisticConcurrency = false)
    {
        var pessimisticSuffix = usePessimisticConcurrency ? PessimisticConcurrencySuffix : string.Empty;
        return $"{ResolvePlayerHeroesRoute(playerId)}{DevUnlockAllSuffix}{pessimisticSuffix}";
    }

    public static string ResolvePlayerHeroesDevUnlockOneRoute(Guid playerId, bool usePessimisticConcurrency = false)
    {
        return ResolvePlayerHeroesDevUnlockOneRoute(playerId.ToString(), usePessimisticConcurrency);
    }
    public static string ResolvePlayerHeroesDevUnlockOneRoute(string playerId, bool usePessimisticConcurrency = false)
    {
        var pessimisticSuffix = usePessimisticConcurrency ? PessimisticConcurrencySuffix : string.Empty;
        return $"{ResolvePlayerHeroesRoute(playerId)}{DevUnlockOneSuffix}{pessimisticSuffix}";
    }

    #endregion

    public static void MapPlayerEndpoints(
        IEndpointRouteBuilder app,
        IWebHostEnvironment environment,
        ConfigurationManager configuration)
    {
        var group = app.MapGroup(BasePath).WithTags("Players");

        group.MapGet(GetPlayerRoute, GetPlayer).WithName(nameof(GetPlayerRoute));
        group.MapPost("/", CreatePlayer);

        group.MapGet(GetBalancesRoute, GetPlayerBalances).WithName(nameof(GetBalancesRoute));
        group.MapGet(GetBalanceRoute, GetPlayerBalance).WithName(nameof(GetBalanceRoute));

        group.MapGet(GetHeroesRoute, GetPlayerHeroes).WithName(nameof(GetHeroesRoute));
        group.MapGet(GetHeroRoute, GetPlayerHero).WithName(nameof(GetHeroRoute));

        var isTest = bool.TryParse(configuration["App:IsTest"], out var b1) && b1;
        var usePessimisticConcurrency = isTest || 
            (bool.TryParse(configuration["App:UsePessimisticConcurrency"], out var b2) && b2);

        if (isTest || !usePessimisticConcurrency)
        {
            group.MapPost(GetUnlockHeroRoute, UnlockHero).WithName(nameof(GetUnlockHeroRoute));
            group.MapPost(GetLevelUpHeroRoute, LevelUpHero).WithName(nameof(GetLevelUpHeroRoute));
        }

        var pessimisticSuffix = !isTest ? string.Empty : PessimisticConcurrencySuffix;

        if (isTest || usePessimisticConcurrency)
        {
            group.MapPost(GetUnlockHeroRoute + PessimisticConcurrencySuffix, UnlockHeroPessimistic);
            group.MapPost(GetLevelUpHeroRoute + PessimisticConcurrencySuffix, LevelUpHeroPessimistic);
        }


        if (isTest || environment.IsDevelopment())
        {
            if (isTest || !usePessimisticConcurrency)
            {
                group.MapPost(GetBalancesRoute + DevModifySuffix, DevModifyResourceByDelta);
                group.MapPost(GetHeroesRoute + DevUnlockOneSuffix, DevUnlockOneHero);
                group.MapPost(GetHeroesRoute + DevUnlockAllSuffix, DevUnlockAllHeroes);
            }

            if (isTest || usePessimisticConcurrency)
            {
                group.MapPost(GetBalancesRoute + DevModifySuffix+ PessimisticConcurrencySuffix, 
                    DevModifyResourceByDeltaPessimistic);
                group.MapPost(GetHeroesRoute + DevUnlockOneSuffix+ PessimisticConcurrencySuffix, 
                    DevUnlockOneHeroPessimistic);
                group.MapPost(GetHeroesRoute + DevUnlockAllSuffix + PessimisticConcurrencySuffix, 
                    DevUnlockAllHeroesPessimistic);
            }
        }
    }

    private static async Task<IResult> GetPlayer(
        [FromRoute] Guid playerId,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        var player = await db.Players.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);
        return player != null ?
            Results.Ok(PlayerDto.From(player)) :
            Results.NotFound($"Player {playerId} doesn't exist");
    }

    private static async Task<IResult> CreatePlayer(
        [FromBody] CreatePlayerDto request,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] TimeProvider time,
        [FromServices] LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (request is null)
        {
            throw new ApiException(ApiErrorCode.RequestDataIsNull, "Request data is null");
        }

        var now = time.GetUtcNow();
        var newPlayer = Player.Create(request.Name, now);

        var context = IdempotencyContext.Create(
            db, idempotentKey, newPlayer.Id, request, nameof(CreatePlayer), null);
        var prevResult = await context.FindPreviousOperation(ct);
        if (prevResult is not null)
        {
            return prevResult;
        }

        await db.Players.AddAsync(newPlayer, ct);

        try
        {
            return (await IdempotencyHelpers.SaveDbCreated(
                now, context, linkGenerator, httpContext,
                PlayerDto.From(newPlayer),
                nameof(GetPlayerRoute),
                new { playerId = newPlayer.Id },
                ct)).Result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ApiException(
                ApiErrorCode.PlayerNameNotUnique,
                $"A player named '{request.Name}' already exists.",
                System.Net.HttpStatusCode.Conflict);
        }
    }

    private static async Task<IResult> GetPlayerBalance(
        [FromRoute] Guid playerId,
        [FromRoute] string resourceId,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (player is null)
        {
            throw new ApiException(ApiErrorCode.PlayerNotFound, $"Player {playerId} doesn't exist");
        }

        var balance = player.Balances
            .FirstOrDefault(h => h.ResourceId == resourceId);
        return Results.Ok(
            balance is null ? new(resourceId, 0) :
            ResourceAndAmountDto.From(balance));
    }

    private static async Task<IResult> GetPlayerBalances(
        [FromRoute] Guid playerId,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (player is null)
        {
            throw new ApiException(ApiErrorCode.PlayerNotFound, $"Player {playerId} doesn't exist");
        }

        var balances = player.Balances
            .Select(ResourceAndAmountDto.From)
            .ToArray();

        return Results.Ok(balances);
    }

    private static async Task<IResult> GetPlayerHero(
        [FromRoute] Guid playerId,
        [FromRoute] string heroId,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (player is null)
        {
            throw new ApiException(ApiErrorCode.PlayerNotFound, $"Player {playerId} doesn't exist");
        }

        var hero = player.Heroes
            .FirstOrDefault(h => h.HeroId == heroId);

        if (hero is null)
        {
            throw new ApiException(ApiErrorCode.PlayerHeroNotFound, $"Player doesn't have hero '{heroId}'.");
        }

        return Results.Ok(PlayerHeroDto.From(hero));
    }

    private static async Task<IResult> GetPlayerHeroes(
        [FromRoute] Guid playerId,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (player is null)
        {
            throw new ApiException(ApiErrorCode.PlayerNotFound, $"Player {playerId} doesn't exist");
        }

        var heroes = player.Heroes
            .Select(PlayerHeroDto.From)
            .ToArray();

        return Results.Ok(heroes);
    }

    private static Task<IResult> DevModifyResourceByDelta(
        [FromRoute] Guid playerId,
        [FromBody] ResourceAndAmountDto request,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        CancellationToken ct)
    {
        return DevModifyResourceByDeltaImplementation(
            playerId, request, idempotentKey,
            db, resourceCatalogProvider, time,
            usePessimisticConcurrency: false,
            ct);
    }

    private static Task<IResult> DevModifyResourceByDeltaPessimistic(
        [FromRoute] Guid playerId,
        [FromBody] ResourceAndAmountDto request,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        CancellationToken ct)
    {
        return DevModifyResourceByDeltaImplementation(
            playerId, request, idempotentKey,
            db, resourceCatalogProvider, time,
            usePessimisticConcurrency: true,
            ct);
    }


    private static async Task<IResult> DevModifyResourceByDeltaImplementation(
        Guid playerId,
        ResourceAndAmountDto request,
        Guid idempotentKey,
        BaroDbContext db,
        IResourceCatalogProvider resourceCatalogProvider,
        TimeProvider time,
        bool usePessimisticConcurrency,
        CancellationToken ct)
    {
        if (request is null)
        {
            throw new ApiException(ApiErrorCode.RequestDataIsNull, "Request data is null");
        }

        var context = IdempotencyContext.Create(
            db, idempotentKey, playerId, request,
            nameof(DevModifyResourceByDelta), [playerId]);

        await using var playerFetch = await PlayerEndpointUtils.FetchPlayerForUpdate(playerId, db, context,
            PlayerEndpointUtils.DefaultLockTimeoutMs, usePessimisticConcurrency, ct);
        if (playerFetch.PreviousResult is not null)
        {
            return playerFetch.PreviousResult;
        }
        var player = playerFetch.Entity;

        var now = time.GetUtcNow();
        var resourceCatalog = resourceCatalogProvider.GetObject();
        var ledgerEntry = player.ApplyResourceDelta(request.ResourceId,
            request.Amount, now, resourceCatalog, DevToolContext);

        await db.LedgerEntries.AddAsync(ledgerEntry, ct);

        var (result, wasIdempotentReplay) = await IdempotencyHelpers.SaveDbOk(
            now, context, LedgerEntryDto.From(ledgerEntry), ct);

        if (!wasIdempotentReplay && playerFetch.Transaction is not null)
        {
            await playerFetch.Transaction.CommitAsync(ct);
        }

        return result;
    }

    private static Task<IResult> UnlockHero(
        [FromRoute] Guid playerId,
        [FromRoute] string heroId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        [FromServices] BaroDbContext db,
        [FromServices] LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken ct)
    {
        return UnlockHeroImplementation(playerId, heroId, idempotentKey,
            heroCatalogProvider, resourceCatalogProvider,
            time, db, linkGenerator, httpContext,
            usePessimisticConcurrency: false,
            ct);
    }

    private static Task<IResult> UnlockHeroPessimistic(
        [FromRoute] Guid playerId,
        [FromRoute] string heroId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        [FromServices] BaroDbContext db,
        [FromServices] LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken ct)
    {
        return UnlockHeroImplementation(playerId, heroId, idempotentKey,
            heroCatalogProvider, resourceCatalogProvider,
            time, db, linkGenerator, httpContext,
            usePessimisticConcurrency: true,
            ct);
    }

    private static async Task<IResult> UnlockHeroImplementation(
        Guid playerId,
        string heroId,
        Guid idempotentKey,
        IHeroCatalogProvider heroCatalogProvider,
        IResourceCatalogProvider resourceCatalogProvider,
        TimeProvider time,
        BaroDbContext db,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        bool usePessimisticConcurrency,
        CancellationToken ct)
    {
        var heroCatalog = heroCatalogProvider.GetObject();

        if (!heroCatalog.HeroIdIsValid(heroId))
        {
            throw new ApiException(ApiErrorCode.InvalidCatalogId, $"Requesting an unlock for non-existent hero: '{heroId}'.");
        }

        var heroData = heroCatalog.GetHeroById(heroId);
        if (heroData is null)
        {
            throw new ApiException(ApiErrorCode.NoDataInCatalog, $"No hero data for hero: '{heroId}'.");
        }

        var context = IdempotencyContext.Create(
            db, idempotentKey, playerId,
            nameof(UnlockHero), [playerId, heroId]);

        await using var playerFetch = await PlayerEndpointUtils.FetchPlayerForUpdate(playerId, db, context,
            PlayerEndpointUtils.DefaultLockTimeoutMs, usePessimisticConcurrency, ct);
        if (playerFetch.PreviousResult is not null)
        {
            return playerFetch.PreviousResult;
        }

        var player = playerFetch.Entity;
        if (player.Heroes.Any(h => h.HeroId == heroId))
        {
            throw new ApiException(ApiErrorCode.HeroAlreadyUnlocked, $"Player already had hero '{heroId}'.");
        }

        var cost = heroData.GetUnlockCost();
        if (!player.CanSpend(cost))
        {
            // TODO: add all unsatisfied to response
            throw new ApiException(ApiErrorCode.NotEnoughResources, $"Lacking some resource for unlocking '{heroId}'.");
        }

        // Verified, now do the purchase
        var now = time.GetUtcNow();
        var ledger = new List<LedgerEntry>();
        var resourceCatalog = resourceCatalogProvider.GetObject();
        var levelUpHeroResult = player.BuyUnlockHero(
            heroId, heroCatalog, resourceCatalog, now);

        await db.LedgerEntries.AddRangeAsync(levelUpHeroResult.LedgerChanges, ct);

        var (result, wasIdempotentReplay) = await IdempotencyHelpers.SaveDbCreated(
            now, context, linkGenerator, httpContext,
            LevelUpHeroResultDto.From(levelUpHeroResult),
            nameof(GetHeroRoute),
            new { playerId = player.Id, heroId = levelUpHeroResult.PlayerHero.HeroId },
            ct);

        if (!wasIdempotentReplay && playerFetch.Transaction is not null)
        {
            await playerFetch.Transaction.CommitAsync(ct);
        }

        return result;
    }

    private static Task<IResult> LevelUpHero(
        [FromRoute] Guid playerId,
        [FromRoute] string heroId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        return LevelUpHeroImplementation(
            playerId, heroId, idempotentKey, heroCatalogProvider,
            resourceCatalogProvider, time, db,
            usePessimisticConcurrency: false,
            ct);
    }

    private static Task<IResult> LevelUpHeroPessimistic(
        [FromRoute] Guid playerId,
        [FromRoute] string heroId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] IResourceCatalogProvider resourceCatalogProvider,
        [FromServices] TimeProvider time,
        [FromServices] BaroDbContext db,
        CancellationToken ct)
    {
        return LevelUpHeroImplementation(
            playerId, heroId, idempotentKey, heroCatalogProvider,
            resourceCatalogProvider, time, db,
            usePessimisticConcurrency: true,
            ct);
    }

    private static async Task<IResult> LevelUpHeroImplementation(
        Guid playerId,
        string heroId,
        Guid idempotentKey,
        IHeroCatalogProvider heroCatalogProvider,
        IResourceCatalogProvider resourceCatalogProvider,
        TimeProvider time,
        BaroDbContext db,
        bool usePessimisticConcurrency,
        CancellationToken ct)
    {
        var heroCatalog = heroCatalogProvider.GetObject();

        if (!heroCatalog.HeroIdIsValid(heroId))
        {
            throw new ApiException(ApiErrorCode.InvalidCatalogId, $"Requesting a level up for non-existent hero: '{heroId}'.");
        }

        var heroData = heroCatalog.GetHeroById(heroId);
        if (heroData is null)
        {
            throw new ApiException(ApiErrorCode.NoDataInCatalog, $"No hero data for hero: '{heroId}'.");
        }

        var context = IdempotencyContext.Create(
            db, idempotentKey, playerId,
            nameof(LevelUpHero), [playerId, heroId]);
        await using var playerFetch = await PlayerEndpointUtils.FetchPlayerForUpdate(playerId, db, context,
            PlayerEndpointUtils.DefaultLockTimeoutMs, usePessimisticConcurrency, ct);
        if (playerFetch.PreviousResult is not null)
        {
            return playerFetch.PreviousResult;
        }
        var player = playerFetch.Entity;

        if (!player.Heroes.Any(h => h.HeroId == heroId))
        {
            throw new ApiException(ApiErrorCode.PlayerHeroNotFound, $"Player doesn't have hero '{heroId}'.");
        }

        var currentLevel = player.GetHeroLevel(heroId);

        var cost = heroData.GetLevelUpCost(currentLevel);
        if (!player.CanSpend(cost))
        {
            // TODO: add all unsatisfied to response
            throw new ApiException(ApiErrorCode.NotEnoughResources, $"Lacking some resource for leveling '{heroId}' up to level {currentLevel + 1}.");
        }

        // Verified, now do the purchase
        var now = time.GetUtcNow();
        var resourceCatalog = resourceCatalogProvider.GetObject();
        var levelUpHeroResult = player.BuyLevelUpHero(
            heroId, heroCatalog, resourceCatalog, now);

        await db.LedgerEntries.AddRangeAsync(levelUpHeroResult.LedgerChanges, ct);

        var (result, wasIdempotentReplay) = await IdempotencyHelpers.SaveDbOk(
            now, context, LevelUpHeroResultDto.From(levelUpHeroResult), ct);

        if (!wasIdempotentReplay && playerFetch.Transaction is not null)
        {
            await playerFetch.Transaction.CommitAsync(ct);
        }

        return result;
    }

    private static Task<IResult> DevUnlockOneHero(
        [FromRoute] Guid playerId,
        [FromBody] PlayerHeroDto request,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] TimeProvider time,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken ct)
    {
        return DevUnlockOneHeroImplementation(
            playerId, request, idempotentKey,
            db, time, heroCatalogProvider, linkGenerator, httpContext,
            usePessimisticConcurrency: false,
            ct);
    }

    private static Task<IResult> DevUnlockOneHeroPessimistic(
        [FromRoute] Guid playerId,
        [FromBody] PlayerHeroDto request,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] TimeProvider time,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        [FromServices] LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken ct)
    {
        return DevUnlockOneHeroImplementation(
            playerId, request, idempotentKey,
            db, time, heroCatalogProvider, linkGenerator, httpContext,
            usePessimisticConcurrency: true,
            ct);
    }

    private static async Task<IResult> DevUnlockOneHeroImplementation(
        Guid playerId,
        PlayerHeroDto request,
        Guid idempotentKey,
        BaroDbContext db,
        TimeProvider time,
        IHeroCatalogProvider heroCatalogProvider,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        bool usePessimisticConcurrency,
        CancellationToken ct)
    {
        if (request is null)
        {
            throw new ApiException(ApiErrorCode.RequestDataIsNull, "Request data is null");
        }

        var context = IdempotencyContext.Create(
            db, idempotentKey, playerId, request,
            nameof(DevUnlockOneHero), [playerId]);
        await using var playerFetch = await PlayerEndpointUtils.FetchPlayerForUpdate(playerId, db, context,
            PlayerEndpointUtils.DefaultLockTimeoutMs, usePessimisticConcurrency, ct);
        if (playerFetch.PreviousResult is not null)
        {
            return playerFetch.PreviousResult;
        }
        var player = playerFetch.Entity;

        if (request.Level <= 0)
        {
            throw new ApiException(ApiErrorCode.InvalidHeroLevel, $"Hero unlock level must be greater than 0");
        }

        if (player.Heroes.Any(h => h.HeroId == request.HeroId))
        {
            throw new ApiException(ApiErrorCode.HeroAlreadyUnlocked, $"Player already had hero '{request.HeroId}'.");
        }

        var heroCatalog = heroCatalogProvider.GetObject();
        if (!heroCatalog.HeroIdIsValid(request.HeroId))
        {
            throw new ApiException(ApiErrorCode.InvalidCatalogId, $"Requesting an unlock for non-existent hero: '{request.HeroId}'.");
        }

        var now = time.GetUtcNow();
        var levelUpHeroResult = player.DevUnlockHero(
            request.HeroId, request.Level, heroCatalog, now);

        await db.LedgerEntries.AddRangeAsync(levelUpHeroResult.LedgerChanges, ct);

        var (result, wasIdempotentReplay) = (await IdempotencyHelpers.SaveDbCreated(
            now, context, linkGenerator, httpContext,
            LevelUpHeroResultDto.From(levelUpHeroResult),
            nameof(GetHeroRoute),
            new { playerId = player.Id, heroId = levelUpHeroResult.PlayerHero.HeroId },
            ct));

        if (!wasIdempotentReplay && playerFetch.Transaction is not null)
        {
            await playerFetch.Transaction.CommitAsync(ct);
        }

        return result;
    }

    private static Task<IResult> DevUnlockAllHeroes(
        [FromRoute] Guid playerId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] TimeProvider time,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        CancellationToken ct)
    {
        return DevUnlockAllHeroesImplementation(
            playerId, idempotentKey,
            db, time, heroCatalogProvider,
            usePessimisticConcurrency: false,
            ct);
    }

    private static Task<IResult> DevUnlockAllHeroesPessimistic(
        [FromRoute] Guid playerId,
        [FromHeader(Name = IdempotencyHelpers.IdempotentKey)] Guid idempotentKey,
        [FromServices] BaroDbContext db,
        [FromServices] TimeProvider time,
        [FromServices] IHeroCatalogProvider heroCatalogProvider,
        CancellationToken ct)
    {
        return DevUnlockAllHeroesImplementation(
            playerId, idempotentKey,
            db, time, heroCatalogProvider,
            usePessimisticConcurrency : true,
            ct);
    }


    private static async Task<IResult> DevUnlockAllHeroesImplementation(
        Guid playerId,
        Guid idempotentKey,
        BaroDbContext db,
        TimeProvider time,
        IHeroCatalogProvider heroCatalogProvider,
        bool usePessimisticConcurrency,
        CancellationToken ct)
    {
        var context = IdempotencyContext.Create(
            db, idempotentKey, playerId,
            nameof(DevUnlockAllHeroes), [playerId]);

        // First Idempotency check
        var prevResult = await context.FindPreviousOperation(ct);
        if (prevResult is not null)
        {
            return prevResult;
        }

        await using var playerFetch = await PlayerEndpointUtils.FetchPlayerForUpdate(playerId, db, context,
            PlayerEndpointUtils.DefaultLockTimeoutMs, usePessimisticConcurrency, ct);
        if (playerFetch.PreviousResult is not null)
        {
            return playerFetch.PreviousResult;
        }
        var player = playerFetch.Entity;

        var results = new List<LevelUpHeroResult>();
        var now = time.GetUtcNow();
        var heroCatalog = heroCatalogProvider.GetObject();
        foreach (var heroData in heroCatalog.GetAll())
        {
            if (player.Heroes.Any(h => h.HeroId == heroData.HeroId))
            {
                continue;
            }
            var hero = player.DevUnlockHero(heroData.HeroId, 1, heroCatalog, now);
            results.Add(hero);
        }

        foreach (var levelUpResult in results)
        {
            await db.LedgerEntries.AddRangeAsync(levelUpResult.LedgerChanges, ct);
        }

        var response = results.Select(LevelUpHeroResultDto.From).ToArray();
        var (result, wasIdempotentReplay) = await IdempotencyHelpers.SaveDbOk(now, context, response, ct);

        if (!wasIdempotentReplay && playerFetch.Transaction is not null)
        {
            await playerFetch.Transaction.CommitAsync(ct);
        }

        return result;
    }
}