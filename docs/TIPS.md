# Deal tips from Reddit

People post sales, codes and price errors on r/frugalmalefashion, often before the shops email about them. The app
reads the newest posts as **tips, not prices**.

## What it does

`dotnet run --project src/SmartStylist.Worker -- tips` (code in `Catalog/Tips`, run by the Collect prices workflow
just before `collect`):

1. Reads the 100 newest posts through Reddit's Data API with app-only OAuth (`RedditClient`). One extra try after a
   429 or a server error, then it fails.
2. Keeps a post only when its title names a quality-catalogue brand (`QualityCatalogue.FindBrand`). Removed posts
   are skipped.
3. When the post links to a **product page on a shop that sells that brand** (same host, the shop's product URL
   pattern or Shopify's `/products/`), the app reads that page **from the shop**. The address is rebuilt from the shop's
   host and the path, so tracking, affiliate and coupon parameters are dropped. The price goes through the usual
   `PriceWriter` sanity check. A page priced in another currency is refused.
4. From then on the product is a known product of that shop, so every later crawl prices it. The `collect` that runs
   right after gives it its second read. It can only show as a deal after the usual rules: read twice, with real
   history behind it (`DealsReport`).

The app never takes a price, a code or a link from a post and puts it in the app. Nothing from Reddit is stored:
only the shop's own page data ends up in the database. Posts about a brand that link to a sale page or another site
are only listed in the run log, because the brand's shops are read every day anyway.

Health: when Reddit cannot be read (refused app, changed format, no posts), the step prints `PROBLEM` and the
workflow fails, so GitHub emails Temo. Tests: `TipTests` with a sample listing in `tests/.../Fixtures/reddit`.
That sample is hand-written in Reddit's documented format, because nothing here can reach Reddit yet. Replace it with a
real response once the app works.

## Access: what Temo has to do (checked 2026-12-13)

Reddit closed every open route this autumn:

- **No access without OAuth.** Reddit's Data API wiki: "Traffic not using OAuth or login credentials will be
  blocked". The RSS feeds were switched off on 2026-11-13.
- **New API access needs approval.** Responsible Builder Policy (updated 2026-10-05): "You must request access and
  get explicit approval before accessing any Reddit data through our API." Apps and bots must be registered at
  developers.reddit.com/app-registration **before 2027-01-12**. Unregistered apps lose access then, and the public
  API closes in **March 2027**. Reddit says registered apps move to Devvit (apps that run inside Reddit) or to a
  written agreement. It has not said whether a registered outside app can keep reading after March.
- **Free limit:** 100 requests a minute per app, with the User-Agent `<platform>:<app id>:<version> (by /u/<name>)`.
  The app sends 2 requests per run.
- **Deleted content:** "You must remove any user content in your possession that has been deleted from Reddit."
  The app keeps none.

Steps:
1. Register the app at developers.reddit.com/app-registration (before 2027-01-12). Describe it plainly: it reads new
   posts of one subreddit twice a day, stores no Reddit content, and uses posts only as leads to check prices on
   shop sites.
2. Once it is approved, add three repository secrets: `REDDIT_CLIENT_ID`, `REDDIT_CLIENT_SECRET` and `REDDIT_USERNAME`.
   Locally, use user-secrets `Tips:ClientId`, `Tips:ClientSecret` and `Tips:Username`. Until then the step prints
   "Tips off" and passes.

## Before the paid app goes public

Reddit's Data API Terms do not allow commercial use without a separate agreement. The Responsible Builder Policy says:
"If you'd like to use Reddit data for commercial purposes, you'll need to get explicit written approval", and "You
must not sell, license, share, or otherwise commercialize Reddit data without express written approval." A paid app
whose deals were found through Reddit counts as commercial use, even when the price shown comes from the shop. So
before Wearworth charges anyone, or shows Reddit-sourced deals to the public channel, Temo needs **written approval
or a commercial agreement from Reddit**. Reports from other developers say such deals take months and cost thousands
of dollars. Until then this is for Temo's own testing only, or it gets switched off at launch (remove the secrets).

Sources: [Responsible Builder Policy](https://support.reddithelp.com/hc/en-us/articles/42728983564564-Responsible-Builder-Policy),
[Data API Wiki](https://support.reddithelp.com/hc/en-us/articles/16160319875092-Reddit-Data-API-Wiki),
[Data API Terms](https://www.redditinc.com/policies/data-api-terms),
[TechCrunch on the RSS and public API shutdown](https://techcrunch.com/2026/09/30/reddit-is-killing-rss-feeds-ending-public-api-access-because-of-ai-bots/).
