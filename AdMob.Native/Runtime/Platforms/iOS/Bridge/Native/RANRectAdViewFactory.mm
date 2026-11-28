#import "RANRectAdViewFactory.h"
#import "RANAdTheme.h"
#import "RANBaseAd.h"
#import "RANCreativeBackdrop.h"

static NSString *const kRANTag = @"RectAd";

// Values carried over verbatim; dp reads as points, px floors convert
// through the screen scale where noted.
// The 120pt floor holds for every creative, a still picture's as well as a
// video's: the SDK flags a smaller MediaView as an implementation problem and
// warns that such slots will be demonetized. A slot too small for it takes a
// layout without the picture.
static const CGFloat kRANMinVideoMediaSize = 120;
static const CGFloat kRANMinImageMediaSize = 120;
// The least line width worth giving a headline next to an icon. Below it
// even a marquee reads as a sliver, so the icon leaves the line and the
// text takes the full width instead.
static const CGFloat kRANRectAdMinIconRowTextWidth = 72;
static const CGFloat kRANMinAttributionSizePx = 15;
static const CGFloat kRANAttributionWidth = 24;
static const CGFloat kRANAttributionHeight = 18;
// The AdChoices view's side, whatever the cell: the SDK draws its mark in
// the view, so the validator and the dodge both see the real mark.
static const CGFloat kRANAdChoicesMarkSize = 15;
static const CGFloat kRANAdChoicesDodgeGap = 2;
static const NSInteger kRANAdChoicesDodgePasses = 3;
// On a 96dp slot the short-side ratio lands on this floor every time, so
// the floor is the height; 24dp presses (the whole rect is clickable) and
// leaves the assets above it their share.
static const CGFloat kRANCtaMinHeight = 24;
// The smallest target a finger finds reliably (Material's 48dp), so a
// two-letter label does not shrink the button to a sliver.
static const CGFloat kRANCtaMinWidth = 48;
static const CGFloat kRANVideoRailMinWidthCompact = 72;
static const CGFloat kRANVideoRailMinWidthRegular = 88;
static const CGFloat kRANVideoRailMinWidthRoomy = 104;
static const CGFloat kRANVideoRailIconCompact = 36;
static const CGFloat kRANVideoRailIconRegular = 40;
static const CGFloat kRANVideoRailIconRoomy = 48;
static const CGFloat kRANVideoRailCtaHeightCompact = 32;
static const CGFloat kRANVideoRailCtaHeightRegular = 36;
static const CGFloat kRANVideoRailCtaHeightRoomy = 40;
static const CGFloat kRANVideoRailEdgePadding = 2;
static const CGFloat kRANVideoHeadlineHorizontalPadding = 4;
static const CGFloat kRANVideoHeadlineVerticalPadding = 2;
static const CGFloat kRANMediaLeftTextWidthCompact = 80;
static const CGFloat kRANMediaLeftTextWidthRegular = 96;
static const CGFloat kRANMediaLeftTextWidthRoomy = 120;
// The floor for the icon standing in for the picture: a list's avatar.
// Anything under it reads as decoration, not as the picture's stand-in.
static const CGFloat kRANIconMediaFloor = 48;
// Lines enough for any body: AdMob caps it at 90 characters.
static const NSInteger kRANWholeBodyMaxLines = 8;

// Rating and advertiser stop riding the scale ladder below this.
// The smallest each text is ever set at, whatever the scale: the headline a
// step above the lines under it, so the order of the texts never turns over.
// A candidate that needs less does not fit.
const CGFloat kRANHeadlineMinSize = 12;
const CGFloat kRANSecondaryMinSize = 11;
static const CGFloat kRANBadgeShortSideRatio = 0.10f;
static const CGFloat kRANAttributionAspectRatio = 4.0f / 3.0f;
static const CGFloat kRANAttributionTextHeightRatio = 0.55f;
// Boxes are sized from the ad, labels are sized from their box; the call to
// action box is deliberately 1.8x the badge box.
static const CGFloat kRANCtaShortSideRatio = 0.18f;
static const CGFloat kRANCtaMaxHeight = 36;
static const CGFloat kRANCtaTextHeightRatio = 0.45f;
static const double kRANMaxStarRating = 5;
// The tier is a ladder of text sizes, not a claim about the cell: a 96pt
// cell can win on the roomy rung, and when it does its borders must still
// be a small cell's borders. Every spacing the tier hands out is therefore
// capped by the cell's own short side.
static const CGFloat kRANCellSpacingRatio = 0.02f;
static const CGFloat kRANCellCtaPaddingRatio = 0.035f;
static const CGFloat kRANCellEdgePaddingRatio = 0.015f;
// How far a straight-edged asset has to stand back from a rounded corner
// of radius r so that its own corner just touches the arc: the arc's
// center sits r in from both edges, the asset's corner sits d in from
// both, and the two are r apart exactly when (r - d) * sqrt(2) = r, so
// d = r * (1 - 1 / sqrt(2)). Less and the corner is cut off; more and the
// cell wastes border it was never asked for.
static const double kRANCornerInsetRatio = 1.0 - M_SQRT1_2;

static UIColor *RANRectAdARGB(uint32_t argb) {
    return [UIColor colorWithRed:((argb >> 16) & 0xFF) / 255.0
                           green:((argb >> 8) & 0xFF) / 255.0
                            blue:(argb & 0xFF) / 255.0
                           alpha:((argb >> 24) & 0xFF) / 255.0];
}

@implementation RANRectAdAssetViews
@end

@implementation RANRectAdProbeLayout
@end

@implementation RANRectAdNativeAdViewResult
@end

// The height handed to the button is a minimum; the row it sits in can
// stretch it, and the label always follows the height the button actually
// ends up with.
@interface RANRectAdCallToActionButton : UIButton
- (void)ran_applyLabelSizeForHeight:(CGFloat)height;
@end

@implementation RANRectAdCallToActionButton

- (void)layoutSubviews {
    [super layoutSubviews];
    [self ran_applyLabelSizeForHeight:self.bounds.size.height];
    // A pill, whatever height the row stretched it to.
    CGSize size = self.bounds.size;
    self.layer.cornerRadius = MIN(size.width, size.height) / 2;
}

- (void)ran_applyLabelSizeForHeight:(CGFloat)height {
    CGFloat target = MAX(1, height) * kRANCtaTextHeightRatio;
    if (fabs(self.titleLabel.font.pointSize - target) < 0.5) return;
    self.titleLabel.font = [self.titleLabel.font fontWithSize:target];
}

@end

// A GADMediaView whose still-image fallback child always fills it.
@interface RANRectAdMediaView : GADMediaView
@property (nonatomic, strong, nullable) UIImageView *fallbackImageView;
@end

@implementation RANRectAdMediaView

- (void)layoutSubviews {
    [super layoutSubviews];
    self.fallbackImageView.frame = self.bounds;
}

@end

// The cell's root: it paints the creative's blurred copy behind the picture,
// run out from it to the cell's edges on the picture's side - across the top
// over a top band, down the side beside a side column, the whole cell under a
// background picture - so the cell's rounding cuts the copy and not the
// creative (RANCreativeBackdrop).
@interface RANRectAdRootView : RANFrameLayoutView
@property (nonatomic, strong, nullable) RANCreativeBackdrop *mediaBackdrop;
@property (nonatomic, weak, nullable) UIView *backdropMedia;
@property (nonatomic, weak, nullable) UIView *backdropFoot;
@property (nonatomic) RANRectAdTemplate backdropTemplate;
@end

@implementation RANRectAdRootView

- (void)ran_layoutWithFrame:(CGRect)frame {
    [super ran_layoutWithFrame:frame];
    RANCreativeBackdrop *copy = self.mediaBackdrop;
    if (copy == nil) return;

    UIView *media = self.backdropMedia;
    if (media == nil || media.superview == nil || media.ran_gone) {
        [copy ran_placeInBand:CGRectZero creative:CGRectZero];
        return;
    }
    CGRect picture = [media convertRect:media.bounds toView:self];
    UIView *drawn = [media isKindOfClass:RANIconMediaView.class]
            ? ((RANIconMediaView *)media).icon
            : media;
    CGRect creative = [drawn convertRect:drawn.bounds toView:self];
    CGSize size = self.bounds.size;
    UIView *foot = self.backdropFoot;
    CGFloat sideBottom = foot != nil && foot.superview != nil
            ? CGRectGetMaxY([foot convertRect:foot.bounds toView:self])
            : size.height;
    switch (self.backdropTemplate) {
        case RANRectAdTemplateMediaTop:
            [copy ran_placeInBand:CGRectMake(0, 0, size.width, CGRectGetMaxY(picture))
                         creative:creative];
            break;
        case RANRectAdTemplateMediaLeft:
            [copy ran_placeInBand:CGRectMake(0, 0, CGRectGetMaxX(picture), sideBottom)
                         creative:creative];
            break;
        case RANRectAdTemplateMediaRight:
            [copy ran_placeInBand:CGRectMake(
                                        CGRectGetMinX(picture)
                                      , 0
                                      , size.width - CGRectGetMinX(picture)
                                      , sideBottom)
                         creative:creative];
            break;
        default:
            [copy ran_placeInBand:CGRectMake(0, 0, size.width, size.height)
                         creative:creative];
            break;
    }
}

