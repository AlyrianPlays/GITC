using System.Collections.Generic;

namespace GITC.Core
{
    // A sprite sheet and its animations: Content/Data/animations/<id>.json
    internal class AnimationSetDef
    {
        public string id { get; set; }
        // ContentRegistry texture key of the sheet
        public string textureKey { get; set; }
        // Size of one frame in the sheet, in pixels
        public int frameWidth { get; set; }
        public int frameHeight { get; set; }
        // Whole-number enlargement on screen, so the pixel art stays crisp
        public int scale { get; set; }
        // By name, usually Name_Direction (Idle_E). A missing _W is drawn as the mirrored _E, and the other way round.
        public Dictionary<string, AnimationDef> animations { get; set; }

        public AnimationSetDef()
        {
            scale = 4;
            animations = new Dictionary<string, AnimationDef>();
        }
    }
}
