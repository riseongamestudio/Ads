#import "RANBaseAd.h"

#include <stdatomic.h>

// Provided by Unity's iOS trampoline at link time.
extern "C" UIViewController* UnityGetGLViewController(void);

const int32_t RANNativeAdInternalLoadError = -1;
const int32_t RANNativeAdPoolStalledError = -3;
const int32_t RANNativeAdInternalPresentationError = -2;

UIView *RANAttachedAdAsset(GADNativeAdView *adView, UIView *asset) {
    return asset != adView && [asset isDescendantOfView:adView] ? asset : nil;
}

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
                             cacheSize:(int32_t)cacheSize {
    RANNativeAdListenerCallbacks callbacks = [self currentCallbacks];
    if (callbacks.loadingCompleted == NULL) return;
    callbacks.loadingCompleted(
            self.instanceID
          , errorCode
          , (errorMessage ?: @"").UTF8String
          , cachedCount
          , cacheSize);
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

// An icon's corners, as a launcher rounds them.
static const CGFloat kRANIconCornerRatio = 0.22f;
// The hairline round the tile.
static const uint32_t kRANIconEdge = 0x1F000000;
static const CGFloat kRANIconEdgeWidth = 0.5f;

static CGFloat RANIconMediaResolve(CGFloat minimum, RANMeasureSpec spec) {
    if (spec.mode == RANMeasureSpecExactly) return spec.size;
    if (spec.mode == RANMeasureSpecAtMost) return MIN(minimum, spec.size);
    return minimum;
}

// How far down from the cell's edge the curve still stands at this distance
// in from its side.
static CGFloat RANCurveDepth(CGFloat inFromSide, CGFloat radius) {
    if (inFromSide >= radius) return 0;

    CGFloat fromCentre = radius - MAX(0, inFromSide);
    return ceil(radius - sqrt(radius * radius - fromCentre * fromCentre));
}

// Inside a cell with rounded corners the icon is the largest whose four
// corners stay clear of the curve. The curve's depth at a corner's x is
// continuous - nothing at a whole radius in from the side, deeper the nearer
// the side - so an icon well inside the cell's width reaches its very edge,
// and a wide one stops exactly where its corners meet the curve. The slot may
// reach into the cell's edge clearance for this; the icon takes only what
// its corners allow.
@implementation RANIconMediaView {
    __weak UIView *_cell;
    CGFloat _cornerRadius;
}

- (void)ran_keepWithinCell:(UIView *)cell cornerRadius:(CGFloat)cornerRadius {
    _cell = cell;
    _cornerRadius = MAX(0, cornerRadius);
    [self setNeedsLayout];
}

// {top, bottom}: how far in from this slot's top and bottom an icon this
// wide, centered, must stand for its corners to clear the cell's curve.
- (UIEdgeInsets)ran_roomForIconWidth:(CGFloat)iconWidth {
    UIView *cell = _cell;
    if (cell == nil || _cornerRadius <= 0 || ![self isDescendantOfView:cell]) {
        return UIEdgeInsetsZero;
    }
    CGRect slot = [self convertRect:self.bounds toView:cell];
    CGFloat leftInCell = CGRectGetMinX(slot) + (slot.size.width - iconWidth) / 2;
    CGFloat rightGap = cell.bounds.size.width - (leftInCell + iconWidth);
    CGFloat depth = MAX(RANCurveDepth(leftInCell, _cornerRadius)
                      , RANCurveDepth(rightGap, _cornerRadius));
    CGFloat bottomGap = cell.bounds.size.height - CGRectGetMaxY(slot);
    return UIEdgeInsetsMake(
            MAX(0, depth - CGRectGetMinY(slot)), 0, MAX(0, depth - bottomGap), 0);
}

- (instancetype)initWithIcon:(UIImage *)image {
    self = [super initWithFrame:CGRectZero];
    if (self == nil) return nil;
    _icon = [[UIImageView alloc] init];
    _icon.contentMode = UIViewContentModeScaleToFill;
    _icon.backgroundColor = UIColor.whiteColor;
    _icon.image = image;
    [self addSubview:_icon];
    return self;
}

- (void)ran_measureWithWidthSpec:(RANMeasureSpec)widthSpec
                     heightSpec:(RANMeasureSpec)heightSpec {
    CGSize minimum = self.ran_minimumSize;
    self.ran_measuredSize = CGSizeMake(
            RANIconMediaResolve(minimum.width, widthSpec)
          , RANIconMediaResolve(minimum.height, heightSpec));
}

// Its layouts set its frame directly as often as through a measure pass, so
// the icon is placed from the bounds alone.
- (void)ran_layoutWithFrame:(CGRect)frame {
    self.frame = frame;
    [self setNeedsLayout];
    [self layoutIfNeeded];
}

- (void)layoutSubviews {
    [super layoutSubviews];
    CGSize size = self.bounds.size;
    CGSize picture = _icon.image.size;
    CGFloat aspect = picture.width > 0 && picture.height > 0
            ? picture.width / picture.height
            : 1;
    // The largest height whose icon fits; fitting only gets harder as the
    // icon grows, so the search halves, to a pixel.
    CGFloat low = 0;
    // At most two device pixels per source pixel.
    CGFloat pixelsHigh = _icon.image.CGImage ? CGImageGetHeight(_icon.image.CGImage)
            : picture.height * _icon.image.scale;
    CGFloat high = MIN(size.height, pixelsHigh * 2 / MAX(1, UIScreen.mainScreen.scale));
    while (high - low > 0.5) {
        CGFloat middle = (low + high) / 2;
        CGFloat middleWidth = middle * aspect;
        UIEdgeInsets room = [self ran_roomForIconWidth:middleWidth];
        if (middleWidth <= size.width
                && middle <= size.height - room.top - room.bottom) {
            low = middle;
        } else {
            high = middle;
        }
    }
    CGFloat height = floor(low);
    CGFloat width = floor(height * aspect);
    UIEdgeInsets room = [self ran_roomForIconWidth:width];
    // Centered in the height its corners may use.
    CGRect icon = CGRectMake(
            round((size.width - width) / 2)
          , round(room.top + (size.height - room.top - room.bottom - height) / 2)
          , width
          , height);
    _icon.frame = icon;

    // Stand-in marks belong to the blurred slot, regardless of icon size.
    CGRect markCorners = self.bounds;
    if (_cell != nil && _cornerRadius > 0 && [self isDescendantOfView:_cell]) {
        CGRect slot = [self convertRect:self.bounds toView:_cell];
        CGFloat inset = ceil(0.293 * _cornerRadius);
        if (slot.origin.y < inset) {
            CGFloat left = MAX(0, inset - slot.origin.x);
            CGFloat right = MAX(0, CGRectGetMaxX(slot) - (_cell.bounds.size.width - inset));
            if (left > 0 || right > 0) {
                markCorners.origin.y += inset - slot.origin.y;
                markCorners.origin.x += left;
                markCorners.size.width -= left + right;
            }
        }
    }
    for (UIView *mark in self.subviews) {
        if (mark == _icon || mark.ran_gone) continue;

        UIEdgeInsets margins = mark.ran_layoutMargins;
        CGFloat markWidth = MAX(0, mark.ran_layoutWidth);
        CGFloat markHeight = MAX(0, mark.ran_layoutHeight);
        CGFloat x = mark.ran_layoutGravity & RANGravityRight
                ? CGRectGetMaxX(markCorners) - markWidth - margins.right
                : CGRectGetMinX(markCorners) + margins.left;
        [mark ran_layoutWithFrame:CGRectMake(
                x, CGRectGetMinY(markCorners) + margins.top, markWidth, markHeight)];
    }
}

@end

@implementation RANIconView {
    CAShapeLayer *_tileMask;
    CAShapeLayer *_edge;
}

- (instancetype)initWithFrame:(CGRect)frame {
    self = [super initWithFrame:frame];
    if (self) {
        self.backgroundColor = UIColor.whiteColor;
        _tileMask = [CAShapeLayer layer];
        self.layer.mask = _tileMask;
        _edge = [CAShapeLayer layer];
        _edge.fillColor = nil;
        _edge.strokeColor = [UIColor colorWithRed:((kRANIconEdge >> 16) & 0xFF) / 255.0
                                            green:((kRANIconEdge >> 8) & 0xFF) / 255.0
                                             blue:(kRANIconEdge & 0xFF) / 255.0
                                            alpha:((kRANIconEdge >> 24) & 0xFF) / 255.0].CGColor;
        _edge.lineWidth = kRANIconEdgeWidth;
        [self.layer addSublayer:_edge];
    }
    return self;
}

- (void)setImage:(UIImage *)image {
    [super setImage:image];
    [self setNeedsLayout];
}

- (void)layoutSubviews {
    [super layoutSubviews];
    CGRect tile = self.bounds;
    CGFloat radius = MIN(tile.size.width, tile.size.height) * kRANIconCornerRatio;
    [CATransaction begin];
    [CATransaction setDisableActions:YES];
    _tileMask.frame = self.bounds;
    _tileMask.path = [UIBezierPath bezierPathWithRoundedRect:tile cornerRadius:radius].CGPath;
    _edge.frame = self.bounds;
    CGFloat half = kRANIconEdgeWidth / 2;
    _edge.path = [UIBezierPath bezierPathWithRoundedRect:CGRectInset(tile, half, half)
                                            cornerRadius:MAX(0, radius - half)].CGPath;
    [CATransaction commit];
}

@end