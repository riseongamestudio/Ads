#import "RANRectAdViewFactory.h"
#import "RANAdTheme.h"
#import "RANBaseAd.h"
#import "RANCreativeBackdrop.h"

static NSString *const kRANTag = @"RectAd";

// Values carried over verbatim; dp reads as points, px floors convert
// through the screen scale where noted.
// Both pictures and video need a 120pt MediaView.
static const CGFloat kRANMinVideoMediaSize = 120;
static const CGFloat kRANMinImageMediaSize = 120;
// The least line width worth giving a headline next to an icon. Below it
// even a marquee reads as a sliver, so the icon leaves the line and the
// text takes the full width instead.
static const CGFloat kRANRectAdMinIconRowTextWidth = 72;
static const CGFloat kRANMinAttributionSizePx = 15;
// The AdChoices view's side, whatever the cell: the SDK draws its mark in
// the view, so the validator and the dodge both see the real mark.
static const CGFloat kRANAdChoicesMarkSize = 18;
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

- (void)ran_measureWithWidthSpec:(RANMeasureSpec)widthSpec
                     heightSpec:(RANMeasureSpec)heightSpec {
    [super ran_measureWithWidthSpec:widthSpec heightSpec:heightSpec];
    CGSize size = self.ran_measuredSize;
    size.width = MIN(kRANCTAMaxWidth, size.width);
    RANLinearLayoutView *row = [self.superview isKindOfClass:RANLinearLayoutView.class]
            ? (id)self.superview : nil;
    if (row && !row.ran_vertical && widthSpec.mode != RANMeasureSpecUnspecified) {
        CGFloat required = 0;
        for (UIView *sibling in row.subviews) {
            if (sibling != self) required += RANListingRequiredWidth(sibling,
                    RANListingMinWidth(widthSpec.size));
        }
        if (required > 0) {
            CGFloat available = row.ran_measuredSize.width;
            if (available <= 0) available = widthSpec.size;
            size.width = MIN(size.width, MAX(0, available - required
                    - self.ran_layoutMargins.left - self.ran_layoutMargins.right));
        }
    }
    size.height = self.ran_minimumSize.height;
    self.ran_measuredSize = size;
}

- (void)ran_layoutWithFrame:(CGRect)frame {
    CGFloat scale = MAX(1, UIScreen.mainScreen.scale);
    frame.origin.x = round(frame.origin.x * scale) / scale;
    frame.origin.y = round(frame.origin.y * scale) / scale;
    [super ran_layoutWithFrame:frame];
}

- (void)layoutSubviews {
    [super layoutSubviews];
    [self ran_applyLabelSizeForHeight:self.bounds.size.height];
    // A pill, whatever height the row stretched it to.
    CGSize size = self.bounds.size;
    CGFloat radius = MIN(size.width, size.height) / 2;
    self.layer.cornerRadius = 0;
    // The background uses a circular pill, including fractional-pixel frames.
    CAShapeLayer *mask = [self.layer.mask isKindOfClass:CAShapeLayer.class]
            ? (CAShapeLayer *)self.layer.mask : [CAShapeLayer layer];
    [CATransaction begin];
    [CATransaction setDisableActions:YES];
    mask.frame = self.bounds;
    mask.path = [UIBezierPath bezierPathWithRoundedRect:self.bounds
            cornerRadius:radius].CGPath;
    self.layer.mask = mask;
    [CATransaction commit];
}

- (void)ran_applyLabelSizeForHeight:(CGFloat)height {
    RANStyleCTA(self, height);
}

@end

// A GADMediaView whose still-image fallback child always fills it.
@interface RANRectAdMediaView : GADMediaView
@property (nonatomic, strong, nullable) UIImageView *fallbackImageView;
@property (nonatomic) UIViewContentMode stillContentMode;
@end

@implementation RANRectAdMediaView

- (void)ran_layoutWithFrame:(CGRect)frame {
    [super ran_layoutWithFrame:frame];
    RANPrepareMediaSurface(self);
}

