The **Statistics** section shows how visitors and bots find and read your site, and highlights concrete actions editors can take. It appears in the admin when the optional statistics module is installed; a developer enables it with [Turn on statistics](aronia:$add-statistics).

All numbers are scoped to a single site. On multi-site hosts, switch sites using the site switcher.

## To do

**Statistics** opens on **To do**, listing at most 20 actionable findings (8 of any one kind) from the last 28 days ordered by impact within each group.

:::adminShot{shot=statistics pins="tabs findings act dismiss numbers"}
1. **Tabs:** To do, Pages, Searches, Missing pages, and Sources.
2. **Finding:** how often it occurred, what it affects, and why it matters.
3. **Action button:** starts the fix directly, such as creating a new page titled with the search term.
4. **Dismiss:** hides the finding for everyone on the site.
5. **Site summary:** separate charts for human views and AI bot fetches, plus the most-viewed pages.
:::

| Finding | What it means | Suggested action |
|---|---|---|
| "…" finds nothing | Visitors searched for this term at least 3 times by default, and the most recent search returned 0 results. | **Create a page** covering the topic, or add the term to an existing page. |
| "…" finds pages, but few open them | At least 10 searches occurred by default, with a click-through rate of 10% or less. Results may not look relevant. | **See results**, then review the titles and summaries of the matching pages. |
| An address doesn't exist | Visitors hit this 404 URL at least 3 times, often from a broken link or a moved page. | **Create redirect**. Aronia suggests the closest existing page when available. |
| AI search hasn't fetched a page since it changed | AI bots fetched the page at least 5 times in the last 28 days, and an AI search crawler fetched it before it was published more than a week ago, but none has returned since. Their answers may be stale. | Usually no action needed. **Open page** to verify the published content. |
| AI bots ask for an address that doesn't exist | AI bots asked for this 404 URL at least 3 times, and people have not asked for it at least 3 times. Addresses people also ask for at least 3 times appear as missing pages instead. | **Create redirect** so crawlers reach the right URL. |
| A popular page, not updated in a year | Viewed at least 50 times in the period, and last published over a year ago. | **Open page** to verify the content is still accurate. |

Once a redirect is published, its missing-URL finding clears from the list. A `410` redirect clears the finding too, because the address is retired and no longer reported as missing. To see all redirects for the site, open [Redirects](aronia:$admin-content) in Content.

A dismissed finding reappears if its count doubles or after 90 days. Click **Undo** to restore it immediately.

The admin **Home** screen also surfaces up to four findings under **Worth a look**: the chosen site's top four, or, under All sites, up to four findings round-robin across at most six readable sites: first findings in turn, then second findings, and so on, until four are shown.

## Pages

**Pages** lists every published page with its view count, trend, and AI fetch count, including pages with zero views.

:::adminShot{shot=statistics-pages pins="period filters list page"}
1. **Period:** last 7, 28, or 90 days.
2. **Filters:** rising views (up over 10%, with at least 20 views in the period or the period before) or falling views (down over 5%, same guard), pages AI search has never fetched (published over 7 days ago) or fetched before their last update but not since, pages read less (views down 20% or more and AI fetches down no more than 5%, with at least 20 views and 20 AI fetches in the period before; not available for the 90-day period), and pages not updated in over a year.
3. **Page list:** sort by views or fetches, then select a page to inspect its details.
4. **Page details:** daily views with publish markers, every AI-search bot that fetched the site in the last 28 days (with when it last fetched the page, or that it never has, and whether that fetch was before or after the page's last publish) plus other AI bots that fetched the page, and search terms that led to the page.
:::

Trend percentages compare the daily average for the selected period against the preceding period, excluding today. Pages show **New** when there was no prior traffic to compare or when views are up over 500%, and **Too early to compare** when counting did not cover the preceding period.

The same metrics appear in the entry editor's **Details** tab. When unpublishing or deleting a page, the confirmation dialog displays its views and fetches from the last 28 days.

## Searches, missing pages, and sources

- **Searches:** lists terms visitors searched for, the latest result count, and the share of searches that led to a click. Expand a row to see which pages visitors opened. Terms searched fewer than three times by default (`Aronia:Statistics:MinTermSearches`) are hidden.
- **Missing pages:** lists 404 URLs requested by visitors or bots.
- **Sources:** shows referring sites for visitors and crawler categories for bots. Bots are classified by their user-agent string.

## What you can see

Every built-in role can view statistics. If your permissions cover only part of the site, **To do** and **Pages** show only the pages you can access, and the site-wide tabs and findings (searches, missing pages, and sources) are hidden.

## When something looks wrong

- **Nothing is counted yet:** the front end has not sent any data yet.
- **Nothing is counted here:** collection is turned off on this host (for example, in development).
- **This is a copy, and nothing is counted here:** the host's database was restored from another environment. Counting pauses on non-production hosts until the database is adopted; a production host keeps counting. Counts from the restored period are discarded at flush (forwarder batches are dropped), so adopting resumes counting from that point only; nothing counted while restored appears afterwards.
- **Numbers suddenly drop to zero:** the front end's service token was likely revoked, which happens if the user who created it logs out that session or is disabled. An administrator must create a new token.

Aronia's totals will not match other analytics tools. See [How statistics are counted](aronia:$statistics) for why, and for details on what is stored.
