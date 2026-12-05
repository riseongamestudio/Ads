#import "RANOverlayAdContentView.h"
#import "RANNativeAdSurface.h"
#import "RANAdTheme.h"

static const NSTimeInterval kRANCloseReportTimeout=1, kRANRedirectTimeout=3, kRANClosePressSeparation=.1;
static const NSInteger kRANClosePressesBeforeGivingUp=3;
static NSTimeInterval RANNow(void) { return NSProcessInfo.processInfo.systemUptime; }
static UIEdgeInsets Insets(void) {
    for(UIScene *scene in UIApplication.sharedApplication.connectedScenes)
        if([scene isKindOfClass:UIWindowScene.class]) for(UIWindow *window in ((UIWindowScene *)scene).windows)
            if(window.isKeyWindow) return window.safeAreaInsets;
    return UIEdgeInsetsZero;
}
@implementation RANOverlayAdContentView {
    GADNativeAd *_nativeAd;
    GADNativeAdView *_nativeAdView;
    RANNativeAdSurface *_surface;
    int64_t _countDownRemainingMs;
    BOOL _closeOnLeft,_timerOnLeft,_fullScreen,_redirectOnClose,_released,_clickCommitted;
    BOOL _closePressPending,_redirectPending,_layoutUnrenderable;
    NSInteger _unansweredClosePresses;
    NSTimeInterval _lastClosePressTime;
    NSTimer *_timer,*_closeReportTimer,*_redirectTimer;
    dispatch_block_t _onClose;
    CGFloat _resolvedPanelHeight;
}
+ (CGFloat)resolveInitialPanelHeightForFullScreen:(BOOL)fullScreen heightRatio:(float)heightRatio hasVideoContent:(BOOL)hasVideoContent {
    return fullScreen ? UIScreen.mainScreen.bounds.size.height : [self resolveHalfScreenPanelHeightForRatio:heightRatio];
}
+ (CGFloat)resolveHalfScreenPanelHeightForRatio:(float)heightRatio {
    CGFloat height=UIScreen.mainScreen.bounds.size.height,inset=Insets().bottom;
    float ratio=isfinite(heightRatio)?MAX(0,MIN(1,heightRatio)):.5f;
    // A ratio under the floors still shows the panel, at the floors, with one warning per ratio: the safe part keeps one mark,
    // and the whole view keeps the size AdMob serves native ads at.
    CGFloat asked=height*ratio+inset,shown=MAX(MAX(asked,[RANNativeLayout PanelFloor]+inset),[RANNativeLayout AdMin]);
    static float warnedRatio=NAN;
    if(shown>asked && warnedRatio!=ratio) {
        warnedRatio=ratio;
        NSLog(@"Overlay: Collapsible height ratio %g gives %g pt, under the floors (%g pt safe, %g pt whole); showing %g pt",ratio,asked,[RANNativeLayout PanelFloor],[RANNativeLayout AdMin],shown);
    }
    return MIN(height,shown);
}
- (instancetype)initWithNativeAd:(GADNativeAd *)nativeAd countDownRemainingMs:(int64_t)remaining closeOnLeft:(BOOL)closeOnLeft
    timerOnLeft:(BOOL)timerOnLeft fullScreen:(BOOL)fullScreen backgroundColor:(int32_t)backgroundColor redirectOnClose:(BOOL)redirectOnClose
    requestedPanelHeight:(CGFloat)height layout:(int32_t)layout onClose:(dispatch_block_t)onClose {
    if(!(self=[super initWithFrame:CGRectZero])) return nil;
    _nativeAd=nativeAd;_countDownRemainingMs=MAX(0,remaining);_closeOnLeft=closeOnLeft;_timerOnLeft=timerOnLeft;
    _fullScreen=fullScreen;_redirectOnClose=redirectOnClose;_onClose=[onClose copy];
    int form=!fullScreen ? NativeForm_Collapsible : layout==1 ? NativeForm_AppOpen : layout==2 ? NativeForm_EndCard : NativeForm_Interstitial;
    CGSize screen=UIScreen.mainScreen.bounds.size;UIEdgeInsets safe=Insets();
    NativeLayoutInput *input=[RANNativeAdSurface Input:nativeAd form:form width:screen.width height:height];
    input->InsetLeft=safe.left;input->InsetRight=safe.right;input->InsetBottom=safe.bottom;
    input->InsetTop=fullScreen?safe.top:MAX(0,safe.top-(screen.height-height));
    input->Control=remaining>0?NativeControl_Timer:NativeControl_Close;input->ControlLeft=remaining>0?timerOnLeft:closeOnLeft;
    _surface=[[RANNativeAdSurface alloc] initWithAd:nativeAd input:input];_nativeAdView=_surface.adView;
    // The timer reads its full count on the way in, before the countdown starts.
    [_surface countdown:_countDownRemainingMs];
    _resolvedPanelHeight=height;_layoutUnrenderable=!_surface.result->Renderable;
    _surface.frame=CGRectMake(0,0,screen.width,_resolvedPanelHeight);[self addSubview:_surface];
    if(form==NativeForm_AppOpen) self.backgroundColor=[UIColor colorWithWhite:0 alpha:.5];
    [_surface.control addTarget:self action:@selector(ran_closeTapped) forControlEvents:UIControlEventTouchUpInside];
    [_surface.returnPill addTarget:self action:@selector(ran_closeTapped) forControlEvents:UIControlEventTouchUpInside];
    [NSNotificationCenter.defaultCenter addObserver:self selector:@selector(ran_applicationDidBecomeActive) name:UIApplicationDidBecomeActiveNotification object:nil];
    return self;
}
- (void)dealloc {
    [NSNotificationCenter.defaultCenter removeObserver:self];
}

