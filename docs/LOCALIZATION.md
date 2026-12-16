# Languages

The game comes in English (the original), Spanish and French. The player picks one in Settings; before that it starts in the
operating system's language if it has it, else English. The choice is kept in the save (`language`).

Text lives in two places:

| Kind | Where | In code |
|---|---|---|
| Interface: menus, module labels, command answers | `GITC.Core/Localization/Resources.resx` (English), `Resources.es-ES.resx`, `Resources.fr-FR.resx` | `Loc.Get("Menu_Quit")`, `Loc.Format("World_Ceo", name)` |
| Game world: missions, scenes, files, command descriptions | the JSON files in `Content/Data/` | `LocalizedText` properties, used like strings |

Command names (`help`, `select`, `calm`...) and what a challenge asks the player to type are the same in every language.
The hidden `mission` command and the debug missions are not translated: they are test tools.

## Interface text

Add the key to **all three** `.resx` files. Keys start with where they appear: `Menu_`, `Set_`, `World_`, `Cmd_`, `Tim_`, `Fav_`,
`Lvm_`, `Vm_`, `Him_`, `Result_`, `Help_`. `{0}`, `{1}` are filled in by the code and have to be in every language. A missing
translation shows the English text; an unknown key shows the key itself and is logged.

Space is tight in some places (characters): HIM status 26, Vital Monitor label and status 18, settings label 38.

## Text in JSON

Any text field takes either one string for every language, or one per language:

```json
"name": "Night Shift"
"name": { "en": "Night Shift", "es": "Turno de noche", "fr": "Service de nuit" }
```

This works for mission `name`/`description`, scene `title`, `speaker` and `text`, command `description`, the lines of a file in
`filesystem.json`, and the `text` of a `tim_message` event. Languages that are left out show the English text.

## Adding a language

1. Copy `Resources.resx` to `Resources.<culture>.resx` (for example `Resources.de-DE.resx`) next to it and translate the values.
   Settings lists every language that has such a file: no code change.
2. Add its two-letter code to the texts in `Content/Data/`.
3. If it needs letters outside `À` to `ÿ`, `Œ` and `œ`, add a `CharacterRegion` to `Content/Fonts/Console.spritefont`. Letters the
   font lacks are drawn as `?`.
4. Run with `GITC_DEVCHECKS=1`: the line `DevChecks languages` lists missing keys, wrong `{0}` slots and missing letters.

Lines already printed in the console keep the language they were printed in.
