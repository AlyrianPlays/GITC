using System.Collections.Generic;

namespace GITC.Core
{
    // One named animation of an AnimationSetDef
    internal class AnimationDef
    {
        // Frame numbers in the sheet, counted left to right, then down, from 0
        public List<int> frames { get; set; }
        public float fps { get; set; }
        // false = stop on the last frame
        public bool loop { get; set; }

        public AnimationDef()
        {
            frames = new List<int>();
            fps = 8f;
            loop = true;
        }
    }
}