@end

// One anchor per block: where the icon stands alone above the text, the
// text centers under it. A centered icon over left-aligned lines reads as
// two blocks that never agreed with each other.
static void RANRectAdCentreUnderIcon(UIView *view) {
    if (view == nil) return;

    if ([view isKindOfClass:UILabel.class]) {
        ((UILabel *)view).textAlignment = NSTextAlignmentCenter;
    } else if ([view isKindOfClass:RANAdTextLabel.class]) {
        // The headline, body and advertiser are not UILabels; their lines
        // centre through their own alignment.
        ((RANAdTextLabel *)view).textAlignment = NSTextAlignmentCenter;
    }
    view.ran_layoutGravity = RANGravityCenterHorizontal;
}

static void RANRectAdCentreBlock(RANRectAdAssetViews *views) {
    RANRectAdCentreUnderIcon(views.headline);
    RANRectAdCentreUnderIcon(views.body);
    RANRectAdCentreUnderIcon(views.advertiser);
    RANRectAdCentreUnderIcon(views.rating);
}

@implementation RANRectAdViewFactory {
    GADNativeAd *_nativeAd;
    CGFloat _slotShortSide;
    CGFloat _screenScale;
    // The clearance every asset keeps from the cell's rounded corners; 0
    // on a square cell. Spent once, as the outer column's padding on every
    // template but the scrim one, where the background picture is meant
    // to run under the curve and only the block in front stands back.
    CGFloat _cornerInset;
    CGFloat _roundCorner;
    // Whether the texts sit on the scrim template's veil, dark whatever the
    // theme, rather than on the theme's surface.
    BOOL _onVeil;
}

- (instancetype)initWithNativeAd:(GADNativeAd *)nativeAd
                 slotShortSidePt:(CGFloat)slotShortSidePt
                   roundCornerPt:(CGFloat)roundCornerPt {
    self = [super init];
    if (self == nil) return nil;
    _nativeAd = nativeAd;
    _slotShortSide = MAX(1, slotShortSidePt);
    _screenScale = MAX(1, UIScreen.mainScreen.nativeScale);
    _cornerInset = roundCornerPt <= 0
            ? 0
            : ceil(roundCornerPt * kRANCornerInsetRatio);
    _roundCorner = MAX(0, roundCornerPt);
    return self;
}

// How much further than the corner clearance the video column stands in from
// the cell's left edge: it runs the cell's full height, so only a whole
// radius keeps the rounding off every frame of the video.
- (CGFloat)ran_videoColumnCornerOffset {
    return MAX(0, _roundCorner - _cornerInset);
}

// The picture the copy behind the media is made of: the first image the ad
// carries, else the media's own still - or the icon where it stands in for
// the picture.
- (UIImage *)ran_backdropPictureForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.iconMedia) return _nativeAd.icon.image;
    for (GADNativeAdImage *image in _nativeAd.images) {
        if (image.image != nil) return image.image;
    }
    return _nativeAd.mediaContent.mainImage;
}

- (CGFloat)ran_ptFromPx:(CGFloat)px {
    return px / _screenScale;
}

// ---------------------------------------------------------------------------
// Asset queries
// ---------------------------------------------------------------------------

- (BOOL)hasVideoContent {
    return _nativeAd.mediaContent.hasVideoContent;
}

- (BOOL)hasValidStarRating {
    return [self resolveStarRating] > 0;
}

- (double)resolveStarRating {
    NSDecimalNumber *starRating = _nativeAd.starRating;
    double value = starRating.doubleValue;
    if (starRating == nil || value <= 0 || isnan(value) || isinf(value)) {
        return 0;
    }
    return MIN(kRANMaxStarRating, value);
}

- (BOOL)canRenderMainImage:(UIImage *)mainImage {
    return mainImage != nil;
}

- (BOOL)hasRenderableIcon {
    return _nativeAd.icon.image != nil;
}

- (UIImage *)findMainImage {
    for (GADNativeAdImage *image in _nativeAd.images) {
        if (image.image != nil) return image.image;
    }
    GADMediaContent *content = _nativeAd.mediaContent;
    if (content != nil && !content.hasVideoContent) {
        return content.mainImage;
    }
    return nil;
}

// ---------------------------------------------------------------------------
// Metrics
// ---------------------------------------------------------------------------

- (CGFloat)minimumWidthForTier:(RANRectAdTier)tier mediaFloor:(CGFloat)mediaFloor {
    return mediaFloor + [self paddingForTier:tier] * 2;
}

- (CGFloat)mediaFloorForIconMedia:(BOOL)iconMedia
                         template:(RANRectAdTemplate)layoutTemplate {
    if (!iconMedia) return [self mediaPolicyFloor];
    return layoutTemplate == RANRectAdTemplateMediaBackground
            ? 0
            : kRANIconMediaFloor;
}

// Video's floor for a video creative, the image floor otherwise.
- (CGFloat)mediaPolicyFloor {
    return [self hasVideoContent]
            ? kRANMinVideoMediaSize
            : kRANMinImageMediaSize;
}

- (CGFloat)mediaSizeForTier:(RANRectAdTier)tier {
    if ([self hasVideoContent]) {
        if (tier == RANRectAdTierCompact) return kRANMinVideoMediaSize;
        if (tier == RANRectAdTierRegular) return 144;
        return 180;
    }
    return kRANMinImageMediaSize;
}

// The slot is already bounded by the card it sits in, so a tier's own edge
// inset bought nothing. The one inset the cell keeps is the corner
// clearance, the same on every tier: what the outer column spends, and so
// what the engine has to budget for on both sides.
- (CGFloat)paddingForTier:(RANRectAdTier)tier {
    return _cornerInset;
}

- (CGFloat)gapForTier:(RANRectAdTier)tier {
    CGFloat tierGap;
    if (tier == RANRectAdTierCompact) {
        tierGap = 1;
    } else if (tier == RANRectAdTierRegular) {
        tierGap = 3;
    } else {
        tierGap = 5;
    }
    return MIN(tierGap, [self ran_cellSpacingCap]);
}

// The scrim block's own inset from the cell's edges - a hair on a small
// cell, a few points on a large one, never a tier's whim.
- (CGFloat)ran_cellEdgePadding {
    return MAX(1, MIN(4, round(_slotShortSide * kRANCellEdgePaddingRatio)));
}

// What this cell can afford to spend between its rows, whatever rung the
// scorer climbed to.
- (CGFloat)ran_cellSpacingCap {
    return MAX(1, MIN(5, round(_slotShortSide * kRANCellSpacingRatio)));
}

- (RANRectAdTier)preferredTierForWidth:(CGFloat)width height:(CGFloat)height {
    CGFloat shortSide = MIN(width, height);
    if (shortSide >= 280) return RANRectAdTierRoomy;
    if (shortSide >= 150) return RANRectAdTierRegular;
    return RANRectAdTierCompact;
}

- (CGFloat)minimumMediaLeftTextSlotWidthForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) {
        CGFloat rail = plan.tier == RANRectAdTierRoomy
                ? kRANVideoRailMinWidthRoomy
                : plan.tier == RANRectAdTierRegular
                        ? kRANVideoRailMinWidthRegular
                        : kRANVideoRailMinWidthCompact;
        return rail + [self ran_videoColumnCornerOffset];
    }
    if (plan.tier == RANRectAdTierRoomy) return kRANMediaLeftTextWidthRoomy;
    if (plan.tier == RANRectAdTierRegular) return kRANMediaLeftTextWidthRegular;
    return kRANMediaLeftTextWidthCompact;
}

- (CGFloat)callToActionHeightForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.layoutTemplate == RANRectAdTemplateMediaLeft
            && plan.renderVideo) {
        if (plan.tier == RANRectAdTierCompact) return kRANVideoRailCtaHeightCompact;
        if (plan.tier == RANRectAdTierRegular) return kRANVideoRailCtaHeightRegular;
        return kRANVideoRailCtaHeightRoomy;
    }
    // Sized from the slot rather than from any one plan, so the button comes
    // out the same whichever layout wins.
    CGFloat desired = _slotShortSide * kRANCtaShortSideRatio;
    return MAX(kRANCtaMinHeight, MIN(kRANCtaMaxHeight, desired));
}

- (CGFloat)ran_iconSizeForTier:(RANRectAdTier)tier {
    if (tier == RANRectAdTierCompact) return 24;
    if (tier == RANRectAdTierRegular) return 36;
    return 48;
}

- (CGFloat)ran_videoRailIconSizeForTier:(RANRectAdTier)tier {
    if (tier == RANRectAdTierCompact) return kRANVideoRailIconCompact;
    if (tier == RANRectAdTierRegular) return kRANVideoRailIconRegular;
    return kRANVideoRailIconRoomy;
}

- (CGFloat)ran_ctaVerticalPaddingForTier:(RANRectAdTier)tier {
    if (tier == RANRectAdTierCompact) return 1;
    if (tier == RANRectAdTierRegular) return 2;
    return 4;
}

- (CGFloat)ran_ctaHorizontalPaddingForTier:(RANRectAdTier)tier {
    CGFloat tierPadding;
    if (tier == RANRectAdTierCompact) {
        tierPadding = 3;
    } else if (tier == RANRectAdTierRegular) {
        tierPadding = 8;
    } else {
        tierPadding = 10;
    }
    return MIN(tierPadding, round(_slotShortSide * kRANCellCtaPaddingRatio));
}

