// Writes static pages for search engines into dist/ after the app's build: the full evolution
// chart (English: evolutions/, German: evolutions/de/) from the app's game data, and the sitemap
// with every static page. The app itself only has one URL (its views are #routes), so search
// engines see little of it; these pages make the data readable without JavaScript.
//   node scripts/build-static-pages.mjs [dist]
// `npm run build` runs it after `vite build`.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const dist = join(root, process.argv[2] ?? 'dist')
const SITE = 'https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/'
const REPO = 'https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet'

const read = (path) => JSON.parse(readFileSync(join(root, path), 'utf8'))
const { packs } = read('src/data/packs.json')
const load = (file, key) =>
  packs.flatMap((p) => read(`src/data/packs/${p.id}/${file}.json`)[key].map((e) => ({ ...e, pack: p.id })))
const characters = load('characters', 'characters')
const weapons = load('weapons', 'weapons')
const passives = load('passives', 'passives')
const evolutions = load('evolutions', 'evolutions')
const byId = new Map([...characters, ...weapons, ...passives].map((e) => [e.id, e]))

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')
// Names as in the app: German shows the official German name, otherwise the English one with
// the project's own translation in parentheses (src/i18n/names.ts).
const nameOf = (id, lang) => {
  const e = byId.get(id)
  if (!e) return id
  if (lang === 'en' || e.nameDe) return lang === 'en' ? e.name : e.nameDe
  return e.nameDeHint ? `${e.name} (${e.nameDeHint})` : e.name
}

const T = {
  en: {
    path: 'evolutions/',
    title: `Vampire Survivors Evolution Chart: All ${evolutions.length} Evolutions and Unions (incl. DLCs)`,
    description:
      `Every weapon evolution, union, gift and morph in Vampire Survivors, base game and all DLCs: which weapon and ` +
      `passive item you need. ${evolutions.length} recipes, free and up to date, also in German.`,
    h1: 'Vampire Survivors evolution chart',
    lead: (n) =>
      `All ${n} weapon evolutions, unions, gifts and morphs of Vampire Survivors, from the base game and every DLC: ` +
      'which weapon and which passive item you need. A weapon has to be at its maximum level unless it says ' +
      '"any level"; a passive item only has to be in your inventory unless it says "max level". The evolution comes ' +
      'from the next treasure chest.',
    tools: (app, mod) =>
      `Track your current run in the free <a href="${app}">Vampire Survivors Cheatsheet</a> app (it shows what is ` +
      `still missing), or see it inside the game with the <a href="${mod}">mod</a>.`,
    cols: ['Evolution', 'Weapon', 'Passive item'],
    kind: { evolution: 'Evolution', union: 'Union', gift: 'Gift', morph: 'Morph' },
    anyLevel: 'any level',
    maxLevel: 'max level',
    none: 'none',
    only: 'only for',
    unverified: 'not yet checked against the wiki',
    count: (n) => `${n} ${n === 1 ? 'recipe' : 'recipes'}`,
    other: 'Deutsch',
    footer:
      'Data from the <a href="https://vampire.survivors.wiki/">Vampire Survivors Wiki</a> under ' +
      '<a href="https://creativecommons.org/licenses/by-nc-sa/3.0/">CC BY-NC-SA 3.0</a> ' +
      `(<a href="${REPO}/blob/main/LICENSE-DATA.md">details</a>). Unofficial fan project, not affiliated with poncle. ` +
      'Vampire Survivors is a trademark of poncle.',
    updated: 'Data as of',
  },
  de: {
    path: 'evolutions/de/',
    title: `Vampire Survivors Entwicklungen: alle ${evolutions.length} Waffen-Evolutionen und Unions (mit DLCs)`,
    description:
      `Alle Waffen-Entwicklungen, Unions, Geschenke und Morphs in Vampire Survivors, Hauptspiel und alle DLCs: welche ` +
      `Waffe und welches passive Item du brauchst. ${evolutions.length} Rezepte, kostenlos und aktuell, auf Deutsch.`,
    h1: 'Vampire Survivors: alle Entwicklungen (Evolutionen)',
    lead: (n) =>
      `Alle ${n} Waffen-Entwicklungen, Unions, Geschenke und Morphs von Vampire Survivors, aus dem Hauptspiel und ` +
      'allen DLCs: welche Waffe und welches passive Item du brauchst. Die Waffe muss auf der höchsten Stufe sein, außer ' +
      'es steht „beliebige Stufe“ dabei; das passive Item muss nur im Inventar sein, außer es steht „höchste Stufe“ dabei. ' +
      'Die Entwicklung kommt aus der nächsten Truhe.',
    tools: (app, mod) =>
      `Deinen aktuellen Run verfolgst du in der kostenlosen App <a href="${app}">Vampire Survivors Cheatsheet</a> ` +
      `(sie zeigt, was noch fehlt), oder direkt im Spiel mit dem <a href="${mod}">Mod</a>.`,
    cols: ['Entwicklung', 'Waffe', 'Passives Item'],
    kind: { evolution: 'Entwicklung', union: 'Union', gift: 'Geschenk', morph: 'Morph' },
    anyLevel: 'beliebige Stufe',
    maxLevel: 'höchste Stufe',
    none: 'keins',
    only: 'nur für',
    unverified: 'noch nicht gegen das Wiki geprüft',
    count: (n) => `${n} ${n === 1 ? 'Rezept' : 'Rezepte'}`,
    other: 'English',
    footer:
      'Daten aus dem <a href="https://vampire.survivors.wiki/">Vampire Survivors Wiki</a> unter ' +
      '<a href="https://creativecommons.org/licenses/by-nc-sa/3.0/deed.de">CC BY-NC-SA 3.0</a> ' +
      `(<a href="${REPO}/blob/main/LICENSE-DATA.md">Details</a>). Inoffizielles Fanprojekt, nicht mit poncle verbunden. ` +
      'Vampire Survivors ist eine Marke von poncle.',
    updated: 'Datenstand',
  },
}