- (CGFloat)resolvedPanelHeight {
    return _resolvedPanelHeight;
}

- (BOOL)layoutUnrenderable {
    return _layoutUnrenderable;
}

- (void)releaseContent {
    if (_released) return;
    _released = YES;

    [_timer invalidate];
    _timer = nil;
    _closePressPending = NO;
    _unansweredClosePresses = 0;
    _lastClosePressTime = 0;
    [_closeReportTimer invalidate];
    _closeReportTimer = nil;
    _redirectPending = NO;
    [_redirectTimer invalidate];
    _redirectTimer = nil;
    _nativeAdView.nativeAd = nil;
    [_nativeAdView removeFromSuperview];
    _nativeAdView = nil;
    for (UIView *child in [self.subviews copy]) [child removeFromSuperview];


}

- (void)onPresented {
    [self onPresentedWithRemainingMs:_countDownRemainingMs];
}

- (void)onPresentedWithRemainingMs:(int64_t)remainingMs {
    if (_released) return;
    _countDownRemainingMs = MAX(0, remainingMs);
    [self ran_startCountdown];
}

// Resigning active while a redirect is pending IS the redirect arriving -
// nothing else takes the screen off an ad the player just sent themselves
// away from. The ad closes underneath it, unseen. The Android side reads the
// same moment off its window losing focus.
//
// The notification center and an incoming call land here too, but only
// matter while _redirectPending, which needs the close button pressed within
// the same breath. Landing in that window by accident would still end in the
// close the player asked for.
- (void)onPaused {
    if (_redirectPending) {
        [self ran_runCloseFromRedirect];
        return;
    }

    [_timer invalidate];
    _timer = nil;
}

- (int64_t)countDownRemainingMs {
    return _countDownRemainingMs;
}

