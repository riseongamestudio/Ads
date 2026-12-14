package com.riseon.ads;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.os.Build;
import android.os.Bundle;
import android.util.Log;
import android.view.View;
import android.view.Window;
import android.view.WindowManager;
import android.widget.FrameLayout;
import android.window.OnBackInvokedCallback;
import android.window.OnBackInvokedDispatcher;

import java.util.UUID;

// The full-screen cover, and the reason it is an Activity rather than a
// window: an Activity on top pauses the one below, so Unity stops rendering
// and stops its audio without the game asking. The half-screen cover in
// HalfScreenCover does not and cannot - same process, same Activity, nothing
// for the system to pause.
//
// THE PRICE, AND THE RULE THAT PAYS IT. Stopping Unity stops C#, so whatever
// takes this cover down must not need C# on Unity's player loop to run. Hide
// is reachable from any thread - it is a JNI call that posts to the Android
// main looper, both of which are alive while Unity is stopped - but the CALL
// has to come from somewhere still running: an ad SDK's callback delivered on
// the SDK's own thread, never one marshalled onto Unity's main thread or
// scheduled through Update, a coroutine or UniTask.Post. Route a hide through
// the player loop and the screen stays black forever: the cover stops the
// loop that was going to take the cover away. Every path that ends a show has
// to carry the any-thread hide, the display-FAILED ones included.
//
// The other cost is that Android gives no way to hold one of these and toggle
// it. There is no setActive, no show, no hide: start puts it on top, finish
// takes it away, and every appearance is a task transition.
public final class FullScreenCoverActivity extends Activity {
    private static final String EXTRA_GENERATION =
            "com.riseon.ads.FullScreenCoverActivity.generation";

    // Main-looper state, including the time between startActivity and
    // onCreate. Null means hidden. A launch carries its exact show's token;
    // a restored Intent from another process must not match a new show.
    private static String desiredGeneration;
    private static FullScreenCoverActivity current;

    private String generation;
    private FrameLayout coverView;
    private Object backCallback;

    static void Start(Activity host) {
        // Pending or already up: never stack repeated starts.
        if (desiredGeneration != null) return;

        String requested = UUID.randomUUID().toString();
        desiredGeneration = requested;
        Intent intent = new Intent(host, FullScreenCoverActivity.class);
        intent.putExtra(EXTRA_GENERATION, requested);
        // No animation either way: the cover exists to hide a seam, and a
        // fade of its own would be one more seam to hide.
        intent.addFlags(Intent.FLAG_ACTIVITY_NO_ANIMATION);
        try {
            host.startActivity(intent);
            host.overridePendingTransition(0, 0);
        } catch (RuntimeException exception) {
            // Do not latch a pending show on a rejected launch. If Android
            // queued it before failing, its late onCreate is rejected too.
            if (requested.equals(desiredGeneration)) Finish();
            Log.w("RiseOnAds", "Could not start full-screen cover", exception);
        }
    }

    static void Finish() {
        // Cancel the desired show even when no Activity exists yet.
        desiredGeneration = null;
        FullScreenCoverActivity showing = current;
        current = null;
        if (showing != null) showing.Close();
    }

    private void Close() {
        if (isFinishing()) return;

        finish();
        overridePendingTransition(0, 0);
    }

    private boolean Claim(Intent intent) {
        String requested = intent == null
                ? null : intent.getStringExtra(EXTRA_GENERATION);
        if (requested == null || !requested.equals(desiredGeneration)) {
            return false;
        }
        if (isFinishing()) {
            // A finishing singleTop target cannot own a new show. Allow a
            // later Show to retry rather than leave a pending latch behind.
            if (current == null || current == this) desiredGeneration = null;
            return false;
        }

        FullScreenCoverActivity previous = current;
        generation = requested;
        current = this;
        if (previous != null && previous != this) previous.Close();
        return true;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (!Claim(getIntent())) {
            Close();
            return;
        }

        Window window = getWindow();
        if (window != null) {
            window.addFlags(
                    WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED);
            window.setWindowAnimations(0);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                WindowManager.LayoutParams attributes = window.getAttributes();
                attributes.layoutInDisplayCutoutMode =
                        WindowManager.LayoutParams
                                .LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
                window.setAttributes(attributes);
            }
            window.getDecorView().setSystemUiVisibility(
                    View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                            | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                            | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION
                            | View.SYSTEM_UI_FLAG_FULLSCREEN
                            | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                            | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
        }

        coverView = new FrameLayout(this);
        coverView.setClickable(true);
        coverView.setFocusable(false);
        coverView.setImportantForAccessibility(
                View.IMPORTANT_FOR_ACCESSIBILITY_NO);
        // Black, as behind the networks' full-screen ads.
        coverView.setBackgroundColor(Color.BLACK);
        setContentView(coverView);

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            backCallback = Api33Impl.RegisterBackCallback(this);
        }
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        // The manifest uses singleTop. Accept only the desired launch and
        // retain that Intent so configuration recreation keeps its token.
        if (Claim(intent)) {
            setIntent(intent);
        } else if (current != this
                || generation == null
                || !generation.equals(desiredGeneration)) {
            Close();
        }
        // A stale intent delivered to the valid owner cannot close it or
        // replace the Intent that its recreation will receive.
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        if (backCallback != null
                && Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            Api33Impl.UnregisterBackCallback(this, backCallback);
        }
        backCallback = null;
        if (current == this) {
            current = null;
            // Configuration recreation keeps the desired generation. An
            // unrelated/old onDestroy never clears the newer owner.
            if (!isChangingConfigurations()
                    && generation != null
                    && generation.equals(desiredGeneration)) {
                desiredGeneration = null;
            }
        }
    }

    // The cover is not a screen the player navigated to, so back must not
    // dismiss it - only the caller decides when it goes.
    //
    // Two mechanisms because there are two eras. onBackPressed is the legacy
    // one and is NOT called once predictive back is in force, which is where
    // the registered no-op callback takes over; the ad Activity already
    // carries the same pair.
    @Override
    public void onBackPressed() {}

    private static final class Api33Impl {
        private Api33Impl() {}

        static Object RegisterBackCallback(Activity activity) {
            OnBackInvokedCallback callback = () -> {};
            activity.getOnBackInvokedDispatcher()
                    .registerOnBackInvokedCallback(
                            OnBackInvokedDispatcher.PRIORITY_DEFAULT
                          , callback);
            return callback;
        }

        static void UnregisterBackCallback(
                Activity activity
              , Object callback) {
            activity.getOnBackInvokedDispatcher()
                    .unregisterOnBackInvokedCallback(
                            (OnBackInvokedCallback)callback);
        }
    }
}
