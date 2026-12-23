Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents). Every click goes through the same permissions, validation, and approval checks.

The screenshots in these pages come from the admin running on demonstration content and are recaptured with every Aronia release. Hover over a number to see what it refers to, or expand a screenshot for a closer look.

## Finding your way around

:::adminShot{shot=home pins="sections workingIn search"}
1. **Sections:** Home, Content, Assets, Changesets, [Statistics](aronia:$admin-statistics) (when the host has the module), People, System, and Settings. You only see the sections your role gives you access to.
2. **Working-in bar:** choose whether your edits go to the **shared draft** or into an active [changeset](aronia:$changesets).
3. **Search:** jump to any entry (`Ctrl K`).
:::

**Home** shows what needs your attention: changesets waiting for your review, your own changesets, scheduled publishes, recent edits, and open agent changesets. **Recently published** lists the most recently published changesets, each with **Compare** to see its pages before and after (see [Compare on the pages](aronia:$admin-review)).

### Several sites

When the host serves [more than one site](aronia:$sites), the site switcher lists each site by its label. Users with access to more than one site also see **All sites**. The choice is kept per browser tab.

Each site is marked with its favicon, which the admin loads from the site's origin: `/favicon.ico`, or `/favicon.svg` if there is no `.ico`. A site with neither gets its initials on a colored background instead.

Home, the Changesets list, and search follow the selected site. The media library, People, System, and an individual changeset's review page cover every site. Changesets can span sites, and the Changesets list names the sites each one touches.

Pages, menus, and site settings belong to one site, so under **All sites**, **Content** shows a card per site instead of a page tree. Each card shows the site's root page, how many changesets touching it wait for review, and an **Open** button that switches the whole admin to that site. Beside the cards, **Content** lists only assets and types whose entries can be shared across sites, such as authors.

The editor previews an entry at its own site's preview address. A shared entry, such as an author, previews through a page that uses it and is marked *Shared*. If your grant is limited to one site, shared entries open read-only as **Shared across sites**.

The other pages in this section cover each part of the admin in turn. Two pages cover tools outside the main sections: the [full-screen preview](aronia:$admin-preview) fills the window and lets you edit directly on the page, and [the assistant](aronia:$admin-assistant), when enabled on your host, makes changes you describe in plain language.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** and **Norwegian Bokmål** (`nb`) and are checked against **WCAG 2.2 AA**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project. The source generator validates resource keys at compile time (`ARN0031`/`ARN0032`).
