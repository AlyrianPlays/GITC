using System.Collections.Generic;

namespace GITC.Core
{
    //TESTING, REMOVE AFTER: hidden commands for trying out content without playing up to it
    internal static class DebugCommands
    {
        public static void Register(CommandRegistry registry)
        {
            registry.handlers["mission"] = StartMission;
        }

        // mission <id>: starts any mission, unlocked or not. Without an id: lists the test missions.
        private static string[] StartMission(CommandContext context)
        {
            if (context.args.Length == 0)
            {
                List<string> lines = new List<string>() { "Usage: mission <id>" };
                foreach (MissionDef m in MissionCatalog.debugMissions)
                    lines.Add("  " + m.id.PadRight(14) + m.description);
                return lines.ToArray();
            }
            MissionDef def = MissionCatalog.Find(context.args[0]);
            if (def == null)
                return new[] { "No such mission: " + context.args[0] };
            context.currGame.currGameState.StartMission(def);
            return new string[0];
        }
    }
}
