#import "RANNativeLayout.h"
#include <math.h>
#include <float.h>
#define Size(...) RANSize(__VA_ARGS__)

@implementation NativeLayoutInput
- (instancetype)init { if ((self = [super init])) { Headline = Advertiser = Body = Action = @""; } return self; }
@end
@implementation NativeLayoutResult
- (instancetype)init { if ((self = [super init])) Reason = @""; return self; }
@end
static NativeRect NativeRectMake(double x,double y,double w,double h) { return (NativeRect){x,y,fmax(0,w),fmax(0,h)}; }
static double Right(NativeRect r) { return r.X+r.W; }
static double Bottom(NativeRect r) { return r.Y+r.H; }
static bool Empty(NativeRect r) { return r.W<=0 || r.H<=0; }
static NativeRect Inset(NativeRect r,double l,double t,double right,double b) { return NativeRectMake(r.X+l,r.Y+t,r.W-l-right,r.H-t-b); }
static NativeRect InsetAll(NativeRect r,double all) { return Inset(r,all,all,all,all); }
static NativeRect Below(NativeRect r,double y) { return Inset(r,0,fmax(0,y-r.Y),0,0); }
static NativeRect Intersect(NativeRect r,NativeRect other) { double x=fmax(r.X,other.X),y=fmax(r.Y,other.Y); return NativeRectMake(x,y,fmin(Right(r),Right(other))-x,fmin(Bottom(r),Bottom(other))-y); }
static bool Overlaps(NativeRect r,NativeRect other) { return !Empty(r) && !Empty(other) && r.X<Right(other) && other.X<Right(r) && r.Y<Bottom(other) && other.Y<Bottom(r); }
static NativeRect Fit(NativeRect r,double aspect) { double w=fmin(r.W,r.H*aspect),h=w/aspect; return NativeRectMake(r.X+(r.W-w)/2,r.Y+(r.H-h)/2,w,h); }
        // Kept value for value in the Java and Objective-C ports.
        static const double MediaFloor = 120, CompactHeight = 120, Disc = 30, ControlInset = 8, MarkHeight = 18, BadgeWidth = 26,
            ChoicesWidth = 18, MarkGap = 4, ReturnHeight = 48, IconColumn = 56,
            IconRail = 40, IconRowMin = 32, ActionMax = 360, ActionPadding = 24, ActionHeight = 48, ActionMin = 32, ArrangementBias = 1.2,
            // A short one-row panel shrinks its side column to these: a 15 dp/pt mark (AdMob's badge minimum), a 2 gap and a 15 control.
            MarkMin = 15, MarkGapMin = 2, DiscMin = 15, StackMin = MarkMin + MarkGapMin + DiscMin,
            // Lowest safe height of a panel: one mark, with the control beside it. AdMob serves no native ad under 32x32 dp/pt,
            // so hosts also keep the whole view, safe height plus inset, at AdMin.
            PanelFloor = MarkMin, AdMin = 32,
            // The last tier keeps only AdMob's rules: 11 text (Apple's minimum), a narrow CTA padding, the CTA as a download icon,
            // an icon as small as the row, and the first 25 headline characters AdMob forbids truncating.
            TextMin = 11, ActionPaddingMin = 8, HeadlineKept = 25,
            // A scrolling headline keeps this much width, about ten characters at the smallest size, before the CTA narrows.
            HeadlineScrollMin = 64;

typedef struct {
    double Radius, Pad, ActionGap;
    int Sizes;
    double InfoMinWidth, CardMargin;
    bool ReturnChrome, Background, FrameIsCard;
} Recipe;

        // Indexed by NativeForm_
        static const Recipe recipes[] = {
            {0, 24, 24, 0, 280, 0, false, false, false}, // Interstitial
            {0, 24, 24, 0, 280, 0, false, false, false}, // EndCard
            {16, 24, 24, 0, 280, 16, true, false, true}, // AppOpen: rounded card under the return pill
            {0, 12, 12, 1, 200, 0, false, true, true},    // Collapsible
            {12, 12, 12, 1, 200, 0, false, true, true},   // InFeed
        };

        // Headline, advertiser, body, action text sizes for full screen, panel and compact row.
        static const double textSizes[][4] = { { 20, 14, 14, 16 }, { 16, 13, 13, 15 }, { 15, 12, 12, 14 }, { TextMin, TextMin, TextMin, TextMin } };

