package com.riseon.ads.admobnative;

import java.util.ArrayList;
import java.util.List;

// Tests only. Deterministic counterpart of Core/Tests/EditMode/FixedNativeTextMeasure.cs.
final class FixedNativeTextMeasure implements NativeLayout.INativeTextMeasure {
    public double Width(int role, double size, String text) { return (text == null ? "" : text).length() * .55 * size; }
    public double Height(int role, double size, String text, double width, int maxLines, int[] lines) {
        lines[0] = Wrap(size, text, width).size();
        return (maxLines > 0 ? Math.min(maxLines, lines[0]) : lines[0]) * 1.3 * size;
    }
    static List<String> Wrap(double size, String text, double width) {
        var result = new ArrayList<String>();
        if (text == null || text.isEmpty() || size <= 0 || width <= 0) return result;
        int capacity = Math.max(1, (int)Math.floor(width / (.55 * size) + 1e-9));
        for (String paragraph : text.replace("\r\n", "\n").split("\n", -1)) {
            String line = "";
            for (String word : paragraph.split(" +")) {
                if (word.isEmpty()) continue;
                if (!line.isEmpty() && line.length() + 1 + word.length() <= capacity) { line += " " + word; continue; }
                if (!line.isEmpty()) { result.add(line); line = ""; }
                int offset = 0;
                while (word.length() - offset > capacity) { result.add(word.substring(offset, offset + capacity)); offset += capacity; }
                line = word.substring(offset);
            }
            result.add(line);
        }
        return result;
    }
}
