// The design of the Aronia book. build.py writes the docs as calls to these functions. The colors and the headings are the
// website's (DESIGN.md): Midnight for the cover and the parts, ink on white for reading.
#import "@preview/merman:0.7.0": mermaid

#let night = rgb("#0b0920")
#let night-ink = rgb("#f1f2fb")
#let night-ink-2 = rgb("#b6badc")
#let night-ink-3 = rgb("#8f93bb")
#let night-line = rgb(195, 201, 242, 50)
#let peri = rgb("#c3c9f2")

#let ink = rgb("#1b1838")
#let ink-2 = rgb("#55517a")
#let line-color = rgb("#dcdeef")
#let accent = rgb("#4c5fc4")
#let wine = rgb("#8a1a4e")
#let pin-color = rgb("#c92c74")
#let ground = rgb("#f5f5fc")

#let sans = "Figtree"
#let serif = "Source Serif 4"
#let mono = "JetBrains Mono"

#let margin = 22mm
#let tones = (
  note: (color: rgb("#4c5fc4"), fill: rgb("#f3f4fd")),
  tip: (color: rgb("#1c7048"), fill: rgb("#eef8f2")),
  warning: (color: rgb("#94540a"), fill: rgb("#fdf6ea")),
)

#let part-number = counter("part")
#let chapter-number = counter("chapter")

// ---- Text ----

#let small(size: 8.4pt, weight: 400, fill: ink, tracking: 0pt, body) = text(font: sans, size: size, weight: weight, fill: fill, tracking: tracking, body)

// A place where a line may break. It adds no character, so code copied from the book is right.
#let cut = box()

// Inline code, in the pieces a line may break between.
#let c(..parts) = parts.pos().map(p => raw(p)).join(cut)

#let keys(text-) = box(inset: (x: 2.5pt), outset: (y: 2pt), radius: 2pt, stroke: .5pt + line-color, small(size: .82em, weight: 550, text-))

#let divider = align(center, block(above: 1.4em, below: 1.4em, line(length: 24pt, stroke: .8pt + accent)))

// ---- Blocks ----

// Code: runs of lines, each (language, text). A line too long for the page goes on under itself, indented. A block of up to 18
// lines stays on one page; a longer one never leaves fewer than three lines on a page.
#let code-line(l) = {
  if l.text.trim() == "" { return block(above: 0pt, below: 0pt, height: .7em) }
  let indent = l.text.len() - l.text.trim(" ", at: start).len()
  let long = l.text.split(" ").any(word => word.len() > 40)
  block(above: 0pt, below: 0pt, par(hanging-indent: (indent + 2) * .6em, {
    if long {
      show regex("[/,&?={(\\[.:;)]"): m => m + cut
      l.body
    } else { l.body }
  }))
}

#let code(..parts) = {
  let count = parts.pos().map(((_, body)) => body.split("\n").len()).sum()
  let short = count <= 18
  block(
    width: 100%, fill: ground, stroke: .5pt + line-color, radius: 4pt, inset: (x: 9pt, y: 8pt), above: 1.3em, below: 1.4em, breakable: not short,
    {
      set par(justify: false, leading: .56em, spacing: 0pt, linebreaks: "simple")
      set text(font: mono, size: 7.6pt, hyphenate: false, features: (calt: 0, liga: 0), fill: ink)
      show raw: set text(font: mono, size: 7.6pt)
      let last-part = parts.pos().len() - 1
      for (i, (lang, body)) in parts.pos().enumerate() {
        show raw.where(block: true): it => {
          let lines = it.lines.map(code-line)
          let stacked(l) = block(above: 0pt, below: 0pt, breakable: false, stack(spacing: .56em, ..l))
          if short or lines.len() < 7 { stacked(lines) } else {
            let rows = (stacked(lines.slice(0, 3)), ..lines.slice(3, -3), stacked(lines.slice(-3)))
            for (n, row) in rows.enumerate() { if n > 0 { v(.56em, weak: true) }; row }
          }
        }
        if i > 0 { v(.56em, weak: true) }
        raw(body, block: true, lang: if lang == "text" { none } else { lang })
      }
    },
  )
}

