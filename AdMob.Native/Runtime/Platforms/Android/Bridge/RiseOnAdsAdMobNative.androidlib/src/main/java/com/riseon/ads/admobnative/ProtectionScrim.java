package com.riseon.ads.admobnative;

import android.graphics.Canvas;
import android.graphics.ColorFilter;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.PixelFormat;
import android.graphics.Shader;
import android.graphics.drawable.Drawable;
import android.view.View;

final class ProtectionScrim extends Drawable {
    private final Paint paint = new Paint();
    private final int ramp;
    private int textTop = -1;

    private ProtectionScrim(float density) {
        ramp = Math.round(48 * density);
    }

    static void Attach(View veil, View block) {
        ProtectionScrim scrim = new ProtectionScrim(
                veil.getResources().getDisplayMetrics().density);
        veil.setBackground(scrim);
        veil.setClickable(false);
        veil.setFocusable(false);
        veil.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
        Runnable update = () -> {
            int[] a = new int[2];
            int[] b = new int[2];
            block.getLocationInWindow(a);
            veil.getLocationInWindow(b);
            int top = Math.max(0, a[1] - b[1] + block.getPaddingTop());
            if (top == scrim.textTop) return;
            scrim.textTop = top;
            scrim.paint.setShader(new LinearGradient(0, Math.max(0, top - scrim.ramp),
                    0, Math.max(1, top), 0x00000000, 0xBF000000, Shader.TileMode.CLAMP));
            scrim.invalidateSelf();
        };
        block.addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or, ob) -> update.run());
        veil.addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or, ob) -> update.run());
    }

    @Override public void draw(Canvas canvas) {
        if (textTop >= 0) canvas.drawRect(getBounds(), paint);
    }
    @Override public void setAlpha(int alpha) { paint.setAlpha(alpha); invalidateSelf(); }
    @Override public void setColorFilter(ColorFilter filter) { paint.setColorFilter(filter); invalidateSelf(); }
    @Override public int getOpacity() { return PixelFormat.TRANSLUCENT; }
}