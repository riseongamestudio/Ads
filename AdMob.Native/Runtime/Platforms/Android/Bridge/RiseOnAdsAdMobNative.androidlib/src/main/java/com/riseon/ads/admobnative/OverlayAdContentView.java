package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.Rect;
import android.os.CountDownTimer;
import android.util.Log;
import android.view.MotionEvent;
import android.view.View;
import android.widget.FrameLayout;
import android.widget.TextView;
import com.google.android.gms.ads.nativead.NativeAd;
import com.google.android.gms.ads.nativead.NativeAdView;

final class OverlayAdContentView extends FrameLayout {
    static final int LAYOUT_INTERSTITIAL=0, LAYOUT_APP_OPEN=1, LAYOUT_END_CARD=2;
    private static final String TAG="OverlayAd";
    private static final int CONTROL_TOUCH_SLOP_DP=9, CLOSE_PRESSES_BEFORE_GIVING_UP=3;
    private static final long CLOSE_REPORT_TIMEOUT_MS=1000L, REDIRECT_TIMEOUT_MS=3000L;
    private final Runnable onClose;
    private final boolean redirectOnClose, closeOnLeft, timerOnLeft, fullScreen;
    private final NativeAdSurface surface;
    private NativeAdSurface nativeAdContainer;
    private NativeAdView nativeAdView;
    private TextView close;
    private CountDownTimer timer;
    private long countDownRemainingMs;
    private boolean released, touchLocked, closeSlopTouch, closePressPending, redirectPending, countdownPausedWhileHidden;
    private int unansweredClosePresses;
    private final Runnable closeFallbackRunnable=this::ForgetClosePress;
    private final Runnable redirectFallbackRunnable=this::RunCloseFromRedirect;

    OverlayAdContentView(Context context, NativeAd nativeAd, long remainingMs, boolean closeOnLeft,
            boolean timerOnLeft, boolean fullScreen, int backgroundColor, boolean redirectOnClose,
            int requestedPanelHeight, int layout, Runnable onClose) {
        super(context);
        this.onClose=onClose; this.redirectOnClose=redirectOnClose; this.closeOnLeft=closeOnLeft;
        this.timerOnLeft=timerOnLeft; this.fullScreen=fullScreen;
        countDownRemainingMs=Math.max(0,remainingMs);
        float density=getResources().getDisplayMetrics().density;
        int form=!fullScreen ? NativeLayout.NativeForm.Collapsible : layout==LAYOUT_APP_OPEN ? NativeLayout.NativeForm.AppOpen
                : layout==LAYOUT_END_CARD ? NativeLayout.NativeForm.EndCard : NativeLayout.NativeForm.Interstitial;
        NativeLayout.NativeLayoutInput input=NativeAdSurface.Input(nativeAd,form,
                NativeLayoutRules.HostBounds(context).width()/density,requestedPanelHeight/density);
        Rect safe=WindowSafeInsets(NativeLayoutRules.HostInsets(context));
        input.InsetLeft=safe.left/density; input.InsetRight=safe.right/density; input.InsetBottom=safe.bottom/density;
        input.InsetTop=fullScreen ? safe.top/density : Math.max(0, safe.top-(NativeLayoutRules.HostBounds(context).height()-requestedPanelHeight))/density;
        input.Control=remainingMs>0 ? NativeLayout.NativeControl.Timer : NativeLayout.NativeControl.Close;
        input.ControlLeft=remainingMs>0 ? timerOnLeft : closeOnLeft;

        setClipChildren(false);
        setBackgroundColor(form==NativeLayout.NativeForm.AppOpen ? AdTheme.Panel(context,true,LAYOUT_APP_OPEN) : android.graphics.Color.TRANSPARENT);
        surface=new NativeAdSurface(context,nativeAd,input);
        // The timer reads its full count on the way in, before the countdown starts.
        surface.Countdown(countDownRemainingMs);
        nativeAdContainer=surface; nativeAdView=surface.adView;
        addView(surface,new LayoutParams(-1,surface.HeightPx()));
        // Close redirects keep the SDK's click path and the bounded close state machine.
        close=surface.ControlView();
        surface.OnClose(() -> { if(onClose!=null) onClose.run(); });
        if(redirectOnClose) surface.RedirectClose(this::ArmCloseFromPress);

    }

