import type { LocalizedText, PassiveId, WeaponId } from '../data/types.ts'
import type { Catalog } from './catalog.ts'
import { checkEvolution, ingredientsFor, recipeFor, type EvolutionCheck, type Part } from './evolution.ts'
import { freePassiveSlots, freeWeaponSlots, type RunState } from './run.ts'

export type SuggestionSource = 'evolution' | 'pairing' | 'recommendation'

/**
 * Why something is suggested. The logic only provides building blocks;
 * the UI turns them into sentences in the selected language.
 */
export type SuggestionReason =
  | { type: 'missingFor'; result: WeaponId }
  | { type: 'unionPartner'; result: WeaponId }
  /**
   * Part of an evolved weapon, which can't be picked on a level-up: Magic Wand for Holy Wand, which
   * the union Spirit of Light needs (`result`), or which is recommended (no `result`).
   */
  | { type: 'partOf'; via: WeaponId; result?: WeaponId }
  /** Part of an evolution after the next one: Valmanway for Million Cut while you have the Knife. */
  | { type: 'later'; result: WeaponId }
  | { type: 'pairing'; passive: PassiveId; result: WeaponId }
  | { type: 'recommended'; text: LocalizedText }

export interface Suggestion {
  type: 'weapon' | 'passive'
  id: string
  source: SuggestionSource
  /** Reasons; several if the part serves several purposes. */
  reasons: SuggestionReason[]
  /** Lower = more important. */
  rank: number
}

export type SuggestionWarning =
  /** An item is missing for these evolutions, but all passive slots are full. */
  | { type: 'passiveSlotsFull'; passive: PassiveId; results: WeaponId[] }
  /** A union weapon is missing, but all weapon slots are full. */
  | { type: 'weaponSlotsFull'; weapon: WeaponId; results: WeaponId[] }
  /** More items are missing than there are free passive slots. */
  | { type: 'notEnoughPassiveSlots'; needed: PassiveId[]; free: number }
  /** More union weapons are missing than there are free weapon slots. */
  | { type: 'notEnoughWeaponSlots'; needed: WeaponId[]; free: number }

/** Hint without alarm: the item is only found as a pickup in stages. */
export interface SuggestionHint {
  type: 'stageOnly'
  passive: PassiveId
}

export interface SuggestionResult {
  suggestions: Suggestion[]
  warnings: SuggestionWarning[]
  hints: SuggestionHint[]
}

const RANK: Record<SuggestionSource, number> = { evolution: 0, pairing: 10, recommendation: 20 }
/** Parts of the evolution after the next one: after the direct partners, before pairings. */
const LATER_RANK = 5
/** What an evolved weapon is made of comes right after it. */
const PART_OFFSET = 0.5
/** At most this many steps after the next evolution (Bracelet -> Bi-Bracelet -> Tri-Bracelet -> union). */
const MAX_FOLLOW_UPS = 2

const sameReason = (a: SuggestionReason, b: SuggestionReason) => JSON.stringify(a) === JSON.stringify(b)

/**
 * What should go into the run next?
 *
 * 1. Missing partners for evolutions of weapons you already have. An evolved partner can't be
 *    picked on a level-up: it stays as the goal, and what it is made of follows right after it.
 *    Then the parts of the evolutions after the next one.
 * 2. Weapons that evolve with items you already have
 * 3. Recommendations for the selected character (an evolved weapon again with its parts)
 *
 * Suggestions without a free slot are dropped; instead there is a
 * warning when planned evolutions become impossible because of it.
 */
