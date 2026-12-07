import profilesFile from './character-profiles.json'
import type { CharacterId, CharacterProfile, CharacterProfiles, Stat } from './types.ts'

const byCharacter = new Map((profilesFile as CharacterProfiles).profiles.map((p) => [p.character, p]))

/** What the character's bonus does (src/data/character-profiles.json); undefined if nothing applies. */
export function profileFor(id: CharacterId): CharacterProfile | undefined {
  const profile = byCharacter.get(id)
  return profile && Object.keys(profile).length > 1 ? profile : undefined
}

/**
 * Boosted stats that make some weapons fit the character better than others. Might and
 * Cooldown help every weapon; the rarer stats (Armor, Curse ...) affect only a handful.
 */
export const WEAPON_FIT_STATS: readonly Stat[] = ['area', 'amount', 'duration', 'speed', 'luck']
