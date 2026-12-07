// Writes static pages for search engines into dist/ after the app's build, from the app's game
// data: the evolution chart (evolutions/, German evolutions/de/), a page per character with its
// starting weapon and recommendations (characters/<id>/, German characters/de/<id>/, plus an
// overview each), and the sitemap with every static page. The app itself only has one URL (its
// views are #routes), so search engines see little of it; these pages make the data readable
// without JavaScript. Character images are embedded from the wiki, like in the app, not copied.
//   node scripts/build-static-pages.mjs [dist]
// `npm run build` runs it after `vite build`.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const dist = join(root, process.argv[2] ?? 'dist')
const SITE = 'https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/'
const REPO = 'https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet'
const DATA_DATE = '2026-12-06' // last checked against the wiki, as in README.md "State of the data"

const read = (path) => JSON.parse(readFileSync(join(root, path), 'utf8'))
const { packs } = read('src/data/packs.json')
const load = (file, key) =>
  packs.flatMap((p) => read(`src/data/packs/${p.id}/${file}.json`)[key].map((e) => ({ ...e, pack: p.id })))
const characters = load('characters', 'characters')
const weapons = load('weapons', 'weapons')
const passives = load('passives', 'passives')
const evolutions = load('evolutions', 'evolutions')
const recommendations = load('recommendations', 'recommendations')
// What each character's bonus does (src/data/character-profiles.json) and the item for each stat.
const profiles = new Map(read('src/data/character-profiles.json').profiles.map((p) => [p.character, p]))
const statItems = read('src/data/stat-items.json')
const byId = new Map([...characters, ...weapons, ...passives].map((e) => [e.id, e]))
const packName = (id, lang) => packs.find((p) => p.id === id)?.name[lang] ?? id

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')
const text = (t, lang) => (t ? (t[lang] ?? t.en ?? '') : '')
// Names as in the app: German shows the official German name, otherwise the English one with
// the project's own translation in parentheses (src/i18n/names.ts).
const nameOf = (id, lang) => {
  const e = byId.get(id)
  if (!e) return id
  if (lang === 'en' || e.nameDe) return lang === 'en' ? e.name : e.nameDe
  return e.nameDeHint ? `${e.name} (${e.nameDeHint})` : e.name
}

