# C# resolves these cover entry points by name through JNI.
-keep class com.riseon.ads.FullScreenCover {
    public static void Show(android.app.Activity);
    public static void Hide();
}
-keep class com.riseon.ads.HalfScreenCover {
    public static void Prepare(android.app.Activity, int);
    public static void Reveal();
    public static void Conceal();
    public static void Remove();
}
-keep class com.riseon.ads.PlayerVisibility {
    public static void install(android.app.Activity, com.riseon.ads.PlayerVisibility$Listener);
    public static void uninstall(com.riseon.ads.PlayerVisibility$Listener);
}
-keep interface com.riseon.ads.PlayerVisibility$Listener { *; }
