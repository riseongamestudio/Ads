package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.Typeface;
import android.text.Layout;
import android.text.StaticLayout;
import android.text.TextPaint;
import android.util.TypedValue;
import android.widget.TextView;

// The renderer and solver share these fonts and the same StaticLayout settings.
final class NativeTextMeasure implements NativeLayout.INativeTextMeasure {
    private final Context context;
    private final double density;

    NativeTextMeasure(Context context) {
        this.context = context;
        density = context.getResources().getDisplayMetrics().density;
    }

    static Typeface Font(int role) {
        return role == NativeLayout.NativeTextRole.Headline || role == NativeLayout.NativeTextRole.Action
                ? Typeface.create("sans-serif", Typeface.BOLD) : Typeface.create("sans-serif", Typeface.NORMAL);
    }

    static void Configure(TextView view, int role, double size) {
        view.setTypeface(Font(role));
        view.setTextSize(TypedValue.COMPLEX_UNIT_SP, (float) size);
        view.setIncludeFontPadding(false);
        view.setPadding(0, 0, 0, 0);
        view.setLineSpacing(0, 1);
        view.setBreakStrategy(Layout.BREAK_STRATEGY_SIMPLE);
        view.setHyphenationFrequency(Layout.HYPHENATION_FREQUENCY_NONE);
        view.setTextLocales(view.getResources().getConfiguration().getLocales());
        view.setTextDirection(android.view.View.TEXT_DIRECTION_FIRST_STRONG_LTR);
        view.getPaint().setSubpixelText(true);
        if (android.os.Build.VERSION.SDK_INT >= 28) view.setFallbackLineSpacing(true);
    }

    private TextPaint Paint(int role, double size) {
        TextPaint paint = new TextPaint(android.graphics.Paint.ANTI_ALIAS_FLAG);
        paint.setTypeface(Font(role));
        paint.setSubpixelText(true);
        paint.setTextLocales(context.getResources().getConfiguration().getLocales());
        paint.setTextSize(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_SP, (float) size,
                context.getResources().getDisplayMetrics()));
        return paint;
    }

    public double Width(int role, double size, String text) {
        return Paint(role, size).measureText(text == null ? "" : text) / density;
    }

    public double Height(int role, double size, String text, double width, int maxLines, int[] lines) {
        lines[0] = 0;
        if (text == null || text.isEmpty() || width <= 0 || size <= 0) return 0;
        StaticLayout.Builder builder = StaticLayout.Builder.obtain(text, 0, text.length(), Paint(role, size),
                Math.max(1, (int) Math.floor(width * density)))
                .setIncludePad(false).setLineSpacing(0, 1)
                .setBreakStrategy(Layout.BREAK_STRATEGY_SIMPLE)
                .setHyphenationFrequency(Layout.HYPHENATION_FREQUENCY_NONE);
        if (android.os.Build.VERSION.SDK_INT >= 28) builder.setUseLineSpacingFromFallbacks(true);
        StaticLayout layout = builder.build();
        lines[0] = layout.getLineCount();
        int kept = maxLines > 0 ? Math.min(maxLines, lines[0]) : lines[0];
        return layout.getLineBottom(kept - 1) / density;
    }
}
