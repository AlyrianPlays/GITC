# GITC data formats

All game content is JSON under `GITC/GITC.Core/Content/Data/`. Edit the files there and rebuild (the csproj copies
them to the output folder). Loading goes through `DataLoader.Load<T>("relative/path.json")`.

General rules (see `DataLoader.options`):
- Property names are **camelCase** and case-insensitive.
- `//` comments and trailing commas are allowed.
- Enums are written as strings (`"lower_snake_case"`).
- Every field is optional; a missing field keeps the default shown below.
- Module names used in several files: `tim`, `fav`, `lvm`, `vm`, `him`.

The C# classes in `GITC.Core/Data/` are the source of truth for field meaning (each field has a comment).

---

## Checking your changes
At every start the game reads all of these files and lists what is wrong on the main menu, in red: files that don't parse (with the line),
misspelled properties, and names that lead nowhere (missions, scenes, modules, events, levels, pictures, colours outside the palette...).
The full list is also in `content_report.txt` next to the save file, together with notes such as missing translations. The game still runs:
a broken file is left out and everything else works. To see the report in a terminal, set `GITC_LOG=1`.

## `companies.json` — `List<Company>`
| Field | Type | Notes |
|---|---|---|
| `id` | string | Lookup key, equals the `Companies` enum member |
| `name` | string | Display name |
| `isPrior` | bool | Previous iteration of a company |
| `ceo`, `godName` | string | `godName` is hidden from the player until lore reveals it |
| `color` | string | `"#RRGGBB"`; must be an entry of the NES palette (`docs/THEMING.md`), off-palette colours are logged |
| `logoOpacity` | float | Opacity of the logo behind the TIM, default 0.2 |
| `logoKey` | string | ContentRegistry texture key |
| `musicKey` | string | ContentRegistry song key for the company's missions; empty (or no such song yet) = `music_mission`. `<musicKey>_intense` takes over in the last 30 seconds if it exists (`docs/ASSETS.md`) |
| `missionFile` | string | Path under `Data/`, e.g. `companies/swiftail.json`. Without one the company shows "no open contracts" |
| `firstMissionUnlocked` | bool | The first mission in the file is open from the start (default true) |
| `unlockFlag` | string | Save flag needed before the overworld shows the company; empty = always shown. The two previous companies and Whiteout have one |
| `moduleWeights` | object | Module name → how hard the company leans on it (default 1.0). Random events for that module come that many times as often; for `fav`, guards notice the agent that many times as fast. Scripted events are never changed |

## `companies/<id>.json` — `CompanyMissions`
`{ "companyId": "swiftail", "missions": [ MissionDef, ... ] }`

### `MissionDef`
| Field | Default | Notes |
|---|---|---|
| `id` | | Unique across all companies |
| `companyId`, `name`, `description` | | `name` and `description` can have one text per language (`docs/LOCALIZATION.md`) |
| `durationSeconds` | 120 | Time limit |
| `startingOps` | 100 | Operator Points at start |
| `unlockedByDefault` | false | Open from the start. The first mission of a company is open anyway unless the company sets `firstMissionUnlocked` to false |
| `unlocks` | `[]` | Mission ids unlocked on a win |
| `activeModules` | `[]` | Module names switched on; empty = all. The TIM is always on. Modules left out show MODULE OFFLINE |
| `modules` | `[]` | `ModuleConfig` list (below) |
| `events` | `[]` | Scripted beats, `MissionEvent` list (below) |
| `seed` | 0 | Seed for the random events; 0 = different every time |
| `penalties` | `{}` | OP penalty overrides by name (see the penalty table at the end) |
| `introSceneId` | | Scene played before the mission, until it has been won once |
| `winSceneId` | | Scene played after a win |

`companies/debug.json` holds test missions (one per module, plus everything at once). The hidden console command `mission <id>` starts
those or any other mission; ids starting with `debug` are never written to the save.

### `MissionEvent`
`{ "atSecond": 20, "type": "command_required", "args": { "command": "ping relay", "seconds": 10 } }`. Fired by `MissionDirector` when the
mission clock has run for `atSecond` seconds. Argument values can be text, numbers or true/false. An unknown type is logged and skipped.

