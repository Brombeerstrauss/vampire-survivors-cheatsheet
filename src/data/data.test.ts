import Ajv from 'ajv'
import { describe, expect, it } from 'vitest'
import { checkIntegrity } from './integrity.ts'
import { loadGameData, PACK_FILES } from './load.ts'
import characterProfilesFile from './character-profiles.json'
import communityTiersFile from './community-tiers.json'
import unlocksFile from './unlocks.json'
import { STAT_ITEMS } from './stats.ts'
import packsFile from './packs.json'
import type { CharacterProfiles, CommunityTiers, GameData, LocalizedText } from './types.ts'

const both = (text: string): LocalizedText => ({ de: text, en: text })

const schemas = import.meta.glob<object>('./schema/*.schema.json', { eager: true, import: 'default' })
const files = import.meta.glob('./packs/*/*.json', { eager: true, import: 'default' })

const ajv = new Ajv({ allErrors: true })
for (const [path, schema] of Object.entries(schemas)) {
  ajv.addSchema(schema, path.split('/').pop())
}

function schemaErrors(schemaName: string, json: unknown): string[] {
  const validate = ajv.getSchema(`${schemaName}.schema.json`)
  if (!validate) return [`Schema ${schemaName} fehlt`]
  validate(json)
  return (validate.errors ?? []).map((error) => `${error.instancePath || '/'} ${error.message}`)
}

describe('Game data', () => {
  it('packs.json matches its schema', () => {
    expect(schemaErrors('packs', packsFile)).toEqual([])
  })

  it.each(Object.keys(files))('%s entspricht dem Schema', (path) => {
    const name = PACK_FILES.find((file) => path.endsWith(`/${file}.json`))
    expect(name, 'unknown file name').toBeDefined()
    expect(schemaErrors(name!, files[path])).toEqual([])
  })

  it('every entry is in the folder of its pack', () => {
    expect(loadGameData(packsFile, files).problems).toEqual([])
  })

  it('all references point to existing entries', () => {
    expect(checkIntegrity(loadGameData(packsFile, files).data)).toEqual([])
  })

  it('puts the base game before the DLCs, in the order of packs.json', () => {
    const { data } = loadGameData(packsFile, files)
    const order = [...new Set(data.characters.map((c) => c.source))]
    expect(order).toEqual(data.packs.map((p) => p.id).filter((id) => order.includes(id)))
    expect(data.characters[0]?.source).toBe('base')
  })

  // Without a game ID the app cannot match the entry with data from the mod.
  // To fill them in: python3 -I tools/wiki-import/game_ids.py https://vampire.survivors.wiki/api.php src/data/packs
  it('characters, weapons and items have game IDs (gameIds)', () => {
    const { data } = loadGameData(packsFile, files)
    const missing = [...data.characters, ...data.weapons, ...data.passives]
      .filter((entry) => !entry.gameIds?.length)
      .map((entry) => entry.id)
    expect(missing).toEqual([])
  })
})

describe('Weapon effects', () => {
  it('every stat has a passive item that exists', () => {
    const { data } = loadGameData(packsFile, files)
    const passives = new Set(data.passives.map((p) => p.id))
    expect(Object.values(STAT_ITEMS).filter((id) => !passives.has(id))).toEqual([])
  })

  it('effects texts are plain text in both languages', () => {
    const { data } = loadGameData(packsFile, files)
    const broken = data.weapons
      .filter((w) => w.effects)
      .filter((w) => [w.effects!.de, w.effects!.en].some((t) => !t.trim() || /[{}[\]|]|:\s*$/.test(t)))
      .map((w) => w.id)
    expect(broken).toEqual([])
  })
})

describe('Community tiers', () => {
  const tiers = communityTiersFile as CommunityTiers

  it('unlocks.json matches its schema and names known weapons and items once', () => {
    expect(schemaErrors('unlocks', unlocksFile)).toEqual([])
    const { data } = loadGameData(packsFile, files)
    const known = new Set([...data.weapons, ...data.passives].map((e) => e.id))
    const ids = unlocksFile.unlocks.map((u) => u.id)
    expect(ids.filter((id) => !known.has(id))).toEqual([])
    expect(new Set(ids).size).toBe(ids.length)
  })

  it('community-tiers.json matches its schema', () => {
    expect(schemaErrors('community-tiers', communityTiersFile)).toEqual([])
  })

  it('every entry is a known weapon or passive item, once, rated by known sources', () => {
    const { data } = loadGameData(packsFile, files)
    const known = new Set([...data.weapons, ...data.passives].map((entry) => entry.id))
    const sources = new Set(tiers.sources.map((source) => source.id))
    const problems: string[] = []
    const seen = new Set<string>()
    for (const entry of tiers.tiers) {
      if (!known.has(entry.id)) problems.push(`unknown weapon or item "${entry.id}"`)
      if (seen.has(entry.id)) problems.push(`"${entry.id}" appears more than once`)
      seen.add(entry.id)
      for (const source of entry.sources) if (!sources.has(source)) problems.push(`"${entry.id}": unknown source "${source}"`)
    }
    expect(problems).toEqual([])
  })
})