export function suggestNext(run: RunState, catalog: Catalog): SuggestionResult {
  const ownedWeapons = new Set(run.weapons.map((w) => w.id))
  const ownedPassives = new Set(run.passives.map((p) => p.id))
  const freeWeapons = freeWeaponSlots(run)
  const freePassives = freePassiveSlots(run, catalog)

  // Weapons already evolved into something else in this run, also over several steps (Magic Wand
  // once you have Spirit of Light): not suggested again.
  const alreadyEvolved = (id: string, depth = 0): boolean =>
    depth < 4 &&
    catalog
      .evolutionsFromWeapon(id)
      .some((e) => e.kind !== 'gift' && (ownedWeapons.has(e.result) || alreadyEvolved(e.result, depth + 1)))

  const collected = new Map<string, Suggestion>()
  const add = (type: Suggestion['type'], id: string, source: SuggestionSource, reason: SuggestionReason, rank: number) => {
    const key = `${type}:${id}`
    const existing = collected.get(key)
    if (existing) {
      // "For Holy Wand" says nothing new next to a reason that already names Holy Wand.
      const redundant =
        reason.type === 'partOf' &&
        !reason.result &&
        existing.reasons.some((r) => (r.type === 'partOf' ? r.via : 'result' in r ? r.result : undefined) === reason.via)
      if (!redundant && !existing.reasons.some((r) => sameReason(r, reason))) existing.reasons.push(reason)
      existing.rank = Math.min(existing.rank, rank)
      if (RANK[source] < RANK[existing.source]) existing.source = source
    } else {
      collected.set(key, { type, id, source, reasons: [reason], rank })
    }
  }

  // 1. Planned evolutions: everything that can come from weapons you have
  const planned: EvolutionCheck[] = []
  const seenEvolutions = new Set<string>()
  for (const { id } of run.weapons) {
    for (const evo of catalog.evolutionsFromWeapon(id)) {
      if (seenEvolutions.has(evo.id)) continue
      seenEvolutions.add(evo.id)
      const check = checkEvolution(evo, run, catalog)
      if (!check.characterOk || check.done) continue
      planned.push(check)
    }
  }

  const neededPassives = new Map<string, WeaponId[]>()
  const neededWeapons = new Map<string, WeaponId[]>()
  const need = (part: Part, result: WeaponId) => {
    const target = part.type === 'passive' ? neededPassives : neededWeapons
    const list = target.get(part.id) ?? []
    if (!list.includes(result)) list.push(result)
    target.set(part.id, list)
  }
  for (const check of planned) {
    const result = check.evolution.result
    for (const req of check.missing) {
      const reason: SuggestionReason =
        check.evolution.kind === 'union' ? { type: 'unionPartner', result } : { type: 'missingFor', result }
      add(req.type, req.id, 'evolution', reason, RANK.evolution)
      // An evolved partner (Holy Wand for Spirit of Light) can't be picked on a level-up: what it is
      // made of follows right after it. It grows in the slot of its base weapon.
      if (req.type === 'weapon' && recipeFor(req.id, run, catalog)) {
        for (const part of ingredientsFor(req.id, run, catalog)) {
          need(part, req.id)
          add(part.type, part.id, 'evolution', { type: 'partOf', via: req.id, result }, RANK.evolution + PART_OFFSET)
        }
      } else {
        need(req, result)
      }
    }
  }

  // Then the evolutions after the next one, up to MAX_FOLLOW_UPS steps on: Valmanway for Million
  // Cut while you have the Knife, which first becomes Thousand Edge.
  const walk = (from: WeaponId, seen: Set<string>, depth: number) => {
    for (const evo of catalog.evolutionsFromWeapon(from)) {
      if (seen.has(evo.result) || ownedWeapons.has(evo.result)) continue
      const check = checkEvolution(evo, run, catalog)
      if (!check.characterOk) continue
      if (depth > 0) {
        for (const req of check.missing) {
          if (req.id === from) continue
          const parts: Part[] = req.type === 'weapon' ? ingredientsFor(req.id, run, catalog) : [req]
          for (const part of parts) add(part.type, part.id, 'evolution', { type: 'later', result: evo.result }, LATER_RANK)
        }
      }
      if (depth < MAX_FOLLOW_UPS) walk(evo.result, new Set([...seen, evo.result]), depth + 1)
    }
  }
  for (const { id } of run.weapons) walk(id, new Set([id]), 0)

  // 2. Weapons that make an evolution with items you have
  for (const { id } of run.passives) {
    for (const evo of catalog.evolutionsWithPassive(id)) {
      if (evo.kind !== 'evolution' || evo.weapons.length !== 1) continue
      const weapon = evo.weapons[0]!.id
      if (ownedWeapons.has(weapon) || ownedWeapons.has(evo.result)) continue
      if (!checkEvolution(evo, run, catalog).characterOk) continue
      add('weapon', weapon, 'pairing', { type: 'pairing', passive: id, result: evo.result }, RANK.pairing)
    }
  }

  // 3. Recommendations for the character
  if (run.character) {
    for (const rec of catalog.recommendationsFor(run.character)) {
      for (const w of rec.weapons) {
        if (ownedWeapons.has(w.id) || alreadyEvolved(w.id)) continue
        const rank = RANK.recommendation + w.priority
        add('weapon', w.id, 'recommendation', { type: 'recommended', text: w.reason }, rank)
        // A recommended evolved weapon can't be picked on a level-up: what it is made of follows.
        if (recipeFor(w.id, run, catalog)) {
          for (const part of ingredientsFor(w.id, run, catalog))
            add(part.type, part.id, 'recommendation', { type: 'partOf', via: w.id }, rank + PART_OFFSET)
        }
      }
      for (const p of rec.passives) {
        if (!ownedPassives.has(p.id))
          add('passive', p.id, 'recommendation', { type: 'recommended', text: p.reason }, RANK.recommendation + p.priority)
      }
    }
  }

  // Warnings about running out of slots
  const warnings: SuggestionWarning[] = []
  const hints: SuggestionHint[] = []
  const slotNeeded = (id: string) => {
    const passive = catalog.passive(id)
    return !passive?.noSlot && !passive?.ignoresSlotLimit
  }
  const passiveSlotsNeeded = [...neededPassives.keys()].filter(slotNeeded)

  if (passiveSlotsNeeded.length > freePassives) {
    if (freePassives === 0) {
      for (const [id, results] of neededPassives) {
        if (slotNeeded(id)) warnings.push({ type: 'passiveSlotsFull', passive: id, results })
      }
    } else {
      warnings.push({ type: 'notEnoughPassiveSlots', needed: passiveSlotsNeeded, free: freePassives })
    }
  }
  if (neededWeapons.size > freeWeapons) {
    if (freeWeapons === 0) {
      for (const [id, results] of neededWeapons) warnings.push({ type: 'weaponSlotsFull', weapon: id, results })
    } else {
      warnings.push({ type: 'notEnoughWeaponSlots', needed: [...neededWeapons.keys()], free: freeWeapons })
    }
  }
  for (const id of neededPassives.keys()) {
    if (catalog.passive(id)?.stageOnly) hints.push({ type: 'stageOnly', passive: id })
  }

  // An evolved weapon needs a free slot only for base weapons you don't have yet.
  const weaponSlotNeeded = (id: string) =>
    !recipeFor(id, run, catalog) || ingredientsFor(id, run, catalog).some((p) => p.type === 'weapon')

  const suggestions = [...collected.values()]
    .filter((s) => !(s.type === 'weapon' && (ownedWeapons.has(s.id) || alreadyEvolved(s.id))))
    .filter((s) => !(s.type === 'passive' && ownedPassives.has(s.id)))
    .filter((s) => (s.type === 'weapon' ? freeWeapons > 0 || !weaponSlotNeeded(s.id) : freePassives > 0 || !slotNeeded(s.id)))
    .sort((a, b) => a.rank - b.rank || b.reasons.length - a.reasons.length)
    // After sorting: a recommendation still counts as a reason of its own for the order.
    .map((s) => ({ ...s, reasons: withoutRepeats(s.reasons, catalog) }))

  return { suggestions, warnings, hints }
}