// Every text size passes through the plan's scale, so a candidate that has
// to shrink keeps its proportions.
- (CGFloat)ran_scaled:(CGFloat)size plan:(RANRectAdLayoutPlan *)plan {
    return size * MAX(0.1, plan.textScale);
}

- (CGFloat)headlineSizeForPlan:(RANRectAdLayoutPlan *)plan {
    CGFloat base = plan.tier == RANRectAdTierCompact
            ? 14
            : (plan.tier == RANRectAdTierRegular ? 16 : 17);
    return MAX(kRANHeadlineMinSize, [self ran_scaled:base plan:plan])
            * plan.headlineNudge;
}

- (CGFloat)ran_bodySizeForPlan:(RANRectAdLayoutPlan *)plan {
    CGFloat base = plan.tier == RANRectAdTierCompact
            ? 12
            : (plan.tier == RANRectAdTierRegular ? 13 : 14);
    return MAX(kRANSecondaryMinSize, [self ran_scaled:base plan:plan])
            * plan.bodyNudge;
}

- (CGFloat)ran_optionalSizeForPlan:(RANRectAdLayoutPlan *)plan {
    CGFloat base = plan.tier == RANRectAdTierCompact ? 11 : 12;
    return MAX(kRANSecondaryMinSize, [self ran_scaled:base plan:plan]);
}

- (CGFloat)ran_advertiserSizeForPlan:(RANRectAdLayoutPlan *)plan {
    return [self ran_optionalSizeForPlan:plan] * plan.advertiserNudge;
}

- (NSInteger)ran_headlineMaxLinesForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) return 1;
    if (RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) {
        return plan.tier == RANRectAdTierRoomy ? 3 : 2;
    }
    if (plan.layoutTemplate == RANRectAdTemplateMediaTop) {
        return plan.tier == RANRectAdTierCompact ? 2 : 3;
    }
    return 2;
}

- (BOOL)ran_shouldPrioritizeMediaSizeForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) return YES;
    if (!RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) return NO;
    // Beside the picture the column has the cell's whole height whatever the
    // picture's size: its lines are bounded by the fit ladder, which scrolls
    // a text only when the wrapped one does not fit.
    return plan.tier == RANRectAdTierCompact;
}

// Beside the media and under it the body takes the lines it needs: the space
// bounds it through the fit ladder, and the media grows only into what the
// whole text leaves.
- (NSInteger)ran_bodyMaxLinesForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) return 0;
    if (RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) {
        if ([self ran_shouldPrioritizeMediaSizeForPlan:plan]) return 1;
        return kRANWholeBodyMaxLines;
    }
    if (plan.layoutTemplate == RANRectAdTemplateMediaTop) {
        return kRANWholeBodyMaxLines;
    }
    return plan.tier == RANRectAdTierCompact ? 1 : 2;
}

- (NSInteger)ran_advertiserMaxLinesForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) return 0;
    if (RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) {
        if ([self ran_shouldPrioritizeMediaSizeForPlan:plan]) return 1;
        return plan.tier == RANRectAdTierRoomy ? 2 : 1;
    }
    return plan.tier == RANRectAdTierRoomy ? 2 : 1;
}

// ---------------------------------------------------------------------------
// Probe and final builds
// ---------------------------------------------------------------------------

- (RANRectAdProbeLayout *)createProbeForPlan:(RANRectAdLayoutPlan *)plan {
    RANRectAdProbeLayout *probe = [[RANRectAdProbeLayout alloc] init];
    probe.layoutTemplate = plan.layoutTemplate;
    probe.tier = plan.tier;
    probe.showMedia = plan.showMedia;
    probe.renderVideo = plan.renderVideo;
    probe.iconMedia = plan.iconMedia;
    probe.views = [[RANRectAdAssetViews alloc] init];
    UIView *content = [self ran_buildContentForPlan:plan
                                             probe:YES
                                             views:probe.views
                                         mainImage:nil];
    RANFrameLayoutView *root = [[RANFrameLayoutView alloc] init];
    content.ran_layoutWidth = RANLayoutMatchParent;
    content.ran_layoutHeight = RANLayoutMatchParent;
    [root addSubview:content];
    probe.root = root;
    return probe;
}

- (void)configureProbeLayout:(RANRectAdProbeLayout *)probe
                     forPlan:(RANRectAdLayoutPlan *)plan {
    [self ran_configureInsetContent:probe.views plan:plan];
    [self ran_configureBadgeOverlays:probe.views plan:plan];
    [self ran_applyMarkDodges:probe.views plan:plan];
    [self ran_applyPlanTextConfiguration:probe.views plan:plan];

    if (probe.views.mediaSlot != nil) {
        probe.views.mediaSlot.ran_layoutWidth = plan.mediaWidth;
        probe.views.mediaSlot.ran_layoutHeight = plan.mediaHeight;
    }
    if (probe.views.videoRail != nil) {
        probe.views.videoRail.ran_layoutHeight = plan.mediaHeight;
    }
}

// A cached probe tree was built for some earlier rung of the ladder; this
// walks it back onto the plan being tried. Sizes and modes are the only
// things the ladder varies - everything structural is in the cache key.
- (void)ran_applyPlanTextConfiguration:(RANRectAdAssetViews *)views
                                 plan:(RANRectAdLayoutPlan *)plan {
    if (views.headline != nil) {
        views.headline.font = [UIFont boldSystemFontOfSize:
                [self headlineSizeForPlan:plan]];
        if (!plan.renderVideo) {
            [self ran_applyTextMode:plan.marqueeHeadline
                             label:views.headline
                          maxLines:[self ran_headlineMaxLinesForPlan:plan]];
        }
    }
    if (views.body != nil) {
        views.body.font = [UIFont systemFontOfSize:
                [self ran_bodySizeForPlan:plan]];
        [self ran_applyTextMode:plan.marqueeSecondary
                         label:views.body
                      maxLines:[self ran_bodyMaxLinesForPlan:plan]];
    }
    if (views.advertiser != nil) {
        views.advertiser.font = [UIFont systemFontOfSize:
                [self ran_advertiserSizeForPlan:plan]];
        [self ran_applyTextMode:plan.marqueeSecondary
                         label:views.advertiser
                      maxLines:[self ran_advertiserMaxLinesForPlan:plan]];
    }
    if (views.rating != nil) {
        views.rating.font = [UIFont systemFontOfSize:
                [self ran_optionalSizeForPlan:plan]];
    }
}

- (RANRectAdNativeAdViewResult *)buildNativeAdViewForPlan:(RANRectAdLayoutPlan *)plan
                                               mainImage:(UIImage *)mainImage {
    GADNativeAdView *nativeAdView = [[RANNativeAdView alloc] init];
    RANRectAdAssetViews *views = [[RANRectAdAssetViews alloc] init];
    UIView *content = [self ran_buildContentForPlan:plan
                                             probe:NO
                                             views:views
                                         mainImage:mainImage];
    content.ran_layoutWidth = RANLayoutMatchParent;
    content.ran_layoutHeight = RANLayoutMatchParent;
    if (plan.showMedia && views.media != nil
            && [content isKindOfClass:RANRectAdRootView.class]) {
        RANRectAdRootView *root = (RANRectAdRootView *)content;
        root.mediaBackdrop = plan.renderVideo
                ? [[RANCreativeBackdrop alloc] initForVideo]
                : [[RANCreativeBackdrop alloc]
                          initWithPicture:[self ran_backdropPictureForPlan:plan]];
        root.backdropMedia = views.media;
        root.backdropFoot = views.backdropFoot;
        root.backdropTemplate = plan.layoutTemplate;
        [root.layer insertSublayer:root.mediaBackdrop atIndex:0];
    }
    [nativeAdView addSubview:content];

    if (views.headline != nil) nativeAdView.headlineView = views.headline;
    if (views.body != nil) nativeAdView.bodyView = views.body;
    if (views.icon != nil) nativeAdView.iconView = views.icon;
    if (views.callToAction != nil) {
        nativeAdView.callToActionView = views.callToAction;
    }
    if (views.advertiser != nil) {
        nativeAdView.advertiserView = views.advertiser;
    }
    if (views.rating != nil) nativeAdView.starRatingView = views.rating;
    if (plan.showMedia && !plan.iconMedia && views.media != nil) {
        // The primary asset must always register through GADMediaView -
        // registering an image view is what made AdMob reject every request
        // for the Android unit with error code 3.
        if (![views.media isKindOfClass:GADMediaView.class]) {
            [NSException raise:@"RANRectAdBindException"
                        format:@"Selected media layout created an "
                                "incompatible view"];
        }
        nativeAdView.mediaView = (GADMediaView *)views.media;
    }

    if ([views.adChoicesReserve isKindOfClass:GADAdChoicesView.class]) {
        nativeAdView.adChoicesView = (GADAdChoicesView *)views.adChoicesReserve;
    }
    nativeAdView.nativeAd = _nativeAd;
    RANRectAdNativeAdViewResult *result =
            [[RANRectAdNativeAdViewResult alloc] init];
    result.nativeAdView = nativeAdView;
    result.assetViews = views;
    return result;
}

