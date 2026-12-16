using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Plays sound effects and music by ContentRegistry key, at the volumes in the settings.
    // A key with no asset behind it is silent (the registry logs it once), so the game runs with no audio files at all.
    internal class AudioManager
    {
        public GITCGame currGame { get; set; }
        // Set while the self-checks run, so simulated missions make no noise
        public bool isMuted { get; set; }
        // The song that should be playing, and the one that is ("" = none)
        public string wantedMusic { get; set; }
        public string playingMusic { get; set; }
        // 0-1: music fades out before another song starts, then fades in. MediaPlayer plays one song at a time, so they can't overlap.
        public float musicFade { get; set; }
        // Carry on at the same position instead of from the start (a more intense version of the same song)
        private bool keepPosition { get; set; }
        private Random random { get; set; }
        // No audio device, or it failed: stop trying
        private bool isBroken { get; set; }

        public const float FADESECONDS = 0.8f;
        // Company music without a key of its own, and the suffix of the version that takes over when time runs short
        public const string DEFAULTMISSIONMUSIC = "music_mission";
        public const string INTENSESUFFIX = "_intense";
        public const float INTENSESECONDS = 30f;

        // Sounds for events on the module queue; him_ended depends on how it ended, so it uses its tag as well
        private static readonly Dictionary<string, string> eventSounds = new Dictionary<string, string>()
        {
            { "command_required", "command_request" },
            { "command_satisfied", "command_ok" },
            { "command_failed", "command_fail" },
            { "op_penalty", "op_penalty" },
            { "op_gain", "op_gain" },
            { "him_started", "him_start" },
            { "him_ended:success", "him_ok" },
            { "him_ended:failed", "him_fail" },
            { "maze_required", "maze_request" },
            { "maze_failed", "maze_fail" },
            { "maze_completed", "maze_done" },
            { "agent_died", "agent_down" },
            { "vital_critical", "vital_alarm" }
        };

        //TESTING: what would have been played while muted, for the self-checks
        public List<string> mutedLog { get; set; }

        public AudioManager(GITCGame currGame)
        {
            this.currGame = currGame;
            random = new Random();
            wantedMusic = "";
            playingMusic = "";
            mutedLog = new List<string>();
        }

        // The sound of something happening in a mission, if it has one
        public void PlayEvent(ModuleEvent moduleEvent)
        {
            string name = moduleEvent.type.ToString();
            if (eventSounds.TryGetValue(name, out string key) || eventSounds.TryGetValue(name + ":" + moduleEvent.tag, out key))
                Play(key);
        }

        private float Level(ISettings setting)
        {
            return currGame.currUserInfo.iSettings[(int)setting] / 100f;
        }

        // volume 0-1 on top of the settings; pitchVariation 0-1 bends each play randomly up or down by up to that many octaves
        public void Play(string key, float volume = 1f, float pitchVariation = 0f)
        {
            if (isMuted)
                mutedLog.Add(key);
            if (isMuted || isBroken)
                return;
            float level = MathHelper.Clamp(volume, 0f, 1f) * Level(ISettings.volume_master) * Level(ISettings.volume_sfx);
            if (level <= 0f)
                return;
            SoundEffect sound = currGame._content.GetSound(key);
            if (sound == null)
                return;
            try
            {
                sound.Play(level, (float)(random.NextDouble() * 2.0 - 1.0) * MathHelper.Clamp(pitchVariation, 0f, 1f), 0f);
            }
            catch (Exception e)
            {
                Break(e);
            }
        }

        // Asks for a song; the switch happens over the next moments in Update. "" (or a key with no song) fades to silence.
        // samePosition: the new song takes over where the old one was.
        public void PlayMusic(string key, bool samePosition = false)
        {
            string wanted = string.IsNullOrEmpty(key) || !currGame._content.songs.ContainsKey(key) ? "" : key;
            if (wanted == wantedMusic)
                return;
            wantedMusic = wanted;
            keepPosition = samePosition;
        }

        // The song for a mission: the company's, or the general one, in its intense version (if there is one) near the end.
        // Silence once the mission is over, so the win/lose sting stands alone.
        public void PlayMissionMusic(Mission mission)
        {
            if (mission.status != MissionStatus.running)
            {
                PlayMusic("");
                return;
            }
            Dictionary<string, Song> songs = currGame._content.songs;
            string key = CompanyTheme.companies.Find(c => c.id == mission.def.companyId)?.musicKey;
            if (string.IsNullOrEmpty(key) || !songs.ContainsKey(key))
                key = DEFAULTMISSIONMUSIC;
            bool intense = mission.timeRemaining <= INTENSESECONDS && songs.ContainsKey(key + INTENSESUFFIX);
            PlayMusic(intense ? key + INTENSESUFFIX : key, intense);
        }

        // Call once per frame: runs the fades and follows the volume settings
        public void Update(float deltaSeconds)
        {
            if (isBroken)
                return;
            try
            {
                if (playingMusic != wantedMusic)
                {
                    musicFade = playingMusic == "" ? 0f : Math.Max(0f, musicFade - deltaSeconds / FADESECONDS);
                    if (musicFade <= 0f)
                        SwitchMusic();
                }
                else
                    musicFade = Math.Min(1f, musicFade + deltaSeconds / FADESECONDS);
                if (playingMusic != "")
                    MediaPlayer.Volume = isMuted ? 0f : musicFade * Level(ISettings.volume_master) * Level(ISettings.volume_music);
            }
            catch (Exception e)
            {
                Break(e);
            }
        }

        private void SwitchMusic()
        {
            TimeSpan position = keepPosition && playingMusic != "" ? MediaPlayer.PlayPosition : TimeSpan.Zero;
            if (playingMusic != "")
                MediaPlayer.Stop();
            playingMusic = wantedMusic;
            if (playingMusic == "")
                return;
            Song song = currGame._content.GetSong(playingMusic);
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = 0f;
            MediaPlayer.Play(song, position < song.Duration ? position : TimeSpan.Zero);
        }

        private void Break(Exception e)
        {
            isBroken = true;
            System.Diagnostics.Debug.WriteLine("AudioManager: audio is off, " + e.Message);
        }
    }
}