| `type` | `args` | Effect |
|---|---|---|
| `command_required` | `command`, `seconds` (10) | The TIM asks for the command |
| `maze_required` | `seconds` (0 = the maze config's time) | The LVM starts a maze |
| `him_started` | `steps` (0 = the HIM config's length) | The HIM takes over |
| `vital_nudge` | `vital`, `amount` (units, e.g. `25` bpm or `-1.5` degrees) | One-off change to a vital |
| `vital_drift` | `vital`, `amount` (units per second) | Sets how fast a vital changes by itself (until the agent is revived) |
| `tim_message` | `text` (can have one per language) | Prints a line in the console |
| `op_gain`, `op_penalty` | `amount`, `tag` | Changes the Operator Points |

`vital` is `heart_rate`, `sanity` or `temperature`.

### `ModuleConfig`
`module`, `enabled` (true), `difficulty` (1), and one of: `maze` (`MazeConfig`), `favLevelFile`, `vitals` (`VitalsConfig`), `him` (`HimConfig`).

Any module can also have `random` (`RandomTrigger`), for "every 45 to 90 seconds" style pressure:
`{ "module": "tim", "random": { "minIntervalSeconds": 20, "maxIntervalSeconds": 40, "seconds": 10, "commands": [ "ping relay", "sync clock" ] } }`

| Field | Default | Notes |
|---|---|---|
| `minIntervalSeconds`, `maxIntervalSeconds` | 0 | Random wait between events; a minimum of 0 switches the trigger off, a maximum of 0 (or none) means the same as the minimum. The wait only counts while the module is free |
| `firstAfterSeconds` | 0 | Wait before the first event; 0 = a normal interval |
| `seconds` | 0 | Time to answer (commands, mazes); 0 = the module's default |
| `commands` | `[]` | `tim`: one of these is asked for each time |
| `events` | `[]` | Any module: one of these `MissionEvent`s fires each time. `vm` and `fav` need this; `tim`, `lvm` and `him` have a natural event |

Nothing random fires in the last 5 seconds of a mission. The HIM's `minIntervalSeconds`/`maxIntervalSeconds` in `HimConfig` are a short form of the same thing.

- `MazeConfig`: `width`, `height` (0 = from difficulty), `seed` (0 = random), `revealRadius` (0 = all), `regenerateOnFail`, `wrongTurnPenalty` (10), `timeLimitSeconds` (60, used when a `maze_required` event gives no time), `timeoutPenalty` (10). The LVM only shows a maze after a `maze_required` event (amount = seconds, 0 = use `timeLimitSeconds`); a company or mission makes mazes tighter by sending shorter times and more requests.
- `VitalsConfig`: `heartRate`, `sanity`, `temperature`, each a `VitalRange`: `start`, `safeMin`, `safeMax`, `driftPerSecond`, `deathSeconds` (10).
- `HimConfig`: `sequenceLength` (4), `stepMilliseconds` (600), `inputTimeoutSeconds` (10, only runs while the player answers), `allowReplay` (false), `failPenalty` (10), `seed` (0 = random), `minIntervalSeconds`, `maxIntervalSeconds`.

## `fav/<id>.json` — `FavLevelDef`
One side-scrolling segment for the Field Agent Visualizer. Coordinates are tiles (column x, row y, row 0 at the top); the level is bottom-aligned in the quadrant (480 px tall, so 20 rows of 24 px fill it).
Used when a mission's `fav` `ModuleConfig` names it in `favLevelFile`; otherwise `fav/test_level.json`. A missing file falls back to a flat strip.

| Field | Default | Meaning |
|---|---|---|
| `id` | | Segment name |
| `tileSize` | `16` | Pixels per tile (the test level uses 24) |
| `tiles` | `[]` | Row strings: `.` empty, `#` solid, `^` spikes (deadly in the lower 45% of the tile). A missing floor is a pit (falling out kills) |
| `spawnX`, `spawnY` | | Spawn tile; `spawnY` is the row the agent stands in (its feet are on the row below) |
| `goalX` | | Reaching the middle of this column clears the segment |
| `goalBonus` | `5` | OPs gained at the goal (`op_gain`, tag `fav_goal`) |
| `deathPenalty` | `10` | OPs lost when the agent dies here (`op_penalty`, tag `fav_death`). Deaths caused by the Vital Monitor don't use it; that penalty is the mission's (T-9.3) |
| `nextLevelFile` | | Segment loaded after the goal; empty replays this one |
| `enemies` | `[]` | `FavEnemyDef` list (below) |
| `barriers` | `[]` | `FavBarrierDef` list (below) |

- `FavEnemyDef`: `id`, `x`, `y` (start tile, row it stands in), `patrolFromX`, `patrolToX` (equal = stationary guard), `speed` (2 tiles/s), `sightRange` (6 tiles), `detectSeconds` (0.6, time in view before it spots the agent), `lethal` (true: spotting kills; false: costs `damage` OPs, knocks the agent back, 2 s grace), `damage` (10), `facing` (1 = right, -1 = left), `spriteId` (animation set under `Data/animations/`, default `guard`). Hidden agents are never seen; walls block sight.
- `FavBarrierDef`: `id`, `x`, `y` (top row), `height` (1), `command`, `seconds` (10). Solid until the TIM answers: touching it raises `command_required` (tag = `command`, amount = `seconds`); `command_satisfied` opens it for the rest of the segment, `command_failed` leaves it shut and it can be asked again after 1.5 s.

## `commands.json` — `List<CommandDef>`
`name`, `aliases`, `description`, `hidden`, `scope` (`anywhere`/`mission`/`overworld`), `cooldownSeconds` (0 = none), `requires` (save flags or secrets), `isDebug`.
- A command whose `requires` are not all met answers "Command not found", so the player can't tell it exists.
- A `hidden` command is left out of `help` until its first use, which prints `NEW COMMAND LOGGED` and records the secret `command_<name>`. Other commands, files and scenes can require that secret.

Behaviour is attached in code by name (T-5.3).

## `filesystem.json` — `VirtualDir` (the TIM's virtual filesystem)
Root directory has an empty `name`. A directory: `name`, `dirs` (list of directories), `files` (list of files), `hidden`, `unlockFlag`.
A file: `name`, `text` (list of lines), `hidden`, `unlockFlag`, `setsFlag`, `discoversSecret`.
- Hidden entries (`hidden: true`) do not show in `listdir` and cannot be read/entered until `unlockFlag` is a save flag or discovered secret.
- Reading a file sets its `setsFlag` (a save flag) and records its `discoversSecret`, which can unlock other hidden entries.
- Commands: `listdir [path]` (`ls`, `dir`), `changedir [path]` (`cd`; `..`, `.`, `/` supported), `read <file>` (`cat`). Names are case-insensitive.

## `scenes/<id>.json` — `SceneDef`
`id`, `title`, `nextSceneId` (plays straight after this one), `lines`: list of `{ speaker, text, delayMilliseconds, portraitKey, setFlag }`.
Started by a mission's `introSceneId`/`winSceneId`, which name the file without `.json`. Lines are typed out as a transcript: Enter finishes
or advances a line, Esc skips the scene. `portraitKey` is a ContentRegistry texture key drawn at 256x256. `setFlag` is saved when the line
appears, also when the player skips. A missing scene file is logged and skipped.

## Flags, secrets and story paths
`setFlag`/`setsFlag` set a save flag and `discoversSecret` records a secret; `requires` and `unlockFlag` accept either.
Flags named `path_genesis`, `path_lamentation` and `path_revelation` are special: they complete that story path.
`path_revelation` is refused until the other two are completed.

## Save file — `SaveData` (T-2.4)
Written to `Content/Saves/save.json` by `SaveManager`. Not hand-edited; see `SaveData.cs`.

## OP penalty table
`Mission.HandleEvent` applies every Operator Point change. To change a cost for one mission, put the name in its `penalties`
(e.g. `"penalties": { "wrong_turn": 5 }`); that wins over the value in the middle column.

| Name | Default | Charged when |
|---|---|---|
| `command_failed` | 10 | A console request ran out of time, whichever module asked |
| `wrong_turn` | 10 (`MazeConfig.wrongTurnPenalty`) | Wrong turn in a maze |
| `maze_timeout` | 10 (`MazeConfig.timeoutPenalty`) | A maze was not finished in time |
| `him_failed` | 10 (`HimConfig.failPenalty`) | Wrong button, or no answer in time, on the HIM |
| `fav_spotted` | 10 (`FavEnemyDef.damage`) | A non-lethal enemy spotted the agent |
| `fav_death` | 10 (`FavLevelDef.deathPenalty`) | The agent died in the field (spotted, spikes, pit) |
| `vm_death` | 10 | The agent died because a vital stayed out of range |

**Double penalty:** a death caused by the vitals fails the Vital Monitor *and* ends the field session, so it costs `vm_death` plus
`fav_death` (20 by default). With no FAV in the mission only `vm_death` is charged. The console request that came with the critical
vital is separate: missing it costs `command_failed` as well.
