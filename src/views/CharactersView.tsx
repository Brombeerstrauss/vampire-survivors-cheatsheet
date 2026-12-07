import { useState, type ReactNode } from 'react'
import { EvolutionLine } from '../components/EvolutionLine.tsx'
import {
  Card,
  EmptyHint,
  EntryIcon,
  EntryName,
  Pill,
  SearchField,
  Section,
  SortToggle,
  SourceBadge,
  UnverifiedBadge,
} from '../components/ui.tsx'
import { buttonClass, matches } from '../components/styles.ts'
import { profileFor, WEAPON_FIT_STATS } from '../data/profiles.ts'
import { STAT_ITEMS } from '../data/stats.ts'
import type { AvoidedItem, Character, RecommendedItem, Stat } from '../data/types.ts'
import { useI18n } from '../i18n/index.ts'
import { searchNames, sortByName } from '../i18n/names.ts'
import type { Catalog } from '../logic/catalog.ts'
import { isRunEmpty, startRun } from '../logic/run.ts'
import { useAppState } from '../state/context.ts'
import { characterHref, navigate, passiveHref, weaponHref } from '../state/route.ts'

export function CharactersView({ selectedId }: { selectedId?: string }) {
  const { catalog, settings, setSortOrder } = useAppState()
  const { t, lang } = useI18n()
  const [query, setQuery] = useState('')

  const selected = selectedId ? catalog.character(selectedId) : undefined
  const ordered = settings.characterSort === 'name' ? sortByName(catalog.characters, lang) : catalog.characters
  const visible = ordered.filter(
    (c) =>
      (settings.showSecrets || !c.secret || c.id === selectedId) &&
      (matches(searchNames(c), query) ||
        c.startingWeapons.some((w) => {
          const weapon = catalog.weapon(w)
          return weapon ? matches(searchNames(weapon), query) : false
        })),
  )

  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-6 md:grid-cols-[minmax(0,22rem)_minmax(0,1fr)] md:items-start">
      <div className={`space-y-3 ${selected ? 'hidden md:block' : ''}`}>
        <SearchField value={query} onChange={setQuery} placeholder={t.searchCharacter} />
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="text-xs text-white/50">
            {t.characterCount(visible.length, catalog.characters.length, !settings.showSecrets)}
          </p>
          <SortToggle value={settings.characterSort} onChange={(order) => setSortOrder('characters', order)} />
        </div>
        {visible.length === 0 ? (
          <EmptyHint>{t.noCharacterMatches}</EmptyHint>
        ) : (
          <ul className="space-y-1.5 md:max-h-[calc(100dvh-12rem)] md:overflow-y-auto md:pr-1">
            {visible.map((c) => (
              <li key={c.id}>
                <CharacterRow character={c} catalog={catalog} active={c.id === selectedId} />
              </li>
            ))}
          </ul>
        )}
      </div>

      <div className={selected ? '' : 'hidden md:block'}>
        {selected ? <CharacterDetail character={selected} /> : <EmptyHint>{t.pickCharacterHint}</EmptyHint>}
      </div>
    </div>
  )
}

function CharacterRow({ character, catalog, active }: { character: Character; catalog: Catalog; active: boolean }) {
  const { t, shortName } = useI18n()
  const weapons = character.startingWeapons.map((id) => {
    const weapon = catalog.weapon(id)
    return weapon ? shortName(weapon) : id
  })
  return (
    <a
      href={characterHref(character.id)}
      aria-current={active ? 'page' : undefined}
      className={`flex items-center gap-3 rounded-2xl border p-2.5 transition-colors ${
        active ? 'border-gold-500/50 bg-gold-500/10' : 'border-white/8 bg-night-800/70 hover:bg-night-700/70'
      }`}
    >
      <EntryIcon entry={character} />
      <span className="min-w-0 flex-1">
        <span className="flex flex-wrap items-center gap-1.5">
          <EntryName entry={character} className="font-medium" />
          {character.secret && <Pill>{t.secret}</Pill>}
          <SourceBadge source={character.source} />
        </span>
        <span className="block truncate text-sm text-white/55">
          {weapons.length > 0 ? weapons.join(' + ') : t.noStartingWeapon}
        </span>
      </span>
      <span className="text-white/30" aria-hidden="true">
        ›
      </span>
    </a>
  )
}

