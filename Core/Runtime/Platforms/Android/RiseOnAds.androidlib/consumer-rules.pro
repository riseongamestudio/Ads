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
