using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog.Affiliates;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Evidence;
using SmartStylist.Modules.Catalog.Newsletters;
using SmartStylist.Modules.Catalog.Persistence;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Catalog.Tips;

namespace SmartStylist.Modules.Catalog;

public static class CatalogModule
{
    public const string ConnectionStringName = "Postgres";

    /// <summary>
    /// The Postgres connection string. <c>POSTGRES_PORT</c> (the same variable docker-compose.yml reads)
    /// overrides the port, so a machine whose 5432 is taken needs no JSON edit.
    /// </summary>
    public static string GetConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Missing connection string '{ConnectionStringName}'.");
        if (!int.TryParse(configuration["POSTGRES_PORT"], out var port))
        {
            return connectionString;
        }

        return new Npgsql.NpgsqlConnectionStringBuilder(connectionString) { Port = port }.ConnectionString;
    }

    /// <summary>
    /// Adds catalogue.json (the quality catalogue: brands and shops) to a host's configuration. Both hosts call it
    /// before <see cref="AddCatalogModule"/>, so the brand and shop list lives in one file.
    /// </summary>
    public static IConfigurationBuilder AddQualityCatalogue(this IConfigurationBuilder configuration) =>
        configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "catalogue.json"), optional: false, reloadOnChange: false);

    /// <summary>Registers the Catalog module: products, daily prices, collectors and the data-quality report.</summary>
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CatalogOptions>()
            .Bind(configuration.GetSection(CatalogOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<CatalogOptions>, CatalogueValidation>();
        services.AddOptions<NewsletterOptions>().Bind(configuration.GetSection(NewsletterOptions.SectionName));
        services.AddOptions<AwinOptions>().Bind(configuration.GetSection(AwinOptions.SectionName));
        services.AddOptions<Tips.TipOptions>().Bind(configuration.GetSection(Tips.TipOptions.SectionName));

        var connectionString = GetConnectionString(configuration);

        services.AddDbContext<CatalogDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogDbContext.Schema))
            .UseSnakeCaseNamingConvention());

        services.AddCatalogCollection();
        return services;
    }

    /// <summary>Collector services without the database registration, so tests can plug in their own provider.</summary>
    internal static IServiceCollection AddCatalogCollection(this IServiceCollection services)
    {
        services.AddHttpClient<HttpPageFetcher>(HttpPageFetcher.ClientName, (sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<CatalogOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(30);
                ShopHttp.AddShopHeaders(client, options.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            });

        services.AddSingleton<EgressRouter>();
        services.AddSingleton<RobotsCache>();
        services.AddSingleton<PriceSanityCheck>();
        services.AddSingleton<BrowserPageFetcher>();
        services.AddSingleton<SitemapReader>();
        services.AddScoped<IShopCollector, ShopifyCollector>();
        services.AddScoped<IShopCollector, SitemapJsonLdCollector>();
        services.AddScoped<IShopCollector, UniqloApiCollector>();
        services.AddScoped(sp => new PriceCollectionService(
            sp.GetRequiredService<CatalogDbContext>(),
            sp.GetServices<IShopCollector>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<PriceWriter>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PriceCollectionService>>()));
        services.AddScoped<ShopCatalogSync>();
        services.AddScoped(sp => new StoreReader(
            sp.GetRequiredService<CatalogDbContext>(),
            sp.GetRequiredService<PlatformDetector>(),
            sp.GetRequiredService<HttpPageFetcher>(),
            sp.GetRequiredService<BrowserPageFetcher>(),
            sp.GetRequiredService<SitemapReader>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddScoped<PriceWriter>();
        services.AddScoped<PageCaptureService>();
        services.AddScoped(sp => new BrowserWatchService(
            sp.GetRequiredService<CatalogDbContext>(),
            sp.GetRequiredService<BrowserPageFetcher>(),
            sp.GetRequiredService<PageCaptureService>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<BrowserWatchService>>()));
        services.AddScoped<BrowserWatchJob>();
        services.AddScoped<CollectPricesJob>();
        services.AddScoped<PlatformDetector>();
        services.AddScoped<DataQualityReport>();
        services.AddScoped<DealsReport>();
        services.AddScoped<WatchReport>();
        services.AddSingleton<QualityCatalogue>();
        services.AddScoped<BrandPictures>();
        services.AddScoped<CatalogueReport>();
        services.AddScoped<PriceHistoryService>();
        services.AddSingleton(TimeProvider.System);

        services.AddHttpClient<ILinkResolver, LinkResolver>(LinkResolver.ClientName, (sp, client) =>
            {
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(sp.GetRequiredService<IOptions<CatalogOptions>>().Value.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<INewsletterExtractor, ClaudeNewsletterExtractor>();
        services.AddScoped<NewsletterImportService>();
        services.AddScoped<ImportNewslettersJob>();

        services.AddHttpClient<AwinFeedImportService>(AwinFeedImportService.ClientName, client => client.Timeout = TimeSpan.FromMinutes(10));
        services.AddScoped<ImportAwinFeedsJob>();

        services.AddHttpClient(WaybackSeedService.ClientName, (sp, client) =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SmartStylist/1.0 (personal price history)");
        });
        services.AddScoped(sp => new WaybackSeedService(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(WaybackSeedService.ClientName),
            sp.GetRequiredService<CatalogDbContext>(),
            sp.GetRequiredService<PriceSanityCheck>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<WaybackSeedService>>()));
        services.AddScoped<ManualPriceImport>();

        services.AddHttpClient<IRedditClient, RedditClient>(RedditClient.ClientName, client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddScoped(sp => new TipCheckService(
            sp.GetRequiredService<IRedditClient>(),
            sp.GetRequiredService<HttpPageFetcher>(),
            sp.GetRequiredService<PageCaptureService>(),
            sp.GetRequiredService<QualityCatalogue>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<TipCheckService>>()));
        return services;
    }
}
