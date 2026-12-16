using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // A vertical menu over the main screen area: Up/Down choose, Enter activates, Left/Right change a setting, Esc goes back.
    // The mouse works too: hovering chooses a row, clicking activates it. Base of the main menu, pause menu and settings.
    internal abstract class MenuScreen
    {
        public GITCGame currGame { get; set; }
        public List<MenuItem> items { get; set; }
        public int selectedIndex { get; set; }
        // Null = Esc does nothing
        public Action onBack { get; set; }
        // How dark the main area behind the menu gets
        public float shade { get; set; }
        public float titleScale { get; set; }

        protected const int MARGIN = 96;
        protected const float ITEMSCALE = 2f;
        private Point lastMouse { get; set; }

        public MenuScreen(GITCGame currGame)
        {
            this.currGame = currGame;
            items = new List<MenuItem>();
            shade = 0.95f;
            titleScale = 4f;
        }

        protected abstract string title { get; }
        // Small text at the bottom, "" for none
        protected virtual string footer { get { return ""; } }

        protected SpriteFont font { get { return currGame._content.GetFont(ContentRegistry.DEFAULTFONT); } }
        protected static Rectangle screen { get { return Rectangle.Union(HudLayout.TIM, HudLayout.VM); } }
        private int rowHeight { get { return (int)(font.LineSpacing * ITEMSCALE) + 10; } }
        protected virtual int firstRowY { get { return screen.Y + MARGIN + (int)(font.LineSpacing * titleScale) + 32; } }

        private Rectangle RowArea(int index)
        {
            return new Rectangle(screen.X + MARGIN - 32, firstRowY + index * rowHeight, screen.Width - 2 * MARGIN + 64, rowHeight);
        }

        // Call when the menu is opened: starts on the first usable row
        public virtual void Open()
        {
            selectedIndex = Math.Max(0, items.FindIndex(i => i.isEnabled));
            lastMouse = currGame.currGameState.input.mouseLogical;
        }

        // Next usable row in a direction, wrapping around
        private void Move(int direction)
        {
            for (int i = 0; i < items.Count; i++)
            {
                selectedIndex = (selectedIndex + direction + items.Count) % items.Count;
                if (items[selectedIndex].isEnabled)
                    break;
            }
            currGame.audio?.Play("menu_move", 0.6f);
        }

        private void Use(MenuItem item)
        {
            if (!item.isEnabled)
                return;
            currGame.audio?.Play("menu_select");
            if (item.activate != null)
                item.activate();
            else
                item.adjust?.Invoke(1);
        }

        public virtual void Update(GameTime gameTime, InputManager input)
        {
            // The mouse only takes over the selection when it moves, so it doesn't fight the keyboard
            if (input.mouseLogical != lastMouse)
            {
                lastMouse = input.mouseLogical;
                int hovered = items.FindIndex(i => i.isEnabled && RowArea(items.IndexOf(i)).Contains(lastMouse));
                if (hovered >= 0)
                    selectedIndex = hovered;
            }

            if (input.KeyPressed(Keys.Escape))
            {
                onBack?.Invoke();
                return;
            }
            if (input.KeyPressed(Keys.Up))
                Move(-1);
            if (input.KeyPressed(Keys.Down))
                Move(1);

            MenuItem item = items[selectedIndex];
            if (input.KeyPressed(Keys.Left) && item.isEnabled)
                item.adjust?.Invoke(-1);
            else if (input.KeyPressed(Keys.Right) && item.isEnabled)
                item.adjust?.Invoke(1);
            else if (input.Pressed(KeyBinds.confirm) || input.MouseClicked(RowArea(selectedIndex)))
                Use(item);
        }

        // Call with no SpriteBatch open
        public virtual void Draw(SpriteBatch spriteBatch)
        {
            Color theme = currGame.currGameState.currentTheme.textColor;
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(currGame._content.pixel, screen, Color.Black * shade);
            spriteBatch.DrawString(font, title, new Vector2(screen.X + MARGIN, screen.Y + MARGIN), theme, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            for (int i = 0; i < items.Count; i++)
            {
                MenuItem item = items[i];
                Rectangle row = RowArea(i);
                bool selected = i == selectedIndex;
                Color color = !item.isEnabled ? Color.Gray * 0.5f : selected ? Color.White : Color.Gray;
                int y = row.Y + (row.Height - (int)(font.LineSpacing * ITEMSCALE)) / 2;
                if (selected)
                {
                    spriteBatch.Draw(currGame._content.pixel, row, theme * 0.15f);
                    spriteBatch.DrawString(font, ">", new Vector2(row.X + 4, y), theme, 0f, Vector2.Zero, ITEMSCALE, SpriteEffects.None, 0f);
                }
                spriteBatch.DrawString(font, item.label(), new Vector2(screen.X + MARGIN, y), color, 0f, Vector2.Zero, ITEMSCALE, SpriteEffects.None, 0f);
                if (item.value != null)
                    spriteBatch.DrawString(font, (item.adjust != null && selected ? "< " : "  ") + item.value() + (item.adjust != null && selected ? " >" : ""),
                                           new Vector2(screen.X + MARGIN + 640, y), color, 0f, Vector2.Zero, ITEMSCALE, SpriteEffects.None, 0f);
            }
            if (footer.Length > 0)
                spriteBatch.DrawString(font, footer, new Vector2(screen.X + MARGIN, screen.Bottom - 48), Color.Gray);
            spriteBatch.End();
        }
    }
}