- (void)layoutSubviews {
    [super layoutSubviews];
    if (self.fallbackImageView == nil) return;
    self.fallbackImageView.contentMode = self.stillContentMode;
    self.fallbackImageView.frame = self.bounds;
    [self bringSubviewToFront:self.fallbackImageView];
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
@property (nonatomic, weak, nullable) UIView *pictureAttribution;
@property (nonatomic, weak, nullable) UIView *pictureChoices;
@property (nonatomic) CGFloat pictureAspect;
@end

@implementation RANRectAdRootView

- (void)ran_layoutWithFrame:(CGRect)frame {
    [super ran_layoutWithFrame:frame];
    RANCreativeBackdrop *copy = self.mediaBackdrop;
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
    UIViewContentMode mode = [media isKindOfClass:RANRectAdMediaView.class]
            && ((RANRectAdMediaView *)media).fallbackImageView != nil
                    ? ((RANRectAdMediaView *)media).stillContentMode : media.contentMode;
    if (drawn == media && self.pictureAspect > 0
            && mode != UIViewContentModeScaleAspectFill) {
        CGFloat width = MIN(creative.size.width, creative.size.height * self.pictureAspect);
        CGFloat height = width / self.pictureAspect;
        creative = RANPixelAlignedMediaRect(CGRectMake(
                CGRectGetMidX(creative) - width / 2,
                CGRectGetMidY(creative) - height / 2, width, height), self);
    }
    // Weighted media can change after the plan; marks follow the final pixels.
    if (drawn == media) {
        for (UIView *mark in @[ self.pictureAttribution ?: (id)NSNull.null,
                self.pictureChoices ?: (id)NSNull.null ]) {
            if (mark == (id)NSNull.null || mark.superview == nil) continue;
            CGRect corner = [self convertRect:creative toView:mark.superview];
            CGSize markSize = mark.bounds.size;
            mark.frame = CGRectMake(mark == self.pictureChoices
                    ? CGRectGetMaxX(corner) - markSize.width : corner.origin.x,
                    corner.origin.y, markSize.width, markSize.height);
        }
    }
    if (copy == nil) return;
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
    CGFloat width = plan.width - 2 * _cornerInset;
    CGFloat padding = plan.renderVideo ? 2 * kRANVideoRailEdgePadding : 0;
    CGFloat required = RANSideListingMinWidth(width,
            plan.height - 2 * _cornerInset, plan.iconMedia) + padding;
    if (!plan.callToActionBelow || plan.renderVideo) {
        required = MAX(required, RANCTARequiredWidth(_nativeAd.callToAction,
                [self callToActionHeightForPlan:plan], width) + padding);
    }
    return required;
}

- (CGFloat)videoRailMinimumHeightForPlan:(RANRectAdLayoutPlan *)plan {
    CGFloat icon = plan.showIcon ? [self ran_videoRailIconSizeForTier:plan.tier] : 0;
    CGFloat button = [self callToActionHeightForPlan:plan];
    if (plan.layoutTemplate != RANRectAdTemplateMediaTop) {
        return MAX(icon, button) + 2 * kRANVideoRailEdgePadding;
    }
    // Measure the same tree and width that the final rail uses.
    RANRectAdAssetViews *views = [[RANRectAdAssetViews alloc] init];
    [self ran_buildVideoSideRail:views plan:plan];
    CGFloat budget = plan.height - 2 * _cornerInset
            - [self gapForTier:plan.tier] - kRANMinVideoMediaSize;
    NSMutableArray *texts = [NSMutableArray array];
    for (RANAdTextLabel *text in @[ views.headline ?: (id)NSNull.null,
            views.advertiser ?: (id)NSNull.null, views.body ?: (id)NSNull.null ])
        if ((id)text != NSNull.null) [texts addObject:text];
    RANAllocateTextLines(texts, budget, 32, ^CGFloat {
        [views.videoRail ran_measureWithWidthSpec:RANMeasureSpecMake(RANMeasureSpecExactly, plan.width - 2 * _cornerInset)
                heightSpec:RANMeasureSpecMake(RANMeasureSpecUnspecified, 0)];
        return views.videoRail.ran_measuredSize.height;
    });
    CGFloat required = views.videoRail.ran_measuredSize.height;
    return required;
}

- (CGFloat)callToActionHeightForPlan:(RANRectAdLayoutPlan *)plan {
    return _slotShortSide < 80 ? 32 : RANCTAHeightForContent(_slotShortSide);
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
    if (!plan.showMedia) return kRANWholeBodyMaxLines;
    if (plan.renderVideo) return NSIntegerMax;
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
    if (!plan.showMedia) return kRANWholeBodyMaxLines;
    if (plan.renderVideo) return kRANWholeBodyMaxLines;
    if (RANRectAdTemplateIsMediaSide(plan.layoutTemplate)) {
        return kRANWholeBodyMaxLines;
    }
    if (plan.layoutTemplate == RANRectAdTemplateMediaTop) {
        return plan.bodyLineLimit > 0 ? plan.bodyLineLimit : 2;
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

    if ([probe.views.scrim isKindOfClass:RANProtectionScrimView.class]) {
        ((RANProtectionScrimView *)probe.views.scrim).panelSize = CGSizeMake(plan.width, plan.height);
    }
    if (probe.views.mediaSlot != nil) {
        probe.views.mediaSlot.ran_layoutWidth = plan.mediaWidth;
        probe.views.mediaSlot.ran_layoutHeight = plan.mediaHeight;
    }
    if (probe.views.videoRail != nil) {
        probe.views.videoRail.ran_layoutHeight = plan.height - 2 * _cornerInset
                - (plan.layoutTemplate == RANRectAdTemplateMediaTop
                        ? plan.mediaHeight + [self gapForTier:plan.tier] : 0);
    }
    [self ran_allocateTextViews:probe.views plan:plan];
}

// A cached probe tree was built for some earlier rung of the ladder; this
// walks it back onto the plan being tried. Sizes and modes are the only
// things the ladder varies - everything structural is in the cache key.
- (void)ran_applyPlanTextConfiguration:(RANRectAdAssetViews *)views
                                 plan:(RANRectAdLayoutPlan *)plan {
    if (views.headline != nil) {
        views.headline.font = [UIFont boldSystemFontOfSize:
                [self headlineSizeForPlan:plan]];
        [self ran_applyTextMode:plan.marqueeHeadline
                         label:views.headline
                      maxLines:[self ran_headlineMaxLinesForPlan:plan]];
    }
    if (views.body != nil) {
        views.body.ellipsizes = plan.showMedia && !plan.renderVideo
                && plan.layoutTemplate == RANRectAdTemplateMediaTop;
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
        root.mediaBackdrop = [[RANCreativeBackdrop alloc]
                initWithPicture:[self ran_backdropPictureForPlan:plan]];
        root.backdropMedia = views.media;
        root.backdropFoot = views.backdropFoot;
        root.backdropTemplate = plan.layoutTemplate;
        [root.layer insertSublayer:root.mediaBackdrop atIndex:0];
    }
    [nativeAdView addSubview:content];

    if (views.headline != nil) nativeAdView.headlineView = RANAttachedAdAsset(nativeAdView, views.headline);
    if (views.body != nil) nativeAdView.bodyView = RANAttachedAdAsset(nativeAdView, views.body);
    if (views.icon != nil) nativeAdView.iconView = RANAttachedAdAsset(nativeAdView, views.icon);
    if (views.callToAction != nil) {
        nativeAdView.callToActionView = RANAttachedAdAsset(nativeAdView, views.callToAction);
    }
    if (views.advertiser != nil) {
        nativeAdView.advertiserView = RANAttachedAdAsset(nativeAdView, views.advertiser);
    }
    if (views.rating != nil) nativeAdView.starRatingView = RANAttachedAdAsset(nativeAdView, views.rating);
    if (plan.showMedia && !plan.iconMedia && views.media != nil) {
        // The primary asset must always register through GADMediaView -
        // registering an image view is what made AdMob reject every request
        // for the Android unit with error code 3.
        if (![views.media isKindOfClass:GADMediaView.class]) {
            [NSException raise:@"RANRectAdBindException"
                        format:@"Selected media layout created an "
                                "incompatible view"];
        }
        nativeAdView.mediaView = (GADMediaView *)RANAttachedAdAsset(nativeAdView, views.media);
    }

    if ([views.adChoicesReserve isKindOfClass:GADAdChoicesView.class]) {
        nativeAdView.adChoicesView = (GADAdChoicesView *)RANAttachedAdAsset(nativeAdView, views.adChoicesReserve);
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

    if (!plan.showMedia) {
        // Tall text-only cells use their full width before scrolling.
        if (plan.height >= 120) {
            RANLinearLayoutView *listing = [self ran_buildIdentityAndText:views plan:plan];
            listing.ran_layoutWidth = RANLayoutMatchParent;
            listing.ran_gravity = RANGravityCenterVertical | RANGravityCenterHorizontal;
            [outer addSubview:listing];
            outer.ran_gravity = RANGravityCenterVertical;
            UIEdgeInsets padding = outer.ran_padding;
            padding.top += kRANAttributionHeight;
            outer.ran_padding = padding;
            return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
        }
        RANLinearLayoutView *row = [[RANLinearLayoutView alloc] init];
        row.ran_vertical = NO;
        row.ran_gravity = RANGravityCenterVertical;
        row.ran_padding = UIEdgeInsetsMake(0, 0, 0, kRANAdChoicesMarkSize + 2);
        RANLinearLayoutView *text = [self ran_buildIdentityAndText:views plan:plan includeCallToAction:NO];
        text.ran_padding = UIEdgeInsetsZero;
        text.ran_layoutWidth = 0;
        text.ran_layoutWeight = 1;
        [row addSubview:text];
        [self ran_addCallToActionTo:row views:views plan:plan gap:8 fullWidth:NO];
        row.ran_layoutWidth = RANLayoutMatchParent;
        outer.ran_gravity = RANGravityCenterVertical;
        UIEdgeInsets padding = outer.ran_padding;
        padding.top += kRANAttributionHeight;
        outer.ran_padding = padding;
        [outer addSubview:row];
        [self ran_finishContentRoot:root outer:outer views:views plan:plan];
        // Picture-free marks stay on the cell's top corners.
        return root;
    }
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
        CGFloat aspect = [self ran_mediaAspectForPlan:plan];
        CGFloat naturalWidth = plan.mediaHeight * aspect;
        backgroundMedia.contentMode = naturalWidth > plan.mediaWidth
                ? UIViewContentModeScaleAspectFill : UIViewContentModeScaleAspectFit;
        ((RANRectAdMediaView *)backgroundMedia).stillContentMode = backgroundMedia.contentMode;
        backgroundMedia.ran_layoutWidth = MAX(kRANMinImageMediaSize, MIN(plan.mediaWidth, naturalWidth));
        backgroundMedia.ran_layoutHeight = RANLayoutMatchParent;
        backgroundMedia.ran_layoutGravity = RANGravityCenterHorizontal;
        views.mediaSlot = nil;
        backgroundMedia.ran_layoutMargins = UIEdgeInsetsMake(
                _cornerInset, _cornerInset, _cornerInset, _cornerInset);
        [root addSubview:backgroundMedia];

        RANProtectionScrimView *scrim = [[RANProtectionScrimView alloc] init];
        scrim.panelSize = CGSizeMake(plan.width, plan.height);
        scrim.minimumTextTop = 24;
        RANLinearLayoutView *assets = [[RANLinearLayoutView alloc] init];
        views.headline = [self ran_createTextWithValue:_nativeAd.headline
                size:[self headlineSizeForPlan:plan] bold:YES];
        if (plan.showIcon) [self ran_addIconTo:assets views:views tier:plan.tier gap:0];
        [self ran_addBodyAndOptionalTo:assets views:views plan:plan];
        [self ran_addCallToActionTo:assets views:views plan:plan gap:0 fullWidth:YES];
        scrim.icon = views.icon;
        scrim.headline = views.headline;
        scrim.body = views.body;
        scrim.advertiser = views.advertiser;
        scrim.rating = views.rating;
        scrim.callToAction = views.callToAction;
        for (UIView *asset in @[ views.headline ?: (id)NSNull.null,
                views.icon ?: (id)NSNull.null, views.body ?: (id)NSNull.null,
                views.advertiser ?: (id)NSNull.null, views.rating ?: (id)NSNull.null,
                views.callToAction ?: (id)NSNull.null ]) {
            if (asset != (id)NSNull.null) [scrim addSubview:asset];
        }
        views.scrim = scrim;
        scrim.ran_layoutWidth = RANLayoutMatchParent;
        scrim.ran_layoutHeight = RANLayoutMatchParent;
        [outer addSubview:scrim];
        return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
    }

    UIView *mediaView = [self ran_createMediaViewForPlan:plan
                                                  views:views
                                                  probe:probe
                                              mainImage:mainImage];
    if (plan.renderVideo) {
        [self ran_buildVideoMediaLeftContent:outer mediaView:mediaView views:views plan:plan];
        return [self ran_finishContentRoot:root outer:outer views:views plan:plan];
    }
    if (plan.layoutTemplate == RANRectAdTemplateMediaLeft) {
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

- (void)ran_allocateTextViews:(RANRectAdAssetViews *)views plan:(RANRectAdLayoutPlan *)plan {
    RANLinearLayoutView *outer = views.allocationRoot;
    if (views.scrim == nil) {
        CGFloat mediaHeight = views.mediaSlot.ran_layoutHeight;
        CGSize mediaMinimum = views.media.ran_minimumSize;
        BOOL buysLines = plan.showMedia && !plan.renderVideo
                && plan.layoutTemplate == RANRectAdTemplateMediaTop;
        if (buysLines) {
            CGFloat floor = [self mediaFloorForIconMedia:plan.iconMedia template:plan.layoutTemplate];
            views.mediaSlot.ran_layoutHeight = floor;
            views.media.ran_minimumSize = CGSizeMake(mediaMinimum.width, MIN(floor, mediaMinimum.height));
        }
        NSMutableArray *texts = [NSMutableArray array];
        for (id text in @[ views.headline ?: (id)NSNull.null,
                views.advertiser ?: (id)NSNull.null, views.rating ?: (id)NSNull.null,
                views.body ?: (id)NSNull.null ])
            if (text != NSNull.null) [texts addObject:text];
        RANLinearLayoutView *block = plan.renderVideo ? views.videoRail : outer;
        CGFloat width = plan.width;
        CGFloat height = plan.height;
        if (plan.renderVideo) {
            BOOL below = plan.layoutTemplate == RANRectAdTemplateMediaTop;
            width -= 2 * _cornerInset + (below ? 0 : plan.mediaWidth + [self gapForTier:plan.tier]);
            height -= 2 * _cornerInset + (below ? plan.mediaHeight + [self gapForTier:plan.tier] : 0);
        }
        RANAllocateTextLines(texts, height, plan.renderVideo ? 32 :
                (views.body && plan.showMedia && plan.layoutTemplate == RANRectAdTemplateMediaTop ? 2 : 32), ^CGFloat {
            [block ran_measureWithWidthSpec:RANMeasureSpecMake(RANMeasureSpecExactly, width)
                    heightSpec:RANMeasureSpecMake(RANMeasureSpecUnspecified, 0)];
            return block.ran_measuredSize.height;
        });
        if (buysLines) {
            views.mediaSlot.ran_layoutHeight = mediaHeight;
            views.media.ran_minimumSize = mediaMinimum;
        }
    }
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
    BOOL fillsAvailableHeight = YES;
    outer.ran_layoutWidth = RANLayoutMatchParent;
    outer.ran_layoutHeight = fillsAvailableHeight
            ? RANLayoutMatchParent
            : RANLayoutWrapContent;
    [root addSubview:outer];
    [self ran_addBadgeOverlaysTo:root views:views];
    [self ran_configureInsetContent:views plan:plan];
    [self ran_configureBadgeOverlays:views plan:plan];
    [self ran_applyMarkDodges:views plan:plan];
    views.allocationRoot = outer;
    [self ran_allocateTextViews:views plan:plan];
    RANRectAdRootView *pictureRoot = (RANRectAdRootView *)root;
    if (plan.showMedia) {
        pictureRoot.backdropMedia = views.media;
        pictureRoot.pictureAspect = [self ran_mediaAspectForPlan:plan];
        pictureRoot.pictureAttribution = views.attribution;
        pictureRoot.pictureChoices = views.adChoicesReserve;
        ((RANAdChoicesReserve *)views.adChoicesReserve).hugsCorner = YES;
    }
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
    attribution.font = [UIFont boldSystemFontOfSize:kRANAttributionTextSize];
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
    CGFloat floor = MAX(15, [self ran_ptFromPx:kRANMinAttributionSizePx]);
    return MAX(floor, MIN(kRANAttributionHeight, MIN(plan.width, plan.height)));
}

- (void)ran_configureInsetContent:(RANRectAdAssetViews *)views
                            plan:(RANRectAdLayoutPlan *)plan {
    UIView *insetContent = views.insetContent;
    if (insetContent == nil
            || ![insetContent isKindOfClass:RANLayoutContainerView.class]) {
        return;
    }
    RANLayoutContainerView *container = (RANLayoutContainerView *)insetContent;

    if (plan.renderVideo) {
        // Keep the rail padding independent of the video's corner marks.
        container.ran_padding = UIEdgeInsetsMake(
                kRANVideoRailEdgePadding
              , kRANVideoRailEdgePadding
              , kRANVideoRailEdgePadding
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
        container.ran_minimumSize = CGSizeMake(0, plan.height - 2 * _cornerInset);
        ((RANLinearLayoutView *)container).ran_gravity =
                RANGravityCenterVertical | RANGravityCenterHorizontal;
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
    CGFloat minimumPt = MAX(15, [self ran_ptFromPx:kRANMinAttributionSizePx]);
    CGFloat desiredWidth = kRANAttributionWidth * badgeHeight / kRANAttributionHeight;
    CGFloat maximumWidth = MAX(minimumPt, plan.width - badgeHeight);
    return MAX(
            minimumPt
          , MIN(desiredWidth, MIN(kRANAttributionWidth, maximumWidth)));
}

- (CGFloat)ran_mediaAspectForPlan:(RANRectAdLayoutPlan *)plan {
    if (plan.renderVideo) {
        CGFloat aspect = _nativeAd.mediaContent.aspectRatio;
        if (isfinite(aspect) && aspect > 0) return aspect;
        UIImage *poster = _nativeAd.mediaContent.mainImage ?: [self findMainImage];
        CGSize size = poster.size;
        aspect = size.height > 0 ? size.width / size.height : 0;
        return isfinite(aspect) && aspect >= 0.2 && aspect <= 5 ? aspect : 0;
    }
    CGSize size = [self findMainImage].size;
    return size.height > 0 ? size.width / size.height : 0;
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
        views.attribution.font = [UIFont boldSystemFontOfSize:
                kRANAttributionTextSize * MIN(1, MIN(
                        badgeHeight / kRANAttributionHeight,
                        attributionWidth / kRANAttributionWidth))];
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
        if (plan.showMedia && !plan.iconMedia && [self ran_mediaAspectForPlan:plan] > 0) {
            CGFloat aspect = [self ran_mediaAspectForPlan:plan];
            BOOL background = plan.layoutTemplate == RANRectAdTemplateMediaBackground;
            CGFloat width = MIN(plan.mediaWidth, plan.mediaHeight * aspect);
            CGFloat height = background ? plan.mediaHeight : width / aspect;
            views.attribution.ran_layoutMargins = UIEdgeInsetsMake(
                    (plan.mediaHeight - height) / 2 + (views.badgeHost ? 0 : _cornerInset),
                    (plan.mediaWidth - width) / 2 + (views.badgeHost ? 0 : _cornerInset), 0, 0);
        }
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
        if (plan.showMedia && !plan.iconMedia && [self ran_mediaAspectForPlan:plan] > 0) {
            CGFloat aspect = [self ran_mediaAspectForPlan:plan];
            BOOL background = plan.layoutTemplate == RANRectAdTemplateMediaBackground;
            CGFloat width = MIN(plan.mediaWidth, plan.mediaHeight * aspect);
            CGFloat height = background ? plan.mediaHeight : width / aspect;
            views.adChoicesReserve.ran_layoutMargins = UIEdgeInsetsMake(
                    (plan.mediaHeight - height) / 2 + (views.badgeHost ? 0 : _cornerInset),
                    0, 0, (plan.mediaWidth - width) / 2 + (views.badgeHost ? 0 : _cornerInset));
        }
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
    content.ran_gravity = RANGravityCenterVertical;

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
                    < RANListingMinWidth(plan.width - 2 * _cornerInset);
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
    // The picture already supplies identity; let the CTA use the full row.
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
    actionRow.ran_layoutMargins = UIEdgeInsetsMake(_slotShortSide >= 120 ? 12 : 8, 0, 0, 0);
    [content addSubview:actionRow];
    return content;
}

- (void)ran_addBodyAndOptionalTo:(RANLinearLayoutView *)parent
                          views:(RANRectAdAssetViews *)views
                           plan:(RANRectAdLayoutPlan *)plan {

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
    NSString *bodyValue = _nativeAd.body;
    if (plan.showBody && bodyValue.length > 0) {
        views.body = [self ran_createTextWithValue:bodyValue
                                             size:[self ran_bodySizeForPlan:plan]
                                             bold:NO];
        [self ran_applyTextMode:plan.marqueeSecondary
                         label:views.body
                      maxLines:[self ran_bodyMaxLinesForPlan:plan]];
        views.body.ellipsizes = plan.showMedia && !plan.renderVideo
                && plan.layoutTemplate == RANRectAdTemplateMediaTop;
        views.body.textColor = [self ran_secondaryTextColor];
        [parent addSubview:views.body];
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
    CGFloat verticalPadding = 0;
    CGFloat horizontalPadding = 24;
    callToAction.contentEdgeInsets = UIEdgeInsetsMake(
            verticalPadding
          , horizontalPadding
          , verticalPadding
          , horizontalPadding);

    if (fullWidth) {
        callToAction.ran_layoutWidth = RANLayoutMatchParent;
        callToAction.ran_layoutMargins = UIEdgeInsetsMake(MAX(gap, _slotShortSide >= 120 ? 12 : 8), 0, 0, 0);
    } else {
        callToAction.ran_layoutWidth = RANLayoutWrapContent;
        callToAction.ran_layoutMargins = UIEdgeInsetsMake(0, MAX(gap, _slotShortSide >= 120 ? 12 : 8), 0, 0);
    }
    callToAction.ran_layoutHeight = callToActionHeight;
    callToAction.ran_layoutGravity = RANGravityCenterHorizontal | RANGravityCenterVertical;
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
    mediaView.stillContentMode = UIViewContentModeScaleAspectFit;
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
        NSLog(@"RANVideo: infeed aspectRatio=%g slot=%gx%g rail=%@",
                mediaContent.aspectRatio, plan.mediaWidth, plan.mediaHeight,
                plan.layoutTemplate == RANRectAdTemplateMediaTop ? @"bottom" : @"side");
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

// Both rails use the same fitted video; only their free text space differs.
- (void)ran_buildVideoMediaLeftContent:(RANLinearLayoutView *)outer
                            mediaView:(UIView *)mediaView
                                views:(RANRectAdAssetViews *)views
                                 plan:(RANRectAdLayoutPlan *)plan {
    CGFloat gap = [self gapForTier:plan.tier];
    BOOL below = plan.layoutTemplate == RANRectAdTemplateMediaTop;
    RANLinearLayoutView *row = [[RANLinearLayoutView alloc] init];
    row.ran_vertical = below;
    row.ran_gravity = RANGravityCenterVertical | RANGravityCenterHorizontal;
    UIView *mediaFrame = [self ran_frameBadgesOnMedia:mediaView views:views];
    mediaFrame.ran_layoutWidth = plan.mediaWidth;
    mediaFrame.ran_layoutHeight = plan.mediaHeight;
    mediaFrame.ran_layoutMargins = below
            ? UIEdgeInsetsMake(0, 0, gap, 0) : UIEdgeInsetsMake(0, 0, 0, gap);
    [row addSubview:mediaFrame];
    RANLinearLayoutView *rail = [self ran_buildVideoSideRail:views plan:plan];
    views.videoRail = rail;
    views.insetContent = rail;
    rail.ran_layoutWidth = below ? RANLayoutMatchParent : 0;
    rail.ran_layoutHeight = plan.height - 2 * _cornerInset
            - (below ? plan.mediaHeight + gap : 0);
    rail.ran_layoutWeight = below ? 0 : 1;
    [row addSubview:rail];
    row.ran_layoutWidth = RANLayoutMatchParent;
    row.ran_layoutHeight = plan.height - 2 * _cornerInset;
    [outer addSubview:row];
}

- (RANLinearLayoutView *)ran_buildVideoSideRail:(RANRectAdAssetViews *)views
                                         plan:(RANRectAdLayoutPlan *)plan {
    CGFloat gap = [self gapForTier:plan.tier];
    BOOL below = plan.layoutTemplate == RANRectAdTemplateMediaTop;
    RANLinearLayoutView *rail = [[RANLinearLayoutView alloc] init];
    RANRectAdAssetViews *buttonViews = [[RANRectAdAssetViews alloc] init];
    RANLinearLayoutView *buttonHost = [[RANLinearLayoutView alloc] init];
    [self ran_addCallToActionTo:buttonHost views:buttonViews plan:plan gap:gap fullWidth:NO];
    UIButton *button = buttonViews.callToAction;
    CGFloat innerWidth = plan.width - 2 * _cornerInset - 2 * kRANVideoRailEdgePadding;
    CGFloat buttonWidth = RANCTARequiredWidth(_nativeAd.callToAction,
            [self callToActionHeightForPlan:plan], innerWidth);
    CGFloat icon = plan.showIcon ? [self ran_videoRailIconSizeForTier:plan.tier] : 0;
    CGFloat availableText = plan.width - 2 * _cornerInset - 2 * kRANVideoRailEdgePadding
            - (icon > 0 ? icon + gap : 0) - buttonWidth - button.ran_layoutMargins.left;
    BOOL narrowBottom = below && availableText < RANListingMinWidth(
            plan.width - 2 * _cornerInset);
    rail.ran_vertical = !below || narrowBottom;
    rail.ran_gravity = RANGravityCenterVertical;
    RANLinearLayoutView *identity = narrowBottom ? [[RANLinearLayoutView alloc] init] : rail;
    if (narrowBottom) {
        identity.ran_vertical = innerWidth - icon - gap
                < RANListingMinWidth(plan.width - 2 * _cornerInset);
        identity.ran_gravity = RANGravityCenterVertical;
        identity.ran_layoutWidth = RANLayoutMatchParent;
        [rail addSubview:identity];
    }
    if (plan.showIcon) {
        [self ran_addSizedIconTo:identity views:views
                size:[self ran_videoRailIconSizeForTier:plan.tier] gap:gap];
        views.icon.ran_layoutMargins = below
                ? UIEdgeInsetsMake(0, 0, 0, gap) : UIEdgeInsetsMake(0, 0, gap, 0);
    }
    RANLinearLayoutView *text = [[RANLinearLayoutView alloc] init];
    text.ran_vertical = YES;
    text.ran_gravity = RANGravityCenterVertical;
    views.headline = [self ran_createTextWithValue:_nativeAd.headline
            size:[self headlineSizeForPlan:plan] bold:YES];
    [self ran_applyTextMode:plan.marqueeHeadline label:views.headline
            maxLines:[self ran_headlineMaxLinesForPlan:plan]];
    views.headline.ran_layoutWidth = RANLayoutMatchParent;
    [text addSubview:views.headline];
    [self ran_addBodyAndOptionalTo:text views:views plan:plan];
    BOOL inlineText = below && !identity.ran_vertical;
    text.ran_layoutWidth = inlineText ? 0 : RANLayoutMatchParent;
    text.ran_layoutWeight = inlineText ? 1 : 0;
    [identity addSubview:text];
    [self ran_addCallToActionTo:rail views:views plan:plan gap:gap fullWidth:!below || narrowBottom];
    views.videoRail = rail;
    rail.ran_padding = UIEdgeInsetsMake(kRANVideoRailEdgePadding, kRANVideoRailEdgePadding,
            kRANVideoRailEdgePadding, kRANVideoRailEdgePadding);

    return rail;
}

// Natural rail height at its final width, including CTA margins and padding.
- (CGFloat)ran_measureVideoRail:(RANRectAdAssetViews *)views
                          plan:(RANRectAdLayoutPlan *)plan
                     bodyLines:(NSInteger)lines {
    views.body.ran_gone = lines < 1;
    views.body.hidden = lines < 1;
    views.body.maxLines = MAX(1, lines);
    views.body.marquee = NO;
    views.body.ellipsizes = YES;
    BOOL below = plan.layoutTemplate == RANRectAdTemplateMediaTop;
    CGFloat width = plan.width - 2 * _cornerInset
            - (below ? 0 : plan.mediaWidth + [self gapForTier:plan.tier]);
    [views.videoRail ran_measureWithWidthSpec:RANMeasureSpecMake(RANMeasureSpecExactly, width)
            heightSpec:RANMeasureSpecMake(RANMeasureSpecUnspecified, 0)];
    return ceil(views.videoRail.ran_measuredSize.height);
}

// Identity keeps its lines; body takes the whole lines left at the final width.
- (void)ran_fitVideoBody:(RANRectAdAssetViews *)views plan:(RANRectAdLayoutPlan *)plan {
    if (!plan.renderVideo || views.body == nil) return;
    BOOL below = plan.layoutTemplate == RANRectAdTemplateMediaTop;
    CGFloat height = plan.height - 2 * _cornerInset
            - (below ? plan.mediaHeight + [self gapForTier:plan.tier] : 0);
    NSInteger lines = kRANWholeBodyMaxLines;
    for (; lines >= 0; --lines) {
        if ([self ran_measureVideoRail:views plan:plan bodyLines:lines] <= height) break;
    }
    // A single line scrolls only after a second whole line cannot fit.
    views.body.marquee = lines == 1;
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