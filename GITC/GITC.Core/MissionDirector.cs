using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Puts the pressure on during a mission: fires the mission's scripted events on their second by raising them on the
    // module queue, the same way modules talk to each other. The modules decide what to do with them.
    internal class MissionDirector
    {
        public Mission mission { get; set; }
        // Seconds since the mission started
        public float elapsedSeconds { get; set; }
        // Scripted events in firing order, and the next one due
        public List<MissionEvent> script { get; set; }
        private int nextScripted { get; set; }

        public MissionDirector(Mission mission)
        {
            this.mission = mission;
            script = new List<MissionEvent>(mission.def.events);
            // Stable for equal times: events on the same second fire in the order they were written
            List<MissionEvent> written = mission.def.events;
            script.Sort((a, b) => a.atSecond != b.atSecond ? a.atSecond.CompareTo(b.atSecond) : written.IndexOf(a).CompareTo(written.IndexOf(b)));
        }

        public void Update(float deltaSeconds)
        {
            elapsedSeconds += deltaSeconds;
            while (nextScripted < script.Count && script[nextScripted].atSecond <= elapsedSeconds)
            {
                Fire(script[nextScripted]);
                nextScripted++;
            }
        }

        private void Fire(MissionEvent missionEvent)
        {
            ModuleEvent moduleEvent = ToModuleEvent(missionEvent);
            if (moduleEvent == null)
                System.Diagnostics.Debug.WriteLine("MissionDirector: mission '" + mission.def.id + "' has an event the director can't fire: '" + missionEvent.type + "'");
            else
                mission.moduleManager.Raise(moduleEvent);
        }

        // Translates a mission event and its named arguments to the amount/tag a ModuleEvent carries; null if the type is unknown
        public static ModuleEvent ToModuleEvent(MissionEvent e)
        {
            if (!Enum.TryParse(e.type, out ModuleEventTypes type))
                return null;
            switch (type)
            {
                case ModuleEventTypes.command_required:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)e.NumberArg("seconds", 10f), e.Arg("command"));
                case ModuleEventTypes.maze_required:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)e.NumberArg("seconds"));
                case ModuleEventTypes.him_started:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)e.NumberArg("steps"));
                case ModuleEventTypes.vital_nudge:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)Math.Round(e.NumberArg("amount") / VitalsModel.NUDGEUNIT), e.Arg("vital"));
                case ModuleEventTypes.vital_drift:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)Math.Round(e.NumberArg("amount") / VitalsModel.DRIFTUNIT), e.Arg("vital"));
                case ModuleEventTypes.tim_message:
                    return new ModuleEvent(type, ModuleTypes.pm, 0, e.Arg("text"));
                case ModuleEventTypes.op_gain:
                case ModuleEventTypes.op_penalty:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)e.NumberArg("amount"), e.Arg("tag"));
                default:
                    return null;
            }
        }
    }
}