const L = {
  en: {
    other: 'Deutsch',
    footer:
      'Data from the <a href="https://vampire.survivors.wiki/">Vampire Survivors Wiki</a> under ' +
      '<a href="https://creativecommons.org/licenses/by-nc-sa/3.0/">CC BY-NC-SA 3.0</a> ' +
      `(<a href="${REPO}/blob/main/LICENSE-DATA.md">details</a>), images embedded from the wiki. Unofficial fan project, ` +
      'not affiliated with poncle. Vampire Survivors is a trademark of poncle.',
    updated: 'Data checked against the wiki on',
    nav: (r) =>
      `<a href="${r}">App</a> · <a href="${r}evolutions/">Evolution chart</a> · ` +
      `<a href="${r}characters/">Characters</a> · <a href="${r}mod/">Mod</a>`,
    // Evolution chart
    evoTitle: `Vampire Survivors Evolution Chart: All ${evolutions.length} Evolutions and Unions (incl. DLCs)`,
    evoDescription:
      `Every weapon evolution, union, gift and morph in Vampire Survivors, base game and all DLCs: which weapon and ` +
      `passive item you need. ${evolutions.length} recipes, free and up to date, also in German.`,
    evoH1: 'Vampire Survivors evolution chart',
    evoLead: (n) =>
      `All ${n} weapon evolutions, unions, gifts and morphs of Vampire Survivors, from the base game and every DLC: ` +
      'which weapon and which passive item you need. A weapon has to be at its maximum level unless it says ' +
      '"any level"; a passive item only has to be in your inventory unless it says "max level". The evolution comes ' +
      'from the next treasure chest.',
    tools: (app, mod, chars) =>
      `Track your current run in the free <a href="${app}">Vampire Survivors Cheatsheet</a> app (it shows what is ` +
      `still missing), see it inside the game with the <a href="${mod}">mod</a>, or look up the best weapons for ` +
      `<a href="${chars}">each character</a>.`,
    cols: ['Evolution', 'Weapon', 'Passive item'],
    kind: { evolution: 'Evolution', union: 'Union', gift: 'Gift', morph: 'Morph' },
    anyLevel: 'any level',
    maxLevel: 'max level',
    none: 'none',
    only: 'only for',
    unverified: 'not yet checked against the wiki',
    recipes: (n) => `${n} ${n === 1 ? 'recipe' : 'recipes'}`,
    // Characters
    charsTitle: `Vampire Survivors Characters: Best Weapons and Items for All ${characters.length} Characters`,
    charsDescription:
      `Every Vampire Survivors character from the base game and all DLCs with starting weapon, evolution and ` +
      `recommended weapons and passive items. ${characters.length} characters, free, also in German.`,
    charsH1: 'Vampire Survivors characters: best weapons and items',
    charsLead: (n) =>
      `All ${n} characters of Vampire Survivors, from the base game and every DLC, each with their starting weapon, its ` +
      'evolution and the weapons and passive items that suit them, with reasons.',
    secret: 'secret',
    charTitle: (n) => `${n} in Vampire Survivors: Best Weapons, Items and Evolution`,
    charDescription: (n, bonus, start, recs) =>
      `${n} in Vampire Survivors: ${bonus}` +
      (start ? ` Starting weapon: ${start}.` : '') +
      (recs ? ` Recommended: ${recs}.` : ''),
    charH1: (n) => `${n}: Vampire Survivors build`,
    pack: 'From',
    bonus: 'Bonus',
    starting: (n) => (n > 1 ? 'Starting weapons' : 'Starting weapon'),
    noStart: 'Starts without a weapon.',
    evolvesInto: 'evolves into',
    noEvolution: 'No evolution.',
    recs: 'Recommendations',
    recWeapons: 'Weapons',
    recItems: 'Passive items',
    avoid: 'Better avoid',
    noRecs: 'No recommendations yet.',
    priority: { 1: 'core', 2: 'good', 3: 'optional' },
    profile: 'What fits the bonus',
    profileBoosts: (stats) => `Weapons that scale with ${stats} get more out of the bonus.`,
    profileUses: 'Feeds the ability:',
    profileLacks: 'Makes up for the weakness:',
    profileIgnores: 'Does nothing:',
    profileWeapons: 'The ability works with:',
    stat: {
      might: 'Might', area: 'Area', speed: 'Speed', duration: 'Duration', amount: 'Amount', cooldown: 'Cooldown',
      luck: 'Luck', maxHealth: 'Max Health', recovery: 'Recovery', armor: 'Armor', moveSpeed: 'Move Speed',
      magnet: 'Magnet', growth: 'Growth', greed: 'Greed', curse: 'Curse', revival: 'Revival',
    },
    openInApp: 'Open in the app',
    allChars: 'All characters',
  },
  de: {
    other: 'English',
    footer:
      'Daten aus dem <a href="https://vampire.survivors.wiki/">Vampire Survivors Wiki</a> unter ' +
      '<a href="https://creativecommons.org/licenses/by-nc-sa/3.0/deed.de">CC BY-NC-SA 3.0</a> ' +
      `(<a href="${REPO}/blob/main/LICENSE-DATA.md">Details</a>), Bilder aus dem Wiki eingebunden. Inoffizielles ` +
      'Fanprojekt, nicht mit poncle verbunden. Vampire Survivors ist eine Marke von poncle.',
    updated: 'Daten mit dem Wiki abgeglichen am',
    nav: (r) =>
      `<a href="${r}">App</a> · <a href="${r}evolutions/de/">Entwicklungen</a> · ` +
      `<a href="${r}characters/de/">Charaktere</a> · <a href="${r}mod/de/">Mod</a>`,
    evoTitle: `Vampire Survivors Entwicklungen: alle ${evolutions.length} Waffen-Evolutionen und Unions (mit DLCs)`,
    evoDescription:
      `Alle Waffen-Entwicklungen, Unions, Geschenke und Morphs in Vampire Survivors, Hauptspiel und alle DLCs: welche ` +
      `Waffe und welches passive Item du brauchst. ${evolutions.length} Rezepte, kostenlos und aktuell, auf Deutsch.`,
    evoH1: 'Vampire Survivors: alle Entwicklungen (Evolutionen)',
    evoLead: (n) =>
      `Alle ${n} Waffen-Entwicklungen, Unions, Geschenke und Morphs von Vampire Survivors, aus dem Hauptspiel und ` +
      'allen DLCs: welche Waffe und welches passive Item du brauchst. Die Waffe muss auf der höchsten Stufe sein, außer ' +
      'es steht „beliebige Stufe“ dabei; das passive Item muss nur im Inventar sein, außer es steht „höchste Stufe“ dabei. ' +
      'Die Entwicklung kommt aus der nächsten Truhe.',
    tools: (app, mod, chars) =>
      `Deinen aktuellen Run verfolgst du in der kostenlosen App <a href="${app}">Vampire Survivors Cheatsheet</a> ` +
      `(sie zeigt, was noch fehlt), direkt im Spiel mit dem <a href="${mod}">Mod</a>, und die besten Waffen für ` +
      `<a href="${chars}">jeden Charakter</a> findest du hier.`,
    cols: ['Entwicklung', 'Waffe', 'Passives Item'],
    kind: { evolution: 'Entwicklung', union: 'Union', gift: 'Geschenk', morph: 'Morph' },
    anyLevel: 'beliebige Stufe',
    maxLevel: 'höchste Stufe',
    none: 'keins',
    only: 'nur für',
    unverified: 'noch nicht gegen das Wiki geprüft',
    recipes: (n) => `${n} ${n === 1 ? 'Rezept' : 'Rezepte'}`,
    charsTitle: `Vampire Survivors Charaktere: beste Waffen und Items für alle ${characters.length} Charaktere`,
    charsDescription:
      `Alle Charaktere von Vampire Survivors aus Hauptspiel und DLCs mit Startwaffe, Entwicklung und empfohlenen ` +
      `Waffen und passiven Items. ${characters.length} Charaktere, kostenlos, auf Deutsch.`,
    charsH1: 'Vampire Survivors Charaktere: beste Waffen und Items',
    charsLead: (n) =>
      `Alle ${n} Charaktere von Vampire Survivors, aus dem Hauptspiel und allen DLCs, jeweils mit Startwaffe, deren ` +
      'Entwicklung und den Waffen und passiven Items, die zu ihnen passen, mit Begründung.',
    secret: 'geheim',
    charTitle: (n) => `${n} in Vampire Survivors: beste Waffen, Items und Entwicklung`,
    charDescription: (n, bonus, start, recs) =>
      `${n} in Vampire Survivors: ${bonus}` +
      (start ? ` Startwaffe: ${start}.` : '') +
      (recs ? ` Empfohlen: ${recs}.` : ''),
    charH1: (n) => `${n}: Vampire Survivors Build`,
    pack: 'Aus',
    bonus: 'Bonus',
    starting: (n) => (n > 1 ? 'Startwaffen' : 'Startwaffe'),
    noStart: 'Startet ohne Waffe.',
    evolvesInto: 'wird zu',
    noEvolution: 'Keine Entwicklung.',
    recs: 'Empfehlungen',
    recWeapons: 'Waffen',
    recItems: 'Passive Items',
    avoid: 'Eher meiden',
    noRecs: 'Noch keine Empfehlungen.',
    priority: { 1: 'Kern', 2: 'gut', 3: 'optional' },
    profile: 'Was zum Bonus passt',
    profileBoosts: (stats) => `Waffen, die mit ${stats} skalieren, holen mehr aus dem Bonus.`,
    profileUses: 'Stärkt die Fähigkeit:',
    profileLacks: 'Gleicht die Schwäche aus:',
    profileIgnores: 'Bringt nichts:',
    profileWeapons: 'Fähigkeit wirkt mit:',
    stat: {
      might: 'Macht', area: 'Fläche', speed: 'Geschwindigkeit', duration: 'Dauer', amount: 'Anzahl',
      cooldown: 'Abklingzeit', luck: 'Glück', maxHealth: 'Max. Gesundheit', recovery: 'Erholung', armor: 'Rüstung',
      moveSpeed: 'Bewegungsgeschwindigkeit', magnet: 'Magnet', growth: 'Wachstum', greed: 'Gier', curse: 'Fluch',
      revival: 'Wiederbelebung',
    },
    openInApp: 'In der App öffnen',
    allChars: 'Alle Charaktere',
  },
}