function CharacterDetail({ character }: { character: Character }) {
  const { catalog, run, updateRun } = useAppState()
  const { t, text, shortName } = useI18n()
  const recommendations = catalog.recommendationsFor(character.id)
  const recWeapons = mergeRecommended(recommendations.flatMap((r) => r.weapons))
  const recPassives = mergeRecommended(recommendations.flatMap((r) => r.passives))
  const summaries = recommendations.map((r) => text(r.summary)).filter(Boolean)
  const name = shortName(character)

  const start = () => {
    const replacing = !isRunEmpty(run)
    updateRun((_, cat) => startRun(cat, character.id), replacing ? t.startedRunWith(name) : undefined)
    navigate({ view: 'run' })
  }

  return (
    <article className="space-y-6">
      <a href="#/characters" className={`${buttonClass.ghost} -ml-3 md:hidden`}>
        {t.allCharacters}
      </a>

      <header className="flex items-start gap-4">
        <EntryIcon entry={character} size="lg" />
        <div className="min-w-0 space-y-1.5">
          <h1 className="text-2xl leading-tight font-bold">
            <EntryName entry={character} />
          </h1>
          <div className="flex flex-wrap gap-1.5">
            {character.secret && <Pill>{t.secret}</Pill>}
            <SourceBadge source={character.source} />
            <UnverifiedBadge verified={character.verified} />
          </div>
          <p className="text-white/80">{text(character.bonus)}</p>
          {character.note && <p className="text-sm text-white/50">{text(character.note)}</p>}
        </div>
      </header>

      <button type="button" className={`${buttonClass.primary} w-full sm:w-auto`} onClick={start}>
        {t.startRunWith(name.split(' ')[0] ?? name)}
      </button>

      <Section title={character.startingWeapons.length > 1 ? t.startingWeapons : t.startingWeapon}>
        {character.startingWeapons.length === 0 ? (
          <EmptyHint>{t.startsWithoutWeapon(name)}</EmptyHint>
        ) : (
          <div className="space-y-3">
            {character.startingWeapons.map((id) => (
              <StartingWeapon key={id} weaponId={id} characterId={character.id} />
            ))}
          </div>
        )}
      </Section>

      <ProfileFacts character={character} />

      <Section title={t.recommendations}>
        {recWeapons.length === 0 && recPassives.length === 0 ? (
          <EmptyHint>{t.noRecommendations(name)}</EmptyHint>
        ) : (
          <div className="space-y-4">
            {summaries.map((s) => (
              <p key={s} className="text-white/80">
                {s}
              </p>
            ))}
            <div className="grid gap-4 lg:grid-cols-2">
              <RecommendedList title={t.weapons} items={recWeapons} type="weapon" />
              <RecommendedList title={t.passiveItems} items={recPassives} type="passive" />
            </div>
            <AvoidList items={recommendations.flatMap((r) => r.avoid ?? [])} />
          </div>
        )}
      </Section>
    </article>
  )
}

function StartingWeapon({ weaponId, characterId }: { weaponId: string; characterId: string }) {
  const { catalog } = useAppState()
  const { t, text } = useI18n()
  const weapon = catalog.weapon(weaponId)
  if (!weapon) return null
  const evolutions = catalog
    .evolutionsFromWeapon(weaponId)
    .filter((e) => !e.characters || e.characters.includes(characterId))

  return (
    <Card className="space-y-3">
      <a href={weaponHref(weapon.id)} className="flex items-center gap-3">
        <EntryIcon entry={weapon} />
        <span>
          <EntryName entry={weapon} className="block font-semibold" />
          <span className="block text-sm text-white/60">{text(weapon.description)}</span>
        </span>
      </a>
      {evolutions.length === 0 ? (
        <p className="rounded-xl bg-white/5 px-3 py-2 text-sm text-white/70">
          {weapon.kind === 'evolved' ? t.startsEvolved : t.noEvolution}
        </p>
      ) : (
        <div className="space-y-3 border-t border-white/8 pt-3">
          {evolutions.map((evo) => (
            <EvolutionLine key={evo.id} evolution={evo} catalog={catalog} />
          ))}
        </div>
      )}
    </Card>
  )
}

/** Weapons and items the wiki clearly advises against for this character. */
function AvoidList({ items }: { items: AvoidedItem[] }) {
  const { catalog } = useAppState()
  const { t, text } = useI18n()
  const shown = items.filter((item, i) => items.findIndex((x) => x.id === item.id) === i)
  if (shown.length === 0) return null
  return (
    <div className="space-y-2">
      <h3 className="text-sm font-medium text-red-200/80">{t.betterAvoid}</h3>
      <ul className="space-y-1.5">
        {shown.map((item) => {
          const weapon = catalog.weapon(item.id)
          const entry = weapon ?? catalog.passive(item.id)
          if (!entry) return null
          return (
            <li key={item.id}>
              <a
                href={weapon ? weaponHref(item.id) : passiveHref(item.id)}
                className="flex items-start gap-3 rounded-xl p-2 hover:bg-white/5"
              >
                <EntryIcon entry={entry} size="sm" />
                <span className="min-w-0 flex-1">
                  <EntryName entry={entry} className="font-medium" />
                  <span className="block text-sm text-white/60">{text(item.reason)}</span>
                </span>
              </a>
            </li>
          )
        })}
      </ul>
    </div>
  )
}

