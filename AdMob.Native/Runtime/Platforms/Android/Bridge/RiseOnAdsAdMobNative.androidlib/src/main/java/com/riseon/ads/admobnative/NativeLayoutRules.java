package com.riseon.ads.admobnative;

final class NativeLayoutRules {
    private NativeLayoutRules() { }
    static android.graphics.Rect HostBounds(android.content.Context context) {
        android.view.WindowManager manager = (android.view.WindowManager) context.getSystemService(android.content.Context.WINDOW_SERVICE);
        if (android.os.Build.VERSION.SDK_INT >= 30) return manager.getCurrentWindowMetrics().getBounds();
        android.util.DisplayMetrics metrics = new android.util.DisplayMetrics();
        manager.getDefaultDisplay().getRealMetrics(metrics);
        return new android.graphics.Rect(0, 0, metrics.widthPixels, metrics.heightPixels);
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
}