// ---------------------------------------------------------------------------
// Content assembly
// ---------------------------------------------------------------------------

- (UIView *)ran_buildContentForPlan:(RANRectAdLayoutPlan *)plan
                             probe:(BOOL)probe
                             views:(RANRectAdAssetViews *)views
                         mainImage:(UIImage *)mainImage {
    CGFloat gap = [self gapForTier:plan.tier];
    RANFrameLayoutView *root = [[RANRectAdRootView alloc] init];

    RANLinearLayoutView *outer = [[RANLinearLayoutView alloc] init];
    views.outer = outer;
    outer.ran_vertical = YES;
    outer.ran_gravity = RANGravityTop | RANGravityCenterHorizontal;
    // The corner clearance, spent here once for everything the column
    // holds - media band, side rail, texts, button. The scrim template
    // spends none here: the creative's blurred copy runs under the curve, the
    // picture over it and the block in front each keep the clearance on
    // their own.
    BOOL mediaIsBackground =
            plan.layoutTemplate == RANRectAdTemplateMediaBackground;
    _onVeil = mediaIsBackground;
    CGFloat outerInset = mediaIsBackground ? 0 : _cornerInset;
    outer.ran_padding = UIEdgeInsetsMake(
            outerInset, outerInset, outerInset, outerInset);

    if (mediaIsBackground) {
        UIView *backgroundMedia = [self ran_createMediaViewForPlan:plan
                                                            views:views
                                                            probe:probe
                                                        mainImage:mainImage];
        // Its ground is the creative's blurred copy, which the root paints
        // over the whole cell (RANRectAdRootView): beside the MediaView,
        // never inside it - the SDK owns the MediaView's subviews and they
        // do not survive binding.
        // The picture itself stands clear of the curve, so its corners
        // touch it and not a pixel of the creative is cut: the native policy
        // lets a picture lose only width.
        backgroundMedia.ran_layoutWidth = RANLayoutMatchParent;
        backgroundMedia.ran_layoutHeight = RANLayoutMatchParent;
        backgroundMedia.ran_layoutMargins = UIEdgeInsetsMake(
                _cornerInset, _cornerInset, _cornerInset, _cornerInset);
        [root addSubview:backgroundMedia];

        // One veil over the whole cell, not a band that stops short of the
        // top edge: the media reads as the panel's background through it and
        // no uncovered strip is left above the text.
        UIView *veil = [[UIView alloc] init];
        veil.backgroundColor = RANRectAdARGB(0xB3000000);
        veil.userInteractionEnabled = NO;
        veil.ran_layoutWidth = RANLayoutMatchParent;
        veil.ran_layoutHeight = RANLayoutMatchParent;
        [root addSubview:veil];

        RANLinearLayoutView *scrim = [[RANLinearLayoutView alloc] init];
        scrim.ran_vertical = YES;
        // Slim borders: the veil already separates the text from the
        // picture, so the block spends only the tier's own gap on every
        // side - a tiny cell cannot afford more.
        // A hair of breathing room, sized by the cell instead of by the
        // tier: enough that the text is not printed onto the picture's edge,
        // never enough to read as a border. It counts from that edge, which
        // stands the corner clearance in from the cell's.
        CGFloat scrimPad = _cornerInset + [self ran_cellEdgePadding];
        scrim.ran_padding = UIEdgeInsetsMake(
                scrimPad, scrimPad, scrimPad, scrimPad);

        views.headline = [self ran_createTextWithValue:_nativeAd.headline
                                                 size:[self headlineSizeForPlan:plan]
                                                 bold:YES];
        [self ran_applyTextMode:plan.marqueeHeadline
                         label:views.headline
                      maxLines:[self ran_headlineMaxLinesForPlan:plan]];
        // The icon only shares the headline's line while the line keeps a
        // usable width for text - a marquee squeezed into a sliver reads
        // worse than no icon row at all. Below that floor the icon stands
        // alone and every text follows at full width.
        CGFloat scrimContentWidth =
                MAX(0, plan.width - 2 * scrimPad);
        BOOL iconStandsAlone = plan.showIcon
                && [self hasRenderableIcon]
                && scrimContentWidth
                            - [self ran_iconSizeForTier:plan.tier]
                            - gap
                        < kRANRectAdMinIconRowTextWidth;
        RANLinearLayoutView *headlineRow = nil;
        if (iconStandsAlone) {
            [self ran_addIconTo:scrim views:views tier:plan.tier gap:0];
            if (views.icon != nil) {
                views.icon.ran_layoutGravity = RANGravityCenterHorizontal;
                views.icon.ran_layoutMargins =
                        UIEdgeInsetsMake(0, 0, gap, 0);
            }
            views.headline.ran_layoutWidth = RANLayoutMatchParent;
            [scrim addSubview:views.headline];
        } else {
            headlineRow = [[RANLinearLayoutView alloc] init];
            headlineRow.ran_vertical = NO;
            headlineRow.ran_gravity = RANGravityCenterVertical;
            if (plan.showIcon) {
                [self ran_addIconTo:headlineRow
                             views:views
                              tier:plan.tier
                               gap:gap];
            }
            RANFrameLayoutView *headlineSlot =
                    [[RANFrameLayoutView alloc] init];
            [headlineSlot addSubview:views.headline];
            headlineSlot.ran_layoutWidth = 0;
            headlineSlot.ran_layoutWeight = 1;
            [headlineRow addSubview:headlineSlot];
            headlineRow.ran_layoutWidth = RANLayoutMatchParent;
            [scrim addSubview:headlineRow];
        }
        [self ran_addBodyAndOptionalTo:scrim views:views plan:plan];
        [self ran_addCallToActionTo:scrim
                             views:views
                              plan:plan
                               gap:gap
                         fullWidth:YES];
        if (iconStandsAlone) RANRectAdCentreBlock(views);
        if (headlineRow != nil) {
            [self ran_setBadgeBesideIconInRow:headlineRow
                                       scrim:scrim
                                       views:views
                                        plan:plan
                                    scrimPad:scrimPad];
        }

        // Not the inset content: the inset pass would reset the scrim's own
        // padding to the slot edge.
        views.scrim = scrim;
        outer.ran_gravity = RANGravityBottom | RANGravityCenterHorizontal;
        scrim.ran_layoutWidth = RANLayoutMatchParent;
        [outer addSubview:scrim];
        return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
    }

    UIView *mediaView = [self ran_createMediaViewForPlan:plan
                                                  views:views
                                                  probe:probe
                                              mainImage:mainImage];
    if (plan.layoutTemplate == RANRectAdTemplateMediaLeft) {
        if (plan.renderVideo) {
            [self ran_buildVideoMediaLeftContent:outer
                                      mediaView:mediaView
                                          views:views
                                           plan:plan];
            return [self ran_finishContentRoot:root
                                        outer:outer
                                        views:views
                                         plan:plan];
        }

        RANLinearLayoutView *row = [[RANLinearLayoutView alloc] init];
        row.ran_vertical = NO;
        row.ran_gravity = RANGravityCenterVertical;
        UIView *mediaFrame = [self ran_frameBadgesOnMedia:mediaView views:views];
        mediaFrame.ran_layoutWidth = plan.mediaWidth;
        mediaFrame.ran_layoutHeight = plan.mediaHeight;
        mediaFrame.ran_layoutMargins = UIEdgeInsetsMake(0, 0, 0, gap);
        [row addSubview:mediaFrame];

        BOOL callToActionBelow = plan.callToActionBelow;
        RANLinearLayoutView *content =
                [self ran_buildIdentityAndText:views
                                         plan:plan
                          includeCallToAction:!callToActionBelow];
        views.insetContent = content;
        views.insetContentAvoidsBadges = NO;
        content.ran_layoutWidth = 0;
        content.ran_layoutHeight = RANLayoutWrapContent;
        content.ran_layoutWeight = 1;
        [row addSubview:content];
        row.ran_layoutWidth = RANLayoutMatchParent;
        [outer addSubview:row];
        if (callToActionBelow) {
            [self ran_addCallToActionTo:outer
                                 views:views
                                  plan:plan
                                   gap:gap
                             fullWidth:YES];
            views.backdropFoot = row;
        }
        return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
    }

    if (plan.layoutTemplate == RANRectAdTemplateMediaRight) {
        RANLinearLayoutView *row = [[RANLinearLayoutView alloc] init];
        row.ran_vertical = NO;
        row.ran_gravity = RANGravityCenterVertical;

        BOOL callToActionBelow = plan.callToActionBelow;
        RANLinearLayoutView *content =
                [self ran_buildIdentityAndText:views
                                         plan:plan
                          includeCallToAction:!callToActionBelow];
        views.insetContent = content;
        views.insetContentAvoidsBadges = NO;
        content.ran_layoutWidth = 0;
        content.ran_layoutHeight = RANLayoutWrapContent;
        content.ran_layoutWeight = 1;
        [row addSubview:content];

        UIView *mediaFrame = [self ran_frameBadgesOnMedia:mediaView views:views];
        mediaFrame.ran_layoutWidth = plan.mediaWidth;
        mediaFrame.ran_layoutHeight = plan.mediaHeight;
        mediaFrame.ran_layoutMargins = UIEdgeInsetsMake(0, gap, 0, 0);
        [row addSubview:mediaFrame];
        row.ran_layoutWidth = RANLayoutMatchParent;
        [outer addSubview:row];
        if (callToActionBelow) {
            [self ran_addCallToActionTo:outer
                                 views:views
                                  plan:plan
                                   gap:gap
                             fullWidth:YES];
            views.backdropFoot = row;
        }
        return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
    }

    // The image media takes the plan's size as its floor and absorbs
    // whatever height the slot has left over, so free space enlarges the
    // picture instead of sitting as an empty band inside the text block.
    // The minimums keep the engine's natural measure - and so the
    // validator's math - exactly the plan's.
    mediaView.ran_minimumSize =
            CGSizeMake(plan.mediaWidth, plan.mediaHeight);
    mediaView.ran_layoutWidth = plan.mediaWidth;
    mediaView.ran_layoutHeight = 0;
    mediaView.ran_layoutWeight = 1;
    mediaView.ran_layoutGravity = RANGravityCenterHorizontal;
    mediaView.ran_layoutMargins = UIEdgeInsetsMake(0, 0, gap, 0);
    if ([mediaView isKindOfClass:RANIconMediaView.class]) {
        // The band runs out through the column's edge clearance on three
        // sides: the icon takes what of it its corners leave clear of the
        // curve (RANIconMediaView).
        UIEdgeInsets clearance = outer.ran_padding;
        mediaView.ran_layoutWidth = RANLayoutMatchParent;
        mediaView.ran_layoutMargins = UIEdgeInsetsMake(
                -clearance.top, -clearance.left, gap, -clearance.right);
    }
    [outer addSubview:mediaView];

    RANLinearLayoutView *content =
            [self ran_buildHeadlineAndActionStack:views plan:plan];
    views.insetContent = content;
    views.insetContentAvoidsBadges = NO;
    content.ran_layoutWidth = RANLayoutMatchParent;
    content.ran_layoutHeight = RANLayoutWrapContent;
    [outer addSubview:content];
    return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
}

