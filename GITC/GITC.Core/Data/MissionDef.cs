using System.Collections.Generic;

namespace GITC.Core
{
    // One mission (level): its clock, its modules, and what the MissionDirector throws at the player
    internal class MissionDef
    {
        // Unique across all companies, e.g. "swiftail_01"
        public string id { get; set; }
        public string companyId { get; set; }
        public LocalizedText name { get; set; }
        public LocalizedText description { get; set; }
        public int durationSeconds { get; set; }
        public int startingOps { get; set; }
        // Available from the start without completing another mission
        public bool unlockedByDefault { get; set; }
        // Mission ids unlocked when this one is won
        public List<string> unlocks { get; set; }
        // Module names active in this mission (tim, fav, lvm, vm, him). Empty = all of them. The TIM is always on, whatever this says.
        public List<string> activeModules { get; set; }
        // Per-module settings
        public List<ModuleConfig> modules { get; set; }
        // Scripted events, fired by the director
        public List<MissionEvent> events { get; set; }
        // Seed for the random events (ModuleConfig.random); 0 = different every time
        public int seed { get; set; }
        // OP penalty overrides by name (command_failed, vm_death, fav_death, fav_spotted, wrong_turn, maze_timeout, him_failed);
        // missing = default (see the penalty table in docs/DATA_FORMATS.md)
        public Dictionary<string, int> penalties { get; set; }
        // Scene id played before the mission until it has been won once, empty for none
        public string introSceneId { get; set; }
        // Scene id played after winning, empty for none
        public string winSceneId { get; set; }

        public MissionDef()
        {
            durationSeconds = 120;
            startingOps = 100;
            unlocks = new List<string>();
            activeModules = new List<string>();
            modules = new List<ModuleConfig>();
            events = new List<MissionEvent>();
            penalties = new Dictionary<string, int>();
        }

        // Checks: listed in activeModules (or the list is empty), and not switched off in its own module settings
        public bool HasModule(ModuleTypes moduleType)
        {
            if (moduleType == ModuleTypes.tim || moduleType == ModuleTypes.pm)
                return true;
            string name = moduleType.ToString();
            if (activeModules.Count > 0 && !activeModules.Contains(name))
                return false;
            ModuleConfig config = ConfigFor(moduleType);
            return config == null || config.enabled;
        }

        // The company's lean on a module (1 = normal, also for an unknown company)
        public float WeightFor(ModuleTypes moduleType)
        {
            Company company = CompanyTheme.companies.Find(c => c.id == companyId);
            return company == null ? 1f : company.WeightFor(moduleType);
        }

        // The mission's settings for a module, null if it has none
        public ModuleConfig ConfigFor(ModuleTypes moduleType)
        {
            return modules.Find(m => m.module == moduleType.ToString());
        }
    }
}
