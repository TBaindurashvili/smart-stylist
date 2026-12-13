namespace SmartStylist.Modules.Picks;

public sealed class PicksOptions
{
    public const string SectionName = "Picks";

    /// <summary>When the daily picks go out, in UTC. After the morning price collection and feed import.</summary>
    public string Cron { get; set; } = "30 6 * * *";

    public TelegramOptions Telegram { get; set; } = new();

    public GeorgiaOptions Georgia { get; set; } = new();
}

/// <summary>
/// What an item costs delivered to Georgia (Picks:Georgia). Checked on 2026-12-13: parcels under 300 GEL pay no tax;
/// above it, 18% VAT on the item plus shipping and a 20 GEL customs fee; forwarders charge about $4/kg from the US and
/// £5/kg from the UK, plus about 10 GEL to declare. Exchange rates go stale: update them with <see cref="RatesOn"/>.
/// </summary>
public sealed class GeorgiaOptions
{
    /// <summary>GEL for one unit of each currency. A currency missing here gets no Georgia price rather than a guess.</summary>
    public Dictionary<string, decimal> Rates { get; set; } = new()
    {
        ["USD"] = 2.586m,
        ["EUR"] = 2.788m,
        ["GBP"] = 3.339m,
    };

    /// <summary>The day the rates were read; shown next to every Georgia price.</summary>
    public DateOnly RatesOn { get; set; } = new(2026, 12, 11);

    /// <summary>Forwarder price per kg, in the shop's currency (US shops: USD 4, UK shops: GBP 5).</summary>
    public Dictionary<string, decimal> ShippingPerKg { get; set; } = new()
    {
        ["USD"] = 4m,
        ["GBP"] = 5m,
        ["EUR"] = 5m,
    };

    /// <summary>Paid to the forwarder to declare a parcel, in GEL.</summary>
    public decimal DeclarationFeeGel { get; set; } = 10m;

    /// <summary>A parcel worth more than this (item plus shipping, in GEL) is taxed.</summary>
    public decimal TaxFreeLimitGel { get; set; } = 300m;

    public decimal VatRate { get; set; } = 0.18m;

    /// <summary>Customs fee for a parcel between the limit and 3,000 GEL.</summary>
    public decimal CustomsFeeGel { get; set; } = 20m;
}

public sealed class TelegramOptions
{
    /// <summary>From @BotFather. A secret: set it with user-secrets (Picks:Telegram:BotToken), never in appsettings.</summary>
    public string BotToken { get; set; } = "";

    /// <summary>The bot's username without @, for the t.me link people open to get their picks.</summary>
    public string BotName { get; set; } = "";
}
