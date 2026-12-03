package com.riseon.ads.admobnative;

import android.text.Layout;
import android.text.TextUtils;
import android.view.View;
import android.widget.TextView;

final class NativeTextLayout {
    private NativeTextLayout() { }
    static boolean fitting;
    private static final java.util.WeakHashMap<TextView, int[]> limits = new java.util.WeakHashMap<>();

    // Run after global layout callbacks have finished changing line limits.
    static void Watch(TextView text) {
        text.addOnAttachStateChangeListener(new View.OnAttachStateChangeListener() {
            final android.view.ViewTreeObserver.OnPreDrawListener fit = () -> {
                Fit(text);
                return true;
            };
            @Override public void onViewAttachedToWindow(View view) {
                text.getViewTreeObserver().addOnPreDrawListener(fit);
            }
            @Override public void onViewDetachedFromWindow(View view) {
                marqueeScroll.remove(text);
                if (text.getViewTreeObserver().isAlive()) {
                    text.getViewTreeObserver().removeOnPreDrawListener(fit);
                }
            }
        });
    }

    // A later measure may give the same text a larger box.
    static void Restore(TextView text) {
        if (fitting) return;
        int[] limit = limits.remove(text);
        if (limit == null || text.getMaxLines() != limit[1]) return;
        fitting = true;
        try { text.setMaxLines(limit[0]); }
        finally { fitting = false; }
    }

    // Include fallback-font ascent and descent before choosing a row arrangement.
    static int LineBoxHeight(TextView text) {
        android.text.TextPaint paint = new android.text.TextPaint(text.getPaint());
        int width = Math.max(1, (int) Math.ceil(Layout.getDesiredWidth(text.getText(), paint)));
        Layout layout = Measure(text, width, paint);
        int height = 0;
        for (int line = 0; line < layout.getLineCount(); ++line) {
            height = Math.max(height, layout.getLineBottom(line) - layout.getLineTop(line));
        }
        return Math.max(1, height);
    }

    // Match TextView shaping instead of estimating Unicode widths.
    static Layout Measure(TextView text, int width, android.text.TextPaint paint) {
        return Measure(text, width, paint, Integer.MAX_VALUE, false);
    }

    // Last-line spacing follows the final line cap and ellipsis.
    private static Layout Measure(TextView text, int width, android.text.TextPaint paint,
            int lines, boolean end) {
        CharSequence value = text.getText();
        if (text.getTransformationMethod() != null) {
            CharSequence transformed = text.getTransformationMethod().getTransformation(value, text);
            if (transformed != null) value = transformed;
        }
        android.text.TextDirectionHeuristic direction;
        switch (text.getTextDirection()) {
            case View.TEXT_DIRECTION_ANY_RTL: direction = android.text.TextDirectionHeuristics.ANYRTL_LTR; break;
            case View.TEXT_DIRECTION_LTR: direction = android.text.TextDirectionHeuristics.LTR; break;
            case View.TEXT_DIRECTION_RTL: direction = android.text.TextDirectionHeuristics.RTL; break;
            case View.TEXT_DIRECTION_LOCALE: direction = android.text.TextDirectionHeuristics.LOCALE; break;
            case View.TEXT_DIRECTION_FIRST_STRONG_RTL: direction = android.text.TextDirectionHeuristics.FIRSTSTRONG_RTL; break;
            default: direction = text.getLayoutDirection() == View.LAYOUT_DIRECTION_RTL
                    ? android.text.TextDirectionHeuristics.FIRSTSTRONG_RTL
                    : android.text.TextDirectionHeuristics.FIRSTSTRONG_LTR;
        }
        android.text.StaticLayout.Builder builder = android.text.StaticLayout.Builder.obtain(
                value, 0, value.length(), new android.text.TextPaint(paint), Math.max(1, width))
                .setTextDirection(direction)
                .setIncludePad(text.getIncludeFontPadding())
                .setBreakStrategy(text.getBreakStrategy())
                .setHyphenationFrequency(text.getHyphenationFrequency())
                .setLineSpacing(text.getLineSpacingExtra(), text.getLineSpacingMultiplier())
                .setMaxLines(Math.max(1, lines));
        if (end) builder.setEllipsize(TextUtils.TruncateAt.END).setEllipsizedWidth(Math.max(1, width));
        if (android.os.Build.VERSION.SDK_INT >= 28) builder.setUseLineSpacingFromFallbacks(text.isFallbackLineSpacing());
        if (android.os.Build.VERSION.SDK_INT >= 26) builder.setJustificationMode(text.getJustificationMode());
        if (android.os.Build.VERSION.SDK_INT >= 35) BoundsApi.Copy(text, builder);
        return builder.build();
    }

