using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Handlers for the commands that ship with the TIM. Names match Content/Data/commands.json and the Commands enum.
    internal static class BuiltinCommands
    {
        public static void Register(CommandRegistry registry)
        {
            registry.handlers[Commands.echo.ToString()] = Echo;
            registry.handlers[Commands.help.ToString()] = Help;
            registry.handlers[Commands.clear.ToString()] = Clear;
            registry.handlers[Commands.listdir.ToString()] = ListDir;
            registry.handlers[Commands.changedir.ToString()] = ChangeDir;
            registry.handlers[Commands.read.ToString()] = Read;
            registry.handlers[Commands.whispers.ToString()] = Whispers;
            registry.handlers[Commands.whoami.ToString()] = WhoAmI;
        }

        // Hidden example commands (T-11.5). The text is a placeholder until the story content is written.
        private static string[] Whispers(CommandContext context)
        {
            return new[] { Loc.Get("Cmd_Whispers") };
        }

        private static string[] WhoAmI(CommandContext context)
        {
            return new[] { Loc.Get("Cmd_WhoAmI1"), Loc.Get("Cmd_WhoAmI2") };
        }

        // echo <text>: prints the text back
        private static string[] Echo(CommandContext context)
        {
            return new[] { context.rawArgs };
        }

        // help: the commands usable here (right scope, requirements met), without hidden ones that are still undiscovered
        // help <module>: what a module is for and its keys. help <command>: one command.
        private static string[] Help(CommandContext context)
        {
            if (context.args.Length > 0)
                return HelpTopic(context, context.args[0]);
            List<string> lines = new List<string>();
            foreach (CommandDef def in context.registry.defs)
            {
                if (!context.registry.IsListed(def, context.saveManager) || !context.registry.IsAvailable(def, context.scope, context.saveManager))
                    continue;
                lines.Add(def.name.PadRight(12) + def.description);
            }
            lines.Sort(StringComparer.OrdinalIgnoreCase);
            lines.Add(Loc.Get("Help_Topics"));
            return lines.ToArray();
        }

        private static string[] HelpTopic(CommandContext context, string topic)
        {
            if (Enum.TryParse(topic, true, out ModuleTypes module) && Enum.IsDefined(module) && !int.TryParse(topic, out _))
                return Loc.Get("Help_" + module).Split('\n');
            CommandDef def = context.registry.Find(topic);
            // A command the player can't use or doesn't know about yet is not confirmed to exist
            if (def == null || !context.registry.IsListed(def, context.saveManager) || !context.registry.IsAvailable(def, context.scope, context.saveManager))
                return new[] { Loc.Format("Cmd_NotFound", topic) };
            List<string> lines = new List<string>() { def.name.PadRight(12) + def.description };
            if (def.aliases.Count > 0)
                lines.Add(Loc.Format("Help_Aliases", string.Join(", ", def.aliases)));
            return lines.ToArray();
        }

        // listdir [path]: directories (with a trailing /) then files
        private static string[] ListDir(CommandContext context)
        {
            List<string> entries = context.fileSystem.List(context.rawArgs);
            if (entries == null)
                return new[] { Loc.Format("Cmd_NoDir", context.rawArgs) };
            return entries.Count == 0 ? new[] { Loc.Get("Cmd_EmptyDir") } : entries.ToArray();
        }

        // changedir [path]: moves and prints the new path; with no path just prints where you are
        private static string[] ChangeDir(CommandContext context)
        {
            if (!context.fileSystem.ChangeDir(context.rawArgs))
                return new[] { Loc.Format("Cmd_NoDir", context.rawArgs) };
            return new[] { context.fileSystem.CurrentPath };
        }

        // read <file>: prints a text file
        private static string[] Read(CommandContext context)
        {
            if (context.rawArgs.Length == 0)
                return new[] { Loc.Get("Cmd_UsageRead") };
            List<string> text = context.fileSystem.Read(context.rawArgs);
            if (text == null)
                return new[] { Loc.Format("Cmd_NoFile", context.rawArgs) };
            return text.ToArray();
        }

        // clear: empties the console history
        private static string[] Clear(CommandContext context)
        {
            context.tim.ClearHistory();
            return new string[0];
        }
    }
}
