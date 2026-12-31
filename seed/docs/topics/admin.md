Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents), except previews, which read through the Query API under a preview token. Every click goes through the same permissions, validation, and approval checks.

The screenshots in these pages come from the admin running on demonstration content and are recaptured with every Aronia release. Hover over a number to see what it refers to, or expand a screenshot for a closer look.

## Finding your way around

:::adminShot{shot=home pins="sections workingIn search"}
1. **Sections:** Home, Content, Assets, Changesets, [Forms](aronia:$forms#the-inbox) (when the host has the forms package), [Statistics](aronia:$admin-statistics) (when the host has the module), People, System, and Settings. The other sections always show; Forms and Statistics appear only when the host has them, People only with the `users.manage` permission, and System only with `webhooks.manage`, `jobs.run`, or `handlers.manage`.
2. **Working-in bar:** choose whether your edits go to the **shared draft**, into an **open** [changeset](aronia:$changesets) (the switch lists up to 50 open ones), or into a new changeset when you may create one.
3. **Search:** search entries in the current site and layer, including shared entries (`Ctrl+K`, or `⌘K` on a Mac). Under **All sites**, search covers every site. Words that are only stop words, like "about", still find titles.
:::

**Home** shows what needs your attention: changesets waiting for your review, your own changesets in flight (open, in review, or approved), scheduled publishes, recent edits, open agent changesets, and, when the host has the Statistics module and is collecting findings and there are any, up to four findings worth a look.

The changesets waiting for your review appear only if you can approve, and **Recently published** only when a site has a preview address and you may create preview tokens. **Recently published** lists the most recently published changesets, each with **Compare** to see its pages before and after (see [Compare on the pages](aronia:$admin-review)).

### Several sites

When the host serves [more than one site](aronia:$sites), the site switcher lists each site by a label translated into the UI language, then by its untranslated label, falling back to its host, then its id, when no label is set. Users with access to more than one site also see **All sites**. The choice is kept per browser tab.

Each site shows its favicon, loaded from `/favicon.ico` on the site's origin (falling back to `/favicon.svg`). If neither exists, the admin shows the site's initials on a colored background.

Home, the Changesets list, and search follow the selected site. Under **All sites**, all three cover every site the person can read. The media library, People, System, and an individual changeset's review page cover every site. Changesets can span sites, and the Changesets list names the sites each one touches.

Pages, menus, and site settings belong to one site, so under **All sites**, **Content** shows a card per site instead of a page tree. Each card shows the site's root page, how many changesets touching it wait for review (shown as `20+` above twenty), and an **Open** button that switches the whole admin to that site. Beside the cards, **Content** lists only assets and types whose entries can be shared across sites, such as authors.

Creating an entry of a type limited with `[AllowedIn]` sends its site. The admin uses the only allowed site, the current site when the type is allowed there, or asks for the site in the create dialog when several are allowed and none is current, such as under **All sites**. A reference field's **Create new…** offers only types the entry can refer to.

The editor previews an entry at its own site's preview address. A shared entry, such as an author, previews through a page that uses it. If your grants do not cover shared entries, for example a grant limited to one site, shared entries open read-only as **Shared across sites**.

The other pages in this section cover each part of the admin in turn: [pages and entries](aronia:$admin-content), [the entry editor](aronia:$admin-editor), [the media library](aronia:$admin-media), [people](aronia:$admin-people), and [system](aronia:$admin-system). Two pages cover tools outside the main sections: the [full-screen preview](aronia:$admin-preview) fills the window and lets you edit directly on the page, and [the assistant](aronia:$admin-assistant), when enabled on your host and you have the `assistant.use` permission, makes changes you describe in plain language.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** and **Norwegian Bokmål** (`nb`) and are checked against **WCAG 2.2 AA**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project; a computed value uses the same `{type}.{computed}` and `{type}.{computed}:description` keys. The source generator validates resource keys at compile time: an unknown key is `ARN0031` (an error), and a missing translation is the `ARN0032` warning.
