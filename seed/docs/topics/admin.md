Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It is a first-party surface—never a second system with its own rules: every click calls the same [Authoring API](aronia:$apis) operations as the [CLI](aronia:$cli) and [MCP](aronia:$agents), enforcing identical permissions, validation, and approval checks.

The pictures in these pages come from the admin itself, running on demonstration content, and are captured again with every Aronia release. Point at a number to see what it refers to, or expand a picture for a closer look.

## Finding your way around

:::adminShot{shot=home pins="sections workingIn search"}
1. **Sections:** Home, Content, Assets, Changesets, People, System, and Settings. You only see the sections your role gives you access to.
2. **Working-in bar:** choose whether your edits go to the **shared draft** or into an active [changeset](aronia:$changesets).
3. **Search:** jump to any entry (`Ctrl K`).
:::

**Home** shows what needs you today: changesets waiting for your review, your own changesets, scheduled publishes, what you edited recently, and the changesets agents have open.

The pages listed at the end of this one cover each part of the admin in turn. Two of them go beyond the sections above: the [full-screen preview](aronia:$admin-preview) shows the site at the size of the window and lets you edit on the page, and [the assistant](aronia:$admin-assistant), if your host has it, makes changes you ask for in words.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** and **Norwegian Bokmål** (`nb`) and are checked against **WCAG 2.2 AA**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project; the source generator validates resource keys at compile time (`ARN0031`/`ARN0032`).
