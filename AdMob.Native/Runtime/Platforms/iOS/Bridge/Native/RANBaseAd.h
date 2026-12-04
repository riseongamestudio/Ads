// Counterpart of com.riseon.ads.admobnative.BaseAd - the shared bridge core: main-thread
// dispatch, listener fan-out, load generation and request options. The
// show/hide lifecycle of each format lives in its subclass, same as Java.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <os/log.h>

static inline void RANLayoutDebug(NSString *message) {
    os_log_debug(OS_LOG_DEFAULT, "%{public}s", message.UTF8String);
}

#import <GoogleMobileAds/GoogleMobileAds.h>

#import "RANMeasureLayout.h"
#import "RANNativeAdBridge.h"

NS_ASSUME_NONNULL_BEGIN

// Align media edges in screen pixels, including fractional parent origins.
static inline CGRect RANPixelAlignedMediaRect(CGRect frame, UIView *parent) {
    CGFloat scale = MAX(1, UIScreen.mainScreen.scale);
    CGRect screen = [parent convertRect:frame toView:nil];
    CGFloat left = round(CGRectGetMinX(screen) * scale) / scale;
    CGFloat top = round(CGRectGetMinY(screen) * scale) / scale;
    CGFloat right = round(CGRectGetMaxX(screen) * scale) / scale;
    CGFloat bottom = round(CGRectGetMaxY(screen) * scale) / scale;
    return [parent convertRect:CGRectMake(left, top, right - left, bottom - top)
                      fromView:nil];
}

static inline void RANPrepareMediaSurface(UIView *media) {
    media.backgroundColor = UIColor.clearColor;
    media.opaque = NO;
    if (media.superview != nil) {
        CGRect frame = RANPixelAlignedMediaRect(media.frame, media.superview);
        if (!CGRectEqualToRect(frame, media.frame)) media.frame = frame;
    }
}

// A creative seam is square unless it reaches this surface's rounded corner.
static inline CGPoint RANCreativeCornerOffset(CGRect creative, CGRect surface,
        CGFloat radius, BOOL right) {
    CGFloat x = right ? CGRectGetMaxX(surface) - CGRectGetMaxX(creative)
            : CGRectGetMinX(creative) - CGRectGetMinX(surface);
    CGFloat y = CGRectGetMinY(creative) - CGRectGetMinY(surface);
    if (radius <= 0 || x >= radius || y >= radius) return CGPointZero;
    CGFloat inset = ceil(0.293 * radius);
    return CGPointMake(MAX(0, inset - x), MAX(0, inset - y));
}

// One struct instead of Java's listener object: the function pointers arrive
// together from C# and are swapped together, so a torn listener can never be
// observed.
typedef struct {
    RANNativeAdLoadingStartedCallback _Nullable loadingStarted;
    RANNativeAdLoadingCompletedCallback _Nullable loadingCompleted;
    RANNativeAdPaidCallback _Nullable adPaid;
    RANNativeAdDisplayedCallback _Nullable displayed;
    RANNativeAdPresentationFailedCallback _Nullable presentationFailed;
    RANNativeAdStateChangedCallback _Nullable stateChanged;
    RANNativeAdShowNotReadyCallback _Nullable showNotReady;
} RANNativeAdListenerCallbacks;

extern const int32_t RANNativeAdInternalLoadError;         // -1, same as Java
extern const int32_t RANNativeAdInternalPresentationError; // -2, same as Java
// The pool stopped loading: its ads fit no place drawing from it.
extern const int32_t RANNativeAdPoolStalledError;          // -3, same as Java

@interface RANBaseAd : NSObject

@property (atomic, readonly) BOOL released;
@property (nonatomic, readonly) int32_t instanceID;

- (instancetype)initWithInstanceID:(int32_t)instanceID;

// Marks the instance released. Subclasses do their teardown on main after
// calling this, same shape as Java's Release() posting to the handler.
- (void)markReleased;

- (void)setListenerCallbacks:(RANNativeAdListenerCallbacks)callbacks;
- (void)clearListenerCallbacks;

// No load generation here. Java captures one per request inside the
// listener it hands the SDK; this side hands the SDK itself as the
// delegate and gets the GADAdLoader back with every callback, so loader
// identity answers the same question - see the guards in RANOverlayAd and
// RANRectAd. A counter that no callback could read was worse than none:
// it read like a guard that was not there.

// Runs on main immediately when already there, else dispatches - the same
// behavior as Java's RunOnMainThread.
+ (void)runOnMainThread:(dispatch_block_t)action;

