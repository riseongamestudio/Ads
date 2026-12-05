// The colors every ad of the pack draws with, in the device's light or dark
// appearance: the Material 3 numbers the Ads pack's Editor placeholders and
// the Android side (AdTheme.java) use, so a format looks the same everywhere.

#ifndef RAN_AD_THEME_H
#define RAN_AD_THEME_H

#import <UIKit/UIKit.h>

// The Ad tag Google draws: a grey pill, white text.
// Solid, Google's grey 700: 6:1 against the white text over any picture.
static const uint32_t kRANThemeAttribution = 0xFF5F6368;

// The Ad tag's corners: a small rounding, not round ends.
static const CGFloat kRANThemeBadgeCorner = 4;

// The return pill's 26 pt app icon: the corner iOS draws on app icons, about 22% of the side.
static const CGFloat kRANAppIconCorner = 6;

// The close and timer control, alike over any picture, panel or theme:
// a dark disc with white strokes, 5.7:1 even where the disc sits on white.
// Strokes a tenth of the 30 pt disc, as Google's own close measures.
// Android (AdTheme.java) and the Editor draw the same numbers.
static const uint32_t kRANControlDisc = 0x99000000;
static const CGFloat kRANControlStroke = 3;
static const CGFloat kRANCloseArm = 5;
static const CGFloat kRANTimerRing = 12;
static const CGFloat kRANTimerDigit = 15;

// The Ad tag's shape: all four corners slightly round wherever it stands,
// flush in a corner too.
static inline void RANShapeBadge(UIView *badge) {
    badge.layer.cornerRadius = kRANThemeBadgeCorner;
    badge.layer.masksToBounds = YES;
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

// App-open uses the same dark scrim in both themes, retaining the game behind it.
// This overlay is separate from the card and the undimmed creative blur.
// Other panels use the theme surface.
static inline uint32_t RANThemePanel(BOOL fullScreen, int32_t layout) {
    return fullScreen && layout == 1
            ? 0x80000000
            : RANThemeSurface();
}

#endif
