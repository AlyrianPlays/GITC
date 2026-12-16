using Microsoft.Xna.Framework;
using System;

namespace GITC.Core
{
    //TESTING: plays a mission without a screen, the way one person would: one thing at a time, with time to react and type.
    // Shows that a mission can be won and roughly how hard it is. It is no substitute for playing (it never panics or misreads).
    internal class MissionBot
    {
        public GITCGame currGame { get; set; }
        public Mission mission { get; set; }
        // Seconds before it starts on something new, letters typed per second, seconds per maze step and per dial press
        public float reactSeconds { get; set; }
        public float lettersPerSecond { get; set; }
        public float stepSeconds { get; set; }
        // Share of maze steps that go wrong, 0-1
        public float mistakeRate { get; set; }

        public int commandsTyped { get; set; }
        public int mazesSolved { get { return Module<LVMModule>(ModuleTypes.lvm).mazesCompleted; } }
        public int deaths { get { return Module<FAVModule>(ModuleTypes.fav).deaths; } }
        public int segments { get { return Module<FAVModule>(ModuleTypes.fav).segmentsCompleted; } }

        // What it is doing now, and how long until the next key
        private string task { get; set; }
        private float waitSeconds { get; set; }
        private Random random { get; set; }

        public MissionBot(GITCGame currGame, MissionDef def, float reactSeconds, float lettersPerSecond, float stepSeconds, float mistakeRate, int seed)
        {
            this.currGame = currGame;
            this.reactSeconds = reactSeconds;
            this.lettersPerSecond = lettersPerSecond;
            this.stepSeconds = stepSeconds;
            this.mistakeRate = mistakeRate;
            random = new Random(seed);
            mission = new Mission(currGame, def);
            task = "";
        }

        private T Module<T>(ModuleTypes moduleType) where T : GameModule
        {
            return (T)mission.moduleManager.Get(moduleType);
        }

        // Plays until the mission ends and says how it went
        public string Play()
        {
            int frame = 0;
            while (mission.status == MissionStatus.running && frame < 60 * 60 * 10)
            {
                Think(1f / 60f);
                mission.Update(new GameTime(TimeSpan.FromSeconds(frame / 60.0), TimeSpan.FromSeconds(1.0 / 60.0)), currGame.currGameState.input);
                frame++;
            }
            return mission.status + " " + mission.operatorPoints + " OP at " + (frame / 60) + "s (trips " + segments + ", deaths " + deaths + ", mazes " + mazesSolved + ", typed " + commandsTyped + ")";
        }

        // True once the current job's next key is due; switching jobs costs the reaction time
        private bool Ready(string job, float dt, float firstWait)
        {
            if (task != job)
            {
                task = job;
                waitSeconds = reactSeconds + firstWait;
            }
            waitSeconds -= dt;
            return waitSeconds <= 0f;
        }

        private void Think(float dt)
        {
            TIMModule tim = Module<TIMModule>(ModuleTypes.tim);
            LVMModule lvm = Module<LVMModule>(ModuleTypes.lvm);
            HIMModule him = Module<HIMModule>(ModuleTypes.him);
            VMModule vm = Module<VMModule>(ModuleTypes.vm);
            FavWorld world = Module<FAVModule>(ModuleTypes.fav).world;

            // The dial locks everything else
            if (him.puzzle != null && !him.puzzle.isFinished)
            {
                if (him.puzzle.phase == HimPhases.input && Ready("him", dt, 0f))
                {
                    him.puzzle.Press(him.puzzle.sequence[him.puzzle.inputIndex]);
                    waitSeconds = stepSeconds * 2f;
                }
                return;
            }

            bool hasDesk = tim.challenges.Count > 0 || lvm.isChallengeActive;
            // Leaving the agent alone near a guard: hide first (one more key)
            if (hasDesk && !world.isHidden && !world.isAgentDown && world.isGrounded && NearestGuard(world) < 12f)
            {
                if (Ready("hide", dt, 0f))
                    world.ToggleHide();
                return;
            }

            if (tim.challenges.Count > 0)
            {
                string command = tim.challenges[0].command;
                if (Ready("type " + command, dt, command.Length / lettersPerSecond))
                {
                    tim.SubmitLine(command);
                    commandsTyped++;
                    task = "";
                }
                return;
            }
            if (lvm.isChallengeActive)
            {
                if (Ready("maze", dt, 0.5f))
                {
                    StepMaze(lvm);
                    waitSeconds = stepSeconds;
                }
                return;
            }
            // Calm the agent before the heart rate becomes a demand
            if (vm.isActive && !vm.model.isDead && vm.model.Get(Vitals.heart_rate).value > 98f && tim.elapsedSeconds - lastCalm > 9.0)
            {
                if (Ready("calm", dt, 4 / lettersPerSecond))
                {
                    tim.SubmitLine("calm");
                    lastCalm = tim.elapsedSeconds;
                    commandsTyped++;
                    task = "";
                }
                return;
            }
            if (Ready("walk", dt, 0f))
                Walk(world);
        }

