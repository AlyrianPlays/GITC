using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    // Reads every JSON file in Content/Data once at startup and reports everything that is wrong with it in one go:
    // files that don't parse, misspelled properties, and names that lead nowhere (missions, scenes, modules, levels, art...).
    // Nothing here stops the game: a broken file is left out, the main menu lists the problems, and the whole report goes to
    // the debug output and to content_report.txt next to the save.
    internal static class ContentCheck
    {
        public const string REPORTFILE = "content_report.txt";

        // Things that will not work as written, shown on the main menu
        public static List<string> problems = new List<string>();
        // Things that work but look unfinished (a missing translation), only logged
        public static List<string> notes = new List<string>();

        // Like DataLoader.options, but a property the game doesn't know is an error: that is how a typo shows
        private static readonly JsonSerializerOptions strictOptions = new JsonSerializerOptions(DataLoader.options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

        // Arguments each mission event understands
        private static readonly Dictionary<ModuleEventTypes, string[]> eventArgs = new Dictionary<ModuleEventTypes, string[]>()
        {
            { ModuleEventTypes.command_required, new[] { "command", "seconds" } },
            { ModuleEventTypes.maze_required, new[] { "seconds" } },
            { ModuleEventTypes.him_started, new[] { "steps" } },
            { ModuleEventTypes.vital_nudge, new[] { "vital", "amount" } },
            { ModuleEventTypes.vital_drift, new[] { "vital", "amount" } },
            { ModuleEventTypes.tim_message, new[] { "text" } },
            { ModuleEventTypes.op_gain, new[] { "amount", "tag" } },
            { ModuleEventTypes.op_penalty, new[] { "amount", "tag" } }
        };

        // The module that has to be switched on for an event to do anything
        private static readonly Dictionary<ModuleEventTypes, ModuleTypes> eventModules = new Dictionary<ModuleEventTypes, ModuleTypes>()
        {
            { ModuleEventTypes.maze_required, ModuleTypes.lvm },
            { ModuleEventTypes.him_started, ModuleTypes.him },
            { ModuleEventTypes.vital_nudge, ModuleTypes.vm },
            { ModuleEventTypes.vital_drift, ModuleTypes.vm }
        };

        // Penalties that can be overridden by name (docs/DATA_FORMATS.md)
        private static readonly HashSet<string> penaltyNames = new HashSet<string>() { "command_failed", "vm_death", "fav_death", "fav_spotted", "wrong_turn", "maze_timeout", "him_failed" };

        private static GITCGame currGame { get; set; }
        private static HashSet<string> languages { get; set; }

        public static void Run(GITCGame game)
        {
            currGame = game;
            problems.Clear();
            notes.Clear();
            languages = new HashSet<string>();
            foreach (string code in Localization.LocalizationManager.GetLanguageCodes())
                languages.Add(code.Split('-')[0]);

            List<Company> companies = Read<List<Company>>("companies.json") ?? new List<Company>();
            List<CommandDef> commands = Read<List<CommandDef>>("commands.json") ?? new List<CommandDef>();
            VirtualDir fileSystem = Read<VirtualDir>("filesystem.json");
            Dictionary<string, CompanyMissions> missionFiles = ReadFolder<CompanyMissions>("companies");
            Dictionary<string, FavLevelDef> levels = ReadFolder<FavLevelDef>("fav");
            Dictionary<string, SceneDef> scenes = ReadFolder<SceneDef>("scenes");
            Dictionary<string, AnimationSetDef> animations = ReadFolder<AnimationSetDef>("animations");

            CheckCompanies(companies, missionFiles);
            CheckMissions(missionFiles, companies, levels, scenes);
            CheckScenes(scenes);
            CheckLevels(levels, animations);
            CheckCommands(commands);
            CheckAnimations(animations);
            if (fileSystem != null)
                CheckDirectory("filesystem.json", fileSystem);

            List<string> report = new List<string>() { "ContentCheck: " + problems.Count + " problems, " + notes.Count + " notes" };
            foreach (string problem in problems)
                report.Add("PROBLEM " + problem);
            foreach (string note in notes)
                report.Add("note    " + note);
            foreach (string line in report)
                System.Diagnostics.Debug.WriteLine(line);
            WriteReport(report);
        }

        // The file only exists while there is something in it
        private static void WriteReport(List<string> report)
        {
            try
            {
                string folder = Path.GetDirectoryName(new SaveManager().savePath);
                string path = Path.Combine(folder, REPORTFILE);
                if (problems.Count + notes.Count == 0)
                {
                    File.Delete(path);
                    return;
                }
                Directory.CreateDirectory(folder);
                File.WriteAllLines(path, report);
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine("ContentCheck: could not write the report: " + e.Message);
            }
        }

        private static void Problem(string where, string what)
        {
            problems.Add(where + ": " + what);
        }

        // Null if the file is missing or not valid JSON (the game then runs without it). A misspelled property alone doesn't
        // stop the file from loading, so it is read again without the strictness.
        private static T Read<T>(string relativePath) where T : class
        {
            string json;
            try
            {
                json = File.ReadAllText(DataLoader.DataPath(relativePath));
            }
            catch (Exception)
            {
                Problem(relativePath, "the file is missing or can't be opened");
                return null;
            }
            try
            {
                return JsonSerializer.Deserialize<T>(json, strictOptions);
            }
            catch (Exception e)
            {
                Problem(relativePath, Describe(e));
            }
            try
            {
                return JsonSerializer.Deserialize<T>(json, DataLoader.options);
            }
            catch (Exception e)
            {
                // Two different mistakes in one file: the second is the one that keeps it from loading
                string described = relativePath + ": " + Describe(e);
                if (!problems.Contains(described))
                    problems.Add(described);
                return null;
            }
        }

        // "line 12: 'x' is an invalid start of a value." instead of the parser's path and zero-based position
        public static string Describe(Exception e)
        {
            string message = e.Message;
            int tail = message.IndexOf(" Path: ");
            if (tail < 0)
                tail = message.IndexOf(" LineNumber: ");
            if (tail > 0)
                message = message.Substring(0, tail);
            // "The JSON property 'nmae' could not be mapped to any .NET member contained in type 'GITC.Core.MissionDef'."
            string[] quoted = message.Split('\'');
            if (message.StartsWith("The JSON property") && quoted.Length >= 4)
                message = "unknown property '" + quoted[1] + "' in " + quoted[3].Substring(quoted[3].LastIndexOf('.') + 1);
            return e is JsonException json && json.LineNumber != null ? "line " + (json.LineNumber + 1) + ": " + message : message;
        }

        // Every .json file in a folder by its path, as the data refers to it ("fav/swiftail_01.json")
        private static Dictionary<string, T> ReadFolder<T>(string folder) where T : class
        {
            Dictionary<string, T> files = new Dictionary<string, T>();
            string path = DataLoader.DataPath(folder);
            if (!Directory.Exists(path))
                return files;
            string[] names = Directory.GetFiles(path, "*.json");
            Array.Sort(names);
            foreach (string name in names)
            {
                string relative = folder + "/" + Path.GetFileName(name);
                // A file that can't be read is in the list as null: it exists, its problem is already reported
                files[relative] = Read<T>(relative);
            }
            return files;
        }

        private static bool IsName<T>(string name) where T : struct, Enum
        {
            return name != null && Array.IndexOf(Enum.GetNames<T>(), name) >= 0;
        }

        private static string Names<T>() where T : struct, Enum
        {
            return string.Join(", ", Enum.GetNames<T>());
        }

        // Every language there, no unknown ones, and only letters the font has
        private static void CheckText(string where, LocalizedText text, bool required = false)
        {
            if (text == null || text.texts.Count == 0)
            {
                if (required)
                    Problem(where, "has no text");
                return;
            }
            SpriteFont font = currGame._content.GetFont(ContentRegistry.CONSOLEFONT);
            HashSet<char> missing = new HashSet<char>();
            foreach (KeyValuePair<string, string> kv in text.texts)
            {
                if (!languages.Contains(kv.Key))
                    Problem(where, "text in an unknown language '" + kv.Key + "'");
                foreach (char c in kv.Value ?? "")
                    if (c != '\n' && c != '\r' && !font.Characters.Contains(c))
                        missing.Add(c);
            }
            if (missing.Count > 0)
                Problem(where, "the font has no '" + string.Join("", missing) + "'");
            if (!text.isPlain)
                foreach (string language in languages)
                    if (!text.texts.ContainsKey(language))
                        notes.Add(where + ": no " + language + " text");
        }

        private static void CheckTexture(string where, string key)
        {
            if (!string.IsNullOrEmpty(key) && !ContentRegistry.textureManifest.ContainsKey(key) && !ContentRegistry.optionalTextureManifest.ContainsKey(key))
                Problem(where, "unknown picture '" + key + "'");
        }

        private static void CheckCompanies(List<Company> companies, Dictionary<string, CompanyMissions> missionFiles)
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (Company c in companies)
            {
                string where = "companies.json, " + c.id;
                if (string.IsNullOrEmpty(c.id))
                    Problem("companies.json", "a company has no id");
                else if (!ids.Add(c.id))
                    Problem(where, "this id is used twice");
                if (!Palette.IsHex(c.color))
                    Problem(where, "'" + c.color + "' is not a colour like #FF7930");
                else if (!Palette.Contains(Palette.ParseHex(c.color)))
                    Problem(where, "colour " + c.color + " is not in the NES palette, the nearest is " + Palette.ToHex(Palette.Nearest(Palette.ParseHex(c.color))));
                CheckTexture(where, c.logoKey);
                if (!string.IsNullOrEmpty(c.missionFile) && !missionFiles.ContainsKey(c.missionFile))
                    Problem(where, "missionFile '" + c.missionFile + "' does not exist");
                if (!string.IsNullOrEmpty(c.musicKey) && !ContentRegistry.songManifest.ContainsKey(c.musicKey))
                    Problem(where, "unknown music '" + c.musicKey + "'");
                foreach (string module in c.moduleWeights.Keys)
                    if (!IsName<ModuleTypes>(module))
                        Problem(where, "moduleWeights has an unknown module '" + module + "' (" + Names<ModuleTypes>() + ")");
            }
        }

        private static void CheckMissions(Dictionary<string, CompanyMissions> missionFiles, List<Company> companies, Dictionary<string, FavLevelDef> levels, Dictionary<string, SceneDef> scenes)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> unlocked = new HashSet<string>();
            foreach (CompanyMissions file in missionFiles.Values)
                foreach (MissionDef m in file?.missions ?? new List<MissionDef>())
                {
                    if (m.id != null && !ids.Add(m.id))
                        Problem("mission " + m.id, "this id is used twice");
                    unlocked.UnionWith(m.unlocks);
                }

            foreach (KeyValuePair<string, CompanyMissions> file in missionFiles)
            {
                if (file.Value == null)
                    continue;
                bool isDebug = file.Key == MissionCatalog.DEBUGFILE;
                Company owner = companies.Find(c => c.missionFile == file.Key);
                if (owner == null && !isDebug)
                    Problem(file.Key, "no company in companies.json uses this file");
                if (!string.IsNullOrEmpty(file.Value.companyId) && !companies.Exists(c => c.id == file.Value.companyId))
                    Problem(file.Key, "unknown company '" + file.Value.companyId + "'");

                for (int i = 0; i < file.Value.missions.Count; i++)
                {
                    MissionDef m = file.Value.missions[i];
                    string where = file.Key + ", " + (string.IsNullOrEmpty(m.id) ? "mission " + (i + 1) : m.id);
                    if (string.IsNullOrEmpty(m.id))
                        Problem(where, "has no id");
                    CheckText(where + " name", m.name, true);
                    CheckText(where + " description", m.description);
                    if (!string.IsNullOrEmpty(m.companyId) && !companies.Exists(c => c.id == m.companyId))
                        Problem(where, "unknown company '" + m.companyId + "'");
                    if (m.durationSeconds <= 0 || m.startingOps <= 0)
                        Problem(where, "durationSeconds and startingOps have to be above 0");
                    foreach (string id in m.unlocks)
                        if (!ids.Contains(id))
                            Problem(where, "unlocks an unknown mission '" + id + "'");
                    if (!isDebug && !m.unlockedByDefault && !unlocked.Contains(m.id) && !(i == 0 && owner != null && owner.firstMissionUnlocked))
                        Problem(where, "can never be unlocked: no mission unlocks it");
                    foreach (string scene in new[] { m.introSceneId, m.winSceneId })
                        if (!string.IsNullOrEmpty(scene) && !scenes.ContainsKey("scenes/" + scene + ".json"))
                            Problem(where, "unknown scene '" + scene + "'");
                    CheckModules(where, m, levels);
                    CheckEvents(where, m);
                }
            }
        }

        private static void CheckModules(string where, MissionDef m, Dictionary<string, FavLevelDef> levels)
        {
            foreach (string module in m.activeModules)
                if (!IsName<ModuleTypes>(module))
                    Problem(where, "activeModules has an unknown module '" + module + "' (" + Names<ModuleTypes>() + ")");
            foreach (ModuleConfig config in m.modules)
            {
                if (!Enum.TryParse(config.module, out ModuleTypes module) || !IsName<ModuleTypes>(config.module))
                {
                    Problem(where, "settings for an unknown module '" + config.module + "' (" + Names<ModuleTypes>() + ")");
                    continue;
                }
                if (config.enabled && !m.HasModule(module))
                    Problem(where, "has settings for " + module + ", but activeModules leaves it out");
                if (!string.IsNullOrEmpty(config.favLevelFile) && !levels.ContainsKey(config.favLevelFile))
                    Problem(where, "unknown level '" + config.favLevelFile + "'");
                RandomTrigger random = config.random;
                if (random == null)
                    continue;
                if (random.minIntervalSeconds <= 0f)
                    Problem(where, "random events for " + module + " never fire: minIntervalSeconds is 0");
                // Left out (0) means the same as the minimum
                else if (random.maxIntervalSeconds != 0f && random.maxIntervalSeconds < random.minIntervalSeconds)
                    Problem(where, "random events for " + module + ": maxIntervalSeconds is below minIntervalSeconds");
                if (random.events.Count == 0 && (module == ModuleTypes.vm || module == ModuleTypes.fav || module == ModuleTypes.tim && random.commands.Count == 0))
                    Problem(where, "random events for " + module + " have nothing to pick from");
            }
        }

        private static void CheckEvents(string where, MissionDef m)
        {
            HashSet<string> penalties = new HashSet<string>(penaltyNames);
            List<MissionEvent> all = new List<MissionEvent>(m.events);
            foreach (ModuleConfig config in m.modules)
                if (config.random != null)
                    all.AddRange(config.random.events);
            foreach (MissionEvent e in all)
            {
                string at = where + ", " + e.type + (m.events.Contains(e) ? " at " + e.atSecond + " s" : " (random)");
                if (!IsName<ModuleEventTypes>(e.type) || !eventArgs.TryGetValue(Enum.Parse<ModuleEventTypes>(e.type), out string[] known))
                {
                    Problem(at, "unknown event (" + string.Join(", ", eventArgs.Keys) + ")");
                    continue;
                }
                ModuleEventTypes type = Enum.Parse<ModuleEventTypes>(e.type);
                penalties.Add(e.Arg("tag"));
                // A text with several languages is stored as text.en, text.es...
                foreach (string arg in e.args.Keys)
                    if (Array.IndexOf(known, arg.Split('.')[0]) < 0)
                        Problem(at, "unknown argument '" + arg + "' (" + string.Join(", ", known) + ")");
                if (m.events.Contains(e) && e.atSecond >= m.durationSeconds)
                    Problem(at, "comes after the end of the mission (" + m.durationSeconds + " s)");
                if (eventModules.TryGetValue(type, out ModuleTypes needed) && !m.HasModule(needed))
                    Problem(at, "does nothing: the mission has no " + needed);
                if (type == ModuleEventTypes.command_required && string.IsNullOrWhiteSpace(e.Arg("command")))
                    Problem(at, "says no command to type");
                if ((type == ModuleEventTypes.vital_nudge || type == ModuleEventTypes.vital_drift) && !IsName<Vitals>(e.Arg("vital")))
                    Problem(at, "unknown vital '" + e.Arg("vital") + "' (" + Names<Vitals>() + ")");
                foreach (string number in new[] { "seconds", "amount", "steps" })
                    if (e.args.ContainsKey(number) && float.IsNaN(e.NumberArg(number, float.NaN)))
                        Problem(at, number + " '" + e.Arg(number) + "' is not a number");
                if (type == ModuleEventTypes.tim_message)
                {
                    LocalizedText text = new LocalizedText();
                    foreach (KeyValuePair<string, string> kv in e.args)
                        if (kv.Key.StartsWith("text"))
                            text.texts[kv.Key == "text" ? Loc.FALLBACKLANGUAGE : kv.Key.Substring(5)] = kv.Value;
                    CheckText(at, text, true);
                }
            }
            foreach (string penalty in m.penalties.Keys)
                if (!penalties.Contains(penalty))
                    Problem(where, "unknown penalty '" + penalty + "' (" + string.Join(", ", penaltyNames) + ")");
        }

        private static void CheckScenes(Dictionary<string, SceneDef> scenes)
        {
            foreach (KeyValuePair<string, SceneDef> kv in scenes)
            {
                if (kv.Value == null)
                    continue;
                if (kv.Value.lines.Count == 0)
                    Problem(kv.Key, "the scene has no lines");
                CheckText(kv.Key + " title", kv.Value.title);
                for (int i = 0; i < kv.Value.lines.Count; i++)
                {
                    string where = kv.Key + " line " + (i + 1);
                    CheckText(where, kv.Value.lines[i].text, true);
                    CheckText(where + " speaker", kv.Value.lines[i].speaker);
                    CheckTexture(where, kv.Value.lines[i].portraitKey);
                }
                // Follow the chain of next scenes: it has to end somewhere
                HashSet<string> seen = new HashSet<string>() { kv.Key };
                string next = kv.Value.nextSceneId;
                while (!string.IsNullOrEmpty(next))
                {
                    string file = "scenes/" + next + ".json";
                    if (!scenes.TryGetValue(file, out SceneDef following))
                    {
                        if (next == kv.Value.nextSceneId)
                            Problem(kv.Key, "unknown next scene '" + next + "'");
                        break;
                    }
                    if (!seen.Add(file))
                    {
                        Problem(kv.Key, "the scenes after it go round in circles at '" + next + "'");
                        break;
                    }
                    next = following?.nextSceneId;
                }
            }
        }

        private static void CheckLevels(Dictionary<string, FavLevelDef> levels, Dictionary<string, AnimationSetDef> animations)
        {
            foreach (KeyValuePair<string, FavLevelDef> kv in levels)
            {
                FavLevelDef level = kv.Value;
                if (level == null)
                    continue;
                if (level.tiles.Count == 0)
                {
                    Problem(kv.Key, "the level has no tiles");
                    continue;
                }
                int width = level.tiles[0].Length;
                for (int y = 0; y < level.tiles.Count; y++)
                {
                    if (level.tiles[y].Length != width)
                        Problem(kv.Key, "tile row " + y + " is " + level.tiles[y].Length + " wide, the first one " + width);
                    foreach (char tile in level.tiles[y])
                        if (tile != '.' && tile != '#' && tile != '^')
                        {
                            Problem(kv.Key, "unknown tile '" + tile + "' in row " + y + " (. empty, # solid, ^ spikes)");
                            break;
                        }
                }
                // The world is only asked about tiles here
                FavWorld world = new FavWorld(level);
                bool Stands(int x, int y) { return x >= 0 && x < width && world.Tile(x, y) == '.' && world.Tile(x, y + 1) == '#'; }
                if (!Stands(level.spawnX, level.spawnY))
                    Problem(kv.Key, "spawn " + level.spawnX + "," + level.spawnY + " is not an empty tile with ground below it");
                if (level.goalX <= level.spawnX || level.goalX >= width)
                    Problem(kv.Key, "goalX " + level.goalX + " has to be between the spawn and the end of the level (" + (width - 1) + ")");
                foreach (FavEnemyDef enemy in level.enemies)
                {
                    if (!Stands(enemy.patrolFromX, enemy.y) || !Stands(enemy.patrolToX, enemy.y) || !Stands(enemy.x, enemy.y))
                        Problem(kv.Key + ", " + enemy.id, "starts or patrols where there is no ground to stand on");
                    if (!string.IsNullOrEmpty(enemy.spriteId) && !animations.ContainsKey("animations/" + enemy.spriteId + ".json"))
                        Problem(kv.Key + ", " + enemy.id, "unknown animation set '" + enemy.spriteId + "'");
                }
                HashSet<string> barrierIds = new HashSet<string>();
                foreach (FavBarrierDef barrier in level.barriers)
                {
                    if (string.IsNullOrEmpty(barrier.id) || !barrierIds.Add(barrier.id))
                        Problem(kv.Key, "every barrier needs its own id ('" + barrier.id + "')");
                    if (string.IsNullOrWhiteSpace(barrier.command))
                        Problem(kv.Key + ", " + barrier.id, "says no command, so it can never be opened");
                }
                if (!string.IsNullOrEmpty(level.nextLevelFile) && !levels.ContainsKey(level.nextLevelFile))
                    Problem(kv.Key, "unknown next level '" + level.nextLevelFile + "'");
            }
        }

        private static void CheckCommands(List<CommandDef> commands)
        {
            CommandRegistry registry = new CommandRegistry();
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CommandDef def in commands)
            {
                string where = "commands.json, " + def.name;
                List<string> all = new List<string>(def.aliases) { def.name };
                foreach (string name in all)
                    if (string.IsNullOrWhiteSpace(name) || name.Contains(' ') || !names.Add(name))
                        Problem(where, "'" + name + "' is empty, has a space in it or is already taken");
                if (def.name != null && !registry.handlers.ContainsKey(def.name))
                    Problem(where, "no code handles this command");
                if (def.scope != "anywhere" && def.scope != "mission" && def.scope != "overworld")
                    Problem(where, "unknown scope '" + def.scope + "' (anywhere, mission, overworld)");
                CheckText(where, def.description);
            }
        }

        private static void CheckAnimations(Dictionary<string, AnimationSetDef> animations)
        {
            foreach (KeyValuePair<string, AnimationSetDef> kv in animations)
            {
                if (kv.Value == null)
                    continue;
                CheckTexture(kv.Key, kv.Value.textureKey);
                if (kv.Value.frameWidth <= 0 || kv.Value.frameHeight <= 0)
                    Problem(kv.Key, "frameWidth and frameHeight have to be above 0");
                foreach (KeyValuePair<string, AnimationDef> animation in kv.Value.animations)
                {
                    if (!IsName<SpriteAnimations>(animation.Key))
                        Problem(kv.Key, "unknown animation '" + animation.Key + "' (" + Names<SpriteAnimations>() + ")");
                    if (animation.Value == null || animation.Value.frames.Count == 0)
                        Problem(kv.Key, "animation '" + animation.Key + "' has no frames");
                }
            }
        }

        private static void CheckDirectory(string path, VirtualDir directory)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (VirtualFile file in directory.files)
            {
                if (string.IsNullOrEmpty(file.name) || !names.Add(file.name))
                    Problem(path, "a file has no name, or two have the name '" + file.name + "'");
                foreach (LocalizedText line in file.text)
                    CheckText(path + "/" + file.name, line);
            }
            foreach (VirtualDir child in directory.dirs)
            {
                if (string.IsNullOrEmpty(child.name) || !names.Add(child.name))
                    Problem(path, "a directory has no name, or the name '" + child.name + "' is already taken");
                CheckDirectory(path + "/" + child.name, child);
            }
        }
    }
}
