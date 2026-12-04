package com.riseon.ads.admobnative;

import android.view.View;

final class ProtectionScrim {
    private ProtectionScrim() { }

    static void Attach(View veil, View block) {
        veil.setBackgroundColor(0xBF000000);
        veil.setClickable(false);
        veil.setFocusable(false);
        veil.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
    }
}