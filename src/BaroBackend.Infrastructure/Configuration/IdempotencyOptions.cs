using Microsoft.Extensions.Options;

namespace BaroBackend.Infrastructure.Configuration;

public static class IdempotencyOptions
{
    public const string SectionName = "Idempotency";

    public sealed class Data
    {
        public TimeSpan Retention { get; init; } = TimeSpan.FromDays(1);
        public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromMinutes(15);
    }

    public static OptionsBuilder<Data> Validate(this OptionsBuilder<Data> builder)
    {
        return builder
            .Validate(o => o.Retention > TimeSpan.Zero,
                $"{SectionName}:{nameof(Data.Retention)}")
            .Validate(o => o.CleanupInterval > TimeSpan.Zero,
                $"{SectionName}:{nameof(Data.CleanupInterval)}");
    }
}