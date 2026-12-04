using System;
using System.Collections.Generic;

namespace RiseOn.Ads.Tests {
    /// <summary>Deterministic metrics shared by every target. Spaces delimit words; explicit newlines delimit paragraphs.</summary>
    internal sealed class FixedNativeTextMeasure : INativeTextMeasure {
        public double Width(NativeTextRole role, double size, string text) => (text ?? "").Length * .55 * size;

        public double Height(NativeTextRole role, double size, string text, double width, int maxLines, out int lines) {
            lines = Wrap(size, text, width).Count;
            return (maxLines > 0 ? Math.Min(maxLines, lines) : lines) * 1.3 * size;
        }

        internal static List<string> Wrap(double size, string text, double width) {
            var result = new List<string>();
            if (string.IsNullOrEmpty(text) || size <= 0 || width <= 0) return result;
            int capacity = Math.Max(1, (int)Math.Floor(width / (.55 * size) + 1e-9));
            foreach (string paragraph in text.Replace("\r\n", "\n").Split('\n')) {
                string line = "";
                foreach (string word in paragraph.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) {
                    if (line.Length > 0 && line.Length + 1 + word.Length <= capacity) {
                        line += " " + word;
                        continue;
                    }
                    if (line.Length > 0) { result.Add(line); line = ""; }
                    int offset = 0;
                    while (word.Length - offset > capacity) {
                        result.Add(word.Substring(offset, capacity));
                        offset += capacity;
                    }
                    line = word.Substring(offset);
                }
                result.Add(line);
            }
            return result;
        }
    }
}