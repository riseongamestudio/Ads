# C# constructs the bridge and implements the listener by name through JNI.
-keep class com.riseon.ads.levelplay.FullScreenAd {
    public <init>(java.lang.String, boolean, com.riseon.ads.levelplay.FullScreenAdListener);
    public void load();
    public boolean isReady();
    public void show(android.app.Activity, java.lang.String);
    public void destroy();
}
-keep interface com.riseon.ads.levelplay.FullScreenAdListener { *; }
