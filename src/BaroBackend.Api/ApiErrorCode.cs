namespace BaroBackend.Api;

public enum ApiErrorCode
{
    PlayerNameNotUnique,
    IdempotencyError,
    RequestDataIsNull,
    IdempotencyKeyMissing,
    IdempotencyPlayerMissing,
    InvalidCatalogId,
    NoDataInCatalog,
    PlayerNotFound,
    HeroAlreadyUnlocked,
    InvalidHeroLevel,
    PlayerHeroNotFound,
    NotEnoughResources
}