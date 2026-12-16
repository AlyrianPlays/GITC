using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Hardware Interface Module: a him_started event (amount = sequence length, 0 = config) takes the controls away from every other
    // module until the "simon says" puzzle on the dial is solved or failed. The other modules keep running underneath.
    // Failing raises op_penalty; both outcomes raise him_ended (tag success / failed) and give the controls back.
    internal class HIMModule : GameModule
    {
        public HimConfig config { get; set; }
        // Null while the dial is idle
        public HimPuzzle puzzle { get; set; }
        public int puzzlesSolved { get; set; }
        public int puzzlesFailed { get; set; }
        // Colour wash over the dial after a puzzle, counting down from FLASHSECONDS
        private float flashSeconds { get; set; }
        private bool flashGood { get; set; }
        private double elapsedSeconds { get; set; }

        public const float FLASHSECONDS = 0.6f;
        // Registry key of the generated dial mask (white where the dial art has a button)
        public const string MASKKEY = "him_dial_mask";

        // Button colours and the key hints drawn on them, indexed by HimQuadrants
        private static readonly Color[] quadrantColors = { new Color(0, 168, 0), new Color(216, 40, 0), new Color(252, 188, 60), new Color(0, 112, 236) };
        private static readonly string[] quadrantHints = { "1 ^", "2 >", "3 <", "4 v" };
        private static readonly KeyBinds[] quadrantBinds = { KeyBinds.him_up_left, KeyBinds.him_up_right, KeyBinds.him_down_left, KeyBinds.him_down_right };
        private static readonly Keys[] quadrantNumbers = { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };

        public HIMModule(GITCGame currGame, HimConfig config) : base(currGame, ModuleTypes.him, Rectangle.Union(HudLayout.HIMStatus, HudLayout.HIMDial))
        {
            this.config = config ?? new HimConfig();
            // It takes over by itself; the player never selects it
            isFocusable = false;
        }

        public bool isPuzzleActive
        {
            get { return puzzle != null; }
        }

        // The quarter of the dial a quadrant covers
        public static Rectangle QuadrantArea(HimQuadrants quadrant)
        {
            Rectangle dial = HudLayout.HIMDial;
            int column = (int)quadrant % 2;
            int row = (int)quadrant / 2;
            return new Rectangle(dial.X + column * dial.Width / 2, dial.Y + row * dial.Height / 2, dial.Width / 2, dial.Height / 2);
        }

        // Ignored while a puzzle is already running. steps <= 0 uses the config's sequence length.
        public void StartPuzzle(int steps)
        {
            if (isPuzzleActive)
                return;
            HimConfig puzzleConfig = config;
            if (steps > 0)
                puzzleConfig = new HimConfig()
                {
                    sequenceLength = steps,
                    stepMilliseconds = config.stepMilliseconds,
                    inputTimeoutSeconds = config.inputTimeoutSeconds,
                    allowReplay = config.allowReplay,
                    failPenalty = config.failPenalty,
                    seed = config.seed
                };
            puzzle = new HimPuzzle(puzzleConfig);
            puzzle.onTone = q => currGame.audio?.Play("him_tone_" + ((int)q + 1));
            flashSeconds = 0f;
            if (manager != null)
                manager.inputLocked = true;
        }

        public override void OnEvent(ModuleEvent moduleEvent)
        {
            if (moduleEvent.type == ModuleEventTypes.him_started)
                StartPuzzle(moduleEvent.amount);
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            elapsedSeconds += dt;
            flashSeconds = Math.Max(0f, flashSeconds - dt);
            if (!isPuzzleActive)
                return;
            puzzle.Update(dt);
            if (puzzle.isFinished)
                EndPuzzle();
        }

        private void EndPuzzle()
        {
            bool solved = puzzle.phase == HimPhases.success;
            if (solved)
                puzzlesSolved++;
            else
            {
                puzzlesFailed++;
                Raise(new ModuleEvent(ModuleEventTypes.op_penalty, ModuleTypes.him, config.failPenalty, "him_failed"));
            }
            puzzle = null;
            flashGood = solved;
            flashSeconds = FLASHSECONDS;
            if (manager != null)
                manager.inputLocked = false;
            Raise(new ModuleEvent(ModuleEventTypes.him_ended, ModuleTypes.him, 0, solved ? "success" : "failed"));
        }

        // Called by ModuleManager instead of the focused module while the controls are locked
        public override void HandleInput(InputManager input)
        {
            if (!isPuzzleActive)
                return;
            if (input.Pressed(KeyBinds.him_replay))
                puzzle.Replay();
            foreach (HimQuadrants q in Enum.GetValues(typeof(HimQuadrants)))
                if (input.Pressed(quadrantBinds[(int)q]) || input.KeyPressed(quadrantNumbers[(int)q]) || input.MouseClicked(QuadrantArea(q)))
                    puzzle.Press(q);
        }

        // The dial's button shapes, cut out of HUD.png once: the buttons are the light grey part of the art
        private Texture2D DialMask()
        {
            Dictionary<string, Texture2D> textures = currGame._content.textures;
            if (textures.TryGetValue(MASKKEY, out Texture2D mask))
                return mask;
            Rectangle dial = HudLayout.HIMDial;
            Color[] art = new Color[dial.Width * dial.Height];
            Texture2D hud = currGame._content.GetTexture("hud");
            // The placeholder texture is too small to cut from: fall back to plain rectangles
            if (hud.Width >= dial.Right && hud.Height >= dial.Bottom)
                hud.GetData(0, dial, art, 0, art.Length);
            else
                Array.Fill(art, Color.White);
            for (int i = 0; i < art.Length; i++)
                art[i] = art[i].R > 150 ? Color.White : Color.Transparent;
            mask = new Texture2D(currGame.GraphicsDevice, dial.Width, dial.Height);
            mask.SetData(art);
            textures[MASKKEY] = mask;
            return mask;
        }

        private void DrawQuadrant(SpriteBatch spriteBatch, HimQuadrants quadrant, Color color)
        {
            Rectangle area = QuadrantArea(quadrant);
            Rectangle source = new Rectangle(area.X - HudLayout.HIMDial.X, area.Y - HudLayout.HIMDial.Y, area.Width, area.Height);
            spriteBatch.Draw(DialMask(), area, source, color);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // Idle: the dial art is left as it is, apart from the short result flash
            if (!isPuzzleActive)
            {
                if (flashSeconds > 0f)
                    foreach (HimQuadrants q in Enum.GetValues(typeof(HimQuadrants)))
                        DrawQuadrant(spriteBatch, q, (flashGood ? Color.Lime : Color.Red) * (flashSeconds / FLASHSECONDS));
                return;
            }

            SpriteFont font = currGame._content.GetFont(ContentRegistry.DEFAULTFONT);
            foreach (HimQuadrants q in Enum.GetValues(typeof(HimQuadrants)))
            {
                bool lit = puzzle.litQuadrant == q;
                Color color = quadrantColors[(int)q];
                DrawQuadrant(spriteBatch, q, lit ? Color.Lerp(color, Color.White, 0.35f) : Color.Lerp(color, Color.Black, 0.7f));
                Vector2 size = font.MeasureString(quadrantHints[(int)q]) * 2f;
                Rectangle area = QuadrantArea(q);
                spriteBatch.DrawString(font, quadrantHints[(int)q], new Vector2((int)(area.Center.X - size.X / 2f), (int)(area.Center.Y - size.Y / 2f)),
                                       lit ? Color.Black : Color.White * 0.6f, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
            }

            // Status above the dial: what to do, and how long is left to do it
            bool watching = puzzle.phase == HimPhases.playback;
            bool urgent = !watching && puzzle.timeRemaining <= 3f && (int)(elapsedSeconds * 4) % 2 == 0;
            spriteBatch.Draw(currGame._content.pixel, HudLayout.HIMStatus, Color.Black);
            //TODO: localize
            string title = "INTERFACE LOCKED";
            string status = watching ? "WATCH THE DIAL" : "REPEAT " + puzzle.inputIndex + "/" + puzzle.sequence.Count + "  " + (int)Math.Ceiling(puzzle.timeRemaining) + "s";
            spriteBatch.DrawString(font, title, new Vector2(HudLayout.HIMStatus.X + 16, HudLayout.HIMStatus.Y + 8), Color.Red);
            spriteBatch.DrawString(font, status, new Vector2(HudLayout.HIMStatus.X + 16, HudLayout.HIMStatus.Y + 24), urgent ? Color.Red : Color.Gold);
            if (config.allowReplay && !watching)
                spriteBatch.DrawString(font, "R: SHOW AGAIN", new Vector2(HudLayout.HIMStatus.X + 16, HudLayout.HIMStatus.Y + 40), Color.Gray);
        }
    }
}
