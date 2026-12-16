using System;

namespace GITC.Core
{
    // One row of a MenuScreen. A row with adjust is a setting (left/right change it, Enter steps it forward);
    // a row with activate does something; texts are functions so they always show the current value and language.
    internal class MenuItem
    {
        public Func<string> label { get; set; }
        // Right-hand column, null for none
        public Func<string> value { get; set; }
        public Action activate { get; set; }
        // -1 = left, +1 = right
        public Action<int> adjust { get; set; }
        // Null = always enabled
        public Func<bool> enabled { get; set; }

        public bool isEnabled { get { return enabled == null || enabled(); } }
    }
}
