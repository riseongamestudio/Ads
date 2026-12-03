package com.riseon.ads.admobnative;

import android.graphics.Rect;
import android.text.Layout;
import android.text.TextUtils;
import android.view.View;
import android.view.ViewGroup;
import android.widget.TextView;

final class NativeLayoutRules {
    private NativeLayoutRules() { }

    static int ListingFloor(int width, float density) {
        return Math.min(Math.round(120 * density), Math.round(width * .4f));
    }

    static int ActionCap(int available, int contentWidth, int gap, float density) {
        return Math.max(1, Math.min(Math.round(360 * density),
                available - gap - ListingFloor(contentWidth, density)));
    }

    static boolean KeepIdentityIcon(TextView headline, int width, int icon, int gap) {
        float density = headline.getResources().getDisplayMetrics().density;
        int room = width - icon - gap;
        if (room < ListingFloor(width, density)) return false;
        Layout layout = NativeTextLayout.Measure(headline, room, headline.getPaint());
        return layout.getHeight() <= 2 * icon;
    }

    static int SlotFloor(float density) { return (int) Math.ceil(120 * density); }

    static boolean IdentityInsteadOfSlot(int room, float density) {
        return room < SlotFloor(density);
    }

    static boolean PreferStacked(int height, int mediaHeight, float density) {
        return height - mediaHeight > Math.round(48 * density);
    }

    // Use the drawn mark in both axes, including an inline attribution.
    static Rect BesideMark(Rect mark, int width, int height, boolean left, int gap) {
        int x = left ? mark.right + gap : mark.left - gap - width;
        return new Rect(x, mark.top, x + width, mark.top + height);
    }

    static void Lines(TextView text, int lines, boolean marquee) {
        if (text == null) return;
        TextUtils.TruncateAt mode = marquee && lines == 1
                ? TextUtils.TruncateAt.MARQUEE : TextUtils.TruncateAt.END;
        if (text.getMaxLines() == lines && text.getEllipsize() == mode) return;
        text.setSingleLine(false);
        text.setHorizontallyScrolling(mode == TextUtils.TruncateAt.MARQUEE);
        text.setMaxLines(lines);
        text.setEllipsize(mode);
        text.setMarqueeRepeatLimit(-1);
        text.setSelected(mode == TextUtils.TruncateAt.MARQUEE);
        // setMaxLines alone can retain a stale StaticLayout.
        text.setText(text.getText());
    }

    static int Measure(View block, int width) {
        block.forceLayout();
        block.measure(View.MeasureSpec.makeMeasureSpec(Math.max(1, width), View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED));
        return block.getMeasuredHeight();
    }

    static boolean Truncated(TextView text) {
        Layout layout = text.getLayout();
        if (layout == null || layout.getLineCount() == 0) return false;
        int last = Math.min(text.getMaxLines(), layout.getLineCount()) - 1;
        if (last < 0) return true;
        int room = text.getMeasuredWidth() - text.getCompoundPaddingLeft() - text.getCompoundPaddingRight();
        return layout.getEllipsisCount(last) > 0 || layout.getLineEnd(last) < text.length()
                || text.getEllipsize() == TextUtils.TruncateAt.MARQUEE && layout.getLineWidth(0) > room;
    }

    // Spend whole lines in one order across faces, panels, rails and cells.
    static void Allocate(View block, int width, int height, TextView headline,
            TextView advertiser, TextView body) {
        Allocate(block, width, height, headline, advertiser, body, Integer.MAX_VALUE);
    }

    static void Allocate(View block, int width, int height, TextView headline,
            TextView advertiser, TextView body, int bodyLines) {
        boolean hasBody = body != null && !TextUtils.isEmpty(body.getText());
        if (headline != null && headline.getVisibility() == View.VISIBLE) Lines(headline, 1, false);
        if (advertiser != null && advertiser.getVisibility() == View.VISIBLE) Lines(advertiser, 1, false);
        if (hasBody) { Lines(body, 1, false); body.setVisibility(View.GONE); }
        Measure(block, width);
        Grow(headline, block, width, height);
        Grow(advertiser, block, width, height);
        if (hasBody) {
            body.setVisibility(View.VISIBLE);
            if (Measure(block, width) > height) body.setVisibility(View.GONE);
            else Grow(body, block, width, height, bodyLines);
        }
        Measure(block, width);
    }

    static void Grow(TextView text, View block, int width, int height) {
        Grow(text, block, width, height, Integer.MAX_VALUE);
    }

    private static void Grow(TextView text, View block, int width, int height, int maxLines) {
        if (text == null || text.getVisibility() != View.VISIBLE || text.length() == 0) return;
        boolean wasMarquee = text.getEllipsize() == TextUtils.TruncateAt.MARQUEE;
        Lines(text, Math.max(1, text.getMaxLines()), false);
        Measure(block, width);
        int ceiling = Math.max(1, Math.min(maxLines, height / Math.max(1, text.getLineHeight())));
        while (text.getMaxLines() < ceiling && Truncated(text)) {
            int old = text.getMaxLines();
            Lines(text, old + 1, false);
            if (Measure(block, width) > height) {
                Lines(text, old, wasMarquee);
                Measure(block, width);
                return;
            }
        }
    }
}