    // Fit the visible container before validating the asset's geometry.
    static void FitWithin(TextView text) {
        if (fitting || text == null || text.getWidth() <= 0 || text.getHeight() <= 0) return;
        android.graphics.Rect visible = new android.graphics.Rect(0, 0, text.getWidth(), text.getHeight());
        int x = text.getLeft(), y = text.getTop();
        android.view.ViewParent parent = text.getParent();
        while (parent instanceof android.view.ViewGroup) {
            android.view.ViewGroup group = (android.view.ViewGroup) parent;
            if (group.getClipChildren()) {
                int left = group.getClipToPadding() ? group.getPaddingLeft() : 0;
                int top = group.getClipToPadding() ? group.getPaddingTop() : 0;
                int right = group.getWidth() - (group.getClipToPadding() ? group.getPaddingRight() : 0);
                int bottom = group.getHeight() - (group.getClipToPadding() ? group.getPaddingBottom() : 0);
                if (!visible.intersect(left - x, top - y, right - x, bottom - y)) return;
            }
            x += group.getLeft() - group.getScrollX();
            y += group.getTop() - group.getScrollY();
            parent = group.getParent();
        }
        if (visible.left != 0 || visible.top != 0 || visible.width() != text.getWidth()
                || visible.height() != text.getHeight()) {
            int left = text.getLeft() + visible.left, top = text.getTop() + visible.top;
            fitting = true;
            try {
                text.measure(View.MeasureSpec.makeMeasureSpec(visible.width(), View.MeasureSpec.EXACTLY),
                        View.MeasureSpec.makeMeasureSpec(visible.height(), View.MeasureSpec.EXACTLY));
                text.layout(left, top, left + visible.width(), top + visible.height());
            } finally { fitting = false; }
        }
        Fit(text);
    }

    static boolean Fits(TextView text) {
        FitWithin(text);
        Layout painted = text.getLayout();
        if (painted == null || text.getMaxLines() <= 0) return false;
        int lines = Math.min(text.getMaxLines(), painted.getLineCount());
        int room = text.getHeight() - text.getCompoundPaddingTop() - text.getCompoundPaddingBottom();
        if (lines <= 0 || painted.getLineBottom(lines - 1) > room) return false;
        Layout measured = Measure(text, painted.getWidth(), text.getPaint(), lines,
                text.getEllipsize() != TextUtils.TruncateAt.MARQUEE);
        if (measured.getLineBottom(Math.min(lines, measured.getLineCount()) - 1) > room) return false;
        if (text.getEllipsize() == TextUtils.TruncateAt.MARQUEE && lines == 1) return true;
        int last = lines - 1;
        return text.getEllipsize() == TextUtils.TruncateAt.END && painted.getEllipsisCount(last) > 0
                || painted.getLineEnd(last) >= text.length();
    }

