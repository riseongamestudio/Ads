using System;
using Cysharp.Threading.Tasks;

namespace RiseOn.Ads {
    // Native clocks continue while the Unity player is suspended. Always process a
    // departure and its return in order, even if both arrive before the next frame.
    internal sealed class AdAppVisibility : IDisposable {
        private static Func<Action<bool, long>, IDisposable> subscribe;

        internal static void Install(Func<Action<bool, long>, IDisposable> observer) => subscribe = observer;

        private readonly Func<bool> fullScreen;
        private readonly Action<bool, long, bool> changed;
        private IDisposable subscription;
        private bool disposed;

        internal AdAppVisibility(Func<bool> fullScreen, Action<bool, long, bool> changed) {
            this.fullScreen = fullScreen;
            this.changed = changed;
            subscription = subscribe?.Invoke(Enqueue);
        }

        private void Enqueue(bool away, long milliseconds) {
            // Native ad dismissal can release ownership before Unity runs again.
            // Only read the thread-safe ownership flag on the native callback thread.
            var wasFullScreen = fullScreen();
            UniTask.Post(() => {
                if (!disposed) changed(away, milliseconds, wasFullScreen);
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