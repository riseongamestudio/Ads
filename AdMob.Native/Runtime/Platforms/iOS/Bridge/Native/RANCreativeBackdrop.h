// Counterpart of com.riseon.ads.admobnative.CreativeBackdrop - the
// blurred copy of a creative's picture that a picture stands on wherever it
// meets a rounded edge: the end card's banner, the app open card's picture,
// the half panel's, a rect cell's. The rounding then cuts the copy and never
// the creative. A plain tone when the ad has no picture.
// Behind a video, of the still Google sends with it: blurred this far, any
// frame of the video gives the same ground, and the frames the player draws
// are out of reach.
//
// Blurred in software as on Android, so both platforms show the same copy:
// the picture shrunk to a few dozen pixels and box-blurred three times, drawn
// back up with filtering. A layer, so it sits under a container's subviews
// without joining their layout; its frame is the band it paints.
// Centred on the creative as drawn, at its size or larger: the picture stands
// on its own copy, which runs out from it to the band's edges.

#import <UIKit/UIKit.h>
#import "RANMeasureLayout.h"

@class RANAdTextLabel;

NS_ASSUME_NONNULL_BEGIN

@interface RANCreativeBackdrop : CALayer

- (instancetype)initWithPicture:(UIImage *_Nullable)picture;
// The band it paints, and the view the creative is drawn in, both in its
// superlayer's coordinates: the picture is fitted inside that view, and the
// copy centred on the picture. An empty creative centres it on the band.
- (void)ran_placeInBand:(CGRect)band creative:(CGRect)creative;

@end

// The bottom text block and its protection gradient, shared by cells and panels.
@interface RANProtectionScrimView : RANFrameLayoutView
@property (nonatomic, strong, nullable) UIImageView *icon;
@property (nonatomic, weak, nullable) UIView *attribution;
@property (nonatomic, readonly) CGRect attributionFrame;
@property (nonatomic, strong, nullable) RANAdTextLabel *headline;
@property (nonatomic, strong, nullable) RANAdTextLabel *body;
@property (nonatomic, strong, nullable) RANAdTextLabel *advertiser;
@property (nonatomic, strong, nullable) UIView *rating;
@property (nonatomic, strong, nullable) UIButton *callToAction;
@property (nonatomic) CGSize panelSize;
@property (nonatomic) CGFloat minimumTextTop;
// Extend only the protection surface, without granting space to content.
@property (nonatomic) CGFloat bottomSurfaceInset;
@property (nonatomic, readonly) CGFloat textTop;
@end

NS_ASSUME_NONNULL_END