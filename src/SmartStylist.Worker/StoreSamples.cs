using System.IO.Compression;
using System.Text;
using System.Text.Json;
using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Worker;

/// <summary>
/// Saves what each working store returned (its products.json and one product page, gzipped) plus stores.json with
/// what the parsers read from them. The Catalog tests read these back, so a parser change that breaks a real store
/// fails a test. Written by `read --samples --folder <dir>` (the "Refresh store samples" workflow). A page not read
/// this time (a shop rate-limiting the runner), or a store that gave nothing at all, keeps its earlier sample.
/// </summary>
internal static class StoreSamples
{
    public static async Task SaveAsync(string folder, IReadOnlyList<(string Currency, StoreReading Reading)> readings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        var manifestPath = Path.Combine(folder, "stores.json");
        var earlier = File.Exists(manifestPath)
            ? JsonSerializer.Deserialize<List<Entry>>(await File.ReadAllTextAsync(manifestPath, cancellationToken))!.ToDictionary(e => e.Shop)
            : [];
        var manifest = new List<Entry>();
        foreach (var (currency, reading) in readings)
        {
            if (reading.Sample is not { } sample || (sample.FeedJson is null && sample.PageHtml is null))
            {
                // Nothing read today (blocked, broken or rate-limited): keep the earlier sample. "Read stores" and
                // "Collect prices" report the broken store; losing its sample would fail CI for unrelated commits.
                if (earlier.GetValueOrDefault(reading.ShopKey) is { } lastSample)
                {
                    manifest.Add(lastSample);
                    Console.WriteLine($"::warning::{reading.ShopKey} gave no sample this time; its earlier sample is kept.");
                }

                continue;
            }

            if (sample.FeedJson is not null)
            {
                await WriteGzipAsync(Path.Combine(folder, $"{reading.ShopKey}.json.gz"), sample.FeedJson, cancellationToken);
            }

            if (sample.PageHtml is not null)
            {
                await WriteGzipAsync(Path.Combine(folder, $"{reading.ShopKey}.html.gz"), sample.PageHtml, cancellationToken);
            }

            manifest.Add(sample.PageHtml is not null
                ? new Entry(reading.ShopKey, currency, sample.PageUrl, sample.PageTitle, sample.PageCurrency)
                : earlier.GetValueOrDefault(reading.ShopKey) is { PageUrl: not null } kept && kept.Currency == currency
                  && File.Exists(Path.Combine(folder, $"{reading.ShopKey}.html.gz"))
                    ? kept
                    : new Entry(reading.ShopKey, currency, null, null, null));
        }

        await File.WriteAllTextAsync(manifestPath,
            JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
        Console.WriteLine($"Saved samples of {manifest.Count} stores to {folder}");
    }

    private sealed record Entry(string Shop, string Currency, string? PageUrl, string? PageTitle, string? PageCurrency);

    private static async Task WriteGzipAsync(string path, string text, CancellationToken cancellationToken)
    {
        await using var file = File.Create(path);
        await using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
        await gzip.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
    }
}
