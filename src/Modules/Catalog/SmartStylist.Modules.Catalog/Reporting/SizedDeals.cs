namespace SmartStylist.Modules.Catalog.Reporting;

/// <summary>A product's variant chosen for one person, and how its size fits them.</summary>
public sealed record SizedDeal(DealRow Deal, SizeFit Fit);

/// <summary>
/// One variant per product for one person. A size known to fit comes first; a size that is unknown for them is used
/// only when no size is known to fit; a size known not to fit is never chosen. Sold-out variants are never chosen.
/// </summary>
public static class SizedDeals
{
    public static SizedDeal? Choose(IEnumerable<DealRow> variants, string? mySize)
    {
        var fitted = variants
            .Where(v => v.InStock != false)
            .Select(v => new SizedDeal(v, SizeMatch.Fit(mySize, v.SizeLabel)))
            .Where(s => s.Fit != SizeFit.NotAvailable)
            .ToList();
        var pool = fitted.Any(s => s.Fit == SizeFit.Available) ? fitted.Where(s => s.Fit == SizeFit.Available) : fitted;

        SizedDeal? best = null;
        foreach (var candidate in pool.OrderBy(s => s.Deal.VariantKey, StringComparer.Ordinal))
        {
            if (best is null || DealsReport.Better(candidate.Deal, best.Deal))
            {
                best = candidate;
            }
        }

        return best;
    }
}
