using System;

namespace RiseOn.Ads {
    internal enum NativeForm { Interstitial, EndCard, AppOpen, Collapsible, InFeed }

    internal enum NativeControl { None, Timer, Close }

    internal enum NativeArrangement { None, Side, Stack, Background }

    internal enum NativeCreative { None, Media, Icon }

    internal enum NativeListingStyle { None, Column, Rail, Row }

    internal enum NativeTextRole { Headline, Advertiser, Body, Action }

    /// <summary>Platform text metrics. Each platform measures with its real font; tests share one fixed measure.</summary>
    internal interface INativeTextMeasure {
        /// <summary>Height of <paramref name="text"/> wrapped to <paramref name="width"/>, in at most <paramref name="maxLines"/> whole lines (0 = no limit). <paramref name="lines"/> is the count the whole text needs.</summary>
        double Height(NativeTextRole role, double size, string text, double width, int maxLines, out int lines);

        double Width(NativeTextRole role, double size, string text);
    }

    internal struct NativeRect {
        public double X, Y, W, H;

        public NativeRect(double x, double y, double w, double h) {
            X = x; Y = y; W = Math.Max(0, w); H = Math.Max(0, h);
        }

        public double Right => X + W;
        public double Bottom => Y + H;
        public bool Empty => W <= 0 || H <= 0;

        public NativeRect Inset(double left, double top, double right, double bottom) => new(X + left, Y + top, W - left - right, H - top - bottom);
        public NativeRect Inset(double all) => Inset(all, all, all, all);
        public NativeRect Below(double y) => Inset(0, Math.Max(0, y - Y), 0, 0);

        public NativeRect Intersect(NativeRect other) {
            double x = Math.Max(X, other.X), y = Math.Max(Y, other.Y);
            return new NativeRect(x, y, Math.Min(Right, other.Right) - x, Math.Min(Bottom, other.Bottom) - y);
        }

        public bool Overlaps(NativeRect other) => !Empty && !other.Empty && X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

        /// <summary>Largest rect of <paramref name="aspect"/> (width / height) centred in this one.</summary>
        public NativeRect Fit(double aspect) {
            double w = Math.Min(W, H * aspect), h = w / aspect;
            return new NativeRect(X + (W - w) / 2, Y + (H - h) / 2, w, h);
        }
    }

    internal sealed class NativeLayoutInput {
        public NativeForm Form;
        /// <summary>Frame size and the device insets inside it, in dp (Android) or pt (iOS, Editor).</summary>
        public double Width, Height, InsetLeft, InsetTop, InsetRight, InsetBottom;
        public NativeControl Control;
        public bool ControlLeft;
        /// <summary>Main image or video width / height; 0 when the ad has none.</summary>
        public double MediaAspect;
        public bool Video;
        /// <summary>Icon width / height; 0 when the ad has none.</summary>
        public double IconAspect;
        public string Headline = "", Advertiser = "", Body = "", Action = "";
        /// <summary>App-open return pill content width, measured by the platform (app icon, name, label, chevron, padding).</summary>
        public double ReturnWidth;
    }

    internal sealed class NativeLayoutResult {
        public bool Renderable;
        public string Reason = "";
        public NativeArrangement Arrangement;
        public NativeCreative CreativeKind;
        public NativeListingStyle ListingStyle;
        /// <summary>Corner radius of <see cref="Frame"/>.</summary>
        public double Radius;
        /// <summary>Media is the blurred backdrop region; Creative is the sharp image, video or icon stand-in inside it.</summary>
        public NativeRect Frame, Safe, ReturnPill, Media, Creative, Info, Listing, Icon, Headline, Advertiser, Body, Action, Badge, Choices, Control, Tab;
        public bool HasReturnPill, HasMedia, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, HasTab, Veil;
        public double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
        public int HeadlineLines, BodyLines;
    }