- (UIView *)ran_finishContentRoot:(RANFrameLayoutView *)root
                           outer:(RANLinearLayoutView *)outer
                           views:(RANRectAdAssetViews *)views
                            plan:(RANRectAdLayoutPlan *)plan {
    // The icon standing in for the picture keeps its corners off the cell's
    // curve, whichever template holds it.
    if ([views.media isKindOfClass:RANIconMediaView.class]) {
        [(RANIconMediaView *)views.media ran_keepWithinCell:root
                                               cornerRadius:_roundCorner];
    }
    BOOL fillsAvailableHeight =
            plan.layoutTemplate == RANRectAdTemplateMediaTop
                    || plan.layoutTemplate
                            == RANRectAdTemplateMediaBackground;
    outer.ran_layoutWidth = RANLayoutMatchParent;
    outer.ran_layoutHeight = fillsAvailableHeight
            ? RANLayoutMatchParent
            : RANLayoutWrapContent;
    [root addSubview:outer];
    [self ran_addBadgeOverlaysTo:root views:views];
    [self ran_configureInsetContent:views plan:plan];
    [self ran_configureBadgeOverlays:views plan:plan];
    [self ran_applyMarkDodges:views plan:plan];
    return root;
}

// No text may lie under the AdChoices mark. A text the layout puts there
// gives up just the width it shares with the mark, through its right margin -
// width is cheaper than height in a small cell - and the tree is laid out
// again, since a narrower text may wrap and push another under the mark.
- (void)dodgeAdChoicesMarkInProbe:(RANRectAdProbeLayout *)probe
                             plan:(RANRectAdLayoutPlan *)plan
                            width:(CGFloat)width
                           height:(CGFloat)height {
    plan.headlineMarkDodge = 0;
    plan.bodyMarkDodge = 0;
    plan.advertiserMarkDodge = 0;
    plan.ratingMarkDodge = 0;
    plan.callToActionMarkDodge = 0;
    RANRectAdAssetViews *views = probe.views;
    [self ran_applyMarkDodges:views plan:plan];
    if (views.adChoicesReserve == nil) return;

    for (NSInteger pass = 0; pass < kRANAdChoicesDodgePasses; ++pass) {
        [probe.root ran_measureWithWidthSpec:
                        RANMeasureSpecMake(RANMeasureSpecExactly, width)
                                 heightSpec:
                        RANMeasureSpecMake(RANMeasureSpecExactly, height)];
        [probe.root ran_layoutWithFrame:CGRectMake(0, 0, width, height)];
        CGRect mark = [views.adChoicesReserve convertRect:
                                views.adChoicesReserve.bounds
                                                  toView:probe.root];
        if (CGRectIsEmpty(mark)) return;

        CGFloat headline = RANMarkOverlap(probe.root, views.headline, mark);
        CGFloat body = RANMarkOverlap(probe.root, views.body, mark);
        CGFloat advertiser =
                RANMarkOverlap(probe.root, views.advertiser, mark);
        CGFloat rating = RANMarkOverlap(probe.root, views.rating, mark);
        CGFloat callToAction =
                RANMarkOverlap(probe.root, views.callToAction, mark);
        if (headline + body + advertiser + rating + callToAction <= 0) return;

        plan.headlineMarkDodge += headline;
        plan.bodyMarkDodge += body;
        plan.advertiserMarkDodge += advertiser;
        plan.ratingMarkDodge += rating;
        plan.callToActionMarkDodge += callToAction;
        [self ran_applyMarkDodges:views plan:plan];
    }
}

static CGFloat RANMarkOverlap(UIView *root, UIView *_Nullable view, CGRect mark) {
    if (view == nil || view.hidden || view.superview == nil) return 0;

    CGRect bounds = [view convertRect:view.bounds toView:root];
    CGRect shared = CGRectIntersection(bounds, mark);
    if (CGRectIsNull(shared) || shared.size.width <= 0 || shared.size.height <= 0) {
        return 0;
    }
    return CGRectGetMaxX(bounds) - CGRectGetMinX(mark) + kRANAdChoicesDodgeGap;
}

- (void)ran_applyMarkDodges:(RANRectAdAssetViews *)views
                       plan:(RANRectAdLayoutPlan *)plan {
    [self ran_applyMarkDodge:plan.headlineMarkDodge to:views.headline views:views];
    [self ran_applyMarkDodge:plan.bodyMarkDodge to:views.body views:views];
    [self ran_applyMarkDodge:plan.advertiserMarkDodge to:views.advertiser views:views];
    [self ran_applyMarkDodge:plan.ratingMarkDodge to:views.rating views:views];
    [self ran_applyMarkDodge:plan.callToActionMarkDodge
                          to:views.callToAction
                       views:views];
}

- (void)ran_applyMarkDodge:(CGFloat)dodge
                        to:(UIView *_Nullable)view
                     views:(RANRectAdAssetViews *)views {
    if (view == nil) return;

    if (views.baseRightMargins == nil) {
        views.baseRightMargins = [NSMapTable weakToStrongObjectsMapTable];
    }
    NSNumber *base = [views.baseRightMargins objectForKey:view];
    if (base == nil) {
        base = @(view.ran_layoutMargins.right);
        [views.baseRightMargins setObject:base forKey:view];
    }
    UIEdgeInsets margins = view.ran_layoutMargins;
    margins.right = base.doubleValue + dodge;
    view.ran_layoutMargins = margins;
}

// The picture in a frame of its own size, which the badge and the AdChoices
// view join (ran_addBadgeOverlaysTo:) so they keep its corners wherever the
// row places it.
- (UIView *)ran_frameBadgesOnMedia:(UIView *)mediaView
                            views:(RANRectAdAssetViews *)views {
    // The icon's slot places the marks on the icon itself.
    if ([mediaView isKindOfClass:RANIconMediaView.class]) return mediaView;

    RANFrameLayoutView *frame = [[RANFrameLayoutView alloc] init];
    mediaView.ran_layoutWidth = RANLayoutMatchParent;
    mediaView.ran_layoutHeight = RANLayoutMatchParent;
    [frame addSubview:mediaView];
    views.badgeHost = frame;
    // The probe sizes the slot for each plan: the frame, the picture filling
    // it.
    views.mediaSlot = frame;
    return frame;
}

- (void)ran_addBadgeOverlaysTo:(RANFrameLayoutView *)root
                        views:(RANRectAdAssetViews *)views {
    RANFrameLayoutView *host = views.badgeHost ?: root;
    UILabel *attribution = [[UILabel alloc] init];
    attribution.text = @"Ad";
    attribution.textColor = RANRectAdARGB(kRANThemeAttributionText);
    attribution.font = [UIFont systemFontOfSize:10];
    attribution.textAlignment = NSTextAlignmentCenter;
    attribution.backgroundColor = RANRectAdARGB(kRANThemeAttribution);
    attribution.layer.masksToBounds = YES;
    attribution.userInteractionEnabled = NO;
    views.attribution = attribution;
    [host addSubview:attribution];

    // Where the layout wants the SDK's AdChoices mark, at the picture's
    // corner: GADNativeAdView's adChoicesView, set as the ad binds, which
    // RANNativeAdView moves the mark onto.
    RANAdChoicesReserve *adChoicesReserve = [[RANAdChoicesReserve alloc] init];
    // On the picture's frame the mark keeps its top corner, flush with it.
    adChoicesReserve.hugsCorner = views.badgeHost != nil;
    views.adChoicesReserve = adChoicesReserve;
    [host addSubview:adChoicesReserve];
}

