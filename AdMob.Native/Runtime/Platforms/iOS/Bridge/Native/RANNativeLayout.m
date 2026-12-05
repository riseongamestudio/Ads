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
            ChoicesWidth = 18, MarkGap = 4, TabWidth = 46, TabHeight = 40, ReturnHeight = 48, CardRadius = 16, IconColumn = 56,
            IconRail = 40, IconRowMin = 32, ActionMax = 360, ActionPadding = 24, ActionHeight = 48, ActionMin = 32, ArrangementBias = 1.2;

typedef struct {
    double Radius, Pad, ActionGap;
    int Sizes;
    double InfoMinWidth, CardMargin;
    bool Tab, ReturnChrome, Background, FrameIsCard;
} Recipe;

        // Indexed by NativeForm_
        static const Recipe recipes[] = {
            {0, 24, 24, 0, 280, 0, false, false, false, false}, // Interstitial
            {0, 24, 24, 0, 280, 0, false, false, false, false}, // EndCard
            {16, 24, 24, 0, 280, 16, false, true, false, true}, // AppOpen: rounded card under the return pill
            {0, 12, 12, 1, 200, 0, true, false, true, true},    // Collapsible
            {12, 12, 12, 1, 200, 0, false, false, true, true},   // InFeed
        };

        // Headline, advertiser, body, action text sizes for full screen, panel and compact row.
        static const double textSizes[3][4] = { { 20, 14, 14, 16 }, { 16, 13, 13, 15 }, { 15, 12, 12, 14 } };

