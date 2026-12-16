using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Between missions: the console in its usual quadrant (companies, missions, select, start, status: see OverworldCommands)
    // and three read-only panels around it showing the selected company, its missions, and the operator's record.
    internal class Overworld
    {
        public GITCGame currGame { get; set; }
        public TIMModule tim { get; set; }
        // The company being looked at, null for none. Its theme is previewed on the whole HUD.
        public Company selectedCompany { get; set; }

        private const int MARGIN = 16;

        private SaveManager saveManager { get { return currGame.currGameState.saveManager; } }

        public Overworld(GITCGame currGame)
        {
            this.currGame = currGame;
            tim = new TIMModule(currGame) { scope = "overworld", isFocused = true };
            //TODO: localize
            tim.AddHistoryLines("WHITEOUT OPERATOR TERMINAL\nType companies to see who is hiring, help for everything else.");
        }

        // Companies the player knows about: the rest need their unlockFlag in the save
        public List<Company> KnownCompanies()
        {
            return CompanyTheme.companies.FindAll(c => string.IsNullOrEmpty(c.unlockFlag) || saveManager.HasFlag(c.unlockFlag));
        }

        // By id, or by name (the current company wins over a previous one with the same name)
        public Company FindCompany(string text)
        {
            List<Company> known = KnownCompanies();
            return known.Find(c => c.id.Equals(text, StringComparison.OrdinalIgnoreCase))
                ?? known.Find(c => !c.isPrior && c.name.Equals(text, StringComparison.OrdinalIgnoreCase))
                ?? known.Find(c => c.name.Equals(text, StringComparison.OrdinalIgnoreCase));
        }

        // null clears the selection (neutral white theme)
        public void Select(Company company)
        {
            selectedCompany = company;
            ApplyTheme();
        }

        // Also called when coming back from a mission
        public void ApplyTheme()
        {
            currGame.currGameState.currentTheme = CompanyTheme.FromCompany(selectedCompany?.id);
        }

        // By id, or by its number in the selected company's list; null if there is no such mission
        public MissionDef FindMission(string text)
        {
            List<MissionDef> listed = MissionCatalog.ForCompany(selectedCompany?.id);
            if (int.TryParse(text, out int number))
                return number >= 1 && number <= listed.Count ? listed[number - 1] : null;
            foreach (Company c in KnownCompanies())
            {
                MissionDef found = MissionCatalog.ForCompany(c.id).Find(m => m.id.Equals(text, StringComparison.OrdinalIgnoreCase));
                if (found != null)
                    return found;
            }
            return null;
        }

        // Back from a mission: says how it went and what it opened up
        public void MissionEnded(Mission mission, List<string> opened)
        {
            //TODO: localize
            string name = mission.def.name;
            if (mission.status != MissionStatus.won)
            {
                tim.AddHistoryLines("Contract failed: " + name + ". You can take it again.");
                return;
            }
            tim.AddHistoryLines("Contract completed: " + name + " with " + mission.operatorPoints + " OP.");
            foreach (string id in opened)
                tim.AddHistoryLines("New contract available: " + (MissionCatalog.Find(id)?.name ?? id));
        }

        public void Update(GameTime gameTime, InputManager input)
        {
            tim.HandleInput(input);
            tim.Update(gameTime);
        }

        // Call with no SpriteBatch open
        public void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            tim.Draw(spriteBatch);
            DrawCompanyPanel(spriteBatch, HudLayout.LVM);
            DrawMissionPanel(spriteBatch, HudLayout.FAV);
            DrawStatusPanel(spriteBatch, HudLayout.VM);
            spriteBatch.End();
        }

        private SpriteFont font { get { return currGame._content.GetFont(ContentRegistry.DEFAULTFONT); } }

        // Black panel with a title in the theme colour; returns the y of the first line below it
        private int DrawPanel(SpriteBatch spriteBatch, Rectangle region, string title)
        {
            spriteBatch.Draw(currGame._content.pixel, region, Color.Black * 0.85f);
            spriteBatch.DrawString(font, title, new Vector2(region.X + MARGIN, region.Y + MARGIN / 2), currGame.currGameState.currentTheme.textColor);
            return region.Y + MARGIN / 2 + font.LineSpacing * 2;
        }

        private void DrawCompanyPanel(SpriteBatch spriteBatch, Rectangle region)
        {
            //TODO: localize
            int y = DrawPanel(spriteBatch, region, "CLIENT");
            if (selectedCompany == null)
            {
                spriteBatch.DrawString(font, "No client selected.", new Vector2(region.X + MARGIN, y), Color.Gray);
                return;
            }
            spriteBatch.DrawString(font, selectedCompany.name.ToUpper() + (selectedCompany.isPrior ? " (PRIOR)" : ""), new Vector2(region.X + MARGIN, y), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0f);
            // {player} = the player's own company, which they are not supposed to know
            spriteBatch.DrawString(font, "CEO: " + selectedCompany.ceo.Replace("{player}", "[REDACTED]"), new Vector2(region.X + MARGIN, y + font.LineSpacing * 4), Color.Gray);

            // The logo as authored, at full strength (behind the console it is only a faint mark)
            if (!string.IsNullOrEmpty(selectedCompany.logoKey))
                spriteBatch.Draw(currGame._content.GetTexture(selectedCompany.logoKey),
                                 new Rectangle(region.Right - CompanyTheme.PANELLOGOSIZE - 2 * MARGIN,
                                               region.Center.Y - CompanyTheme.PANELLOGOSIZE / 2,
                                               CompanyTheme.PANELLOGOSIZE,
                                               CompanyTheme.PANELLOGOSIZE),
                                 Color.White);
        }

        private void DrawMissionPanel(SpriteBatch spriteBatch, Rectangle region)
        {
            int y = DrawPanel(spriteBatch, region, "CONTRACTS");
            List<MissionDef> missions = MissionCatalog.ForCompany(selectedCompany?.id);
            if (missions.Count == 0)
            {
                spriteBatch.DrawString(font, selectedCompany == null ? "Select a client to see its contracts." : "No open contracts.", new Vector2(region.X + MARGIN, y), Color.Gray);
                return;
            }
            for (int i = 0; i < missions.Count; i++)
            {
                MissionDef m = missions[i];
                bool unlocked = saveManager.IsMissionUnlocked(m);
                bool completed = saveManager.IsMissionCompleted(m.id);
                string line = (i + 1) + ". " + (unlocked ? m.name : "[LOCKED]");
                spriteBatch.DrawString(font, line, new Vector2(region.X + MARGIN, y), completed ? Color.Lime : unlocked ? Color.White : Color.Gray * 0.6f);
                if (completed)
                    spriteBatch.DrawString(font, "DONE  BEST " + saveManager.BestScore(m.id) + " OP", new Vector2(region.X + 480, y), Color.Lime);
                y += font.LineSpacing;
                if (unlocked && !string.IsNullOrEmpty(m.description))
                {
                    spriteBatch.DrawString(font, "   " + m.description, new Vector2(region.X + MARGIN, y), Color.Gray);
                    y += font.LineSpacing;
                }
                y += font.LineSpacing / 2;
            }
        }

        private void DrawStatusPanel(SpriteBatch spriteBatch, Rectangle region)
        {
            int y = DrawPanel(spriteBatch, region, "OPERATOR");
            foreach (string line in StatusLines())
            {
                spriteBatch.DrawString(font, line, new Vector2(region.X + MARGIN, y), Color.White);
                y += font.LineSpacing;
            }
        }

        // The operator's record, shown in the panel and by the status command
        public List<string> StatusLines()
        {
            int total = 0, done = 0, points = 0;
            foreach (Company c in KnownCompanies())
                foreach (MissionDef m in MissionCatalog.ForCompany(c.id))
                {
                    total++;
                    if (!saveManager.IsMissionCompleted(m.id))
                        continue;
                    done++;
                    points += saveManager.BestScore(m.id);
                }
            //TODO: localize
            List<string> lines = new List<string>()
            {
                "Contracts completed: " + done + " of " + total,
                "Operator Points banked: " + points,
                "Secrets found: " + saveManager.current.discoveredSecrets.Count
            };
            // Story paths stay unmentioned until one is completed; the last one shows as open once it can be walked
            foreach (StoryPaths path in Enum.GetValues(typeof(StoryPaths)))
            {
                string name = path.ToString().Substring(0, 1).ToUpper() + path.ToString().Substring(1);
                if (saveManager.IsPathCompleted(path))
                    lines.Add("Path of " + name + ": completed");
                else if (path == StoryPaths.revelation && saveManager.IsPathOpen(path))
                    lines.Add("Path of " + name + ": open");
            }
            return lines;
        }
    }
}
