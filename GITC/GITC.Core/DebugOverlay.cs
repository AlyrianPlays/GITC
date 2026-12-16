using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace GITC.Core
{
    //TESTING, REMOVE AFTER: F12 shows what the game is doing, in the empty part of the HUD between the pills and the dial.
    // F12 again adds the outlines of the HUD regions, once more turns it all off.
    internal class DebugOverlay
    {
        public GITCGame currGame { get; set; }
        // 0 off, 1 numbers, 2 numbers and outlines
        public int level { get; set; }

        public static readonly Rectangle area = new Rectangle(1656, 200, 260, 424);
        private const int MARGIN = 4;
        private const int EVENTLINES = 7;

        private int framesDrawn { get; set; }
        private double countedSince { get; set; }
        private int fps { get; set; }

        public DebugOverlay(GITCGame currGame)
        {
            this.currGame = currGame;
            level = Environment.GetEnvironmentVariable("GITC_HUDDEBUG") == "1" ? 2 : 0;
        }

        public bool showsOutlines { get { return level == 2; } }

        public void Update(InputManager input)
        {
            if (input.KeyPressed(Keys.F12))
                level = (level + 1) % 3;
        }

        private static string Number(float value, string format = "0.0")
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private List<string> Lines()
        {
            GameState state = currGame.currGameState;
            List<string> lines = new List<string>();
            lines.Add("FPS " + fps + "  " + state.currentGameState + "  save " + (state.saveManager.isDirty ? "due" : "ok"));
            Mission mission = state.currMission;
            if (mission == null)
                return lines;

            ModuleManager manager = mission.moduleManager;
            lines.Add(mission.def.id);
            lines.Add(mission.status + "  " + Number(mission.timeRemaining) + " s left  " + mission.operatorPoints + " OP");
            lines.Add("focus " + manager.focusedModule + (manager.inputLocked ? "  LOCKED by him" : ""));
            lines.Add("");

            if (manager.Get(ModuleTypes.vm) is VMModule vm && vm.isActive)
                foreach (Vital v in vm.model.vitals)
                    lines.Add(v.type.ToString().PadRight(12) + Number(v.value).PadLeft(6) + Number(v.drift, "+0.00;-0.00;0").PadLeft(6) + (v.isCritical ? " " + Number(v.outOfRangeSeconds) + "s" : ""));
            if (manager.Get(ModuleTypes.fav) is FAVModule fav && fav.isActive)
            {
                float alert = 0f;
                foreach (FavEnemy e in fav.world.enemies)
                    alert = Math.Max(alert, e.alert);
                lines.Add("agent x " + Number(fav.world.agentPosition.X / fav.world.tileSize) + "  alert " + Number(alert, "0.00"));
            }
            if (manager.Get(ModuleTypes.tim) is TIMModule tim)
                foreach (CommandChallenge c in tim.challenges)
                    lines.Add("type '" + c.command + "' " + Number(c.remaining));
            if (manager.Get(ModuleTypes.lvm) is LVMModule lvm && lvm.isChallengeActive)
                lines.Add("maze " + lvm.maze.width + "x" + lvm.maze.height + "  " + Number(lvm.timeRemaining));
            // The answer, so a long sequence can be tested without memorising it
            if (manager.Get(ModuleTypes.him) is HIMModule him && him.puzzle != null)
                lines.Add("dial " + string.Join(" ", him.puzzle.sequence.ConvertAll(q => ((int)q + 1).ToString())) + "  " + him.puzzle.phase);
            lines.Add("");

            foreach (string wait in mission.director.DescribeWaits())
                lines.Add(wait);
            // The queue is empty again by the time anything is drawn, so this is what went through it, newest first
            lines.Add("events (" + manager.events.Count + " waiting)");
            for (int i = manager.recentEvents.Count - 1; i >= Math.Max(0, manager.recentEvents.Count - EVENTLINES); i--)
            {
                (ModuleEvent e, int count) = manager.recentEvents[i];
                lines.Add((count > 1 ? count + "x " : "") + e.source + " " + e.type + " " + e.amount + " " + e.tag);
            }
            return lines;
        }

        // Call with no SpriteBatch open
        public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
        {
            if (level == 0)
                return;
            // Frames really drawn, counted over half a second
            framesDrawn++;
            double now = gameTime.TotalGameTime.TotalSeconds;
            if (now - countedSince >= 0.5)
            {
                fps = (int)Math.Round(framesDrawn / (now - countedSince));
                framesDrawn = 0;
                countedSince = now;
            }

            SpriteFont font = currGame._content.GetFont(ContentRegistry.MODULEFONT);
            int columns = (int)((area.Width - 2 * MARGIN) / font.MeasureString("H").X);
            int rows = (area.Height - 2 * MARGIN) / font.LineSpacing;
            List<string> lines = Lines();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(currGame._content.pixel, area, Color.Black * 0.85f);
            for (int i = 0; i < Math.Min(rows, lines.Count); i++)
                spriteBatch.DrawString(font, lines[i].Length > columns ? lines[i].Substring(0, columns) : lines[i], new Vector2(area.X + MARGIN, area.Y + MARGIN + i * font.LineSpacing), Color.White);
            spriteBatch.End();
        }
    }
}
