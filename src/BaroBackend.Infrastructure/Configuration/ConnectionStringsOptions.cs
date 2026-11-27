using Microsoft.Extensions.Options;

namespace BaroBackend.Infrastructure.Configuration;

public static class ConnectionStringsOptions
{
    public const string SectionName = "ConnectionStrings";

    public sealed class Data
    {
        public string PostGres { get; init; } = null!;
    }

    public static OptionsBuilder<Data> Validate(this OptionsBuilder<Data> builder)
    {
        return builder
            .Validate(o => !string.IsNullOrWhiteSpace(o.PostGres),
                $"{SectionName}:{nameof(Data.PostGres)}");
    }
}
