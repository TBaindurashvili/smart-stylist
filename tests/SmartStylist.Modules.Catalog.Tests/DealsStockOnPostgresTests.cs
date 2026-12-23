using Microsoft.Extensions.DependencyInjection;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Reporting;
using Testcontainers.PostgreSql;

namespace SmartStylist.Modules.Catalog.Tests;

/// <summary>Runs against real Postgres (needs Docker): the stock rules are judged in the database query.</summary>
public class DealsStockOnPostgresTests : IClassFixture<DealsStockOnPostgresTests.Database>
{
    private static readonly ShopOptions Levis = new() { Key = "levis", Name = "Levi's", BaseUrl = "https://www.levi.com/US/en_US", Currency = "USD", Enabled = false };

    private const string Url = "https://www.levi.com/US/en_US/jeans/p/045415";

    private readonly Database _database;

    public DealsStockOnPostgresTests(Database database) => _database = database;

    [Fact]
    public async Task A_size_sold_out_or_missing_from_the_latest_read_is_not_offered()
    {
        await using var host = TestHost.OnPostgres(_database.ConnectionString, Levis);
        await host.InitializeAsync();

        Task Capture(params (string Sku, decimal Price, string Availability)[] offers) => host.InScopeAsync(sp => sp.GetRequiredService<PageCaptureService>().CaptureAsync(new PageCapture(Url, $$"""
            <link rel="canonical" href="{{Url}}">
            <script type="application/ld+json">
            {"@type":"Product","sku":"045415","name":"541 Jeans","offers":[{{string.Join(",", offers.Select(o =>
                $$"""{"@type":"Offer","sku":"{{o.Sku}}","price":"{{o.Price}}","priceCurrency":"USD","availability":"https://schema.org/{{o.Availability}}"}"""))}}]}
            </script>
            """), CancellationToken.None));

        // Day 0-13: size 30 and size 32 in stock at 100; size 34 in stock too, but not in the last read.
        for (var day = 0; day < DealsReport.MinHistoryDays; day++)
        {
            await Capture(("045415-30", 100m, "InStock"), ("045415-32", 100m, "InStock"), ("045415-34", 100m, "InStock"));
            host.Time.Advance(TimeSpan.FromDays(1));
        }

        // The last reads: size 30 is now sold out, size 34 is missing, size 32 drops to 80 and is seen twice.
        await Capture(("045415-30", 100m, "OutOfStock"), ("045415-32", 80m, "InStock"));
        await Capture(("045415-30", 100m, "OutOfStock"), ("045415-32", 80m, "InStock"));

        var variants = await host.InScopeAsync(sp => sp.GetRequiredService<DealsReport>().VariantsAsync(CancellationToken.None));

        Assert.Equal(["045415-32"], variants.Select(v => v.VariantKey));
        Assert.Equal(["045415-32"], (await host.InScopeAsync(sp => sp.GetRequiredService<DealsReport>().BuildAsync(CancellationToken.None))).Select(v => v.VariantKey));
    }

    public sealed class Database : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

        public string ConnectionString => _container.GetConnectionString();

        public Task InitializeAsync() => _container.StartAsync();

        public Task DisposeAsync() => _container.DisposeAsync().AsTask();
    }
}
