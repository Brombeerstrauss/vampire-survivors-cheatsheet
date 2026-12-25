# Übergabe: Vampire Survivors Cheatsheet

Stand: 22.12.2026. Für die Weiterarbeit mit einer anderen KI (z. B. in Mammouth AI) oder von Hand.
Abschnitt 1 ist zum Einfügen als erste Nachricht oder Projektanweisung gedacht, der Rest ist
Nachschlagewerk. Lade diese Datei bei jeder neuen Unterhaltung mit hoch.

---

## 1. Start-Anweisung (zum Einfügen)

```text
Du hilfst mir bei meinem Projekt "vampire-survivors-cheatsheet" (GitHub: Brombeerstrauss/vampire-survivors-cheatsheet).
Die Datei HANDOVER.md beschreibt Projekt, Regeln, Stand und offene Punkte. Lies sie zuerst vollständig.

So arbeiten wir:
- Antworte auf Deutsch, duze mich, kurz und präzise, faktenbasiert, ohne Floskeln.
- Sag "weiß ich nicht", statt zu raten. Hinterfrage Annahmen, auch meine.
- Stell am Ende höchstens eine Frage, und nur wenn sie wirklich nötig ist.
- Biete Open-Source-Alternativen an, wenn sie passen.
- Du kannst keinen Code ausführen und nicht auf GitHub zugreifen: Sag mir genau, welche Dateien du
  sehen musst, und welche Befehle ich ausführen soll. Gib Änderungen als vollständige Dateien oder als
  eindeutige Ersetzungen (alter Text -> neuer Text) aus, nie als "...rest bleibt gleich" ohne Ort.
- Erfinde keine Spiel-Interna (Feld- oder Methodennamen des Spiels). Wenn unbekannt: per Reflection mit
  Fallback-Namen lesen und Log-Zeilen bzw. /debug-Ausgabe einbauen, damit ich nachsehen kann.
- Code, Kommentare, Commit-Messages und READMEs auf Englisch. Oberflächentexte immer Deutsch und Englisch.
- Halte dich an die Regeln in HANDOVER.md Abschnitt 4 (Git, Tests, Daten).
```

---

## 2. Was das Projekt ist

Zwei Teile in einem Repo:

1. **Web-App (PWA)**: inoffizieller Begleiter für Vampire Survivors, Deutsch und Englisch. Charaktere,
   Waffen, Items, Entwicklungen, Run-Tracker, Empfehlungen, DLC-Filter, sortierbar ("wie im Spiel" oder A–Z).
   Live: https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/ (wird bei jedem Push auf `main`
   automatisch über GitHub Actions gebaut und veröffentlicht, `.github/workflows/deploy.yml`). App-Version
   0.5.0 (`package.json`). Dazu statische Seiten für Suchmaschinen: Entwicklungstabelle (`/evolutions/`,
   `/evolutions/de/`), eine Seite je Charakter (`/characters/<id>/`, `/characters/de/<id>/`, plus Übersicht)
   und Mod-Seiten (`/mod/`, `/mod/de/`). Ist der Mod verbunden und älter als die Version, die die App kennt, zeigt sie einen Update-Hinweis.
2. **Mod `VSCheatsheetBridge`** (`mod/`): BepInEx-6-Plugin (IL2CPP) mit einem Overlay im Spiel:
   - fehlende Teile für die nächste Entwicklung jeder Waffe,
   - Noten A+ bis D für die Karten auf dem Level-up-Bildschirm (passend zu Charakter und Build),
   - Minimap (Prototyp) mit Gegenständen, Truhen, Portalen, Gegnern, Bossen, Mitspielern im Koop und dem
     Kartenbild der Stage, Menü auf F7 (auch mit nur einer Taste: tippen = weiter, halten = auslösen),
   - lokaler Server `http://127.0.0.1:47321` (`/state`, `/events`, `/debug`), über den die App den Run
     übernehmen kann,
   - optional (Standard aus) ein Update-Hinweis im Overlay; die Installationsskripte warnen vor einem
     veralteten Ordner. Heruntergeladen wird nie automatisch.

Ich spiele meist auf dem **Steam Deck** (SteamOS 3, Proton). Overlay, Minimap und Kartenbild laufen dort;
was noch nicht ausdrücklich bestätigt ist, steht in Abschnitt 8.

---

## 3. Aufbau des Repos

