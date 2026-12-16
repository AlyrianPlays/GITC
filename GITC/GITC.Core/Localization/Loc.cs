using System;
using System.Collections.Generic;
using System.Globalization;

namespace GITC.Core
{
    // Text in the current language. Interface text comes from Resources*.resx by key; mission, scene and command text comes
    // from the JSON data as LocalizedText. Anything missing in a language falls back to English.
    internal static class Loc
    {
        public const string FALLBACKLANGUAGE = "en";
        private static readonly HashSet<string> warned = new HashSet<string>();

        // Two-letter code of the current language: en, es, fr
        public static string language
        {
            get
            {
                string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                // The invariant culture (no language set yet) calls itself "iv"
                return code == "iv" ? FALLBACKLANGUAGE : code;
            }
        }

        // Text of a resource key; an unknown key is logged once and shown as it is
        public static string Get(string key)
        {
            string text = Localization.Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture);
            // Line breaks come as \r\n when the .resx was saved by Visual Studio, and the font has no \r
            if (text != null)
                return text.Replace("\r", "");
            if (warned.Add(key))
                System.Diagnostics.Debug.WriteLine("Loc: no text for '" + key + "'");
            return key;
        }

        // Text with {0}, {1}... filled in
        public static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, Get(key), args);
        }

        // The current language, else English, else whatever there is
        public static string Pick(Dictionary<string, string> texts)
        {
            if (texts == null || texts.Count == 0)
                return "";
            if (texts.TryGetValue(language, out string own) || texts.TryGetValue(FALLBACKLANGUAGE, out own))
                return own;
            foreach (string any in texts.Values)
                return any;
            return "";
        }
    }
}
