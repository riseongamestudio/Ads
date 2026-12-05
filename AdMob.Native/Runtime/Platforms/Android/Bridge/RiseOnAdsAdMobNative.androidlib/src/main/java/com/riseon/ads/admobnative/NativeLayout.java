package com.riseon.ads.admobnative;

// Value-for-value port of Core/Runtime/NativeLayout/NativeLayout.cs.
// Ordinals are the reference enums; no Android or advertising SDK dependencies.
public final class NativeLayout {
    public static final class NativeForm { public static final int Interstitial=0, EndCard=1, AppOpen=2, Collapsible=3, InFeed=4; }
    public static final class NativeControl { public static final int None=0, Timer=1, Close=2; }
    public static final class NativeArrangement { public static final int None=0, Side=1, Stack=2, Background=3; }
    public static final class NativeCreative { public static final int None=0, Media=1, Icon=2; }
    public static final class NativeListingStyle { public static final int None=0, Column=1, Rail=2, Row=3; }
    public static final class NativeTextRole { public static final int Headline=0, Advertiser=1, Body=2, Action=3; }
    public interface INativeTextMeasure {
        // lines is the count the whole text needs, independently of maxLines.
        double Height(int role, double size, String text, double width, int maxLines, int[] lines);
        double Width(int role, double size, String text);
    }
    public static final class NativeRect {
        public double X, Y, W, H;
        public NativeRect() {}
        public NativeRect(double x,double y,double w,double h) { X=x; Y=y; W=Math.max(0,w); H=Math.max(0,h); }
        public double Right() { return X+W; }
        public double Bottom() { return Y+H; }
        public boolean Empty() { return W<=0 || H<=0; }
        public NativeRect Inset(double left,double top,double right,double bottom) { return new NativeRect(X+left,Y+top,W-left-right,H-top-bottom); }
        public NativeRect Inset(double all) { return Inset(all,all,all,all); }
        public NativeRect Below(double y) { return Inset(0,Math.max(0,y-Y),0,0); }
        public NativeRect Intersect(NativeRect other) { double x=Math.max(X,other.X),y=Math.max(Y,other.Y); return new NativeRect(x,y,Math.min(Right(),other.Right())-x,Math.min(Bottom(),other.Bottom())-y); }
        public boolean Overlaps(NativeRect other) { return !Empty() && !other.Empty() && X<other.Right() && other.X<Right() && Y<other.Bottom() && other.Y<Bottom(); }
        public NativeRect Fit(double aspect) { double w=Math.min(W,H*aspect),h=w/aspect; return new NativeRect(X+(W-w)/2,Y+(H-h)/2,w,h); }
    }
    public static final class NativeLayoutInput {
        public int Form, Control;
        public double Width, Height, InsetLeft, InsetTop, InsetRight, InsetBottom, MediaAspect, IconAspect, ReturnWidth;
        public boolean ControlLeft, Video;
        public String Headline="", Advertiser="", Body="", Action="";
    }
    public static final class NativeLayoutResult {
        public boolean Renderable;
        public String Reason="";
        public int Arrangement, CreativeKind, ListingStyle;
        public double Radius;
        public NativeRect Frame = new NativeRect();
        public NativeRect Safe = new NativeRect();
        public NativeRect ReturnPill = new NativeRect();
        public NativeRect Media = new NativeRect();
        public NativeRect Creative = new NativeRect();
        public NativeRect Info = new NativeRect();
        public NativeRect Listing = new NativeRect();
        public NativeRect Icon = new NativeRect();
        public NativeRect Headline = new NativeRect();
        public NativeRect Advertiser = new NativeRect();
        public NativeRect Body = new NativeRect();
        public NativeRect Action = new NativeRect();
        public NativeRect Badge = new NativeRect();
        public NativeRect Choices = new NativeRect();
        public NativeRect Control = new NativeRect();
        public boolean HasReturnPill, HasMedia, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, Veil, HeadlineScroll, ActionScroll;
        public double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
        public int HeadlineLines, BodyLines;
    }
        // Kept value for value in the Java and Objective-C ports.
        public static final double MediaFloor = 120, CompactHeight = 120, Disc = 30, ControlInset = 8, MarkHeight = 18, BadgeWidth = 26,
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

        private static final class Recipe {
            public final double Radius, Pad, ActionGap, InfoMinWidth, CardMargin;
            public final int Sizes;
            public final boolean ReturnChrome, Background, FrameIsCard;

            public Recipe(double radius, double pad, double actionGap, int sizes, double infoMinWidth, double cardMargin, boolean returnChrome, boolean background, boolean frameIsCard) {
                Radius = radius; Pad = pad; ActionGap = actionGap; Sizes = sizes; InfoMinWidth = infoMinWidth;
                CardMargin = cardMargin; ReturnChrome = returnChrome; Background = background; FrameIsCard = frameIsCard;
            }
        }