const DATA_DATE = '2026-11-18' // as in README.md, "State of the data"

function evolutionRow(e, lang) {
  const t = T[lang]
  const notes = []
  if (e.kind !== 'evolution') notes.push(`<span class="kind">${esc(t.kind[e.kind] ?? e.kind)}</span>`)
  for (const c of e.conditions ?? []) notes.push(esc(c[lang] ?? c.en))
  if (e.characters?.length) notes.push(`${t.only} ${e.characters.map((c) => esc(nameOf(c, lang))).join(', ')}`)
  if (e.verified === false) notes.push(`<em>${t.unverified}</em>`)
  const part = (p, marker) => esc(nameOf(p.id, lang)) + (marker ? ` <small>(${marker})</small>` : '')
  const weaponCell = e.weapons.map((w) => part(w, w.level === 'any' ? t.anyLevel : '')).join(' + ')
  const passiveCell = e.passives.length
    ? e.passives.map((p) => part(p, p.level === 'max' ? t.maxLevel : '')).join(' + ')
    : `<span class="none">${t.none}</span>`
  return (
    `<tr><th scope="row">${esc(nameOf(e.result, lang))}` +
    (notes.length ? `<div class="note">${notes.join(' · ')}</div>` : '') +
    `</th><td>${weaponCell}</td><td>${passiveCell}</td></tr>`
  )
}