    /// <summary>
    /// Geometry of every RiseOn native ad form; device views and Editor previews only apply its rects.<br/>
    /// One pipeline for all forms: frame → media/info split → creative fit → marks → control → listing.
    /// A form differs from another only by its recipe row.
    /// </summary>
    internal static class NativeLayout {
        // Kept value for value in the Java and Objective-C ports.
        public const double MediaFloor = 120, IconFloor = 72, CompactHeight = 120, Disc = 30, ControlInset = 8, MarkHeight = 18, BadgeWidth = 26,
            ChoicesWidth = 18, MarkGap = 4, TabWidth = 46, TabHeight = 40, ReturnHeight = 48, IconColumn = 56,
            IconRail = 40, IconRowMin = 32, ActionMax = 360, ActionPadding = 24, ActionHeight = 48, ActionMin = 32, ArrangementBias = 1.2;

        private readonly struct Recipe {
            public readonly double Radius, Pad, ActionGap, InfoMinWidth, CardMargin;
            public readonly int Sizes;
            public readonly bool Tab, ReturnChrome, Background, FrameIsCard;

            public Recipe(double radius, double pad, double actionGap, int sizes, double infoMinWidth, double cardMargin, bool tab, bool returnChrome, bool background, bool frameIsCard) {
                Radius = radius; Pad = pad; ActionGap = actionGap; Sizes = sizes; InfoMinWidth = infoMinWidth;
                CardMargin = cardMargin; Tab = tab; ReturnChrome = returnChrome; Background = background; FrameIsCard = frameIsCard;
            }
        }

        // Indexed by NativeForm.
        private static readonly Recipe[] recipes = {
            new(0, 24, 24, 0, 280, 0, false, false, false, false), // Interstitial
            new(0, 24, 24, 0, 280, 0, false, false, false, false), // EndCard
            new(16, 24, 24, 0, 280, 16, false, true, false, true), // AppOpen: rounded card under the return pill
            new(0, 12, 12, 1, 200, 0, true, false, true, true),    // Collapsible
            new(12, 12, 12, 1, 200, 0, false, false, true, true)   // InFeed
        };

        // Headline, advertiser, body, action text sizes for full screen, panel and compact row.
        private static readonly double[,] textSizes = { { 20, 14, 14, 16 }, { 16, 13, 13, 15 }, { 15, 12, 12, 14 } };

        public static NativeLayoutResult Layout(NativeLayoutInput input, INativeTextMeasure measure) {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (measure == null) throw new ArgumentNullException(nameof(measure));
            if ((int)input.Form < 0 || (int)input.Form >= recipes.Length || !Positive(input.Width) || !Positive(input.Height)
                || !Size(input.InsetLeft) || !Size(input.InsetTop) || !Size(input.InsetRight) || !Size(input.InsetBottom)
                || !Size(input.MediaAspect) || !Size(input.IconAspect) || !Size(input.ReturnWidth)) {
                return Fail(new NativeLayoutResult(), "invalid-input");
            }

            input.Headline ??= ""; input.Advertiser ??= ""; input.Body ??= ""; input.Action ??= "";
            var recipe = recipes[(int)input.Form];
            var frame = new NativeRect(0, 0, input.Width, input.Height);
            var shell = new NativeLayoutResult {
                Renderable = true, Radius = recipe.Radius, Frame = frame,
                Safe = frame.Intersect(frame.Inset(input.InsetLeft, input.InsetTop, input.InsetRight, input.InsetBottom))
            };
            if (shell.Safe.Empty) return Fail(shell, "empty-safe-area");

            if (recipe.ReturnChrome) {
                // The pill grows from the screen edge; its content stays inside the safe area. The ad becomes a card below it.
                double width = Math.Min(input.ReturnWidth + input.InsetRight, frame.W);
                shell.ReturnPill = new NativeRect(frame.Right - width, shell.Safe.Y + ControlInset, width, ReturnHeight);
                shell.HasReturnPill = true;
                shell.Frame = shell.Safe = shell.Safe.Inset(recipe.CardMargin, shell.ReturnPill.Bottom + recipe.CardMargin - shell.Safe.Y, recipe.CardMargin, recipe.CardMargin);
                if (shell.Safe.Empty) return Fail(shell, "empty-card");
            }

            // Creative fallbacks in order: media beside or above the info, media as a veiled background,
            // the icon standing in for media, then copy alone. Video has no fallback.
            if (input.MediaAspect > 0) {
                var best = Better(Split(input, measure, recipe, shell, NativeCreative.Media, input.MediaAspect, true), Split(input, measure, recipe, shell, NativeCreative.Media, input.MediaAspect, false), shell.Frame);
                if (best == null && recipe.Background && !input.Video && shell.Safe.H >= CompactHeight) best = Background(input, measure, recipe, shell, input.MediaAspect);
                if (best != null) return best;
            }

            if (input.Video) return Fail(shell, "video-does-not-fit");
            if (input.IconAspect > 0) {
                var best = Better(Split(input, measure, recipe, shell, NativeCreative.Icon, input.IconAspect, true), Split(input, measure, recipe, shell, NativeCreative.Icon, input.IconAspect, false), shell.Frame);
                if (best != null) return best;
            }

            return Plain(input, measure, recipe, shell) ?? Fail(shell, "listing-does-not-fit");
        }

