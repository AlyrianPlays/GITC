# Guy In The Chair (GITC)

A work-in-progress MonoGame game set in an alternate 1983, where gods have turned from prayer to money and every
company's CEO is an elder god. You are a freelance contract operator for **Whiteout**, running missions for the
companies from a single console: a Hardware Interface Module split into five modules you have to juggle at once.

> **Status: early prototype (proof of concept).** All five modules work, and one company (Swiftail) has three missions from
> start to finish: menu, overworld, tutorial, missions with scripted and random pressure, results, saves. The game is in
> English, Spanish and French. Still to come: balancing by playing, sounds and music, character art, the other seven
> companies and the story.

## The idea

Every mission has a time limit and a pool of **Operator Points (OPs)**. Survive to the end of the clock with OPs left
and you win; hit zero OPs and you lose. Several modules run at the same time, and mistakes in any of them cost points:

| Module | What it does | State |
|---|---|---|
| **TIM**: Text Input Module (upper left) | A terminal with known and hidden commands. Other modules demand commands from it, on a timer. | Working |
| **FAV**: Field Agent Visualizer (lower left) | Guide a field agent through a 2D side-scroller: avoid guards, hide, jump hazards, get the TIM to open barriers. | Working (3 levels, placeholder art) |
| **LVM**: Lidar Validation Module (upper right) | When a validation is requested, walk a maze one square at a time against a countdown. | Working |
| **VM**: Vital Monitor (lower right) | Heart rate, sanity and temperature of your agent. Out of range too long and the agent dies. | Working |
| **HIM**: Hardware Interface Module (far right) | Now and then it locks every other module until you repeat the sequence shown on its dial. Everything else keeps running. | Working |
| **PM**: Progress Meters (far right) | Time remaining and Operator Points. | Working |

The HUD borders, the in-game mouse cursor and the faint logo behind the console take the colours of the company you
are working for (NES palette; see [`docs/THEMING.md`](docs/THEMING.md)). The whole picture goes through a CRT effect
that can be turned down or off in the settings.

## Running it

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download). Desktop (DesktopGL) only for now.

```
dotnet run --project GITC/GITC.DesktopGL
```

The game opens fullscreen in the main menu. **New game** leads to the overworld, a console where you pick your work:

```
select swiftail
start 1
```

Winning a contract opens the next one and is saved at once. Language, resolution, volumes and the CRT effect are under
**Settings**. The save is `Saves/save.json` in the content folder; starting a new game keeps the old one
as `save.json.prev`.

Android and iOS projects exist from the MonoGame template but are not a target yet.

### Controls (current build)

Only the focused module (white border, `[FOCUS]` in its header) gets keyboard input. The others keep running.

| Input | Action |
|---|---|
| Click a module, or **F1 / F2 / F3 / F4** | Focus the TIM / FAV / LVM / VM |
| Typing + **Enter** (TIM) | Run a command. **Up/Down** recall earlier commands, **PageUp/PageDown** or the mouse wheel scroll back |
| **A / D** (FAV) | Move the field agent left / right |
| **Space** (FAV) | Jump (about 3 tiles up and 5 across) |
| **S** (FAV) | Hide / stop hiding. Only on the ground, and a hidden agent can't move |
| **W / A / S / D** (LVM) | Move one square per press through the maze |
| **1 2 3 4**, the arrow keys, or clicks (HIM) | The dial's four buttons, while it has locked the rest |
| **Esc** | Pause menu (resume, settings, abandon the contract, main menu, quit). In a scene: skip it |
| **Enter** | Choose in menus, next line in a scene, continue from the result screen |

Switching to another window pauses a running mission.

A request from another module (a vital going critical, a barrier, a maze) moves the focus to the module that has to
answer it.

### Console commands

`help` lists what is available, `help <command>` explains one, and `help fav` (or `tim`, `lvm`, `vm`, `him`, `pm`) explains
a module and its keys. Currently:

- `echo`, `help`, `clear`
- `listdir` (`ls`, `dir`), `changedir` (`cd`), `read` (`cat`): a small virtual filesystem with hidden files that
  unlock as you read others. There are hidden commands, too.
- In the overworld: `companies`, `select <company>`, `missions`, `start <number>`, `status`.
- In a mission, each changing one vital in one direction and then recharging: `calm` (heart rate down) and
  `stimulate` (heart rate up), `reassure` (sanity up), all 8 s; `warm` and `cool` (temperature), 6 s.

When something needs the console, a yellow `REQUIRED: <command> - <n>s` banner appears at the top of the TIM. Type the
command before the countdown ends (it flashes red in the last 3 seconds). Case and extra spaces don't matter.

### Field agent

- **Guards** patrol and watch a cone in front of them. Walls block their view. A `?` over a guard means it is getting
  suspicious and `!` means it is about to spot you. Stay in view too long (or walk into a guard) and the agent is
  spotted. Some guards are lethal, others cost OPs and knock the agent back. **Hidden agents are never seen.**
- **Spikes** and **gaps** in the floor kill the agent. Jump them.
- **Barriers** (red bars) block the way until the TIM answers. Walking into one raises a console request. Answer it and
  the barrier opens for good; miss it and you can walk into it again to retry.
- After a death the agent respawns at the start of the segment after 2 seconds, briefly protected from guards.
  Reaching the **gold pole** at the end clears the segment, earns OPs and starts it over.
- The agent's **heart rate** reacts: it climbs near guards and while being watched, and comes back down while hidden
  (never below its resting rate). Let it run too high and the Vital Monitor will ask for `calm`.

### Operator Points