    static int ResolveInitialPanelHeight(Context context, boolean fullScreen, float heightRatio) {
        return fullScreen ? NativeLayoutRules.HostBounds(context).height() : ResolveHalfScreenPanelHeight(context,heightRatio);
    }
    // A ratio under the floors still shows the panel, at the floors, with one warning per ratio: the safe part keeps one mark,
    // and the whole view keeps the size AdMob serves native ads at.
    static int ResolveHalfScreenPanelHeight(Context context, float heightRatio) {
        float ratio=Float.isFinite(heightRatio) ? Math.max(0,Math.min(1,heightRatio)) : .5f, density=context.getResources().getDisplayMetrics().density;
        int screen=NativeLayoutRules.HostBounds(context).height(),inset=WindowSafeInsets(NativeLayoutRules.HostInsets(context)).bottom;
        int asked=Math.round(screen*ratio)+inset;
        int shown=Math.max(Math.max(asked,(int)Math.ceil(NativeLayout.PanelFloor*density)+inset),(int)Math.ceil(NativeLayout.AdMin*density));
        if(shown>asked && warnedRatio!=ratio) {
            warnedRatio=ratio;
            Log.w(TAG,"Collapsible height ratio "+ratio+" gives "+asked+" px, under the floors ("+(int)NativeLayout.PanelFloor+" dp safe, "+(int)NativeLayout.AdMin+" dp whole); showing "+shown+" px");
        }
        return Math.min(screen,shown);
    }
    private static volatile float warnedRatio=Float.NaN;
    private static Rect WindowSafeInsets(android.view.WindowInsets insets) {
        if(insets==null) return new Rect();
        if(android.os.Build.VERSION.SDK_INT<30) return new Rect(insets.getSystemWindowInsetLeft(),insets.getSystemWindowInsetTop(),insets.getSystemWindowInsetRight(),insets.getSystemWindowInsetBottom());
        android.graphics.Insets safe=insets.getInsets(android.view.WindowInsets.Type.systemBars()|android.view.WindowInsets.Type.displayCutout());
        return new Rect(safe.left,safe.top,safe.right,safe.bottom);
    }
    boolean IsLayoutUnrenderable() { return !surface.result.Renderable; }
    int FitPanelHeight(int maximum) { return surface.HeightPx(); }
    void Release() {
        if (released) return;
        released = true;

        closePressPending = false;
        unansweredClosePresses = 0;
        redirectPending = false;
        if (close != null) {
            close.removeCallbacks(closeFallbackRunnable);
            close.removeCallbacks(redirectFallbackRunnable);
        }

        if (timer != null) {
            timer.cancel();
            timer = null;
        }

        NativeAdView currentNativeAdView = nativeAdView;
        nativeAdView = null;
        if (currentNativeAdView != null) {
            try {
                currentNativeAdView.destroy();
            } catch (RuntimeException exception) {
                Log.e(TAG, "Failed to release native ad view", exception);
            }
        }

        removeAllViews();
        nativeAdContainer = null;

        close = null;
    }

    void SetTouchLocked(boolean locked) {
        touchLocked = locked;
    }

    @Override
    public boolean dispatchTouchEvent(MotionEvent event) {
        if (touchLocked) return true;

        // A press just around the close disc is the close's: the whole
        // gesture goes to it, landing on its centre.
        int action = event.getActionMasked();
        if (action == MotionEvent.ACTION_DOWN) {
            closeSlopTouch = close != null
                    && close.getVisibility() == View.VISIBLE
                    && close.getParent() == surface
                    && !InsideControl(close, event, 0)
                    && InsideControl(
                            close
                          , event
                          , Math.round(
                                CONTROL_TOUCH_SLOP_DP
                                        * getResources().getDisplayMetrics().density));
        }
        if (closeSlopTouch && close != null) {
            MotionEvent forwarded = MotionEvent.obtain(event);
            forwarded.setLocation(close.getWidth() / 2f, close.getHeight() / 2f);
            boolean handled = close.dispatchTouchEvent(forwarded);
            forwarded.recycle();
            if (action == MotionEvent.ACTION_UP
                    || action == MotionEvent.ACTION_CANCEL) {
                closeSlopTouch = false;
            }
            return handled;
        }
        return super.dispatchTouchEvent(event);
    }

