#import <UIKit/UIKit.h>
#import <GoogleMobileAds/GoogleMobileAds.h>
#import "RANNativeLayout.h"

@interface RANNativeTextMeasure : NSObject <INativeTextMeasure>
+ (UIFont *)Font:(int)role size:(double)size;
+ (NSAttributedString *)Text:(NSString *)text role:(int)role size:(double)size;
@end

// All native forms share this view. Only applyLayout places asset views.
@interface RANNativeAdSurface : UIView
@property(nonatomic, readonly) NativeLayoutInput *input;
@property(nonatomic, readonly) NativeLayoutResult *result;
@property(nonatomic, readonly) GADNativeAdView *adView;
@property(nonatomic, readonly) UIButton *control;
@property(nonatomic, readonly) UIButton *returnPill;
@property(nonatomic, readonly) CGFloat top;
+ (NativeLayoutInput *)Input:(GADNativeAd *)ad form:(int)form width:(double)width height:(double)height;
- (instancetype)initWithAd:(GADNativeAd *)ad input:(NativeLayoutInput *)input;
- (void)applyLayout;
- (void)countdown:(int64_t)remaining;
- (void)releaseContent;
@end
