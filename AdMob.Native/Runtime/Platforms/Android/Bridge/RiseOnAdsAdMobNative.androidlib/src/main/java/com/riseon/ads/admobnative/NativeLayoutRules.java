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
        return width - icon - gap >= ListingFloor(width, density);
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

    // Marks constrain a control only when their actual visible bounds cross
    // its row. A mark corner is never a reason to move a control onto media.
    static Rect ControlPosition(Rect proposed, Rect safe, Rect badge, Rect choices,
            boolean left, int gap) {
        return ControlPosition(proposed, safe, badge, choices, left, gap, new Rect[0]);
    }

    static Rect ControlPosition(Rect proposed, Rect safe, Rect badge, Rect choices,
            boolean left, int gap, Rect[] assets) {
        Rect box = new Rect(proposed);
        box.offset(Math.max(safe.left - box.left, Math.min(0, safe.right - box.right)),
                Math.max(safe.top - box.top, Math.min(0, safe.bottom - box.bottom)));
        if (ControlFits(box, safe, badge, choices, gap, assets)) return box;
        // Search obstacle boundaries, preserving the configured half of the
        // safe surface. This also protects late mark/asset reflows.
        java.util.ArrayList<Integer> xs = new java.util.ArrayList<>();
        java.util.ArrayList<Integer> ys = new java.util.ArrayList<>();
        xs.add(box.left); xs.add(left ? safe.left : safe.right - box.width());
        ys.add(box.top); ys.add(safe.top);
        java.util.ArrayList<Rect> obstacles = new java.util.ArrayList<>();
        for (Rect asset : assets) obstacles.add(asset);
        for (Rect mark : new Rect[] { badge, choices }) {
            if (mark.isEmpty()) continue;
            Rect expanded = new Rect(mark); expanded.inset(-gap, -gap);
            obstacles.add(expanded);
        }
        for (Rect obstacle : obstacles) {
            xs.add(obstacle.left - box.width()); xs.add(obstacle.right);
            ys.add(obstacle.top - box.height()); ys.add(obstacle.bottom);
        }
        Rect best = null; long distance = Long.MAX_VALUE;
        for (int x : xs) for (int y : ys) {
            Rect candidate = new Rect(x, y, x + box.width(), y + box.height());
            if (left ? candidate.centerX() > safe.centerX()
                    : candidate.centerX() < safe.centerX()) continue;
            if (!ControlFits(candidate, safe, badge, choices, gap, assets)) continue;
            long delta = (long) (x - proposed.left) * (x - proposed.left)
                    + (long) (y - proposed.top) * (y - proposed.top);
            if (delta < distance) { best = candidate; distance = delta; }
        }
        return best == null ? box : best;
    }

    private static boolean ControlFits(Rect box, Rect safe, Rect badge, Rect choices,
            int gap, Rect[] assets) {
        if (!safe.contains(box)) return false;
        for (Rect asset : assets) if (!asset.isEmpty() && Rect.intersects(box, asset)) return false;
        for (Rect mark : new Rect[] { badge, choices }) {
            if (mark.isEmpty()) continue;
            Rect clearance = new Rect(mark); clearance.inset(-gap, -gap);
            if (Rect.intersects(box, clearance)) return false;
        }
        return true;
    }

    static void Lines(TextView text, int lines, boolean marquee) {
        if (text == null) return;
        NativeTextLayout.Restore(text);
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
        Allocate(block, width, height, headline, advertiser, body, bodyLines, Integer.MAX_VALUE);
    }

    static void Allocate(View block, int width, int height, TextView headline,
            TextView advertiser, TextView body, int bodyLines, int headlineLines) {
        boolean hasBody = body != null && !TextUtils.isEmpty(body.getText());
        if (headline != null && headline.getVisibility() == View.VISIBLE) Lines(headline, 1, false);
        if (advertiser != null && advertiser.getVisibility() == View.VISIBLE) Lines(advertiser, 1, false);
        if (hasBody) { Lines(body, 1, false); body.setVisibility(View.GONE); }
        Measure(block, width);
        Grow(headline, block, width, height, headlineLines);
        Grow(advertiser, block, width, height);
        if (hasBody) {
            body.setVisibility(View.VISIBLE);
            if (Measure(block, width) > height) body.setVisibility(View.GONE);
            else {
                Grow(body, block, width, height, bodyLines);
                // A genuinely one-line field keeps the complete supplied copy.
                // Grow has already proved a second whole line cannot fit.
                if (body.getMaxLines() == 1 && Truncated(body)) Lines(body, 1, true);
                if (!BodyPermitted(body)) body.setVisibility(View.GONE);
            }
        }
        Measure(block, width);
    }

    static boolean BodyPermitted(TextView text) {
        return text != null && text.getMaxLines() == 1
                && text.getEllipsize() == TextUtils.TruncateAt.MARQUEE
                || TextPermitted(text, 90);
    }

    // Outer padding and nested gaps belong to the same final line budget.
    // Keep horizontal geometry, asset sizes and minimum control reserves.
    static void CompressLandscapeSpacing(android.widget.LinearLayout block, float density) {
        int normal = Math.round(12 * density);
        block.setPadding(block.getPaddingLeft(), Math.min(block.getPaddingTop(), normal),
                block.getPaddingRight(), Math.min(block.getPaddingBottom(), normal));
        CompressChildSpacing(block, normal, Math.round(8 * density));
    }

    private static void CompressChildSpacing(ViewGroup block, int normal, int actionGap) {
        for (int i = 0; i < block.getChildCount(); ++i) {
            View child = block.getChildAt(i);
            int gap = child instanceof android.widget.Button ? actionGap : normal;
            if (child.getLayoutParams() instanceof ViewGroup.MarginLayoutParams) {
                ViewGroup.MarginLayoutParams params = (ViewGroup.MarginLayoutParams) child.getLayoutParams();
                params.topMargin = Math.min(params.topMargin, gap);
                params.bottomMargin = Math.min(params.bottomMargin, gap);
            }
            if (child instanceof TextView && !(child instanceof android.widget.Button))
                child.setPadding(child.getPaddingLeft(), Math.min(child.getPaddingTop(), normal),
                        child.getPaddingRight(), Math.min(child.getPaddingBottom(), normal));
            if (child instanceof ViewGroup) CompressChildSpacing((ViewGroup) child, normal, actionGap);
        }
    }

    static boolean TextPermitted(TextView text, int minimumCharacters) {
        if (text == null || text.getVisibility() != View.VISIBLE || text.length() == 0) return true;
        Layout layout = text.getLayout();
        if (layout == null || layout.getLineCount() == 0) return false;
        int last = Math.min(text.getMaxLines(), layout.getLineCount()) - 1;
        if (last < 0) return false;
        int end = layout.getEllipsisCount(last) > 0
                ? layout.getLineStart(last) + layout.getEllipsisStart(last) : layout.getLineEnd(last);
        CharSequence copy = text.getText();
        int characters = Character.codePointCount(copy, 0, copy.length());
        int asian = 0;
        for (int index = 0; index < copy.length();) {
            int code = Character.codePointAt(copy, index);
            Character.UnicodeScript script = Character.UnicodeScript.of(code);
            if (script == Character.UnicodeScript.HAN || script == Character.UnicodeScript.HIRAGANA
                    || script == Character.UnicodeScript.KATAKANA || script == Character.UnicodeScript.HANGUL)
                ++asian;
            index += Character.charCount(code);
        }
        return Character.codePointCount(copy, 0, Math.min(end, copy.length()))
                >= Math.min(asian > characters / 2
                        ? (minimumCharacters + 1) / 2 : minimumCharacters, characters);
    }

    // All body creation paths share the final painted-state guard, including
    // rails whose local fitting loop runs after the common allocator.
    static void WatchBody(TextView body) {
        body.addOnAttachStateChangeListener(new View.OnAttachStateChangeListener() {
            final android.view.ViewTreeObserver.OnPreDrawListener policy = () -> {
                if (body.getVisibility() != View.VISIBLE) return true;
                NativeTextLayout.FitWithin(body);
                if (BodyPermitted(body)) return true;
                body.setVisibility(View.GONE);
                return false;
            };
            @Override public void onViewAttachedToWindow(View view) {
                body.getViewTreeObserver().addOnPreDrawListener(policy);
            }
            @Override public void onViewDetachedFromWindow(View view) {
                if (body.getViewTreeObserver().isAlive())
                    body.getViewTreeObserver().removeOnPreDrawListener(policy);
            }
        });
    }

    // Re-evaluate after controls, insets and the shared CTA settle at final
    // widths. Only a changed layout signature starts another allocation pass.
    static void WatchAllocation(View block, View host, int heightLimit,
            TextView headline, TextView advertiser, TextView body, View action) {
        WatchAllocation(block, host, heightLimit, headline, advertiser, body, action, Integer.MAX_VALUE);
    }

    static void WatchAllocation(View block, View host, int heightLimit,
            TextView headline, TextView advertiser, TextView body, View action, int headlineLines) {
        final long[] previous = { Long.MIN_VALUE };
        Runnable fit = () -> {
            int width = block.getWidth();
            int height = Math.min(heightLimit, host.getHeight());
            if (width <= 0 || height <= 0) return;
            long signature = AllocationSignature(block) ^ ((long) width << 32) ^ height;
            if (previous[0] == signature) return;
            android.widget.LinearLayout.LayoutParams gap =
                    action.getLayoutParams() instanceof android.widget.LinearLayout.LayoutParams
                    ? (android.widget.LinearLayout.LayoutParams) action.getLayoutParams() : null;
            int standard = Math.round(12 * block.getResources().getDisplayMetrics().density);
            int minimum = Math.round(8 * block.getResources().getDisplayMetrics().density);
            boolean flexible = gap != null && gap.topMargin > 0;
            if (flexible) { gap.topMargin = minimum; action.setLayoutParams(gap); }
            Allocate(block, width, height, headline, advertiser, body, Integer.MAX_VALUE, headlineLines);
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
            previous[0] = AllocationSignature(block) ^ ((long) width << 32) ^ height;
        };
        block.getViewTreeObserver().addOnGlobalLayoutListener(fit::run);
        block.post(fit);
    }

    private static long AllocationSignature(View view) {
        long value = view.getVisibility();
        value = value * 31 + view.getWidth(); value = value * 31 + view.getHeight();
        value = value * 31 + view.getPaddingLeft(); value = value * 31 + view.getPaddingRight();
        value = value * 31 + view.getPaddingTop(); value = value * 31 + view.getPaddingBottom();
        if (view instanceof TextView) {
            TextView text = (TextView) view;
            value = value * 31 + text.getMaxLines();
            value = value * 31 + Float.floatToIntBits(text.getTextSize());
        }
        if (view instanceof ViewGroup) {
            ViewGroup group = (ViewGroup) view;
            for (int index = 0; index < group.getChildCount(); ++index)
                value = value * 31 + AllocationSignature(group.getChildAt(index));
        }
        return value;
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