// The SDK has taken a click. Android's CommitAdClick, and it carries the
// same two duties: the latch, always, and the promotion of a waiting close
// press from the report stage to the redirect stage.
- (void)commitAdClick {
    _clickCommitted = YES;

    // Only a click that began on the close chip closes the ad. A genuine tap
    // on the call to action leaves the flag clear, so the player who meant
    // to follow the ad comes back to it still open.
    if (!_closePressPending) return;

    _closePressPending = NO;
    _unansweredClosePresses = 0;
    [_closeReportTimer invalidate];
    _closeReportTimer = nil;
    if (_released) return;

    // Reported, not yet arrived: hand the wait over to whatever takes the
    // screen, with a bound in case nothing ever comes to the front.
    _redirectPending = YES;
    __weak RANOverlayAdContentView *weakSelf = self;
    [_redirectTimer invalidate];
    _redirectTimer =
            [NSTimer scheduledTimerWithTimeInterval:kRANRedirectTimeout
                                            repeats:NO
                                              block:^(NSTimer *timer) {
        [weakSelf ran_runCloseFromRedirect];
    }];
}

// The redirect taking the screen, reported by the SDK itself rather than
// inferred from the app resigning active. It is the more precise signal, and
// the only one that fires at all when the SDK opens its landing page INSIDE
// the app: an SKStoreProductViewController or an SFSafariViewController
// never resigns the app active, so onPaused below is deaf to exactly the
// case that is most common. Android has no counterpart - its windows report
// their own focus and visibility, which is the road it takes instead.
- (void)adWillPresentScreen {
    if (_redirectPending) {
        [self ran_runCloseFromRedirect];
        return;
    }

    // Not a close press, then: a genuine tap on the ad, whose landing page
    // opened inside the app. The ad is still standing but nobody is watching
    // it, and the countdown buys watch time. Android reads this moment off
    // its window going invisible - a signal the in-app case never produces
    // here, so the duty falls to this hook instead.
    [_timer invalidate];
    _timer = nil;
}

// The in-app sheet closing again. Without this the latch would stay shut for
// the rest of the show, because its only other release is the app becoming
// active - which never happened, since it never resigned. This is the iOS
// shape of the window-visibility clear Android had to add for its
// not-focusable half-screen window.
- (void)adDidDismissScreen {
    _clickCommitted = NO;
    if (_released) return;

    // The other half of the pause above, and Android's resume on the window
    // coming back. ran_startCountdown re-anchors on _countDownRemainingMs -
    // which the timer's own ticks left current - and invalidates whatever is
    // running before it starts, so the out-of-app path arriving both here
    // and at didBecomeActive costs nothing.
    [self ran_startCountdown];
}

- (void)ran_applicationDidBecomeActive {
    // The window-focus release of the Android latch: the store sheet or the
    // browser the click opened has gone away.
    _clickCommitted = NO;
}


- (UIView *)hitTest:(CGPoint)point withEvent:(UIEvent *)event {
    UIView *hit=[super hitTest:point withEvent:event];
    if(_countDownRemainingMs<=0) {
        for(UIButton *button in @[_surface.control,_surface.returnPill]) {
            if(button.hidden || !CGRectContainsPoint(CGRectInset([button convertRect:button.bounds toView:self],-9,-9),point)) continue;
            if(!_redirectOnClose) return button;
            if(event && event.type==UIEventTypeTouches) [self ran_armCloseFromPressAtTime:event.timestamp];
            return _clickCommitted ? self : _nativeAdView;
        }
    }
    return _clickCommitted && hit ? self : hit;
}
- (void)ran_closeTapped { if(_countDownRemainingMs<=0 && !_redirectOnClose && _onClose) _onClose(); }
- (void)ran_armCloseFromPressAtTime:(NSTimeInterval)touchTime {
    // _redirectPending: a second press while the redirect is on its way must
    // not restart the memory and hand the redirect's own click to a later
    // press. The press is ignored; the redirect, or its own bound, still
    // ends the show.
    if (_released || _redirectPending) return;
    // The same touch-down asking again, which is not a second press. Only
    // this is turned away - a real second press re-arms over the first,
    // counts, and starts its own wait, so pressing again quickly is what it
    // looks like rather than a second of nothing.
    if (_lastClosePressTime > 0
            && touchTime - _lastClosePressTime < kRANClosePressSeparation) {
        return;
    }

    // Below the net the newest press owns the claim and the wait runs from
    // it, so the press that trips the net gets its own full second to earn a
    // click - anchoring the wait to the FIRST press of the run would leave
    // the third with whatever was left of it, often less than the SDK needs,
    // and close the ad bare on a press that was about to work.
    //
    // Once the net has tripped, the deadline it set is a promise and stands.
    // A later press still counts, and can still earn a click - that click
    // cancels the deadline and closes on the redirect instead, the better
    // ending - but it cannot PUSH the deadline away, or someone hammering a
    // button that keeps ignoring them would never reach the close they are
    // asking for.
    BOOL netAlreadyTripped = _closePressPending
            && _unansweredClosePresses >= kRANClosePressesBeforeGivingUp;

    _closePressPending = YES;
    _lastClosePressTime = touchTime;
    _unansweredClosePresses++;
    if (netAlreadyTripped) return;

    __weak RANOverlayAdContentView *weakSelf = self;
    [_closeReportTimer invalidate];
    _closeReportTimer =
            [NSTimer scheduledTimerWithTimeInterval:kRANCloseReportTimeout
                                            repeats:NO
                                              block:^(NSTimer *timer) {
        [weakSelf ran_forgetClosePress];
    }];
}

