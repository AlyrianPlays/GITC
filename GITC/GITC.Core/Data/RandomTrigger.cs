using System.Collections.Generic;

namespace GITC.Core
{
    // "Every 45 to 90 seconds": a module's random events inside a mission, so authors don't have to script every beat.
    // The wait only counts while the module is free, so a new request never lands on top of an unfinished one.
    internal class RandomTrigger
    {
        public float minIntervalSeconds { get; set; }
        // Below the minimum (or 0) = always exactly the minimum
        public float maxIntervalSeconds { get; set; }
        // Wait before the first one; 0 = a normal interval
        public float firstAfterSeconds { get; set; }
        // Time the player gets to answer a command or a maze; 0 = the module's default
        public int seconds { get; set; }
        // tim: one of these is asked for each time
        public List<string> commands { get; set; }
        // Any module: one of these fires each time (atSecond is ignored). Not needed for lvm (a maze) and him (a takeover).
        public List<MissionEvent> events { get; set; }

        public RandomTrigger()
        {
            commands = new List<string>();
            events = new List<MissionEvent>();
        }
    }
}