        // Indexed by NativeForm.
        private static final Recipe[] recipes = {
            new Recipe(0, 24, 24, 0, 280, 0, false, false, false), // Interstitial
            new Recipe(0, 24, 24, 0, 280, 0, false, false, false), // EndCard
            new Recipe(16, 24, 24, 0, 280, 16, true, false, true), // AppOpen: rounded card under the return pill
            new Recipe(0, 12, 12, 1, 200, 0, false, true, true),    // Collapsible
            new Recipe(12, 12, 12, 1, 200, 0, false, true, true),   // InFeed
        };

        // Headline, advertiser, body, action text sizes for full screen, panel and compact row.
        private static final double[][] textSizes = { { 20, 14, 14, 16 }, { 16, 13, 13, 15 }, { 15, 12, 12, 14 }, { TextMin, TextMin, TextMin, TextMin } };

        public static NativeLayoutResult Layout(NativeLayoutInput input, INativeTextMeasure measure) {
            if (input == null) throw new IllegalArgumentException("input");
            if (measure == null) throw new IllegalArgumentException("measure");
            if (input.Form < 0 || input.Form >= recipes.length || !Positive(input.Width) || !Positive(input.Height)
                || !Size(input.InsetLeft) || !Size(input.InsetTop) || !Size(input.InsetRight) || !Size(input.InsetBottom)
                || !Size(input.MediaAspect) || !Size(input.IconAspect) || !Size(input.ReturnWidth)) {
                return Fail(new NativeLayoutResult(), "invalid-input");
            }

            if (input.Headline == null) input.Headline = ""; if (input.Advertiser == null) input.Advertiser = ""; if (input.Body == null) input.Body = ""; if (input.Action == null) input.Action = "";
            Recipe recipe = recipes[input.Form];
            NativeRect frame = new NativeRect(0, 0, input.Width, input.Height);
            NativeLayoutResult shell = new NativeLayoutResult();
            shell.Renderable = true; shell.Radius = recipe.Radius; shell.Frame = frame;
            shell.Safe = frame.Intersect(frame.Inset(input.InsetLeft, input.InsetTop, input.InsetRight, input.InsetBottom));
            if (shell.Safe.Empty()) return Fail(shell, "empty-safe-area");

            if (recipe.ReturnChrome) {
                // The pill grows from the screen edge; its content stays inside the safe area. The ad becomes a card below it.
                double width = Math.min(input.ReturnWidth + input.InsetRight, frame.W);
                shell.ReturnPill = new NativeRect(frame.Right() - width, shell.Safe.Y + ControlInset, width, ReturnHeight);
                shell.HasReturnPill = true;
                shell.Frame = shell.Safe = shell.Safe.Inset(recipe.CardMargin, shell.ReturnPill.Bottom() + recipe.CardMargin - shell.Safe.Y, recipe.CardMargin, recipe.CardMargin);
                if (shell.Safe.Empty()) return Fail(shell, "empty-card");
            }

            // Media first, at the recipe's text sizes and then at AdMob's own limits, so a shrinking frame never brings it back once dropped.
            // An ad without media shows its icon in the media's place; an image that fits nowhere is simply left out.
            // The icon stand-in takes the picture's place only where a picture would stand on its own, at the same floor; never as a backdrop.
            // It shows no more than copy with its icon does, so it only takes the recipe's sizes.
            // Kept without ?? so the ports read the same.
            NativeLayoutResult arranged = null;
            if (input.MediaAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative.Media, recipe.Sizes);
            if (arranged == null && input.MediaAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative.Media, 3);
            if (arranged == null && input.MediaAspect <= 0 && input.IconAspect > 0) arranged = Arrange(input, measure, recipe, shell, NativeCreative.Icon, recipe.Sizes);
            if (arranged == null && !input.Video) arranged = Plain(input, measure, recipe, shell, recipe.Sizes);
            if (arranged == null && !input.Video) arranged = Plain(input, measure, recipe, shell, 3);
            return arranged != null ? arranged : Fail(shell, input.Video ? "video-does-not-fit" : "listing-does-not-fit");
        }

        // One creative's arrangements: beside or above the info, then, for media, as a veiled background.
        private static NativeLayoutResult Arrange(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int kind, int sizes) {
            double aspect = kind == NativeCreative.Media ? input.MediaAspect : input.IconAspect;
            NativeLayoutResult best = Better(Split(input, measure, recipe, shell, sizes, kind, aspect, true), Split(input, measure, recipe, shell, sizes, kind, aspect, false), shell.Frame);
            if (best == null && kind == NativeCreative.Media && recipe.Background && !input.Video && shell.Safe.H >= CompactHeight) best = Background(input, measure, recipe, shell, sizes, aspect);
            return best;
        }