static NativeLayoutResult *Layout(NativeLayoutInput *input, id<INativeTextMeasure> measure);
static NativeLayoutResult *Split(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int kind, double aspect, bool side);
static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top);
static NativeLayoutResult *Background(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, double aspect);
static NativeLayoutResult *Plain(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell);
static bool PlaceControl(NativeLayoutInput *input, Recipe recipe, NativeLayoutResult *result, bool compact, NativeRect *areaRef);
static void Marks(NativeLayoutResult *result, NativeRect anchor, double radius, bool anchorIsRounded);
static double ListingHeight(NativeLayoutInput *input, id<INativeTextMeasure> measure, double width, int sizes, double actionGap);
static double Names(NativeLayoutInput *input, id<INativeTextMeasure> measure, int sizes, double width, int lines);
static bool Listing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, bool column);
static bool TryListing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, int style, int shed);
static NativeLayoutResult *Better(NativeLayoutResult *side, NativeLayoutResult *stack, NativeRect frame);
static bool TouchesMarks(NativeLayoutResult *result);
static NativeRect Corner(NativeRect area, bool left);
static NativeRect Grow(NativeRect r, double by);
static bool Fits(NativeRect creative);
static bool Positive(double v);
static bool Size(double v);
static bool Near(double a, double b);
static double CurveInset(double radius);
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

            // Creative fallbacks in order: media beside or above the info, media as a veiled background,
            // the icon standing in for media, then copy alone. Video has no fallback.
            if (input->MediaAspect > 0) {
                __auto_type best = Better(Split(input, measure, recipe, shell, NativeCreative_Media, input->MediaAspect, true), Split(input, measure, recipe, shell, NativeCreative_Media, input->MediaAspect, false), shell->Frame);
                if (best == nil && recipe.Background && !input->Video && shell->Safe.H >= CompactHeight) best = Background(input, measure, recipe, shell, input->MediaAspect);
                if (best != nil) return best;
            }

            if (input->Video) return Fail(shell, @"video-does-not-fit");
            if (input->IconAspect > 0) {
                __auto_type best = Better(Split(input, measure, recipe, shell, NativeCreative_Icon, input->IconAspect, true), Split(input, measure, recipe, shell, NativeCreative_Icon, input->IconAspect, false), shell->Frame);
                if (best != nil) return best;
            }

            __auto_type plain = Plain(input, measure, recipe, shell);
            return plain != nil ? plain : Fail(shell, @"listing-does-not-fit");
        }

        // Media region beside or above the info region. Media is flush with the frame; only the info region is padded.
        static NativeLayoutResult *Split(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, int kind, double aspect, bool side) {
            __auto_type frame = shell->Frame;
            __auto_type safe = shell->Safe;
            __auto_type result = Clone(shell);
            result->Arrangement = side ? NativeArrangement_Side : NativeArrangement_Stack;
            result->CreativeKind = kind;
            result->HasMedia = true;

            if (side) {
                double media = fmin(safe.X - frame.X + safe.H * aspect, frame.W - recipe.InfoMinWidth);
                if (media <= 0) return nil;
                result->Media = NativeRectMake(frame.X, frame.Y, media, frame.H);
                result->Info = NativeRectMake(frame.X + media, frame.Y, frame.W - media, frame.H);
                result->Creative = Fit(Intersect(result->Media, safe), aspect);
                if (!Fits(result->Creative)) return nil;
                Marks(result, result->Creative, recipe.Radius, false);
                // The control takes the info region's top corner on its side->
                __auto_type area = Intersect(result->Info, safe);
                if (input->Control != NativeControl_None) {
                    result->Control = Corner(area, input->ControlLeft);
                    result->HasControl = true;
                    area = Below(area, Bottom(result->Control));
                }

                return Listing(input, measure, result, InsetAll(area, recipe.Pad), recipe.Sizes, recipe.ActionGap, false, true) ? result : nil;
            }

            // Stacked: the control takes a frame corner; a blur strip keeps it off the creative when they would touch.
            double strip = 0;
            if (input->Control != NativeControl_None) {
                result->Control = Corner(safe, input->ControlLeft);
                result->HasControl = true;
                if (Overlaps(Fit(NativeRectMake(safe.X, safe.Y, safe.W, safe.W / aspect), aspect), Grow(result->Control, MarkGap))) strip = Bottom(result->Control) + ControlInset - safe.Y;
            }

            double listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, recipe.Sizes, recipe.ActionGap) + 2 * recipe.Pad;
            double available = safe.H - strip - listing;
            double height = fmin(safe.W / aspect, available);
            if (height <= 0) return nil;
            // The listing first takes all spare height to keep as much copy as it can; what it leaves is shared,
            // half widening the blur around the creative, half staying around the listing.
            double mediaBottom = safe.Y + strip + height;
            if (!Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true)) return nil;
            mediaBottom += (InfoArea(frame, safe, recipe.Pad, mediaBottom).H - result->Listing.H) / 2;
            result->Media = NativeRectMake(frame.X, frame.Y, frame.W, mediaBottom - frame.Y);
            result->Info = NativeRectMake(frame.X, mediaBottom, frame.W, Bottom(frame) - mediaBottom);
            result->Creative = Fit(NativeRectMake(safe.X, safe.Y + strip, safe.W, mediaBottom - safe.Y - strip), aspect);
            if (!Fits(result->Creative)) return nil;
            Marks(result, result->Creative, recipe.Radius, false);
            return Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true) ? result : nil;

        }

        static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top) { return InsetAll(Intersect(NativeRectMake(frame.X, top, frame.W, Bottom(frame) - top), safe), pad);
        }

        // Whole-frame image under a uniform veil, listing at the bottom; marks take the frame corners.
        static NativeLayoutResult *Background(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell, double aspect) {
            __auto_type result = Clone(shell);
            result->Arrangement = NativeArrangement_Background;
            result->CreativeKind = NativeCreative_Media;
            result->HasMedia = true;
            result->Veil = true;
            result->Media = result->Frame;
            Marks(result, result->Frame, recipe.Radius, false);
            __auto_type area = Below(InsetAll(result->Safe, recipe.Pad), Bottom(result->Badge) + MarkGap);
            if (!PlaceControl(input, recipe, result, false, &area)) return nil;
            // The sharp image sits under the marks and control line, never beneath them.
            double top = fmax(Bottom(result->Badge), result->HasControl ? Bottom(result->Control) : 0) + MarkGap;
            result->Creative = Fit(Below(result->Safe, top), aspect);
            if (!Fits(result->Creative)) return nil;
            // The listing may cover at most the lower half; beyond that the image is no longer what the viewer sees.
            return Listing(input, measure, result, area, recipe.Sizes, recipe.ActionGap, true, false) && result->Listing.H <= result->Safe.H / 2 ? result : nil;
        }

        // No creative: a column on roomy frames, a single row on compact ones.
        static NativeLayoutResult *Plain(NativeLayoutInput *input, id<INativeTextMeasure> measure, Recipe recipe, NativeLayoutResult *shell) {
            __auto_type result = Clone(shell);
            result->Arrangement = NativeArrangement_None;
            result->Info = result->Frame;
            bool compact = result->Safe.H < CompactHeight;

            if (compact) {
                // One row; marks keep the top corners and the row passes between them.
                Marks(result, result->Frame, recipe.Radius, false);
                __auto_type safe = InsetAll(result->Safe, ControlInset);
                double left = fmax(safe.X, Right(result->Badge) + MarkGap);
                __auto_type row = NativeRectMake(left, safe.Y, fmin(Right(safe), result->Choices.X - MarkGap) - left, safe.H);
                if (!PlaceControl(input, recipe, result, true, &row)) return nil;
                return Listing(input, measure, result, row, 2, recipe.ActionGap, false, false) ? result : nil;
            }

            if (recipe.FrameIsCard) {
                // The frame is the card: marks on its corners, content centred, pushed down only if it would reach them.
                Marks(result, result->Frame, recipe.Radius, false);
                __auto_type area = InsetAll(result->Safe, recipe.Pad);
                if (!PlaceControl(input, recipe, result, false, &area)) return nil;
                if (Listing(input, measure, result, area, recipe.Sizes, recipe.ActionGap, false, true) && !TouchesMarks(result)) return result;
                return Listing(input, measure, result, Below(area, Bottom(result->Badge) + MarkGap), recipe.Sizes, recipe.ActionGap, false, true) ? result : nil;
            }

            // Full screen without creative: the listing sits on a card that carries the marks, so nothing floats above it.
            __auto_type content = InsetAll(result->Safe, recipe.Pad);
            if (input->Control != NativeControl_None) {
                result->Control = Corner(result->Safe, input->ControlLeft);
                result->HasControl = true;
                content = Below(content, Bottom(result->Control) + ControlInset);
            }

            double top = recipe.Pad + MarkHeight + MarkGap;
            if (!Listing(input, measure, result, Inset(content, recipe.Pad, top, recipe.Pad, recipe.Pad), recipe.Sizes, recipe.ActionGap, false, true)) return nil;
            result->Card = Inset(result->Listing, -recipe.Pad, -top, -recipe.Pad, -recipe.Pad);
            result->HasCard = true;
            Marks(result, result->Card, CardRadius, true);
            return result;
        }

        static bool PlaceControl(NativeLayoutInput *input, Recipe recipe, NativeLayoutResult *result, bool compact, NativeRect *areaRef) {
            NativeRect area = *areaRef;
            if (input->Control == NativeControl_None) return true;
            result->HasControl = true;
            if (compact) {
                // A compact row has no corner to spare: the control rides a tab above the panel's top edge at its safe end.
                if (!recipe.Tab) return false;
                double x = input->ControlLeft ? result->Safe.X : Right(result->Safe) - TabWidth;
                result->Tab = NativeRectMake(x, result->Frame.Y - TabHeight, TabWidth, TabHeight);
                result->HasTab = true;
                result->Control = NativeRectMake(x + (TabWidth - Disc) / 2, result->Tab.Y + (TabHeight - Disc) / 2, Disc, Disc);
                return true;
            }

            // The mark keeps its corner; the control stands beside it on the same line.
            __auto_type mark = input->ControlLeft ? result->Badge : result->Choices;
            double cx = input->ControlLeft ? Right(mark) + MarkGap : mark.X - MarkGap - Disc;
            result->Control = NativeRectMake(cx, mark.Y, Disc, Disc);
            area = Below(area, Bottom(result->Control) + ControlInset);
            *areaRef = area;
            return !Empty(area);
        }

        /// <summary>Ad badge and AdChoices on the two top corners of one rectangle, clear of its rounded corners.</summary>
        static void Marks(NativeLayoutResult *result, NativeRect anchor, double radius, bool anchorIsRounded) {
            __auto_type frame = result->Frame;
            // A rect's corner needs the curve inset when it is rounded itself or sits in a rounded frame corner.
            double left = anchorIsRounded || Near(anchor.X, frame.X) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            double right = anchorIsRounded || Near(Right(anchor), Right(frame)) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            __auto_type safe = result->Safe;
            double y = fmax(anchor.Y + fmax(left, right), safe.Y);
            result->Badge = NativeRectMake(fmax(anchor.X + left, safe.X), y, BadgeWidth, MarkHeight);
            result->Choices = NativeRectMake(fmin(Right(anchor) - right, Right(safe)) - ChoicesWidth, y, ChoicesWidth, MarkHeight);
        }

        /// <summary>Smallest listing a stacked layout must keep: headline, advertiser and CTA as a column, rail or row, before body lines.</summary>
        static double ListingHeight(NativeLayoutInput *input, id<INativeTextMeasure> measure, double width, int sizes, double actionGap) {
            bool icon = input->IconAspect > 0;
            double action = input->Action.length > 0 ? actionGap + ActionHeight : 0;
            double column = (icon ? IconColumn + 12 : 0) + Names(input, measure, sizes, width, 3) + action;
            double rail = fmax(icon ? IconRail : 0, Names(input, measure, sizes, width - (icon ? IconRail + 12 : 0), 2)) + action;
            // A row puts the CTA inline: the shortest listing, when the names still get a usable width beside icon and CTA.
            double actionWidth = input->Action.length > 0 ? fmin(ActionMax, [measure Width:NativeTextRole_Action size:textSizes[sizes][3] text:input->Action] + 2 * ActionPadding) + 8 : 0;
            double rowText = width - (icon ? IconRowMin + 8 : 0) - actionWidth;
            double row = rowText >= fmin(120, width * .4)
                ? fmax(fmax(icon ? IconRowMin : 0, input->Action.length > 0 ? ActionHeight : 0), Names(input, measure, sizes, rowText, 2))
                : DBL_MAX;
            return fmin(column, fmin(rail, row));

        }

        static double Names(NativeLayoutInput *input, id<INativeTextMeasure> measure, int sizes, double width, int lines) { return [measure Height:NativeTextRole_Headline size:textSizes[sizes][0] text:input->Headline width:width maxLines:lines lines:&(int){0}]
                + (input->Advertiser.length > 0 ? 4 + [measure Height:NativeTextRole_Advertiser size:textSizes[sizes][1] text:input->Advertiser width:width maxLines:1 lines:&(int){0}] : 0);
        }

        // Changes style before dropping content: every allowed style is tried before the next shed step
        // (body lines, the wide CTA gap, the advertiser, CTA height, the second headline line).
        static bool Listing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, bool column) {
            if (Empty(area)) return false;
            int styles[3] = {NativeListingStyle_Rail, NativeListingStyle_Row, 0};
            int styleCount = 2;
            if (bottom) { styles[0] = NativeListingStyle_Row; styles[1] = NativeListingStyle_Rail; }
            else if (column && sizes < 2) { styles[0] = NativeListingStyle_Column; styles[1] = NativeListingStyle_Rail; styles[2] = NativeListingStyle_Row; styleCount = 3; }
            // A listing over the veiled image is the most compact one and never carries body lines, so the image stays visible.
            for (int shed = bottom ? 1 : 0; shed <= 5; shed++) {
                for (int index = 0; index < styleCount; index++) {
                    int style = styles[index];
                    if (sizes == 2 && style != NativeListingStyle_Row) continue;
                    if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed)) return true;
                }
            }

            return false;
        }

        static bool TryListing(NativeLayoutInput *input, id<INativeTextMeasure> measure, NativeLayoutResult *result, NativeRect area, int sizes, double actionGap, bool bottom, int style, int shed) {
            double headSize = textSizes[sizes][0], adSize = textSizes[sizes][1], bodySize = textSizes[sizes][2], actSize = textSizes[sizes][3];
            bool icon = input->IconAspect > 0, action = input->Action.length > 0, advertiser = input->Advertiser.length > 0 && shed < 3;
            double gap = shed >= 2 ? 8 : actionGap;
            double actionHeight = shed >= 4 ? fmax(ActionMin, fmin(ActionHeight, area.H)) : ActionHeight;
            double actionWidth = action ? fmin(ActionMax, [measure Width:NativeTextRole_Action size:actSize text:input->Action] + 2 * ActionPadding) : 0;
            if (actionWidth > area.W || actionHeight > area.H) return false;

            double iconSize = !icon ? 0 : style == NativeListingStyle_Column ? IconColumn : style == NativeListingStyle_Rail ? IconRail : fmax(IconRowMin, fmin(IconColumn, area.H));
            if (iconSize > area.H) return false;
            double textX = style == NativeListingStyle_Column ? area.X : area.X + (iconSize > 0 ? iconSize + (style == NativeListingStyle_Rail ? 12 : 8) : 0);
            double textW = Right(area) - textX - (style == NativeListingStyle_Row && action ? actionWidth + 8 : 0);
            if (textW < fmin(120, area.W * .4)) return false;

            // Headline wraps to three lines in a column, two elsewhere, one as the last resort; the platform ends the last kept line with an ellipsis.
            int headMax = shed >= 5 ? 1 : style == NativeListingStyle_Column ? 3 : 2;
            int *headLines = &(int){0};
            double head = [measure Height:NativeTextRole_Headline size:headSize text:input->Headline width:textW maxLines:headMax lines:headLines];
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

        static bool TouchesMarks(NativeLayoutResult *result) {
            __auto_type badge = Grow(result->Badge, MarkGap);
            __auto_type choices = Grow(result->Choices, MarkGap);
            bool has[] = {result->HasIcon, result->HasHeadline, result->HasAdvertiser, result->HasBody, result->HasAction};
            NativeRect rects[] = {result->Icon, result->Headline, result->Advertiser, result->Body, result->Action};
            for (int i = 0; i < 5; i++) {
                if (has[i] && (Overlaps(rects[i], badge) || Overlaps(rects[i], choices))) return true;
            }

            return false;
        }

        static NativeRect Corner(NativeRect area, bool left) { return NativeRectMake(left ? area.X + ControlInset : Right(area) - ControlInset - Disc, area.Y + ControlInset, Disc, Disc); }

        static NativeRect Grow(NativeRect r, double by) { return InsetAll(r, -by); }

        static bool Fits(NativeRect creative) { return creative.W >= MediaFloor - .001 && creative.H >= MediaFloor - .001; }

        static bool Positive(double v) { return v > 0 && !isinf(v); }

        static bool Size(double v) { return v >= 0 && !isinf(v); }

        static bool Near(double a, double b) { return fabs(a - b) < .5; }

        static double CurveInset(double radius) { return ceil(.293 * radius); }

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
@end
