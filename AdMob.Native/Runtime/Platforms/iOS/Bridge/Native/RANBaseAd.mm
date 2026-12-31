#import "RANBaseAd.h"
#import "UnityInterface.h"

#include <stdatomic.h>

const int32_t RANNativeAdInternalLoadError = -1;
const int32_t RANNativeAdPoolStalledError = -3;
const int32_t RANNativeAdInternalPresentationError = -2;



@implementation RANBaseAd {
    atomic_bool _released;
    // Callbacks are read on SDK threads and written from Unity's thread; the
    // struct swap is guarded so a reader never sees half of an update.
    RANNativeAdListenerCallbacks _callbacks;
    NSObject *_callbacksLock;
}

- (instancetype)initWithInstanceID:(int32_t)instanceID {
    self = [super init];
    if (self == nil) return nil;

    _instanceID = instanceID;
    _callbacksLock = [NSObject new];
    atomic_init(&_released, false);
    return self;
}

- (BOOL)released {
    return atomic_load(&_released);
}

- (void)markReleased {
    atomic_store(&_released, true);
}

- (void)setListenerCallbacks:(RANNativeAdListenerCallbacks)callbacks {
    if (self.released) return;
    @synchronized (_callbacksLock) {
        _callbacks = callbacks;
    }
}

- (void)clearListenerCallbacks {
    RANNativeAdListenerCallbacks empty = {0};
    @synchronized (_callbacksLock) {
        _callbacks = empty;
    }
}

- (RANNativeAdListenerCallbacks)currentCallbacks {
    @synchronized (_callbacksLock) {
        return _callbacks;
    }
}

+ (void)runOnMainThread:(dispatch_block_t)action {
    if (action == nil) return;

    if (NSThread.isMainThread) {
        action();
    } else {
        dispatch_async(dispatch_get_main_queue(), action);
    }
}

+ (NSArray<GADAdLoaderOptions *> *)adLoaderOptionsWithStartMuted:(BOOL)startMuted {
    GADVideoOptions *videoOptions = [[GADVideoOptions alloc] init];
    videoOptions.startMuted = startMuted;

    GADNativeAdMediaAdLoaderOptions *mediaOptions =
            [[GADNativeAdMediaAdLoaderOptions alloc] init];
    mediaOptions.mediaAspectRatio = GADMediaAspectRatioAny;

    GADNativeAdViewAdOptions *viewOptions =
            [[GADNativeAdViewAdOptions alloc] init];
    viewOptions.preferredAdChoicesPosition =
            GADAdChoicesPositionTopRightCorner;

    return @[ videoOptions, mediaOptions, viewOptions ];
}

- (void)bindPaidEventForAd:(GADNativeAd *)ad
              paidAdUnitID:(NSString *)paidAdUnitID
               isCurrentAd:(BOOL (^)(void))isCurrentAd {
    __weak RANBaseAd *weakSelf = self;
    __weak GADNativeAd *weakAd = ad;
    ad.paidEventHandler = ^(GADAdValue *_Nonnull adValue) {
        RANBaseAd *strongSelf = weakSelf;
        if (strongSelf == nil
                || strongSelf.released
                || isCurrentAd == nil
                || !isCurrentAd()) {
            return;
        }

        NSString *source = @"";
        GADNativeAd *strongAd = weakAd;
        GADAdNetworkResponseInfo *loadedResponse =
                strongAd.responseInfo.loadedAdNetworkResponseInfo;
        if (loadedResponse.adNetworkClassName != nil) {
            source = loadedResponse.adNetworkClassName;
        }
        // GADAdValue is already denominated in currency units, unlike the
        // Android micros - no division here or the value shrinks 10^6-fold.
        [strongSelf notifyAdPaidWithSource:source
                                  adUnitID:paidAdUnitID
                                     value:adValue.value.doubleValue
                              currencyCode:adValue.currencyCode
                                 precision:(int32_t)adValue.precision];
    };
}

- (void)notifyLoadingStarted {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.loadingStarted == NULL) return;
    callbacks.loadingStarted(self.instanceID);
}

- (void)notifyLoadingCompletedWithCode:(int32_t)errorCode
                               message:(NSString *)errorMessage
                           cachedCount:(int32_t)cachedCount
                             cacheSize:(int32_t)cacheSize network:(NSString * _Nullable)network adId:(NSString * _Nullable)adId {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.loadingCompleted == NULL) return;
    callbacks.loadingCompleted(
            self.instanceID
          , errorCode
          , (errorMessage ?: @"").UTF8String
          , cachedCount
          , cacheSize
          , network.UTF8String
          , adId.UTF8String);
}

