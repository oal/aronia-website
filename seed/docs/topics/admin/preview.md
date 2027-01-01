A page opens on the stage as it is on the real site, with your unpublished edits in it. You can look around the site there, change what you see, or write in another language, without going to another view.

:::adminShot{shot=preview pins="page modes view panel"}
1. **The page:** the site itself, with the draft or the request you work in.
2. **Browse, Edit, Translate:** what a click on the page does.
3. **How the page is shown:** its width, Reload, and Open in a new tab.
4. **The panel's button:** opens and closes the panel, so the page can have the whole window.
:::

## Open it

Choose a page in the panel's **Site** tab, or find it with `Ctrl+K`. On a request's page, choose **Preview** in the bar's "…" menu to open the request's first page with its changes.

The address in the browser holds the page, the language, and the request you work in. You can reload, go back, or send the link to a colleague who can sign in.

An entry without a page of its own, such as an author, is shown on a page that uses it. If several do, you pick one. A page whose address needs a field that is empty, such as a date, asks for it on the stage.

## The modes

| Mode | What it does |
|---|---|
| **Browse** | The page works as on the site. Follow its links, and the admin opens the page you come to. Double-click a text to get **Edit this**. |
| **Edit** | Click what you want to change. A type in [write mode](aronia:$admin-editor#write-mode) shows its document instead of its page. |
| **Translate** | The form, with another language beside each field. See [Translating in the admin](aronia:$localization#translating-in-the-admin). |

An existing entry opens in Browse, and a new one in Edit. The mode stays as you go from entry to entry. A mode you can't use isn't shown. While you browse, colleagues can still edit the page.

On a phone, the bar has one **Edit** button. Press it again to go back to browsing. The language and the page's width are in the "…" menu.

## How the page is shown

Choose **Desktop**, **Tablet**, or **Phone** from the button with a screen icon in the bar. The page is laid out at that width and scaled to fit. The same menu has Reload and Open in a new tab.

On an address that isn't an entry, such as a search page, the bar says that there is nothing to edit there.

## Edit on the page

Choose **Edit**. Double-click a heading or another plain text to write in it where it stands, or focus it with the keyboard and press Enter. Enter keeps the text, and Escape takes it back. In a text with several lines, `Ctrl+Enter` keeps it. Your change is saved as a draft where **Edits go to** says.

If the page refreshes while you are editing a field, the refresh waits until the edit ends, and a refresh already under way changes neither the text you typed nor the caret.

An empty field that has a placeholder shows its hint on the page when the site renders hints. Double-click a plain-text hint to write there. Click another hint to open its field. The hint is never saved as the value, and it comes back when the field is cleared. Pages in a [review](aronia:$admin-review#compare-on-the-pages) hide hints.

### Other fields

Any other field with a region on the page opens over the page, with the same editor as in the form. That includes an image, formatted text, a link, a list, a number, and a date.

- **On a computer**, click it. The field opens beside its place on the page, or in a dialog when there is no room. Click something else on the page to go to that field. A link is followed when you click it, so use Alt-click, or `Alt+Enter` from the keyboard.
- **On a phone**, tap it. The field opens in a drawer over the foot of the page. Drag the handle up for more room, and swipe down to close it.

In a list, **All of …** shows the whole list instead of the one item. Closing a field keeps your changes, because they are already saved to the draft. **Undo changes** takes back what you changed since you opened the field, and keeps what a colleague saved in the meantime. If something you typed isn't finished, such as half a number, the admin asks before it closes the field.

While **All fields** stands open beside the page, a click goes to the field in the form instead. The same happens on a site whose preview package is too old to open fields over the page.

### Content from another entry

A part of the page can belong to another entry, such as an author or a menu. Click it, and the admin says whose it is and that a change shows on every page that uses it. **Edit** opens that entry at the field.

### When someone else is editing

If someone else is editing the page, the fields they have claimed cannot be edited in place on the page; the form shows who has them, with **Take over**, and the other fields stay editable. If they hold a lease on the whole entry, a strip over the bar says who. See [Editing together](aronia:$admin-together).

## What it needs

You need a site with [live preview](aronia:$preview) set up. A Razor site in the host has it already. Without a preview address, or without the right to create preview tokens, the stage shows the entry's form instead.
