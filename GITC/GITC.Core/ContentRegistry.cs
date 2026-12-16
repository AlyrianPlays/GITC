using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;
using System.IO;

namespace GITC.Core
{
    // Central lookup for assets by string key. Keys map to content pipeline asset names in the manifests below.
    // A missing or failed asset never throws: textures fall back to a magenta placeholder, fonts to the default
    // font, and sounds/songs/effects return null (callers null-check). Every miss is logged once per key.
    internal class ContentRegistry
    {
        public ContentManager content { get; set; }
        public GraphicsDevice graphicsDevice { get; set; }
        // 1x1 white texture for rectangles, hitboxes, and the console cursor
        public Texture2D pixel { get; set; }
        public Texture2D placeholder { get; set; }
        public Dictionary<string, Texture2D> textures { get; set; }
        public Dictionary<string, SpriteFont> fonts { get; set; }
        public Dictionary<string, SoundEffect> sounds { get; set; }
        public Dictionary<string, Song> songs { get; set; }
        public Dictionary<string, Effect> effects { get; set; }
        private HashSet<string> warned { get; set; }

        public const string DEFAULTFONT = "default";
        // One key per use, so each can get its own font or size by changing one manifest line
        public const string CONSOLEFONT = "font_console";
        public const string MODULEFONT = "font_module";
        public const string MENUFONT = "font_menu";

        // Manifests: key -> asset name (no extension). Add new assets here.
        public static readonly Dictionary<string, string> textureManifest = new Dictionary<string, string>()
        {
            { "hud", "HUD" },
            { "hud_screen_overlay", "HUD_ScreenOverlay" },
            // Company logos (key = Company.logoKey in companies.json)
            { "logo_fox", "Logo_Swiftail" },
            { "logo_lion", "Logo_Priden" },
            { "logo_serpent", "Logo_Slithiss" },
            { "logo_tome_scarf", "Logo_Wisdus" },
            { "logo_otter", "Logo_WisdusPrior" },
            { "logo_dragon", "Logo_HighmountPrior" },
            { "logo_kraken", "Logo_Deepward" },
            { "logo_wolf", "Logo_Whiteout" }
        };
        // Art that has not been made yet: the code draws something simple until the file is added (docs/ASSETS.md)
        public static readonly Dictionary<string, string> optionalTextureManifest = new Dictionary<string, string>()
        {
            { "fav_agent", "Sprites/Fav_Agent" },
            { "fav_guard", "Sprites/Fav_Guard" },
            // Vital Monitor, one per Vitals member: icon_<name>
            { "icon_heart_rate", "Sprites/Icon_HeartRate" },
            { "icon_sanity", "Sprites/Icon_Sanity" },
            { "icon_temperature", "Sprites/Icon_Temperature" }
        };
        public static readonly Dictionary<string, string> fontManifest = new Dictionary<string, string>()
        {
            //Deprecated: Cascadia Code 10 pt, plain ASCII only (T-15.2)
            //{ DEFAULTFONT, "Fonts/File" }
            { DEFAULTFONT, "Fonts/Console" },
            { CONSOLEFONT, "Fonts/Console" },
            { MODULEFONT, "Fonts/Console" },
            { MENUFONT, "Fonts/Console" }
        };
        // Sounds and songs the code asks for. None of the files exist yet: each is silent until it is added (docs/ASSETS.md).
        public static readonly Dictionary<string, string> soundManifest = new Dictionary<string, string>()
        {
            { "key_click", "Audio/Sfx_KeyClick" },
            { "menu_move", "Audio/Sfx_MenuMove" },
            { "menu_select", "Audio/Sfx_MenuSelect" },
            { "command_request", "Audio/Sfx_CommandRequest" },
            { "command_ok", "Audio/Sfx_CommandOk" },
            { "command_fail", "Audio/Sfx_CommandFail" },
            { "op_penalty", "Audio/Sfx_OpPenalty" },
            { "op_gain", "Audio/Sfx_OpGain" },
            { "him_start", "Audio/Sfx_HimStart" },
            { "him_ok", "Audio/Sfx_HimOk" },
            { "him_fail", "Audio/Sfx_HimFail" },
            { "him_tone_1", "Audio/Sfx_HimTone1" },
            { "him_tone_2", "Audio/Sfx_HimTone2" },
            { "him_tone_3", "Audio/Sfx_HimTone3" },
            { "him_tone_4", "Audio/Sfx_HimTone4" },
            { "maze_request", "Audio/Sfx_MazeRequest" },
            { "maze_move", "Audio/Sfx_MazeMove" },
            { "maze_fail", "Audio/Sfx_MazeFail" },
            { "maze_done", "Audio/Sfx_MazeDone" },
            { "fav_jump", "Audio/Sfx_FavJump" },
            { "fav_hide", "Audio/Sfx_FavHide" },
            { "agent_down", "Audio/Sfx_AgentDown" },
            { "vital_alarm", "Audio/Sfx_VitalAlarm" },
            { "low_time", "Audio/Sfx_LowTime" },
            { "mission_win", "Audio/Sfx_MissionWin" },
            { "mission_lose", "Audio/Sfx_MissionLose" }
        };
        public static readonly Dictionary<string, string> songManifest = new Dictionary<string, string>()
        {
            { "music_menu", "Audio/Music_Menu" },
            { "music_overworld", "Audio/Music_Overworld" },
            { "music_mission", "Audio/Music_Mission" },
            { "music_mission_intense", "Audio/Music_Mission_Intense" },
            { "music_swiftail", "Audio/Music_Swiftail" },
            { "music_swiftail_intense", "Audio/Music_Swiftail_Intense" }
        };
        public static readonly Dictionary<string, string> effectManifest = new Dictionary<string, string>();