- (void)notifyAdPaidWithSource:(NSString *)source
                      adUnitID:(NSString *)adUnitID
                         value:(double)value
                  currencyCode:(NSString *)currencyCode
                     precision:(int32_t)precision {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.adPaid == NULL) return;
    callbacks.adPaid(
            self.instanceID
          , (source ?: @"").UTF8String
          , (adUnitID ?: @"").UTF8String
          , value
          , (currencyCode ?: @"").UTF8String
          , precision);
}

- (void)notifyStateChangedWithReady:(BOOL)isReady loading:(BOOL)isLoading {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.stateChanged == NULL) return;
    callbacks.stateChanged(self.instanceID, isReady, isLoading);
}

- (void)notifyShowNotReady {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.showNotReady == NULL) return;
    callbacks.showNotReady(self.instanceID);
}

- (void)notifyDisplayed {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.displayed == NULL) return;
    callbacks.displayed(self.instanceID);
}

- (void)notifyPresentationFailedWithCode:(int32_t)errorCode
                                 message:(NSString *)errorMessage {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.presentationFailed == NULL) return;
    callbacks.presentationFailed(
            self.instanceID
          , errorCode
          , (errorMessage ?: @"").UTF8String);
}

+ (UIViewController *)unityViewController {
    return UnityGetGLViewController();
}

+ (BOOL)isViewControllerUsable:(UIViewController *)viewController {
    return viewController != nil && viewController.view.window != nil;
}

@end

static void *kRANSDKMarkBoundsContext = &kRANSDKMarkBoundsContext;

@implementation RANNativeAdView {
    UIView *_observedSdkMark;
    BOOL _placingSdkMark;
}

- (void)dealloc {
    [_observedSdkMark removeObserver:self forKeyPath:@"bounds" context:kRANSDKMarkBoundsContext];
}

- (void)observeValueForKeyPath:(NSString *)keyPath ofObject:(id)object
                      change:(NSDictionary *)change context:(void *)context {
    if (context == kRANSDKMarkBoundsContext) {
        [self placeSdkMark];
    } else {
        [super observeValueForKeyPath:keyPath ofObject:object change:change context:context];
    }
}

- (void)didAddSubview:(UIView *)subview {
    [super didAddSubview:subview];
    [self setNeedsLayout];
}

- (void)layoutSubviews {
    [super layoutSubviews];
    // The reserve's place comes out of the content's own pass, which would
    // otherwise run after this one.
    for (UIView *child in self.subviews) [child layoutIfNeeded];
    [self placeSdkMark];
}

- (void)placeSdkMark {
    if (_placingSdkMark) return;
    UIView *reserve = self.adChoicesView;
    if (reserve == nil || reserve.window != self.window) return;
    UIView *mark = [self ran_sdkMark];
    if (mark == nil) return;
    if (_observedSdkMark != mark) {
        [_observedSdkMark removeObserver:self forKeyPath:@"bounds" context:kRANSDKMarkBoundsContext];
        _observedSdkMark = mark;
        [mark addObserver:self forKeyPath:@"bounds" options:0 context:kRANSDKMarkBoundsContext];
    }
    _placingSdkMark = YES;
    CGRect slot = [reserve convertRect:reserve.bounds toView:self];
    CGSize size = mark.bounds.size;
    BOOL hugsCorner = [reserve isKindOfClass:RANAdChoicesReserve.class]
            && ((RANAdChoicesReserve *)reserve).hugsCorner;
    mark.frame = CGRectMake(
            CGRectGetMaxX(slot) - size.width
          , hugsCorner
                    ? CGRectGetMinY(slot)
                    : CGRectGetMidY(slot) - size.height / 2
          , size.width
          , size.height);
    [self bringSubviewToFront:mark];
    _placingSdkMark = NO;
    if (self.ran_sdkMarkDidLayout) self.ran_sdkMarkDidLayout();
}

// The SDK's own child carrying the mark, found by its class's name: the SDK
// publishes no handle to it.
- (UIView *)ran_sdkMark {
    for (UIView *child in self.subviews) {
        if ([child isKindOfClass:GADAdChoicesView.class]) continue;
        NSString *name = NSStringFromClass(child.class);
        if ([name containsString:@"Attribution"]
                || [name containsString:@"AdChoices"]) {
            return child;
        }
    }
    return nil;
}

@end

@implementation RANAdChoicesReserve

- (void)setFrame:(CGRect)frame {
    [super setFrame:frame];
    [self ran_moveSdkMark];
}

- (void)setCenter:(CGPoint)center {
    [super setCenter:center];
    [self ran_moveSdkMark];
}

- (void)ran_moveSdkMark {
    for (UIView *view = self.superview; view != nil; view = view.superview) {
        if ([view isKindOfClass:RANNativeAdView.class]) {
            [(RANNativeAdView *)view placeSdkMark];
            return;
        }
    }
}

@end
