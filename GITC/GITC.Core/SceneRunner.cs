using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Plays a SceneDef over the main screen area: lines are typed out one after another as a growing transcript.
    // Enter (or a click) finishes the line being typed, then moves on; Esc skips the rest of the scene.
    // A line's setFlag is saved when the line appears, and skipped lines still set theirs, so skipping never loses progress.
    internal class SceneRunner
    {
        public GITCGame currGame { get; set; }
        // Null while no scene is playing
        public SceneDef scene { get; set; }
        public int lineIndex { get; set; }
        // Letters of the current line already typed
        public float typedChars { get; set; }
        // What happens when the scene (and any that follow it) is over
        public Action onFinished { get; set; }
        private float delaySeconds { get; set; }
        private double elapsedSeconds { get; set; }

        public const float CHARSPERSECOND = 45f;
        private const int MARGIN = 48;
        private const float TEXTSCALE = 2f;
        private const int PORTRAITSIZE = 256;

        public SceneRunner(GITCGame currGame)
        {
            this.currGame = currGame;
        }

        public bool isPlaying { get { return scene != null; } }

        private SceneLine currLine { get { return scene.lines[lineIndex]; } }
        private string currText { get { return currLine.text.ToString(); } }

        private SaveManager saveManager { get { return currGame.currGameState.saveManager; } }

        // Loads Content/Data/scenes/<id>.json. A missing or empty scene is skipped: onFinished runs straight away.
        public void Play(string sceneId, Action onFinished)
        {
            this.onFinished = onFinished;
            Begin(DataLoader.Load<SceneDef>("scenes/" + sceneId + ".json"));
        }

        public void Begin(SceneDef def)
        {
            scene = def != null && def.lines.Count > 0 ? def : null;
            if (scene == null)
            {
                Finish();
                return;
            }
            lineIndex = -1;
            NextLine();
        }

        private void NextLine()
        {
            lineIndex++;
            if (lineIndex >= scene.lines.Count)
            {
                string next = scene.nextSceneId;
                if (string.IsNullOrEmpty(next))
                    Finish();
                else
                    Play(next, onFinished);
                return;
            }
            typedChars = 0f;
            delaySeconds = currLine.delayMilliseconds / 1000f;
            if (!string.IsNullOrEmpty(currLine.setFlag))
                saveManager.SetFlag(currLine.setFlag);
        }

        private void Finish()
        {
            scene = null;
            saveManager.Save();
            Action finished = onFinished;
            onFinished = null;
            finished?.Invoke();
        }

        // Straight to the end of this scene (a following scene still plays)
        public void Skip()
        {
            while (isPlaying && lineIndex < scene.lines.Count - 1)
                NextLine();
            if (isPlaying)
                NextLine();
        }

        // Finishes the line being typed, or goes on to the next one
        public void Advance()
        {
            if (typedChars < currText.Length)
            {
                delaySeconds = 0f;
                typedChars = currText.Length;
            }
            else
                NextLine();
        }

        public void Update(GameTime gameTime, InputManager input)
        {
            if (!isPlaying)
                return;
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            elapsedSeconds += dt;

            if (input.KeyPressed(Keys.Escape))
            {
                Skip();
                return;
            }
            if (input.Pressed(KeyBinds.confirm) || input.MouseClicked(Rectangle.Union(HudLayout.TIM, HudLayout.VM)))
            {
                Advance();
                return;
            }

            if (delaySeconds > 0f)
                delaySeconds -= dt;
            else
                typedChars = Math.Min(currText.Length, typedChars + CHARSPERSECOND * dt);
        }

        // Call with no SpriteBatch open
        public void Draw(SpriteBatch spriteBatch)
        {
            if (!isPlaying)
                return;
            Rectangle screen = Rectangle.Union(HudLayout.TIM, HudLayout.VM);
            SpriteFont font = currGame._content.GetFont(ContentRegistry.MENUFONT);
            Color speakerColor = currGame.currGameState.currentTheme.textColor;
            int lineHeight = (int)(font.LineSpacing * TEXTSCALE);

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(currGame._content.pixel, screen, Color.Black * 0.95f);
            if (!string.IsNullOrEmpty(scene.title))
                spriteBatch.DrawString(font, scene.title, new Vector2(screen.X + MARGIN, screen.Y + 24), speakerColor);

            // The portrait of whoever is speaking takes the left side; without one the text uses the full width
            int textX = screen.X + MARGIN;
            if (!string.IsNullOrEmpty(currLine.portraitKey))
            {
                spriteBatch.Draw(currGame._content.GetTexture(currLine.portraitKey), new Rectangle(textX, screen.Y + 80, PORTRAITSIZE, PORTRAITSIZE), Color.White);
                textX += PORTRAITSIZE + MARGIN;
            }
            int maxChars = (int)((screen.Right - MARGIN - textX) / (font.MeasureString("H").X * TEXTSCALE));

            // Transcript, newest at the bottom: built upwards from the current line until the screen is full
            int bottom = screen.Bottom - 96;
            for (int i = lineIndex; i >= 0; i--)
            {
                SceneLine line = scene.lines[i];
                string text = i == lineIndex ? currText.Substring(0, Math.Min(currText.Length, (int)typedChars)) : line.text.ToString();
                List<string> rows = TextTools.WordWrap(text, maxChars);
                bool hasSpeaker = !string.IsNullOrEmpty(line.speaker);
                int top = bottom - (rows.Count + (hasSpeaker ? 1 : 0)) * lineHeight;
                if (top < screen.Y + 64)
                    break;
                float fade = i == lineIndex ? 1f : 0.45f;
                int y = top;
                if (hasSpeaker)
                {
                    spriteBatch.DrawString(font, line.speaker.ToString().ToUpper(), new Vector2(textX, y), speakerColor * fade, 0f, Vector2.Zero, TEXTSCALE, SpriteEffects.None, 0f);
                    y += lineHeight;
                }
                foreach (string row in rows)
                {
                    spriteBatch.DrawString(font, row, new Vector2(textX, y), Color.White * fade, 0f, Vector2.Zero, TEXTSCALE, SpriteEffects.None, 0f);
                    y += lineHeight;
                }
                bottom = top - lineHeight / 2;
            }

            if (typedChars >= currText.Length && elapsedSeconds % 1.0 < 0.6)
                spriteBatch.DrawString(font, Loc.Get("Scene_Hint"), new Vector2(screen.X + MARGIN, screen.Bottom - 40), Color.Gray);
            spriteBatch.End();
        }
    }
}
