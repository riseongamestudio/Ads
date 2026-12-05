package com.riseon.ads.admobnative;

final class NativeLayoutRules {
    private NativeLayoutRules() { }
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
}
