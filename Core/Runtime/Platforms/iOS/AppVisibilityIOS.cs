using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

namespace RiseOn.Ads.Platforms.IOS {
    internal static class AppVisibilityIOS {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeVisibility(long generation, int away, long timestampMs);

        // This thunk must outlive every native observer, including a queued notification
        // from a disposed subscription. Native never holds a collectible delegate.
        private static readonly NativeVisibility Callback = OnVisibility;
        private static readonly object Gate = new object();
        private static long sequence;
        private static Subscription current;

        [DllImport("__Internal", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ROAdsVisibilitySubscribe(NativeVisibility callback, long generation);

        [DllImport("__Internal", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ROAdsVisibilityUnsubscribe(long generation);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.IPhonePlayer) return;
            AdAppVisibility.Install(Subscribe);
        }

        private static IDisposable Subscribe(Action<bool, long> callback) {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            Subscription subscription;
            lock (Gate) {
                subscription = new Subscription(++sequence, callback);
                current = subscription;
            }
            ROAdsVisibilitySubscribe(Callback, subscription.Generation);
            return subscription;
        }

        [MonoPInvokeCallback(typeof(NativeVisibility))]
        private static void OnVisibility(long generation, int away, long timestampMs) {
            // The shared visibility helper only enqueues here; it consumes on Unity's
            // thread. Holding the gate also makes Dispose a callback boundary.
            lock (Gate) {
                if (current == null || current.Generation != generation) return;
                try {
                    current.Callback(away != 0, timestampMs);
                } catch (Exception exception) {
                    // Never unwind a managed exception across the native callback.
                    Debug.LogException(exception);
                }
            }
        }

        private sealed class Subscription : IDisposable {
            internal readonly long Generation;
            internal readonly Action<bool, long> Callback;
            private bool disposed;

            internal Subscription(long generation, Action<bool, long> callback) {
                Generation = generation;
                Callback = callback;
            }

            public void Dispose() {
                lock (Gate) {
                    if (disposed) return;
                    disposed = true;
                    if (ReferenceEquals(current, this)) current = null;
                }
                ROAdsVisibilityUnsubscribe(Generation);
            }
        }
    }
}