# License of the game data

The MIT License in the file `LICENSE` applies to the code of this project. It does **not**
apply to the game data.

## What is the game data?

- all files under `src/data/packs/` and the files `src/data/packs.json`,
  `src/data/community-tiers.json`, `src/data/character-profiles.json` and
  `src/data/stat-items.json`
- the German texts under `tools/wiki-import/texts/`
- the file `cheatsheet-data.json` that the mod's build makes from this data (it is part of the
  mod's release ZIP)

## Origin and license

The game data is derived from the [Vampire Survivors Wiki](https://vampire.survivors.wiki/)
(checked again on 6 December 2026; base data from 14 November 2026, weapon effects and character
tips from 18 November 2026) and translated into German. The wiki is licensed under
[Creative Commons Attribution-NonCommercial-ShareAlike 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/)
(CC BY-NC-SA 3.0). The same license therefore applies to the game data in this project.

This means:

- **Attribution:** If you share the data, credit the Vampire Survivors Wiki and its
  contributors as the source.
- **NonCommercial:** The data may not be used for commercial purposes.
- **ShareAlike:** Modified versions are again licensed under CC BY-NC-SA 3.0.

## Community tiers

`src/data/community-tiers.json` contains the project's own grades (tier 1 to 3) for weapons and
passive items. They are computed by a fixed rule from the placements in the community tier
lists named in the file (with links and dates). The file does not contain these tier lists or
their texts; they belong to their authors.

## Official German names

The official German names and texts come from poncle's public localisation sheet (linked
from [github.com/Poncle/vampire-survivors-localisation](https://github.com/Poncle/vampire-survivors-localisation)).
Like all texts from the game, they belong to poncle.

## Content by poncle

Vampire Survivors, the names of characters, weapons and items, and the texts and artwork from
the game belong to poncle. This project is an unofficial fan project and is not affiliated
with poncle.

Artwork from the game is not included in this project. The app loads it from the wiki at
runtime; the files under `src/data/packs/` only contain the URLs.