- (CGFloat)ran_badgeHeightForPlan:(RANRectAdLayoutPlan *)plan {
    CGFloat desired = round(_slotShortSide * kRANBadgeShortSideRatio);
    CGFloat minimum = [self ran_ptFromPx:kRANMinAttributionSizePx];
    return MAX(minimum, MIN(kRANAttributionHeight, desired));
}

- (void)ran_configureInsetContent:(RANRectAdAssetViews *)views
                            plan:(RANRectAdLayoutPlan *)plan {
    UIView *insetContent = views.insetContent;
    if (insetContent == nil
            || ![insetContent isKindOfClass:RANLayoutContainerView.class]) {
        return;
    }
    RANLayoutContainerView *container = (RANLayoutContainerView *)insetContent;

    if (plan.layoutTemplate == RANRectAdTemplateMediaLeft
            && plan.renderVideo) {
        // The rail runs the cell's height, out through the column's
        // clearance, so the clearance comes back here, above and below. The
        // badges stand on the video's corners, not over the rail.
        container.ran_padding = UIEdgeInsetsMake(
                _cornerInset + kRANVideoRailEdgePadding
              , kRANVideoRailEdgePadding
              , _cornerInset + kRANVideoRailEdgePadding
              , kRANVideoRailEdgePadding);
        return;
    }

    // Only the badge strip is reserved - the badges have to stay visible.
    // Everything else meets the column's edge, the way the badges already
    // do; the corner clearance is the outer column's padding, spent once,
    // so nothing is added here.
    CGFloat topPadding = views.insetContentAvoidsBadges
            ? [self ran_badgeHeightForPlan:plan]
            : 0;
    container.ran_padding = UIEdgeInsetsMake(topPadding, 0, 0, 0);
    // The column beside the media is at least as tall as the media, so its
    // spacer can drop the button to the media's foot, and taller when its
    // texts need it: held to the media height, it would spill what does not
    // fit while the measured height said all was well.
    if (RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) {
        container.ran_minimumSize = CGSizeMake(0, plan.mediaHeight);
    }
}

// The scrim's first row: when the name beside the icon is shorter than the
// icon by the badge's height, the badge stands in that room, over the name,
// instead of in the cell's corner - the row keeps its height and the icon its
// place. The name steps down by a margin, not padding, so its view stays
// clear of the badge. The AdChoices side is the mark dodge's.
- (void)ran_setBadgeBesideIconInRow:(RANLinearLayoutView *)row
                              scrim:(RANLinearLayoutView *)scrim
                              views:(RANRectAdAssetViews *)views
                               plan:(RANRectAdLayoutPlan *)plan
                           scrimPad:(CGFloat)scrimPad {
    if (views.icon == nil || views.icon.superview != row) return;

    RANMeasureSpec width = RANMeasureSpecMake(RANMeasureSpecExactly, plan.width);
    RANMeasureSpec free = RANMeasureSpecMake(RANMeasureSpecUnspecified, 0);
    [scrim ran_measureWithWidthSpec:width heightSpec:free];
    UIEdgeInsets iconMargins = views.icon.ran_layoutMargins;
    CGFloat step = [self ran_badgeHeightForPlan:plan] + 2;
    if (views.headline.ran_measuredSize.height + step
            > iconMargins.top
                    + views.icon.ran_measuredSize.height
                    + iconMargins.bottom) {
        return;
    }

    UIEdgeInsets margins = views.headline.ran_layoutMargins;
    margins.top += step;
    views.headline.ran_layoutMargins = margins;
    [scrim ran_measureWithWidthSpec:width heightSpec:free];
    views.attributionBesideIcon = YES;
    views.attributionOrigin = CGPointMake(
            scrimPad
                    + iconMargins.left
                    + views.icon.ran_measuredSize.width
                    + iconMargins.right
          , plan.height
                    - scrim.ran_measuredSize.height
                    + scrimPad
                    + (row.ran_measuredSize.height
                            - views.headline.ran_measuredSize.height
                            - margins.top) / 2);
}

- (CGFloat)ran_attributionWidthForPlan:(RANRectAdLayoutPlan *)plan
                           badgeHeight:(CGFloat)badgeHeight {
    CGFloat minimumPt = [self ran_ptFromPx:kRANMinAttributionSizePx];
    CGFloat desiredWidth = round(badgeHeight * kRANAttributionAspectRatio);
    CGFloat maximumWidth = MAX(minimumPt, plan.width - badgeHeight);
    return MAX(
            minimumPt
          , MIN(desiredWidth, MIN(kRANAttributionWidth, maximumWidth)));
}

- (void)ran_configureBadgeOverlays:(RANRectAdAssetViews *)views
                             plan:(RANRectAdLayoutPlan *)plan {
    CGFloat badgeHeight = [self ran_badgeHeightForPlan:plan];
    // On the picture's frame the badges are flush: the outer column already
    // stands the picture clear of the curve.
    CGFloat edgeInset = views.badgeHost != nil ? 0 : [self ran_badgeEdgeInset];
    if (views.attribution != nil) {
        CGFloat attributionWidth =
                [self ran_attributionWidthForPlan:plan badgeHeight:badgeHeight];
        views.attribution.font = [UIFont systemFontOfSize:
                MAX(1, badgeHeight * kRANAttributionTextHeightRatio)];
        views.attribution.ran_layoutWidth = attributionWidth;
        views.attribution.ran_layoutHeight = badgeHeight;
        views.attribution.ran_layoutGravity = RANGravityTop | RANGravityLeft;
        // The badges sit on the root, outside the outer column, so they
        // carry the corner clearance themselves - on every template, the
        // scrim one included: only the picture runs under the curve.
        views.attribution.ran_layoutMargins = views.attributionBesideIcon
                ? UIEdgeInsetsMake(
                      views.attributionOrigin.y, views.attributionOrigin.x, 0, 0)
                : UIEdgeInsetsMake(edgeInset, edgeInset, 0, 0);
        RANShapeBadge(views.attribution);
    }
    if (views.adChoicesReserve != nil) {
        views.adChoicesReserve.ran_layoutWidth =
                MIN(kRANAdChoicesMarkSize, plan.width);
        views.adChoicesReserve.ran_layoutHeight =
                MIN(kRANAdChoicesMarkSize, plan.height);
        views.adChoicesReserve.ran_layoutGravity = RANGravityTop | RANGravityRight;
        views.adChoicesReserve.ran_layoutMargins =
                UIEdgeInsetsMake(edgeInset, 0, 0, edgeInset);
    }
}

// Where both corner marks sit: the attribution and the AdChoices view.
- (CGFloat)ran_badgeEdgeInset {
    return _cornerInset;
}

// ---------------------------------------------------------------------------
// Template pieces
// ---------------------------------------------------------------------------

- (RANLinearLayoutView *)ran_buildIdentityAndText:(RANRectAdAssetViews *)views
                                           plan:(RANRectAdLayoutPlan *)plan {
    return [self ran_buildIdentityAndText:views
                                    plan:plan
                    includeCallToAction:YES];
}

- (RANLinearLayoutView *)ran_buildIdentityAndText:(RANRectAdAssetViews *)views
                                           plan:(RANRectAdLayoutPlan *)plan
                            includeCallToAction:(BOOL)includeCallToAction {
    CGFloat gap = [self gapForTier:plan.tier];
    RANLinearLayoutView *content = [[RANLinearLayoutView alloc] init];
    content.ran_vertical = YES;
    content.ran_gravity = RANGravityTop;

    // The same floor the scrim template applies: the icon only shares the
    // headline's line while the line keeps a usable text width. In a narrow
    // column beside the media it stands alone instead, and the texts follow
    // below at the column's full width.
    CGFloat textColumnWidth = MAX(0, plan.width - plan.mediaWidth - gap);
    BOOL iconStandsAlone = plan.showIcon
            && [self hasRenderableIcon]
            && textColumnWidth
                        - [self ran_iconSizeForTier:plan.tier]
                        - gap
                    < kRANRectAdMinIconRowTextWidth;
    if (iconStandsAlone) {
        [self ran_addIconTo:content views:views tier:plan.tier gap:0];
        if (views.icon != nil) {
            views.icon.ran_layoutGravity = RANGravityCenterHorizontal;
            views.icon.ran_layoutMargins = UIEdgeInsetsMake(0, 0, gap, 0);
        }
    }

    RANLinearLayoutView *identity = [[RANLinearLayoutView alloc] init];
    identity.ran_vertical = NO;
    identity.ran_gravity = RANGravityCenterVertical;
    if (plan.showIcon && !iconStandsAlone) {
        [self ran_addIconTo:identity views:views tier:plan.tier gap:gap];
    }

    views.headline = [self ran_createTextWithValue:_nativeAd.headline
                                             size:[self headlineSizeForPlan:plan]
                                             bold:YES];
    [self ran_applyTextMode:plan.marqueeHeadline
                     label:views.headline
                  maxLines:[self ran_headlineMaxLinesForPlan:plan]];
    RANFrameLayoutView *headlineSlot = [[RANFrameLayoutView alloc] init];
    [headlineSlot addSubview:views.headline];
    headlineSlot.ran_layoutWidth = 0;
    headlineSlot.ran_layoutWeight = 1;
    [identity addSubview:headlineSlot];
    identity.ran_layoutWidth = RANLayoutMatchParent;
    [content addSubview:identity];

    [self ran_addBodyAndOptionalTo:content views:views plan:plan];

    UIView *spacer = [[UIView alloc] init];
    spacer.ran_layoutWidth = RANLayoutMatchParent;
    spacer.ran_layoutHeight = 0;
    spacer.ran_layoutWeight = 1;
    [content addSubview:spacer];

    if (includeCallToAction) {
        [self ran_addCallToActionTo:content
                             views:views
                              plan:plan
                               gap:gap
                         fullWidth:YES];
    }
    if (iconStandsAlone) RANRectAdCentreBlock(views);
    return content;
}