#let data(columns, header, ..cells) = block(above: 1.2em, below: 1.4em, {
  set text(font: sans, size: 8.4pt, hyphenate: true)
  // The optimized line breaks let a word run out of a narrow cell.
  set par(justify: false, leading: .5em, spacing: .7em, linebreaks: "simple")
  show raw: set text(size: 7.5pt)
  set table.cell(breakable: false)
  table(
    columns: columns, column-gutter: 11pt, inset: (x: 0pt, y: 5pt), align: left + top,
    stroke: (_, y) => (bottom: if y == 0 { .8pt + ink-2 } else { .5pt + line-color }),
    table.header(..header.map(h => { set text(weight: 650); h })),
    ..cells,
  )
})

#let callout(tone, title, body) = {
  let t = tones.at(tone, default: tones.note)
  block(
    width: 100%, fill: t.fill, stroke: (left: 2pt + t.color), radius: (right: 4pt), inset: (left: 11pt, right: 12pt, y: 9pt),
    above: 1.3em, below: 1.4em, breakable: false,
    {
      set text(font: sans, size: 9pt)
      set par(justify: false, leading: .62em, spacing: .8em)
      show raw: set text(size: 8pt)
      block(below: .85em, text(weight: 700, fill: t.color, title))
      body
    },
  )
}

// Text for one front end: its name over a rule that runs down beside it.
#let variant(name, body) = block(
  width: 100%, stroke: (left: .8pt + peri), inset: (left: 10pt, top: 1pt, bottom: 1pt), above: 1.3em, below: 1.3em,
  {
    block(below: 1.1em, sticky: true, small(size: 8pt, weight: 700, fill: accent, name))
    body
  },
)

#let glance-box(body) = block(
  width: 100%, stroke: (top: .8pt + accent, bottom: .5pt + line-color), inset: (y: 10pt), above: 1.6em, below: 2em,
  {
    set text(font: sans, size: 8.8pt, fill: ink)
    set par(justify: false, leading: .62em, spacing: .85em)
    set list(spacing: .75em)
    show raw: set text(size: 7.9pt)
    block(below: 1.1em, small(size: 8.8pt, weight: 700, fill: accent)[At a glance])
    body
  },
)

#let shot(path, alt: "", pins: (), body) = {
  block(width: 100%, above: 1.4em, below: .9em, breakable: false, sticky: true, {
    box(width: 100%, radius: 4pt, clip: true, stroke: .6pt + rgb("#c5c8e0"), image(path, width: 100%, alt: alt))
    for (number, x, y) in pins {
      place(top + left, dx: x * 100%, dy: y * 100%, place(center + horizon, circle(
        radius: 5.4pt, fill: pin-color, stroke: .9pt + white, inset: 0pt,
        align(center + horizon, small(size: 6.8pt, weight: 700, fill: white, str(number))),
      )))
    }
  })
  block(below: 1.6em, {
    set text(font: sans, size: 8.6pt, fill: ink-2)
    set par(justify: false, leading: .58em)
    set enum(spacing: .6em)
    show raw: set text(size: 7.7pt)
    show strong: set text(fill: ink)
    body
  })
}

#let diagram-theme = (
  schema_version: 2,
  extends: "studio",
  appearances: (light: (
    seed: (accent: "#4c5fc4", canvas: "#ffffff", ink: "#1b1838", surface: "#ffffff", callout: "#fdf6ea"),
    roles: ("stroke.border": "#9a9fc8", "stroke.connector": "#55517a", "surface.container": "#f5f5fc", "text.callout": "#1b1838", "text.muted": "#55517a"),
  )),
  form: (elevation: "flat"),
)

// A tall diagram goes to the top of the next page, and the text after it fills this one.
#let diagram(source, alt: "") = context {
  let picture = mermaid(source, theme: diagram-theme, appearance: "light", background: white, typography: (font: (sans,), size: 10pt), alt: alt)
  // At 80 percent the labels are as large as the text of a table.
  let m = measure(picture)
  let factor = calc.min(.8, (page.width - 2 * margin) / m.width, 145mm / m.height)
  let drawn = align(center, scale(factor * 100%, reflow: true, picture))
  if m.height * factor > 115mm { place(top + center, float: true, clearance: 8mm, drawn) } else {
    block(width: 100%, above: 1.7em, below: 1.8em, breakable: false, drawn)
  }
}

// ---- Parts and chapters ----

