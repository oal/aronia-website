Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents). Every click goes through the same permissions, validation, and approval checks.

The screenshots in these pages come from the admin running on demonstration content and are recaptured with every Aronia release. Hover over a number to see what it refers to, or expand a screenshot for a closer look.

## Finding your way around

:::adminShot{shot=home pins="sections workingIn search"}
1. **Sections:** Home, Content, Assets, Changesets, People, System, and Settings. You only see the sections your role gives you access to.
2. **Working-in bar:** choose whether your edits go to the **shared draft** or into an active [changeset](aronia:$changesets).
3. **Search:** jump to any entry (`Ctrl K`).
:::

**Home** shows what needs your attention: changesets waiting for your review, your own changesets, scheduled publishes, recent edits, and open agent changesets. **Recently published** lists the most recently published changesets, each with **Compare** to see its pages before and after (see [Compare on the pages](aronia:$admin-review)).

### Several sites

When the host serves [more than one site](aronia:$sites), the site switcher offers each site by its label, and **All sites** for someone whose access reaches several. The choice is kept per browser tab. Home, the Changesets list, and search follow it; the media library, People, System, and a changeset's own page cover every site. Pages, menus, and site settings belong to one site, so under All sites Content shows no tree: it shows a card per site, with its root page and how many changesets touching it wait for review, and **Open** chooses that site for the whole admin. Beside the cards, Content lists only assets and the types whose entries may be shared, such as authors. Changesets can span sites, and the list names the sites each one touches. The editor previews an entry on its own site's preview address. A shared entry, such as an author, previews through a page that uses it, and is marked *Shared*; for someone whose grant is limited to one site it opens read-only, as **Shared across sites**.

The pages listed at the end of this one cover each part of the admin in turn. Two go beyond the main sections: the [full-screen preview](aronia:$admin-preview) fills the window and lets you edit directly on the page, and [the assistant](aronia:$admin-assistant), when enabled on your host, makes changes you describe in plain language.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** and **Norwegian Bokmål** (`nb`) and are checked against **WCAG 2.2 AA**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project; the source generator validates resource keys at compile time (`ARN0031`/`ARN0032`).
