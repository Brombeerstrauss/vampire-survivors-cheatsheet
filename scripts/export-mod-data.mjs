// Builds the data for the mod's in-game overlay (mod/VSCheatsheetBridge) from the app's
// game data: names in English and German, max levels, evolutions, the game ID mapping
// (gameIds), the recommendations and profiles per character and the community tiers. That way there is
// only one data source.
//   node scripts/export-mod-data.mjs <target.json>
// The mod's build runs this script by itself.
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const target = process.argv[2]
if (!target) throw new Error('Usage: node scripts/export-mod-data.mjs <target.json>')

const read = (path) => JSON.parse(readFileSync(join(root, path), 'utf8'))
const { packs } = read('src/data/packs.json')
const load = (file, key) => packs.flatMap((p) => read(`src/data/packs/${p.id}/${file}.json`)[key])

const characters = load('characters', 'characters')
const weapons = load('weapons', 'weapons')
const passives = load('passives', 'passives')
const evolutions = load('evolutions', 'evolutions')
const recommendations = load('recommendations', 'recommendations')
const statItems = read('src/data/stat-items.json')
const { profiles } = read('src/data/character-profiles.json')
const { unlocks } = read('src/data/unlocks.json')
const { tiers: communityTiers } = read('src/data/community-tiers.json')

const gameIdMap = (entries) => {
  const map = {}
  for (const e of entries) for (const g of e.gameIds ?? []) map[g] ??= e.id
  return map
}
const names = {}
for (const e of [...characters, ...weapons, ...passives]) {
  // g: first game ID, so the plugin can find the in-game image and the game's own name.
  // de: official German name, otherwise our own translation, so the German overlay has no
  // English names in between (the plugin prefers the game's own German name when it can read it).
  names[e.id] = {
    de: e.nameDe ?? e.nameDeHint ?? e.name,
    en: e.name,
    ...(e.maxLevel ? { max: e.maxLevel } : {}),
    ...(e.gameIds?.length ? { g: e.gameIds[0] } : {}),
  }
}

// Character -> weapon or passive item -> priority (1 = core, 2 = good, 3 = optional), for the
// overlay's grades on the level-up screen. Several packs may add to the same character:
// the best priority wins.
const recommended = {}
// Character -> weapon or item -> reason in both languages: clear advice against it (from the wiki).
const avoid = {}
for (const r of recommendations) {
  const items = (recommended[r.character] ??= {})
  for (const item of [...r.weapons, ...r.passives]) items[item.id] = Math.min(items[item.id] ?? 3, item.priority)
  for (const item of r.avoid ?? []) (avoid[r.character] ??= {})[item.id] = item.reason
}

// What an evolution needs besides weapons and items (a relic, a level, a Glimmer tech). Not the
// notes that it needs no item: the overlay lists what is needed anyway.
function conditionsOf({ conditions = [] }) {
  const needed = conditions.filter((c) => !c.en.startsWith('No item needed'))
  const text = (lang) => needed.map((c) => c[lang].replace(/\.$/, '')).join('; ')
  return needed.length ? { conditions: { de: text('de'), en: text('en') } } : {}
}

const data = {
  characters: gameIdMap(characters),
  weapons: gameIdMap(weapons),
  passives: gameIdMap(passives),
  names,
  evolutions: evolutions.map((e) => ({
    kind: e.kind,
    result: e.result,
    weapons: e.weapons.map((w) => ({ id: w.id, max: (w.level ?? 'max') === 'max' })),
    passives: e.passives.map((p) => ({ id: p.id, max: p.level === 'max' })),
    ...(e.characters ? { characters: e.characters } : {}),
    ...conditionsOf(e),
  })),
  recommendations: recommended,
  avoid,
  // Weapon or item -> general strength from community tier lists (1 = strong, 2 = good, 3 = decent).
  community: Object.fromEntries(communityTiers.map((t) => [t.id, t.tier])),
  // Weapon -> the stats from the wiki that directly affect it, and passive item -> the stat it
  // raises: for the level-up grades (does an item boost your weapons?).
  scales: Object.fromEntries(weapons.filter((w) => w.affectedBy?.length).map((w) => [w.id, w.affectedBy])),
  itemStats: Object.fromEntries(Object.entries(statItems).map(([stat, item]) => [item, [stat]])),
  // Weapon or item -> how to unlock it, in both languages. With the characters who start with it
  // where that is another way to it (`starters`).
  unlocks: Object.fromEntries(
    unlocks.map(({ id, how, starters }) => {
      const who = starters ? characters.filter((c) => c.startingWeapons.includes(id)).map((c) => c.name) : []
      const list = (or) => who.slice(0, 2).join(` ${or} `)
      return [id, who.length ? { de: `${how.de} Startwaffe von ${list('und')}.`, en: `${how.en} Starting weapon of ${list('and')}.` } : how]
    }),
  ),
  // Items that never come up in level-ups but lie in the stage (rings and Metaglios).
  stageFinds: unlocks.filter((u) => u.stage).map((u) => u.id),
  // Passive items that don't take one of the 6 slots (for the level-up grades' slot check).
  noSlot: passives.filter((p) => p.noSlot).map((p) => p.id),
  // Character -> what its bonus does (boosts, uses, lacks, ignores, weapons), for the level-up
  // grades. Characters whose bonus says nothing of that are left out.
  profiles: Object.fromEntries(
    profiles.filter((p) => Object.keys(p).length > 1).map(({ character, ...profile }) => [character, profile]),
  ),
}

try {
  writeFileSync(target, JSON.stringify(data))
} catch (err) {
  // Windows' Controlled Folder Access (Defender's ransomware protection) blocks node.exe in
  // Documents, Desktop and other protected folders; Node then reports EBADF, ENOENT or EPERM,
  // which says nothing about the cause.
  if (process.platform === 'win32' && ['EBADF', 'ENOENT', 'EPERM', 'EACCES'].includes(err.code)) {
    console.error(
      `Could not write ${target} (${err.code}).\n` +
        'If the project is in Documents, Desktop or another folder protected by Windows\n' +
        "Defender's Controlled Folder Access, Windows blocks the build there. Use\n" +
        'mod\\build-windows.cmd (it builds outside the project), or move the project to a folder\n' +
        'such as C:\\Projects, or allow dotnet.exe and node.exe under Windows Security >\n' +
        'Virus & threat protection > Ransomware protection.',
    )
    process.exit(1)
  }
  throw err
}
console.log(
  `Mod data: ${evolutions.length} evolutions, ${Object.keys(names).length} names, ` +
    `recommendations for ${Object.keys(recommended).length} characters, profiles for ${Object.keys(data.profiles).length}, ` +
    `community tiers for ${communityTiers.length} weapons and items -> ${target}`,
)
