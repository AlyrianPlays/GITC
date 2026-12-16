using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // One running level: the clock, the Operator Points, and the modules.
    // A mission is won by reaching the end of its time with OPs left, lost when OPs reach zero.
    internal class Mission
    {
        public GITCGame currGame { get; set; }
        public MissionDef def { get; set; }
        public ModuleManager moduleManager { get; set; }
        // Fires the mission's scripted (and random) events
        public MissionDirector director { get; set; }
        public MissionStatus status { get; set; }
        // Border colour and logo for the mission's company (neutral if the company is unknown)
        public CompanyTheme theme { get; set; }
        // Seconds left on the clock (counts down while the mission is running)
        public float timeRemaining { get; set; }
        public int operatorPoints { get; set; }
        //Deprecated: replaced by defaultPenalties (T-9.3)
        //// OP cost of a missed command challenge unless the mission's penalties say otherwise
        //public const int DEFAULTCOMMANDPENALTY = 10;
        // Penalties the mission itself charges, by name. A mission overrides any of these, or the tag of any op_penalty event
        // (wrong_turn, maze_timeout, him_failed, fav_death, fav_spotted), in MissionDef.penalties. Table: docs/DATA_FORMATS.md.
        public static readonly Dictionary<string, int> defaultPenalties = new Dictionary<string, int>()
        {
            { "command_failed", 10 },
            { "vm_death", 10 }
        };
        // OPs cannot be gained above the starting amount
        public int maxOperatorPoints { get; set; }

        public Mission(GITCGame currGame, MissionDef def)
        {
            this.currGame = currGame;
            this.def = def;
            timeRemaining = def.durationSeconds;
            operatorPoints = def.startingOps;
            maxOperatorPoints = def.startingOps;
            status = MissionStatus.running;
            theme = CompanyTheme.FromCompany(def.companyId);

            moduleManager = new ModuleManager(currGame, def);
            moduleManager.eventHandler = HandleEvent;
            moduleManager.AddModule(new PMModule(currGame, this));
            director = new MissionDirector(this);
        }

        // Frozen once the mission has ended; call from the play state only (pause simply stops calling it)
        public void Update(GameTime gameTime, InputManager input)
        {
            if (status != MissionStatus.running)
                return;

            timeRemaining = Math.Max(0f, timeRemaining - (float)gameTime.ElapsedGameTime.TotalSeconds);

            director.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

            // Modules run and their events are delivered to HandleEvent during this call
            moduleManager.Update(gameTime, input);

            // Checks: losing takes priority, so zero OPs on the last frame is still a loss
            if (operatorPoints <= 0)
                status = MissionStatus.lost;
            else if (timeRemaining <= 0f)
                status = MissionStatus.won;
        }

        // What a named failure costs in this mission: its own override, then the given default
        public int PenaltyFor(string name, int defaultAmount)
        {
            return !string.IsNullOrEmpty(name) && def.penalties.TryGetValue(name, out int custom) ? custom : defaultAmount;
        }

        private void Charge(string name, int defaultAmount)
        {
            int before = operatorPoints;
            operatorPoints = Math.Max(0, operatorPoints - PenaltyFor(name, defaultAmount));
            if (operatorPoints < before)
                currGame.postProcess?.Trigger(ScreenEffects.red_pulse);
        }

        // Every Operator Point change of the mission happens here
        private void HandleEvent(ModuleEvent moduleEvent)
        {
            currGame.audio?.PlayEvent(moduleEvent);
            currGame.postProcess?.OnEvent(moduleEvent);
            switch (moduleEvent.type)
            {
                case ModuleEventTypes.op_penalty:
                    Charge(moduleEvent.tag, moduleEvent.amount);
                    break;
                case ModuleEventTypes.command_failed:
                    // A command challenge ran out of time (raised by the TIM)
                    Charge("command_failed", defaultPenalties["command_failed"]);
                    break;
                case ModuleEventTypes.agent_died:
                    // The FAV charges for its own deaths (op_penalty, fav_death). A death caused by the vitals fails both modules,
                    // so it costs the VM failure and, if a field session was running, the FAV failure on top.
                    if (moduleEvent.source != ModuleTypes.vm)
                        break;
                    Charge("vm_death", defaultPenalties["vm_death"]);
                    if (moduleManager.Get(ModuleTypes.fav) is FAVModule fav && fav.isActive)
                        Charge("fav_death", fav.world.level.deathPenalty);
                    break;
                case ModuleEventTypes.op_gain:
                    operatorPoints = Math.Min(maxOperatorPoints, operatorPoints + moduleEvent.amount);
                    break;
                default:
                    break;
            }
        }
    }
}