        // Media region beside or above the info region. Media is flush with the frame; only the info region is padded.
        private static NativeLayoutResult Split(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, NativeCreative kind, double aspect, bool side) {
            var frame = shell.Frame;
            var safe = shell.Safe;
            var result = Clone(shell);
            result.Arrangement = side ? NativeArrangement.Side : NativeArrangement.Stack;
            result.CreativeKind = kind;
            result.HasMedia = true;

            if (side) {
                double media = Math.Min(safe.X - frame.X + safe.H * aspect, frame.W - recipe.InfoMinWidth);
                if (media <= 0) return null;
                result.Media = new NativeRect(frame.X, frame.Y, media, frame.H);
                result.Info = new NativeRect(frame.X + media, frame.Y, frame.W - media, frame.H);
                result.Creative = Whole(result.Media.Intersect(safe), aspect, recipe.Radius, frame);
                if (!Fits(result.Creative, kind == NativeCreative.Icon ? IconFloor : MediaFloor)) return null;
                Marks(result, result.Creative, recipe.Radius);
                // The control takes the info region's top corner on its side.
                var area = result.Info.Intersect(safe);
                if (input.Control != NativeControl.None) {
                    result.Control = Corner(area, input.ControlLeft);
                    result.HasControl = true;
                    area = area.Below(result.Control.Bottom);
                }

                return Listing(input, measure, result, area.Inset(recipe.Pad), recipe.Sizes, recipe.ActionGap, false, true, false) ? result : null;
            }

            // Stacked: the control takes a frame corner; a blur strip keeps it off the creative when they would touch.
            double strip = 0;
            if (input.Control != NativeControl.None) {
                result.Control = Corner(safe, input.ControlLeft);
                result.HasControl = true;
                if (new NativeRect(safe.X, safe.Y, safe.W, safe.W / aspect).Fit(aspect).Overlaps(Grow(result.Control, ControlInset))) strip = result.Control.Bottom + ControlInset - safe.Y;
            }

            double listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, recipe.Sizes, recipe.ActionGap, false) + 2 * recipe.Pad;
            // Full copy first; a creative that would fall under its floor tries again above a one-line headline.
            if (!Fits(new NativeRect(safe.X, safe.Y, safe.W, Math.Max(0, safe.H - strip - listing)).Fit(aspect), kind == NativeCreative.Icon ? IconFloor : MediaFloor))
                listing = ListingHeight(input, measure, safe.W - 2 * recipe.Pad, recipe.Sizes, recipe.ActionGap, true) + 2 * recipe.Pad;
            double available = safe.H - strip - listing;
            double height = Math.Min(safe.W / aspect, available);
            if (height <= 0) return null;
            // The listing first takes all spare height to keep as much copy as it can; what it leaves is shared,
            // half widening the blur around the creative, half staying around the listing.
            double mediaBottom = safe.Y + strip + height;
            if (!Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true, false)) return null;
            mediaBottom += (InfoArea(frame, safe, recipe.Pad, mediaBottom).H - result.Listing.H) / 2;
            result.Media = new NativeRect(frame.X, frame.Y, frame.W, mediaBottom - frame.Y);
            result.Info = new NativeRect(frame.X, mediaBottom, frame.W, frame.Bottom - mediaBottom);
            result.Creative = Whole(new NativeRect(safe.X, safe.Y + strip, safe.W, mediaBottom - safe.Y - strip), aspect, recipe.Radius, frame);
            if (!Fits(result.Creative, kind == NativeCreative.Icon ? IconFloor : MediaFloor)) return null;
            Marks(result, result.Creative, recipe.Radius);
            return Listing(input, measure, result, InfoArea(frame, safe, recipe.Pad, mediaBottom), recipe.Sizes, recipe.ActionGap, false, true, false) ? result : null;

