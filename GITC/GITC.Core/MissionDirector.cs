using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Puts the pressure on during a mission: fires the mission's scripted events on their second by raising them on the
    // module queue, the same way modules talk to each other. The modules decide what to do with them.
    // Modules with a RandomTrigger also get random events, spaced by its interval.
    internal class MissionDirector
    {
        // A module's random events: what can fire and how long until the next one
        private class RandomSource
        {
            public ModuleTypes module { get; set; }
            public RandomTrigger trigger { get; set; }
            public float waitSeconds { get; set; }
        }

        // No random event in the last seconds of a mission: there would be no time to answer it
        public const float QUIETENDSECONDS = 5f;

        public Mission mission { get; set; }
        // Seconds since the mission started
        public float elapsedSeconds { get; set; }
        // Scripted events in firing order, and the next one due
        public List<MissionEvent> script { get; set; }
        private int nextScripted { get; set; }
        private List<RandomSource> randomSources { get; set; }
        private Random random { get; set; }

        public MissionDirector(Mission mission)
        {
            this.mission = mission;
            script = new List<MissionEvent>(mission.def.events);
            // Stable for equal times: events on the same second fire in the order they were written
            List<MissionEvent> written = mission.def.events;
            script.Sort((a, b) => a.atSecond != b.atSecond ? a.atSecond.CompareTo(b.atSecond) : written.IndexOf(a).CompareTo(written.IndexOf(b)));

            random = mission.def.seed == 0 ? new Random() : new Random(mission.def.seed);
            randomSources = new List<RandomSource>();
            foreach (ModuleTypes m in Enum.GetValues(typeof(ModuleTypes)))
            {
                RandomTrigger trigger = TriggerFor(m);
                if (trigger == null || trigger.minIntervalSeconds <= 0f || !mission.def.HasModule(m))
                    continue;
                RandomSource source = new RandomSource() { module = m, trigger = trigger };
                source.waitSeconds = trigger.firstAfterSeconds > 0f ? trigger.firstAfterSeconds : NextInterval(source);
                randomSources.Add(source);
            }
        }

        // ModuleConfig.random, or the interval in the HIM's own settings
        private RandomTrigger TriggerFor(ModuleTypes moduleType)
        {
            ModuleConfig config = mission.def.ConfigFor(moduleType);
            if (config?.random != null)
                return config.random;
            if (moduleType == ModuleTypes.him && config?.him != null && config.him.minIntervalSeconds > 0f)
                return new RandomTrigger() { minIntervalSeconds = config.him.minIntervalSeconds, maxIntervalSeconds = config.him.maxIntervalSeconds };
            return null;
        }

        private float NextInterval(RandomSource source)
        {
            float min = source.trigger.minIntervalSeconds;
            float max = Math.Max(min, source.trigger.maxIntervalSeconds);
            // A company that leans on this module gets its events more often
            return (min + (float)random.NextDouble() * (max - min)) / mission.def.WeightFor(source.module);
        }

        // Still dealing with the last request (or, for the vitals, already in trouble)
        private bool IsBusy(ModuleTypes moduleType)
        {
            switch (mission.moduleManager.Get(moduleType))
            {
                case TIMModule tim:
                    return tim.challenges.Count > 0;
                case LVMModule lvm:
                    return lvm.isChallengeActive;
                case HIMModule him:
                    return him.isPuzzleActive;
                case VMModule vm:
                    return vm.model.isDead || vm.model.vitals.Exists(v => v.isCritical);
                default:
                    return false;
            }
        }

        //TESTING: what is coming up, for DebugOverlay
        public List<string> DescribeWaits()
        {
            List<string> waits = new List<string>();
            if (nextScripted < script.Count)
                waits.Add("next " + script[nextScripted].type + " " + (script[nextScripted].atSecond - elapsedSeconds).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            foreach (RandomSource source in randomSources)
                waits.Add("random " + source.module + " " + source.waitSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + (IsBusy(source.module) ? " (busy)" : ""));
            return waits;
        }

        private void UpdateRandom(float deltaSeconds)
        {
            foreach (RandomSource source in randomSources)
            {
                if (IsBusy(source.module))
                    continue;
                source.waitSeconds -= deltaSeconds;
                if (source.waitSeconds > 0f)
                    continue;
                source.waitSeconds = NextInterval(source);
                if (mission.timeRemaining < QUIETENDSECONDS)
                    continue;
                MissionEvent picked = PickEvent(source);
                if (picked != null)
                    Fire(picked);
            }
        }

        // One of the trigger's events, or the module's natural one
        private MissionEvent PickEvent(RandomSource source)
        {
            RandomTrigger trigger = source.trigger;
            if (trigger.events.Count > 0)
                return trigger.events[random.Next(trigger.events.Count)];
            MissionEvent natural = new MissionEvent();
            if (trigger.seconds > 0)
                natural.args["seconds"] = trigger.seconds.ToString();
            switch (source.module)
            {
                case ModuleTypes.tim:
                    if (trigger.commands.Count == 0)
                        return null;
                    natural.type = ModuleEventTypes.command_required.ToString();
                    natural.args["command"] = trigger.commands[random.Next(trigger.commands.Count)];
                    return natural;
                case ModuleTypes.lvm:
                    natural.type = ModuleEventTypes.maze_required.ToString();
                    return natural;
                case ModuleTypes.him:
                    natural.type = ModuleEventTypes.him_started.ToString();
                    return natural;
                default:
                    return null;
            }
        }

        public void Update(float deltaSeconds)
        {
            elapsedSeconds += deltaSeconds;
            while (nextScripted < script.Count && script[nextScripted].atSecond <= elapsedSeconds)
            {
                Fire(script[nextScripted]);
                nextScripted++;
            }
            UpdateRandom(deltaSeconds);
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
                    return new ModuleEvent(type, ModuleTypes.pm, 0, e.TextArg("text"));
                case ModuleEventTypes.op_gain:
                case ModuleEventTypes.op_penalty:
                    return new ModuleEvent(type, ModuleTypes.pm, (int)e.NumberArg("amount"), e.Arg("tag"));
                default:
                    return null;
            }
        }
    }
}
