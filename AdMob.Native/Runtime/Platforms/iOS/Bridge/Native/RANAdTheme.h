// The colors every ad of the pack draws with, in the device's light or dark
// appearance: the Material 3 numbers the Ads pack's Editor placeholders and
// the Android side (AdTheme.java) use, so a format looks the same everywhere.

#ifndef RAN_AD_THEME_H
#define RAN_AD_THEME_H

#import <UIKit/UIKit.h>

// The Ad tag Google draws: a grey pill, white text.
// Solid, Google's grey 700: 6:1 against the white text over any picture.
static const uint32_t kRANThemeAttribution = 0xFF5F6368;
static const uint32_t kRANThemeAttributionText = 0xFFFFFFFF;

// One attribution geometry and type across cells, rows and full-screen faces.
static const CGFloat kRANAttributionWidth = 27;
static const CGFloat kRANAttributionHeight = 18;
static const CGFloat kRANAttributionTextSize = 11;
static const CGFloat kRANAttributionHorizontalPadding = 6;

// The Ad tag's corners: a small rounding, not round ends.
static const CGFloat kRANThemeBadgeCorner = 4;

// The Ad tag's shape: all four corners slightly round wherever it stands,
// flush in a corner too.
static inline void RANShapeBadge(UIView *badge) {
    badge.layer.cornerRadius = kRANThemeBadgeCorner;
    badge.layer.masksToBounds = YES;
}

// One CTA geometry and type for every native layout.
static const CGFloat kRANCTAHeight = 48;
static const CGFloat kRANCTAMaxWidth = 360;
// Reduce the standard pill only when its actual content grant requires it.
static inline CGFloat RANCTAHeightForContent(CGFloat height) {
    CGFloat available = MAX(32, height - 16);
    return available >= kRANCTAHeight ? kRANCTAHeight : MIN(44, available);
}
static inline void RANStyleCTA(UIButton *button, CGFloat height) {
    button.titleLabel.font = [UIFont systemFontOfSize:16 * MIN(1, height / 48)
                                             weight:UIFontWeightMedium];
    button.contentEdgeInsets = UIEdgeInsetsMake(0, 24, 0, 24);
    button.titleLabel.numberOfLines = 1;
    button.titleLabel.adjustsFontSizeToFitWidth = NO;
    button.titleLabel.lineBreakMode = NSLineBreakByTruncatingTail;
    button.layer.cornerRadius = height / 2;
}

// Use the same label width when deciding whether to stack a CTA.
static inline CGFloat RANCTARequiredWidth(NSString *title, CGFloat height, CGFloat width) {
    UIFont *font = [UIFont systemFontOfSize:16 * MIN(1, height / 48)
                                   weight:UIFontWeightMedium];
    CGFloat desired = ceil([title sizeWithAttributes:@{NSFontAttributeName:font}].width) + 48;
    return MIN(MAX(0, width), MIN(kRANCTAMaxWidth, desired));
}

// Preserve a readable listing beside a horizontal CTA.
static inline CGFloat RANListingMinWidth(CGFloat width) {
    return MIN(120, width * 0.4);
}
// Tall icon columns give way to a full-width listing.
static inline CGFloat RANSideListingMinWidth(CGFloat width, CGFloat height, BOOL iconMedia) {
    return iconMedia && height >= 120 && height >= width
            ? MIN(120, width) : RANListingMinWidth(width);
}
static inline CGFloat RANHorizontalCTAWidth(CGFloat desired, CGFloat width,
        CGFloat leading, CGFloat gap) {
    return MAX(0, MIN(kRANCTAMaxWidth,
            MIN(desired, width - leading - gap - RANListingMinWidth(width))));
}

// The rating's stars: Google's yellow filled on both appearances; the empty
// ones a grey that reads on the ground - Google's grey 300 on a light one,
// 700 on a dark one.
static const uint32_t kRANThemeStarFilled = 0xFFFBBC04;

static inline uint32_t RANThemeStarEmpty(BOOL onDark) {
    return onDark ? 0xFF5F6368 : 0xFFDADCE0;
}

static inline BOOL RANThemeIsDark(void) {
    return UIScreen.mainScreen.traitCollection.userInterfaceStyle
            == UIUserInterfaceStyleDark;
}

static inline uint32_t RANThemeSurface(void) {
    return RANThemeIsDark() ? 0xFF29292B : 0xFFFFFFFF;
}

static inline uint32_t RANThemeInk(void) {
    return RANThemeIsDark() ? 0xFFE3E3E3 : 0xFF1F1F1F;
}

static inline uint32_t RANThemeGrey(void) {
    return RANThemeIsDark() ? 0xFFC4C7C4 : 0xFF454745;
}

// The call to action stays a saturated fill on a dark surface too: a pale
// one reads as the weakest thing there.
static inline uint32_t RANThemePrimary(void) {
    return RANThemeIsDark() ? 0xFF1A73E8 : 0xFF0A57D1;
}

// App-open surround follows the theme while retaining the game behind it.
// This overlay is separate from the card and the undimmed creative blur.
// Other panels use the theme surface.
static inline uint32_t RANThemePanel(BOOL fullScreen, int32_t layout) {
    return fullScreen && layout == 1
            ? (RANThemeIsDark() ? 0xB8000000 : 0xB8FFFFFF)
            : RANThemeSurface();
}

#endif