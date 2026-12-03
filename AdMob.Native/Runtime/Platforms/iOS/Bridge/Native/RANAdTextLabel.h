// Wrapped fields keep whole lines with a tail ellipsis.
// A field limited to one line may scroll inside its own bounds.

#import <UIKit/UIKit.h>

#import "RANMeasureLayout.h"

NS_ASSUME_NONNULL_BEGIN

@interface RANAdTextLabel : RANLayoutContainerView

@property (nonatomic, copy, nullable) NSString *text;
@property (nonatomic, strong) UIFont *font;
@property (nonatomic, strong) UIColor *textColor;
@property (nonatomic, strong, nullable) UIColor *starColor;
// Wrapped mode only; ignored while marquee is on.
@property (nonatomic) NSInteger maxLines;
@property (nonatomic, getter=isMarquee) BOOL marquee;
@property (nonatomic) NSTextAlignment textAlignment;
// Wrapped mode only: the lines' height over the font's (1 by default), as
// Android's setLineSpacing multiplier.
@property (nonatomic) CGFloat lineHeightMultiple;
// Wrapped mode only: the last allowed line ends in "…" when the value runs
// past it, as Android's END ellipsis. Off by default: the rect templates
// reject a value that does not fit instead.
@property (nonatomic) BOOL ellipsizes;
// Five stars filled to this score drawn before the text, as the rating's
// line shows them (RANStarsText); 0 draws none. starsOnDark picks the empty
// stars' grey for a dark ground.
@property (nonatomic) CGFloat stars;
@property (nonatomic) BOOL starsOnDark;

// Whether the whole value is readable: always true for marquee (the scroll
// will bring the rest around), and for wrapped only when the allotted lines
// hold everything - the whole-or-scrolling policy check.
- (BOOL)ran_showsEntireTextForWidth:(CGFloat)width;
- (BOOL)ran_fitsWidthWithoutOverflow:(CGFloat)width;

// The height one rendered line takes at the current font.
- (CGFloat)ran_singleLineHeight;

@end

// Allocate against the measured tree, in listing order.
FOUNDATION_EXPORT void RANAllocateTextLines(NSArray<RANAdTextLabel *> *labels,
        CGFloat height, NSInteger bodyLimit, CGFloat (^measure)(void));

// Keep each field's first whole line before spending slack on wrapping.
FOUNDATION_EXPORT void RANAllocateTextLinesKeepingFields(NSArray<RANAdTextLabel *> *labels,
        CGFloat height, NSInteger bodyLimit, CGFloat (^measure)(void));

NS_ASSUME_NONNULL_END