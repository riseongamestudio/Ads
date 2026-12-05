using System;
using UnityEngine;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads {
    internal static class BannerViewport {
        internal static Func<float> widthInUnits;
        internal static Func<float> nativePixelsPerUnit;

        internal static float PixelsPerUnit {
            get {
                var width = widthInUnits?.Invoke() ?? throw new InvalidOperationException("Ads: no native banner viewport installed");
                if (width <= 0 || Screen.width <= 0) throw new InvalidOperationException("Ads: the banner viewport has no width");
                return Screen.width / width;
            }
        }

        internal static float HeightInPixels(float heightInUnits) {
            var scale = PixelsPerUnit;
            if (Application.platform is not RuntimePlatform.Android) return heightInUnits * scale;

            // Android view bounds round dp to whole native pixels before Unity's render scaling.
            var density = nativePixelsPerUnit();
            return Mathf.Floor(heightInUnits * density + .5f) / density * scale;
        }

        internal static int SafeWidth(float pixelsPerUnit) {
            return Mathf.FloorToInt(Screen.safeArea.width / pixelsPerUnit);
        }

    }
}