// ---- Page frame ------------------------------------------------------------------------------

const STYLE = `
      :root { color-scheme: dark; }
      body { margin: 0; background: #140b1f; color: #ece6f3; font: 16px/1.5 system-ui, -apple-system, "Segoe UI", sans-serif; }
      main { max-width: 56rem; margin: 0 auto; padding: 1.25rem 1rem 4rem; }
      nav.top { font-size: .9rem; color: #a99cbb; margin-bottom: 1rem; }
      h1 { font-size: 1.7rem; line-height: 1.25; color: #ffd75e; margin: 0 0 .5rem; }
      h2 { font-size: 1.2rem; color: #ffd75e; margin: 2rem 0 .5rem; }
      h2 small { color: #a99cbb; font-weight: normal; font-size: .85rem; }
      h3 { font-size: 1rem; margin: 1.25rem 0 .25rem; }
      a { color: #ffd75e; }
      .lead, .tools { color: #cfc6dc; }
      .lang { float: right; font-size: .9rem; margin: 0 0 .5rem 1rem; }
      .toc, small, .none, .muted { color: #a99cbb; }
      .toc { font-size: .9rem; }
      .table { overflow-x: auto; }
      table { width: 100%; border-collapse: collapse; font-size: .95rem; table-layout: fixed; }
      col.result { width: 36%; }
      th, td { text-align: left; vertical-align: top; padding: .45rem .5rem; border-bottom: 1px solid #2f2240; overflow-wrap: anywhere; hyphens: auto; }
      thead th { color: #a99cbb; font-weight: 600; font-size: .85rem; }
      tbody th { font-weight: 600; }
      .note { font-weight: normal; font-size: .82rem; color: #a99cbb; margin-top: .15rem; }
      .kind { color: #ffd75e; }
      .head { display: flex; gap: 1rem; align-items: center; }
      .head img { width: 72px; height: 72px; object-fit: contain; image-rendering: pixelated; background: #221632; border-radius: .75rem; flex: none; }
      ul.recs { padding-left: 1.1rem; }
      ul.recs li { margin: .35rem 0; }
      .prio { font-size: .78rem; color: #140b1f; background: #ffd75e; border-radius: .5rem; padding: 0 .35rem; margin-left: .25rem; }
      .prio.p2 { background: #cfc6dc; } .prio.p3 { background: #8f839f; }
      ul.chars { list-style: none; padding: 0; columns: 2 14rem; }
      ul.chars li { margin: .2rem 0; break-inside: avoid; }
      footer { margin-top: 3rem; color: #a99cbb; font-size: .85rem; }
      @media (max-width: 40rem) { table { font-size: .85rem; } th, td { padding: .4rem .3rem; } }`

