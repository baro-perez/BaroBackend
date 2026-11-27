using BaroBackend.Domain.Metagame.Data;
using BaroBackend.Infrastructure.Catalog;
using BaroBackend.Infrastructure.Configuration;
using BaroBackend.Infrastructure.Persistence;
using BaroBackend.Infrastructure.Utils;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaroBackend.Infrastructure;

public static class SetupInfrastructure
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AddConfigurationOptions(services);

        ConfigureDatabase(services, configuration);
        ConfigureCatalog(services, configuration);

        services.AddHostedService<ProcessedOperationCleanupService>();

        return services;
    }

    private static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
    {
        var catalogOptions = configuration
            .GetSection(ConnectionStringsOptions.SectionName)
            .Get<ConnectionStringsOptions.Data>() ?? new ConnectionStringsOptions.Data();

        services.AddDbContext<BaroDbContext>(o => o
            .UseNpgsql(catalogOptions.PostGres)
            .UseSnakeCaseNamingConvention());
    }

    private static void ConfigureCatalog(IServiceCollection services, IConfiguration configuration)
    {
        var catalogOptions = configuration
            .GetSection(CatalogOptions.SectionName)
            .Get<CatalogOptions.Data>() ?? new CatalogOptions.Data();

        switch (catalogOptions.Source)
        {
            case CatalogOptions.SourceType.LocalJson:
                // hero catalog
                services.AddSingleton<JsonHeroCatalog>();
                services.AddSingleton<IHeroCatalogProvider>(s => s.GetRequiredService<JsonHeroCatalog>());
                services.AddSingleton<IStartupTask>(s => 
                    new StartupTask(ct => s.GetRequiredService<JsonHeroCatalog>().Init(ct)));

                // resource catalog
                services.AddSingleton<JsonResourceCatalog>();
                services.AddSingleton<IResourceCatalogProvider>(s => s.GetRequiredService<JsonResourceCatalog>());
                services.AddSingleton<IStartupTask>(s =>
                    new StartupTask(ct => s.GetRequiredService<JsonResourceCatalog>().Init(ct)));
                break;
            default:
                throw new InvalidOperationException(
                    $"Unknown catalog source '{catalogOptions.Source}'.");
        }
    }

    private static void AddConfigurationOptions(IServiceCollection services)
    {
        services.AddOptions<ConnectionStringsOptions.Data>()
            .BindConfiguration(ConnectionStringsOptions.SectionName)
            .Validate()
            .ValidateOnStart();

        services.AddOptions<CatalogOptions.Data>()
            .BindConfiguration(CatalogOptions.SectionName)
            .Validate()
            .ValidateOnStart();

        services.AddOptions<IdempotencyOptions.Data> ()
            .BindConfiguration(IdempotencyOptions.SectionName)
            .Validate()
            .ValidateOnStart();
    }
}