            static NativeRect InfoArea(NativeRect frame, NativeRect safe, double pad, double top) =>
                new NativeRect(frame.X, top, frame.W, frame.Bottom - top).Intersect(safe).Inset(pad);
        }

        // Whole-frame image under a uniform veil, listing at the bottom; marks take the sharp image's corners, as in every arrangement.
        private static NativeLayoutResult Background(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell, double aspect) {
            var result = Clone(shell);
            result.Arrangement = NativeArrangement.Background;
            result.CreativeKind = NativeCreative.Media;
            result.HasMedia = true;
            result.Veil = true;
            result.Media = result.Frame;
            if (!PlaceControl(input, recipe, result)) return null;
            result.Creative = Whole(result.Safe, aspect, recipe.Radius, result.Frame);
            if (!Fits(result.Creative, MediaFloor)) return null;
            Marks(result, result.Creative, recipe.Radius);
            var area = result.Safe.Inset(recipe.Pad).Below(result.Badge.Bottom + MarkGap);
            // The listing may cover at most the lower half; beyond that the image is no longer what the viewer sees.
            return Listing(input, measure, result, area, recipe.Sizes, recipe.ActionGap, true, false, false) && result.Listing.H <= result.Safe.H / 2 ? result : null;
        }

        // No creative: one row on compact frames; elsewhere the copy is centred with the marks on its top corners,
        // so nothing floats apart from it, and the control keeps the container's corner.
        private static NativeLayoutResult Plain(NativeLayoutInput input, INativeTextMeasure measure, Recipe recipe, NativeLayoutResult shell) {
            var result = Clone(shell);
            result.Arrangement = NativeArrangement.None;
            result.Info = result.Frame;

            if (result.Safe.H < CompactHeight) {
                // One row; marks keep the top corners and the row passes between them.
                Marks(result, result.Frame, recipe.Radius);
                var safe = result.Safe.Inset(ControlInset);
                double left = Math.Max(safe.X, result.Badge.Right + MarkGap);
                var row = new NativeRect(left, safe.Y, Math.Min(safe.Right, result.Choices.X - MarkGap) - left, safe.H);
                if (!PlaceControl(input, recipe, result)) return null;
                return Listing(input, measure, result, row, 2, recipe.ActionGap, false, false, true) ? result : null;
            }

            var area = result.Safe.Inset(recipe.Pad);
            if (input.Control != NativeControl.None) {
                result.Control = Corner(result.Safe, input.ControlLeft);
                result.HasControl = true;
                area = area.Below(result.Control.Bottom + ControlInset);
            }

            // The listing is centred below a line for the marks, which centres the two together.
            double line = MarkHeight + MarkGap;
            if (!Listing(input, measure, result, area.Inset(0, line, 0, 0), recipe.Sizes, recipe.ActionGap, false, true, true)) return null;
            Marks(result, new NativeRect(result.Listing.X, result.Listing.Y - line, result.Listing.W, MarkHeight), recipe.Radius);
            return result;
        }

        // Without a free corner (a one-row panel, an image filling the frame) the control rides a tab above the panel's top edge at its safe end.
        private static bool PlaceControl(NativeLayoutInput input, Recipe recipe, NativeLayoutResult result) {
            if (input.Control == NativeControl.None) return true;
            if (!recipe.Tab) return false;
            double x = input.ControlLeft ? result.Safe.X : result.Safe.Right - TabWidth;
            result.Tab = new NativeRect(x, result.Frame.Y - TabHeight, TabWidth, TabHeight);
            result.HasTab = true;
            result.Control = new NativeRect(x + (TabWidth - Disc) / 2, result.Tab.Y + (TabHeight - Disc) / 2, Disc, Disc);
            result.HasControl = true;
            return true;
        }

        /// <summary>Ad badge and AdChoices on the two top corners of one rectangle, clear of its rounded corners.</summary>
        private static void Marks(NativeLayoutResult result, NativeRect anchor, double radius, bool anchorIsRounded = false) {
            var frame = result.Frame;
            // A rect's corner needs the curve inset when it is rounded itself or sits in a rounded frame corner.
            double left = anchorIsRounded || Near(anchor.X, frame.X) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            double right = anchorIsRounded || Near(anchor.Right, frame.Right) && Near(anchor.Y, frame.Y) ? CurveInset(radius) : 0;
            var safe = result.Safe;
            double y = Math.Max(anchor.Y + Math.Max(left, right), safe.Y);
            result.Badge = new NativeRect(Math.Max(anchor.X + left, safe.X), y, BadgeWidth, MarkHeight);
            result.Choices = new NativeRect(Math.Min(anchor.Right - right, safe.Right) - ChoicesWidth, y, ChoicesWidth, MarkHeight);
        }

        /// <summary>Smallest listing a stacked layout must keep: headline, advertiser and CTA as a column, rail or row, before body lines.
        /// Tight counts a one-line headline, the room a listing has once it sheds for its creative.</summary>
        private static double ListingHeight(NativeLayoutInput input, INativeTextMeasure measure, double width, int sizes, double actionGap, bool tight) {
            bool icon = input.IconAspect > 0;
            double action = input.Action.Length > 0 ? actionGap + ActionHeight : 0;
            double column = (icon ? IconColumn + 12 : 0) + Names(input, measure, sizes, width, tight ? 1 : 3) + action;
            double rail = Math.Max(icon ? IconRail : 0, Names(input, measure, sizes, width - (icon ? IconRail + 12 : 0), tight ? 1 : 2)) + action;
            // A row puts the CTA inline: the shortest listing, when the names still get a usable width beside icon and CTA.
            double actionWidth = input.Action.Length > 0 ? Math.Min(ActionMax, measure.Width(NativeTextRole.Action, textSizes[sizes, 3], input.Action) + 2 * ActionPadding) + 8 : 0;
            double rowText = width - (icon ? IconRowMin + 8 : 0) - actionWidth;
            double row = rowText >= Math.Min(120, width * .4)
                ? Math.Max(Math.Max(icon ? IconRowMin : 0, input.Action.Length > 0 ? ActionHeight : 0), Names(input, measure, sizes, rowText, tight ? 1 : 2))
                : double.MaxValue;
            return Math.Min(column, Math.Min(rail, row));

            static double Names(NativeLayoutInput input, INativeTextMeasure measure, int sizes, double width, int lines) =>
                measure.Height(NativeTextRole.Headline, textSizes[sizes, 0], input.Headline, width, lines, out _)
                + (input.Advertiser.Length > 0 ? 4 + measure.Height(NativeTextRole.Advertiser, textSizes[sizes, 1], input.Advertiser, width, 1, out _) : 0);
        }

        // Changes style before dropping content: every allowed style is tried before the next shed step
        // (body lines, the wide CTA gap, the advertiser, CTA height, the second headline line). Without a creative a listing
        // that cannot fit its identity icon at all is laid out again without it, so a tight slot still shows the ad;
        // beside a stand-in the icon stays, the stand-in never replaces it.
        private static bool Listing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, bool bottom, bool column, bool iconOptional) {
            if (area.Empty) return false;
            var styles = bottom ? new[] { NativeListingStyle.Row, NativeListingStyle.Rail }
                : column && sizes < 2 ? new[] { NativeListingStyle.Column, NativeListingStyle.Rail, NativeListingStyle.Row }
                : new[] { NativeListingStyle.Rail, NativeListingStyle.Row };
            // A listing over the veiled image is the most compact one and never carries body lines, so the image stays visible.
            for (int pass = 0; pass < (iconOptional && input.IconAspect > 0 ? 2 : 1); pass++) {
                for (int shed = bottom ? 1 : 0; shed <= 5; shed++) {
                    foreach (var style in styles) {
                        if (sizes == 2 && style != NativeListingStyle.Row) continue;
                        if (TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, pass == 0, false)) return true;
                        // A row tries its smallest icon before giving up content: the names may need the width it frees.
                        if (style == NativeListingStyle.Row && pass == 0 && TryListing(input, measure, result, area, sizes, actionGap, bottom, style, shed, true, true)) return true;
                    }
                }
            }

            return false;
        }

        private static bool TryListing(NativeLayoutInput input, INativeTextMeasure measure, NativeLayoutResult result, NativeRect area, int sizes, double actionGap, bool bottom, NativeListingStyle style, int shed, bool withIcon, bool smallIcon) {
            double headSize = textSizes[sizes, 0], adSize = textSizes[sizes, 1], bodySize = textSizes[sizes, 2], actSize = textSizes[sizes, 3];
            bool icon = withIcon && input.IconAspect > 0, action = input.Action.Length > 0, advertiser = input.Advertiser.Length > 0 && shed < 3;
            double gap = shed >= 2 ? 8 : actionGap;
            double actionHeight = shed >= 4 ? Math.Max(ActionMin, Math.Min(ActionHeight, area.H)) : ActionHeight;
            double actionWidth = action ? Math.Min(ActionMax, measure.Width(NativeTextRole.Action, actSize, input.Action) + 2 * ActionPadding) : 0;
            if (actionWidth > area.W || actionHeight > area.H) return false;

            // A row icon shrinks before the names lose their width, down to IconRowMin; only below that does the icon go.
            double iconSize = !icon ? 0
                : style == NativeListingStyle.Column ? IconColumn
                : style == NativeListingStyle.Rail ? IconRail
                : smallIcon ? IconRowMin
                : Math.Max(IconRowMin, Math.Floor(Math.Min(Math.Min(IconColumn, area.H), area.W - (action ? actionWidth + 8 : 0) - Math.Min(120, area.W * .4) - 8)));
            if (iconSize > area.H) return false;
            double textX = style == NativeListingStyle.Column ? area.X : area.X + (iconSize > 0 ? iconSize + (style == NativeListingStyle.Rail ? 12 : 8) : 0);
            double textW = area.Right - textX - (style == NativeListingStyle.Row && action ? actionWidth + 8 : 0);
            if (textW < Math.Min(120, area.W * .4)) return false;

            // Headline wraps to three lines in a column, two elsewhere, one as the last resort; the platform ends the last kept line with an ellipsis.
            int headMax = shed >= 5 ? 1 : style == NativeListingStyle.Column ? 3 : 2;
            double head = measure.Height(NativeTextRole.Headline, headSize, input.Headline, textW, headMax, out int headLines);
            double ad = advertiser ? measure.Height(NativeTextRole.Advertiser, adSize, input.Advertiser, textW, 1, out _) : 0;
            double names = head + (ad > 0 ? 4 + ad : 0);
            double block = style switch {
                NativeListingStyle.Column => (iconSize > 0 ? iconSize + 12 : 0) + names,
                NativeListingStyle.Rail => Math.Max(names, iconSize),
                _ => Math.Max(Math.Max(names, iconSize), action ? actionHeight : 0)
            };
            double tail = style != NativeListingStyle.Row && action ? gap + actionHeight : 0;

            // Body takes the whole lines that fit in the height left over.
            double bodyW = style == NativeListingStyle.Column ? area.W : style == NativeListingStyle.Rail ? area.W : 0;
            int bodyLines = 0;
            double body = 0;
            if (bodyW > 0 && shed < 1 && input.Body.Length > 0) {
                double full = measure.Height(NativeTextRole.Body, bodySize, input.Body, bodyW, 0, out int lines);
                double line = lines > 0 ? full / lines : 0;
                bodyLines = line > 0 ? Math.Min(lines, (int)Math.Floor((area.H - block - tail - 8) / line)) : 0;
                if (bodyLines > 0) body = measure.Height(NativeTextRole.Body, bodySize, input.Body, bodyW, bodyLines, out _);
            }

            double height = block + (body > 0 ? 8 + body : 0) + tail;
            if (height > area.H + .001) return false;
            double y = bottom ? area.Bottom - height : area.Y + (area.H - height) / 2;

            result.ListingStyle = style;
            result.HeadlineSize = headSize; result.AdvertiserSize = adSize; result.BodySize = bodySize; result.ActionSize = actSize;
            result.HeadlineLines = Math.Min(headLines, headMax);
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
                if (action) result.Action = new NativeRect(area.X + (area.W - Math.Min(area.W, ActionMax)) / 2, cy + gap, Math.Min(area.W, ActionMax), actionHeight);
                return true;
            }

            // Rail and row: icon left, names beside it centred on the block; a row ends with an inline CTA.
            double namesY = y + (block - names) / 2;
            if (iconSize > 0) result.Icon = new NativeRect(area.X, y + (block - iconSize) / 2, iconSize, iconSize);
            result.Headline = new NativeRect(textX, namesY, textW, head);
            if (ad > 0) result.Advertiser = new NativeRect(textX, namesY + head + 4, textW, ad);
            if (style == NativeListingStyle.Row) {
                if (action) result.Action = new NativeRect(area.Right - actionWidth, y + (block - actionHeight) / 2, actionWidth, actionHeight);
                return true;
            }

            double by = y + block;
            if (body > 0) { result.Body = new NativeRect(area.X, by + 8, bodyW, body); by += 8 + body; }
            if (action) result.Action = new NativeRect(area.X, by + gap, Math.Min(area.W, ActionMax), actionHeight);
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

        private static NativeRect Corner(NativeRect area, bool left) =>
            new(left ? area.X + ControlInset : area.Right - ControlInset - Disc, area.Y + ControlInset, Disc, Disc);

        private static NativeRect Grow(NativeRect r, double by) => r.Inset(-by);

        private static bool Fits(NativeRect creative, double floor) => creative.W >= floor - .001 && creative.H >= floor - .001;

        private static bool Positive(double v) => v > 0 && !double.IsInfinity(v);

        private static bool Size(double v) => v >= 0 && !double.IsInfinity(v);

        private static bool Near(double a, double b) => Math.Abs(a - b) < .5;

        private static double CurveInset(double radius) => Math.Ceiling(.293 * radius);

        // A sharp creative is never clipped by the frame's rounding. When a fitted corner falls outside a curve,
        // every side of the region keeps at least the curve inset from the frame, which clears all four curves,
        // and the blur fills the corners.
        private static NativeRect Whole(NativeRect region, double aspect, double radius, NativeRect frame) {
            NativeRect fit = region.Fit(aspect);
            if (!Cut(fit.X - frame.X, fit.Y - frame.Y, radius) && !Cut(frame.Right - fit.Right, fit.Y - frame.Y, radius)
                && !Cut(fit.X - frame.X, frame.Bottom - fit.Bottom, radius) && !Cut(frame.Right - fit.Right, frame.Bottom - fit.Bottom, radius)) return fit;
            double c = CurveInset(radius);
            return region.Inset(Math.Max(0, c - (region.X - frame.X)), Math.Max(0, c - (region.Y - frame.Y)),
                Math.Max(0, c - (frame.Right - region.Right)), Math.Max(0, c - (frame.Bottom - region.Bottom))).Fit(aspect);
        }

        // A corner this far from the two sides of a frame corner rounded by r falls outside its curve.
        private static bool Cut(double dx, double dy, double r) => dx < r && dy < r && (r - dx) * (r - dx) + (r - dy) * (r - dy) > r * r + .001;

        private static NativeLayoutResult Fail(NativeLayoutResult result, string reason) {
            result.Renderable = false;
            result.Reason = reason;
            return result;
        }

        private static NativeLayoutResult Clone(NativeLayoutResult shell) => new() {
            Renderable = true, Frame = shell.Frame, Safe = shell.Safe, Radius = shell.Radius, ReturnPill = shell.ReturnPill, HasReturnPill = shell.HasReturnPill
        };
    }
}