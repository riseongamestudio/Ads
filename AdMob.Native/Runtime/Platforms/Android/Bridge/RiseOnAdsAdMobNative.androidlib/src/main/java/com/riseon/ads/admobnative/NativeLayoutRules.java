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

    // A weighted listing can contain its own icon, margins or control reserve.
    // The CTA must release those widths as well as the usable text floor.
    static int ListingOverhead(View view) {
        int fixed = view.getPaddingLeft() + view.getPaddingRight();
        if (!(view instanceof android.widget.LinearLayout)) return fixed;
        android.widget.LinearLayout row = (android.widget.LinearLayout) view;
        if (row.getOrientation() != android.widget.LinearLayout.HORIZONTAL) {
            // Follow the first text row: a compact identity puts its headline
            // beside the inline badge rather than above that secondary row.
            for (int index = 0; index < row.getChildCount(); ++index) {
                View child = row.getChildAt(index);
                if (child.getVisibility() == View.GONE) continue;
                ViewGroup.LayoutParams params = child.getLayoutParams();
                if (params instanceof ViewGroup.MarginLayoutParams) {
                    ViewGroup.MarginLayoutParams margins = (ViewGroup.MarginLayoutParams) params;
                    fixed += margins.leftMargin + margins.rightMargin;
                }
                return fixed + ListingOverhead(child);
            }
            return fixed;
        }
        for (int index = 0; index < row.getChildCount(); ++index) {
            View child = row.getChildAt(index);
            if (child.getVisibility() == View.GONE) continue;
            ViewGroup.LayoutParams params = child.getLayoutParams();
            if (params instanceof android.widget.LinearLayout.LayoutParams) {
                android.widget.LinearLayout.LayoutParams lp =
                        (android.widget.LinearLayout.LayoutParams) params;
                fixed += lp.leftMargin + lp.rightMargin;
                fixed += lp.weight > 0 ? ListingOverhead(child)
                        : params.width > 0 ? params.width : child.getMeasuredWidth();
            } else fixed += child.getMeasuredWidth();
        }
        return fixed;
    }

    static boolean KeepIdentityIcon(TextView headline, int width, int icon, int gap) {
        float density = headline.getResources().getDisplayMetrics().density;
        int room = width - icon - gap;
        if (room < ListingFloor(width, density)) return false;
        Layout layout = NativeTextLayout.Measure(headline, room, headline.getPaint());
        return layout.getHeight() <= 2 * icon;
    }

    // Fit useful children inside both panel edges before choosing their size.
    static int PanelInset(float density) { return Math.round(8 * density); }

    static int PanelRoom(int height, float density) {
        return Math.max(1, height - 2 * PanelInset(density));
    }

    static int PanelMinimum(float density, int safeBottom) {
        return Math.round(32 * density) + 2 * PanelInset(density) + safeBottom;
    }

    // Requested panel height is a maximum when a width-bound creative and
    // complete listing cannot spend it. Remove slack from the window itself;
    // never move it to a top reserve, internal seam or phantom footer.
    static int FittedPanelHeight(int requested, int unused) {
        return Math.max(1, requested - Math.max(0, unused));
    }

    static android.view.WindowInsets HostInsets(android.content.Context context) {
        while (context instanceof android.content.ContextWrapper
                && !(context instanceof android.app.Activity)) {
            android.content.Context base = ((android.content.ContextWrapper) context).getBaseContext();
            if (base == context) return null;
            context = base;
        }
        if (!(context instanceof android.app.Activity)) return null;
        android.view.Window window = ((android.app.Activity) context).getWindow();
        return window == null ? null : window.getDecorView().getRootWindowInsets();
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

    // Re-evaluate after controls, insets and the shared CTA settle at final
    // widths. Only a changed layout signature starts another allocation pass.
    static void WatchAllocation(View block, View host, int heightLimit,
            TextView headline, TextView advertiser, TextView body, View action) {
        final int[] previous = { -1, -1, -1, -1 };
        Runnable fit = () -> {
            int width = block.getWidth();
            int height = Math.min(heightLimit, host.getHeight());
            if (width <= 0 || height <= 0) return;
            int headlineWidth = headline == null ? 0 : headline.getWidth();
            int advertiserWidth = advertiser == null ? 0 : advertiser.getWidth();
            if (previous[0] == width && previous[1] == height
                    && previous[2] == headlineWidth && previous[3] == advertiserWidth) return;
            previous[0] = width; previous[1] = height;
            previous[2] = headlineWidth; previous[3] = advertiserWidth;
            android.widget.LinearLayout.LayoutParams gap =
                    action.getLayoutParams() instanceof android.widget.LinearLayout.LayoutParams
                    ? (android.widget.LinearLayout.LayoutParams) action.getLayoutParams() : null;
            int standard = Math.round(12 * block.getResources().getDisplayMetrics().density);
            int minimum = Math.round(8 * block.getResources().getDisplayMetrics().density);
            boolean flexible = gap != null && gap.topMargin > 0;
            if (flexible) { gap.topMargin = minimum; action.setLayoutParams(gap); }
            Allocate(block, width, height, headline, advertiser, body);
            if (flexible) {
                // Keep the standard gap whenever the fully allocated copy fits.
                gap.topMargin = standard;
                action.setLayoutParams(gap);
                if (Measure(block, width) > height) {
                    gap.topMargin = minimum;
                    action.setLayoutParams(gap);
                    Measure(block, width);
                }
            }
        };
        block.getViewTreeObserver().addOnGlobalLayoutListener(fit::run);
        block.post(fit);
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