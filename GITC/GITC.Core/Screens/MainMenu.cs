using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GITC.Core
{
    // The first screen: New / Continue / Settings / Quit. Starting over asks twice when there is progress to lose.
    internal class MainMenu : MenuScreen
    {
        private bool confirmingNew { get; set; }

        protected override string title { get { return Loc.Get("Title"); } }
        protected override string footer { get { return confirmingNew ? Loc.Format("Menu_OldSaveKept", SaveManager.SAVEFILE + SaveManager.PREVIOUSSUFFIX) : Loc.Get("Menu_Hint"); } }

        public MainMenu(GITCGame currGame) : base(currGame)
        {
            SaveManager Saves() { return currGame.currGameState.saveManager; }
            titleScale = 6f;
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Continue"), enabled = () => Saves().hasProgress, activate = () => currGame.currGameState.EnterOverworld() });
            items.Add(new MenuItem()
            {
                label = () => Loc.Get(confirmingNew ? "Menu_EraseConfirm" : "Menu_NewGame"),
                activate = () =>
                {
                    if (Saves().hasProgress && !confirmingNew)
                    {
                        confirmingNew = true;
                        return;
                    }
                    currGame.currGameState.NewGame();
                }
            });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Settings"), activate = () => currGame.currGameState.OpenSettings() });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Quit"), activate = () => currGame.Exit() });
        }

        public override void Open()
        {
            base.Open();
            confirmingNew = false;
        }

        private const int PROBLEMLINES = 8;

        // What ContentCheck found at startup, in red between the menu and the footer
        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (ContentCheck.problems.Count == 0)
                return;
            List<string> lines = new List<string>() { Loc.Format("Menu_ContentProblems", ContentCheck.problems.Count, ContentCheck.REPORTFILE) };
            int columns = (int)((screen.Width - 2 * MARGIN) / font.MeasureString("H").X);
            foreach (string problem in ContentCheck.problems)
                lines.AddRange(TextTools.WordWrap("- " + problem, columns));
            if (lines.Count > PROBLEMLINES + 1)
            {
                lines.RemoveRange(PROBLEMLINES, lines.Count - PROBLEMLINES);
                lines.Add("...");
            }
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            for (int i = 0; i < lines.Count; i++)
                spriteBatch.DrawString(font, lines[i], new Vector2(screen.X + MARGIN, screen.Bottom - 80 - (lines.Count - i) * (font.LineSpacing + 2)), i == 0 ? Color.Red : Color.IndianRed);
            spriteBatch.End();
        }

        public override void Update(Microsoft.Xna.Framework.GameTime gameTime, InputManager input)
        {
            int before = selectedIndex;
            base.Update(gameTime, input);
            // Moving away from the row takes the question back
            if (selectedIndex != before)
                confirmingNew = false;
        }
    }
}