| Event | OPs |
|---|---|
| Missed console request (any module) | -10 (-30 in the first mission, where it is the main danger) |
| Field agent dies (spotted by a lethal guard, spikes, a fall) | -10 |
| Spotted by a non-lethal guard | -10 |
| Wrong turn in a maze (back to the start) | -10 |
| Maze not finished in time | -10 |
| Dial sequence wrong or too slow | -10 |
| Field agent reaches the end of a segment | +5, in the third mission +10 (never above the starting amount) |

If a vital stays out of its safe range for 10 seconds the agent dies; the field agent drops and respawns, and the
Vital Monitor resets. Amounts are defaults and can be changed per level or mission in the JSON data.

### Debug helpers

Marked `//TESTING` in the code and meant to be removed later.

In the game:

- **F12** shows the game's numbers (FPS, clocks, vitals, events, what comes next), a second press also outlines the HUD regions.
- **F7** starts the dial, **F8** raises a console request, **F9** / **F10** take / give 10 OP, **F11** jumps to 5 seconds left.
- The hidden console command `mission` lists test missions, one per module; `mission <id>` starts any mission.

Environment variables:

| Setting | Effect |
|---|---|
| `GITC_WINDOWED=1` | Run in a window whatever the settings say |
| `GITC_LOG=1` | Print the debug output in the terminal |
| `GITC_DEVCHECKS=1` | Run the self-checks (`DevChecks.cs`) at startup and print the results, with a bot playing every mission |
| `GITC_SAVEPATH=<file>` | Use another save file |
| `GITC_SCRIPT=<steps>` | Play a script of keys, clicks and screenshots (see `DevTools.cs`); `GITC_SHOTDIR` is the screenshot folder |
| `GITC_DEVSPRITES=1` | Stand-in sprites, to see the animations without art |
| `GITC_HUDDEBUG=1` | Start with the HUD outlines on |
| `GITC_DEBUGMISSION=1` | Skip the menu and start a plain mission with every module on. The settings below do the same and add: |
| `GITC_DEBUGSECONDS=<n>` | a length of `n` seconds |
| `GITC_DEBUGCHALLENGE=1` | a 30 s console request at the start |
| `GITC_DEBUGMAZE=1` | a 60 s maze request at the start |
| `GITC_DEVFAV=1` / `=2` | the hidden field agent next to the first guard / near the spikes, second guard and barrier |
| `GITC_DEVLIDAR=1` / `=2` | a maze with six steps walked (`2` also turns on the limited lidar view) |
| `GITC_DEVVITALS=1` | vitals in warning and critical ranges |
| `GITC_DEVSCROLL=1` | a console full of lines, to show the scroll indicators |

## Making content

Missions, levels, scenes, commands, companies and the console's files are JSON under `GITC/GITC.Core/Content/Data/`; no code is
needed for more of them. Edit, rebuild, start. Anything misspelled or missing is listed in red on the main menu and in
`content_report.txt` next to the save.

| To add | Write | Try it |
|---|---|---|
| a mission | an entry in `companies/<company>.json`, and its id in the `unlocks` of the one before | `mission <id>` in the console |
| a field agent level | `fav/<id>.json` (rows of tiles, guards, barriers), named in the mission's `favLevelFile` | start that mission |
| a scene | `scenes/<id>.json`, named in a mission's `introSceneId` or `winSceneId` | start or win that mission |
| a file in the console | `filesystem.json` | `ls`, `read` |
| a company's missions | `companies/<company>.json`, named as `missionFile` in `companies.json` | `select <company>` |

- [`docs/DATA_FORMATS.md`](docs/DATA_FORMATS.md): every field
- [`docs/ASSETS.md`](docs/ASSETS.md): pictures, sprite sheets, fonts, sounds and music, with the list of what is still missing
- [`docs/LOCALIZATION.md`](docs/LOCALIZATION.md): texts in several languages, adding a language
- [`docs/THEMING.md`](docs/THEMING.md): company colours and logos

## Project layout

```
GITC.slnx                   Core + DesktopGL solution (GITC/GITC.sln also includes Android and iOS)
GITC/GITC.Core/             All game code and content (namespace GITC.Core)
  *.cs                      Game loop, game states, input, missions and their director, overworld, scenes, saves, audio, CRT effect
  Modules/                  GameModule base class and the modules: TIM, FAV (FavWorld, FavEnemy),
                            LVM (MazeGenerator), VM (Vital, VitalsModel), HIM (HimPuzzle), PM
  Commands/                 Command registry, the commands, timed command requests, virtual filesystem
  Screens/                  Main menu, pause menu, settings
  Data/                     JSON data classes (companies, missions, field agent levels, vitals, mazes, scenes ...)
  Localization/             Interface texts per language (.resx)
  Content/                  MonoGame content (.mgcb), HUD art, logos, fonts, shader, and Content/Data/ game data
GITC/GITC.DesktopGL/        Desktop launcher
docs/                       DATA_FORMATS.md, ASSETS.md, LOCALIZATION.md, THEMING.md
GameDescription.txt         Design notes: world, story, modules, companies
```

## Development notes

- MonoGame 3.8.x, .NET 9, 1920x1080 logical resolution scaled to the window with letterboxing.
- Code style follows the owner's other MonoGame projects (camelCase properties, enum-indexed state lists, Allman braces,
  UTF-8 with BOM and CRLF).
- Modules talk through events on a shared queue (penalties, console requests, vital changes, agent death and revival);
  the mission applies the OP changes.
- There are no automated tests; `GITC_DEVCHECKS=1` runs headless self-checks (`DevChecks.cs`) at startup and prints what each one expects.

## License

No license has been chosen yet; all rights reserved until one is added.
