using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // The last drawing step: puts the finished 1920x1080 frame on screen, through the CRT shader if there is one and it is
    // switched on, or as it is. The shader only touches the glass area of the HUD, so the casing and the HIM dial stay clean.
    internal class PostProcess
    {
        public GITCGame currGame { get; set; }
        // Null if the shader did not load: frames are then drawn plainly
        public Effect effect { get; set; }
        // How strong each event burst is right now, 0-1, indexed by ScreenEffects
        public List<float> bursts { get; set; }
        private float seconds { get; set; }

        // Keep in step with MaxBend in CRT.fx
        public const float MAXBEND = 0.06f;
        // A burst can't restart while it is stronger than this, so quick repeats never flash the screen
        private const float RESTARTLEVEL = 0.35f;
        private const float TIMEWRAP = 64f;

        // Seconds a burst takes to fade out
        private static readonly Dictionary<ScreenEffects, float> burstSeconds = new Dictionary<ScreenEffects, float>()
        {
            { ScreenEffects.red_pulse, 0.7f },
            { ScreenEffects.static_burst, 0.6f },
            { ScreenEffects.glitch, 0.9f }
        };
        private static readonly Dictionary<ScreenEffects, string> burstParameters = new Dictionary<ScreenEffects, string>()
        {
            { ScreenEffects.red_pulse, "RedPulse" },
            { ScreenEffects.static_burst, "StaticBurst" },
            { ScreenEffects.glitch, "Glitch" }
        };
        // Module events with a burst of their own; losing Operator Points is raised by Mission.Charge
        private static readonly Dictionary<ModuleEventTypes, ScreenEffects> eventBursts = new Dictionary<ModuleEventTypes, ScreenEffects>()
        {
            { ModuleEventTypes.him_started, ScreenEffects.static_burst },
            { ModuleEventTypes.agent_died, ScreenEffects.glitch }
        };
        // Shader strengths and the settings (0-100) behind them
        private static readonly Dictionary<string, ISettings> strengths = new Dictionary<string, ISettings>()
        {
            { "Scanlines", ISettings.crt_scanlines },
            { "Curvature", ISettings.crt_curvature },
            { "Glow", ISettings.crt_glow },
            { "Vignette", ISettings.crt_vignette },
            { "Noise", ISettings.crt_noise }
        };

        public PostProcess(GITCGame currGame)
        {
            this.currGame = currGame;
            bursts = new List<float>();
            foreach (ScreenEffects e in Enum.GetValues(typeof(ScreenEffects)))
                bursts.Insert((int)e, 0f);
        }

        public void Load(ContentManager content)
        {
            try
            {
                effect = content.Load<Effect>("Shaders/CRT");
            }
            catch (Exception e)
            {
                effect = null;
                System.Diagnostics.Debug.WriteLine("PostProcess: no CRT shader, drawing plainly: " + e.Message);
            }
        }

        public bool isOn { get { return effect != null && currGame.currUserInfo != null && currGame.currUserInfo.bSettings[(int)BSettings.crt]; } }

        private float Strength(ISettings setting)
        {
            return currGame.currUserInfo.iSettings[(int)setting] / 100f;
        }

        public void Trigger(ScreenEffects burst)
        {
            if (bursts[(int)burst] <= RESTARTLEVEL)
                bursts[(int)burst] = 1f;
        }

        public void OnEvent(ModuleEvent moduleEvent)
        {
            if (eventBursts.TryGetValue(moduleEvent.type, out ScreenEffects burst))
                Trigger(burst);
        }

        public void ClearBursts()
        {
            for (int i = 0; i < bursts.Count; i++)
                bursts[i] = 0f;
        }

        public void Update(float deltaSeconds)
        {
            seconds = (seconds + deltaSeconds) % TIMEWRAP;
            foreach (ScreenEffects e in Enum.GetValues(typeof(ScreenEffects)))
                bursts[(int)e] = Math.Max(0f, bursts[(int)e] - deltaSeconds / burstSeconds[e]);
        }

        // Where in the frame the picture at this logical point comes from: the curvature moves things a little near the corners,
        // so the mouse has to be bent the same way to hit what it is pointing at
        public Vector2 Bend(Vector2 point)
        {
            Rectangle glass = HudLayout.Glass;
            if (!isOn || !glass.Contains(point))
                return point;
            float bend = Strength(ISettings.crt_curvature) * MAXBEND;
            Vector2 c = new Vector2((point.X - glass.X) / glass.Width * 2f - 1f, (point.Y - glass.Y) / glass.Height * 2f - 1f);
            c = new Vector2(c.X * (1f + bend * c.Y * c.Y), c.Y * (1f + bend * c.X * c.X));
            return new Vector2(glass.X + (c.X + 1f) / 2f * glass.Width, glass.Y + (c.Y + 1f) / 2f * glass.Height);
        }

        // Draws the frame to the current render target. Call with no SpriteBatch open.
        public void Draw(SpriteBatch spriteBatch, Texture2D frame, Rectangle destination)
        {
            if (!isOn)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                spriteBatch.Draw(frame, destination, Color.White);
                spriteBatch.End();
                return;
            }

            Rectangle glass = HudLayout.Glass;
            Set("Resolution", new Vector2(frame.Width, frame.Height));
            effect.Parameters["Glass"]?.SetValue(new Vector4((float)glass.X / frame.Width, (float)glass.Y / frame.Height, (float)glass.Width / frame.Width, (float)glass.Height / frame.Height));
            Set("Time", seconds);
            foreach (KeyValuePair<string, ISettings> kv in strengths)
                Set(kv.Key, Strength(kv.Value));
            // Squared, so a burst starts hard and leaves softly
            foreach (KeyValuePair<ScreenEffects, string> kv in burstParameters)
                Set(kv.Value, bursts[(int)kv.Key] * bursts[(int)kv.Key] * Strength(ISettings.crt_events));

            // The bent picture falls between pixels, so it needs smooth sampling; at 1920x1080 the casing still lands on whole pixels
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, null, null, effect);
            spriteBatch.Draw(frame, destination, Color.White);
            spriteBatch.End();
        }

        // Parameters the compiler optimised away are null
        private void Set(string name, float value)
        {
            effect.Parameters[name]?.SetValue(value);
        }

        private void Set(string name, Vector2 value)
        {
            effect.Parameters[name]?.SetValue(value);
        }
    }
}