static NativeLayoutResult *Layout(NativeLayoutInput *input, id<INativeTextMeasure> measure);
static NativeLayoutResult *Arrange(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int kind, int sizes);
static NativeLayoutResult *Split(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, int kind, double aspect, bool side);
static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top);
static NativeLayoutResult *Side(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, int kind, double aspect, double media);
static NativeLayoutResult *Background(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, double aspect);
static NativeLayoutResult *Plain(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes);
static NativeRect Corners(NativeLayoutInput *input, NativeLayoutResult *result, double radius, double mark, double gap, double disc, bool beside, bool alike);
static bool Place(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect inner, NativeRect band, int sizes, double actionGap, bool over, bool column, double most);
static bool Fill(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, NativeRect show, int sizes, double actionGap, bool over, bool column, double most, int shed);
static bool Controlled(NativeLayoutInput *input, NativeLayoutResult *result);
static NativeRect ControlRect(NativeLayoutResult *result, bool left, double gap, double disc, bool beside);
static void Marks(NativeLayoutResult *result, NativeRect anchor, double radius, bool anchorIsRounded, double height);
static double ListingHeight(NativeLayoutInput *input, id<INativeTextMeasure> measure, double width, int sizes, double actionGap, bool tight);
static double Names(NativeLayoutInput *input, id<INativeTextMeasure> measure, int sizes, double width, int lines);
static bool Listing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, bool column, int shedMax);
static bool TryListing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, int style, int shed, bool smallIcon, bool squeeze);
static NativeLayoutResult *Better(NativeLayoutResult *side, NativeLayoutResult *stack, NativeRect frame);
static NativeRect Corner(NativeRect area, bool left);
static bool Fits(NativeRect creative, double floor);
static bool Positive(double v);
static bool Size(double v);
static NativeRect Grow(NativeRect r, double by);
static bool Near(double a, double b);
static double CurveInset(double radius);
static NativeRect Whole(NativeRect region, double aspect, double radius, NativeRect frame);
static bool Cut(double dx, double dy, double r);
static NativeLayoutResult *Fail(NativeLayoutResult *result, NSString *reason);
static NativeLayoutResult *Clone(NativeLayoutResult *shell);
        static NativeLayoutResult *Layout(NativeLayoutInput *input, id<INativeTextMeasure> measure) {
            if (input == nil) @throw [NSException exceptionWithName:NSInvalidArgumentException reason:@"input" userInfo:nil];
            if (measure == nil) @throw [NSException exceptionWithName:NSInvalidArgumentException reason:@"measure" userInfo:nil];
            if (input->Form < 0 || input->Form >= (sizeof(recipes)/sizeof(recipes[0])) || !Positive(input->Width) || !Positive(input->Height)
                || !Size(input->InsetLeft) || !Size(input->InsetTop) || !Size(input->InsetRight) || !Size(input->InsetBottom)
                || !Size(input->MediaAspect) || !Size(input->IconAspect) || !Size(input->ReturnWidth)) {
                return Fail([NativeLayoutResult new], @"invalid-input");
            }

            if (input->Headline == nil) input->Headline = @""; if (input->Advertiser == nil) input->Advertiser = @""; if (input->Body == nil) input->Body = @""; if (input->Action == nil) input->Action = @"";
            __auto_type recipe = recipes[input->Form];
            __auto_type frame = NativeRectMake(0, 0, input->Width, input->Height);
            __auto_type shell = [NativeLayoutResult new];
            shell->Renderable = true; shell->Radius = recipe.Radius; shell->Frame = frame;
            shell->Safe = Intersect(frame, Inset(frame, input->InsetLeft, input->InsetTop, input->InsetRight, input->InsetBottom));
            if (Empty(shell->Safe)) return Fail(shell, @"empty-safe-area");

            if (recipe.ReturnChrome) {
                // The pill grows from the screen edge; its content stays inside the safe area. The ad becomes a card below it.
                double width = fmin(input->ReturnWidth + input->InsetRight, frame.W);
                shell->ReturnPill = NativeRectMake(Right(frame) - width, shell->Safe.Y + ControlInset, width, ReturnHeight);
                shell->HasReturnPill = true;
                shell->Frame = shell->Safe = Inset(shell->Safe, recipe.CardMargin, Bottom(shell->ReturnPill) + recipe.CardMargin - shell->Safe.Y, recipe.CardMargin, recipe.CardMargin);
                if (Empty(shell->Safe)) return Fail(shell, @"empty-card");
            }

            // Media first, at the recipe's text sizes and then at AdMob's own limits, so a shrinking frame never brings it back once dropped.
            // An ad without media shows its icon in the media's place; an image that fits nowhere is simply left out.
            // The icon stand-in takes the picture's place only where a picture would stand on its own, at the same floor; never as a backdrop.
            // It shows no more than copy with its icon does, so it only takes the recipe's sizes.
            // Kept without ?? so the ports read the same.
            NativeLayoutResult *arranged = nil;
            if (input->MediaAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative_Media, recipe.Sizes);
            if (arranged == nil && input->MediaAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative_Media, 3);
            if (arranged == nil && input->MediaAspect <= 0 && input->IconAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative_Icon, recipe.Sizes);
            if (arranged == nil && !input->Video) arranged = Plain(input, measure, recipe, shell, recipe.Sizes);
            if (arranged == nil && !input->Video) arranged = Plain(input, measure, recipe, shell, 3);
            return arranged != nil ? arranged : Fail(shell, input->Video ? @"video-does-not-fit" : @"listing-does-not-fit");
        }

        // One creative's arrangements: beside or above the info, then, for media, as a veiled background.
        static NativeLayoutResult *Arrange(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int kind, int sizes) {
            double aspect = kind == NativeCreative_Media ? input->MediaAspect : input->IconAspect;
            __auto_type best = Better(Split(input, measure, recipe, shell, sizes, kind, aspect, true), Split(input, measure, recipe, shell, sizes, kind, aspect, false), shell->Frame);
            if (best == nil && kind == NativeCreative_Media && recipe.Background && !input->Video && shell->Safe.H >= CompactHeight) best = Background(input, measure, recipe, shell, sizes, aspect);
            return best;
        }

        static NativeLayoutResult *Split(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, int kind, double aspect, bool side) {
            __auto_type frame = shell->Frame;
            __auto_type safe = shell->Safe;
            __auto_type result = Clone(shell);
            result->Arrangement = side ? NativeArrangement_Side : NativeArrangement_Stack;
            result->CreativeKind = kind;
            result->HasMedia = true;

            if (side) {
                // The creative takes the whole height first; when the copy beside it does not fit, its column narrows to the widest
                // that leaves the copy room, found by halving down to the creative's floor, so a taller frame never loses what a shorter one had.
                double full = fmin(safe.X - frame.X + safe.H * aspect, frame.W - recipe.InfoMinWidth);
                double least = safe.X - frame.X + MediaFloor * fmax(1, aspect);
                NativeLayoutResult *widest = Side(input, measure, recipe, shell, sizes, kind, aspect, full);
                if (widest != nil || full < least) return widest;
                NativeLayoutResult *narrow = Side(input, measure, recipe, shell, sizes, kind, aspect, least);
                if (narrow == nil) return nil;
                double lo = least, hi = full;
                while (hi - lo > 1) {
                    double mid = (lo + hi) / 2;
                    NativeLayoutResult *beside = Side(input, measure, recipe, shell, sizes, kind, aspect, mid);
                    if (beside != nil) { lo = mid; narrow = beside; } else hi = mid;
                }

                return narrow;
            }

            // Stacked: the control takes a frame corner; a blur strip keeps it off the creative when they would touch.
            double strip = 0;
            if (Controlled(input, result)) {
                result->Control = Corner(safe, input->ControlLeft);
                result->HasControl = true;
                if (Overlaps(Fit(NativeRectMake(safe.X, safe.Y, safe.W, safe.W / aspect), aspect), Grow(result->Control, ControlInset))) strip = Bottom(result->Control) + ControlInset - safe.Y;
            }

            double listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, sizes, recipe.ActionGap, false) + 2 * recipe.Pad;
            // Full copy first; a creative that would fall under its floor tries again above a one-line headline.
            if (!Fits(Fit(NativeRectMake(safe.X, safe.Y, safe.W, fmax(0, safe.H - strip - listing)), aspect), MediaFloor))
                listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, sizes, recipe.ActionGap, true) + 2 * recipe.Pad;
            // The creative keeps its floor ahead of copy beyond that estimate; the listing then sheds into what is left.
            double available = safe.H - strip - listing;
            double height = fmin(safe.W / aspect, fmax(available, fmax(MediaFloor, MediaFloor / aspect)));
            if (height <= 0) return nil;
            // The listing first takes all spare height to keep as much copy as it can; what it leaves is shared,
            // half widening the blur around the creative, half staying around the listing.
            double mediaBottom = safe.Y + strip + height;
            if (!Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), sizes, recipe.ActionGap, false, true, 5)) return nil;
            mediaBottom += (InfoArea(frame, safe, recipe.Pad, mediaBottom).H - result->Listing.H) / 2;
            result->Media = NativeRectMake(frame.X, frame.Y, frame.W, mediaBottom - frame.Y);
            result->Info = NativeRectMake(frame.X, mediaBottom, frame.W, Bottom(frame) - mediaBottom);
            result->Creative = Whole(NativeRectMake(safe.X, safe.Y + strip, safe.W, mediaBottom - safe.Y - strip), aspect, recipe.Radius, frame);
            if (!Fits(result->Creative, MediaFloor)) return nil;
            Marks(result, result->Creative, recipe.Radius, false, MarkHeight);
            return Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), sizes, recipe.ActionGap, false, true, 5) ? result : nil;

        }

        static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top) { return InsetAll(Intersect(NativeRectMake(frame.X, top, frame.W, Bottom(frame) - top), safe), pad);
        }

        static NativeLayoutResult *Side(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, int kind, double aspect, double media) {
            __auto_type frame = shell->Frame;
            __auto_type safe = shell->Safe;
            __auto_type result = Clone(shell);
            result->Arrangement = NativeArrangement_Side;
            result->CreativeKind = kind;
            result->HasMedia = true;
            result->Media = NativeRectMake(frame.X, frame.Y, media, frame.H);
            result->Info = NativeRectMake(frame.X + media, frame.Y, frame.W - media, frame.H);
            result->Creative = Whole(Intersect(result->Media, safe), aspect, recipe.Radius, frame);
            if (!Fits(result->Creative, MediaFloor)) return nil;
            // The creative centres in the safe part of the column; the blur fills the whole column, insets included.
            Marks(result, result->Creative, recipe.Radius, false, MarkHeight);
            // The control takes the info region's top corner on its side->
            __auto_type area = Intersect(result->Info, safe);
            if (Controlled(input, result)) {
                result->Control = Corner(area, input->ControlLeft);
                result->HasControl = true;
                area = Below(area, Bottom(result->Control));
            }

            return Listing(input, measure, result, InsetAll(area, recipe.Pad), sizes, recipe.ActionGap, false, true, 5) ? result : nil;
        }

        // Whole-frame image under a uniform veil; the image is the panel's background, so marks, control and copy sit as on a panel without one.
        static NativeLayoutResult *Background(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes, double aspect) {
            __auto_type result = Clone(shell);
            result->Arrangement = NativeArrangement_Background;
            result->CreativeKind = NativeCreative_Media;
            result->HasMedia = true;
            result->Veil = true;
            result->Media = result->Frame;
            result->Creative = Whole(result->Safe, aspect, recipe.Radius, result->Frame);
            if (!Fits(result->Creative, MediaFloor)) return nil;
            NativeRect band = Corners(input, result, recipe.Radius, MarkHeight, MarkGap, Disc, false, true);
            if (result->HasControl && Bottom(result->Control) > Bottom(result->Safe)) return nil;
            // AdMob keeps a close button off the ad's image and text: an image reaching either place of the control narrows evenly
            // to clear both, so it does not change when the timer gives way to close on the other side->
            if (result->HasControl) {
                NativeRect left = ControlRect(result, true, MarkGap, Disc, false), right = ControlRect(result, false, MarkGap, Disc, false);
                if (Overlaps(left, result->Creative) || Overlaps(right, result->Creative)) {
                    double clear = fmax(Right(left) - result->Safe.X, Right(result->Safe) - right.X) + ControlInset;
                    result->Creative = Whole(Inset(result->Safe, clear, 0, clear, 0), aspect, recipe.Radius, result->Frame);
                    if (Overlaps(left, result->Creative) || Overlaps(right, result->Creative) || !Fits(result->Creative, MediaFloor)) return nil;
                }
            }
            // The listing may cover at most half; beyond that the image is no longer what the viewer sees.
            return Place(input, measure, result, InsetAll(result->Safe, recipe.Pad), band, sizes, recipe.ActionGap, true, false, result->Safe.H / 2) ? result : nil;
        }

        // No creative: a panel keeps the corners it has over a background image, with one row between them when compact;
        // a full screen centres the copy with the marks on its top corners, so nothing floats apart from it, and the control keeps the screen's corner.
        static NativeLayoutResult *Plain(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int sizes) {
            __auto_type result = Clone(shell);
            result->Arrangement = NativeArrangement_None;
            result->Info = result->Frame;

            if (result->Safe.H < CompactHeight) {
                // One row; marks keep the top corners and the row passes between them.
                // Under the full column height the column shrinks evenly to its minimums, and the row's padding gives way to the CTA.
                // Below the stacked minimum the control stands beside its mark, and the row's text and CTA shrink to the row.
                double full = MarkHeight + MarkGap + Disc, shrink = fmax(0, fmin(1, (result->Safe.H - StackMin) / (full - StackMin)));
                double mark = MarkMin + (MarkHeight - MarkMin) * shrink, gap = MarkGapMin + (MarkGap - MarkGapMin) * shrink;
                bool beside = result->Safe.H < StackMin;
                double disc = DiscMin + (Disc - DiscMin) * shrink;
                NativeRect band = Corners(input, result, recipe.Radius, mark, gap, disc, beside, recipe.Background);
                if (result->HasControl && Bottom(result->Control) > Bottom(result->Safe)) return nil;
                if (beside || !result->HasControl) {
                    // Nothing stacks under the marks: they centre on the row like its content, and so does a control beside them.
                    double middle = result->Safe.Y + (result->Safe.H - mark) / 2;
                    result->Badge.Y = middle; result->Choices.Y = middle;
                    if (result->HasControl) result->Control.Y = middle;
                }
                double pad = fmax(0, fmin(ControlInset, (result->Safe.H - ActionMin) / 2));
                __auto_type safe = Inset(result->Safe, ControlInset, pad, ControlInset, pad);
                double left = fmax(safe.X, band.X + gap), right = fmin(Right(safe), Right(band) - gap);
                __auto_type row = NativeRectMake(left, safe.Y, right - left, safe.H);
                return Listing(input, measure, result, row, row.H < ActionMin || sizes == 3 ? 3 : 2, recipe.ActionGap, false, false, 5) ? result : nil;
            }

            if (recipe.Background) {
                NativeRect corners = Corners(input, result, recipe.Radius, MarkHeight, MarkGap, Disc, false, true);
                if (result->HasControl && Bottom(result->Control) > Bottom(result->Safe)) return nil;
                return Place(input, measure, result, InsetAll(result->Safe, recipe.Pad), corners, sizes, recipe.ActionGap, false, true, DBL_MAX) ? result : nil;
            }

            __auto_type area = InsetAll(result->Safe, recipe.Pad);
            if (Controlled(input, result)) {
                result->Control = Corner(result->Safe, input->ControlLeft);
                result->HasControl = true;
                area = Below(area, Bottom(result->Control) + ControlInset);
            }

            // The listing is centred below a line for the marks, which centres the two together.
            double line = MarkHeight + MarkGap;
            if (!Listing(input, measure, result, Inset(area, 0, line, 0, 0), sizes, recipe.ActionGap, false, true, 5)) return nil;
            Marks(result, NativeRectMake(result->Listing.X, result->Listing.Y - line, result->Listing.W, MarkHeight), recipe.Radius, false, MarkHeight);
            return result;
        }

        // The marks take the frame's top corners, and the control sits under the mark on its side, or beside it on a row too low to stack->
        // On a panel both corners keep the control's place and cut alike, so the control stands at one height on either side and nothing
        // moves when the timer gives way to close; a full screen leaves only what it shows. Returns the band between the corners.
        static NativeRect Corners(NativeLayoutInput *input, NativeLayoutResult *result, double radius, double mark, double gap, double disc, bool beside, bool alike) {
            Marks(result, result->Frame, radius, false, mark);
            double left = Right(result->Badge), right = result->Choices.X, foot = Bottom(result->Badge);
            if (Controlled(input, result)) {
                result->Control = ControlRect(result, input->ControlLeft, gap, disc, beside);
                result->HasControl = true;
                if (alike || input->ControlLeft) left = fmax(left, Right(ControlRect(result, true, gap, disc, beside)));
                if (alike || !input->ControlLeft) right = fmin(right, ControlRect(result, false, gap, disc, beside).X);
                foot = fmax(foot, Bottom(result->Control));
            }

            __auto_type safe = result->Safe;
            if (!alike) return NativeRectMake(left, safe.Y, right - left, foot - safe.Y);
            double cut = fmax(left - safe.X, Right(safe) - right);
            return NativeRectMake(safe.X + cut, safe.Y, safe.W - 2 * cut, foot - safe.Y);
        }

        // The copy takes the whole width when, centred on the panel, it would stay clear of the corners; it then centres in what the
        // corners leave below them. Otherwise it centres between the corners down the whole height, and failing that takes the whole
        // width below them. Content comes before the place: each shed step tries every place before the next step drops more.
        static bool Place(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect inner, NativeRect band, int sizes, double actionGap, bool over, bool column, double most) {
            double top = fmax(0, Bottom(band) + MarkGap - inner.Y);
            double left = fmax(inner.X, band.X + MarkGap), right = fmin(Right(inner), Right(band) - MarkGap);
            NativeRect below = Below(inner, Bottom(band) + MarkGap);
            NativeRect between = NativeRectMake(left, inner.Y, right - left, inner.H);
            for (int shed = 1; shed <= 5; shed++) {
                if (Fill(input, measure, result, Inset(inner, 0, top, 0, top), below, sizes, actionGap, over, column, most, shed)
                    || Fill(input, measure, result, between, between, sizes, actionGap, over, column, most, shed)
                    || Fill(input, measure, result, below, below, sizes, actionGap, over, column, most, shed)) return true;
            }

            return false;
        }

        // A listing laid out in one area, no taller than most, then shown in the middle of another as laid out.
        static bool Fill(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, NativeRect show, int sizes, double actionGap, bool over, bool column, double most, int shed) {
            if (area.H > most) area = Inset(area, 0, (area.H - most) / 2, 0, (area.H - most) / 2);
            if (!Listing(input, measure, result, area, sizes, actionGap, over, column, shed)) return false;
            double dy = show.Y + (show.H - result->Listing.H) / 2 - result->Listing.Y;
            result->Listing.Y += dy; result->Icon.Y += dy; result->Headline.Y += dy; result->Advertiser.Y += dy; result->Body.Y += dy; result->Action.Y += dy;
            return true;
        }

        // A card under the return pill leaves its way out to the pill, which shows the wait and then the way back.
        static bool Controlled(NativeLayoutInput *input, NativeLayoutResult *result) { return input->Control != NativeControl_None && !result->HasReturnPill; }

        static NativeRect ControlRect(NativeLayoutResult *result, bool left, double gap, double disc, bool beside) {
            __auto_type mark = left ? result->Badge : result->Choices;
            return beside
                ? NativeRectMake(left ? Right(mark) + gap : mark.X - gap - disc, mark.Y, disc, disc)
                : NativeRectMake(left ? mark.X : Right(mark) - disc, Bottom(mark) + gap, disc, disc);
        }

        /// <summary>Ad badge and AdChoices on the two top corners of one rectangle, clear of its rounded corners.</summary>
        static void Marks(NativeLayoutResult *result, NativeRect anchor, double radius, bool anchorIsRounded, double height) {
            __auto_type frame = result->Frame;
            // A rect's corner needs the curve inset when it is rounded itself or sits in a rounded frame corner.
            double left = anchorIsRounded || Near(anchor.X, frame.X) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            double right = anchorIsRounded || Near(Right(anchor), Right(frame)) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            __auto_type safe = result->Safe;
            double y = fmax(anchor.Y + fmax(left, right), safe.Y);
            double badge = BadgeWidth * height / MarkHeight, choices = ChoicesWidth * height / MarkHeight;
            result->Badge = NativeRectMake(fmax(anchor.X + left, safe.X), y, badge, height);
            result->Choices = NativeRectMake(fmin(Right(anchor) - right, Right(safe)) - choices, y, choices, height);
        }

        /// <summary>Smallest listing a stacked layout must keep: headline, advertiser and CTA as a column, rail or row, before body lines.
        /// Tight counts a one-line headline, the room a listing has once it sheds for its creative.</summary>
        static double ListingHeight(NativeLayoutInput *input, id<INativeTextMeasure> measure, double width, int sizes, double actionGap, bool tight) {
            bool icon = input->IconAspect > 0;
            double action = input->Action.length > 0 ? actionGap + ActionHeight : 0;
            double column = (icon ? IconColumn + 12 : 0) + Names(input, measure, sizes, width, tight ? 1 : 3) + action;
            double rail = fmax(icon ? IconRail : 0, Names(input, measure, sizes, width - (icon ? IconRail + 12 : 0), tight ? 1 : 2)) + action;
            // A row puts the CTA inline: the shortest listing, when the names still get a usable width beside icon and CTA.
            double actionWidth = input->Action.length > 0 ? fmin(ActionMax, [measure Width:NativeTextRole_Action size:textSizes[sizes][3] text:input->Action] + 2 * ActionPadding) + 8 : 0;
            double rowText = width - (icon ? IconRowMin + 8 : 0) - actionWidth;
            double row = rowText >= fmin(120, width * .4)
                ? fmax(fmax(icon ? IconRowMin : 0, input->Action.length > 0 ? ActionHeight : 0), Names(input, measure, sizes, rowText, tight ? 1 : 2))
                : DBL_MAX;
            return fmin(column, fmin(rail, row));

        }

        static double Names(NativeLayoutInput *input, id<INativeTextMeasure> measure, int sizes, double width, int lines) { return [measure Height:NativeTextRole_Headline size:textSizes[sizes][0] text:input->Headline width:width maxLines:lines lines:&(int){0}]
                + (input->Advertiser.length > 0 ? 4 + [measure Height:NativeTextRole_Advertiser size:textSizes[sizes][1] text:input->Advertiser width:width maxLines:1 lines:&(int){0}] : 0);
        }

        // Changes style before dropping content: every allowed style is tried before the next shed step
        // (body lines, the wide CTA gap, the advertiser, CTA height, the second headline line). AdMob requires the icon when the ad
        // has one, so the icon shrinks instead of going.
        static bool Listing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, bool column, int shedMax) {
            if (Empty(area)) return false;
            int styles[3] = {NativeListingStyle_Rail, NativeListingStyle_Row, 0};
            int styleCount = 2;
            if (bottom) { styles[0] = NativeListingStyle_Row; styles[1] = NativeListingStyle_Rail; }
            else if (column && sizes < 2) { styles[0] = NativeListingStyle_Column; styles[1] = NativeListingStyle_Rail; styles[2] = NativeListingStyle_Row; styleCount = 3; }
            // A one-row panel or cell (neither over an image nor a column) keeps one row.
            bool rowOnly = !bottom && !column;
            for (int shed = bottom ? 1 : 0; shed <= shedMax; shed++) {
                for (int index = 0; index < styleCount; index++) {
                    int style = styles[index];
                    if (rowOnly && style != NativeListingStyle_Row) continue;
                    if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, false, false)) return true;
                    // A row tries its smallest icon before giving up content: the names may need the width it frees.
                    if (style == NativeListingStyle_Row && TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, false)) return true;
                }
            }

            // Last, a row keeps every word by scrolling it: the headline first, then the CTA.
            if (sizes != 3 || shedMax < 5) return false;
            for (int shed = bottom ? 1 : 0; shed <= 5; shed++) {
                for (int index = 0; index < styleCount; index++) {
                    int style = styles[index];
                    if (rowOnly && style != NativeListingStyle_Row) continue;
                    if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, true)) return true;
                }
            }

            return false;
        }

        static bool TryListing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, int style, int shed, bool smallIcon, bool squeeze) {
            double headSize = textSizes[sizes][0], adSize = textSizes[sizes][1], bodySize = textSizes[sizes][2], actSize = textSizes[sizes][3];
            // The smallest sizes serve a row shorter than the CTA and icon floors; there the CTA and icon take the row's height.
            double actionMin = sizes == 3 ? fmin(ActionMin, area.H) : ActionMin, iconMin = sizes == 3 ? fmin(IconRowMin, area.H) : IconRowMin;
            bool icon = input->IconAspect > 0, action = input->Action.length > 0, advertiser = input->Advertiser.length > 0 && shed < 3;
            double gap = shed >= 2 ? 8 : actionGap;
            double actionHeight = shed >= 4 ? fmax(actionMin, fmin(ActionHeight, area.H)) : ActionHeight;
            double actionFull = !action ? 0 : fmin(ActionMax, [measure Width:NativeTextRole_Action size:actSize text:input->Action] + 2 * (sizes == 3 ? ActionPaddingMin : ActionPadding));
            double actionWidth = squeeze ? fmin(actionFull, 2 * actionHeight) : actionFull;
            if (squeeze && style != NativeListingStyle_Row) return false;
            if (action && (actionWidth > area.W || actionHeight > area.H)) return false;

            // A row icon shrinks before the names lose their width, down to IconRowMin; only below that does the icon go.
            double iconSize = !icon ? 0
                : style == NativeListingStyle_Column ? IconColumn
                : style == NativeListingStyle_Rail ? IconRail
                : smallIcon ? iconMin
                : fmax(iconMin, floor(fmin(fmin(IconColumn, area.H), area.W - (action ? actionWidth + 8 : 0) - fmin(120, area.W * .4) - 8)));
            if (iconSize > area.H || iconSize > area.W) return false;
            double textX = style == NativeListingStyle_Column ? area.X : area.X + (iconSize > 0 ? iconSize + (style == NativeListingStyle_Rail ? 12 : 8) : 0);
            // Headline wraps to three lines in a column, two elsewhere, one as the last resort; the platform ends the last kept line with an ellipsis.
            int headMax = shed >= 5 ? 1 : style == NativeListingStyle_Column ? 3 : 2;
            // AdMob forbids truncating the headline within its first 25 characters.
            NSString *kept = input->Headline.length > HeadlineKept ? [[input->Headline substringToIndex:(int)HeadlineKept] stringByAppendingString:@"\u2026"] : input->Headline;
            // Squeezed, the headline takes one scrolling line and narrows to its floor before the CTA does; the CTA then narrows to twice its height.
            bool headScroll = false;
            if (squeeze) {
                headMax = 1;
                double room = Right(area) - textX - (action ? 8 : 0);
                double line = [measure Width:NativeTextRole_Headline size:headSize text:input->Headline], need = fmin(HeadlineScrollMin, line);
                if (action) actionWidth = fmax(actionWidth, fmin(actionFull, room - need));
                if (room - actionWidth < need) return false;
                headScroll = line > room - actionWidth + .5;
            }
            double textW = Right(area) - textX - (style == NativeListingStyle_Row && action ? actionWidth + 8 : 0);
            if (textW <= 0 || sizes != 3 && textW < fmin(120, area.W * .4)) return false;

            int *headLines = &(int){0};
            double head = [measure Height:NativeTextRole_Headline size:headSize text:input->Headline width:textW maxLines:headMax lines:headLines];
            int *keptLines = &(int){0};
            [measure Height:NativeTextRole_Headline size:headSize text:kept width:textW maxLines:0 lines:keptLines];
            if (!squeeze && keptLines[0] > headMax) return false;
            double ad = advertiser ? [measure Height:NativeTextRole_Advertiser size:adSize text:input->Advertiser width:textW maxLines:1 lines:&(int){0}] : 0;
            double names = head + (ad > 0 ? 4 + ad : 0);
            double block = style == NativeListingStyle_Column ? (iconSize > 0 ? iconSize + 12 : 0) + names : style == NativeListingStyle_Rail ? fmax(names, iconSize) : fmax(fmax(names, iconSize), action ? actionHeight : 0);
            double tail = style != NativeListingStyle_Row && action ? gap + actionHeight : 0;

            // Body takes the whole lines that fit in the height left over.
            double bodyW = style == NativeListingStyle_Column ? area.W : style == NativeListingStyle_Rail ? area.W : 0;
            int bodyLines = 0;
            double body = 0;
            if (bodyW > 0 && shed < 1 && input->Body.length > 0) {
                int *lines = &(int){0};
                double full = [measure Height:NativeTextRole_Body size:bodySize text:input->Body width:bodyW maxLines:0 lines:lines];
                double line = lines[0] > 0 ? full / lines[0] : 0;
                bodyLines = line > 0 ? fmin(lines[0], (int)floor((area.H - block - tail - 8) / line)) : 0;
                if (bodyLines > 0) body = [measure Height:NativeTextRole_Body size:bodySize text:input->Body width:bodyW maxLines:bodyLines lines:&(int){0}];
            }

            double height = block + (body > 0 ? 8 + body : 0) + tail;
            if (height > area.H + .001) return false;
            double y = bottom ? Bottom(area) - height : area.Y + (area.H - height) / 2;

            result->ListingStyle = style;
            result->HeadlineSize = headSize; result->AdvertiserSize = adSize; result->BodySize = bodySize; result->ActionSize = actSize;
            result->HeadlineLines = fmin(headLines[0], headMax);
            result->BodyLines = body > 0 ? bodyLines : 0;
            result->Listing = NativeRectMake(area.X, y, area.W, height);
            result->HasIcon = iconSize > 0;
            result->HasHeadline = head > 0;
            result->HasAdvertiser = ad > 0;
            result->HasBody = body > 0;
            result->HasAction = action;
            result->HeadlineScroll = headScroll;
            result->ActionScroll = action && actionWidth < actionFull - .5;

            if (style == NativeListingStyle_Column) {
                double cy = y;
                if (iconSize > 0) { result->Icon = NativeRectMake(area.X + (area.W - iconSize) / 2, cy, iconSize, iconSize); cy += iconSize + 12; }
                result->Headline = NativeRectMake(area.X, cy, area.W, head); cy += head;
                if (ad > 0) { result->Advertiser = NativeRectMake(area.X, cy + 4, area.W, ad); cy += 4 + ad; }
                if (body > 0) { result->Body = NativeRectMake(area.X, cy + 8, area.W, body); cy += 8 + body; }
                if (action) result->Action = NativeRectMake(area.X + (area.W - fmin(area.W, ActionMax)) / 2, cy + gap, fmin(area.W, ActionMax), actionHeight);
                return true;
            }

            // Rail and row: icon left, names beside it centred on the block; a row ends with an inline CTA.
            double namesY = y + (block - names) / 2;
            if (iconSize > 0) result->Icon = NativeRectMake(area.X, y + (block - iconSize) / 2, iconSize, iconSize);
            result->Headline = NativeRectMake(textX, namesY, textW, head);
            if (ad > 0) result->Advertiser = NativeRectMake(textX, namesY + head + 4, textW, ad);
            if (style == NativeListingStyle_Row) {
                if (action) result->Action = NativeRectMake(Right(area) - actionWidth, y + (block - actionHeight) / 2, actionWidth, actionHeight);
                return true;
            }

            double by = y + block;
            if (body > 0) { result->Body = NativeRectMake(area.X, by + 8, bodyW, body); by += 8 + body; }
            if (action) result->Action = NativeRectMake(area.X, by + gap, fmin(area.W, ActionMax), actionHeight);
            return true;
        }

        static NativeLayoutResult *Better(NativeLayoutResult *side, NativeLayoutResult *stack, NativeRect frame) {
            if (side == nil) return stack;
            if (stack == nil) return side;
            // The arrangement that follows the frame's orientation wins unless the other shows a clearly larger creative,
            // so the same ad keeps one arrangement whether or not a control takes a corner.
            double a = side->Creative.W * side->Creative.H, b = stack->Creative.W * stack->Creative.H;
            return frame.H > frame.W ? a > b * ArrangementBias ? side : stack : b > a * ArrangementBias ? stack : side;
        }

        static NativeRect Corner(NativeRect area, bool left) { return NativeRectMake(left ? area.X + ControlInset : Right(area) - ControlInset - Disc, area.Y + ControlInset, Disc, Disc); }


        static bool Fits(NativeRect creative, double floor) { return creative.W >= floor - .001 && creative.H >= floor - .001; }

        static bool Positive(double v) { return v > 0 && !isinf(v); }

        static bool Size(double v) { return v >= 0 && !isinf(v); }

        static NativeRect Grow(NativeRect r, double by) { return InsetAll(r, -by); }

        static bool Near(double a, double b) { return fabs(a - b) < .5; }

        static double CurveInset(double radius) { return ceil(.293 * radius); }


        // A sharp creative is never clipped by the frame's rounding. When a fitted corner falls outside a curve,
        // every side of the region keeps at least the curve inset from the frame, which clears all four curves,
        // and the blur fills the corners.
        static NativeRect Whole(NativeRect region, double aspect, double radius, NativeRect frame) {
            NativeRect fit = Fit(region, aspect);
            if (!Cut(fit.X - frame.X, fit.Y - frame.Y, radius) && !Cut(Right(frame) - Right(fit), fit.Y - frame.Y, radius)
                && !Cut(fit.X - frame.X, Bottom(frame) - Bottom(fit), radius) && !Cut(Right(frame) - Right(fit), Bottom(frame) - Bottom(fit), radius)) return fit;
            double c = CurveInset(radius);
            return Fit(Inset(region, fmax(0, c - (region.X - frame.X)), fmax(0, c - (region.Y - frame.Y)),
                fmax(0, c - (Right(frame) - Right(region))), fmax(0, c - (Bottom(frame) - Bottom(region)))), aspect);
        }

        // A corner this far from the two sides of a frame corner rounded by r falls outside its curve.
        static bool Cut(double dx, double dy, double r) { return dx < r && dy < r && (r - dx) * (r - dx) + (r - dy) * (r - dy) > r * r + .001; }

        static NativeLayoutResult *Fail(NativeLayoutResult *result, NSString *reason) {
            result->Renderable = false;
            result->Reason = reason;
            return result;
        }

        static NativeLayoutResult *Clone(NativeLayoutResult *shell) {
            __auto_type result = [NativeLayoutResult new];
            result->Renderable = true; result->Frame = shell->Frame; result->Safe = shell->Safe; result->Radius = shell->Radius;
            result->ReturnPill = shell->ReturnPill; result->HasReturnPill = shell->HasReturnPill;
            return result;
        }

@implementation RANNativeLayout
+ (NativeLayoutResult *)Layout:(NativeLayoutInput *)input measure:(id<INativeTextMeasure>)measure { return Layout(input, measure); }
+ (double)PanelFloor { return PanelFloor; }
+ (double)AdMin { return AdMin; }
+ (double)MarkHeight { return MarkHeight; }
+ (double)Disc { return Disc; }
+ (double)ActionPaddingMin { return ActionPaddingMin; }
@end
