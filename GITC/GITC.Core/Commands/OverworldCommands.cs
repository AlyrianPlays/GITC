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
                lines.Add((c.name + (c.isPrior ? " (prior)" : "")).PadRight(20) + (missions.Count == 0 ? "no open contracts" : done + "/" + missions.Count + " contracts completed"));
            }
            lines.Add("Type select <company> to work for one.");
            return lines.ToArray();
        }

        // missions [company]: the contracts of a company (the selected one by default)
        private static string[] ListMissions(CommandContext context)
        {
            Overworld world = World(context);
            Company company = context.rawArgs.Length > 0 ? world.FindCompany(context.rawArgs) : world.selectedCompany;
            if (company == null)
                return new[] { context.rawArgs.Length > 0 ? "Unknown company: " + context.rawArgs : "No company selected. Type companies for the list." };
            List<MissionDef> missions = MissionCatalog.ForCompany(company.id);
            if (missions.Count == 0)
                return new[] { company.name + " has no open contracts." };
            List<string> lines = new List<string>();
            for (int i = 0; i < missions.Count; i++)
            {
                MissionDef m = missions[i];
                string state = context.saveManager.IsMissionCompleted(m.id) ? "completed" : context.saveManager.IsMissionUnlocked(m) ? "open" : "locked";
                lines.Add((i + 1) + ". " + (state == "locked" ? "???" : m.name).PadRight(28) + state);
            }
            lines.Add("Type start <number> to take one.");
            return lines.ToArray();
        }

        // select <company>: previews its colours and logo and lists its contracts; select none goes back to neutral
        private static string[] Select(CommandContext context)
        {
            Overworld world = World(context);
            if (context.rawArgs.Length == 0)
                return new[] { "Usage: select <company>" };
            if (context.rawArgs.ToLowerInvariant() == "none")
            {
                world.Select(null);
                return new[] { "Selection cleared." };
            }
            Company company = world.FindCompany(context.rawArgs);
            if (company == null)
                return new[] { "Unknown company: " + context.rawArgs };
            world.Select(company);
            context.rawArgs = "";
            List<string> lines = new List<string>() { "Connected to " + company.name + "." };
            lines.AddRange(ListMissions(context));
            return lines.ToArray();
        }

        // start <mission>: by its number in the selected company's list, or by id
        private static string[] Start(CommandContext context)
        {
            if (context.args.Length == 0)
                return new[] { "Usage: start <mission>" };
            Overworld world = World(context);
            MissionDef def = world.FindMission(context.args[0]);
            if (def == null)
                return new[] { world.selectedCompany == null ? "No company selected. Type companies for the list." : "No such mission: " + context.args[0] };
            if (!context.saveManager.IsMissionUnlocked(def))
                return new[] { "That contract is locked. Complete the earlier ones first." };
            world.Select(CompanyTheme.companies.Find(c => c.id == def.companyId));
            context.currGame.currGameState.StartMission(def);
            return new[] { "Starting " + def.name + "." };
        }
    }
}
