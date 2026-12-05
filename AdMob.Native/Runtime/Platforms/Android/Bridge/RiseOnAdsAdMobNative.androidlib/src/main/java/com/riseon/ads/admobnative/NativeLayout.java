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
        public NativeRect Tab = new NativeRect();
        public boolean HasReturnPill, HasMedia, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, HasTab, Veil;
        public double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
        public int HeadlineLines, BodyLines;
    }
        // Kept value for value in the Java and Objective-C ports.
        public static final double MediaFloor = 120, IconFloor = 72, CompactHeight = 120, Disc = 30, ControlInset = 8, MarkHeight = 18, BadgeWidth = 26,
            ChoicesWidth = 18, MarkGap = 4, TabWidth = 46, TabHeight = 40, ReturnHeight = 48, IconColumn = 56,
            IconRail = 40, IconRowMin = 32, ActionMax = 360, ActionPadding = 24, ActionHeight = 48, ActionMin = 32, ArrangementBias = 1.2;

        private static final class Recipe {
            public final double Radius, Pad, ActionGap, InfoMinWidth, CardMargin;
            public final int Sizes;
            public final boolean Tab, ReturnChrome, Background, FrameIsCard;

            public Recipe(double radius, double pad, double actionGap, int sizes, double infoMinWidth, double cardMargin, boolean tab, boolean returnChrome, boolean background, boolean frameIsCard) {
                Radius = radius; Pad = pad; ActionGap = actionGap; Sizes = sizes; InfoMinWidth = infoMinWidth;
                CardMargin = cardMargin; Tab = tab; ReturnChrome = returnChrome; Background = background; FrameIsCard = frameIsCard;
            }
        }

        // Indexed by NativeForm.
        private static final Recipe[] recipes = {
            new Recipe(0, 24, 24, 0, 280, 0, false, false, false, false), // Interstitial
            new Recipe(0, 24, 24, 0, 280, 0, false, false, false, false), // EndCard
            new Recipe(16, 24, 24, 0, 280, 16, false, true, false, true), // AppOpen: rounded card under the return pill
            new Recipe(0, 12, 12, 1, 200, 0, true, false, true, true),    // Collapsible
            new Recipe(12, 12, 12, 1, 200, 0, false, false, true, true),   // InFeed
        };

        // Headline, advertiser, body, action text sizes for full screen, panel and compact row.
        private static final double[][] textSizes = { { 20, 14, 14, 16 }, { 16, 13, 13, 15 }, { 15, 12, 12, 14 } };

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

            // Creative fallbacks in order: media beside or above the info, media as a veiled background,
            // the icon standing in for media, then copy alone. Video has no fallback.
            if (input.MediaAspect > 0) {
                NativeLayoutResult best = Better(Split(input, measure, recipe, shell, NativeCreative.Media, input.MediaAspect, true), Split(input, measure, recipe, shell, NativeCreative.Media, input.MediaAspect, false), shell.Frame);
                if (best == null && recipe.Background && !input.Video && shell.Safe.H >= CompactHeight) best = Background(input, measure, recipe, shell, input.MediaAspect);
                if (best != null) return best;
            }

            if (input.Video) return Fail(shell, "video-does-not-fit");
            if (input.IconAspect > 0) {
                NativeLayoutResult best = Better(Split(input, measure, recipe, shell, NativeCreative.Icon, input.IconAspect, true), Split(input, measure, recipe, shell, NativeCreative.Icon, input.IconAspect, false), shell.Frame);
                if (best != null) return best;
            }

            NativeLayoutResult plain = Plain(input, measure, recipe, shell);
            return plain != null ? plain : Fail(shell, "listing-does-not-fit");
        }

        // Media region beside or above the info region. Media is flush with the frame; only the info region is padded.
        private static NativeLayoutResult Split(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, int kind, double aspect, boolean side) {
            NativeRect frame = shell.Frame;
            NativeRect safe = shell.Safe;
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = side ? NativeArrangement.Side : NativeArrangement.Stack;
            result.CreativeKind = kind;
            result.HasMedia = true;

            if (side) {
                double media = Math.min(safe.X - frame.X + safe.H * aspect, frame.W - recipe.InfoMinWidth);
                if (media <= 0) return null;
                result.Media = new NativeRect(frame.X, frame.Y, media, frame.H);
                result.Info = new NativeRect(frame.X + media, frame.Y, frame.W - media, frame.H);
                result.Creative = Whole(result.Media.Intersect(safe), aspect, recipe.Radius, frame);
                if (!Fits(result.Creative, kind == NativeCreative.Icon ? IconFloor : MediaFloor)) return null;
                Marks(result, result.Creative, recipe.Radius, false);
                // The control takes the info region's top corner on its side.
                NativeRect area = result.Info.Intersect(safe);
                if (input.Control != NativeControl.None) {
                    result.Control = Corner(area, input.ControlLeft);
                    result.HasControl = true;
                    area = area.Below(result.Control.Bottom());
                }

                return Listing(input, measure, result, area.Inset(recipe.Pad), recipe.Sizes, recipe.ActionGap, false, true, false) ? result : null;
            }

            // Stacked: the control takes a frame corner; a blur strip keeps it off the creative when they would touch.
            double strip = 0;
            if (input.Control != NativeControl.None) {
                result.Control = Corner(safe, input.ControlLeft);
                result.HasControl = true;
                if (new NativeRect(safe.X, safe.Y, safe.W, safe.W / aspect).Fit(aspect).Overlaps(Grow(result.Control, ControlInset))) strip = result.Control.Bottom() + ControlInset - safe.Y;
            }

            double listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, recipe.Sizes, recipe.ActionGap, false) + 2 * recipe.Pad;
            // Full copy first; a creative that would fall under its floor tries again above a one-line headline.
            if (!Fits(new NativeRect(safe.X, safe.Y, safe.W, Math.max(0, safe.H - strip - listing)).Fit(aspect), kind == NativeCreative.Icon ? IconFloor : MediaFloor))
                listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, recipe.Sizes, recipe.ActionGap, true) + 2 * recipe.Pad;
            double available = safe.H - strip - listing;
            double height = Math.min(safe.W / aspect, available);
            if (height <= 0) return null;
            // The listing first takes all spare height to keep as much copy as it can; what it leaves is shared,
            // half widening the blur around the creative, half staying around the listing.
            double mediaBottom = safe.Y + strip + height;
            if (!Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true, false)) return null;
            mediaBottom += (InfoArea(frame, safe, recipe.Pad, mediaBottom).H - result.Listing.H) / 2;
            result.Media = new NativeRect(frame.X, frame.Y, frame.W, mediaBottom - frame.Y);
            result.Info = new NativeRect(frame.X, mediaBottom, frame.W, frame.Bottom() - mediaBottom);
            result.Creative = Whole(new NativeRect(safe.X, safe.Y + strip, safe.W, mediaBottom - safe.Y - strip), aspect, recipe.Radius, frame);
            if (!Fits(result.Creative, kind == NativeCreative.Icon ? IconFloor : MediaFloor)) return null;
            Marks(result, result.Creative, recipe.Radius, false);
            return Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true, false) ? result : null;

        }

        private static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top) { return new NativeRect(frame.X, top, frame.W, frame.Bottom() - top).Intersect(safe).Inset(pad);
        }

        // Whole-frame image under a uniform veil, listing at the bottom; marks take the sharp image's corners, as in every arrangement.
        private static NativeLayoutResult Background(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, double aspect) {
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = NativeArrangement.Background;
            result.CreativeKind = NativeCreative.Media;
            result.HasMedia = true;
            result.Veil = true;
            result.Media = result.Frame;
            if (!PlaceControl(input, recipe, result)) return null;
            result.Creative = Whole(result.Safe, aspect, recipe.Radius, result.Frame);
            if (!Fits(result.Creative, MediaFloor)) return null;
            Marks(result, result.Creative, recipe.Radius, false);
            NativeRect area = result.Safe.Inset(recipe.Pad).Below(result.Badge.Bottom() + MarkGap);
            // The listing may cover at most the lower half; beyond that the image is no longer what the viewer sees.
            return Listing(input, measure, result, area, recipe.Sizes, recipe.ActionGap, true, false, false) && result.Listing.H <= result.Safe.H / 2 ? result : null;
        }

        // No creative: one row on compact frames; elsewhere the copy is centred with the marks on its top corners,
        // so nothing floats apart from it, and the control keeps the container's corner.
        private static NativeLayoutResult Plain(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell) {
            NativeLayoutResult result = Clone(shell);
            result.Arrangement = NativeArrangement.None;
            result.Info = result.Frame;

            if (result.Safe.H < CompactHeight) {
                // One row; marks keep the top corners and the row passes between them.
                Marks(result, result.Frame, recipe.Radius, false);
                NativeRect safe = result.Safe.Inset(ControlInset);
                double left = Math.max(safe.X, result.Badge.Right() + MarkGap);
                NativeRect row = new NativeRect(left, safe.Y, Math.min(safe.Right(), result.Choices.X - MarkGap) - left, safe.H);
                if (!PlaceControl(input, recipe, result)) return null;
                return Listing(input, measure, result, row, 2, recipe.ActionGap, false, false, true) ? result : null;
            }

            NativeRect area = result.Safe.Inset(recipe.Pad);
            if (input.Control != NativeControl.None) {
                result.Control = Corner(result.Safe, input.ControlLeft);
                result.HasControl = true;
                area = area.Below(result.Control.Bottom() + ControlInset);
            }

            // The listing is centred below a line for the marks, which centres the two together.
            double line = MarkHeight + MarkGap;
            if (!Listing(input, measure, result, area.Inset(0, line, 0, 0), recipe.Sizes, recipe.ActionGap, false, true, true)) return null;
            Marks(result, new NativeRect(result.Listing.X, result.Listing.Y - line, result.Listing.W, MarkHeight), recipe.Radius, false);
            return result;
        }

        // Without a free corner (a one-row panel, an image filling the frame) the control rides a tab above the panel's top edge at its safe end.
        private static boolean PlaceControl(NativeLayoutInput input, Recipe recipe, NativeLayoutResult result) {
            if (input.Control == NativeControl.None) return true;
            if (!recipe.Tab) return false;
            double x = input.ControlLeft ? result.Safe.X : result.Safe.Right() - TabWidth;
            result.Tab = new NativeRect(x, result.Frame.Y - TabHeight, TabWidth, TabHeight);
            result.HasTab = true;
            result.Control = new NativeRect(x + (TabWidth - Disc) / 2, result.Tab.Y + (TabHeight - Disc) / 2, Disc, Disc);
            result.HasControl = true;
            return true;
        }

        /// <summary>Ad badge and AdChoices on the two top corners of one rectangle, clear of its rounded corners.</summary>
        private static void Marks(NativeLayoutResult result, NativeRect anchor, double radius, boolean anchorIsRounded) {
            NativeRect frame = result.Frame;
            // A rect's corner needs the curve inset when it is rounded itself or sits in a rounded frame corner.
            double left = anchorIsRounded || Near(anchor.X, frame.X) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            double right = anchorIsRounded || Near(anchor.Right(), frame.Right()) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            NativeRect safe = result.Safe;
            double y = Math.max(anchor.Y + Math.max(left, right), safe.Y);
            result.Badge = new NativeRect(Math.max(anchor.X + left, safe.X), y, BadgeWidth, MarkHeight);
            result.Choices = new NativeRect(Math.min(anchor.Right() - right, safe.Right()) - ChoicesWidth, y, ChoicesWidth, MarkHeight);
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
        // (body lines, the wide CTA gap, the advertiser, CTA height, the second headline line). Without a creative a listing
        // that cannot fit its identity icon at all is laid out again without it, so a tight slot still shows the ad;
        // beside a stand-in the icon stays, the stand-in never replaces it.
        private static boolean Listing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, boolean bottom, boolean column, boolean iconOptional) {
            if (area.Empty()) return false;
            int[] styles = bottom ? new int[] { NativeListingStyle.Row, NativeListingStyle.Rail }
                : column && sizes < 2 ? new int[] { NativeListingStyle.Column, NativeListingStyle.Rail, NativeListingStyle.Row }
                : new int[] { NativeListingStyle.Rail, NativeListingStyle.Row };
            // A listing over the veiled image is the most compact one and never carries body lines, so the image stays visible.
            for (int pass = 0; pass < (iconOptional && input.IconAspect > 0 ? 2 : 1); pass++) {
                for (int shed = bottom ? 1 : 0; shed <= 5; shed++) {
                    for (int style : styles) {
                        if (sizes == 2 && style != NativeListingStyle.Row) continue;
                        if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, pass == 0, false)) return true;
                        // A row tries its smallest icon before giving up content: the names may need the width it frees.
                        if (style == NativeListingStyle.Row && pass == 0 && TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, true)) return true;
                    }
                }
            }

            return false;
        }

        private static boolean TryListing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, boolean bottom, int style, int shed, boolean withIcon, boolean smallIcon) {
            double headSize = textSizes[sizes][0], adSize = textSizes[sizes][1], bodySize = textSizes[sizes][2], actSize = textSizes[sizes][3];
            boolean icon = withIcon && input.IconAspect > 0, action = input.Action.length() > 0, advertiser = input.Advertiser.length() > 0 && shed < 3;
            double gap = shed >= 2 ? 8 : actionGap;
            double actionHeight = shed >= 4 ? Math.max(ActionMin, Math.min(ActionHeight, area.H)) : ActionHeight;
            double actionWidth = action ? Math.min(ActionMax, measure.Width(NativeTextRole.Action, actSize, input.Action) + 2 * ActionPadding) : 0;
            if (actionWidth > area.W || actionHeight > area.H) return false;

            // A row icon shrinks before the names lose their width, down to IconRowMin; only below that does the icon go.
            double iconSize = !icon ? 0
                : style == NativeListingStyle.Column ? IconColumn
                : style == NativeListingStyle.Rail ? IconRail
                : smallIcon ? IconRowMin
                : Math.max(IconRowMin, Math.floor(Math.min(Math.min(IconColumn, area.H), area.W - (action ? actionWidth + 8 : 0) - Math.min(120, area.W * .4) - 8)));
            if (iconSize > area.H) return false;
            double textX = style == NativeListingStyle.Column ? area.X : area.X + (iconSize > 0 ? iconSize + (style == NativeListingStyle.Rail ? 12 : 8) : 0);
            double textW = area.Right() - textX - (style == NativeListingStyle.Row && action ? actionWidth + 8 : 0);
            if (textW < Math.min(120, area.W * .4)) return false;

            // Headline wraps to three lines in a column, two elsewhere, one as the last resort; the platform ends the last kept line with an ellipsis.
            int headMax = shed >= 5 ? 1 : style == NativeListingStyle.Column ? 3 : 2;
            int[] headLines = new int[1];
            double head = measure.Height(NativeTextRole.Headline, headSize, input.Headline, textW, headMax, headLines);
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

        private static NativeRect Grow(NativeRect r, double by) { return r.Inset(-by); }

        private static boolean Fits(NativeRect creative, double floor) { return creative.W >= floor - .001 && creative.H >= floor - .001; }

        private static boolean Positive(double v) { return v > 0 && !Double.isInfinite(v); }

        private static boolean Size(double v) { return v >= 0 && !Double.isInfinite(v); }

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
