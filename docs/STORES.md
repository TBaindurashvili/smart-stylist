# Stores: how each one is read

Which of the three store-reader methods works per store (see `Collection/StoreReader`). Best first:

1. **Shopify .json**: `/products.json`, every product, size, price and "compare at" price. Daily crawl.
2. **Page JSON-LD**: the Product data on a product page. Daily crawl from the sitemap, or the real-Chrome watch
   for stores that block plain HTTP.
3. **Sale emails**: the store's newsletters, read by a small model (Haiku) into fixed fields and checked against
   the email text. Prices only arrive when a sale is on.

A GitHub Actions job (`.github/workflows/read-stores.yml`) runs `read` every day at 04:00 UTC and commits its
table to [stores-read.md](stores-read.md) when something changed (run it now from the Actions tab: "Read stores",
"Run workflow"). It runs from a US data centre: stores that block cloud addresses show as blocked there even if they
load at home, Georgia-only redirects do not show, and sale emails are not read there. The table below is the summary
that combines it with what was checked elsewhere.

**Sources of this version (2026-12-11):** Temo's PC run of 2026-11-23 (`detect`/`collect`/Chrome), a check of every
store's `products.json` from a US server on 2026-12-11 (it cannot see page JSON-LD), and which newsletters reach
Temo's Gmail (2026-11-25). "Signed up" means the emails arrive; how many prices they give shows in the `read` run.

Today: 11 stores read by a feed (10 Shopify + the Uniqlo API), 2 by page data in Chrome, 27 by sale emails only,
10 by nothing yet. New Shopify stores found today and switched on: Todd Snyder, Everlane, Hilditch & Key, Sunspel,
GANT Australia, A.P.C.

| Store | Shopify .json | Page JSON-LD | Sale emails | Use now |
| --- | --- | --- | --- | --- |
| Levi's | No (blocked) | Blocked: Akamai, also in Chrome (geo; needs US egress) | Signed up (Temo's Gmail) | Sale emails |
| Lululemon | ? | Works in Chrome only (Akamai blocks plain HTTP); watched pages | Signed up (Temo's Gmail) | Page JSON-LD |
| Adidas | No (blocked) | Blocked: Akamai, also in Chrome | Signed up (Temo's Gmail) | Sale emails |
| Reebok | Works (Temo's PC, 2026-11-23) | Works (Chrome test 2026-11-23) | Signed up (Temo's Gmail) | Shopify .json |
| Steep & Cheap | No (blocked) | Blocked: bot check on the sitemap | Signed up (Temo's Gmail) | Sale emails |
| Kohl's | No (blocked) | Blocked: Akamai, also in Chrome (geo; needs US egress) | Signed up (Temo's Gmail) | Sale emails |
| Dressup.ge | ? | None: no price data on pages (extension works) | Signed up (Temo's Gmail) | Sale emails |
| Uniqlo | No (own commerce API works instead) | Not used: page shows a 1.90 placeholder; Uniqlo commerce API used instead | Signed up (Temo's Gmail) | Uniqlo API |
| Patagonia | No (US server, 2026-12-11) | None: pages load, no price data | Signed up (Temo's Gmail) | Sale emails |
| J.Crew | ? | Works in Chrome only (Akamai blocks plain HTTP); watched pages | Not signed up | Page JSON-LD |
| Brooks Brothers | No (blocked) | Blocked: redirects Georgia to brooksbrothers.eu (needs US egress) | Signed up (Temo's Gmail) | Sale emails |
| Lacoste | No (blocked) | Blocked: 403 on product pages | Signed up (Temo's Gmail) | Sale emails |
| SSENSE | No (blocked) | Blocked: 403 (plain HTTP and browser) | Signed up (Temo's Gmail) | Sale emails |
| Mr Porter | No (blocked) | Blocked: 403 over plain HTTP | Signed up (Temo's Gmail) | Sale emails |
| Thursday Boots | Works (Temo's PC, 2026-11-23) | Works in the browser | Not signed up | Shopify .json |
| Huckberry | No (US server, 2026-12-11) | Blocked: Cloudflare 403 | Signed up (Temo's Gmail) | Sale emails |
| Clarks | No (blocked) | Blocked: Cloudflare 403 | Signed up (Temo's Gmail) | Sale emails |
| ECCO | No (blocked) | Blocked: 429 on every request | Signed up (Temo's Gmail) | Sale emails |
| Timberland | No (blocked) | Blocked: Akamai 403 | Signed up (Temo's Gmail) | Sale emails |
| Massimo Dutti | No (blocked) | Blocked: 403 on product pages | Signed up (Temo's Gmail) | Sale emails |
| Taylor Stitch | Works (Temo's PC, 2026-11-23) | Works (Chrome test 2026-11-23) | Not signed up | Shopify .json |
| Reigning Champ | Works (Temo's PC, 2026-11-23) | Works (Chrome test 2026-11-23) | Signed up (Temo's Gmail) | Shopify .json |
| Todd Snyder | Works (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Shopify .json |
| Spier & Mackay | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Charles Tyrwhitt | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Hilditch & Key | Works (US server, 2026-12-11) | ? run `read` | Not signed up | Shopify .json |
| Peper Harow | ? | ? run `read` | Not signed up | Nothing yet |
| Sunspel | Works (US server, 2026-12-11) | ? run `read` | Not signed up | Shopify .json |
| Arket | ? | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| COS | ? | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| New Balance UK | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Arc'teryx | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| The North Face | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Salomon | ? | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Veja | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| GANT Australia | Works (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Shopify .json |
| Red Wing Heritage | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| Barbour | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| A.P.C. | Works (US server, 2026-12-11) | ? run `read` | Not signed up | Shopify .json |
| Everlane | Works (US server, 2026-12-11) | ? run `read` | Not signed up | Shopify .json |
| Quince | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| Sézane | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| Theory | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| Vince | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| Madewell | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| & Other Stories | ? | ? run `read` | Not signed up | Nothing yet |
| Aritzia | No (US server, 2026-12-11) | ? run `read` | Not signed up | Nothing yet |
| REI | ? | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Nordstrom Rack | ? | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
| Bergfreunde | No (US server, 2026-12-11) | ? run `read` | Signed up (Temo's Gmail) | Sale emails |