        public ContentRegistry(ContentManager content, GraphicsDevice graphicsDevice)
        {
            this.content = content;
            this.graphicsDevice = graphicsDevice;
            textures = new Dictionary<string, Texture2D>();
            fonts = new Dictionary<string, SpriteFont>();
            sounds = new Dictionary<string, SoundEffect>();
            songs = new Dictionary<string, Song>();
            effects = new Dictionary<string, Effect>();
            warned = new HashSet<string>();

            pixel = new Texture2D(graphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });

            // Magenta/black checker so a missing texture is obvious on screen
            placeholder = new Texture2D(graphicsDevice, 2, 2);
            placeholder.SetData(new[] { Color.Magenta, Color.Black, Color.Black, Color.Magenta });
        }

        // Loads everything listed in the manifests
        public void LoadAll()
        {
            foreach (KeyValuePair<string, string> kv in textureManifest)
                Load(textures, kv.Key, kv.Value);
            foreach (KeyValuePair<string, string> kv in fontManifest)
                Load(fonts, kv.Key, kv.Value);
            LoadSupplied(textures, optionalTextureManifest, "optional textures");
            LoadSupplied(sounds, soundManifest, "sounds");
            LoadSupplied(songs, songManifest, "songs");
            foreach (KeyValuePair<string, string> kv in effectManifest)
                Load(effects, kv.Key, kv.Value);
        }

        // For assets that may not have been made yet: files that were never built are counted in one log line
        // instead of one failed load each
        private void LoadSupplied<T>(Dictionary<string, T> target, Dictionary<string, string> manifest, string what)
        {
            int missing = 0;
            foreach (KeyValuePair<string, string> kv in manifest)
            {
                if (GITCGame.IsDesktop && !File.Exists(Path.Combine(AppContext.BaseDirectory, content.RootDirectory, kv.Value + ".xnb")))
                {
                    missing++;
                    warned.Add(typeof(T).Name + ":" + kv.Key);
                }
                else
                    Load(target, kv.Key, kv.Value);
            }
            if (missing > 0)
                System.Diagnostics.Debug.WriteLine("ContentRegistry: " + missing + " of " + manifest.Count + " " + what + " have no file yet");
        }

        private void Load<T>(Dictionary<string, T> target, string key, string assetName)
        {
            try
            {
                target[key] = content.Load<T>(assetName);
            }
            catch (Exception e)
            {
                Warn(typeof(T).Name + ":" + key, "Could not load " + typeof(T).Name + " '" + key + "' (" + assetName + "): " + e.Message);
            }
        }

        private void Warn(string id, string message)
        {
            if (warned.Add(id))
                System.Diagnostics.Debug.WriteLine("ContentRegistry: " + message);
        }

        // True if there is real art behind a key (GetTexture would not return the placeholder)
        public bool HasTexture(string key)
        {
            return !string.IsNullOrEmpty(key) && textures.ContainsKey(key);
        }

        public Texture2D GetTexture(string key)
        {
            if (textures.TryGetValue(key, out Texture2D tex))
                return tex;
            Warn("Texture2D:" + key, "Missing Texture2D '" + key + "', using placeholder");
            return placeholder;
        }

        public SpriteFont GetFont(string key)
        {
            if (fonts.TryGetValue(key, out SpriteFont font))
                return font;
            Warn("SpriteFont:" + key, "Missing SpriteFont '" + key + "', using default font");
            return fonts.TryGetValue(DEFAULTFONT, out SpriteFont fallback) ? fallback : null;
        }

        public SoundEffect GetSound(string key)
        {
            if (sounds.TryGetValue(key, out SoundEffect sound))
                return sound;
            Warn("SoundEffect:" + key, "Missing SoundEffect '" + key + "'");
            return null;
        }

        public Song GetSong(string key)
        {
            if (songs.TryGetValue(key, out Song song))
                return song;
            Warn("Song:" + key, "Missing Song '" + key + "'");
            return null;
        }

        public Effect GetEffect(string key)
        {
            if (effects.TryGetValue(key, out Effect effect))
                return effect;
            Warn("Effect:" + key, "Missing Effect '" + key + "'");
            return null;
        }

        // Content-manager assets are unloaded by ContentManager; only the textures created here are disposed
        public void Dispose()
        {
            pixel?.Dispose();
            placeholder?.Dispose();
        }
    }
}