function page(lang) {
  const t = T[lang]
  const other = lang === 'en' ? 'de' : 'en'
  const url = SITE + t.path
  const app = lang === 'en' ? '../' : '../../'
  const mod = lang === 'en' ? '../mod/' : '../../mod/de/'
  const sections = packs
    .map((p) => {
      const list = evolutions.filter((e) => e.pack === p.id)
      if (list.length === 0) return ''
      return (
        `<section><h2 id="${p.id}">${esc(p.name[lang])} <small>${t.count(list.length)}</small></h2>` +
        `<div class="table"><table><colgroup><col class="result" /><col /><col /></colgroup>` +
        `<thead><tr><th scope="col">${t.cols[0]}</th><th scope="col">${t.cols[1]}</th>` +
        `<th scope="col">${t.cols[2]}</th></tr></thead><tbody>` +
        list.map((e) => evolutionRow(e, lang)).join('') +
        '</tbody></table></div></section>'
      )
    })
    .join('\n')
  const toc = packs
    .filter((p) => evolutions.some((e) => e.pack === p.id))
    .map((p) => `<a href="#${p.id}">${esc(p.name[lang])}</a>`)
    .join(' · ')
  const jsonLd = {
    '@context': 'https://schema.org',
    '@type': 'WebPage',
    name: t.title,
    description: t.description,
    url,
    inLanguage: lang,
    dateModified: DATA_DATE,
    isPartOf: { '@type': 'WebSite', name: 'Vampire Survivors Cheatsheet', url: SITE },
    about: { '@type': 'VideoGame', name: 'Vampire Survivors', author: { '@type': 'Organization', name: 'poncle' } },
    license: 'https://creativecommons.org/licenses/by-nc-sa/3.0/',
  }
  return `<!doctype html>
<html lang="${lang}">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <meta name="color-scheme" content="dark" />
    <title>${esc(t.title)}</title>
    <meta name="description" content="${esc(t.description)}" />
    <link rel="canonical" href="${url}" />
    <link rel="alternate" hreflang="en" href="${SITE}${T.en.path}" />
    <link rel="alternate" hreflang="de" href="${SITE}${T.de.path}" />
    <link rel="alternate" hreflang="x-default" href="${SITE}${T.en.path}" />
    <link rel="icon" href="${app}favicon.ico" sizes="48x48" />
    <link rel="icon" href="${app}logo.svg" sizes="any" type="image/svg+xml" />
    <meta property="og:type" content="website" />
    <meta property="og:title" content="${esc(t.title)}" />
    <meta property="og:description" content="${esc(t.description)}" />
    <meta property="og:url" content="${url}" />
    <meta property="og:image" content="${SITE}pwa-512x512.png" />
    <meta property="og:locale" content="${lang === 'en' ? 'en_US' : 'de_DE'}" />
    <meta name="twitter:card" content="summary" />
    <script type="application/ld+json">${JSON.stringify(jsonLd)}</script>
    <style>
      :root { color-scheme: dark; }
      body { margin: 0; background: #140b1f; color: #ece6f3; font: 16px/1.5 system-ui, -apple-system, "Segoe UI", sans-serif; }
      main { max-width: 56rem; margin: 0 auto; padding: 2rem 1rem 4rem; }
      h1 { font-size: 1.7rem; line-height: 1.25; color: #ffd75e; margin: 0 0 .5rem; }
      h2 { font-size: 1.2rem; color: #ffd75e; margin: 2rem 0 .5rem; }
      h2 small { color: #a99cbb; font-weight: normal; font-size: .85rem; }
      a { color: #ffd75e; }
      .lead, .tools { color: #cfc6dc; }
      .lang { float: right; font-size: .9rem; margin: 0 0 .5rem 1rem; }
      .toc { font-size: .9rem; color: #a99cbb; }
      .table { overflow-x: auto; }
      table { width: 100%; border-collapse: collapse; font-size: .95rem; table-layout: fixed; }
      col.result { width: 36%; }
      th, td { text-align: left; vertical-align: top; padding: .45rem .5rem; border-bottom: 1px solid #2f2240; overflow-wrap: anywhere; hyphens: auto; }
      @media (max-width: 40rem) { table { font-size: .85rem; } th, td { padding: .4rem .3rem; } }
      thead th { color: #a99cbb; font-weight: 600; font-size: .85rem; }
      tbody th { font-weight: 600; }
      small, .none { color: #a99cbb; }
      .note { font-weight: normal; font-size: .82rem; color: #a99cbb; margin-top: .15rem; }
      .kind { color: #ffd75e; }
      footer { margin-top: 3rem; color: #a99cbb; font-size: .85rem; }
    </style>
  </head>
  <body>
    <main>
      <a class="lang" href="${lang === 'en' ? 'de/' : '../'}" hreflang="${other}" lang="${other}">${t.other}</a>
      <h1>${esc(t.h1)}</h1>
      <p class="lead">${esc(t.lead(evolutions.length))}</p>
      <p class="tools">${t.tools(app, mod)}</p>
      <p class="toc">${toc}</p>
${sections}
      <footer>${t.updated}: ${DATA_DATE}. ${t.footer}</footer>
    </main>
  </body>
</html>
`
}

for (const lang of ['en', 'de']) {
  const target = join(dist, T[lang].path, 'index.html')
  mkdirSync(dirname(target), { recursive: true })
  writeFileSync(target, page(lang))
}

// Sitemap: the app, the mod's pages and the evolution chart, in both languages where there are two.
const today = new Date().toISOString().slice(0, 10)
const pairs = [
  ['', null],
  ['mod/', 'mod/de/'],
  ['evolutions/', 'evolutions/de/'],
]
const urls = pairs.flatMap(([en, de]) => {
  const alt = de
    ? `\n    <xhtml:link rel="alternate" hreflang="en" href="${SITE}${en}" />\n    <xhtml:link rel="alternate" hreflang="de" href="${SITE}${de}" />`
    : ''
  return [en, de].filter((p) => p !== null).map((p) => `  <url>\n    <loc>${SITE}${p}</loc>\n    <lastmod>${today}</lastmod>${alt}\n  </url>`)
})
writeFileSync(
  join(dist, 'sitemap.xml'),
  `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">\n${urls.join('\n')}\n</urlset>\n`,
)
console.log(`Static pages: evolution chart (${evolutions.length} recipes, en and de), sitemap with ${urls.length} pages -> ${dist}`)
