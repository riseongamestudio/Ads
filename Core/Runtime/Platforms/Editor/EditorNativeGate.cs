using UnityEngine;

namespace RiseOn.Ads.Platforms.Editor {
    internal sealed class EditorNativeGate : MonoBehaviour {
        private EditorNativeSurface surface;
        private float remaining;
        internal void Begin(EditorNativeSurface value, float seconds) { surface = value; remaining = seconds; }
        private void Update() {
            if (remaining <= 0 || surface == null) return;
            remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
            surface.Input.Control = remaining > 0 ? NativeControl.Timer : NativeControl.Close;
            surface.Apply(Mathf.CeilToInt(remaining));
        }
    }
}