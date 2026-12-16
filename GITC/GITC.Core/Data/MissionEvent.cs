using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    // A scripted beat inside a mission, fired by MissionDirector
    internal class MissionEvent
    {
        public float atSecond { get; set; }
        // A ModuleEventTypes name: command_required, maze_required, him_started, vital_nudge, vital_drift, tim_message, op_gain, op_penalty
        public string type { get; set; }
        // Arguments by name, which ones depend on the type (see docs/DATA_FORMATS.md): command, seconds, steps, vital, amount, text, tag
        [JsonConverter(typeof(LooseStringMapConverter))]
        public Dictionary<string, string> args { get; set; }

        public MissionEvent()
        {
            args = new Dictionary<string, string>();
        }

        public string Arg(string name)
        {
            return args.TryGetValue(name, out string value) ? value : "";
        }

        // Text the player reads: the current language's version, else English, else the plain text
        public string TextArg(string name)
        {
            if (args.TryGetValue(name + "." + Loc.language, out string own) || args.TryGetValue(name + "." + Loc.FALLBACKLANGUAGE, out own))
                return own;
            return Arg(name);
        }

        public float NumberArg(string name, float fallback = 0f)
        {
            return float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }
    }
}