#let part(key, title, summary) = {
  pagebreak(weak: true)
  part-number.step()
  page(fill: night, margin: (x: margin, top: 34mm, bottom: 20mm), footer: none, {
    set text(font: sans, fill: night-ink)
    set par(justify: false)
    set text(hyphenate: false)
    context small(size: 9.5pt, weight: 600, fill: peri)[Part #part-number.display("1")]
    v(4mm)
    [#heading(level: 1, title)#label(key)]
    v(3mm)
    block(width: 82%, { set par(leading: .7em); small(size: 11.5pt, fill: night-ink-2, summary) })
    v(1fr)
    context {
      let here-part = part-number.get().first()
      let rows = query(<chapter-data>).filter(m => m.value.part == here-part)
      set par(leading: .5em)
      // A long part's rows sit closer, so its list stays on this page.
      let dense = rows.len() > 40
      let row(m) = {
        let page = counter(page).at(m.location()).first()
        link(m.location(), block(width: 100%, breakable: false, inset: (left: if m.value.sub { 8pt } else { 0pt }), above: 0pt, below: 0pt,
          grid(columns: (1fr, auto), column-gutter: 8pt, inset: (y: if dense { 2pt } else { 3.4pt }), align: (left, right + top),
            small(size: 9pt, fill: if m.value.sub { night-ink-2 } else { night-ink }, m.value.title), small(size: 9pt, fill: night-ink-3, str(page)))))
      }
      let last = none
      let groups = ()
      for m in rows {
        if groups.len() == 0 or (m.value.group != last and not m.value.sub) { groups.push((m.value.group, ())); last = m.value.group }
        groups.last().at(1).push(m)
      }
      line(length: 100%, stroke: .5pt + night-line)
      v(3mm)
      let listed(groups) = for (i, (name, items)) in groups.enumerate() {
        if name != "" { block(above: if i == 0 { 0pt } else if dense { 3.2mm } else { 5mm }, below: 1.5mm, small(size: 8.4pt, weight: 700, fill: peri, name)) }
        for m in items { row(m) }
      }
      if rows.len() <= 9 or groups.len() == 1 { listed(groups) } else {
        // Two columns, split between the groups where they are closest to the same length.
        let length(groups) = groups.map(((_, items)) => items.len() + 2).sum(default: 0)
        let split = range(1, groups.len()).sorted(key: i => calc.abs(length(groups.slice(0, i)) - length(groups.slice(i)))).first()
        grid(columns: (1fr, 1fr), gutter: 10mm, listed(groups.slice(0, split)), listed(groups.slice(split)))
      }
    }
  })
}

#let chapter(key, title, summary: [], group: "", sub: false, glance: none) = {
  pagebreak(weak: true)
  chapter-number.step()
  context [#metadata((title: title, group: group, sub: sub, part: part-number.get().first(), number: chapter-number.get().first()))<chapter-data>]
  v(10mm)
  block(above: 0pt, below: 5.5mm, context small(size: 30pt, weight: 700, fill: accent, tracking: -.04em, chapter-number.display()))
  [#heading(level: 2, title)#label(key)]
  if summary != [] { block(above: 0pt, below: 7mm, { set par(justify: false, leading: .68em); set text(hyphenate: false); small(size: 11.4pt, fill: ink-2, summary) }) }
  if glance != none { glance-box(glance) }
}

// ---- The book ----

#let contents() = {
  pagebreak(weak: true)
  set par(justify: false)
  set text(hyphenate: false)
  block(below: 8mm, small(size: 27pt, weight: 750, tracking: -.03em)[Contents])
  context {
    let chapters = query(<chapter-data>)
    set par(leading: .5em)
    columns(2, gutter: 10mm, for (i, p) in query(heading.where(level: 1)).enumerate() {
      let at(loc) = str(counter(page).at(loc).first())
      block(above: if i == 0 { 0pt } else { 6mm }, below: 2mm, sticky: true, link(p.location(), grid(columns: (1fr, auto), small(size: 10.5pt, weight: 700, fill: accent, p.body), small(size: 9pt, weight: 600, fill: accent, at(p.location())))))
      for m in chapters.filter(m => m.value.part == i + 1) {
        block(above: 0pt, below: 0pt, breakable: false, inset: (left: if m.value.sub { 17pt } else { 0pt }, y: 2pt), link(m.location(), grid(
          columns: (17pt, 1fr, auto), column-gutter: (0pt, 6pt),
          small(size: 8.3pt, fill: ink-2, str(m.value.number)), small(size: 8.3pt, m.value.title), small(size: 8.3pt, fill: ink-2, at(m.location())),
        )))
      }
    })
  }
}

#let cover(version, day) = page(fill: night, margin: margin, footer: none, {
  set text(font: sans, fill: night-ink)
  set par(justify: false)
  place(bottom + right, dx: margin + 34mm, dy: margin + 30mm, image("../assets/brand/aronia-berry-icon.webp", width: 150mm, alt: "The Aronia berry"))
  v(8mm)
  block(text(size: 58pt, weight: 750, tracking: -.045em, { set par(leading: .22em); [The Aronia\ Book] }))
  v(4mm)
  block(width: 70%, { set par(leading: .6em); text(size: 14pt, fill: night-ink-2)[The complete documentation of the agent-first CMS for .NET] })
  place(bottom + left, text(size: 9.5pt, fill: night-ink-2)[Aronia #version])
})

#let book(version: "", day: none, intro: [], body) = {
  set document(title: "The Aronia Book", author: "Aronia", description: "The documentation of Aronia " + version + ", as a book.", date: day)
  set text(font: serif, size: 10pt, fill: ink, lang: "en", region: "us", hyphenate: true, number-type: "lining")
  // Not justified: lines with long pieces of code in them would get wide gaps.
  set par(justify: false, leading: .7em, spacing: 1.2em, linebreaks: "optimized")
  set list(marker: text(font: serif, fill: accent, [•]), indent: 2pt, body-indent: 7pt, spacing: .95em)
  set enum(indent: 2pt, body-indent: 7pt, spacing: .95em, numbering: n => text(font: sans, size: .88em, weight: 650, fill: accent, number-width: "tabular", str(n) + "."))
  set raw(theme: "code.tmTheme")
  show raw: set text(font: mono, size: 8.5pt, features: (calt: 0, liga: 0))
  show raw.where(block: false): set text(hyphenate: false)
  show strong: set text(weight: 650)
  show link: it => if type(it.dest) == location { it } else { underline(stroke: .6pt + rgb("#a9b1e6"), offset: 1.8pt, evade: false, it) }

  show heading: set text(font: sans, fill: ink, hyphenate: false)
  show heading: set par(justify: false, leading: .4em)
  show heading.where(level: 1): it => block(text(size: 44pt, weight: 750, fill: night-ink, tracking: -.04em, it.body))
  show heading.where(level: 2): it => block(above: 0pt, below: 6mm, text(size: 27pt, weight: 750, tracking: -.035em, it.body))
  show heading.where(level: 3): it => { show raw: set text(size: 13pt, weight: 600); block(above: 2.3em, below: 1.15em, sticky: true, text(size: 15pt, weight: 700, tracking: -.02em, it.body)) }
  show heading.where(level: 4): it => { show raw: set text(size: 10pt, weight: 600); block(above: 1.9em, below: 1.05em, sticky: true, text(size: 11.4pt, weight: 700, tracking: -.008em, it.body)) }
  show heading.where(level: 5): it => { show raw: set text(size: 8.8pt, weight: 600); block(above: 1.6em, below: 1em, sticky: true, text(size: 10pt, weight: 650, it.body)) }

  // Every margin is the same on both sides, for the screen, and the first page is page 1, so a PDF reader's page numbers match.
  set page(width: 170mm, height: 240mm, fill: white, margin: (x: margin, top: 20mm, bottom: 24mm), footer-descent: 9mm, footer: context {
    let before = query(selector(<chapter-data>).before(here()))
    let on-page = query(<chapter-data>).filter(m => m.location().page() == here().page())
    let current = if on-page.len() > 0 { on-page.last() } else if before.len() > 0 { before.last() }
    set text(font: sans, size: 7.8pt, fill: ink-2)
    grid(columns: (1fr, auto), if current != none { current.value.title }, text(weight: 600, fill: ink, counter(page).display()))
  })

  cover(version, day)
  {
    set par(justify: false)
    v(1fr)
    block(width: 88%, {
      block(below: 1em, small(size: 15pt, weight: 700, tracking: -.02em)[About this book])
      intro
      parbreak()
      [This book is the documentation at #link("https://getaronia.com/docs")[getaronia.com/docs], set for reading from start to finish or a chapter at a time. It covers Aronia #version. The website has the latest version, the release notes, and comparisons with other CMSs.]
      parbreak()
      [Some steps depend on the front end. Those are marked with its name: Razor, Astro, or TanStack Start.]
    })
    v(12mm)
    small(size: 8.2pt, fill: ink-2)[
      Documentation last changed #day.display("[day padding:none] [month repr:long] [year]").

      The text is licensed under #link("https://creativecommons.org/licenses/by-sa/4.0/")[CC BY-SA 4.0]: you may copy and adapt it, crediting Aronia and sharing your version under the same license.
    ]
  }
  contents()
  body
}
