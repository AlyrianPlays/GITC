using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Plays the animations of a sprite sheet (AnimationSetDef). Animations are chosen by SpriteAnimations name.
    internal class AnimatedSprite
    {
        public AnimationSetDef set { get; set; }
        public Texture2D texture { get; set; }
        // What was asked for, and the animation that is really playing (its mirror image if the sheet only has one side)
        public SpriteAnimations current { get; set; }
        public AnimationDef playing { get; set; }
        public bool isFlipped { get; set; }
        public float elapsedSeconds { get; set; }

        // East <-> west partner of each animation, built from the enum names (Idle_E <-> Idle_W)
        private static readonly Dictionary<SpriteAnimations, string> mirrorTranslation = BuildMirrorTranslation();

        private static Dictionary<SpriteAnimations, string> BuildMirrorTranslation()
        {
            Dictionary<SpriteAnimations, string> mirrors = new Dictionary<SpriteAnimations, string>();
            foreach (SpriteAnimations a in Enum.GetValues(typeof(SpriteAnimations)))
            {
                string[] parts = a.ToString().Split("_");
                mirrors[a] = parts[0] + "_" + (parts[1] == "E" ? "W" : "E");
            }
            return mirrors;
        }

        public AnimatedSprite(AnimationSetDef set, Texture2D texture)
        {
            this.set = set;
            this.texture = texture;
            Start(SpriteAnimations.Idle_E);
        }

        // Null if the set or its texture does not exist (yet): callers draw something simple instead
        public static AnimatedSprite Load(ContentRegistry content, string setId)
        {
            if (string.IsNullOrEmpty(setId))
                return null;
            if (!_sets.TryGetValue(setId, out AnimationSetDef def))
            {
                def = DataLoader.Load<AnimationSetDef>("animations/" + setId + ".json");
                _sets[setId] = def;
            }
            return def != null && content.HasTexture(def.textureKey) ? new AnimatedSprite(def, content.GetTexture(def.textureKey)) : null;
        }

        private static readonly Dictionary<string, AnimationSetDef> _sets = new Dictionary<string, AnimationSetDef>();

        // Switches animation; asking for the one already running leaves it alone
        public void Play(SpriteAnimations animation)
        {
            if (animation != current)
                Start(animation);
        }

        private void Start(SpriteAnimations animation)
        {
            current = animation;
            elapsedSeconds = 0f;
            isFlipped = false;
            if (set.animations.TryGetValue(animation.ToString(), out AnimationDef own))
                playing = own;
            else if (set.animations.TryGetValue(mirrorTranslation[animation], out AnimationDef mirrored))
            {
                playing = mirrored;
                isFlipped = true;
            }
            else
                System.Diagnostics.Debug.WriteLine("AnimatedSprite: '" + set.id + "' has no " + animation + ", keeping the last animation");
        }

        public void Update(float deltaSeconds)
        {
            elapsedSeconds += deltaSeconds;
        }

        // Frame number in the sheet right now
        public int CurrentFrame()
        {
            if (playing == null || playing.frames.Count == 0)
                return 0;
            int step = (int)(elapsedSeconds * playing.fps);
            return playing.frames[playing.loop ? step % playing.frames.Count : Math.Min(step, playing.frames.Count - 1)];
        }

        public Rectangle SourceRect()
        {
            int columns = Math.Max(1, texture.Width / Math.Max(1, set.frameWidth));
            int frame = CurrentFrame();
            return new Rectangle(frame % columns * set.frameWidth, frame / columns * set.frameHeight, set.frameWidth, set.frameHeight);
        }

        // Stands the frame on a point: bottom centre of the art, e.g. a character's feet
        public void Draw(SpriteBatch spriteBatch, Vector2 feet, Color color)
        {
            int width = set.frameWidth * set.scale;
            int height = set.frameHeight * set.scale;
            spriteBatch.Draw(texture,
                             new Rectangle((int)Math.Round(feet.X - width / 2f), (int)Math.Round(feet.Y) - height, width, height),
                             SourceRect(),
                             color,
                             0f,
                             Vector2.Zero,
                             isFlipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                             0f);
        }
    }
}