| Pfad | Inhalt |
|---|---|
| `src/data/packs/<pack>/*.json` | Spieldaten je Pack (base + 8 DLCs): characters, weapons, passives, evolutions, recommendations |
| `src/data/packs.json` | Liste der Packs |
| `src/data/unlocks.json` | wie man Waffen und Items freischaltet (Wiki-Spalte "Unlock Requirements", von Hand übersetzt); nur fürs Overlay. Fehlt absichtlich, was von Anfang an frei oder im Wiki unklar ist |
| `src/data/community-tiers.json` | Stärke aus Community-Tierlisten (Tier 1–3), Quellen stehen in der Datei |
| `src/data/stat-items.json` | Stat -> passives Item (z. B. might -> spinach) |
| `src/data/character-profiles.json` | was der Bonus jedes Charakters bewirkt, von Hand aus dem Bonustext gelesen: erhöhte Stats (`boosts`), Stats für die Fähigkeit (`uses`), Malus (`lacks`), Stats ohne Wirkung (`ignores`), genannte Waffen (`weapons`). Eine Zeile je Charakter; die App zeigt es auf der Charakterseite ("Was zum Bonus passt", `src/data/profiles.ts`), der Mod nutzt es für die Level-up-Noten. Der Wiki-Import überschreibt die Datei nicht |
| `src/data/schema/` | JSON-Schemas; `src/data/data.test.ts` prüft Schema und Verweise |
| `src/data/types.ts` | TypeScript-Typen mit Beschreibung jedes Felds |
| `src/logic/` | Entwicklungslogik, Run, Vorschläge, Mod-Anbindung (mit Tests) |
| `src/state/` | Einstellungen (`localStorage`), Navigation, Mod-Verbindung |
| `src/i18n/` | UI-Texte de/en, Namensanzeige, Sortierung (`names.ts`) |
| `src/views/` | Ansichten: Characters, Run, Library (Waffen/Items), Settings |
| `src/components/` | UI-Bausteine (`ui.tsx`: Card, Pill, SortToggle, …; `ModUpdateNotice.tsx`: Hinweis auf eine neuere Mod-Version) |
| `tools/wiki-import/` | Python-Werkzeuge, die die Daten aus dem Wiki erzeugt haben (`run.sh`, `weapon_effects.py`, `wiki_tips.py`, Texte in `texts/`) |
| `scripts/export-mod-data.mjs` | erzeugt `cheatsheet-data.json` für den Mod aus den App-Daten (eine Datenquelle) |
| `mod/VSCheatsheetBridge/` | Quellcode des Plugins (siehe Abschnitt 6) |
| `mod/harness/` | Test ohne Spiel: kompiliert das Plugin gegen Attrappen, `check.sh` vergleicht die Ausgaben mit `expected/` (siehe Abschnitt 5) |
| `.github/workflows/mod.yml` | prüft auf GitHub bei jeder Mod-Änderung: Harness (`check.sh`), `shellcheck`, PowerShell-Syntax |
| `mod/build-linux.sh` | richtet auf Linux/Steam Deck alles ein (nach Rückfrage BepInEx, Proton-Einstellung, erster Spielstart), baut das Plugin und kopiert es ins Spiel |
| `mod/build-windows.cmd`, `mod/build-windows.ps1` | dasselbe für Windows (Doppelklick); mit PowerShell 7 unter Linux nur teilweise testbar |
| `public/mod/` | statische Mod-Seiten (Englisch, Deutsch) für Suchmaschinen |
| `scripts/build-static-pages.mjs` | erzeugt beim Build die Entwicklungstabelle und je Charakter eine Seite (Englisch, Deutsch) und die Sitemap |
| `mod/README.md` | Mod-Doku: Installation, Bauen, Steam Deck, Testen, alle Einstellungen |
| `README.md` | App-Doku: Funktionen, Daten, Regeln, Quellen, Lizenzen |

Lizenzen: Code MIT, Spieldaten CC BY-NC-SA 3.0 (aus dem Vampire Survivors Wiki), Bilder gehören poncle
und werden nur vom Wiki eingebunden, nie kopiert.

---

## 4. Regeln für die Arbeit

**Git**
- Änderungen an der **Web-App** (alles außer `mod/`) gehen **direkt auf `main`**, damit die App sofort
  aktualisiert wird.
- Änderungen am **Mod** gehen auf einen Branch und per **Pull Request**. Gemergt wird erst, wenn ich es
  sage (meist nach meinem Test im Spiel).
- Nach dem Merge löscht GitHub den Branch automatisch.
- Mergen: über den grünen Knopf in der PR auf GitHub. (Claude-Sitzungen mergen lokal mit `git merge --no-ff`
  und pushen `main`; GitHub erkennt die PR dann als gemergt.)
