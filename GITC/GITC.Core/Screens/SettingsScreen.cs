using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Settings, bound to UserInfo.bSettings / iSettings by their enums. Changes work at once, except the resolution, which
    // waits for Enter (or for leaving the screen) so stepping through the list doesn't flicker. Leaving saves them.
    internal class SettingsScreen : MenuScreen
    {
        // Volumes and strengths go 0-100 in steps
        public const int VOLUMESTEP = 10;
        private List<Point> resolutions { get; set; }
        private bool resolutionPending { get; set; }

        //TODO: localize
        protected override string title { get { return "SETTINGS"; } }
        protected override string footer { get { return resolutionPending ? "Enter: apply the resolution    Esc: back" : "Left/Right: change    Esc: back"; } }

        private UserInfo info { get { return currGame.currUserInfo; } }

        public SettingsScreen(GITCGame currGame) : base(currGame)
        {
            AddToggle("FULLSCREEN", BSettings.fullscreen, () => currGame.ApplyGraphicsSettings());
            resolutions = FindResolutions();
            items.Add(new MenuItem()
            {
                label = () => "RESOLUTION",
                value = () => info.iSettings[(int)ISettings.resolution_x] + " x " + info.iSettings[(int)ISettings.resolution_y] + (resolutionPending ? " *" : ""),
                adjust = StepResolution,
                activate = ApplyResolution
            });
            AddToggle("VERTICAL SYNC", BSettings.v_sync, () => currGame.ApplyGraphicsSettings());
            AddToggle("SYSTEM MOUSE CURSOR", BSettings.system_cursor, () => currGame.ApplyCursorSetting());
            AddLevel("MASTER VOLUME", ISettings.volume_master);
            AddLevel("MUSIC VOLUME", ISettings.volume_music);
            AddLevel("EFFECTS VOLUME", ISettings.volume_sfx);
            AddToggle("CRT SCREEN", BSettings.crt, null);
            AddLevel("  SCANLINES", ISettings.crt_scanlines, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("  CURVATURE", ISettings.crt_curvature, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("  GLOW", ISettings.crt_glow, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("  DARK CORNERS", ISettings.crt_vignette, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("  NOISE", ISettings.crt_noise, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("  EVENT FLASHES", ISettings.crt_events, () => info.bSettings[(int)BSettings.crt]);
            items.Add(new MenuItem() { label = () => "BACK", activate = Leave });
            onBack = Leave;
        }

        private void AddToggle(string label, BSettings setting, Action apply)
        {
            items.Add(new MenuItem()
            {
                label = () => label,
                value = () => info.bSettings[(int)setting] ? "ON" : "OFF",
                adjust = direction =>
                {
                    info.bSettings[(int)setting] = !info.bSettings[(int)setting];
                    apply?.Invoke();
                }
            });
        }

        // A 0-100 setting drawn as a bar
        private void AddLevel(string label, ISettings setting, Func<bool> enabled = null)
        {
            items.Add(new MenuItem()
            {
                label = () => label,
                enabled = enabled,
                value = () => info.iSettings[(int)setting] == 0 ? "OFF" : new string('|', info.iSettings[(int)setting] / VOLUMESTEP).PadRight(100 / VOLUMESTEP, '.'),
                adjust = direction => info.iSettings[(int)setting] = Math.Clamp(info.iSettings[(int)setting] + direction * VOLUMESTEP, 0, 100)
            });
        }

        // The display's sizes from 1024 wide up, smallest first, plus the one in use
        private List<Point> FindResolutions()
        {
            List<Point> found = new List<Point>();
            foreach (DisplayMode mode in GraphicsAdapter.DefaultAdapter.SupportedDisplayModes)
            {
                Point size = new Point(mode.Width, mode.Height);
                if (mode.Width >= 1024 && !found.Contains(size))
                    found.Add(size);
            }
            Point current = CurrentResolution();
            if (!found.Contains(current))
                found.Add(current);
            found.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            return found;
        }

        private Point CurrentResolution()
        {
            return new Point(info.iSettings[(int)ISettings.resolution_x], info.iSettings[(int)ISettings.resolution_y]);
        }

        private void StepResolution(int direction)
        {
            int index = Math.Clamp(resolutions.IndexOf(CurrentResolution()) + direction, 0, resolutions.Count - 1);
            if (resolutions[index] == CurrentResolution())
                return;
            info.iSettings[(int)ISettings.resolution_x] = resolutions[index].X;
            info.iSettings[(int)ISettings.resolution_y] = resolutions[index].Y;
            resolutionPending = true;
        }

        private void ApplyResolution()
        {
            if (!resolutionPending)
                return;
            resolutionPending = false;
            currGame.ApplyGraphicsSettings();
        }

        private void Leave()
        {
            ApplyResolution();
            SaveManager saves = currGame.currGameState.saveManager;
            saves.CaptureSettings(info);
            saves.Save();
            currGame.currGameState.CloseSettings();
        }
    }
}