/** A whole page. `path` like "characters/de/antonio/"; `alternates` the en and de paths. */
function page({ lang, path, alternates, title, description, image, jsonLd, body }) {
  const depth = path.split('/').filter(Boolean).length
  const r = '../'.repeat(depth) // relative path to the app's root
  const other = lang === 'en' ? 'de' : 'en'
  const url = SITE + path
  return `<!doctype html>
<html lang="${lang}">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <meta name="color-scheme" content="dark" />
    <title>${esc(title)}</title>
    <meta name="description" content="${esc(description)}" />
    <link rel="canonical" href="${url}" />
    <link rel="alternate" hreflang="en" href="${SITE}${alternates.en}" />
    <link rel="alternate" hreflang="de" href="${SITE}${alternates.de}" />
    <link rel="alternate" hreflang="x-default" href="${SITE}${alternates.en}" />
    <link rel="icon" href="${r}favicon.ico" sizes="48x48" />
    <link rel="icon" href="${r}logo.svg" sizes="any" type="image/svg+xml" />
    <meta property="og:type" content="website" />
    <meta property="og:title" content="${esc(title)}" />
    <meta property="og:description" content="${esc(description)}" />
    <meta property="og:url" content="${url}" />
    <meta property="og:image" content="${esc(image ?? `${SITE}pwa-512x512.png`)}" />
    <meta property="og:locale" content="${lang === 'en' ? 'en_US' : 'de_DE'}" />
    <meta name="twitter:card" content="summary" />
    <script type="application/ld+json">${JSON.stringify(jsonLd).replace(/</g, '\\u003c')}</script>
    <style>${STYLE}
    </style>
  </head>
  <body>
    <main>
      <nav class="top">${L[lang].nav(r)}<a class="lang" href="${r}${alternates[other]}" hreflang="${other}" lang="${other}">${L[lang].other}</a></nav>
${body}
      <footer>${L[lang].updated} ${DATA_DATE}. ${L[lang].footer}</footer>
    </main>
  </body>
</html>
`
}

