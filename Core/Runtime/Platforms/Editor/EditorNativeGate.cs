using UnityEngine;

namespace RiseOn.Ads.Platforms.Editor {
    internal sealed class EditorNativeGate : MonoBehaviour {
        private EditorNativeSurface surface;
        private float remaining;
        // The full count shows from the first frame, before Update ticks.
        internal void Begin(EditorNativeSurface value, float seconds) { surface = value; remaining = seconds; surface.Apply(Mathf.CeilToInt(seconds)); }
        private void Update() {
            if (remaining <= 0 || surface == null || EditorAdPage.IsOpen) return;
            remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
            surface.Input.Control = remaining > 0 ? NativeControl.Timer : NativeControl.Close;
            surface.Apply(Mathf.CeilToInt(remaining));
        }
    }
}