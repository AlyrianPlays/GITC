using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Text;

namespace GITC.Core
{
    internal class UserInfo
    {
        public List<bool> bSettings { get; set; }
        public List<int> iSettings { get; set; }
        public List<int> keyBinds { get; set; }
        public List<int> statMod { get; set; }
        public List<float> movement { get; set; }
        public Vector2 position { get; set; }

        public UserInfo()
        {
            bSettings = new List<bool>();
            iSettings = new List<int>();
            keyBinds = new List<int>();
            statMod = new List<int>();
            movement = new List<float>();
            foreach (BSettings bset in Enum.GetValues(typeof(BSettings)))
            {
                bSettings.Insert((int)bset, false);
            }
            foreach (ISettings iset in Enum.GetValues(typeof(ISettings)))
            {
                iSettings.Insert((int)iset, 0);
            }
            foreach (KeyBinds kb in Enum.GetValues(typeof(KeyBinds)))
            {
                keyBinds.Insert((int)kb, 0);
            }
            foreach (UserStats sm in Enum.GetValues(typeof(UserStats)))
            {
                statMod.Insert((int)sm, 0);
            }
            foreach (UserMovement m in Enum.GetValues(typeof(UserMovement)))
            {
                movement.Insert((int)m, 0);
            }
            Initialize();
        }
        public void Initialize()
        {
            position = new Vector2(960, 540);

            bSettings[(int)BSettings.fullscreen] = true;
            // On by default: MonoGame starts with it on, and this setting now really controls it
            bSettings[(int)BSettings.v_sync] = true;
            bSettings[(int)BSettings.system_cursor] = false;

            // The same size the window is created with
            iSettings[(int)ISettings.resolution_x] = Camera.AutoResolution().Item1;
            iSettings[(int)ISettings.resolution_y] = Camera.AutoResolution().Item2;
            iSettings[(int)ISettings.volume_master] = 80;
            iSettings[(int)ISettings.volume_music] = 70;
            iSettings[(int)ISettings.volume_sfx] = 100;

            bSettings[(int)BSettings.crt] = true;
            iSettings[(int)ISettings.crt_scanlines] = 40;
            iSettings[(int)ISettings.crt_curvature] = 40;
            iSettings[(int)ISettings.crt_glow] = 40;
            iSettings[(int)ISettings.crt_vignette] = 50;
            iSettings[(int)ISettings.crt_noise] = 30;
            iSettings[(int)ISettings.crt_events] = 100;

            
            keyBinds[(int)KeyBinds.fav_left] = (int)Keys.A;
            keyBinds[(int)KeyBinds.fav_right] = (int)Keys.D;
            keyBinds[(int)KeyBinds.fav_hide] = (int)Keys.S;
            keyBinds[(int)KeyBinds.fav_jump] = (int)Keys.Space;
            keyBinds[(int)KeyBinds.lvm_up] = (int)Keys.W;
            keyBinds[(int)KeyBinds.lvm_down] = (int)Keys.S;
            keyBinds[(int)KeyBinds.lvm_left] = (int)Keys.A;
            keyBinds[(int)KeyBinds.lvm_right] = (int)Keys.D;
            keyBinds[(int)KeyBinds.focus_tim] = (int)Keys.F1;
            keyBinds[(int)KeyBinds.focus_fav] = (int)Keys.F2;
            keyBinds[(int)KeyBinds.focus_lvm] = (int)Keys.F3;
            keyBinds[(int)KeyBinds.focus_vm] = (int)Keys.F4;
            keyBinds[(int)KeyBinds.settings] = (int)Keys.Escape;
            keyBinds[(int)KeyBinds.confirm] = (int)Keys.Enter;
            // The dial is split into diagonal quarters, so every arrow is turned the same way (an eighth turn left): up = upper left,
            // right = upper right, down = lower right, left = lower left. 1-4 also work, in reading order (HIMModule).
            keyBinds[(int)KeyBinds.him_up_left] = (int)Keys.Up;
            keyBinds[(int)KeyBinds.him_up_right] = (int)Keys.Right;
            keyBinds[(int)KeyBinds.him_down_left] = (int)Keys.Left;
            keyBinds[(int)KeyBinds.him_down_right] = (int)Keys.Down;
            keyBinds[(int)KeyBinds.him_replay] = (int)Keys.R;

            statMod[(int)UserStats.health] = 5;
            statMod[(int)UserStats.max_health] = 5;
            statMod[(int)UserStats.operator_points] = 100;
            statMod[(int)UserStats.max_operator_points] = 100;
            statMod[(int)UserStats.speed] = 5;
            statMod[(int)UserStats.jump_height] = 5;
            //Deprecated: BestTea defaults (tea, damage, armor, attack_speed, attack_range)

            movement[(int)UserMovement.velocity_x] = 0f;
            movement[(int)UserMovement.max_velocity_x] = Globals.ScreenWidthLogical / 4f; // pixels / second
            movement[(int)UserMovement.velocity_y] = 0f;
            movement[(int)UserMovement.max_velocity_y] = 5f;
            movement[(int)UserMovement.acceleration_x] = Globals.ScreenWidthLogical / 8f; // pixels / second^2
            movement[(int)UserMovement.acceleration_y] = 0f;
        }
    }
}