/** The weapons a reason names: what an evolution results in, and the evolved weapon a part is for. */
const namedWeapons = (r: SuggestionReason): string[] =>
  r.type === 'partOf' ? [r.via, ...(r.result ? [r.result] : [])] : 'result' in r ? [r.result] : []

/**
 * Leaves out a recommendation that only repeats another reason: "Partner for the union Spirit of
 * Light." next to "Union partner for Spirit of Light". One that adds something ("Partner for
 * Bloody Tear and more health.") stays. The recommendations' texts follow these patterns.
 */
function withoutRepeats(reasons: SuggestionReason[], catalog: Catalog): SuggestionReason[] {
  const named = reasons.flatMap(namedWeapons)
  const repeats = (text: LocalizedText) =>
    named.some((id) => {
      const weapon = catalog.weapon(id)
      if (!weapon) return false
      const en = weapon.name
      const de = weapon.nameDe ?? weapon.name
      return (
        [`Needed for ${en}.`, `Partner for ${en}.`, `Partner for the union ${en}.`].includes(text.en) &&
        [`Nötig für ${de}.`, `Partner für ${de}.`, `Partner für die Union ${de}.`].includes(text.de)
      )
    })
  return reasons.filter((r) => r.type !== 'recommended' || !repeats(r.text))
}