// The request options CreateNativeAdOptions builds on Android: any media
// aspect ratio, AdChoices in the top-right corner, and the given mute state.
+ (NSArray<GADAdLoaderOptions *> *)adLoaderOptionsWithStartMuted:(BOOL)startMuted;

// Attaches the paid-event handler, reporting through the listener exactly as
// BindPaidEvent does. The isCurrentAd block runs inside the SDK callback, off
// whatever thread the SDK chose - it must be safe there, same as Java.
- (void)bindPaidEventForAd:(GADNativeAd *)ad
              paidAdUnitID:(NSString *)paidAdUnitID
               isCurrentAd:(BOOL (^)(void))isCurrentAd;

// Listener notifications, each a no-op when the callback is absent.
- (void)notifyLoadingStarted;
- (void)notifyAdPaidWithSource:(NSString *)source
                      adUnitID:(NSString *)adUnitID
                         value:(double)value
                  currencyCode:(NSString *_Nullable)currencyCode
                     precision:(int32_t)precision;
- (void)notifyLoadingCompletedWithCode:(int32_t)errorCode
                               message:(NSString *_Nullable)errorMessage
                           cachedCount:(int32_t)cachedCount
                             cacheSize:(int32_t)cacheSize;
- (void)notifyStateChangedWithReady:(BOOL)isReady loading:(BOOL)isLoading;
- (void)notifyShowNotReady;
- (void)notifyDisplayed;
- (void)notifyPresentationFailedWithCode:(int32_t)errorCode
                                 message:(NSString *_Nullable)errorMessage;

// The presenter every window and view controller hangs off - Unity's root
// view controller, the counterpart of the Android Activity parameter.
+ (UIViewController *_Nullable)unityViewController;
+ (BOOL)isViewControllerUsable:(UIViewController *_Nullable)viewController;

@end

// Optional SDK assets must belong to the ad at registration time.
FOUNDATION_EXPORT UIView *_Nullable RANAttachedAdAsset(GADNativeAdView *adView, UIView *_Nullable asset);

// A GADNativeAdView that keeps the SDK's AdChoices mark where the layout
// reserved it. The SDK takes the adChoicesView it is given yet draws its mark
// in a view of its own, pinned to this view's top right corner (the view tree
// on a simulator, GMA 13, 2026-11-28), as it does on Android. Each layout pass
// moves that view onto the reserve's right edge, centred on its height.
@interface RANNativeAdView : GADNativeAdView
// Reconcile dependent controls after the SDK settles its drawn mark.
@property (nonatomic, copy, nullable) dispatch_block_t ran_sdkMarkDidLayout;
- (void)placeSdkMark;
- (nullable UIView *)ran_sdkMark;
@end

// The adChoicesView a RANNativeAdView is given: wherever its layout moves it,
// the SDK's mark follows at once.
@interface RANAdChoicesReserve : GADAdChoicesView
// Set where the reserve stands on a picture's top corner: the mark, shorter
// than the reserve, keeps to its top instead of its middle, flush with the
// picture as on Android.
@property (nonatomic) BOOL hugsCorner;
@end

// An app icon as a launcher draws one, in every ad: on a white tile (a
// transparent ground otherwise loses its dark marks on a dark surface), the
// corners rounded, a hairline round it so the rounding reads where the
// icon's own ground is the surface's color.
@interface RANIconView : UIImageView
@end

// The icon standing in for the creative's picture - one it does not carry, or
// a still one its place cannot show at the 120pt the policy holds a media
// view to: shown as the picture would be, fitted to the whole slot with
// square corners, on the icon's blurred copy the layout paints behind the
// slot (RANCreativeBackdrop). On a white ground, as every icon: a transparent
// one keeps its dark marks. No GADMediaView is registered then; leaving the
// picture out is allowed, as a main image or video is not a required asset.
//
// The slot takes its layout's size alone: measured from its child, it would
// take the icon bitmap's own size, routinely taller than the whole place.
@interface RANIconMediaView : RANFrameLayoutView
@property (nonatomic, strong, readonly) UIImageView *icon;
- (instancetype)initWithIcon:(UIImage *_Nullable)image;
// The rounded cell this slot stands in, an ancestor; the icon keeps its
// corners off that cell's curve.
- (void)ran_keepWithinCell:(UIView *)cell cornerRadius:(CGFloat)cornerRadius;
@end

NS_ASSUME_NONNULL_END