// Under the picture on top: the text centred in the band the picture leaves,
// the button at the foot with the icon beside it.
- (RANLinearLayoutView *)ran_buildHeadlineAndActionStack:(RANRectAdAssetViews *)views
                                                  plan:(RANRectAdLayoutPlan *)plan {
    CGFloat gap = [self gapForTier:plan.tier];
    RANLinearLayoutView *content = [[RANLinearLayoutView alloc] init];
    content.ran_vertical = YES;
    content.ran_gravity = RANGravityTop;

    // The text takes the whole band above the button and centres itself in
    // it rather than clinging to the top edge.
    RANLinearLayoutView *textParent = [[RANLinearLayoutView alloc] init];
    textParent.ran_vertical = YES;
    textParent.ran_gravity = RANGravityCenterVertical;
    views.headline = [self ran_createTextWithValue:_nativeAd.headline
                                             size:[self headlineSizeForPlan:plan]
                                             bold:YES];
    [self ran_applyTextMode:plan.marqueeHeadline
                     label:views.headline
                  maxLines:[self ran_headlineMaxLinesForPlan:plan]];
    views.headline.ran_layoutWidth = RANLayoutMatchParent;
    [textParent addSubview:views.headline];
    [self ran_addBodyAndOptionalTo:textParent views:views plan:plan];
    textParent.ran_layoutWidth = RANLayoutMatchParent;
    textParent.ran_layoutHeight = 0;
    textParent.ran_layoutWeight = 1;
    [content addSubview:textParent];

    RANLinearLayoutView *actionRow = [[RANLinearLayoutView alloc] init];
    actionRow.ran_vertical = NO;
    actionRow.ran_gravity = RANGravityCenterVertical;
    if (views.icon == nil && plan.showIcon) {
        // The icon rides the button's row, so it takes the button's height -
        // a tier-sized icon would stretch the whole row and spend height the
        // media above it needs more.
        [self ran_addSizedIconTo:actionRow
                          views:views
                           size:MIN(
                                [self ran_iconSizeForTier:plan.tier]
                              , [self callToActionHeightForPlan:plan])
                            gap:gap];
    }
    [self ran_addCallToActionTo:actionRow
                         views:views
                          plan:plan
                           gap:gap
                     fullWidth:NO];
    if (views.callToAction != nil) {
        views.callToAction.ran_layoutWidth = 0;
        views.callToAction.ran_layoutWeight = 1;
        UIEdgeInsets margins = views.callToAction.ran_layoutMargins;
        margins.left = 0;
        views.callToAction.ran_layoutMargins = margins;
    }
    // With an icon beside it, the icon already fixes this row's height; a
    // shorter button saves nothing back and only breaks the row's line.
    if (views.callToAction != nil
            && views.icon != nil
            && views.icon.superview == actionRow) {
        CGFloat rowHeight = MIN(
                [self ran_iconSizeForTier:plan.tier]
              , [self callToActionHeightForPlan:plan]);
        views.callToAction.ran_minimumSize = CGSizeMake(0, rowHeight);
        [(RANRectAdCallToActionButton *)views.callToAction
                ran_applyLabelSizeForHeight:rowHeight];
    }

    actionRow.ran_layoutWidth = RANLayoutMatchParent;
    actionRow.ran_layoutMargins = UIEdgeInsetsMake(gap, 0, 0, 0);
    [content addSubview:actionRow];
    return content;
}

- (void)ran_addBodyAndOptionalTo:(RANLinearLayoutView *)parent
                          views:(RANRectAdAssetViews *)views
                           plan:(RANRectAdLayoutPlan *)plan {
    NSString *bodyValue = _nativeAd.body;
    if (plan.showBody && bodyValue.length > 0) {
        views.body = [self ran_createTextWithValue:bodyValue
                                             size:[self ran_bodySizeForPlan:plan]
                                             bold:NO];
        [self ran_applyTextMode:plan.marqueeSecondary
                         label:views.body
                      maxLines:[self ran_bodyMaxLinesForPlan:plan]];
        views.body.textColor = [self ran_secondaryTextColor];
        [parent addSubview:views.body];
    }

    if (plan.showAdvertiser) {
        views.advertiser = [self ran_createTextWithValue:_nativeAd.advertiser
                                                   size:[self ran_advertiserSizeForPlan:plan]
                                                   bold:NO];
        views.advertiser.textColor = [self ran_secondaryTextColor];
        [self ran_applyTextMode:plan.marqueeSecondary
                         label:views.advertiser
                      maxLines:[self ran_advertiserMaxLinesForPlan:plan]];
        [parent addSubview:views.advertiser];
    }

    double starRating = [self resolveStarRating];
    if (plan.showRating && starRating > 0) {
        views.rating = [self ran_createTextWithValue:
                        [NSString stringWithFormat:@"%.1f", starRating]
                                               size:[self ran_optionalSizeForPlan:plan]
                                               bold:NO];
        views.rating.textColor = [self ran_secondaryTextColor];
        views.rating.starsOnDark = _onVeil || RANThemeIsDark();
        views.rating.stars = starRating;
        [parent addSubview:views.rating];
    }
}

// The theme's grey on the surface, white at .8 on the veil.
- (UIColor *)ran_secondaryTextColor {
    return _onVeil
            ? RANRectAdARGB(0xCCFFFFFF)
            : RANRectAdARGB(RANThemeGrey());
}

// A media-free layout leaves a hole where the picture would have been; the
// icon is the one image asset such a creative still carries and takes it.
- (void)ran_addIconTo:(RANLinearLayoutView *)parent
               views:(RANRectAdAssetViews *)views
                tier:(RANRectAdTier)tier
                 gap:(CGFloat)gap {
    [self ran_addSizedIconTo:parent
                      views:views
                       size:[self ran_iconSizeForTier:tier]
                        gap:gap];
}

- (void)ran_addSizedIconTo:(RANLinearLayoutView *)parent
                    views:(RANRectAdAssetViews *)views
                     size:(CGFloat)size
                      gap:(CGFloat)gap {
    if (![self hasRenderableIcon]) return;

    RANIconView *icon = [[RANIconView alloc] init];
    UIImage *iconImage = _nativeAd.icon.image;
    icon.image = iconImage;
    // CENTER_INSIDE on the Java side: shrink to fit, never enlarge. UIKit
    // has no single mode for that, so the choice is made from the asset -
    // an icon already inside the box is drawn at its own size rather than
    // blown up soft to fill it. The icon standing in for the picture keeps
    // ScaleAspectFit, matching FIT_CENTER over there.
    icon.contentMode =
            iconImage != nil
                    && iconImage.size.width <= size
                    && iconImage.size.height <= size
                    ? UIViewContentModeCenter
                    : UIViewContentModeScaleAspectFit;
    icon.ran_layoutWidth = size;
    icon.ran_layoutHeight = size;
    icon.ran_layoutMargins = UIEdgeInsetsMake(0, 0, 0, gap);
    [parent addSubview:icon];
    views.icon = icon;
}

- (void)ran_addCallToActionTo:(RANLinearLayoutView *)parent
                       views:(RANRectAdAssetViews *)views
                        plan:(RANRectAdLayoutPlan *)plan
                         gap:(CGFloat)gap
                   fullWidth:(BOOL)fullWidth {
    NSString *callToActionValue = _nativeAd.callToAction;
    if (callToActionValue.length == 0) return;

    RANRectAdCallToActionButton *callToAction =
            [RANRectAdCallToActionButton buttonWithType:UIButtonTypeCustom];
    [callToAction setTitle:callToActionValue forState:UIControlStateNormal];
    [callToAction setTitleColor:UIColor.whiteColor
                       forState:UIControlStateNormal];
    callToAction.titleLabel.font = [UIFont boldSystemFontOfSize:14];
    callToAction.titleLabel.numberOfLines = 0;
    callToAction.titleLabel.textAlignment = NSTextAlignmentCenter;
    callToAction.titleLabel.lineBreakMode = NSLineBreakByTruncatingTail;
    callToAction.backgroundColor = RANRectAdARGB(RANThemePrimary());
    callToAction.layer.masksToBounds = YES;
    // The native ad view under it takes the touch and reports the click, as
    // Google's native ad guide asks of the call to action.
    callToAction.userInteractionEnabled = NO;
    CGFloat callToActionHeight = [self callToActionHeightForPlan:plan];
    callToAction.ran_minimumSize = CGSizeMake(
            MIN(kRANCtaMinWidth, plan.width / 2)
          , callToActionHeight);
    [callToAction ran_applyLabelSizeForHeight:callToActionHeight];
    CGFloat verticalPadding = [self ran_ctaVerticalPaddingForTier:plan.tier];
    CGFloat horizontalPadding =
            [self ran_ctaHorizontalPaddingForTier:plan.tier];
    callToAction.contentEdgeInsets = UIEdgeInsetsMake(
            verticalPadding
          , horizontalPadding
          , verticalPadding
          , horizontalPadding);

    if (fullWidth) {
        callToAction.ran_layoutWidth = RANLayoutMatchParent;
        callToAction.ran_layoutMargins = UIEdgeInsetsMake(gap, 0, 0, 0);
    } else {
        callToAction.ran_layoutWidth = RANLayoutWrapContent;
        callToAction.ran_layoutMargins = UIEdgeInsetsMake(0, gap, 0, 0);
    }
    [parent addSubview:callToAction];
    views.callToAction = callToAction;
}

