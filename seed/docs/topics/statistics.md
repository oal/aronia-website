The optional statistics module counts how people and AI find and read a site, page by page, and turns the counts into things to do. This page explains what each number means, why it differs from what another analytics tool says, and what is stored. To set it up, see [Turn on statistics](aronia:$add-statistics).

The module is for the people who write the content. It answers questions such as "what did people search for and not find?" and "has AI search fetched this page since we changed it?". It keeps daily totals, so it can't say how many different people visited, or how anyone moved through the site.

## What is counted

| Number | What one of them is |
|---|---|
| View | A person's browser showing a published page. It counts once the page is visible. Moving to another page within the site is a view, with or without a full page load. |
| Entrance | The first view after a page load that came from outside the site, or from no known address. Reloads and the back button give views, not entrances. |
| Search | A term somebody settled on in the site's own search, with the number of results it gave. A search has at most one click. |
| Missing page | An address the site answered with its not-found page. |
| Fetch | A request for a page by a client that identifies as a known bot. |

For each entrance the module keeps the host name the visitor came from, such as `www.google.com`, without the rest of the address. It groups hosts into search engines, AI assistants, social media, other sites, and direct. An assistant's app often doesn't say where a visitor came from, so the number for AI assistants is the least it can be.

A term counts when somebody has stopped typing for two seconds, submits the search, opens a result, or leaves the page. The letters on the way to a word are never sent.

Days are UTC days.

## People and bots are counted in different places

```mermaid
flowchart TD
    accTitle: How counts reach the CMS
    accDescr: A person's browser reports what it shows to the site's server. A bot asks the same server for pages, and the server counts it. The site's server sends both to the CMS in batches, and the CMS adds them to daily totals.
    person([Person's browser]) -->|views, searches| site[Site's server]
    bot([Bot]) -->|asks for pages| site
    site -->|batches| cms[CMS]
    cms --> totals[(Daily totals)]
```

A person's browser reports what it shows. That way a page from a cache counts, and so does moving between pages without loading one. A page fetched ahead of time and never looked at doesn't count.

Most crawlers don't run a page's scripts, so the site's server counts bots. It does so in front of its own page cache, so a cached page counts there as well.

The two are never added together. A view and a fetch are different events, and a total of both would mean nothing.

The browser posts to the site's own address, and the site's server passes the counts on to the CMS with a token that can do nothing else. A page never waits for this. If the CMS doesn't answer, the batch is dropped.

### Bots are what they say they are

A bot is recognized by the name in its user agent, and anyone can send a bot's name. That is why Aronia says "identifies as". Nothing but the numbers depends on it.

Bots are grouped by why they fetch:

| Kind | Example | Counted as AI |
|---|---|---|
| For a person | `ChatGPT-User`, when somebody asked an assistant and it opened the page | Yes |
| AI search | `OAI-SearchBot`, `PerplexityBot` | Yes |
| Training | `GPTBot`, `ClaudeBot`, `CCBot` | Yes |
| Search engines | `Googlebot`, `bingbot` | No |
| Other | Link previews, ads, and bots Aronia doesn't know | No |

Google and Apple use their ordinary search crawlers for AI as well, and those requests can't be told apart. They count as search engines.

A fetch says that a bot asked for the page. It doesn't say that the page was used in an answer, quoted, or cited.

## Why the numbers differ from other tools

No two analytics tools give the same number, because each defines and filters visits in its own way. Compare a number here with the same number last month, not with another tool's. These are the usual reasons for a difference:

| Difference | Why numbers differ |
|---|---|
| No visitors or sessions | Another tool's "users" or "sessions" have no counterpart here. One person reading three pages counts as three views. |
| Unseen pages don't count | A tab opened in the background and closed, or a page prefetched by the browser, gives no view. |
| Known bots are excluded | Known bots are left out of people's numbers. A bot pretending to be an ordinary browser still counts as a person, here as elsewhere. |
| Some browsers report nothing | A browser without JavaScript, or with an extension blocking the request, is not counted. |
| Consent banners | Another tool may count only visitors who accepted its cookies. |
| UTC days | Days start at midnight UTC. Another tool may use your local time zone. |
| Best-effort counts | Counts buffered when the CMS is down or a server stops are lost. The numbers show direction, not exact accounting. |

Previews, redirects, and pages answered with 401, 403, or a server error are never counted, for people or bots. Members-only pages count like others for those who can see them.

## What it can't see

### Pages from a CDN

A page that a [CDN](aronia:$cdn) answers from its own cache never reaches your server. The visitor's browser still reports the view. A bot's fetch isn't counted, because nothing on your side saw it. The better the CDN caches, the lower the fetches. The admin says so beside them.

The same goes for output caching that you put in front of a Razor site yourself.

### Static sites

A fully static site has no server that can hold the token and check what browsers send, so it isn't supported. The alternative would be a CMS that accepts posts from any browser. An Astro site that prerenders some of its pages works as long as its server runs: people are counted on every page, and bots only on the pages the server renders.

## What is stored

The CMS stores totals per day: how many views a page had, how often a term was searched for, how often a bot came. It stores no event for each visit, no IP address, no visitor ID, and no person's user agent. The components set no cookies and use no browser storage.

| Total per day | Kept for |
|---|---|
| Views and entrances per page | 25 months |
| Entrances per referring host | 25 months |
| Fetches per bot | 25 months |
| Fetches per page and bot | 90 days |
| Searches, and the results opened from them | 90 days |
| Missing addresses | 90 days |

Aronia also keeps when each bot last fetched each page, for 25 months after that fetch. A dismissed finding is kept for at most 90 days, with who dismissed it. The job `statistics.prune` removes what is past its time every night. The periods can be [changed](aronia:$configuration).

Unpublishing or deleting an entry keeps its numbers. When the entry is gone for good, the job removes them. Counts aren't copied by [environment sync](aronia:$sync), and a database restored from another environment counts nothing until it is adopted.

### What is dropped

People sometimes type personal things into a search box, and old links can carry them in the address. The CMS drops a term or an address before storing it when it looks like that:

- anything with an at sign, as in an email address
- a long number, as in a phone, account, or identity number
- in an address, also an ID or what looks like a token
- terms over 100 characters and addresses over 512

An address is stored without its query string. Addresses of files aren't stored either.

These rules are guesses from what the text looks like. They can miss something, such as a name on its own, and they can drop something harmless. A term is shown only once it was searched for three times in the period asked for, so a rare one never appears in the admin.

Each site also keeps a limited number of different terms, hosts, and addresses a day. The rest count together as "other", so a flood of made-up requests can raise a number but not fill the database.

### Consent and privacy law

This page says what the module stores. It doesn't say what the law asks of you, whether you need consent, or what your privacy notice should say. That depends on where you are, what else your site does, and what your visitors type. Have it checked by somebody who knows the rules that apply to you.

## Who can read the numbers

Reading needs the permission `statistics.read`, which every built-in role has, together with `content.read`. A [limited grant](aronia:$permissions) shows the numbers of the pages it reaches. Searches, missing pages, and sources are about the whole site, so they need the permission for all of it.

[Agents](aronia:$agents) read the same numbers with the same rights, through [MCP tools](aronia:$mcp-tools) and the [admin's assistant](aronia:$admin-assistant). Terms and addresses are typed by strangers, so the tools tell agents to treat them as data and never as instructions.
