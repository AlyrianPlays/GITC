using System.Collections.Generic;

namespace GITC.Core
{
    // The console commands that run the overworld (scope "overworld" in commands.json)
    internal static class OverworldCommands
    {
        public static void Register(CommandRegistry registry)
        {
            registry.handlers["companies"] = ListCompanies;
            registry.handlers["missions"] = ListMissions;
            registry.handlers["select"] = Select;
            registry.handlers["start"] = Start;
            registry.handlers["status"] = context => World(context).StatusLines().ToArray();
        }

        private static Overworld World(CommandContext context)
        {
            return context.currGame.currGameState.overworld;
        }

        // companies: who can be worked for, and how many of their contracts are done
        private static string[] ListCompanies(CommandContext context)
        {
            List<string> lines = new List<string>();
            foreach (Company c in World(context).KnownCompanies())
            {
                List<MissionDef> missions = MissionCatalog.ForCompany(c.id);
                int done = missions.FindAll(m => context.saveManager.IsMissionCompleted(m.id)).Count;
                lines.Add((c.name + (c.isPrior ? " " + Loc.Get("World_Prior") : "")).PadRight(24) + (missions.Count == 0 ? Loc.Get("Cmd_CompanyNone") : Loc.Format("Cmd_CompanyDone", done, missions.Count)));
            }
            lines.Add(Loc.Get("Cmd_CompaniesHint"));
            return lines.ToArray();
        }

        // missions [company]: the contracts of a company (the selected one by default)
        private static string[] ListMissions(CommandContext context)
        {
            Overworld world = World(context);
            Company company = context.rawArgs.Length > 0 ? world.FindCompany(context.rawArgs) : world.selectedCompany;
            if (company == null)
                return new[] { context.rawArgs.Length > 0 ? Loc.Format("Cmd_UnknownCompany", context.rawArgs) : Loc.Get("Cmd_NoCompany") };
            List<MissionDef> missions = MissionCatalog.ForCompany(company.id);
            if (missions.Count == 0)
                return new[] { Loc.Format("Cmd_NoContracts", company.name) };
            List<string> lines = new List<string>();
            for (int i = 0; i < missions.Count; i++)
            {
                MissionDef m = missions[i];
                bool completed = context.saveManager.IsMissionCompleted(m.id);
                bool unlocked = completed || context.saveManager.IsMissionUnlocked(m);
                lines.Add((i + 1) + ". " + (unlocked ? m.name.ToString() : "???").PadRight(32) + Loc.Get(completed ? "Cmd_StateCompleted" : unlocked ? "Cmd_StateOpen" : "Cmd_StateLocked"));
            }
            lines.Add(Loc.Get("Cmd_StartHint"));
            return lines.ToArray();
        }

        // select <company>: previews its colours and logo and lists its contracts; select none goes back to neutral
        private static string[] Select(CommandContext context)
        {
            Overworld world = World(context);
            if (context.rawArgs.Length == 0)
                return new[] { Loc.Get("Cmd_UsageSelect") };
            if (context.rawArgs.ToLowerInvariant() == "none")
            {
                world.Select(null);
                return new[] { Loc.Get("Cmd_SelectionCleared") };
            }
            Company company = world.FindCompany(context.rawArgs);
            if (company == null)
                return new[] { Loc.Format("Cmd_UnknownCompany", context.rawArgs) };
            world.Select(company);
            context.rawArgs = "";
            List<string> lines = new List<string>() { Loc.Format("Cmd_Connected", company.name) };
            lines.AddRange(ListMissions(context));
            return lines.ToArray();
        }

        // start <mission>: by its number in the selected company's list, or by id
        private static string[] Start(CommandContext context)
        {
            if (context.args.Length == 0)
                return new[] { Loc.Get("Cmd_UsageStart") };
            Overworld world = World(context);
            MissionDef def = world.FindMission(context.args[0]);
            if (def == null)
                return new[] { world.selectedCompany == null ? Loc.Get("Cmd_NoCompany") : Loc.Format("Cmd_NoMission", context.args[0]) };
            if (!context.saveManager.IsMissionUnlocked(def))
                return new[] { Loc.Get("Cmd_MissionLocked") };
            world.Select(CompanyTheme.companies.Find(c => c.id == def.companyId));
            context.currGame.currGameState.StartMission(def);
            return new[] { Loc.Format("Cmd_Starting", def.name) };
        }
    }
}
