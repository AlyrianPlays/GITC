using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Every mission in the game, by company and by id. Loaded once from each company's missionFile (companies.json),
    // plus the test missions in companies/debug.json, which belong to no company list.
    internal static class MissionCatalog
    {
        public const string DEBUGFILE = "companies/debug.json";

        private static Dictionary<string, List<MissionDef>> _byCompany;
        private static List<MissionDef> _debugMissions;

        private static Dictionary<string, List<MissionDef>> byCompany
        {
            get
            {
                if (_byCompany == null)
                {
                    _byCompany = new Dictionary<string, List<MissionDef>>();
                    foreach (Company c in CompanyTheme.companies)
                        _byCompany[c.id] = string.IsNullOrEmpty(c.missionFile) ? new List<MissionDef>() : LoadFile(c.missionFile, c.id);
                }
                return _byCompany;
            }
        }

        //TESTING, REMOVE AFTER: missions that isolate one module each
        public static List<MissionDef> debugMissions
        {
            get
            {
                if (_debugMissions == null)
                    _debugMissions = LoadFile(DEBUGFILE, "");
                return _debugMissions;
            }
        }

        // A mission that doesn't name its company gets the one whose file it is in
        private static List<MissionDef> LoadFile(string file, string companyId)
        {
            CompanyMissions loaded = DataLoader.Load<CompanyMissions>(file);
            if (loaded == null)
                return new List<MissionDef>();
            foreach (MissionDef m in loaded.missions)
                if (string.IsNullOrEmpty(m.companyId))
                    m.companyId = companyId;
            return loaded.missions;
        }

        // A company's missions in the order they are written; empty for a company without any
        public static List<MissionDef> ForCompany(string companyId)
        {
            return companyId != null && byCompany.TryGetValue(companyId, out List<MissionDef> missions) ? missions : new List<MissionDef>();
        }

        // Any mission by id (case-insensitive), null if there is none
        public static MissionDef Find(string missionId)
        {
            foreach (List<MissionDef> missions in byCompany.Values)
            {
                MissionDef found = missions.Find(m => m.id.Equals(missionId, StringComparison.OrdinalIgnoreCase));
                if (found != null)
                    return found;
            }
            return debugMissions.Find(m => m.id.Equals(missionId, StringComparison.OrdinalIgnoreCase));
        }
    }
}
