using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    // Text in the JSON data: either plain ("Night Shift", the same in every language) or one per language
    // ({ "en": "Night Shift", "es": "Turno de noche", "fr": "Service de nuit" }). Reads as the current language wherever a string is needed.
    [JsonConverter(typeof(LocalizedTextConverter))]
    internal class LocalizedText
    {
        // By two-letter language code
        public Dictionary<string, string> texts { get; set; }

        public LocalizedText()
        {
            texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public LocalizedText(string english) : this()
        {
            texts[Loc.FALLBACKLANGUAGE] = english;
        }

        // Written as one plain string, so there is nothing to translate
        public bool isPlain { get { return texts.Count <= 1; } }

        public override string ToString()
        {
            return Loc.Pick(texts);
        }

        public static implicit operator LocalizedText(string english)
        {
            return english == null ? null : new LocalizedText(english);
        }

        public static implicit operator string(LocalizedText text)
        {
            return text?.ToString();
        }
    }
}