        private static NativeLayoutResult Split(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int sizes, int kind, double aspect, boolean side) {
            NativeRect frame = shell.Frame;
            NativeRect safe = shell.Safe;
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = side ? NativeArrangement.Side : NativeArrangement.Stack;
            result.CreativeKind = kind;
            result.HasMedia = true;

            if (side) {
                // The creative takes the whole height first; when the copy beside it does not fit, its column narrows to the widest
                // that leaves the copy room, found by halving down to the creative's floor, so a taller frame never loses what a shorter one had.
                double full = Math.min(safe.X - frame.X + safe.H * aspect, frame.W - recipe.InfoMinWidth);
                double least = safe.X - frame.X + MediaFloor * Math.max(1, aspect);
                NativeLayoutResult widest = Side(input, measure, recipe, shell, sizes, kind, aspect, full);
                if (widest != null || full < least) return widest;
                NativeLayoutResult narrow = Side(input, measure, recipe, shell, sizes, kind, aspect, least);
                if (narrow == null) return null;
                double lo = least, hi = full;
                while (hi - lo > 1) {
                    double mid = (lo + hi) / 2;
                    NativeLayoutResult beside = Side(input, measure, recipe, shell, sizes, kind, aspect, mid);
                    if (beside != null) { lo = mid; narrow = beside; } else hi = mid;
                }

                return narrow;
            }

            // Stacked: the control takes a frame corner; a blur strip keeps it off the creative when they would touch.
            double strip = 0;
            if (Controlled(input, result)) {
                result.Control = Corner(safe, input.ControlLeft);
                result.HasControl = true;
                if (new NativeRect(safe.X, safe.Y, safe.W, safe.W / aspect).Fit(aspect).Overlaps(Grow(result.Control, ControlInset))) strip = result.Control.Bottom() + ControlInset - safe.Y;
            }

            double listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, sizes, recipe.ActionGap, false) + 2 * recipe.Pad;
            // Full copy first; a creative that would fall under its floor tries again above a one-line headline.
            if (!Fits(new NativeRect(safe.X, safe.Y, safe.W, Math.max(0, safe.H - strip - listing)).Fit(aspect), MediaFloor))
                listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, sizes, recipe.ActionGap, true) + 2 * recipe.Pad;
            // The creative keeps its floor ahead of copy beyond that estimate; the listing then sheds into what is left.
            double available = safe.H - strip - listing;
            double height = Math.min(safe.W / aspect, Math.max(available, Math.max(MediaFloor, MediaFloor / aspect)));
            if (height <= 0) return null;
            // The listing first takes all spare height to keep as much copy as it can; what it leaves is shared,
            // half widening the blur around the creative, half staying around the listing.
            double mediaBottom = safe.Y + strip + height;
            if (!Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), sizes, recipe.ActionGap, false, true, 5)) return null;
            mediaBottom += (InfoArea(frame, safe, recipe.Pad, mediaBottom).H - result.Listing.H) / 2;
            result.Media = new NativeRect(frame.X, frame.Y, frame.W, mediaBottom - frame.Y);
            result.Info = new NativeRect(frame.X, mediaBottom, frame.W, frame.Bottom() - mediaBottom);
            result.Creative = Whole(new NativeRect(safe.X, safe.Y + strip, safe.W, mediaBottom - safe.Y - strip), aspect, recipe.Radius, frame);
            if (!Fits(result.Creative, MediaFloor)) return null;
            Marks(result, result.Creative, recipe.Radius, false, MarkHeight);
            return Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), sizes, recipe.ActionGap, false, true, 5) ? result : null;

        }

        private static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top) { return new NativeRect(frame.X, top, frame.W, frame.Bottom() - top).Intersect(safe).Inset(pad);
        }

        private static NativeLayoutResult Side(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int sizes, int kind, double aspect, double media) {
            NativeRect frame = shell.Frame;
            NativeRect safe = shell.Safe;
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = NativeArrangement.Side;
            result.CreativeKind = kind;
            result.HasMedia = true;
            result.Media = new NativeRect(frame.X, frame.Y, media, frame.H);
            result.Info = new NativeRect(frame.X + media, frame.Y, frame.W - media, frame.H);
            result.Creative = Whole(result.Media.Intersect(safe), aspect, recipe.Radius, frame);
            if (!Fits(result.Creative, MediaFloor)) return null;
            // The creative centres in the safe part of the column; the blur fills the whole column, insets included.
            Marks(result, result.Creative, recipe.Radius, false, MarkHeight);
            // The control takes the info region's top corner on its side.
            NativeRect area = result.Info.Intersect(safe);
            if (Controlled(input, result)) {
                result.Control = Corner(area, input.ControlLeft);
                result.HasControl = true;
                area = area.Below(result.Control.Bottom());
            }

            return Listing(input, measure, result, area.Inset(recipe.Pad), sizes, recipe.ActionGap, false, true, 5) ? result : null;
        }

        // Whole-frame image under a uniform veil; the image is the panel's background, so marks, control and copy sit as on a panel without one.
        private static NativeLayoutResult Background(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int sizes, double aspect) {
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = NativeArrangement.Background;
            result.CreativeKind = NativeCreative.Media;
            result.HasMedia = true;
            result.Veil = true;
            result.Media = result.Frame;
            result.Creative = Whole(result.Safe, aspect, recipe.Radius, result.Frame);
            if (!Fits(result.Creative, MediaFloor)) return null;
            NativeRect band = Corners(input, result, recipe.Radius, MarkHeight, MarkGap, Disc, false, true);
            if (result.HasControl && result.Control.Bottom() > result.Safe.Bottom()) return null;
            // AdMob keeps a close button off the ad's image and text: an image reaching either place of the control narrows evenly
            // to clear both, so it does not change when the timer gives way to close on the other side.
            if (result.HasControl) {
                NativeRect left = ControlRect(result, true, MarkGap, Disc, false), right = ControlRect(result, false, MarkGap, Disc, false);
                if (left.Overlaps(result.Creative) || right.Overlaps(result.Creative)) {
                    double clear = Math.max(left.Right() - result.Safe.X, result.Safe.Right() - right.X) + ControlInset;
                    result.Creative = Whole(result.Safe.Inset(clear, 0, clear, 0), aspect, recipe.Radius, result.Frame);
                    if (left.Overlaps(result.Creative) || right.Overlaps(result.Creative) || !Fits(result.Creative, MediaFloor)) return null;
                }
            }
            // The listing may cover at most half; beyond that the image is no longer what the viewer sees.
            return Place(input, measure, result, result.Safe.Inset(recipe.Pad), band, sizes, recipe.ActionGap, true, false, result.Safe.H / 2) ? result : null;
        }

        // No creative: a panel keeps the corners it has over a background image, with one row between them when compact;
        // a full screen centres the copy with the marks on its top corners, so nothing floats apart from it, and the control keeps the screen's corner.
        private static NativeLayoutResult Plain(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int sizes) {
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = NativeArrangement.None;
            result.Info = result.Frame;

            if (result.Safe.H < CompactHeight) {
                // One row; marks keep the top corners and the row passes between them.
                // Under the full column height the column shrinks evenly to its minimums, and the row's padding gives way to the CTA.
                // Below the stacked minimum the control stands beside its mark, and the row's text and CTA shrink to the row.
                double full = MarkHeight + MarkGap + Disc, shrink = Math.max(0, Math.min(1, (result.Safe.H - StackMin) / (full - StackMin)));
                double mark = MarkMin + (MarkHeight - MarkMin) * shrink, gap = MarkGapMin + (MarkGap - MarkGapMin) * shrink;
                boolean beside = result.Safe.H < StackMin;
                double disc = DiscMin + (Disc - DiscMin) * shrink;
                NativeRect band = Corners(input, result, recipe.Radius, mark, gap, disc, beside, recipe.Background);
                if (result.HasControl && result.Control.Bottom() > result.Safe.Bottom()) return null;
                if (beside || !result.HasControl) {
                    // Nothing stacks under the marks: they centre on the row like its content, and so does a control beside them.
                    double middle = result.Safe.Y + (result.Safe.H - mark) / 2;
                    result.Badge.Y = middle; result.Choices.Y = middle;
                    if (result.HasControl) result.Control.Y = middle;
                }
                double pad = Math.max(0, Math.min(ControlInset, (result.Safe.H - ActionMin) / 2));
                NativeRect safe = result.Safe.Inset(ControlInset, pad, ControlInset, pad);
                double left = Math.max(safe.X, band.X + gap), right = Math.min(safe.Right(), band.Right() - gap);
                NativeRect row = new NativeRect(left, safe.Y, right - left, safe.H);
                return Listing(input, measure, result, row, row.H < ActionMin || sizes == 3 ? 3 : 2, recipe.ActionGap, false, false, 5) ? result : null;
            }

            if (recipe.Background) {
                NativeRect corners = Corners(input, result, recipe.Radius, MarkHeight, MarkGap, Disc, false, true);
                if (result.HasControl && result.Control.Bottom() > result.Safe.Bottom()) return null;
                return Place(input, measure, result, result.Safe.Inset(recipe.Pad), corners, sizes, recipe.ActionGap, false, true, Double.MAX_VALUE) ? result : null;
            }

            NativeRect area = result.Safe.Inset(recipe.Pad);
            if (Controlled(input, result)) {
                result.Control = Corner(result.Safe, input.ControlLeft);
                result.HasControl = true;
                area = area.Below(result.Control.Bottom() + ControlInset);
            }

            // The listing is centred below a line for the marks, which centres the two together.
            double line = MarkHeight + MarkGap;
            if (!Listing(input, measure, result, area.Inset(0, line, 0, 0), sizes, recipe.ActionGap, false, true, 5)) return null;
            Marks(result, new NativeRect(result.Listing.X, result.Listing.Y - line, result.Listing.W, MarkHeight), recipe.Radius, false, MarkHeight);
            return result;
        }

        // The marks take the frame's top corners, and the control sits under the mark on its side, or beside it on a row too low to stack.
        // On a panel both corners keep the control's place and cut alike, so the control stands at one height on either side and nothing
        // moves when the timer gives way to close; a full screen leaves only what it shows. Returns the band between the corners.
        private static NativeRect Corners(NativeLayoutInput input, NativeLayoutResult result, double radius, double mark, double gap, double disc, boolean beside, boolean alike) {
            Marks(result, result.Frame, radius, false, mark);
            double left = result.Badge.Right(), right = result.Choices.X, foot = result.Badge.Bottom();
            if (Controlled(input, result)) {
                result.Control = ControlRect(result, input.ControlLeft, gap, disc, beside);
                result.HasControl = true;
                if (alike || input.ControlLeft) left = Math.max(left, ControlRect(result, true, gap, disc, beside).Right());
                if (alike || !input.ControlLeft) right = Math.min(right, ControlRect(result, false, gap, disc, beside).X);
                foot = Math.max(foot, result.Control.Bottom());
            }

            NativeRect safe = result.Safe;
            if (!alike) return new NativeRect(left, safe.Y, right - left, foot - safe.Y);
            double cut = Math.max(left - safe.X, safe.Right() - right);
            return new NativeRect(safe.X + cut, safe.Y, safe.W - 2 * cut, foot - safe.Y);
        }

        // The copy takes the whole width when, centred on the panel, it would stay clear of the corners; it then centres in what the
        // corners leave below them. Otherwise it centres between the corners down the whole height, and failing that takes the whole
        // width below them. Content comes before the place: each shed step tries every place before the next step drops more.
        private static boolean Place(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect inner, NativeRect band, int sizes, double actionGap, boolean over, boolean column, double most) {
            double top = Math.max(0, band.Bottom() + MarkGap - inner.Y);
            double left = Math.max(inner.X, band.X + MarkGap), right = Math.min(inner.Right(), band.Right() - MarkGap);
            NativeRect below = inner.Below(band.Bottom() + MarkGap);
            NativeRect between = new NativeRect(left, inner.Y, right - left, inner.H);
            for (int shed = 1; shed <= 5; shed++) {
                if (Fill(input, measure, result, inner.Inset(0, top, 0, top), below, sizes, actionGap, over, column, most, shed)
                    || Fill(input, measure, result, between, between, sizes, actionGap, over, column, most, shed)
                    || Fill(input, measure, result, below, below, sizes, actionGap, over, column, most, shed)) return true;
            }

            return false;
        }

        // A listing laid out in one area, no taller than most, then shown in the middle of another as laid out.
        private static boolean Fill(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, NativeRect show, int sizes, double actionGap, boolean over, boolean column, double most, int shed) {
            if (area.H > most) area = area.Inset(0, (area.H - most) / 2, 0, (area.H - most) / 2);
            if (!Listing(input, measure, result, area, sizes, actionGap, over, column, shed)) return false;
            double dy = show.Y + (show.H - result.Listing.H) / 2 - result.Listing.Y;
            result.Listing.Y += dy; result.Icon.Y += dy; result.Headline.Y += dy; result.Advertiser.Y += dy; result.Body.Y += dy; result.Action.Y += dy;
            return true;
        }

        // A card under the return pill leaves its way out to the pill, which shows the wait and then the way back.
        private static boolean Controlled(NativeLayoutInput input, NativeLayoutResult result) { return input.Control != NativeControl.None && !result.HasReturnPill; }

        private static NativeRect ControlRect(NativeLayoutResult result, boolean left, double gap, double disc, boolean beside) {
            NativeRect mark = left ? result.Badge : result.Choices;
            return beside
                ? new NativeRect(left ? mark.Right() + gap : mark.X - gap - disc, mark.Y, disc, disc)
                : new NativeRect(left ? mark.X : mark.Right() - disc, mark.Bottom() + gap, disc, disc);
        }

        /// <summary>Ad badge and AdChoices on the two top corners of one rectangle, clear of its rounded corners.</summary>
        private static void Marks(NativeLayoutResult result, NativeRect anchor, double radius, boolean anchorIsRounded, double height) {
            NativeRect frame = result.Frame;
            // A rect's corner needs the curve inset when it is rounded itself or sits in a rounded frame corner.
            double left = anchorIsRounded || Near(anchor.X, frame.X) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            double right = anchorIsRounded || Near(anchor.Right(), frame.Right()) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            NativeRect safe = result.Safe;
            double y = Math.max(anchor.Y + Math.max(left, right), safe.Y);
            double badge = BadgeWidth * height / MarkHeight, choices = ChoicesWidth * height / MarkHeight;
            result.Badge = new NativeRect(Math.max(anchor.X + left, safe.X), y, badge, height);
            result.Choices = new NativeRect(Math.min(anchor.Right() - right, safe.Right()) - choices, y, choices, height);
        }

        /// <summary>Smallest listing a stacked layout must keep: headline, advertiser and CTA as a column, rail or row, before body lines.
        /// Tight counts a one-line headline, the room a listing has once it sheds for its creative.</summary>
        private static double ListingHeight(NativeLayoutInput input, INativeTextMeasure measure, double width, int sizes, double actionGap, boolean tight) {
            boolean icon = input.IconAspect > 0;
            double action = input.Action.length() > 0 ? actionGap + ActionHeight : 0;
            double column = (icon ? IconColumn + 12 : 0) + Names(input, measure, sizes, width, tight ? 1 : 3) + action;
            double rail = Math.max(icon ? IconRail : 0, Names(input, measure, sizes, width - (icon ? IconRail + 12 : 0), tight ? 1 : 2)) + action;
            // A row puts the CTA inline: the shortest listing, when the names still get a usable width beside icon and CTA.
            double actionWidth = input.Action.length() > 0 ? Math.min(ActionMax, measure.Width(NativeTextRole.Action, textSizes[sizes][3], input.Action) + 2 * ActionPadding) + 8 : 0;
            double rowText = width - (icon ? IconRowMin + 8 : 0) - actionWidth;
            double row = rowText >= Math.min(120, width * .4)
                ? Math.max(Math.max(icon ? IconRowMin : 0, input.Action.length() > 0 ? ActionHeight : 0), Names(input, measure, sizes, rowText, tight ? 1 : 2))
                : Double.MAX_VALUE;
            return Math.min(column, Math.min(rail, row));

        }

        private static double Names(NativeLayoutInput input, INativeTextMeasure measure, int sizes, double width, int lines) { return measure.Height(NativeTextRole.Headline, textSizes[sizes][0], input.Headline, width, lines, new int[1])
                + (input.Advertiser.length() > 0 ? 4 + measure.Height(NativeTextRole.Advertiser, textSizes[sizes][1], input.Advertiser, width, 1, new int[1]) : 0);
        }

        // Changes style before dropping content: every allowed style is tried before the next shed step
        // (body lines, the wide CTA gap, the advertiser, CTA height, the second headline line). AdMob requires the icon when the ad
        // has one, so the icon shrinks instead of going.
        private static boolean Listing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, boolean bottom, boolean column, int shedMax) {
            if (area.Empty()) return false;
            int[] styles = bottom ? new int[] { NativeListingStyle.Row, NativeListingStyle.Rail }
                : column && sizes < 2 ? new int[] { NativeListingStyle.Column, NativeListingStyle.Rail, NativeListingStyle.Row }
                : new int[] { NativeListingStyle.Rail, NativeListingStyle.Row };
            // A one-row panel or cell (neither over an image nor a column) keeps one row.
            boolean rowOnly = !bottom && !column;
            for (int shed = bottom ? 1 : 0; shed <= shedMax; shed++) {
                for (int style : styles) {
                    if (rowOnly && style != NativeListingStyle.Row) continue;
                    if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, false, false)) return true;
                    // A row tries its smallest icon before giving up content: the names may need the width it frees.
                    if (style == NativeListingStyle.Row && TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, false)) return true;
                }
            }

            // Last, a row keeps every word by scrolling it: the headline first, then the CTA.
            if (sizes != 3 || shedMax < 5) return false;
            for (int shed = bottom ? 1 : 0; shed <= 5; shed++) {
                for (int style : styles) {
                    if (rowOnly && style != NativeListingStyle.Row) continue;
                    if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, true)) return true;
                }
            }

            return false;
        }

        private static boolean TryListing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, boolean bottom, int style, int shed, boolean smallIcon, boolean squeeze) {
            double headSize = textSizes[sizes][0], adSize = textSizes[sizes][1], bodySize = textSizes[sizes][2], actSize = textSizes[sizes][3];
            // The smallest sizes serve a row shorter than the CTA and icon floors; there the CTA and icon take the row's height.
            double actionMin = sizes == 3 ? Math.min(ActionMin, area.H) : ActionMin, iconMin = sizes == 3 ? Math.min(IconRowMin, area.H) : IconRowMin;
            boolean icon = input.IconAspect > 0, action = input.Action.length() > 0, advertiser = input.Advertiser.length() > 0 && shed < 3;
            double gap = shed >= 2 ? 8 : actionGap;
            double actionHeight = shed >= 4 ? Math.max(actionMin, Math.min(ActionHeight, area.H)) : ActionHeight;
            double actionFull = !action ? 0 : Math.min(ActionMax, measure.Width(NativeTextRole.Action, actSize, input.Action) + 2 * (sizes == 3 ? ActionPaddingMin : ActionPadding));
            double actionWidth = squeeze ? Math.min(actionFull, 2 * actionHeight) : actionFull;
            if (squeeze && style != NativeListingStyle.Row) return false;
            if (action && (actionWidth > area.W || actionHeight > area.H)) return false;

            // A row icon shrinks before the names lose their width, down to IconRowMin; only below that does the icon go.
            double iconSize = !icon ? 0
                : style == NativeListingStyle.Column ? IconColumn
                : style == NativeListingStyle.Rail ? IconRail
                : smallIcon ? iconMin
                : Math.max(iconMin, Math.floor(Math.min(Math.min(IconColumn, area.H), area.W - (action ? actionWidth + 8 : 0) - Math.min(120, area.W * .4) - 8)));
            if (iconSize > area.H || iconSize > area.W) return false;
            double textX = style == NativeListingStyle.Column ? area.X : area.X + (iconSize > 0 ? iconSize + (style == NativeListingStyle.Rail ? 12 : 8) : 0);
            // Headline wraps to three lines in a column, two elsewhere, one as the last resort; the platform ends the last kept line with an ellipsis.
            int headMax = shed >= 5 ? 1 : style == NativeListingStyle.Column ? 3 : 2;
            // AdMob forbids truncating the headline within its first 25 characters.
            String kept = input.Headline.length() > HeadlineKept ? input.Headline.substring(0, (int)HeadlineKept) + "\u2026" : input.Headline;
            // Squeezed, the headline takes one scrolling line and narrows to its floor before the CTA does; the CTA then narrows to twice its height.
            boolean headScroll = false;
            if (squeeze) {
                headMax = 1;
                double room = area.Right() - textX - (action ? 8 : 0);
                double line = measure.Width(NativeTextRole.Headline, headSize, input.Headline), need = Math.min(HeadlineScrollMin, line);
                if (action) actionWidth = Math.max(actionWidth, Math.min(actionFull, room - need));
                if (room - actionWidth < need) return false;
                headScroll = line > room - actionWidth + .5;
            }
            double textW = area.Right() - textX - (style == NativeListingStyle.Row && action ? actionWidth + 8 : 0);
            if (textW <= 0 || sizes != 3 && textW < Math.min(120, area.W * .4)) return false;

            int[] headLines = new int[1];
            double head = measure.Height(NativeTextRole.Headline, headSize, input.Headline, textW, headMax, headLines);
            int[] keptLines = new int[1];
            measure.Height(NativeTextRole.Headline, headSize, kept, textW, 0, keptLines);
            if (!squeeze && keptLines[0] > headMax) return false;
            double ad = advertiser ? measure.Height(NativeTextRole.Advertiser, adSize, input.Advertiser, textW, 1, new int[1]) : 0;
            double names = head + (ad > 0 ? 4 + ad : 0);
            double block = style == NativeListingStyle.Column ? (iconSize > 0 ? iconSize + 12 : 0) + names : style == NativeListingStyle.Rail ? Math.max(names, iconSize) : Math.max(Math.max(names, iconSize), action ? actionHeight : 0);
            double tail = style != NativeListingStyle.Row && action ? gap + actionHeight : 0;

            // Body takes the whole lines that fit in the height left over.
            double bodyW = style == NativeListingStyle.Column ? area.W : style == NativeListingStyle.Rail ? area.W : 0;
            int bodyLines = 0;
            double body = 0;
            if (bodyW > 0 && shed < 1 && input.Body.length() > 0) {
                int[] lines = new int[1];
                double full = measure.Height(NativeTextRole.Body, bodySize, input.Body, bodyW, 0, lines);
                double line = lines[0] > 0 ? full / lines[0] : 0;
                bodyLines = line > 0 ? Math.min(lines[0], (int)Math.floor((area.H - block - tail - 8) / line)) : 0;
                if (bodyLines > 0) body = measure.Height(NativeTextRole.Body, bodySize, input.Body, bodyW, bodyLines, new int[1]);
            }

            double height = block + (body > 0 ? 8 + body : 0) + tail;
            if (height > area.H + .001) return false;
            double y = bottom ? area.Bottom() - height : area.Y + (area.H - height) / 2;

            result.ListingStyle = style;
            result.HeadlineSize = headSize; result.AdvertiserSize = adSize; result.BodySize = bodySize; result.ActionSize = actSize;
            result.HeadlineLines = Math.min(headLines[0], headMax);
            result.BodyLines = body > 0 ? bodyLines : 0;
            result.Listing = new NativeRect(area.X, y, area.W, height);
            result.HasIcon = iconSize > 0;
            result.HasHeadline = head > 0;
            result.HasAdvertiser = ad > 0;
            result.HasBody = body > 0;
            result.HasAction = action;
            result.HeadlineScroll = headScroll;
            result.ActionScroll = action && actionWidth < actionFull - .5;

            if (style == NativeListingStyle.Column) {
                double cy = y;
                if (iconSize > 0) { result.Icon = new NativeRect(area.X + (area.W - iconSize) / 2, cy, iconSize, iconSize); cy += iconSize + 12; }
                result.Headline = new NativeRect(area.X, cy, area.W, head); cy += head;
                if (ad > 0) { result.Advertiser = new NativeRect(area.X, cy + 4, area.W, ad); cy += 4 + ad; }
                if (body > 0) { result.Body = new NativeRect(area.X, cy + 8, area.W, body); cy += 8 + body; }
                if (action) result.Action = new NativeRect(area.X + (area.W - Math.min(area.W, ActionMax)) / 2, cy + gap, Math.min(area.W, ActionMax), actionHeight);
                return true;
            }

            // Rail and row: icon left, names beside it centred on the block; a row ends with an inline CTA.
            double namesY = y + (block - names) / 2;
            if (iconSize > 0) result.Icon = new NativeRect(area.X, y + (block - iconSize) / 2, iconSize, iconSize);
            result.Headline = new NativeRect(textX, namesY, textW, head);
            if (ad > 0) result.Advertiser = new NativeRect(textX, namesY + head + 4, textW, ad);
            if (style == NativeListingStyle.Row) {
                if (action) result.Action = new NativeRect(area.Right() - actionWidth, y + (block - actionHeight) / 2, actionWidth, actionHeight);
                return true;
            }

            double by = y + block;
            if (body > 0) { result.Body = new NativeRect(area.X, by + 8, bodyW, body); by += 8 + body; }
            if (action) result.Action = new NativeRect(area.X, by + gap, Math.min(area.W, ActionMax), actionHeight);
            return true;
        }

        private static NativeLayoutResult Better(NativeLayoutResult side, NativeLayoutResult stack, NativeRect frame) {
            if (side == null) return stack;
            if (stack == null) return side;
            // The arrangement that follows the frame's orientation wins unless the other shows a clearly larger creative,
            // so the same ad keeps one arrangement whether or not a control takes a corner.
            double a = side.Creative.W * side.Creative.H, b = stack.Creative.W * stack.Creative.H;
            return frame.H > frame.W ? a > b * ArrangementBias ? side : stack : b > a * ArrangementBias ? stack : side;
        }

        private static NativeRect Corner(NativeRect area, boolean left) { return new NativeRect(left ? area.X + ControlInset : area.Right() - ControlInset - Disc, area.Y + ControlInset, Disc, Disc); }


        private static boolean Fits(NativeRect creative, double floor) { return creative.W >= floor - .001 && creative.H >= floor - .001; }

        private static boolean Positive(double v) { return v > 0 && !Double.isInfinite(v); }

        private static boolean Size(double v) { return v >= 0 && !Double.isInfinite(v); }

        private static NativeRect Grow(NativeRect r, double by) { return r.Inset(-by); }

        private static boolean Near(double a, double b) { return Math.abs(a - b) < .5; }

        private static double CurveInset(double radius) { return Math.ceil(.293 * radius); }


        // A sharp creative is never clipped by the frame's rounding. When a fitted corner falls outside a curve,
        // every side of the region keeps at least the curve inset from the frame, which clears all four curves,
        // and the blur fills the corners.
        private static NativeRect Whole(NativeRect region, double aspect, double radius, NativeRect frame) {
            NativeRect fit = region.Fit(aspect);
            if (!Cut(fit.X - frame.X, fit.Y - frame.Y, radius) && !Cut(frame.Right() - fit.Right(), fit.Y - frame.Y, radius)
                && !Cut(fit.X - frame.X, frame.Bottom() - fit.Bottom(), radius) && !Cut(frame.Right() - fit.Right(), frame.Bottom() - fit.Bottom(), radius)) return fit;
            double c = CurveInset(radius);
            return region.Inset(Math.max(0, c - (region.X - frame.X)), Math.max(0, c - (region.Y - frame.Y)),
                Math.max(0, c - (frame.Right() - region.Right())), Math.max(0, c - (frame.Bottom() - region.Bottom()))).Fit(aspect);
        }

        // A corner this far from the two sides of a frame corner rounded by r falls outside its curve.
        private static boolean Cut(double dx, double dy, double r) { return dx < r && dy < r && (r - dx) * (r - dx) + (r - dy) * (r - dy) > r * r + .001; }

        private static NativeLayoutResult Fail(NativeLayoutResult result, String reason) {
            result.Renderable = false;
            result.Reason = reason;
            return result;
        }

        private static NativeLayoutResult Clone(NativeLayoutResult shell) {
            NativeLayoutResult result = new NativeLayoutResult();
            result.Renderable = true; result.Frame = shell.Frame; result.Safe = shell.Safe; result.Radius = shell.Radius;
            result.ReturnPill = shell.ReturnPill; result.HasReturnPill = shell.HasReturnPill;
            return result;
        }
}
