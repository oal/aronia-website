**Statistics** shows how people and AI find and read the site, and what is worth doing about it. You see the section when the host has the optional module. A developer sets it up with [Turn on statistics](aronia:$add-statistics).

The numbers are for one site at a time. On a host with several sites, choose one in the site switcher.

## To do

The section opens on **To do**: findings from the last 28 days that somebody can act on, most worth doing first in each group.

:::adminShot{shot=statistics pins="tabs findings act dismiss numbers"}
1. **Tabs:** To do, Pages, Searches, Missing pages, and Sources.
2. **A finding:** how often it happened, what it is about, and why it matters.
3. **What to do:** the button starts the work, here a new page titled with the search.
4. **Dismiss:** puts the finding away for everyone on the site.
5. **The site's numbers:** what people read and what AI fetched, each with its own chart, and the most read pages.
:::

| Finding | What it means | What you can do |
|---|---|---|
| "…" finds nothing | People searched for this at least three times, and the latest search gave no results. | **Create a page** that answers it, or add the word to a page that already does. |
| "…" finds pages, but few open them | At least ten searches, and at most one in ten led to a click. The results probably don't look like an answer. | **See results**, then look at the titles and summaries of the pages it finds. |
| An address doesn't exist | People asked for it at least three times. It is often an old link or a page that moved. | **Create redirect**. The closest page is suggested when there is one. |
| AI search hasn't fetched a page since it changed | AI search bots know the page, but none has come back since it was published over a week ago. Their answers may be out of date. | Usually nothing. **Open page** to check that the change was as you meant it. |
| AI bots ask for an address that doesn't exist | As a missing page, but asked for by bots. | **Create redirect**, so the bot finds the right page. |
| A popular page, not updated in a year | It was viewed at least 50 times, and was last published over a year ago. | **Open page** and check that it is still right. |

A redirect works once it is published, and the address then leaves the list.

A dismissed finding comes back if its count has doubled, or after 90 days. **Undo** brings it back at once.

**Home** shows the first four findings under **Worth a look**.

## Pages

Every published page, with its views, how they changed, and how often AI fetched it. Pages nobody read are there too.

:::adminShot{shot=statistics-pages pins="period filters list page"}
1. **Period:** the last 7, 28, or 90 days.
2. **Filters:** pages that rise or fall, that AI search hasn't fetched since they changed or ever, or that weren't updated in a year.
3. **Pages:** sort by views or by fetches. Choose a page to see its own numbers.
4. **The page's numbers:** its views by day with each publish marked, what AI has fetched, and the searches that led to it.
:::

A change compares the average day in the period with the period before, and leaves out today. It reads **New** when there was nothing, or almost nothing, to compare with, and **Too early to compare** when counting hadn't begun yet.

The same numbers are in the entry editor's **Details** tab. When you unpublish or delete a page, the dialog says how much it was viewed and fetched in the last 28 days.

## Searches, missing pages, and sources

**Searches** lists what people typed in the site's search, how many results the latest search gave, and how many searches led to a click. Open a row to see which pages people chose. Terms searched for fewer than three times aren't shown.

**Missing pages** lists addresses that lead nowhere, for people or for AI and other bots.

**Sources** shows where people come from and why bots fetch pages. Bots are counted by what they identify as.

## What you can see

Everyone with a built-in role can read statistics. If your role covers only part of the site, you see **To do** and **Pages** with the pages you are responsible for. The other tabs and the findings about searches and addresses are about the whole site, so they aren't shown.

## When something looks wrong

If the section says **Nothing is counted yet**, the site hasn't sent anything. If it says **Nothing is counted here**, counting is off on this host, as in development.

If the numbers stop from one day to the next, the site's token was probably revoked. That happens when the person who made it signs that connection out, or is disabled. Whoever runs the site has to make a new one.

The numbers won't match another analytics tool's. [How statistics are counted](aronia:$statistics) says why, and what is stored.
