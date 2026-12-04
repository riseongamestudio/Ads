
#import <UIKit/UIKit.h>
#import <GoogleMobileAds/GoogleMobileAds.h>



NS_ASSUME_NONNULL_BEGIN

@interface RANOverlayAdContentView : UIView

- (instancetype)initWithNativeAd:(GADNativeAd *)nativeAd
            countDownRemainingMs:(int64_t)countDownRemainingMs
                     closeOnLeft:(BOOL)closeOnLeft
                     timerOnLeft:(BOOL)timerOnLeft
                      fullScreen:(BOOL)fullScreen
                 backgroundColor:(int32_t)backgroundColor
                 redirectOnClose:(BOOL)redirectOnClose
            requestedPanelHeight:(CGFloat)requestedPanelHeight
                          layout:(int32_t)layout
                         onClose:(dispatch_block_t)onClose;

+ (CGFloat)resolveHalfScreenPanelHeightForRatio:(float)heightRatio;

+ (CGFloat)resolveInitialPanelHeightForFullScreen:(BOOL)fullScreen
                                      heightRatio:(float)heightRatio
                                  hasVideoContent:(BOOL)hasVideoContent;

@property (nonatomic, readonly) CGFloat resolvedPanelHeight;

@property (nonatomic, readonly) BOOL layoutUnrenderable;

- (void)releaseContent;

- (void)onPresented;
- (void)onPresentedWithRemainingMs:(int64_t)remainingMs;
- (void)onPaused;
- (int64_t)countDownRemainingMs;

- (void)commitAdClick;

- (void)adWillPresentScreen;
- (void)adDidDismissScreen;

@end

NS_ASSUME_NONNULL_END
