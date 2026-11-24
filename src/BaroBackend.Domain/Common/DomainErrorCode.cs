namespace BaroBackend.Domain.Common;

public enum DomainErrorCode
{
    NameConstraint,
    DeltaIsZero,
    ResourceIdNotValid,
    InvalidHeroLevel,
    AlreadyUnlockedHero,
    HeroIdNotValid,
    InsufficientFunds,
    PlayerDoesNotHaveHero
}