// The press was let through and no click was ever reported for it - the chip
// was over a part of the ad the SDK does not treat as clickable, or the latch
// was shut. The press was never reported as a click, so it was never a press
// as far as the ad is concerned. Nothing closes: the chip is only
// decoration, and a decoration that was missed does nothing. All that ends
// here is this press's claim on the next click to arrive - unless the net
// has run out of patience.
- (void)ran_forgetClosePress {
    if (!_closePressPending) return;

    _closePressPending = NO;
    [_closeReportTimer invalidate];
    _closeReportTimer = nil;

    // Under the net, the press simply never happened.
    if (_unansweredClosePresses < kRANClosePressesBeforeGivingUp) return;
    if (_released) return;

    if (_onClose != nil) _onClose();
}

// The click was taken but nothing ever came to the front - a slow network,
// or something the SDK opened inside this app. The close button still has to
// close.
- (void)ran_runCloseFromRedirect {
    if (!_redirectPending) return;


    _redirectPending = NO;
    [_redirectTimer invalidate];
    _redirectTimer = nil;
    if (_released) return;

    if (_onClose != nil) _onClose();
}
- (void)layoutSubviews {
    [super layoutSubviews];
    if(_released || !_surface) return;
    NativeLayoutInput *input=_surface.input;
    // The host includes the tab's overhang; the solver continues to receive the frame's height.
    input->Width=self.bounds.size.width;
    [_surface applyLayout];_surface.frame=self.bounds;_layoutUnrenderable=!_surface.result->Renderable;
    [_surface countdown:_countDownRemainingMs];
}
- (void)ran_startCountdown {
    [_timer invalidate];_timer=nil;
    NativeLayoutInput *input=_surface.input;
    input->Control=_countDownRemainingMs>0?NativeControl_Timer:NativeControl_Close;
    input->ControlLeft=_countDownRemainingMs>0?_timerOnLeft:_closeOnLeft;
    [_surface applyLayout];[_surface countdown:_countDownRemainingMs];
    if(_countDownRemainingMs<=0) return;
    NSTimeInterval finishAt=RANNow()+_countDownRemainingMs/1000.0;
    __weak RANOverlayAdContentView *weakSelf=self;
    _timer=[NSTimer scheduledTimerWithTimeInterval:.1 repeats:YES block:^(NSTimer *timer) {
        RANOverlayAdContentView *owner=weakSelf;if(!owner) { [timer invalidate];return; }
        owner->_countDownRemainingMs=MAX(0,(int64_t)((finishAt-RANNow())*1000));
        if(owner->_countDownRemainingMs>0) [owner->_surface countdown:owner->_countDownRemainingMs];
        else [owner ran_startCountdown];
    }];
}
@end
