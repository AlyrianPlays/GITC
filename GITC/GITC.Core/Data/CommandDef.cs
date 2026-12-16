using System.Collections.Generic;

namespace GITC.Core
{
    // A TIM command described in Content/Data/commands.json. Behaviour is attached in code by name (see T-5.3).
    internal class CommandDef
    {
        public string name { get; set; }
        public List<string> aliases { get; set; }
        public LocalizedText description { get; set; }
        // Hidden commands are left out of `help` until discovered (the first successful use)
        public bool hidden { get; set; }
        // Test commands: never count as a discovery
        public bool isDebug { get; set; }
        // Where it works: anywhere, mission, overworld
        public string scope { get; set; }
        // Seconds before the command can be used again (0 = no cooldown)
        public float cooldownSeconds { get; set; }
        // Save flags/secrets that must be set before the command is available
        public List<string> requires { get; set; }

        // Entry in SaveData.discoveredSecrets once a hidden command has been used
        public string secretName { get { return "command_" + name; } }

        public CommandDef()
        {
            aliases = new List<string>();
            requires = new List<string>();
            scope = "anywhere";
        }
    }
}
