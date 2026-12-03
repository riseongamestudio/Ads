package com.riseon.ads.admobnative;

import android.graphics.Outline;
import android.view.View;
import android.view.ViewOutlineProvider;

final class RoundedSurface {
    private RoundedSurface() { }

    static void Apply(View view, final float radius, final float ratio) {
        view.setOutlineProvider(new ViewOutlineProvider() {
            @Override
            public void getOutline(View target, Outline outline) {
                outline.setRoundRect(0, 0, target.getWidth(), target.getHeight(),
                        radius > 0f ? radius
                                : Math.min(target.getWidth(), target.getHeight()) * ratio);
            }
        });
        // Composite the opaque ground and children before the single edge clip.
        view.setLayerType(View.LAYER_TYPE_HARDWARE, null);
        view.setClipToOutline(true);
    }
}