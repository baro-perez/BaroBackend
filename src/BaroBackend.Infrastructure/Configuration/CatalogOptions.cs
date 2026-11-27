using Microsoft.Extensions.Options;

namespace BaroBackend.Infrastructure.Configuration;

public static class CatalogOptions
{
    public static class SourceType
    {
        public const string LocalJson = "json-local";
    }

    public const string SectionName = "Catalog";

    public sealed class Data
    {
        public string Source { get; init; } = SourceType.LocalJson;
        public string HeroesPath { get; init; } = "localdata/hero-catalog.json";
        public string ResourcesPath { get; init; } = "localdata/resource-catalog.json";
    }

    public static OptionsBuilder<Data> Validate(this OptionsBuilder<Data> builder)
    {
        return builder
            .Validate(o => !string.IsNullOrWhiteSpace(o.HeroesPath),
                $"{SectionName}:{nameof(Data.HeroesPath)}");
    }
}