        private double lastCalm { get; set; }

        private void StepMaze(LVMModule lvm)
        {
            int at = lvm.maze.solution.IndexOf(lvm.playerCell);
            Point next = lvm.maze.solution[Math.Min(at + 1, lvm.maze.solution.Count - 1)];
            bool mistake = random.NextDouble() < mistakeRate;
            foreach (int direction in new[] { MazeGenerator.NORTH, MazeGenerator.EAST, MazeGenerator.SOUTH, MazeGenerator.WEST })
            {
                Point cell = new Point(lvm.playerCell.X + MazeGenerator.OffsetX(direction), lvm.playerCell.Y + MazeGenerator.OffsetY(direction));
                if (mistake ? lvm.maze.IsOpen(lvm.playerCell, direction) && !lvm.maze.solutionSet.Contains(cell) : cell == next)
                {
                    lvm.TryMove(direction);
                    return;
                }
            }
        }

        // Distance in tiles to the closest guard on the agent's level
        private static float NearestGuard(FavWorld world)
        {
            float nearest = float.MaxValue;
            foreach (FavEnemy e in world.enemies)
                nearest = Math.Min(nearest, Math.Abs(e.position.X - world.agentPosition.X) / world.tileSize);
            return nearest;
        }

        // To the right: hide while a guard looks this way, jump what is in the way
        public static void Walk(FavWorld world)
        {
            if (world.isAgentDown)
                return;
            float tile = world.tileSize;
            bool threatened = false;
            foreach (FavEnemy e in world.enemies)
            {
                float ahead = (e.position.X - world.agentPosition.X) / tile;
                bool sameLevel = Math.Abs(e.position.Y + e.height - world.agentPosition.Y - world.agentHeight) < 2.5f * tile;
                bool looksHere = Math.Sign(-ahead) == e.facing;
                // Checks: it looks this way and is close enough to see, it is just ahead and may turn round, or it is brushing past
                // (touching a guard counts as being seen)
                if (sameLevel && (looksHere && Math.Abs(ahead) < e.def.sightRange + 1.5f || ahead > 0f && ahead < 2.5f || Math.Abs(ahead) < 1.3f))
                    threatened = true;
            }
            if (world.isGrounded && threatened != world.isHidden)
            {
                world.ToggleHide();
                return;
            }
            if (world.isHidden)
                return;

            world.moveDirection = 1;
            int feet = (int)Math.Floor((world.agentPosition.Y + world.agentHeight - 1f) / tile);
            int right = (int)Math.Floor((world.agentPosition.X + world.agentWidth) / tile + 0.35f);
            bool blocked = world.IsSolid(right, feet) && world.BarrierAt(right, feet) == null;
            bool hole = !world.IsSolid(right, feet + 1) && !world.IsSolid(right, feet + 2) && !world.IsSolid(right, feet + 3);
            if (world.isGrounded && (blocked || hole || world.Tile(right, feet) == '^'))
                world.jumpRequested = true;
        }
    }
}