    private static boolean InsideControl(View control, MotionEvent event, int slop) {
        float x = event.getX();
        float y = event.getY();
        return x >= control.getLeft() + control.getTranslationX() - slop
                && x < control.getRight() + control.getTranslationX() + slop
                && y >= control.getTop() + control.getTranslationY() - slop
                && y < control.getBottom() + control.getTranslationY() + slop;
    }

    void OnPresented() {
        OnPresented(countDownRemainingMs);
    }

    void OnPresented(long remainingMs) {
        if (released) return;
        countDownRemainingMs = Math.max(0L, remainingMs);
        StartCountdown();
    }

    // Losing the window's focus while a redirect is pending IS the redirect
    // arriving - nothing else takes the screen off an ad the player just
    // sent themselves away from. The ad closes underneath it, unseen.
    //
    // This hook covers the ACTIVITY path only. It was written believing it
    // also covered the Dialog path - "a view gets window focus changes
    // whichever window it sits in" - and that is false for the one window
    // that matters: OverlayAdPresentation adds FLAG_NOT_FOCUSABLE to the
    // half-screen window, and a window that never takes focus never reports
    // losing it. Measured: across a whole session of half-screen shows this
    // hook fired exactly once, for a full-screen ad. The half-screen path is
    // covered by onWindowVisibilityChanged below.
    //
    // Home, a call or the notification shade land here too, but only matter
    // while redirectPending, which needs the close button pressed AND the
    // SDK's click report within the same breath. Landing in that window by
    // accident would still end in the close the player asked for.
    @Override
    public void onWindowFocusChanged(boolean hasWindowFocus) {
        super.onWindowFocusChanged(hasWindowFocus);
        if (!hasWindowFocus && redirectPending) RunCloseFromRedirect();
    }

    // The half-screen path's signal, and the reason the redirect used to
    // leave the ad standing: that window is not focusable, so the hook above
    // is deaf there and only the 3s fallback ever closed it - long enough
    // for the player to come back from the browser and still find the ad.
    //
    // Window VISIBILITY does not need focus. When the browser takes the
    // screen the host Activity stops, every window on its token goes
    // invisible, and that reaches here whichever window this view sits in -
    // which is what the focus hook was wrongly believed to do.
    @Override
    protected void onWindowVisibilityChanged(int visibility) {
        super.onWindowVisibilityChanged(visibility);
        if (visibility != View.VISIBLE && redirectPending) {
            RunCloseFromRedirect();
        }
        // The countdown buys watch time, and a backgrounded ad is not being
        // watched. iOS has held the remaining time across resign-active
        // from the start; the Dialog window here never gets an Activity
        // pause of its own, so visibility - which every window gets -
        // carries the duty for both paths. countDownRemainingMs is kept
        // current by the timer's own ticks, so canceling freezes it.
        if (visibility != View.VISIBLE) {
            if (timer != null) {
                timer.cancel();
                timer = null;
                countdownPausedWhileHidden = true;
            }
        } else if (countdownPausedWhileHidden) {
            countdownPausedWhileHidden = false;
            if (!released) StartCountdown();
        }
    }

    // The Activity path's own signal. Redundant with the focus change above
    // rather than alternative to it - RunCloseFromRedirect is idempotent -
    // and it stays because a full-screen ad could be given RedirectOnClose
    // tomorrow without anyone rechecking which hook fires.
    void OnPaused() {
        if (redirectPending) {
            RunCloseFromRedirect();
            return;
        }

        if (timer == null) return;
        timer.cancel();
        timer = null;
    }

