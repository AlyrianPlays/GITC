# Assets

How to add art, sounds and music. Everything goes through two places: the content project `GITC/GITC.Core/Content/GITC.mgcb`,
which builds the file, and `ContentRegistry`, which gives it the key the code uses.

Missing files never stop the game: sounds stay silent, characters are drawn as boxes, icons are left out, and any other
missing picture becomes a magenta checkerboard.

# Pictures

## Pixel-art rules

- Draw at the art's own size and let the game enlarge it by a **whole number**. The game samples with
  `SamplerState.PointClamp`, so whole multiples stay crisp and anything else gets uneven pixels.
- The usual scale is **x4**. Exceptions: the field agent's world is **x2** (its characters are only 40 px tall on screen), and
  the logos, which are exported at 6 or 8 px per art pixel and drawn at 4, 5 or 7.
- PNG with transparency, no anti-aliased edges, no colour key. Colours for anything company-related come from the NES palette (`docs/THEMING.md`).
- Art that the game tints (icons, HUD overlay) is drawn in **white**.
- `.mgcb` settings for every picture: `TextureImporter` / `TextureProcessor`, `ColorKeyEnabled=False`, `GenerateMipmaps=False`,
  `PremultiplyAlpha=True`, `ResizeToPowerOfTwo=False`, `TextureFormat=Color`. Copy the `Logo_Swiftail.png` block.

## Names and slots

| Key | File | Size | Used for |
|---|---|---|---|
| `logo_*` (8) | `Logo_<Company>.png` | 64x64 art | Behind the console, overworld panel, scene portraits. All eight are in |
| `fav_agent` | `Sprites/Fav_Agent.png` | 64x100 sheet | Field agent. **Not made yet** |
| `fav_guard` | `Sprites/Fav_Guard.png` | 64x40 sheet | Patrolling guards. **Not made yet** |
| `icon_heart_rate`, `icon_sanity`, `icon_temperature` | `Sprites/Icon_HeartRate.png`, `Icon_Sanity.png`, `Icon_Temperature.png` | 16x16, white | Vital Monitor, drawn x4 and tinted by state. **Not made yet** |

A scene portrait is any key from `ContentRegistry.textureManifest`, drawn 256x256: draw portraits at 64x64.

To add one of the missing pictures: put the file in `Content/Sprites/`, add its block to `GITC.mgcb`, build. The keys are already
in `ContentRegistry.optionalTextureManifest`. `GITC_DEVSPRITES=1` fills these slots with generated stand-ins.

## Sprite sheets

Frames all have the same size and are numbered from 0, left to right, then down. With a 64 px wide sheet of 16x20 frames:

```
 0  1  2  3     idle (0-1)
 4  5  6  7     run (4-7)
 8  9 10 11     jump (8)
12 13 14 15     hide (12)
16 17 18 19     dead (16-18)
```

- The character stands on the **bottom edge** of its frame, centred: the game lines up that point with the ground.
- The agent's collision box is about 14x34 px on screen (0.6 x 1.4 tiles of 24 px), so 7x17 art pixels standing in the middle of the 16x20 frame.
- Draw the character facing **right**. The left-facing version is mirrored automatically unless the sheet has its own.

## Animations

`Content/Data/animations/<id>.json`:

```json
{
  "id": "agent",
  "textureKey": "fav_agent",
  "frameWidth": 16,
  "frameHeight": 20,
  "scale": 2,
  "animations": {
    "Idle_E": { "frames": [ 0, 1 ],       "fps": 2 },
    "Run_E":  { "frames": [ 4, 5, 6, 7 ], "fps": 10 },
    "Dead_E": { "frames": [ 16, 17, 18 ], "fps": 8, "loop": false }
  }
}
```

Names come from the `SpriteAnimations` enum: `Idle`, `Run`, `Jump`, `Hide`, `Dead`, each with `_E` (right) or `_W` (left).
`loop: false` stops on the last frame. A different-looking guard is a new file here plus `"spriteId": "<id>"` on the enemy in
its level (`docs/DATA_FORMATS.md`).

# Fonts

`Content/Fonts/Console.spritefont` builds **Fixedsys Excelsior 3.02** from `FSEX302.ttf` in the same folder, so no font has to be
installed. At 12 pt every character is exactly **8x16 px**, the grid the HUD was designed on. It has the accented letters for
Spanish and French (`À` to `ÿ`, `Œ`, `œ`, `¿`, `¡`, `«`, `»`); a character outside the built regions is drawn as `?`. Another
language may need another `CharacterRegion` in that file.

