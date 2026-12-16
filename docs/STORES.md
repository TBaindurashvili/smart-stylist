# Stores: how each one is read

Which of the three store-reader methods works per store (see `Collection/StoreReader`). Best first:

1. **Shopify .json**: `/products.json`, every product, size, price and "compare at" price. Daily crawl.
2. **Page JSON-LD**: the Product data on a product page. Daily crawl from the sitemap, or the real-Chrome watch
   for stores that block plain HTTP.
3. **Sale emails**: the store's newsletters, read by a small model (Haiku) into fixed fields and checked against
   the email text. Prices only arrive when a sale is on.

A GitHub Actions job (`.github/workflows/read-stores.yml`) runs `read` about once a day (scheduled every 3 hours, a run goes ahead when the last one is 20 hours old) and commits its
table to [stores-read.md](stores-read.md) when something changed (run it now from the Actions tab: "Read stores",
"Run workflow"). It runs from a US data centre: stores that block cloud addresses show as blocked there even if they
load at home, Georgia-only redirects do not show, and sale emails are not read there. The table below is the summary
that combines it with what was checked elsewhere.

**Daily truth: [stores-read.md](stores-read.md).** Summary of the first run (2026-12-11, GitHub Actions, US):

- **Shopify .json works (9):** A.P.C., Everlane, GANT Australia, Hilditch & Key, Reebok, Reigning Champ, Sunspel,
  Taylor Stitch, Thursday Boots. Todd Snyder is Shopify too, but Cloudflare blocks the runner.
- **Page JSON-LD works (6):** Arc'teryx, Barbour, Quince, Red Wing Heritage, SSENSE, Vince. All but SSENSE are now
  switched on for the crawl (SSENSE blocked us from Georgia before).
- **Own API:** Uniqlo (commerce API; `read` does not try it, so it shows "-").
- **Chrome only (from Temo's home PC, 2026-11-23):** J.Crew, lululemon.
- **Blocked from the runner:** Akamai (Adidas, J.Crew, Kohl's, Levi's, lululemon, Madewell, Theory, Timberland,
  Uniqlo pages, & Other Stories, The North Face), Cloudflare (Aritzia, Clarks, Huckberry, Todd Snyder), DataDome
  (Sezane), PerimeterX (Salomon), others 403/429 (ECCO, Lacoste, Massimo Dutti, Mr Porter, Steep & Cheap).
- **Load but no product data:** Charles Tyrwhitt, Spier & Mackay, Patagonia, Dressup.ge, Veja (no sitemap).
- **Currency from Georgia (2026-12-12):** Shopify Markets prices by the visitor's country, so from Georgia Everlane,
  Thursday Boots and Vince showed lari. Shopify reads now ask for the country of the store's currency
  (`?country=US`, `GB` for Hilditch & Key, now read in its own GBP, `AU` for GANT). A page in another currency is still
  refused. Quince, Red Wing and Vince are not Shopify, so they are set to page JSON-LD only; their pages can't be asked
  for a country, so from Georgia they may still be refused (Quince showed CAD, Vince GEL). The daily runs are in the US.
- **Parsers (2026-12-12):** Barbour, Veja and Red Wing pages give one offer per size from the page's size picker
  (same price, the size's own stock, the selected colour; Red Wing widths not read). Red Wing products come from its
  heritage category pages (`ListingUrls`): its sitemap has no product pages, so the old reads were story pages.
  Uniqlo reads newest codes first and skips sold-out sizes (they show a $3.90 placeholder).
- **The 17 untried catalogue shops (2026-12-12):** only **Veja** reads (US store, page JSON-LD, now switched on).
  Blocked: Akamai (Arket, COS, Madewell, & Other Stories, The North Face, Theory), Cloudflare (Aritzia), DataDome
  (Sezane), PerimeterX (Salomon), Kasada (Nordstrom Rack), unnamed 403 (New Balance UK), timeouts (REI). No product
  data in the page HTML: Charles Tyrwhitt, Spier & Mackay, Bergfreunde. Peper Harow's domain does not resolve.
- Everything not read here relies on **sale emails** (27 stores send them to Temo's Gmail).