    private static Layout MeasureFixed(TextView text) {
        text.forceLayout();
        text.measure(View.MeasureSpec.makeMeasureSpec(text.getWidth(), View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(text.getHeight(), View.MeasureSpec.EXACTLY));
        text.layout(text.getLeft(), text.getTop(), text.getRight(), text.getBottom());
        return text.getLayout();
    }

    // Keep the final box fixed; only complete line boxes may be painted.
    static void Fit(TextView text) {
        if (fitting || text.getWidth() <= 0 || text.getHeight() <= 0) return;
        Layout layout = text.getLayout();
        // A size change can clear the Layout before TextView rebuilds it in onDraw.
        int expectedWidth = Math.max(1, text.getWidth()
                - text.getCompoundPaddingLeft() - text.getCompoundPaddingRight());
        boolean staleWidth = layout != null && text.getEllipsize() != TextUtils.TruncateAt.MARQUEE
                && layout.getWidth() != expectedWidth;
        if (layout == null || staleWidth) {
            fitting = true;
            try {
                if (staleWidth) text.setText(text.getText());
                layout = MeasureFixed(text);
            }
            finally { fitting = false; }
            if (layout == null) return;
        }
        int room = Math.max(0, text.getHeight()
                - text.getCompoundPaddingTop() - text.getCompoundPaddingBottom());
        Layout natural = Measure(text, text.getWidth() - text.getCompoundPaddingLeft()
                - text.getCompoundPaddingRight(), text.getPaint());
        int lines = 0;
        int ceiling = Math.min(text.getMaxLines(), natural.getLineCount());
        boolean scrolling = text.getEllipsize() == TextUtils.TruncateAt.MARQUEE && ceiling == 1;
        int width = scrolling ? layout.getWidth() : natural.getWidth();
        for (int count = 1; count <= ceiling; ++count) {
            Layout candidate = Measure(text, width, text.getPaint(), count, !scrolling);
            int last = Math.min(count, candidate.getLineCount()) - 1;
            if (candidate.getLineBottom(last) > room) break;
            lines = count;
        }
        int limit = lines;
        boolean marquee = text.getEllipsize() == TextUtils.TruncateAt.MARQUEE && limit == 1;
        if (text.getMaxLines() == limit
                && (marquee || text.getEllipsize() == TextUtils.TruncateAt.END)) return;
        int[] previous = limits.get(text);
        int allocation = previous != null && text.getMaxLines() == previous[1]
                ? previous[0] : text.getMaxLines();
        fitting = true;
        try {
            if (!marquee) text.setEllipsize(TextUtils.TruncateAt.END);
            text.setMaxLines(limit);
            text.setText(text.getText());
            // Ellipsis and fallback fonts can change the last line's descent.
            for (;;) {
                layout = MeasureFixed(text);
                if (limit == 0 || layout == null || layout.getLineCount() == 0
                        || layout.getLineBottom(Math.min(limit, layout.getLineCount()) - 1) <= room) break;
                text.setMaxLines(--limit);
                text.setText(text.getText());
            }
            limits.put(text, new int[] { allocation, limit });
        } finally {
            fitting = false;
        }
    }

    private static final class InkSnapshot {
        final String key;
        final android.graphics.Rect bounds;
        InkSnapshot(String key, android.graphics.Rect bounds) { this.key = key; this.bounds = bounds; }
    }
    private static final java.util.WeakHashMap<Layout, InkSnapshot> inkBounds = new java.util.WeakHashMap<>();
    private static final java.util.WeakHashMap<TextView, int[]> inkPadding = new java.util.WeakHashMap<>();
    private static final java.util.LinkedHashMap<String, android.graphics.Rect> sharedInkBounds =
            new java.util.LinkedHashMap<String, android.graphics.Rect>(128, .75f, true) {
                @Override
                protected boolean removeEldestEntry(java.util.Map.Entry<String, android.graphics.Rect> entry) {
                    return size() > 128;
                }
            };


    // BoringLayout can reuse its instance for different text and widths.
    private static String InkKey(Layout layout) {
        return InkKey(layout, layout.getLineCount());
    }

    private static String InkKey(Layout layout, int lineLimit) {
        android.text.TextPaint paint = layout.getPaint();
        StringBuilder key = new StringBuilder(layout.getText().toString());
        key.append('|').append(layout.getWidth()).append('|').append(layout.getHeight())
                .append('|').append(layout.getAlignment()).append('|').append(layout.getEllipsizedWidth())
                .append('|').append(paint.getTextSize()).append('|').append(paint.getTextScaleX())
                .append('|').append(paint.getTextSkewX()).append('|').append(paint.getTypeface())
                .append('|').append(paint.getFlags()).append('|').append(paint.isFakeBoldText())
                .append('|').append(paint.getLetterSpacing()).append('|').append(paint.getAlpha())
                .append('|').append(paint.getFontFeatureSettings())
                .append('|').append(paint.getTextLocales()).append('|').append(paint.getTextAlign());
        if (android.os.Build.VERSION.SDK_INT >= 26) key.append('|').append(paint.getFontVariationSettings());
        if (android.os.Build.VERSION.SDK_INT >= 29) key.append('|').append(paint.getWordSpacing());
        for (int line = 0; line < Math.min(lineLimit, layout.getLineCount()); ++line) {
            key.append('|').append(layout.getLineStart(line)).append(',').append(layout.getLineEnd(line))
                    .append(',').append(layout.getLineTop(line)).append(',').append(layout.getLineBottom(line))
                    .append(',').append(layout.getLineLeft(line)).append(',').append(layout.getLineRight(line))
                    .append(',').append(layout.getEllipsisStart(line)).append(',').append(layout.getEllipsisCount(line));
        }
        return key.toString();
    }

    // Rasterize the shaped layout, including fallback fonts and combining marks.
    private static android.graphics.Rect Ink(TextView text, Layout layout) {
        boolean cacheable = !(layout.getText() instanceof android.text.Spanned);
        int lines = Math.min(text.getMaxLines(), layout.getLineCount());
        int height = Math.max(1, lines > 0 ? layout.getLineBottom(lines - 1) : 1);
        height = Math.min(height, Math.max(1, layout.getHeight()));
        String key = cacheable ? InkKey(layout, lines) + "|visibleHeight=" + height : null;
        InkSnapshot cached = inkBounds.get(layout);
        if (cacheable && cached != null && key.equals(cached.key)) return cached.bounds;
        android.graphics.Rect shared = cacheable ? sharedInkBounds.get(key) : null;
        if (shared != null) {
            inkBounds.put(layout, new InkSnapshot(key, shared));
            return shared;
        }
        int margin = Math.max(8, (int) Math.ceil(layout.getPaint().getTextSize() * 2));
        int width = layout.getWidth();
        android.graphics.Bitmap bitmap = android.graphics.Bitmap.createBitmap(
                width + 2 * margin, height, android.graphics.Bitmap.Config.ALPHA_8);
        android.graphics.Canvas canvas = new android.graphics.Canvas(bitmap);
        canvas.translate(margin, 0);
        layout.draw(canvas);
        int stride = bitmap.getRowBytes();
        java.nio.ByteBuffer pixels = java.nio.ByteBuffer.allocate(bitmap.getAllocationByteCount());
        bitmap.copyPixelsToBuffer(pixels);
        int left = 0, right = width;
        for (int y = 0; y < height; ++y) {
            int row = y * stride;
            for (int x = 0; x < margin; ++x) {
                if (pixels.get(row + x) != 0) left = Math.min(left, x - margin);
            }
            for (int x = margin + width; x < bitmap.getWidth(); ++x) {
                if (pixels.get(row + x) != 0) right = Math.max(right, x - margin + 1);
            }
        }
        bitmap.recycle();
        android.graphics.Rect bounds = new android.graphics.Rect(left, 0, right, height);
        if (cacheable) {
            inkBounds.put(layout, new InkSnapshot(key, bounds));
            sharedInkBounds.put(key, bounds);
        }
        return bounds;
    }

    // Reserve overhang inside the final view, never beyond a clipped parent.
    static boolean ReserveInk(TextView text) {
        Layout layout = text.getLayout();
        if (layout == null || text.getEllipsize() == TextUtils.TruncateAt.MARQUEE) return false;
        int width = Math.max(1, text.getMeasuredWidth()
                - text.getCompoundPaddingLeft() - text.getCompoundPaddingRight());
        if (width <= 1 || layout.getWidth() != width) return false;
        android.graphics.Rect ink = Ink(text, layout);
        int left = Math.max(0, -ink.left), right = Math.max(0, ink.right - layout.getWidth());
        int[] saved = inkPadding.get(text);
        if (saved == null) saved = new int[] { text.getPaddingLeft(), text.getPaddingRight(), 0, 0 };
        else if (text.getPaddingLeft() != saved[0] + saved[2]
                || text.getPaddingRight() != saved[1] + saved[3]) {
            saved = new int[] { text.getPaddingLeft(), text.getPaddingRight(), 0, 0 };
        }
        left = Math.max(left, saved[2]); right = Math.max(right, saved[3]);
        if (left == saved[2] && right == saved[3]) return false;
        saved[2] = left; saved[3] = right;
        inkPadding.put(text, saved);
        text.setPadding(saved[0] + left, text.getPaddingTop(), saved[1] + right, text.getPaddingBottom());
        return true;
    }

    // Public API 35 methods, while keeping the package's API 34 compile target.
    private static final class BoundsApi {
        static final java.lang.reflect.Method use = Find(TextView.class, "getUseBoundsForWidth");
        static final java.lang.reflect.Method shift = Find(TextView.class, "getShiftDrawingOffsetForStartOverhang");
        static final java.lang.reflect.Method setUse = Find(android.text.StaticLayout.Builder.class,
                "setUseBoundsForWidth", boolean.class);
        static final java.lang.reflect.Method setShift = Find(android.text.StaticLayout.Builder.class,
                "setShiftDrawingOffsetForStartOverhang", boolean.class);
        private static java.lang.reflect.Method Find(Class<?> type, String name, Class<?>... arguments) {
            try { return type.getMethod(name, arguments); }
            catch (NoSuchMethodException ignored) { return null; }
        }
        static boolean Get(TextView text, java.lang.reflect.Method method) {
            if (method == null) return false;
            try { return (Boolean) method.invoke(text); }
            catch (ReflectiveOperationException ignored) { return false; }
        }
        static void Copy(TextView text, android.text.StaticLayout.Builder builder) {
            try {
                if (setUse != null) setUse.invoke(builder, Get(text, use));
                if (setShift != null) setShift.invoke(builder, Get(text, shift));
            } catch (ReflectiveOperationException ignored) { }
        }
    }

    private static final java.util.WeakHashMap<Layout, InkSnapshot> marqueeBounds = new java.util.WeakHashMap<>();
    private static final java.util.WeakHashMap<TextView, MarqueeState> marqueeScroll = new java.util.WeakHashMap<>();
    private static final class MarqueeState {
        String key;
        long startedAt;
        long lastDraw;
    }

    // Sample both shaped ends without allocating TextView's million-pixel layout.
    private static android.graphics.Rect MarqueeInk(TextView text, Layout layout) {
        String key = InkKey(layout);
        if (android.os.Build.VERSION.SDK_INT >= 35) key += "|" + BoundsApi.Get(text, BoundsApi.use)
                + "|" + BoundsApi.Get(text, BoundsApi.shift);
        boolean cacheable = !(layout.getText() instanceof android.text.Spanned);
        InkSnapshot cached = marqueeBounds.get(layout);
        if (cacheable && cached != null && key.equals(cached.key)) return cached.bounds;
        int margin = Math.max(8, (int) Math.ceil(layout.getPaint().getTextSize() * 2));
        int height = Math.max(1, layout.getHeight());
        int left = (int) Math.floor(layout.getLineLeft(0));
        int right = (int) Math.ceil(layout.getLineRight(0));
        android.graphics.Bitmap bitmap = android.graphics.Bitmap.createBitmap(
                2 * margin, height, android.graphics.Bitmap.Config.ALPHA_8);
        java.nio.ByteBuffer pixels = java.nio.ByteBuffer.allocate(bitmap.getAllocationByteCount());
        int stride = bitmap.getRowBytes();
        for (int edge = 0; edge < 2; ++edge) {
            int origin = edge == 0 ? left : right;
            bitmap.eraseColor(android.graphics.Color.TRANSPARENT);
            android.graphics.Canvas canvas = new android.graphics.Canvas(bitmap);
            canvas.translate(margin - origin, 0);
            layout.draw(canvas);
            pixels.clear();
            bitmap.copyPixelsToBuffer(pixels);
            int first = 2 * margin, last = -1;
            for (int y = 0; y < height; ++y) {
                int row = y * stride;
                for (int x = 0; x < 2 * margin; ++x) {
                    if (pixels.get(row + x) == 0) continue;
                    first = Math.min(first, x);
                    last = Math.max(last, x);
                }
            }
            if (edge == 0 && last >= 0) left = origin + first - margin;
            if (edge == 1 && last >= 0) right = origin + last - margin + 1;
        }
        bitmap.recycle();
        android.graphics.Rect bounds = new android.graphics.Rect(left, 0, Math.max(left, right), height);
        if (cacheable) marqueeBounds.put(layout, new InkSnapshot(key, bounds));
        return bounds;
    }

    // Scroll the complete ink extent, with a pause at each readable endpoint.
    private static boolean DrawMarquee(TextView text, android.graphics.Canvas canvas, Layout layout) {
        if (layout.getLineCount() != 1 || text.getMaxLines() != 1) return false;
        layout.getPaint().setColor(text.getCurrentTextColor());
        layout.getPaint().drawableState = text.getDrawableState();
        android.graphics.Rect ink = MarqueeInk(text, layout);
        int available = Math.max(0, text.getWidth()
                - text.getCompoundPaddingLeft() - text.getCompoundPaddingRight());
        int distance = Math.max(0, ink.width() - available);
        String key = InkKey(layout) + "|" + ink.left + "|" + ink.right + "|" + available;
        long now = android.os.SystemClock.uptimeMillis();
        MarqueeState state = marqueeScroll.get(text);
        if (state == null || !key.equals(state.key) || now - state.lastDraw > 500L) {
            state = new MarqueeState();
            state.key = key;
            state.startedAt = now;
            marqueeScroll.put(text, state);
        }
        state.lastDraw = now;
        int offset = 0;
        if (distance > 0 && text.isSelected()) {
            float speed = Math.max(1f, 30f * text.getResources().getDisplayMetrics().density);
            long travel = Math.max(1L, (long) Math.ceil(distance * 1000f / speed));
            long cycle = travel + 2400L;
            long elapsed = Math.max(0L, now - state.startedAt);
            int repeats = text.getMarqueeRepeatLimit();
            if (repeats < 0 || elapsed / cycle < repeats) {
                long phase = elapsed % cycle;
                offset = (int) Math.min(distance, Math.max(0L, phase - 1200L) * speed / 1000f);
                if (text.isAttachedToWindow() && text.isShown()) text.postInvalidateOnAnimation();
            }
        }
        boolean rtl = layout.getParagraphDirection(0) < 0;
        int x = rtl ? text.getWidth() - text.getCompoundPaddingRight() - ink.right + offset
                : text.getCompoundPaddingLeft() - ink.left - offset;
        if (distance == 0) {
            int gravity = android.view.Gravity.getAbsoluteGravity(text.getGravity(), text.getLayoutDirection())
                    & android.view.Gravity.HORIZONTAL_GRAVITY_MASK;
            if (gravity == android.view.Gravity.CENTER_HORIZONTAL) x += (rtl ? -1 : 1) * (available - ink.width()) / 2;
            else if (gravity == android.view.Gravity.RIGHT && !rtl) x += available - ink.width();
            else if (gravity == android.view.Gravity.LEFT && rtl) x -= available - ink.width();
        }
        DrawLayout(text, canvas, layout, x);
        return true;
    }

    // TextView clips at its advance box; keep the reserved ink area drawable.
    static boolean DrawInk(TextView text, android.graphics.Canvas canvas) {
        Layout layout = text.getLayout();
        if (layout == null) return false;
        if (text.getEllipsize() == TextUtils.TruncateAt.MARQUEE) return DrawMarquee(text, canvas, layout);
        android.graphics.Rect ink = Ink(text, layout);
        if (ink.left >= 0 && ink.right <= layout.getWidth()) return false;
        DrawLayout(text, canvas, layout, text.getCompoundPaddingLeft());
        return true;
    }

    private static void DrawLayout(TextView text, android.graphics.Canvas canvas, Layout layout, int x) {
        int top = text.getExtendedPaddingTop();
        int room = text.getHeight() - top - text.getExtendedPaddingBottom();
        int gravity = text.getGravity() & android.view.Gravity.VERTICAL_GRAVITY_MASK;
        if (gravity == android.view.Gravity.CENTER_VERTICAL) top += Math.max(0, (room - layout.getHeight()) / 2);
        else if (gravity == android.view.Gravity.BOTTOM) top += Math.max(0, room - layout.getHeight());
        layout.getPaint().setColor(text.getCurrentTextColor());
        layout.getPaint().drawableState = text.getDrawableState();
        int save = canvas.save();
        canvas.clipRect(0, 0, text.getWidth(), text.getHeight());
        canvas.translate(x - text.getScrollX(), top - text.getScrollY());
        layout.draw(canvas);
        canvas.restoreToCount(save);
    }
}