- (UIView *)ran_createMediaViewForPlan:(RANRectAdLayoutPlan *)plan
                                views:(RANRectAdAssetViews *)views
                                probe:(BOOL)probe
                            mainImage:(UIImage *)mainImage {
    if (plan.iconMedia) return [self ran_createIconMediaForPlan:plan views:views];

    // The primary asset is always a GADMediaView; drawing pixels through an
    // image view is fine, registering one is what stops the fill.
    RANRectAdMediaView *mediaView = [[RANRectAdMediaView alloc] init];
    // The picture is always shown whole, on a see-through ground: what the
    // fitted picture leaves shows the creative's blurred copy behind it
    // (RANRectAdRootView).
    mediaView.backgroundColor = UIColor.clearColor;
    mediaView.clipsToBounds = YES;
    mediaView.contentMode = UIViewContentModeScaleAspectFit;
    views.media = mediaView;
    views.mediaSlot = mediaView;
    if (probe) return mediaView;

    if (plan.renderVideo) {
        GADMediaContent *mediaContent = _nativeAd.mediaContent;
        if (mediaContent == nil || !mediaContent.hasVideoContent) {
            [NSException raise:@"RANRectAdBindException"
                        format:@"MediaContent is required for a selected "
                                "media layout"];
        }
        mediaView.mediaContent = mediaContent;
        return mediaView;
    }

    // Still fallback drawn inside the MediaView, so a video creative can
    // never auto-play in a slot below the video minimum.
    if (mainImage == nil) {
        [NSException raise:@"RANRectAdBindException"
                    format:@"Main image is required for an image fallback "
                            "layout"];
    }
    UIImageView *fallbackImageView =
            [[UIImageView alloc] initWithImage:mainImage];
    fallbackImageView.contentMode = UIViewContentModeScaleAspectFit;
    fallbackImageView.clipsToBounds = YES;
    [mediaView addSubview:fallbackImageView];
    mediaView.fallbackImageView = fallbackImageView;
    return mediaView;
}

// No media view: the slot is the icon's. On a plan without the icon's own
// cell this is the icon, and registered as it. The marks sit on the icon's
// corners, on every template.
- (UIView *)ran_createIconMediaForPlan:(RANRectAdLayoutPlan *)plan
                                views:(RANRectAdAssetViews *)views {
    RANIconMediaView *slot =
            [[RANIconMediaView alloc] initWithIcon:_nativeAd.icon.image];
    if (!plan.showIcon) views.icon = slot.icon;
    views.media = slot;
    views.mediaSlot = slot;
    views.badgeHost = slot;
    return slot;
}

// The video's column and the rail beside it: the icon and the headline at the
// rail's top, the button at its foot. The column runs the cell's whole
// height, so a cell of video's 120pt floor still hosts one, and stands a
// whole corner radius in from the left edge, where the rounding reaches no
// frame of the video; the creative's blurred copy behind it fills the curve
// (RANRectAdRootView). The rail keeps the clearance; the badge and the
// AdChoices mark stand on the video's top corners.
- (void)ran_buildVideoMediaLeftContent:(RANLinearLayoutView *)outer
                            mediaView:(UIView *)mediaView
                                views:(RANRectAdAssetViews *)views
                                 plan:(RANRectAdLayoutPlan *)plan {
    CGFloat gap = [self gapForTier:plan.tier];
    RANLinearLayoutView *row = [[RANLinearLayoutView alloc] init];
    row.ran_vertical = NO;
    row.ran_gravity = RANGravityCenterVertical;

    UIView *mediaFrame = [self ran_frameBadgesOnMedia:mediaView views:views];
    mediaFrame.ran_layoutWidth = plan.mediaWidth;
    mediaFrame.ran_layoutHeight = plan.mediaHeight;
    mediaFrame.ran_layoutMargins = UIEdgeInsetsMake(
            0, [self ran_videoColumnCornerOffset], 0, gap);
    [row addSubview:mediaFrame];

    RANLinearLayoutView *rail = [self ran_buildVideoSideRail:views plan:plan];
    views.videoRail = rail;
    views.insetContent = rail;
    views.insetContentAvoidsBadges = NO;
    rail.ran_layoutWidth = 0;
    rail.ran_layoutHeight = plan.mediaHeight;
    rail.ran_layoutWeight = 1;
    [row addSubview:rail];
    row.ran_layoutWidth = RANLayoutMatchParent;
    // Out through the column's clearance at the top and the foot.
    row.ran_layoutMargins = UIEdgeInsetsMake(-_cornerInset, 0, -_cornerInset, 0);
    [outer addSubview:row];
}

- (RANLinearLayoutView *)ran_buildVideoSideRail:(RANRectAdAssetViews *)views
                                         plan:(RANRectAdLayoutPlan *)plan {
    CGFloat gap = [self gapForTier:plan.tier];
    RANLinearLayoutView *rail = [[RANLinearLayoutView alloc] init];
    rail.ran_vertical = YES;
    rail.ran_gravity = RANGravityCenterHorizontal;

    RANLinearLayoutView *identityRow = [[RANLinearLayoutView alloc] init];
    identityRow.ran_vertical = NO;
    identityRow.ran_gravity = RANGravityLeft | RANGravityCenterVertical;
    [self ran_addSizedIconTo:identityRow
                      views:views
                       size:[self ran_videoRailIconSizeForTier:plan.tier]
                        gap:gap];

    views.headline = [self ran_createTextWithValue:_nativeAd.headline
                                             size:[self headlineSizeForPlan:plan]
                                             bold:YES];
    // One line by design, so it marquees rather than being cut; a marquee
    // only moves a value longer than its line.
    [self ran_applyTextMode:YES label:views.headline maxLines:1];
    views.headline.ran_padding = UIEdgeInsetsMake(
            kRANVideoHeadlineVerticalPadding
          , 0
          , kRANVideoHeadlineVerticalPadding
          , kRANVideoHeadlineHorizontalPadding);
    views.headline.ran_layoutWidth = 0;
    views.headline.ran_layoutWeight = 1;
    [identityRow addSubview:views.headline];
    identityRow.ran_layoutWidth = RANLayoutMatchParent;
    [rail addSubview:identityRow];

    UIView *spacer = [[UIView alloc] init];
    spacer.ran_layoutWidth = RANLayoutMatchParent;
    spacer.ran_layoutHeight = 0;
    spacer.ran_layoutWeight = 1;
    [rail addSubview:spacer];

    [self ran_addCallToActionTo:rail views:views plan:plan gap:gap fullWidth:YES];
    if (views.callToAction != nil) {
        views.callToAction.titleLabel.numberOfLines = 2;
    }
    return rail;
}

// Two modes, no middle ground - and per text: wrapped shows the value whole
// over its allowed lines or the candidate is rejected; marquee is one line
// that scrolls. A single-line grant marquees regardless.
// One allowed line is not a license to scroll: a single-line text that fits -
// or can be nudged to fit - is shown still and whole, and only the ladder's
// scrolling rungs may move it.
- (void)ran_applyTextMode:(BOOL)marquee
                   label:(RANAdTextLabel *)label
                maxLines:(NSInteger)maxLines {
    if (label == nil) return;
    label.maxLines = MAX(1, maxLines);
    label.marquee = marquee;
}

- (RANAdTextLabel *)ran_createTextWithValue:(NSString *)value
                                     size:(CGFloat)size
                                     bold:(BOOL)bold {
    RANAdTextLabel *text = [[RANAdTextLabel alloc] init];
    text.text = value ?: @"";
    text.textColor = _onVeil
            ? UIColor.whiteColor
            : RANRectAdARGB(RANThemeInk());
    text.font = bold
            ? [UIFont boldSystemFontOfSize:size]
            : [UIFont systemFontOfSize:size];
    // An asset the creative never sent is not a blank line to reserve: it
    // leaves no trace at all.
    NSString *trimmed = [text.text
            stringByTrimmingCharactersInSet:
                    NSCharacterSet.whitespaceAndNewlineCharacterSet];
    if (trimmed.length == 0) {
        text.ran_gone = YES;
        text.hidden = YES;
    }
    return text;
}

@end