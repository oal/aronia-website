Serve the admin, the APIs, and sign-in from a CMS hostname that is different from the public site's hostname, and set the security headers that site pages send. This guide applies to a host that renders the site with `Aronia.Razor`, which serves the site and the CMS from one process, and to a proxy that sends `/admin` and the APIs to the host and everything else to a front end.

Both hostnames can be one, including in production, which is simpler to run, or separate, which keeps public page scripts out of the admin's browser origin. For how Aronia decides which surface answers on which hostname, see [Identity, access, and security](aronia:$security). [Configuration](aronia:$configuration) lists every key.

## Give the CMS its own hostname

:::callout{tone=warning title="A shared hostname lets page scripts act as the editor"}
The browser then treats the site and the admin as one origin. A script injected into a public page (such as a third-party tag or an injection bug in a template) runs with the session of any editor who visits the page and can call the Authoring API as that editor, within their permissions. `HttpOnly` cookies and the admin's Content Security Policy do not stop same-origin requests.
:::

Actions requiring step-up verification still require the user, unless they stepped up a moment ago.

Give the CMS its own hostname alongside the site's origin:

```json
{
  "Aronia": {
    "Sites": { "main": { "Origin": "https://www.example.com" } },
    "Admin": { "Origin": "https://cms.example.com" },
    "Identity": { "Issuer": "https://cms.example.com" }
  }
}
```

`Aronia:Admin:Origin` is where people open the CMS; when it isn't set, the issuer's origin is used. Set `Aronia:Identity:Issuer` to the same hostname, because sign-in, its links, and the OAuth metadata live at the issuer's hostname. With separate hostnames, each hostname serves only its own routes, except that if `Identity:Issuer` is a different host from `Admin:Origin`, the issuer host also serves the CMS surfaces. The example above keeps them identical:

- The admin, the Authoring and Query APIs, sign-in, MCP, and `/.well-known` are served on the CMS hostname (and on the issuer hostname when it is a different host), and their cookies belong to those hostnames alone.
- The site's pages are served on the site hostname, so scripts on public pages cannot run on the admin's origin, and `/admin` or `/api` on the site hostname remain free for pages.
- Any other hostname, such as the IP address a load balancer probes, gets the site's pages and `/health`. If not every rendered site has an origin distinct from the CMS's, it also gets the CMS surfaces.
- The app's own endpoints and static files respond on every hostname, except that a page your app renders as the site from an endpoint (such as a search page) returns `404` on the CMS hostname.

Two hostnames under one domain (`www.example.com` and `cms.example.com`) are enough because browsers treat them as two origins. The host goes by the `Host` header, so a proxy in front must pass it on.

`dotnet aronia doctor` reports a site that shares the CMS's hostname as a note (`sharedHostName`), not as a warning, and outside development the host logs a warning at startup for each site it renders at the CMS's own address. If you keep a single hostname, avoid loading third-party scripts on the site's pages and send a strict Content Security Policy there.

## The site's own headers

`Aronia.Razor` and the Astro and TanStack Start adapters send these headers with the site's pages, unless your app sets them itself:

- `X-Content-Type-Options: nosniff`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Content-Security-Policy: frame-ancestors 'self'`, so no other site can show your pages in a frame. In the admin's preview, the admin's origin is added automatically.

To let another site frame your pages, list it in `frameAncestors` (`FrameAncestors` in Razor).

With `contentSecurity` (`ContentSecurity` in Razor), pages get a full policy. The starters set it; an existing site gets it when you add the option. It allows the site's own files, inline styles, and images and media over `https`, and blocks other sites' scripts, styles, fonts, frames, and form targets until you [list them](aronia:$deploy#allow-scripts-from-other-sites). Inline scripts are blocked too, except the ones the framework writes, which are allowed by hash.

If your app sets a `Content-Security-Policy` on a response, that policy replaces the one from `contentSecurity`. It only gets a `frame-ancestors` added when it has none.

The exception is a page in Astro with `contentSecurity`: Astro writes its own policy over one set with `Astro.response.headers`. To forbid framing for one page, add this to the page's frontmatter:

```ts
Astro.csp?.insertDirective("frame-ancestors 'none'");
```

The rest of the policy stays, and `frameAncestors` isn't added. It has no effect under Astro's development server, which sends no policy. To send a whole policy of your own, set it on an endpoint's `Response`, or in a middleware that runs after `aroniaMiddleware` in a `sequence`.

A page nobody may frame can't be shown in the admin's preview either.

The headers don't cover:

- Files the front end's static server sends itself, such as stylesheets and `public/`.
- Pages Astro prerenders. Their policy is a `<meta>` element, which can't say who may frame them. Add the headers in the web server in front.
- `Strict-Transport-Security`, which belongs to your proxy.

If your images are served over plain `http` from another address, list that address in `images`.

## Check it worked

1. Open the admin at the CMS hostname and a page at the site hostname. The site hostname keeps `/admin` and `/api` free for your pages.
2. Run `dotnet aronia doctor` and check that a shared hostname shows as the note `sharedHostName`, or that no shared-host warning is logged at startup.
3. Load a page from the site hostname and check the response headers for `X-Content-Type-Options`, `Referrer-Policy`, and `Content-Security-Policy`, or the stricter policy from `contentSecurity`.
