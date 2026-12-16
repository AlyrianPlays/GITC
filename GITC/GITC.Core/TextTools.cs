using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Small text helpers shared by the screens
    internal static class TextTools
    {
        // Breaks text into lines of at most maxChars, at spaces where possible; explicit line breaks are kept
        public static List<string> WordWrap(string text, int maxChars)
        {
            List<string> lines = new List<string>();
            foreach (string paragraph in (text ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string rest = paragraph;
                while (rest.Length > maxChars)
                {
                    int cut = rest.LastIndexOf(' ', maxChars);
                    // A single word longer than the line is cut where it is
                    if (cut <= 0)
                    {
                        lines.Add(rest.Substring(0, maxChars));
                        rest = rest.Substring(maxChars);
                    }
                    else
                    {
                        lines.Add(rest.Substring(0, cut));
                        rest = rest.Substring(cut + 1);
                    }
                }
                lines.Add(rest);
            }
            return lines;
        }
    }
}
