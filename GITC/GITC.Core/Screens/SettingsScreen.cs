using GITC.Core.Localization;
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
        // Culture codes, e.g. en-US
        private List<string> languages { get; set; }
        private bool resolutionPending { get; set; }

        protected override string title { get { return Loc.Get("Menu_Settings"); } }
        protected override string footer { get { return Loc.Get(resolutionPending ? "Set_HintResolution" : "Set_Hint"); } }

        private UserInfo info { get { return currGame.currUserInfo; } }

        public SettingsScreen(GITCGame currGame) : base(currGame)
        {
            languages = LocalizationManager.GetLanguageCodes();
            items.Add(new MenuItem()
            {
                label = () => Loc.Get("Set_Language"),
                value = () => LocalizationManager.LanguageName(LocalizationManager.CurrentCode()).ToUpper(),
                adjust = StepLanguage
            });
            AddToggle("Set_Fullscreen", BSettings.fullscreen, () => currGame.ApplyGraphicsSettings());
            resolutions = FindResolutions();
            items.Add(new MenuItem()
            {
                label = () => Loc.Get("Set_Resolution"),
                value = () => info.iSettings[(int)ISettings.resolution_x] + " x " + info.iSettings[(int)ISettings.resolution_y] + (resolutionPending ? " *" : ""),
                adjust = StepResolution,
                activate = ApplyResolution
            });
            AddToggle("Set_VSync", BSettings.v_sync, () => currGame.ApplyGraphicsSettings());
            AddToggle("Set_SystemCursor", BSettings.system_cursor, () => currGame.ApplyCursorSetting());
            AddLevel("Set_MasterVolume", ISettings.volume_master);
            AddLevel("Set_MusicVolume", ISettings.volume_music);
            AddLevel("Set_EffectsVolume", ISettings.volume_sfx);
            AddToggle("Set_Crt", BSettings.crt, null);
            AddLevel("Set_Scanlines", ISettings.crt_scanlines, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("Set_Curvature", ISettings.crt_curvature, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("Set_Glow", ISettings.crt_glow, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("Set_Vignette", ISettings.crt_vignette, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("Set_Noise", ISettings.crt_noise, () => info.bSettings[(int)BSettings.crt]);
            AddLevel("Set_EventFlashes", ISettings.crt_events, () => info.bSettings[(int)BSettings.crt]);
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Back"), activate = Leave });
            onBack = Leave;
        }

        // Labels are resource keys, so they follow a language change at once
        private void AddToggle(string labelKey, BSettings setting, Action apply)
        {
            items.Add(new MenuItem()
            {
                label = () => Loc.Get(labelKey),
                value = () => Loc.Get(info.bSettings[(int)setting] ? "Menu_On" : "Menu_Off"),
                adjust = direction =>
                {
                    info.bSettings[(int)setting] = !info.bSettings[(int)setting];
                    apply?.Invoke();
                }
            });
        }

        // A 0-100 setting drawn as a bar. One that depends on another setting (enabled) is indented under it.
        private void AddLevel(string labelKey, ISettings setting, Func<bool> enabled = null)
        {
            items.Add(new MenuItem()
            {
                label = () => (enabled != null ? "  " : "") + Loc.Get(labelKey),
                enabled = enabled,
                value = () => info.iSettings[(int)setting] == 0 ? Loc.Get("Menu_Off") : new string('|', info.iSettings[(int)setting] / VOLUMESTEP).PadRight(100 / VOLUMESTEP, '.'),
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

        // Next or previous language, wrapping around; remembered in the save, not in the settings lists (it is a code, not a number)
        private void StepLanguage(int direction)
        {
            int index = languages.IndexOf(LocalizationManager.CurrentCode());
            string code = languages[(index + direction + languages.Count) % languages.Count];
            LocalizationManager.SetCulture(code);
            currGame.currGameState.LanguageChanged(code);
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
