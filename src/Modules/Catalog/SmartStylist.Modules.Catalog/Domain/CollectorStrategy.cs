namespace SmartStylist.Modules.Catalog.Domain;

public enum CollectorStrategy
{
    /// <summary>Try the cheapest source first and remember what worked.</summary>
    Auto,

    /// <summary>Public Shopify feed at /products.json.</summary>
    Shopify,

    /// <summary>Product URLs from the sitemap, prices from schema.org JSON-LD over plain HTTP.</summary>
    SitemapJsonLd,

    /// <summary>No longer collected (whole-shop crawls in a browser). Kept because past runs in the database store it by name.</summary>
    BrowserJsonLd,

    /// <summary>Uniqlo's own commerce API: every colour and size with its base and promo price and stock.</summary>
    UniqloApi,
}
