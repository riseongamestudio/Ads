using UnityEngine;

namespace RiseOn.Ads.Platforms.Android {
    internal static class BannerViewportAndroid {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.Android) return;

            AdsToolkitView.isDark = IsDark;
            BannerViewport.widthInUnits = Read;
            BannerViewport.nativePixelsPerUnit = ReadDensity;

            static bool IsDark() {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
                return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
            }

            static float ReadDensity() {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var metrics = resources.Call<AndroidJavaObject>("getDisplayMetrics");
                return metrics.Get<float>("density");
            }

            static float Read() {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                using var view = window.Call<AndroidJavaObject>("getDecorView");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var metrics = resources.Call<AndroidJavaObject>("getDisplayMetrics");
                return view.Call<int>("getWidth") / metrics.Get<float>("density");
            }
        }
    }
}