| Key | Used by |
|---|---|
| `font_console` | The console (TIM) |
| `font_module` | Text inside the other modules |
| `font_menu` | Menus, overworld panels, scenes, result screen |

All three point at the same font in `ContentRegistry.fontManifest`; change a line there to give one its own. The console works out
its columns and lines from the font (`TIMModule.lineColumns`, `historyLines`), which must be monospaced. Large text is the same
font drawn x2 to x6.

# Audio

**No audio file exists yet.** Every key below is already wired up in the code and stays silent until its file is added.

## Adding a sound or a song

1. Put the file in `GITC/GITC.Core/Content/Audio/` with the name from the table.
2. Add it to `GITC.mgcb`. For the minimal set the entry is already there, commented out: remove the `# ` in front of its five lines.
   For the rest, copy one of those blocks and change the name.
3. Build. Nothing to change in the code: the keys are already in `ContentRegistry.soundManifest` / `songManifest`.

An entry in `GITC.mgcb` whose file is missing **breaks the build**, which is why the placeholders are commented out.
Opening `GITC.mgcb` in the MGCB Editor and saving it removes comments, including these placeholders.

## Formats and names

| | Sound effects | Music |
|---|---|---|
| Name | `Sfx_<Name>.wav` | `Music_<Name>.ogg` |
| Format | WAV, 16-bit, 44.1 kHz, mono or stereo | OGG Vorbis, 44.1 kHz, stereo |
| Importer / processor | `WavImporter` / `SoundEffectProcessor` | `OggImporter` / `SongProcessor` |
| `Quality` | `Best` | `Best` |
| Length | as short as it can be; key clicks under 50 ms | loops from end to start, so it must join up |

Low sample rates (22 kHz) make the music encoder fail. Leave about 3 dB of headroom: several effects can play at once.

## Sound effects

**Minimal** = the set to make first.

| Key | File | Minimal | Plays when |
|---|---|---|---|
| `key_click` | `Sfx_KeyClick` | yes | A key is typed in the console (pitch varies a little) |
| `menu_move`, `menu_select` | `Sfx_MenuMove`, `Sfx_MenuSelect` | | Moving in a menu, choosing a row |
| `command_request` | `Sfx_CommandRequest` | yes | Another module asks for a command |
| `command_ok` | `Sfx_CommandOk` | yes | The command was typed in time |
| `command_fail` | `Sfx_CommandFail` | yes | It was not |
| `op_penalty` | `Sfx_OpPenalty` | yes | Operator Points are lost |
| `op_gain` | `Sfx_OpGain` | | Operator Points are gained |
| `him_start` | `Sfx_HimStart` | | The HIM takes over |
| `him_ok`, `him_fail` | `Sfx_HimOk`, `Sfx_HimFail` | | Its puzzle ends |
| `him_tone_1` to `him_tone_4` | `Sfx_HimTone1` to `4` | yes | A dial button lights up: upper left, upper right, lower left, lower right. Four clearly different notes |
| `maze_request` | `Sfx_MazeRequest` | | A maze starts |
| `maze_move`, `maze_fail`, `maze_done` | `Sfx_MazeMove`, `Sfx_MazeFail`, `Sfx_MazeDone` | | One step, a wrong turn or timeout, solved |
| `fav_jump`, `fav_hide` | `Sfx_FavJump`, `Sfx_FavHide` | | The field agent jumps, hides or stands up |
| `agent_down` | `Sfx_AgentDown` | yes | The agent dies |
| `vital_alarm` | `Sfx_VitalAlarm` | | A vital leaves its safe range |
| `low_time` | `Sfx_LowTime` | yes | Each of the last 10 seconds of a mission |
| `mission_win`, `mission_lose` | `Sfx_MissionWin`, `Sfx_MissionLose` | yes | The mission ends |

## Music

| Key | File | Minimal | Plays |
|---|---|---|---|
| `music_menu` | `Music_Menu` | | Main menu |
| `music_overworld` | `Music_Overworld` | yes | Between missions |
| `music_mission` | `Music_Mission` | yes | Missions of a company without its own music |
| `music_swiftail` | `Music_Swiftail` | | Swiftail missions (`musicKey` in `companies.json`) |
| `<key>_intense` | `<File>_Intense` | | Takes over from `<key>` in the last 30 seconds **at the same position**, so it must be the same length and tempo. Optional: without it the normal version keeps playing |
