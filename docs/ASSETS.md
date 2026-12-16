# Assets: audio

How to add sounds and music. (Sprites and animations are further down.) Everything goes through two places: the content
project `GITC/GITC.Core/Content/GITC.mgcb`, which builds the file, and `ContentRegistry`, which gives it the key the code uses.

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