/** What fits the character's bonus (src/data/character-profiles.json), as short lines with links. */
function ProfileFacts({ character }: { character: Character }) {
  const { catalog } = useAppState()
  const { t, lang, shortName } = useI18n()
  const profile = profileFor(character.id)
  if (!profile) return null

  const link = (href: string, label: string) => (
    <a key={href} href={href} className="underline decoration-white/30 underline-offset-2 hover:decoration-white">
      {label}
    </a>
  )
  const joined = (parts: ReactNode[]) => parts.flatMap((part, i) => (i === 0 ? [part] : [', ', part]))
  // A stat with the passive item that raises it: "Recovery (Pummarola)"; just the item when
  // both are called the same ("Armor").
  const withItems = (stats: Stat[]) =>
    joined(
      stats.map((stat) => {
        const item = catalog.passive(STAT_ITEMS[stat])
        if (item && shortName(item) === t.stat[stat]) return link(passiveHref(item.id), t.stat[stat])
        return (
          <span key={stat}>
            {t.stat[stat]}
            {item && <> ({link(passiveHref(item.id), shortName(item))})</>}
          </span>
        )
      }),
    )
  const fitStats = (profile.boosts ?? []).filter((stat) => WEAPON_FIT_STATS.includes(stat))
  const weapons = (profile.weapons ?? []).flatMap((id) => {
    const weapon = catalog.weapon(id)
    return weapon ? [link(weaponHref(id), shortName(weapon))] : []
  })
  const lines: ReactNode[] = []
  const list = new Intl.ListFormat(lang, { type: 'conjunction' })
  if (fitStats.length) lines.push(t.profileBoosts(list.format(fitStats.map((stat) => t.stat[stat]))))
  if (weapons.length) lines.push(<>{t.profileWeapons} {joined(weapons)}</>)
  if (profile.uses?.length) lines.push(<>{t.profileUses} {withItems(profile.uses)}</>)
  if (profile.lacks?.length) lines.push(<>{t.profileLacks} {withItems(profile.lacks)}</>)
  if (profile.ignores?.length) lines.push(<>{t.profileIgnores} {withItems(profile.ignores)}</>)
  if (lines.length === 0) return null

  return (
    <Section title={t.profileTitle}>
      <ul className="list-disc space-y-1 pl-5 text-white/80">
        {lines.map((line, i) => (
          <li key={i}>{line}</li>
        ))}
      </ul>
      <p className="mt-2 text-sm text-white/50">{t.profileHint}</p>
    </Section>
  )
}

/** Merges recommendations from several packs (the highest priority wins). */
function mergeRecommended(items: RecommendedItem[]): RecommendedItem[] {
  const byId = new Map<string, RecommendedItem>()
  for (const item of items) {
    const existing = byId.get(item.id)
    if (!existing || item.priority < existing.priority) byId.set(item.id, item)
  }
  return [...byId.values()].sort((a, b) => a.priority - b.priority)
}

function RecommendedList({ title, items, type }: { title: string; items: RecommendedItem[]; type: 'weapon' | 'passive' }) {
  const { catalog } = useAppState()
  const { t, text } = useI18n()
  if (items.length === 0) return null
  return (
    <div className="space-y-2">
      <h3 className="text-sm font-medium text-white/70">{title}</h3>
      <ul className="space-y-1.5">
        {items.map((item) => {
          const entry = type === 'weapon' ? catalog.weapon(item.id) : catalog.passive(item.id)
          if (!entry) return null
          return (
            <li key={item.id}>
              <a
                href={type === 'weapon' ? weaponHref(item.id) : passiveHref(item.id)}
                className="flex items-start gap-3 rounded-xl p-2 hover:bg-white/5"
              >
                <EntryIcon entry={entry} size="sm" />
                <span className="min-w-0 flex-1">
                  <span className="flex flex-wrap items-center gap-1.5">
                    <EntryName entry={entry} className="font-medium" />
                    <Pill tone={item.priority === 1 ? 'gold' : 'neutral'}>{t.priority[item.priority]}</Pill>
                  </span>
                  <span className="block text-sm text-white/60">{text(item.reason)}</span>
                </span>
              </a>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