const webPage = (lang, title, description, path, extra = {}) => ({
  '@context': 'https://schema.org',
  '@type': 'WebPage',
  name: title,
  description,
  url: SITE + path,
  inLanguage: lang,
  dateModified: DATA_DATE,
  isPartOf: { '@type': 'WebSite', name: 'Vampire Survivors Cheatsheet', url: SITE },
  about: { '@type': 'VideoGame', name: 'Vampire Survivors', author: { '@type': 'Organization', name: 'poncle' } },
  license: 'https://creativecommons.org/licenses/by-nc-sa/3.0/',
  ...extra,
})

const pages = [] // { path, html, alternates }
const add = (lang, path, alternates, html) => pages.push({ lang, path, alternates, html })

// ---- Evolution chart -------------------------------------------------------------------------

const EVO = { en: 'evolutions/', de: 'evolutions/de/' }

function evolutionRow(e, lang) {
  const t = L[lang]
  const notes = []
  if (e.kind !== 'evolution') notes.push(`<span class="kind">${esc(t.kind[e.kind] ?? e.kind)}</span>`)
  for (const c of e.conditions ?? []) notes.push(esc(text(c, lang)))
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

for (const lang of ['en', 'de']) {
  const t = L[lang]
  const r = lang === 'en' ? '../' : '../../'
  const sections = packs
    .map((p) => {
      const list = evolutions.filter((e) => e.pack === p.id)
      if (list.length === 0) return ''
      return (
        `      <section><h2 id="${p.id}">${esc(p.name[lang])} <small>${t.recipes(list.length)}</small></h2>` +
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
  const body =
    `      <h1>${esc(t.evoH1)}</h1>\n` +
    `      <p class="lead">${esc(t.evoLead(evolutions.length))}</p>\n` +
    `      <p class="tools">${t.tools(r, r + (lang === 'en' ? 'mod/' : 'mod/de/'), r + (lang === 'en' ? 'characters/' : 'characters/de/'))}</p>\n` +
    `      <p class="toc">${toc}</p>\n${sections}`
  add(lang, EVO[lang], EVO, page({
    lang, path: EVO[lang], alternates: EVO, title: t.evoTitle, description: t.evoDescription,
    jsonLd: webPage(lang, t.evoTitle, t.evoDescription, EVO[lang]), body,
  }))
}

// ---- Characters ------------------------------------------------------------------------------

const CHARS = { en: 'characters/', de: 'characters/de/' }
const charPath = (id, lang) => (lang === 'en' ? `characters/${id}/` : `characters/de/${id}/`)

// Recommendations of all packs for a character, merged as in the app: the best priority wins.
function recsFor(id) {
  const list = recommendations.filter((r) => r.character === id)
  const merge = (items) => {
    const best = new Map()
    for (const item of items) if (!best.has(item.id) || item.priority < best.get(item.id).priority) best.set(item.id, item)
    return [...best.values()].sort((a, b) => a.priority - b.priority)
  }
  const avoid = []
  for (const item of list.flatMap((r) => r.avoid ?? [])) if (!avoid.some((a) => a.id === item.id)) avoid.push(item)
  return {
    summaries: list.map((r) => r.summary).filter(Boolean),
    weapons: merge(list.flatMap((r) => r.weapons)),
    passives: merge(list.flatMap((r) => r.passives)),
    avoid,
  }
}

// What fits the character's bonus, as in the app (CharactersView, ProfileFacts); '' if nothing applies.
const WEAPON_FIT_STATS = ['area', 'amount', 'duration', 'speed', 'luck']
function profileBlock(id, lang) {
  const p = profiles.get(id)
  if (!p) return ''
  const t = L[lang]
  const list = (items) => new Intl.ListFormat(lang, { type: 'conjunction' }).format(items)
  // A stat with the item that raises it, "Recovery (Pummarola)"; just "Armor" when both are called the same.
  const withItems = (stats) =>
    stats
      .map((s) => {
        const item = statItems[s] ? nameOf(statItems[s], lang) : ''
        return esc(t.stat[s]) + (item && item !== t.stat[s] ? ` (${esc(item)})` : '')
      })
      .join(', ')
  const fit = (p.boosts ?? []).filter((s) => WEAPON_FIT_STATS.includes(s))
  const lines = [
    fit.length ? esc(t.profileBoosts(list(fit.map((s) => t.stat[s])))) : '',
    p.weapons?.length ? `${t.profileWeapons} ${esc(p.weapons.map((w) => nameOf(w, lang)).join(', '))}` : '',
    p.uses?.length ? `${t.profileUses} ${withItems(p.uses)}` : '',
    p.lacks?.length ? `${t.profileLacks} ${withItems(p.lacks)}` : '',
    p.ignores?.length ? `${t.profileIgnores} ${withItems(p.ignores)}` : '',
  ].filter(Boolean)
  return lines.length ? `      <h2>${t.profile}</h2>
      <ul>${lines.map((l) => `<li>${l}</li>`).join('')}</ul>
` : ''
}

function recList(items, lang) {
  const t = L[lang]
  return (
    '<ul class="recs">' +
    items
      .map(
        (i) =>
          `<li><strong>${esc(nameOf(i.id, lang))}</strong><span class="prio p${i.priority}">${t.priority[i.priority]}</span>` +
          (text(i.reason, lang) ? ` – ${esc(text(i.reason, lang))}` : '') +
          '</li>',
      )
      .join('') +
    '</ul>'
  )
}

for (const c of characters) {
  const alternates = { en: charPath(c.id, 'en'), de: charPath(c.id, 'de') }
  const recs = recsFor(c.id)
  for (const lang of ['en', 'de']) {
    const t = L[lang]
    const name = nameOf(c.id, lang)
    const path = alternates[lang]
    const r = '../'.repeat(path.split('/').filter(Boolean).length)
    const starts = c.startingWeapons.map((w) => {
      const evos = evolutions.filter((e) => e.weapons.some((x) => x.id === w) && (!e.characters || e.characters.includes(c.id)))
      const desc = text(byId.get(w)?.description, lang)
      const evoText = evos.length
        ? evos
            .map((e) => {
              const parts = [...e.weapons.map((x) => nameOf(x.id, lang)), ...e.passives.map((x) => nameOf(x.id, lang))]
              return `${esc(parts.join(' + '))} → <strong>${esc(nameOf(e.result, lang))}</strong>`
            })
            .join('<br />')
        : `<span class="muted">${t.noEvolution}</span>`
      return `<li><strong>${esc(nameOf(w, lang))}</strong>${desc ? ` – ${esc(desc)}` : ''}<br />${evoText}</li>`
    })
    const topRecs = [...recs.weapons, ...recs.passives]
      .filter((i) => i.priority === 1)
      .slice(0, 4)
      .map((i) => nameOf(i.id, lang))
      .join(', ')
    const description = t.charDescription(
      name,
      text(c.bonus, lang),
      c.startingWeapons.map((w) => nameOf(w, lang)).join(', '),
      topRecs,
    )
    const title = t.charTitle(name)
    const hasRecs = recs.weapons.length || recs.passives.length
    const body =
      `      <div class="head">${c.image ? `<img src="${esc(c.image)}" alt="${esc(name)}" loading="lazy" referrerpolicy="no-referrer" />` : ''}` +
      `<div><h1>${esc(t.charH1(name))}</h1>` +
      `<p class="muted">${t.pack} ${esc(packName(c.pack, lang))}${c.secret ? ` · ${t.secret}` : ''}</p></div></div>\n` +
      `      <p><strong>${t.bonus}:</strong> ${esc(text(c.bonus, lang))}</p>\n` +
      (c.note ? `      <p class="muted">${esc(text(c.note, lang))}</p>\n` : '') +
      `      <h2>${t.starting(c.startingWeapons.length)}</h2>\n` +
      (starts.length ? `      <ul class="recs">${starts.join('')}</ul>\n` : `      <p class="muted">${t.noStart}</p>\n`) +
      profileBlock(c.id, lang) +
      `      <h2>${t.recs}</h2>\n` +
      recs.summaries.map((s) => `      <p>${esc(text(s, lang))}</p>\n`).join('') +
      (recs.weapons.length ? `      <h3>${t.recWeapons}</h3>\n      ${recList(recs.weapons, lang)}\n` : '') +
      (recs.passives.length ? `      <h3>${t.recItems}</h3>\n      ${recList(recs.passives, lang)}\n` : '') +
      (!hasRecs ? `      <p class="muted">${t.noRecs}</p>\n` : '') +
      (recs.avoid.length
        ? `      <h3>${t.avoid}</h3>\n      <ul class="recs">${recs.avoid
            .map((a) => `<li><strong>${esc(nameOf(a.id, lang))}</strong> – ${esc(text(a.reason, lang))}</li>`)
            .join('')}</ul>\n`
        : '') +
      `      <p><a href="${r}#/characters/${encodeURIComponent(c.id)}">${t.openInApp}</a> · ` +
      `<a href="${r}${CHARS[lang]}">${t.allChars}</a> · <a href="${r}${EVO[lang]}">${L[lang].evoH1}</a></p>`
    const jsonLd = webPage(lang, title, description, path, {
      breadcrumb: {
        '@type': 'BreadcrumbList',
        itemListElement: [
          { '@type': 'ListItem', position: 1, name: 'Vampire Survivors Cheatsheet', item: SITE },
          { '@type': 'ListItem', position: 2, name: t.allChars, item: SITE + CHARS[lang] },
          { '@type': 'ListItem', position: 3, name, item: SITE + path },
        ],
      },
    })
    add(lang, path, alternates, page({ lang, path, alternates, title, description, image: c.image, jsonLd, body }))
  }
}

for (const lang of ['en', 'de']) {
  const t = L[lang]
  const sections = packs
    .map((p) => {
      const list = characters.filter((c) => c.pack === p.id)
      if (list.length === 0) return ''
      return (
        `      <section><h2 id="${p.id}">${esc(p.name[lang])} <small>${list.length}</small></h2><ul class="chars">` +
        list
          .map(
            (c) =>
              `<li><a href="${c.id}/">${esc(nameOf(c.id, lang))}</a>` +
              (c.secret ? ` <small>(${t.secret})</small>` : '') +
              '</li>',
          )
          .join('') +
        '</ul></section>'
      )
    })
    .join('\n')
  const body =
    `      <h1>${esc(t.charsH1)}</h1>\n      <p class="lead">${esc(t.charsLead(characters.length))}</p>\n${sections}`
  add(lang, CHARS[lang], CHARS, page({
    lang, path: CHARS[lang], alternates: CHARS, title: t.charsTitle, description: t.charsDescription,
    jsonLd: webPage(lang, t.charsTitle, t.charsDescription, CHARS[lang]), body,
  }))
}

// ---- Write -----------------------------------------------------------------------------------

for (const p of pages) {
  const target = join(dist, p.path, 'index.html')
  mkdirSync(dirname(target), { recursive: true })
  writeFileSync(target, p.html)
}

// Sitemap: the app, the mod's pages and every generated page, with their other language.
const today = new Date().toISOString().slice(0, 10)
const entries = [
  { path: '', alternates: null },
  { path: 'mod/', alternates: { en: 'mod/', de: 'mod/de/' } },
  { path: 'mod/de/', alternates: { en: 'mod/', de: 'mod/de/' } },
  ...pages.map((p) => ({ path: p.path, alternates: p.alternates })),
]
const urls = entries.map(({ path, alternates }) => {
  const alt = alternates
    ? `\n    <xhtml:link rel="alternate" hreflang="en" href="${SITE}${alternates.en}" />` +
      `\n    <xhtml:link rel="alternate" hreflang="de" href="${SITE}${alternates.de}" />`
    : ''
  return `  <url>\n    <loc>${SITE}${path}</loc>\n    <lastmod>${today}</lastmod>${alt}\n  </url>`
})
writeFileSync(
  join(dist, 'sitemap.xml'),
  `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">\n${urls.join('\n')}\n</urlset>\n`,
)
console.log(
  `Static pages: evolution chart (${evolutions.length} recipes), ${characters.length} characters, ` +
    `in English and German (${pages.length} pages); sitemap with ${urls.length} URLs -> ${dist}`,
)