    void CommitAdClick() {
        if (nativeAdContainer != null) {
            nativeAdContainer.CommitAdClick();
        }
        // Only a click that began on the close button closes the ad. A
        // genuine tap on the call to action leaves the flag false, so the
        // player who meant to follow the ad comes back to it still open.
        if (!closePressPending) return;

        closePressPending = false;
        unansweredClosePresses = 0;
        if (close != null) close.removeCallbacks(closeFallbackRunnable);

        // With no button left to post on there is no way to bound the wait,
        // so close now rather than arm a state nothing can clear.
        if (released || close == null) {
            if (!released && onClose != null) onClose.run();
            return;
        }

        // Reported, not yet arrived: hand the wait over to the window losing
        // focus, with a bound in case nothing ever comes to the front.
        redirectPending = true;
        close.postDelayed(redirectFallbackRunnable, REDIRECT_TIMEOUT_MS);
    }

    private void ArmCloseFromPress() {
        // redirectPending: a second press while the redirect is on its way
        // must not restart the memory and hand the redirect's own click to a
        // later press. The press is ignored; the redirect, or its own bound,
        // still ends the show.
        //
        // A press while an earlier one is merely WAITING is a different
        // thing, and it re-arms: it counts toward the net and starts its own
        // wait. Turning it away instead would have made the net ask for
        // three presses a second apart, and the tap-tap-tap anyone does at a
        // button that ignored them counts as one.
        if (released || redirectPending) return;

        // Below the net the newest press owns the claim and the wait runs
        // from it, so the press that trips the net gets its own full second
        // to earn a click - anchoring the wait to the FIRST press of the run
        // would leave the third with whatever was left of it, often less
        // than the SDK needs, and close the ad bare on a press that was
        // about to work.
        //
        // Once the net has tripped, the deadline it set is a promise and
        // stands. A later press still counts, and can still earn a click -
        // that click cancels the deadline and closes on the redirect
        // instead, the better ending - but it cannot PUSH the deadline away,
        // or someone hammering a button that keeps ignoring them would never
        // reach the close they are asking for.
        boolean netAlreadyTripped = closePressPending
                && unansweredClosePresses >= CLOSE_PRESSES_BEFORE_GIVING_UP;

        closePressPending = true;
        unansweredClosePresses++;
        if (netAlreadyTripped) return;

        close.removeCallbacks(closeFallbackRunnable);
        close.postDelayed(closeFallbackRunnable, CLOSE_REPORT_TIMEOUT_MS);
    }

    // The press was never reported as a click, so it was never a press as
    // far as the ad is concerned. Nothing closes: the chip is only
    // decoration, and a decoration that was missed does nothing. All that
    // ends here is this press's claim on the next click to arrive - unless
    // the net below has run out of patience.
    private void ForgetClosePress() {
        if (!closePressPending) return;

        closePressPending = false;
        if (close != null) close.removeCallbacks(closeFallbackRunnable);

        if (unansweredClosePresses < CLOSE_PRESSES_BEFORE_GIVING_UP) return;
        if (released) return;

        if (onClose != null) onClose.run();
    }

    // The click was counted but nothing ever came to the front - a slow
    // network, or something the SDK opened inside this app. The close button
    // still has to close.
    private void RunCloseFromRedirect() {
        if (!redirectPending) return;

        redirectPending = false;
        if (close != null) close.removeCallbacks(redirectFallbackRunnable);
        if (released) return;

        if (onClose != null) onClose.run();
    }


    long GetRemainingCountdownMs() { return countDownRemainingMs; }
    private void StartCountdown() {
        if(timer!=null) timer.cancel();
        surface.input.Control=countDownRemainingMs>0 ? NativeLayout.NativeControl.Timer : NativeLayout.NativeControl.Close;
        surface.input.ControlLeft=countDownRemainingMs>0 ? timerOnLeft : closeOnLeft;
        surface.Apply(); surface.Countdown(countDownRemainingMs);
        if(countDownRemainingMs<=0) return;
        timer=new CountDownTimer(countDownRemainingMs,100) {
            public void onTick(long remaining) { countDownRemainingMs=remaining; surface.Countdown(remaining); }
            public void onFinish() { countDownRemainingMs=0; timer=null; StartCountdown(); }
        }.start();
    }
}