- Die E-Mail-Adressen in der Commit-Historie (posteo-Adresse, Firmenadresse aus PR #1) sind laut Besitzer in
  Ordnung: Historie nicht umschreiben.
- **Versionsnummer:** Bei jeder Mod-Änderung `<Version>` in `mod/VSCheatsheetBridge/VSCheatsheetBridge.csproj`
  erhöhen (0.11.0 → 0.12.0 für Neues, 0.11.1 für Korrekturen). Der Update-Hinweis im Spiel und in den
  Skripten vergleicht genau diese Nummer mit der auf `main`; ohne neue Nummer erfährt niemand vom Update.
- Commit-Messages: Englisch, erste Zeile kurz ("Minimap: drag with the mouse, show enemies and bosses"),
  darunter ein kurzer Absatz, was und warum.

**Vor jedem Commit**
- App: `npm test` (Logik + alle JSON-Dateien gegen Schema und Verweise), `npm run build` (inkl. TypeScript),
  `npm run lint`.
- Mod: `bash mod/harness/check.sh` (alle Harness-Tests, verglichen mit `mod/harness/expected/`; ändert sich
  ein Ergebnis gewollt, die Datei neu schreiben und mitcommitten). Dieselbe Prüfung läuft auf GitHub
  (`.github/workflows/mod.yml`). Der echte Build braucht die Spieldateien und läuft nur bei mir.

**Daten**
- IDs: Kleinbuchstaben mit Bindestrich (`magic-wand`). Verweise nur über IDs.
- `gameIds`: die internen Spiel-IDs (`WHIP`, `MAXHEALTH`) aus dem Wiki-Infobox-Feld `id`.
- Texte immer zweisprachig `{ "de": "…", "en": "…" }`. `name` = englischer Spielname, `nameDe` = offizieller
  deutscher Name, `nameDeHint` = eigene Übersetzung.
- `verified: false`, wenn nicht sicher gegen das Wiki geprüft.
- Neues DLC: Ordner unter `src/data/packs/` mit den fünf Dateien + Eintrag in `packs.json`, kein Code nötig.
- Neuer Charakter: eine Zeile in `src/data/character-profiles.json`, aus dem Bonustext gelesen (nur
  `character`, wenn der Bonus zu Stats und Waffen nichts sagt). `npm test` schlägt fehl, wenn einer fehlt.
  Nur was den ganzen Run gilt; Effekte zum Start, bei wenig Leben oder nach dem Wiederbeleben zählen nicht.
- Quellen nennen (Wiki, Tierlisten); keine Daten erfinden.

**Mod-Technik (wichtig, sonst stürzt das Spiel ab oder es geht kaputt)**
- **Kein `OnGUI`/IMGUI**: führte unter BepInEx be.788 + Unity 6 zu Abstürzen in `coreclr.dll`. Overlay und
  Minimap bestehen aus normalen Unity-UI-Objekten (Canvas, Image, TextMeshProUGUI), die nur bei Änderungen
  neu aufgebaut bzw. ein paar Mal pro Sekunde verschoben werden.
- Spiel nur im **Hauptthread** lesen (`BridgeBehaviour.Update`). Der Server bekommt fertige JSON-Strings.
- Spielobjekte per **Reflection mit Fallback-Namen** lesen (`RunReader.Get`/`GetMember`), damit umbenannte
  Felder nicht den Build oder den Start brechen. Das Projekt referenziert zwar die Interop-Assemblies des
  Spiels (deshalb braucht der Build die Spieldateien), direkt aufgerufen wird aus dem Spiel aber nur
  `VampireSurvivors.Graphics.SpriteManager`. Il2Cpp-Listen sind keine .NET-Enumerables: `RunReader.Items()`.
- Neue gelesene Objekte mit `RunReader.AddDebugEntry` in `/debug` aufnehmen, damit umbenannte Felder
  auffindbar sind; einmalige Log-Zeilen mit Präfix (`[Minimap] …`) für die Fehlersuche.
- Tasten und Maus über `user32.dll` (`GetAsyncKeyState`, `GetCursorPos`), nicht über Unity Input.
  Unter Proton nicht bestätigt.

---

## 5. Befehle

```bash
# App
npm install
npm run dev          # http://localhost:5173
npm test
npm run build
npm run lint

# Mod-Daten aus den App-Daten erzeugen (macht der Mod-Build selbst)
node scripts/export-mod-data.mjs <ziel.json>

# Mod bauen, Windows: Doppelklick auf mod\build-windows.cmd (findet das Spiel, installiert nach
# Rückfrage BepInEx be.794 mit fester SHA-256, auch über ein älteres, und startet das Spiel einmal über Steam, lädt .NET/Node
# bei Bedarf nach %LOCALAPPDATA%\vs-cheatsheet-build und baut auch dorthin, nach build\bin, build\obj,
# build\release: der Überwachte Ordnerzugriff von Windows sperrt dotnet/node in Dokumente und Desktop),
# oder von Hand:
dotnet build mod/VSCheatsheetBridge -c Release -p:GameDir="<Spielordner>"
# Mod bauen, Linux/Steam Deck (findet das Spiel, installiert nach Rückfrage BepInEx be.794 mit fester
# SHA-256, auch über ein älteres, setzt winhttp=native,builtin im Proton-Präfix, falls die Startoption fehlt, startet das Spiel
# einmal über Steam, lädt .NET/Node bei Bedarf nach ~/.cache)
bash mod/build-linux.sh

# Test ohne Spiel (.NET SDK 8+)
cd mod/harness
dotnet run -- minimap
node ../../scripts/export-mod-data.mjs cheatsheet-data.json   # einmal und nach Datenänderungen
dotnet run -- grading
dotnet run -- stagemap
dotnet run -- update        # mit "update live" auch die Abfrage bei GitHub
dotnet run -- menukey
bash check.sh               # alle Tests, verglichen mit expected/

# Wiki-Import (Python, braucht Netz zum Wiki)
bash tools/wiki-import/run.sh
```

Im Spiel testen: Log `BepInEx/LogOutput.log`, Einstellungen `BepInEx/config/de.cheatsheet.vs.bridge.cfg`
(nur bei geschlossenem Spiel bearbeiten), `curl http://127.0.0.1:47321/state` bzw. `/debug`.

Vorausgesetzt: Vampire Survivors 1.17.x (Unity 6000.3.24f1, IL2CPP), BepInEx 6.0.0-be.794 oder neuer
(`BepInEx-Unity.IL2CPP-win-x64`, SHA-256 `0db23e25…76ca1f60`, fest in beiden Skripten als `BEPINEX_BUILD`/
`$BepInExBuild`; die Skripte lesen die Build-Nummer aus `BepInEx/core/BepInEx.Core.dll` und ersetzen ältere,
dabei löschen sie `BepInEx/interop`). Seit dem Spiel-Update 1.17 (15.12.2026) stürzt das Spiel mit be.788
direkt beim Start ab, auch ohne Plugin (Windows: "Exception Processing Message 0xc0000005", BepInEx-Issue
#1440: "Internal CLR error 0x80131506"; im Log "Class::Init signatures have been exhausted"); be.794
(18.12.2026) aktualisiert Il2CppInterop und Cpp2IL. Mit be.794 laufen Spiel 1.17 und Mod 0.15.1, auf dem
Steam Deck getestet (21.12.2026); unter Windows noch ungetestet. unter Linux/Steam Deck
die Startoption `WINEDLLOVERRIDES="winhttp=n,b" %command%` oder `winhttp=native,builtin` im Proton-Präfix
des Spiels (`steamapps/compatdata/1794680/pfx/user.reg`, setzt `build-linux.sh` nach Rückfrage).

---

## 6. Mod im Detail

| Datei | Aufgabe |
|---|---|
| `Plugin.cs` | Einstieg, alle Einstellungen (`Config.Bind`), `BridgeBehaviour.Update`: Tasten (F7/F8/F9), Ziehen mit der Maus, Klicks im Minimap-Menü, Takt für Lesen/Overlay/Minimap |
| `RunReader.cs` | liest Run, Charaktere, Ausrüstung, Level-up-Bildschirm per Reflection; `/debug`-Einträge; Helfer `GetMember`, `Items`, `FindGameType`, `FirstCharacter`, `WarnOnce` |
| `RunSnapshot.cs` | Datenmodell des Runs + JSON für `/state` |
| `StateServer.cs` | lokaler HTTP-Server (`/state`, `/events`, `/debug`), erlaubte Origins |
| `EvolutionAdvisor.cs` | Entwicklungen je Waffe, Level-up-Noten, Sprache (de/en/auto) |
| `UiOverlay.cs` | Overlay-Panel (Titelleiste klappt ein, ziehbar), Level-up-Noten oben |
| `GameSprites.cs`, `WeaponStats.cs`, `GameText.cs` | Bilder, Waffenwerte und Namen aus den Spieldaten |
| `MinimapReader.cs` | Punkte für die Minimap (Gegenstände, Truhen, Portale, Gegner, Bosse, Mitspieler), Gruppen, eigene Figur im Online-Koop |
| `MinimapOverlay.cs` | Zeichnet Minimap und F7-Menü |
| `StageMap.cs` | Kartenbild der Stage: lesen, Umrechnung aus der Pausenkarte lernen, speichern |
| `TapHold.cs` | unterscheidet Tippen und Halten auf einer Taste (F7-Menü ohne Maus) |
| `NullableAttributes.cs` | eigene `NullableAttribute`/`NullableContextAttribute`: ohne sie bricht der Build unter Windows mit CS0656 ab, weil eine Interop-DLL eine unvollständige Fassung mitbringt (PR #19). Nicht löschen |
| `UpdateCheck.cs` | nur mit `CheckForUpdates = true` (Standard aus, wegen der IP bei GitHub): fragt einmal pro Spielstart im Hintergrund die `<Version>` der Projektdatei auf `main` ab (raw.githubusercontent.com); ist sie neuer, zeigt das Overlay einen Hinweis. Lädt nichts herunter. Ohne diese Abfrage melden die Skripte einen älteren Ordner, und die App vergleicht die Version des verbundenen Mods (`plugin` in `/state`) mit `__MOD_VERSION__` aus ihrem Build (`src/components/ModUpdateNotice.tsx`) |
| `VSCheatsheetBridge.csproj` | Version (`<Version>0.17.0</Version>`), Build, Daten-Export, Release-ZIP |

**Als Nächstes** (`EvolutionAdvisor.NextSteps`, Einstellung `NextSteps`): bis zu drei Ziele im Overlay, solange der
Level-up-Bildschirm zu ist. Erst bereite Entwicklungen, dann die Kandidaten (`Candidates`) mit den besten
Level-up-Noten ab C. Eigene Regeln gibt es dafür nicht: Wer die Noten ändert, ändert auch diese Liste.

**Zweite und dritte Entwicklung** (`LaterNeeds`, `LaterSlots`, `PotentialOf`): Zutaten für spätere Entwicklungen
geben Punkte, ihre Slots bleiben frei (erst alle nächsten, dann zweite, dann dritte Entwicklungen, soweit sie
passen), und neue Waffen zählen mit dem, was nach ihrer ersten Entwicklung noch möglich ist. Slots, die Unions aus
vorhandenen Waffen frei machen, zählen dabei mit (`SlotsFreedByUnions`). Items gelten als dauerhaft belegt.

**Was Level-ups nicht anbieten** (`LevelUpPool.cs`, `AddUnlocks`): liest `UnlockedWeapons` und `SealedWeapons`
aus der Sicherungskopie des Spielstands (`AppData/LocalLow/poncle/Vampire Survivors/SaveBackups/<Steam-ID>/SaveData.bak.sav`,
JSON; nur lesend, höchstens alle 10 s, die neueste Datei). Nicht aus dem laufenden Spiel: Die Listen dort sind
Il2Cpp-Generics über `WeaponType` (Absturzgefahr), und `LevelUpFactory.DoesWeaponStoreContainWeaponType` sagt auch bei
gesperrten Waffen Ja (25.12.2026 im Spiel geprüft: Dunkler Riss "Available", im Spielstand nicht freigeschaltet).
Fehlt etwas, nennt das Overlay den Weg aus `unlocks.json`, hält keine Slots frei und schlägt es nicht vor.
`stage: true` in `unlocks.json` (Ringe, Metaglios): kommt nie beim Level-up, ist im Lauf aber zu holen, zählt also
weiter für die Noten. Ohne lesbaren Spielstand gilt alles als unbekannt. Als Koop-Gast zählt der eigene
Spielstand, nicht der des Hosts. Logzeile `[LevelUpPool] …` einmal je Run.

**Entwicklungsschritte in Worten** (`EvolutionAdvisor.Need`): je Waffe die nächste Entwicklung und bis zu zwei
danach, nur mit dem, was noch offen ist. `conditions` der Entwicklungen (Relikt, Level, Glimmer-Technik) kommen
über den Export mit, außer "Kein Gegenstand nötig".

**Level-up-Noten** (`EvolutionAdvisor.GradeOffers`): Punkte je Karte aus
- Entwicklung (3 bzw. 2) und Partner für eine Entwicklung (2 vorhanden, 1 geplant); nur Entwicklungen,
  für die die Slots noch reichen (eine Union braucht alle ihre Waffen gleichzeitig, Spellstrom drei;
  seit 0.15.0, `Fits`). Eine Stufe später (zählt nicht als "Entwicklung zuerst"): Zutat für die
  Entwicklung danach, bis zwei Schritte weiter, oder für eine entwickelte Waffe, die die nächste
  Entwicklung braucht (Valmanway für Million Cut, solange du nur das Knife hast; Whip und Hollow Heart
  für Bloody Tear, die Fuwalafuwaloo neben Vento Sacro braucht), 2 Punkte "später für …", Level dafür 1
  (`LaterNeeds`); ihre Items kommen in den Build-Plan,
- Charakter-Empfehlung (Kern/gut/optional -> 4/3/2 Punkte; nach den Entwicklungen das stärkste Kriterium,
  eine "gute" Empfehlung allein ist schon ein A); eine empfohlene entwickelte Waffe zählt für ihre
  Basiswaffen (Thousand Edge empfohlen -> Knife empfohlen),
- Bonus des Charakters (`character-profiles.json`, seit 0.15.0): Waffe skaliert mit Stats, die der Bonus
  erhöht, 1 je Stat, höchstens 2 (Might/Cooldown zählen nicht, die helfen jeder Waffe; "Bonus: Anzahl" bei
  Gennaro); Waffe skaliert mit einem Stat, in dem der Charakter einen Malus hat, −1 ("Schwäche:
  Geschwindigkeit" bei Boon Marrabbio); Waffe, die der Bonus nennt (geübt damit oder von der Fähigkeit
  ausgelöst), 3 ("Charakterfähigkeit", Zephyr und Messer). Item, das die Fähigkeit stärkt, 2 ("Fähigkeit:
  Abklingzeit" bei Space Dude, Erholung bei Overheal-Fähigkeiten); Item, das eine Schwäche ausgleicht, 1
  ("gleicht aus: Max. Gesundheit" bei Poe); Item, dessen Stats beim Charakter nichts bewirken, −2 ("wirkt nicht:
  Rüstung", wenn er keinen Schaden nehmen kann), außer eine Entwicklung oder der Build braucht es. Items für
  Fähigkeit und Schwäche und die genannten Waffen kommen auch in den Build-Plan,
- Build: Waffe profitiert von vorhandenen Items (1 je Item, 0,5 geplant, Might/Cooldown halb) bzw. Item
  verstärkt vorhandene Waffen (1 je Waffe, 0,5 je empfohlener Waffe), höchstens 3,
- Community-Tier (2 / 1,5 / 1),
- Slots (nur die erste zutreffende Regel): −2 neue Waffe bzw. neues Item blockiert nötige
  Entwicklungspartner (auch Partner-Waffen von Unions, z. B. Ebony Wings für Peachone; ist der Partner
  selbst eine entwickelte Waffe wie Bloody Tear, zählt ihre Basiswaffe, und hast du die, wird nichts
  freigehalten: `SlotWeapons`; nur für Entwicklungen, die noch passen), −1 neue Waffe
  ohne Platz für ihren Partner (Item, oder bei Waffen, die sich nur in Unions entwickeln, die anderen
  Waffen), −1 neue Waffe bzw. neues Item nimmt den letzten Slot ihrer Art, ohne
  das wert zu sein (keine Entwicklung, keine Kern-/gute Empfehlung, Waffe passt zu keinem Item, entwickelt
  sich auch später nicht und ist keine Waffe der Charakterfähigkeit bzw. Item nicht im Build-Plan), Upgrade +0,5 bei 2 freien Slots, +1 bei höchstens 1 (6 Slots,
  `noSlot`-Items zählen nicht).

A ab 3, B ab 2, C ab 1, sonst D. Bringt die Karte eine Entwicklung näher: mindestens A, A+ wenn sie
zusätzlich zum aktuellen Build oder zum Charakter passt; diese Karten stehen oben. Bei gleichen Punkten
steht eine empfohlene Karte vor einer nicht empfohlenen (Kern vor gut vor optional). Klare Wiki-Warnung
(`avoid` in `recommendations.json`): immer D, ganz unten.

**Minimap**
- Gegenstände, die im Lauf erscheinen, wie die Pausenkarte des Spiels: `MapManager.GetAllWorldItems()` (privat, per Reflection;
  der MapManager wird mit `Resources.FindObjectsOfTypeAll` gesucht, auch inaktiv), Truhen per
  `FindObjectsOfType(TreasureChest)`. Erfahrungs-Edelsteine (`GEM`) ausgelassen.
- Zusätzlich alle aktiven `Pickup`-Objekte der Szene (`FindObjectsOfType`, alle 3 s, ohne `GEM`):
  Stage-Gegenstände vom Start und Portale stehen nicht in `GetAllWorldItems`. Doppelte werden über
  den nativen Zeiger erkannt. Hat ein Pickup ein Kartensymbol (`HasMapTokenData`, `MapTokenFrameName`,
  `MapTokenTexture`), wird das gezeichnet. 15 s nach Laufbeginn einmal Log `[Minimap] pickups from the
  map's list … more in the scene …` und Mitglieder von Stage/MapManager/GameManager mit passenden Namen.
  Bei zu vielen Punkten fällt Kleinkram zuerst weg (max. 150).
- Gruppen: Münzen = alles, was Gold gibt (`COIN`, `COINBAG1/2/MAX`, `ALWAYS_COINBAG2`, `STATIC_GOLDPILE`,
  `GILDED`; nicht `TP_KARMA_COIN`, nicht `GOLDFINGER`; standardmäßig aus), Truhen (`CHEST`, `*TREASURE*`), Kleinkram (Liste des Spiels `MapManager._minorItemTypes`
  + eigene Liste in `MinimapReader.MinorKinds`), Rest = Relikte/Items.
- Gegner: `GameManager.Stage._spawnedEnemies` (bzw. `SpawnedEnemies`), Boss über `IsBoss`, Typ über
  `EnemyType`. Normale Gegner rote Punkte (nur in Reichweite, max. 250), Bosse mit eigenem Bild (max. 20).
- Bedienung: F8 schaltet der Reihe nach beide → nichts → nur Overlay → nur Karte; mit der Maus ziehen
  (Position wird gespeichert); F9 setzt Overlay und Karte zurück; **F7** öffnet das Menü unter der Karte:
  Gegner (alle/Bosse/aus), Truhen, Relikte/Items, Kleinkram, Münzen, Kartenbild, Größe −/+,
  Reichweite −/+, Position zurücksetzen, Schließen. Ohne Maus: F7 tippen = goldene Markierung zum nächsten
  Knopf, F7 eine halbe Sekunde halten = markierten Knopf auslösen (`TapHold`).
- Einstellungen `[Minimap]`: `Enabled`, `Visible`, `Size`, `X`, `Y`, `Range`, `Opacity`, `Enemies`,
  `Chests`, `Relics`, `Minor`, `Coins`, `Friends`, `IconSize`, `StageMap`, `MenuKey`, `IntervalMs`.
- **Kartenbild** (`StageMap.cs`): Hat die Stage ein Kartenbild in der Pausenkarte
  (`MapManager._detailedMapSprite`), zeigt die Minimap den Ausschnitt um den Spieler dahinter. Die
  Umrechnung Welt -> Bild rechnet das Spiel intern (Formel unbekannt), deshalb lernt der Mod sie:
  Bei sichtbarer Pausenkarte (MapManager aktiv, nicht ausgeblendet; im Online-Koop läuft das Spiel
  dabei weiter, deshalb zählt eine Messung nur, solange der Spieler stillsteht und die Markierung
  zwei Lesungen lang gleich bleibt) wird die Position der Spieler-Markierung
  `MapManager._Player` auf dem Bild (`Image` mit diesem Sprite, per `InverseTransformPoint` in 0..1
  umgerechnet) mit der Weltposition gepaart. Fit je Achse per kleinsten Quadraten
  (`u = Ax*x + Bx`, `v = Ay*y + By`), mind. eine halbe Bildschirmbreite Abstand je Achse,
  Ausreißer werden verworfen. Gespeichert je Bild in `BepInEx/config/de.cheatsheet.vs.bridge.stagemaps.json`.
  Gezeichnet als `RawImage` mit `uvRect` (nur der Teil, der auf dem Bild liegt). Einstellung `StageMap`,
  Schalter "Kartenbild" im F7-Menü. Im Spiel bestätigt ("klappt so"). Ändert ein Spiel-Update etwas,
  zeigen die `[StageMap]`-Logzeilen, wo es hängt.
- Koop: Die anderen Spieler (aus `RunReader.AllCharacters()`, ohne die eigene Figur, ohne tote) erscheinen
  mit ihrem Charakterbild in Bossgröße, außerhalb der Reichweite am Rand (`Friends`). Das grüne Quadrat
  dahinter gibt es seit 0.15.1 nicht mehr (störte; nur ohne lesbares Bild ist der Platzhalter grün).
  Eine Figur auf der eigenen Position (unter 0,5 Welteinheiten) zählt nicht: Im Einzelspiel hatte das
  Spiel eine zweite Figur genau dort, die Minimap zeigte ein grünes Quadrat um die eigene Figur (0.14.1).
  Woher sie kommt, ist unklar; die Logzeile `[Minimap] player N of M (Typ, 'Name') is on your own position`
  nennt sie einmal je Run. Begleiter (z. B. Gegner, die Siugnas zu Verbündeten macht) stehen auch in der
  Spielerliste des Spiels; seit 0.15.1 zählt nur, wer Waffen oder Items hat (`RunReader.FindCharacters`,
  dieselbe Regel wie fürs Overlay). Die Logzeile `[Players] Typ 'Name' has no weapons or items` nennt
  jeden ausgelassenen Typ einmal. Haben Begleiter doch Waffen, zählen sie als P2, P3 … (im Overlay nur mit `ShowTeammates`).
- Eigene Figur (`RunReader.OwnCharacter`, für Minimap und Overlay): im Online-Koop
  (`GameManager.IsOnlineMultiplayer`) die, die der Kamera am nächsten ist, sonst Spieler 1. Sie wechselt erst,
  wenn eine andere mehr als 1 Welteinheit näher ist, damit ein durchlaufender Mitspieler sie nicht übernimmt.
  Logzeile `[Players] online co-op: you are player N`. Im Spiel ungetestet.
- Joker (Ante Chamber) sind laut Wiki Gegner (z. B. Spectral Joker, ID `LEM_SPECTRAL`); ob sie als Boss
  zählen, ist unbekannt.

---

## 7. Aktueller Stand

- Alles ist auf `main`, es gibt keine offenen Branches oder PRs (zuletzt PR #26). App 0.5.0, live:
  Die Charakterseite (auch die statische) zeigt "Was zum Bonus passt" aus `character-profiles.json`.
  "Als Nächstes" im Run zeigt eine entwickelte Waffe (Union-Partner oder Empfehlung, z. B. Holy Wand
  bei Blackmore) weiter als Ziel mit "Entsteht aus Zauberstab + Leerer Foliant", direkt danach ihre
  Teile (`ingredientsFor` in `src/logic/evolution.ts`). "+" (auch in der Auswahl) trägt sie wie die
  Entwicklung im Slot der Basiswaffe ein (`takeWeapon` in `src/logic/run.ts`). Danach Teile der
  übernächsten Entwicklung ("Später für Million Cut"). Empfehlungstexte, die nur den Grund wiederholen
  ("Partner for the union …", "Needed for …"), blendet die Liste aus (`withoutRepeats` in
  `src/logic/suggestions.ts`). Die Entwicklungskarte schreibt "Heiliger Zauberstab fehlt (aus …)".
- Spieldaten am 6. Dezember 2026 erneut mit dem Wiki abgeglichen (`tools/wiki-import/run.sh`): keine
  Änderungen. Der Import braucht `vampire.survivors.wiki`, `docs.google.com` und
  `doc-0c-58-sheets.googleusercontent.com` (deutsche Namensliste von poncle).
- Build-Skripte auf BepInEx **be.794** umgestellt (PR #25, Mod-Version bleibt 0.15.1): be.788 lässt das Spiel
  seit 1.17 beim Start abstürzen (siehe Abschnitt 5, "Vorausgesetzt"). Erkennen ein altes BepInEx und ersetzen
  es nach Rückfrage. be.794 mit Mod 0.15.1 auf dem Steam Deck im Spiel getestet, Windows noch offen.
- Mod **0.17.0**: Liste "Als Nächstes" im Overlay für jeden Charakter; Noten rechnen die zweite und dritte
  Entwicklung samt Slots mit; das Overlay sagt, wie man noch gesperrte Waffen bekommt, und nennt jeden Entwicklungsschritt in Worten; Entwicklungen, die man schon hat, zählen
  in den Noten nicht mehr für ihre Basiswaffe (Axt neben Todesspirale). Empfehlungen für Mask of the Red Death,
  Profile für 20 Charaktere, deren Bonustext nur ein Spruch ist (Werte aus "Passive bonuses" im Wiki,
  23. Dezember 2026; jetzt 129 mit Inhalt). Von JonasArtmeier, im Spiel ungetestet.
  Noch offen: 18 Charaktere ohne Empfehlungen (Exdash, Random, Boon Marrabbio, Minnah Mannarah, missingN▯,
  Torino, Space Dette, Megalo Menya, Megalo Impostor Rina, Carmilla, Fleaman, Astarte, Malphas,
  Lolo Hiss Meow and Purr, Kina, Imakoo, Nameless Saint, Baron Husker); Waffen, die es nur über Arcana I - Gemini gibt,
  fehlen in den Daten.
- Inhalte aus Spielversion **1.17** (15.12.2026) aus den Wiki-Seiten vom 25. Dezember 2026 ergänzt: Garneton, Mart-Hello,
  Vergamena und ihre Entwicklungen, fünf Amimic-Geschenke, Cannone Ladonna, Amberborne, Real Trio, Baron Husker.
  Texte auch in `tools/wiki-import/texts/`. Die Arcana-Änderungen von 1.17 sind nicht geprüft.
- Mod **0.16.0**: Overlay und Level-up-Noten im Koop nur noch für die eigene Figur; `ShowTeammates = true`
  zeigt wieder alle. Items der Mitspieler zählen weiter für die eigenen Entwicklungen (`ShareCoopPassives`).
  PR #26, im Spiel ungetestet.
- Mod 0.15.1: Minimap ohne grünes Quadrat (auch Mitspieler nicht mehr), Begleiter (z. B. von
  Siugnas) zählen nicht mehr als Mitspieler und fehlen auf der Karte (PR #23, im Spiel ungetestet). 0.15.0: Level-up-Noten berücksichtigen den Bonus jedes Charakters (Charakterprofile für alle 225
  Charaktere, 109 mit Inhalt), Unions aus drei oder vier Waffen nur, wenn die Slots reichen, und Zutaten
  für die Entwicklung danach ("später für Million Cut"). Overlay-Zeilen ohne Inhalte nicht installierter
  DLCs (vorher zeigte Thousand Edge ohne Ode to Castlevania "fehlt: Valmanway", und die Noten hielten
  dafür einen Waffen-Slot frei). PR #22, im Spiel ungetestet. 0.14.1: kein grünes Quadrat mehr um die
  eigene Figur auf der Minimap (PR #21). 0.14.0: Level-up-Noten berücksichtigen freie Slots stärker (PR #20 von JonasArtmeier: Waffen-Slots
  für Union-Partner freihalten, entwickelte Partner zählen als ihre Basiswaffe, letzter Slot nur für Lohnendes, Upgrade-Bonus gestaffelt; im Spiel noch
  ungetestet). 0.13.1: Windows-Build repariert (PR #19 von JonasArtmeier: CS0656, Überwachter Ordnerzugriff;
  von ihm auf Windows 11 getestet). 0.13.0: Level-up-Noten gewichten Empfehlungen stärker; Minimap (Gegner und Bosse, Ziehen, F8-Reihenfolge, F7-Menü, Kartenbild der Stage,
  Stage-Gegenstände und Portale aus der Szene, Münzen standardmäßig aus, Mitspieler im Koop, Symbolgröße
  `IconSize`, F7-Menü mit einer Taste bedienbar); Update-Hinweis in den Skripten, in der App und optional im
  Overlay; Build-Skripte für Windows und Linux, die auch BepInEx einrichten; Test-Harness in
  `mod/harness/`, läuft auf GitHub bei jeder Mod-Änderung (`mod.yml`, zuletzt grün).
- Rückmeldungen aus dem Spiel: Mod "funktioniert soweit gut", Kartenbild "klappt so".
- Noch kein Release auf GitHub: Installieren geht mit den Skripten (oder `dotnet build`).
- Anleitung: `mod/README.md` beginnt mit der Installation (Windows, Linux/Steam Deck, welches ZIP wohin,
  Update, Entfernen).

**Auffindbarkeit (Suchmaschinen):** statische Mod-Seiten `public/mod/index.html` (Englisch) und
`public/mod/de/index.html` (Deutsch) mit Beschreibung, `hreflang`, Open Graph und JSON-LD
(`SoftwareApplication`); `index.html` der App mit Beschreibung, JSON-LD (`WebApplication`) und einem
lesbaren Grundtext in `#root`, den React beim Start ersetzt. `scripts/build-static-pages.mjs` schreibt
bei `npm run build` die Entwicklungstabelle aus den Spieldaten als statische Seiten (`dist/evolutions/`,
`dist/evolutions/de/`, alle 168 Rezepte je Pack), je Charakter eine Seite (`dist/characters/<id>/`,
`dist/characters/de/<id>/`, 229 je Sprache, plus Übersicht) und die Sitemap (`dist/sitemap.xml`,
465 Adressen, mit `lastmod`). Der Service Worker beantwortet `/mod/`, `/evolutions/`, `/characters/` und
die Sitemap nicht mit der App (`navigateFallbackDenylist` in `vite.config.ts`).
Eine `robots.txt` wirkt nur im Wurzelverzeichnis der Domain (`brombeerstrauss.github.io/`), nicht im
Projektpfad, deshalb gibt es keine.

## 8. Offene Punkte

1. **Im Spiel noch nicht ausdrücklich bestätigt** (Steam Deck): Ziehen der Karte, Gegner/Bosse,
   F8-Reihenfolge, F7-Menü per Touch/Trackpad, Stage-Gegenstände und Portale aus der Szene, Münzen-Gruppe,
   Mitspieler und Online-Koop (folgt die Minimap der eigenen Figur?), Größe der Symbole, die optionale
   Update-Zeile im Overlay (und ob die Abfrage bei GitHub unter Proton durchkommt), F7-Menü per Tippen/Halten
   auf einer Steam-Deck-Rücktaste, die stärkere Gewichtung empfohlener Karten in den Level-up-Noten (0.13.0:
   wirken die Noten im Spiel sinnvoll, oder ziehen Empfehlungen jetzt zu stark?), die Slot-Regeln aus 0.14.0
   (offen: eine Kern-Empfehlung, die den letzten Waffen-Slot eines Union-Partners nimmt, bleibt mit +4 und −2
   bei A, z. B. King Bible statt Ebony Wings; soll das Blockieren schwerer wiegen?), die Charakterprofile
   aus 0.15.0 (wirken die Noten bei Charakteren mit Bonus sinnvoll, z. B. Gennaro, Dommario, Zephyr,
   Space Dude, Poe? Die Profile sind von Hand aus den Bonustexten gelesen; ein falsches Profil zeigt sich
   als unpassender Grund wie "Bonus: …" oder "wirkt nicht: …" unter der Note), "später für …" aus 0.15.0
   (wiegt eine Zutat für die übernächste Entwicklung mit 2 Punkten richtig?). Wenn Ziehen oder
   Klicks nicht gehen: prüfen, ob sich das Overlay ziehen lässt; wenn nicht, kommen Maus-Eingaben unter
   Proton nicht an.
2. **BepInEx be.794 mit dem Spiel 1.17 unter Windows testen** (auf dem Steam Deck läuft es): startet das
   Spiel, und laufen Overlay, Minimap und Level-up-Noten? Das Spiel-Update kann außerdem Feldnamen geändert
   haben (`/debug`); und erkennt `build-windows.cmd` das alte be.788 und ersetzt es?
   Falls be.794 nicht reicht: BepInEx-Issue #1440 und neuere Builds auf builds.bepinex.dev beobachten.
3. **Build-Skripte auf echten Systemen testen**: `build-windows.cmd` baut und installiert auf Windows 11 (laut
   PR #19, auch mit Überwachtem Ordnerzugriff); offen sind dort BepInEx-Installation und erster Start bei einem
   frischen Spiel, `build-linux.sh` mit frischem Spiel (BepInEx-Installation,
   `winhttp` im Proton-Präfix statt Startoption, erster Start).
4. **Zweite Figur auf der eigenen Position**: Logzeile `[Minimap] player N of M … is on your own position`
   auswerten (welcher Typ, welches Objekt, welcher Charakter/welche Stage). Zeigt das Overlay dabei im
   Einzelspiel "P1"/"P2", liest auch `RunReader` die Figur doppelt.
5. **Joker**: aus dem Log die Zeilen `[Minimap] … enemies …` und `[Minimap] boss on the stage …` in der
   Ante Chamber auswerten; danach ggf. bestimmte Gegnertypen mit Bild statt als Punkt zeigen.
6. **Leistung** auf dem Deck mit vielen Gegnern prüfen (alle 200 ms per Reflection). Notfalls
   `IntervalMs` erhöhen oder Gegner-Getter weiter optimieren.
7. **Kleinkram-Liste** mit der Log-Zeile `[Minimap] small pickups per the game: …` abgleichen.
8. **Auffindbarkeit, nur mit deinen Konten möglich:**
   - GitHub "About": Topics setzen (`vampire-survivors`, `vampire-survivors-mod`, `bepinex`, `bepinex-plugin`,
     `il2cpp`, `unity`, `steam-deck`, `linux`, `game-mod`, `overlay`, `minimap`, `cheatsheet`,
     `evolution-chart`, `pwa`), in der Beschreibung "Windows and Steam Deck" -> "Windows, Linux, Steam Deck".
   - Google Search Console (Property "URL-Präfix" `https://brombeerstrauss.github.io/vampire-survivors-cheatsheet/`,
     Bestätigung per HTML-Tag: der `content`-Wert kommt als `<meta name="google-site-verification">` in
     `index.html`), dann `sitemap.xml` einreichen; Bing Webmaster Tools per Import aus der Search Console.
   - Release `mod-v0.17.0` mit ZIP (Ablauf: `mod/README.md` "Making a release"), Seite auf Nexus Mods,
     Beitrag auf r/VampireSurvivors.
9. Möglich, aber nicht begonnen: weitere statische Seiten (z. B. je Waffe), Spieldaten regelmäßig mit dem
   Wiki abgleichen (`tools/wiki-import/run.sh`, danach `git diff`).

## 9. Unsicherheiten

- Ob Mammouth AI Repositories direkt lesen oder Code ausführen kann, weiß ich nicht. Diese Anleitung geht
  davon aus, dass du Dateien hochlädst und Befehle selbst ausführst.
- Warum CS0656 nur beim Windows-Build auftrat und der Linux-Build ohne `NullableAttributes.cs` durchlief,
  ist ungeklärt (vielleicht eine andere .NET-SDK-Version).
- Auf dem Steam Deck laufen Overlay, Minimap und Kartenbild; Eingaben über `user32.dll` (Ziehen, Klicks)
  und die Build-Skripte sind kaum bestätigt, andere Linux-Systeme nicht ausprobiert.
- Die Charakterprofile stammen aus den Bonustexten des Wikis, nicht aus Spielwerten. Bei manchen
  Fähigkeiten (vor allem Ode to Castlevania) ist unklar, welche Stats sie wirklich verstärken; dort steht
  im Zweifel nichts.
- Mod und App rechnen mit 6 Waffen- und 6 Item-Slots. Perkeo (bis 100 Items) und Congregation (mehr
  Item-Slots mit Wiederbelebungen) haben mehr; ihre Slot-Warnungen und -Abzüge stimmen dann nicht. Ob
  das Spiel die echte Slot-Zahl irgendwo bereitstellt, weiß ich nicht.
- Feldnamen des Spiels stammen aus dekompiliertem Code anderer Mods (VSEvolutionHelperEx, jev_vampire_survivors,
  vampiresurvivors-modding) und können sich mit Spiel-Updates ändern; `/debug` zeigt die echten Namen.

## 10. Welche Dateien du der KI je Aufgabe gibst

| Aufgabe | Dateien |
|---|---|
| Immer | `HANDOVER.md` |
| Minimap | `mod/VSCheatsheetBridge/MinimapReader.cs`, `MinimapOverlay.cs`, `StageMap.cs`, `Plugin.cs`, `RunReader.cs`, `mod/harness/FakeGame.cs`, `MinimapTest.cs`, `StageMapTest.cs`, passende Log-Zeilen |
| Level-up-Noten / Overlay | `EvolutionAdvisor.cs`, `UiOverlay.cs`, `RunSnapshot.cs`, `scripts/export-mod-data.mjs`, `mod/harness/GradingTest.cs`, `src/data/character-profiles.json` |
| Charakterprofile | `src/data/character-profiles.json`, `src/data/schema/character-profiles.schema.json`, `src/data/profiles.ts`, `src/views/CharactersView.tsx`, die `characters.json` des Packs (Bonustexte) |
| App-Ansicht | die View aus `src/views/`, `src/components/ui.tsx`, `src/i18n/strings.ts`, ggf. `src/data/types.ts` |
| Spieldaten | die JSON-Datei, das Schema aus `src/data/schema/`, `src/data/types.ts`, Wiki-Quelle |
| Fehler im Spiel | `BepInEx/LogOutput.log` (Zeilen des Plugins), Ausgabe von `/debug`, betroffene `.cs`-Datei |
| Installation / Build-Skripte | `mod/build-windows.ps1` bzw. `mod/build-linux.sh`, der Text aus dem Fenster bzw. der Konsole |
| Update-Hinweis | `mod/VSCheatsheetBridge/UpdateCheck.cs`, `UiOverlay.cs`, `src/components/ModUpdateNotice.tsx`, `src/logic/modBridge.ts`, `vite.config.ts` |
| Suchmaschinen / statische Seiten | `scripts/build-static-pages.mjs` (Entwicklungstabelle, Charakterseiten, Sitemap), `public/mod/index.html`, `public/mod/de/index.html`, `index.html`, `vite.config.ts` |
| Mod-Prüfung auf GitHub | `.github/workflows/mod.yml`, `mod/harness/check.sh`, `mod/harness/expected/`, die Ausgabe des fehlgeschlagenen Laufs |
