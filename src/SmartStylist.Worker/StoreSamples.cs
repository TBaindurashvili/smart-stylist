using System.IO.Compression;
using System.Text;
using System.Text.Json;
using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Worker;

/// <summary>
/// Saves what each working store returned (its products.json and one product page, gzipped) plus stores.json with
/// what the parsers read from them. The Catalog tests read these back, so a parser change that breaks a real store
/// fails a test. Written by `read --samples --folder <dir>` (the "Refresh store samples" workflow).
/// </summary>
internal static class StoreSamples
{
    public static async Task SaveAsync(string folder, IReadOnlyList<(string Currency, StoreReading Reading)> readings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        var manifest = new List<object>();
        foreach (var (currency, reading) in readings)
        {
            if (reading.Sample is not { } sample || (sample.FeedJson is null && sample.PageHtml is null))
            {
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

            manifest.Add(new
            {
                Shop = reading.ShopKey,
                Currency = currency,
                PageUrl = sample.PageHtml is null ? null : sample.PageUrl,
                PageTitle = sample.PageHtml is null ? null : sample.PageTitle,
                PageCurrency = sample.PageHtml is null ? null : sample.PageCurrency,
            });
        }

        await File.WriteAllTextAsync(Path.Combine(folder, "stores.json"),
            JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
        Console.WriteLine($"Saved samples of {manifest.Count} stores to {folder}");
    }

    private static async Task WriteGzipAsync(string path, string text, CancellationToken cancellationToken)
    {
        await using var file = File.Create(path);
        await using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
        await gzip.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
    }
}
