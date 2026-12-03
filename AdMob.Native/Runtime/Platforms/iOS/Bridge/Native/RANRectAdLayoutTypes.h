// Shared vocabulary of the rect ad layout system: templates, tiers, and the
// LayoutPlan record the engine scores and the factory builds from. Values
// mirror RectAdLayoutEngine's nested types exactly.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

NS_ASSUME_NONNULL_BEGIN

// Every template has a media slot: the creative's picture, or the icon
// standing in for it (RANRectAdLayoutPlan.iconMedia).
typedef NS_ENUM(NSInteger, RANRectAdTemplate) {
    RANRectAdTemplateMediaLeft = 0
  , RANRectAdTemplateMediaTop = 1
  , RANRectAdTemplateMediaBackground = 2
  , RANRectAdTemplateMediaRight = 3
};

static inline BOOL RANRectAdTemplateIsMediaSide(
        RANRectAdTemplate layoutTemplate) {
    return layoutTemplate == RANRectAdTemplateMediaLeft
            || layoutTemplate == RANRectAdTemplateMediaRight;
}

typedef NS_ENUM(NSInteger, RANRectAdTier) {
    RANRectAdTierCompact = 0
  , RANRectAdTierRegular = 1
  , RANRectAdTierRoomy = 2
};

@interface RANRectAdLayoutPlan : NSObject

@property (nonatomic) RANRectAdTemplate layoutTemplate;
@property (nonatomic) RANRectAdTier tier;
@property (nonatomic) BOOL showMedia;
@property (nonatomic) BOOL renderVideo;
// The media slot shows the icon, and no GADMediaView is registered: the
// creative has no picture, or none of its picture's layouts fits the cell at
// the 120pt the policy holds a media view to. Leaving the picture out is
// allowed; a main image or video is not a required asset.
@property (nonatomic) BOOL iconMedia;
@property (nonatomic) BOOL showBody;
@property (nonatomic) BOOL showAdvertiser;
@property (nonatomic) BOOL showRating;
@property (nonatomic) BOOL showIcon;
// On a side template, the button in a row of its own under the picture's row
// rather than in the text column beside it. Both are tried: a picture the
// cell's full height beside the text and the button, or one sized to leave
// the button its row.
@property (nonatomic) BOOL callToActionBelow;
@property (nonatomic) CGFloat width;
@property (nonatomic) CGFloat height;
@property (nonatomic) CGFloat mediaWidth;
@property (nonatomic) CGFloat mediaHeight;
@property (nonatomic) CGFloat measuredContentHeight;
@property (nonatomic) CGFloat textScale;
// Marquee is decided per text: the headline only ever scrolls after
// scrolling just the secondary lines was not enough.
@property (nonatomic) BOOL marqueeHeadline;
@property (nonatomic) BOOL marqueeSecondary;
// Whole body lines tried before the stacked listing may scroll.
@property (nonatomic) NSInteger bodyLineLimit;
// How far each text was shrunk on the probe to show whole
// (ran_nudgeCutTextsWholeInProbe), replayed on the tree bound for real.
@property (nonatomic) CGFloat headlineNudge;
@property (nonatomic) CGFloat bodyNudge;
@property (nonatomic) CGFloat advertiserNudge;
// Right margins that keep each text clear of the AdChoices mark, found on the
// probe and replayed on the tree bound for real.
@property (nonatomic) CGFloat headlineMarkDodge;
@property (nonatomic) CGFloat bodyMarkDodge;
@property (nonatomic) CGFloat advertiserMarkDodge;
@property (nonatomic) CGFloat ratingMarkDodge;
@property (nonatomic) CGFloat callToActionMarkDodge;
@property (nonatomic) int64_t score;

@end

NSString *RANRectAdTemplateName(RANRectAdTemplate layoutTemplate);
NSString *RANRectAdTierName(RANRectAdTier tier);
NSString *RANRectAdMediaName(RANRectAdLayoutPlan *plan);
NSString *RANRectAdDescribePlan(RANRectAdLayoutPlan *_Nullable plan);

NS_ASSUME_NONNULL_END