describe('Character profiles', () => {
  const file = characterProfilesFile as CharacterProfiles

  it('character-profiles.json matches its schema', () => {
    expect(schemaErrors('character-profiles', characterProfilesFile)).toEqual([])
  })

  // A new character needs a line, even an empty one: { "character": "<id>" } = checked, nothing applies.
  it('has exactly one entry per character, in order, naming known weapons', () => {
    const { data } = loadGameData(packsFile, files)
    const weapons = new Set(data.weapons.map((w) => w.id))
    const problems: string[] = []
    const ids = file.profiles.map((p) => p.character)
    if (JSON.stringify(ids) !== JSON.stringify(data.characters.map((c) => c.id)))
      problems.push('the entries differ from the characters (missing, extra, twice or in another order)')
    for (const p of file.profiles) {
      for (const id of p.weapons ?? []) if (!weapons.has(id)) problems.push(`${p.character}: unknown weapon "${id}"`)
      const both = (p.boosts ?? []).filter((s) => p.lacks?.includes(s) || p.ignores?.includes(s))
      if (both.length) problems.push(`${p.character}: ${both.join(', ')} both boosted and lacking or ignored`)
    }
    expect(problems).toEqual([])
  })
})

describe('Schemas reject broken entries', () => {
  it('unknown fields', () => {
    const errors = schemaErrors('weapons', {
      weapons: [
        { id: 'whip', name: 'Whip', source: 'base', kind: 'base', description: '', maxLevel: 8, verified: true, dmg: 10 },
      ],
    })
    expect(errors).not.toEqual([])
  })

  it('texts in only one language', () => {
    const errors = schemaErrors('weapons', {
      weapons: [
        { id: 'whip', name: 'Whip', source: 'base', kind: 'base', description: { de: 'Peitsche' }, maxLevel: 8, verified: true },
      ],
    })
    expect(errors).not.toEqual([])
  })

  it('missing verified', () => {
    const errors = schemaErrors('passives', {
      passives: [{ id: 'spinach', name: 'Spinach', source: 'base', description: '', maxLevel: 5 }],
    })
    expect(errors).not.toEqual([])
  })

  it('IDs with capital letters or spaces', () => {
    const errors = schemaErrors('evolutions', {
      evolutions: [
        { id: 'Holy Wand', kind: 'evolution', source: 'base', result: 'holy-wand', weapons: [{ id: 'magic-wand' }], passives: [], verified: true },
      ],
    })
    expect(errors).not.toEqual([])
  })
})

describe('checkIntegrity', () => {
  const base: GameData = {
    packs: [{ id: 'base', name: both('Base game'), kind: 'base', paid: false, verified: true }],
    characters: [],
    weapons: [
      { id: 'whip', name: 'Whip', source: 'base', kind: 'base', description: both(''), maxLevel: 8, verified: true },
      { id: 'bloody-tear', name: 'Bloody Tear', source: 'base', kind: 'evolved', description: both(''), maxLevel: 1, verified: true },
    ],
    passives: [{ id: 'hollow-heart', name: 'Hollow Heart', source: 'base', description: both(''), maxLevel: 5, verified: true }],
    evolutions: [],
    recommendations: [],
  }

  it('reports nothing for consistent data', () => {
    expect(checkIntegrity(base)).toEqual([])
  })

  it('reports duplicate IDs', () => {
    const data = { ...base, weapons: [...base.weapons, base.weapons[0]!] }
    expect(checkIntegrity(data)).toEqual(['Weapon "whip" appears more than once'])
  })

  it('reports unknown weapons or items to avoid', () => {
    const data: GameData = {
      ...base,
      characters: [{ id: 'antonio', name: 'Antonio', source: 'base', startingWeapons: ['whip'], bonus: both(''), secret: false, verified: true }],
      recommendations: [
        { character: 'antonio', source: 'base', weapons: [], passives: [], avoid: [{ id: 'whip', reason: both('') }, { id: 'garlik', reason: both('') }] },
      ],
    }
    expect(checkIntegrity(data)).toEqual(['Recommendation for "antonio" (base): unknown weapon or item to avoid "garlik"'])
  })

  it('reports references to unknown ingredients and packs', () => {
    const data: GameData = {
      ...base,
      evolutions: [
        {
          id: 'bloody-tear',
          kind: 'evolution',
          source: 'moonspell',
          result: 'bloody-tear',
          weapons: [{ id: 'whipp' }],
          passives: [{ id: 'hollow-hart' }],
          verified: true,
        },
      ],
    }
    expect(checkIntegrity(data)).toEqual([
      'Evolution "bloody-tear": unknown pack "moonspell"',
      'Evolution "bloody-tear": unknown weapon "whipp"',
      'Evolution "bloody-tear": unknown item "hollow-hart"',
    ])
  })

  it('reports game IDs that belong to two entries', () => {
    const [whip, tear] = base.weapons
    const data = { ...base, weapons: [{ ...whip!, gameIds: ['WHIP'] }, { ...tear!, gameIds: ['VAMPIRICA', 'WHIP'] }] }
    expect(checkIntegrity(data)).toEqual(['Weapon "bloody-tear": game ID WHIP already belongs to "whip"'])
  })

  it('reports results that are not evolved weapons', () => {
    const data: GameData = {
      ...base,
      evolutions: [
        { id: 'x', kind: 'evolution', source: 'base', result: 'whip', weapons: [{ id: 'bloody-tear' }], passives: [], verified: true },
      ],
    }
    expect(checkIntegrity(data)).toEqual(['Evolution "x": result "whip" is not marked as "evolved"'])
  })
})
