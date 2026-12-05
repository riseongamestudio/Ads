#import <Foundation/Foundation.h>
#include <stdbool.h>

// Value-for-value port of Core/Runtime/NativeLayout/NativeLayout.cs. No UIKit.
typedef struct { double X, Y, W, H; } NativeRect;
typedef enum { NativeForm_Interstitial=0, NativeForm_EndCard=1, NativeForm_AppOpen=2, NativeForm_Collapsible=3, NativeForm_InFeed=4 } NativeForm;
typedef enum { NativeControl_None=0, NativeControl_Timer=1, NativeControl_Close=2 } NativeControl;
typedef enum { NativeArrangement_None=0, NativeArrangement_Side=1, NativeArrangement_Stack=2, NativeArrangement_Background=3 } NativeArrangement;
typedef enum { NativeCreative_None=0, NativeCreative_Media=1, NativeCreative_Icon=2 } NativeCreative;
typedef enum { NativeListingStyle_None=0, NativeListingStyle_Column=1, NativeListingStyle_Rail=2, NativeListingStyle_Row=3 } NativeListingStyle;
typedef enum { NativeTextRole_Headline=0, NativeTextRole_Advertiser=1, NativeTextRole_Body=2, NativeTextRole_Action=3 } NativeTextRole;
@protocol INativeTextMeasure <NSObject>
- (double)Height:(int)role size:(double)size text:(NSString *)text width:(double)width maxLines:(int)maxLines lines:(int *)lines;
- (double)Width:(int)role size:(double)size text:(NSString *)text;
@end
@interface NativeLayoutInput : NSObject { @public
    int Form, Control;
    double Width, Height, InsetLeft, InsetTop, InsetRight, InsetBottom, MediaAspect, IconAspect, ReturnWidth;
    bool ControlLeft, Video;
    NSString *Headline, *Advertiser, *Body, *Action;
}
@end
@interface NativeLayoutResult : NSObject { @public
    bool Renderable;
    NSString *Reason;
    int Arrangement, CreativeKind, ListingStyle;
    double Radius;
    NativeRect Frame, Safe, ReturnPill, Media, Creative, Info, Listing, Icon, Headline, Advertiser, Body, Action, Badge, Choices, Control;
    bool HasReturnPill, HasMedia, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, Veil, HeadlineScroll, ActionScroll;
    double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
    int HeadlineLines, BodyLines;
}
@end
@interface RANNativeLayout : NSObject
+ (NativeLayoutResult *)Layout:(NativeLayoutInput *)input measure:(id<INativeTextMeasure>)measure;
+ (double)PanelFloor;
+ (double)AdMin;
+ (double)MarkHeight;
+ (double)Disc;
+ (double)ActionPaddingMin;
@end
