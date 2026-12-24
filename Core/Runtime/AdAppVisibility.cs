using System;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;

namespace RiseOn.Ads {
    // Native clocks continue while the Unity player is suspended. Always process a
    // departure and its return in order, even if both arrive before the next frame.
    internal sealed class AdAppVisibility : IDisposable {
        private readonly Func<bool> blocked;
        private readonly Action<bool, long, bool> changed;
        private IDisposable subscription;
        private bool disposed;

        internal AdAppVisibility(Func<bool> blocked, Action<bool, long, bool> changed) {
            this.blocked = blocked;
            this.changed = changed;
            subscription = PlatformSdk.ObservePlayer(Enqueue);
        }

        private void Enqueue(bool away, long milliseconds) {
            // An ad or a system screen can close before Unity runs again, so read the flags now.
            // This is the native callback thread: both flags are safe to read here.
            var wasBlocked = blocked();
            UniTask.Post(() => {
                if (!disposed) changed(away, milliseconds, wasBlocked);
            });
        }

        public void Dispose() {
            disposed = true;
            subscription?.Dispose();
            subscription = null;
        }
    }

    internal sealed class AdReturnSession {
        private long? leftAt;

        internal bool Leave(long milliseconds, bool blocked) {
            if (blocked || leftAt.HasValue) return false;
            leftAt = milliseconds;
            return true;
        }

        internal bool Return(long milliseconds, bool blocked, out double seconds) {
            var start = leftAt;
            leftAt = null;
            seconds = 0;
            if (!start.HasValue || blocked || milliseconds < start.Value) return false;

            seconds = (milliseconds - start.Value) / 1000d;
            return true;
        }
    }
}