package com.riseon.ads.admobnative;

import android.app.Activity;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.Rect;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.text.Layout;
import android.text.TextUtils;
import android.util.Log;
import android.util.TypedValue;
import android.view.ContextThemeWrapper;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

import com.google.android.gms.ads.MediaContent;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.nativead.MediaView;
import com.google.android.gms.ads.nativead.NativeAdView;
import com.google.android.gms.ads.nativead.NativeAd;

import java.util.HashMap;
import java.util.List;
import java.util.Locale;

final class RectAdViewFactory {
    private static final String TAG = "RectAd";
    private static final String ATTRIBUTION_TEXT = "Ad";
    // Over the picture's veil, whatever the theme.
    private static final String SECONDARY_TEXT_COLOR = "#CCFFFFFF";
    private static final String MEDIA_CONTENT_REQUIRED_MESSAGE =
            "MediaContent is required for a selected media layout";

    private static final int NO_POLICY_TEXT_LIMIT_UNITS = 0;
    // The 120dp floor holds for every creative, a still picture's as well as
    // a video's: the SDK flags a smaller MediaView as an implementation
    // problem and warns that such slots will be demonetized. A slot too small
    // for it takes a layout without the picture.
    private static final float MIN_VIDEO_MEDIA_SIZE_DP = 120f;
    private static final float MIN_IMAGE_MEDIA_SIZE_DP = 120f;
    private static final int MIN_ATTRIBUTION_SIZE_PX = 15;
    private static final int ATTRIBUTION_WIDTH_DP = 26;
    private static final int ATTRIBUTION_HEIGHT_DP = 18;
    // The SDK draws its AdChoices mark at this size whatever the cell, at
    // the corner InsetSdkOverlay moves it to. The reserve stands exactly
    // there, so the validator and the dodge both see the real mark.
    private static final float AD_CHOICES_MARK_DP = 15f;
    private static final float AD_CHOICES_DODGE_GAP_DP = 2f;
    private static final int AD_CHOICES_DODGE_PASSES = 3;
    private static final int CONTENT_EDGE_INSET_PX = 0;
    // Once per run each: whether the SDK layout the AdChoices inset leans on
    // was found as expected, or what was found instead.
    private static boolean sdkLayerInsetReported;
    private static boolean sdkLayerProblemReported;
    // On a 96dp slot the short-side ratio lands on this floor every time, so
    // the floor is the height. 18dp was under anything worth pressing; 28dp
    // outweighed everything else in the slot - a full-width bar taking a
    // quarter of the height reads as the ad's main content, which the button
    // is not. 24dp still presses (the whole rect is clickable anyway) and
    // returns the difference to the assets above it.
    private static final int CTA_MIN_HEIGHT_DP = 24;
    // The smallest target a finger finds reliably (Material's 48dp), so a
    // two-letter label does not shrink the button to a sliver.
    private static final int CTA_MIN_WIDTH_DP = 48;
    private static final int VIDEO_RAIL_MIN_WIDTH_COMPACT_DP = 72;
    private static final int VIDEO_RAIL_MIN_WIDTH_REGULAR_DP = 88;
    private static final int VIDEO_RAIL_MIN_WIDTH_ROOMY_DP = 104;
    private static final int VIDEO_RAIL_ICON_COMPACT_DP = 36;
    private static final int VIDEO_RAIL_ICON_REGULAR_DP = 40;
    private static final int VIDEO_RAIL_ICON_ROOMY_DP = 48;
    private static final int VIDEO_RAIL_CTA_HEIGHT_COMPACT_DP = 32;
    private static final int VIDEO_RAIL_CTA_HEIGHT_REGULAR_DP = 36;
    private static final int VIDEO_RAIL_CTA_HEIGHT_ROOMY_DP = 40;
    private static final int VIDEO_RAIL_EDGE_PADDING_DP = 2;
    private static final int VIDEO_HEADLINE_HORIZONTAL_PADDING_DP = 4;
    private static final int VIDEO_HEADLINE_VERTICAL_PADDING_DP = 2;
    private static final int MEDIA_LEFT_TEXT_WIDTH_COMPACT_DP = 80;
    private static final int MEDIA_LEFT_TEXT_WIDTH_REGULAR_DP = 96;
    private static final int MEDIA_LEFT_TEXT_WIDTH_ROOMY_DP = 120;
    // The floor for the icon standing in for the picture: a list's avatar.
    // Anything under it reads as decoration, not as the picture's stand-in.
    private static final int ICON_MEDIA_FLOOR_DP = 120;
    // Lines enough for any body: AdMob caps it at 90 characters.
    private static final int WHOLE_BODY_MAX_LINES = 8;
    // The smallest each text is ever set at, whatever the scale: Material's
    // smallest label is 11sp, and the headline stays a step above the lines
    // under it, so the order of the texts never turns over. A candidate that
    // needs less does not fit.
    static final float HEADLINE_MIN_SP = 12f;
    static final float SECONDARY_MIN_SP = 11f;
    private static final float BADGE_SHORT_SIDE_RATIO = 0.10f;
    private static final float ATTRIBUTION_ASPECT_RATIO = 26f / 18f;
    private static final String CTA_TEXT_COLOR = "#FFFFFFFF";
    private static final String CTA_RIPPLE_COLOR = "#55FFFFFF";
    // The least line width worth giving a headline next to an icon. Below
    // it even a marquee reads as a sliver, so the icon leaves the line and
    // the text takes the full width instead.
    private static final int MIN_ICON_ROW_TEXT_WIDTH_DP = 120;
    private static final float ATTRIBUTION_TEXT_HEIGHT_RATIO = 0.62f;
    // Boxes are sized from the ad, labels are sized from their box. The two
    // short-side ratios are deliberately related - the call to action box is
    // 1.8x the badge box - so the labels inside them stay in the same
    // proportion without either one knowing about the other.
    private static final float CTA_SHORT_SIDE_RATIO = 0.18f;
    private static final int CTA_MAX_HEIGHT_DP = 36;
    private static final float CTA_TEXT_HEIGHT_RATIO = 0.45f;
    private static final double MAX_STAR_RATING = 5d;
    // The tier is a ladder of text sizes, not a claim about the cell: a
    // 96dp cell can win on the roomy rung, and when it does its borders
    // must still be a small cell's borders. Every spacing the tier hands
    // out is therefore capped by the cell's own short side.
    private static final float CELL_SPACING_RATIO = 0.02f;
    private static final float CELL_CTA_PADDING_RATIO = 0.035f;
    private static final float CELL_EDGE_PADDING_RATIO = 0.015f;
    // How far a straight-edged asset has to stand back from a rounded
    // corner of radius r so that its own corner just touches the arc: the
    // arc's center sits r in from both edges, the asset's corner sits d in
    // from both, and the two are r apart exactly when (r - d) * sqrt(2) =
    // r, so d = r * (1 - 1 / sqrt(2)). Less and the corner is cut off;
    // more and the cell wastes border it was never asked for.
    private static final double CORNER_INSET_RATIO = 1d - Math.sqrt(0.5d);

    // The height handed to the button is a minimum; the row it sits in
    // stretches it well past that, and a label sized from the minimum then sits
    // lost inside a much taller box. Take the size from the height the button
    // actually ends up with.
    private static final class CallToActionButton
            extends NativeCallToActionButton {
        private static final float TEXT_SIZE_EPSILON_PX = 0.5f;

        CallToActionButton(Context context) {
            super(context);
        }

        @Override
        protected void onSizeChanged(
                int width
              , int height
              , int oldWidth
              , int oldHeight) {
            super.onSizeChanged(width, height, oldWidth, oldHeight);
            ApplyLabelSize(height);
        }

        void ApplyLabelSize(int heightPx) {
            // Against the whole button, not what is left after its padding:
            // taking the ratio of the remainder left the label at barely a
            // third of the height it sits in.
            float target = Math.max(1f, heightPx) / 3f
                    * getResources().getDisplayMetrics().scaledDensity
                    / getResources().getDisplayMetrics().density;
            // Converges in a pass: without the tolerance every resize would set
            // a size that triggers another resize.
            if (Math.abs(getTextSize() - target) < TEXT_SIZE_EPSILON_PX) return;
            // A label wrapped onto more lines makes the button taller by
            // itself; growing it from that height would feed on itself until
            // the button outgrew the cell.
            if (target > getTextSize() && getLineCount() > 1) return;

            setTextSize(TypedValue.COMPLEX_UNIT_PX, target);
        }
    }

    static final class AssetViews {
        TextView headline;
        TextView body;
        TextView advertiser;
        TextView rating;
        ImageView icon;
        Button callToAction;
        View media;
        TextView attribution;
        View adChoicesReserve;
        LinearLayout outer;
        View mediaSlot;
        View videoRail;
        View scrim;
        View insetContent;
        boolean insetContentAvoidsBadges;
        // The picture's frame on a side template: the badge and the
        // AdChoices reserve stand on its top corners, as on the full-screen
        // faces, not on the cell's. Null: they stand on the cell's.
        FrameLayout badgeHost;
        LinearLayout attributionRow;
        // The picture's row on a side template whose button stands in a row
        // of its own below it: the blurred copy stops at this row's foot, so
        // the button does not stand half on the copy, half on the theme.
        // Null: the copy runs down the cell's whole side.
        View backdropFoot;
        // Where the badge stands when the scrim's first row reached its
        // corner: beside the icon, over the name. Negative: in its corner.
        int attributionLeft = -1;
        int attributionTop = -1;
        // Each text's own right margin, before any mark dodge was added.
        final HashMap<View, Integer> baseRightMargins = new HashMap<>();
    }

    static final class ProbeLayout {
        int template;
        int tier;
        boolean showMedia;
        boolean renderVideo;
        boolean iconMedia;
        View root;
        AssetViews views;
    }

    static final class NativeAdViewResult {
        final NativeAdView nativeAdView;
        final AssetViews assetViews;

        NativeAdViewResult(
                NativeAdView nativeAdView
              , AssetViews assetViews) {
            this.nativeAdView = nativeAdView;
            this.assetViews = assetViews;
        }
    }

    private final Activity activity;
    private final NativeAd nativeAd;
    // The text sits on the picture's veil, white, rather than on the
    // theme's surface in its ink and grey.
    private boolean onVeil;
    private final float density;
    private final int slotShortSidePx;
    // The clearance every asset keeps from the cell's rounded corners; 0
    // on a square cell. Spent once, as the outer column's padding on every
    // template but the scrim one, where the background picture is meant
    // to run under the curve and only the block in front stands back.
    private final int cornerInsetPx;
    private final int roundCornerPx;

    RectAdViewFactory(
            Activity activity
          , NativeAd nativeAd
          , float density
          , int slotShortSidePx
          , int roundCornerPx) {
        this.activity = activity;
        this.nativeAd = nativeAd;
        this.density = density;
        this.slotShortSidePx = Math.max(1, slotShortSidePx);
        this.cornerInsetPx = CornerInsetForRadius(roundCornerPx);
        this.roundCornerPx = Math.max(0, roundCornerPx);
    }

    // How much further than the corner clearance the video column stands in
    // from the cell's left edge: it runs the cell's full height, so only a
    // whole radius keeps the rounding off every frame of the video.
    int VideoColumnCornerOffsetPx() {
        return Math.max(0, roundCornerPx - cornerInsetPx);
    }

    static int CornerInsetForRadius(int roundCornerPx) {
        if (roundCornerPx <= 0) return 0;
        return (int) Math.ceil(roundCornerPx * CORNER_INSET_RATIO);
    }

    ProbeLayout CreateProbe(
            RectAdLayoutEngine.LayoutPlan plan) {
        ProbeLayout probe = new ProbeLayout();
        probe.template = plan.template;
        probe.tier = plan.tier;
        probe.showMedia = plan.showMedia;
        probe.renderVideo = plan.renderVideo;
        probe.iconMedia = plan.iconMedia;
        probe.views = new AssetViews();
        View content = BuildContent(plan, true, probe.views, null);
        FrameLayout root = new FrameLayout(activity);
        root.addView(
                content
              , new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.MATCH_PARENT));
        probe.root = root;
        return probe;
    }

    void ConfigureProbeLayout(
            ProbeLayout probe
          , RectAdLayoutEngine.LayoutPlan plan) {
        ConfigureInsetContent(probe.views, plan);
        ConfigureBadgeOverlays(probe.views, plan);
        ApplyMarkDodges(probe.views, plan);

        if (probe.views.mediaSlot != null) {
            ViewGroup.LayoutParams layoutParams =
                    probe.views.mediaSlot.getLayoutParams();
            layoutParams.width = plan.mediaWidth;
            layoutParams.height = plan.mediaHeight;
            probe.views.mediaSlot.setLayoutParams(layoutParams);
        }
        if (probe.views.callToAction != null) {
            ViewGroup.LayoutParams action = probe.views.callToAction.getLayoutParams();
            action.height = CallToActionHeightPx(plan);
            probe.views.callToAction.setLayoutParams(action);
        }
        if (probe.views.videoRail != null) {
            ViewGroup.LayoutParams layoutParams =
                    probe.views.videoRail.getLayoutParams();
            layoutParams.height = VideoRailHeightPx(plan);
            probe.views.videoRail.setLayoutParams(layoutParams);
        }
        ApplyPlanTextConfiguration(probe.views, plan);
    }

    // A cached probe tree was built for some earlier point on the scale
    // ladder; this walks it back onto the plan being tried. Sizes and modes
    // are the only things the ladder varies - everything structural is part
    // of the probe cache key.
    private void ApplyPlanTextConfiguration(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        if (views.headline != null) {
            views.headline.setTextSize(HeadlineSp(plan));
            ApplyTextMode(
                    plan.marqueeHeadline
                  , views.headline
                  , HeadlineMaxLines(plan));
        }
        if (views.body != null) {
            views.body.setTextSize(BodySp(plan));
            ApplyTextMode(
                    plan.marqueeBody
                  , views.body
                  , BodyMaxLines(plan));
            if (plan.bodyLineLimit > 0) views.body.setEllipsize(TextUtils.TruncateAt.END);
        }
        if (views.advertiser != null) {
            views.advertiser.setTextSize(AdvertiserSp(plan));
            ApplyTextMode(
                    plan.marqueeSecondary
                  , views.advertiser
                  , AdvertiserMaxLines(plan));
        }
        if (views.rating != null) {
            views.rating.setTextSize(OptionalSp(plan));
        }
        if (views.scrim instanceof LinearLayout) {
            views.attributionRow = ScrimContent.Arrange((LinearLayout) views.scrim,
                    views.headline, views.advertiser, views.rating, views.body, views.icon,
                    views.callToAction, plan.width,
                    plan.height - BadgeHeightPx(plan) - BadgeEdgeInsetPx(), views.attribution, plan.height);
        }
        AllocateListing(views, plan);
        // Back to the label its own height gives: an earlier layout of the
        // cached tree may have stretched it.
        if (views.callToAction instanceof CallToActionButton) {
            ((CallToActionButton) views.callToAction).ApplyLabelSize(
                    views.callToAction.getMinHeight());
        }
    }

    private void AllocateListing(AssetViews views, RectAdLayoutEngine.LayoutPlan plan) {
        if (views.scrim != null || views.outer == null) return;
        View block = views.insetContent != null ? views.insetContent : views.outer;
        // Measure siblings first; the listing gets the width left by its CTA.
        NativeLayoutRules.Measure(views.outer, plan.width);
        int width = block.getMeasuredWidth();
        int height = plan.height - views.outer.getPaddingTop() - views.outer.getPaddingBottom();
        if (views.videoRail != null) {
            block = views.videoRail;
            height = VideoRailHeightPx(plan);

        } else if (plan.showMedia) {
            if (plan.template == RectAdLayoutEngine.TEMPLATE_MEDIA_LEFT
                    || plan.template == RectAdLayoutEngine.TEMPLATE_MEDIA_RIGHT) {
                // The measured listing already excludes the media and its gap.
            } else height -= plan.mediaHeight + GapForTier(plan.tier);
        }
        NativeLayoutRules.Allocate(block, Math.max(1, width), Math.max(1, height),
                views.headline, views.advertiser, views.body);
    }

    NativeAdViewResult BuildNativeAdView(
            RectAdLayoutEngine.LayoutPlan plan
          , Drawable mainImage) {
        NativeAdView nativeAdView = new NativeAdView(activity);
        boolean completed = false;
        try {
            // Left clickable so a tap anywhere in the slot reaches the
            // advertiser, matching OverlayAdContentView, which never
            // takes the click off its own NativeAdView.
            AssetViews views = new AssetViews();
            View content = BuildContent(plan, false, views, mainImage);
            if (plan.showMedia && views.media != null) {
                PaintMediaBackdrop(content, views.media, views.backdropFoot, plan);
            }
            FrameLayout.LayoutParams contentParams =
                    new FrameLayout.LayoutParams(
                            ViewGroup.LayoutParams.MATCH_PARENT
                          , ViewGroup.LayoutParams.MATCH_PARENT);
            InsetSdkOverlay(nativeAdView, contentParams);
            nativeAdView.addView(content, contentParams);
            if (views.media != null && views.scrim == null) {
                FollowMediaWithSdkMark(nativeAdView, content, views, mainImage, plan.renderVideo, cornerInsetPx);
            }

            if (IsAttachedAsset(nativeAdView, views.headline)) {
                nativeAdView.setHeadlineView(views.headline);
            }
            if (IsAttachedAsset(nativeAdView, views.body)) nativeAdView.setBodyView(views.body);
            if (IsAttachedAsset(nativeAdView, views.icon)) nativeAdView.setIconView(views.icon);
            if (IsAttachedAsset(nativeAdView, views.callToAction)) {
                nativeAdView.setCallToActionView(views.callToAction);
            }
            if (IsAttachedAsset(nativeAdView, views.advertiser)) {
                nativeAdView.setAdvertiserView(views.advertiser);
            }
            if (IsAttachedAsset(nativeAdView, views.rating)) {
                nativeAdView.setStarRatingView(views.rating);
            }
            if (plan.showMedia && !plan.iconMedia && IsAttachedAsset(nativeAdView, views.media)) {
                // The primary asset must always be registered through
                // MediaView. Registering it with setImageView() makes AdMob
                // reject every request for this unit with error code 3
                // ("Asset uses ImageView, not MediaView").
                if (!(views.media instanceof MediaView)) {
                    throw new IllegalStateException(
                            "Selected media layout created an incompatible view");
                }
                nativeAdView.setMediaView((MediaView) views.media);
            }

            nativeAdView.setNativeAd(nativeAd);
            completed = true;
            return new NativeAdViewResult(nativeAdView, views);
        } finally {
            if (!completed) nativeAdView.destroy();
        }
    }

    private static boolean IsAttachedAsset(NativeAdView root, View asset) {
        if (asset == null) return false;
        android.view.ViewParent parent = asset.getParent();
        while (parent instanceof View) {
            if (parent == root) return true;
            parent = parent.getParent();
        }
        return false;
    }

    // The creative's blurred copy behind the picture, run out from it to the
    // cell's edges on the picture's side - across the top over a top band,
    // down the side beside a side column, the whole cell under a background
    // picture - so the cell's rounding cuts the copy and not the creative.
    // Behind the icon standing in for the picture, the icon's copy. A side
    // column's copy stops at the foot of its row when one is given. The copy
    // is centred on the picture as drawn.
    private void PaintMediaBackdrop(
            View root
          , View media
          , View foot
          , RectAdLayoutEngine.LayoutPlan plan) {
        int template = plan.template;
        CreativeBackdrop copy = plan.iconMedia
                ? new CreativeBackdrop(activity, nativeAd.getIcon().getDrawable(), true)
                : new CreativeBackdrop(activity, nativeAd);
        root.setBackground(copy);
        root.addOnLayoutChangeListener(
                (view, left, top, right, bottom
                      , oldLeft, oldTop, oldRight, oldBottom) -> {
                    Rect picture = BoundsIn(view, media);
                    int width = right - left;
                    int height = bottom - top;
                    Rect footRow = BoundsIn(view, foot);
                    int sideBottom = footRow != null ? footRow.bottom : height;
                    Rect drawn = BoundsIn(
                            view
                          , media instanceof IconMediaView
                                    ? ((IconMediaView) media).icon
                                    : media);
                    if (drawn != null) {
                        copy.SetCreative(
                                drawn.left, drawn.top, drawn.right, drawn.bottom);
                    }
                    if (picture == null) {
                        copy.SetBand(0, 0, 0, 0);
                    } else if (template
                            == RectAdLayoutEngine.TEMPLATE_MEDIA_TOP) {
                        copy.SetBand(0, 0, width, picture.bottom);
                    } else if (template
                            == RectAdLayoutEngine.TEMPLATE_MEDIA_LEFT) {
                        copy.SetBand(0, 0, picture.right, sideBottom);
                    } else if (template
                            == RectAdLayoutEngine.TEMPLATE_MEDIA_RIGHT) {
                        copy.SetBand(picture.left, 0, width, sideBottom);
                    } else {
                        copy.SetBand(0, 0, width, height);
                    }
                });
    }

    // The AdChoices mark on screen is the SDK's, not ours. NativeAdView
    // keeps a layer of its own - a MATCH_PARENT FrameLayout it holds in
    // front of every other child - and pins the mark to that layer's
    // corner: the cell's raw corner, which the rounded outline clips.
    // Registering an AdChoicesView does not move it. That was tried, and
    // the device's view tree showed the SDK take the view and still draw
    // its mark in its own layer (2026-09-21).
    //
    // So the layer is inset from outside. Padding on the NativeAdView
    // pulls that layer in to the badge inset, and the mark with it. Our
    // content takes the padding straight back through negative margins, so
    // it still fills the cell to the pixel - same bounds, same layout, same
    // validation - and the scrim picture still runs under the curve. A
    // square cell has no inset and is left exactly as it was.
    private void InsetSdkOverlay(
            NativeAdView nativeAdView
          , FrameLayout.LayoutParams contentParams) {
        int inset = BadgeEdgeInsetPx();
        if (inset <= 0) return;

        nativeAdView.setPadding(inset, inset, inset, inset);
        // Our content reaches back into the padding; clipping to it would
        // cut off the ring between the padding and the cell edge - the
        // scrim picture's edge above all.
        nativeAdView.setClipToPadding(false);
        contentParams.setMargins(-inset, -inset, -inset, -inset);
        ReportSdkLayerShape(nativeAdView, inset);
    }

    // On a side template the mark keeps the picture's top right corner, as
    // the reserve in the picture's frame does. Once the picture is laid
    // out, the NativeAdView's padding pulls the SDK's layer - and the mark
    // pinned to its corner - to the picture's top and right edges; the
    // content takes the padding back through negative margins, as in
    // InsetSdkOverlay, so nothing else moves.
    private static void FollowMediaWithSdkMark(
            NativeAdView nativeAdView, View content, AssetViews views,
            Drawable picture, boolean video, int cornerInset) {
        nativeAdView.getViewTreeObserver().addOnGlobalLayoutListener(() -> {
            View media = views.media;
            if (media.getWidth() == 0) return;
            Rect frame = CreativeGeometry.DrawnRect(media, picture, video);
            try {
                nativeAdView.offsetDescendantRectToMyCoords(media, frame);
            } catch (IllegalArgumentException exception) {
                return;
            }
            boolean leftCorner = frame.left < cornerInset && frame.top < cornerInset;
            boolean rightCorner = frame.right > nativeAdView.getWidth() - cornerInset
                    && frame.top < cornerInset;
            if (leftCorner) frame.left = cornerInset;
            if (rightCorner) frame.right = nativeAdView.getWidth() - cornerInset;
            if (leftCorner || rightCorner) frame.top = cornerInset;
            View badgeHost = (View) views.attribution.getParent();
            Rect badgeFrame = new Rect(frame);
            int[] rootAt = new int[2];
            int[] hostAt = new int[2];
            nativeAdView.getLocationInWindow(rootAt);
            badgeHost.getLocationInWindow(hostAt);
            badgeFrame.offset(rootAt[0] - hostAt[0], rootAt[1] - hostAt[1]);
            // The slot places its own badge inside its rounded outline.
            if (badgeHost instanceof IconMediaView) badgeFrame.set(0, 0, 0, 0);
            FrameLayout.LayoutParams badge = (FrameLayout.LayoutParams) views.attribution.getLayoutParams();
            if (badge.leftMargin != badgeFrame.left || badge.topMargin != badgeFrame.top) {
                badge.leftMargin = badgeFrame.left;
                badge.topMargin = badgeFrame.top;
                views.attribution.setLayoutParams(badge);
            }
            int padTop = Math.max(0, frame.top);
            int padRight = Math.max(0, nativeAdView.getWidth() - frame.right);
            if (nativeAdView.getPaddingTop() == padTop
                    && nativeAdView.getPaddingRight() == padRight) return;
            int padLeft = nativeAdView.getPaddingLeft();
            int padBottom = nativeAdView.getPaddingBottom();
            nativeAdView.setPadding(padLeft, padTop, padRight, padBottom);
            nativeAdView.setClipToPadding(false);
            FrameLayout.LayoutParams params = (FrameLayout.LayoutParams) content.getLayoutParams();
            params.setMargins(-padLeft, -padTop, -padRight, -padBottom);
            content.setLayoutParams(params);
        });
    }

    // The padding reaches the AdChoices mark only while every layer the SDK
    // puts on the NativeAdView fills the padded area - a MATCH_PARENT child
    // with no margins, as play-services-ads 25.3.0 builds it. That is the
    // SDK's private layout, not an API, so each bind checks it while every
    // child is still the SDK's, before our content joins them. Once per run
    // it says the inset took, or names what it found instead so the code can
    // follow the SDK. Nothing is changed on the strength of the check.
    private static void ReportSdkLayerShape(
            NativeAdView nativeAdView
          , int inset) {
        String problem = null;
        int childCount = nativeAdView.getChildCount();
        if (childCount == 0) {
            problem = "the NativeAdView has no SDK layer at bind";
        }
        for (int index = 0; problem == null && index < childCount; ++index) {
            View child = nativeAdView.getChildAt(index);
            ViewGroup.LayoutParams params = child.getLayoutParams();
            if (!FillsPaddedArea(params)) {
                problem = "SDK layer " + child.getClass().getName()
                        + " is " + DescribeLayoutParams(params)
                        + ", not MATCH_PARENT without margins";
            }
        }

        if (problem != null) {
            if (sdkLayerProblemReported) return;

            sdkLayerProblemReported = true;
            Log.d(TAG, "Rect ad AdChoices inset may not reach the mark (GMA "
                    + SdkVersion() + "): " + problem
                    + " - update InsetSdkOverlay for this SDK");
            return;
        }
        if (sdkLayerInsetReported) return;

        sdkLayerInsetReported = true;
        Log.i(TAG, "Rect ad AdChoices: SDK layer inset by " + inset
                + "px (GMA " + SdkVersion() + ")");
    }

    private static boolean FillsPaddedArea(ViewGroup.LayoutParams params) {
        if (params == null
                || params.width != ViewGroup.LayoutParams.MATCH_PARENT
                || params.height != ViewGroup.LayoutParams.MATCH_PARENT) {
            return false;
        }
        if (!(params instanceof ViewGroup.MarginLayoutParams)) return true;

        ViewGroup.MarginLayoutParams margins =
                (ViewGroup.MarginLayoutParams) params;
        return margins.leftMargin == 0
                && margins.topMargin == 0
                && margins.rightMargin == 0
                && margins.bottomMargin == 0
                && margins.getMarginStart() == 0
                && margins.getMarginEnd() == 0;
    }

    private static String DescribeLayoutParams(
            ViewGroup.LayoutParams params) {
        if (params == null) return "without LayoutParams";

        String size = DescribeDimension(params.width)
                + "x" + DescribeDimension(params.height);
        if (!(params instanceof ViewGroup.MarginLayoutParams)) return size;

        ViewGroup.MarginLayoutParams margins =
                (ViewGroup.MarginLayoutParams) params;
        return size + " margins=[" + margins.leftMargin
                + "," + margins.topMargin
                + "," + margins.rightMargin
                + "," + margins.bottomMargin + "]";
    }

    private static String DescribeDimension(int dimension) {
        if (dimension == ViewGroup.LayoutParams.MATCH_PARENT) {
            return "MATCH_PARENT";
        }
        if (dimension == ViewGroup.LayoutParams.WRAP_CONTENT) {
            return "WRAP_CONTENT";
        }
        return dimension + "px";
    }

    // For the log only, so it may never be the thing that fails.
    private static String SdkVersion() {
        try {
            return String.valueOf(MobileAds.getVersion());
        } catch (RuntimeException exception) {
            return "unknown";
        }
    }

    // Where every corner mark sits: the attribution, the AdChoices reserve
    // and - through InsetSdkOverlay - the SDK's own AdChoices mark. A
    // floor, not an addend: the content edge inset and the corner
    // clearance both measure from the same cell edge.
    private int BadgeEdgeInsetPx() {
        return cornerInsetPx;
    }

    boolean HasVideoContent() {
        MediaContent content = nativeAd.getMediaContent();
        return content != null && content.hasVideoContent();
    }

    boolean HasValidStarRating() {
        return ResolveStarRating() > 0d;
    }

    double ResolveStarRating() {
        Double starRating = nativeAd.getStarRating();
        if (starRating == null
                || starRating <= 0d
                || starRating.isNaN()
                || starRating.isInfinite()) {
            return 0d;
        }
        return Math.min(MAX_STAR_RATING, starRating);
    }

    boolean CanRenderMainImage(Drawable mainImage) {
        // A video creative can also expose a fallback image through getImages().
        // Image layouts draw it inside the MediaView instead of handing over
        // MediaContent, so the video never plays in an undersized slot.
        return mainImage != null;
    }

    boolean HasRenderableIcon() {
        NativeAd.Image icon =
                nativeAd.getIcon();
        return icon != null && icon.getDrawable() != null;
    }

    Drawable FindMainImage() {
        List<NativeAd.Image> images =
                nativeAd.getImages();
        if (images != null) {
            for (NativeAd.Image image
                    : images) {
                if (image != null && image.getDrawable() != null) {
                    return image.getDrawable();
                }
            }
        }

        MediaContent content = nativeAd.getMediaContent();
        if (content != null && !content.hasVideoContent()) {
            return content.getMainImage();
        }
        return null;
    }

    int MinimumWidth(int tier, int mediaFloorPx) {
        int horizontalPadding = PaddingForTier(tier) * 2;
        return mediaFloorPx + horizontalPadding;
    }

    // The least the media slot may measure on either side: a picture the
    // Actual media and a stand-in slot share the 120dp layout floor.
    // Smaller surfaces use an identity icon in their ordinary text layout;
    // the icon is never promoted to a tiny media slot or scrim background.
    int MediaFloorPx(boolean iconMedia, int template) {
        if (!iconMedia) return MediaPolicyFloorPx();
        return template == RectAdLayoutEngine.TEMPLATE_MEDIA_BACKGROUND
                ? 0
                : Dp(ICON_MEDIA_FLOOR_DP);
    }

    // The smallest a registered MediaView may end up on either side:
    // video's floor for a video creative, the image floor otherwise.
    int MediaPolicyFloorPx() {
        return Dp(
                HasVideoContent()
                        ? MIN_VIDEO_MEDIA_SIZE_DP
                        : MIN_IMAGE_MEDIA_SIZE_DP);
    }

    int MediaSizeForTier(int tier) {
        if (HasVideoContent()) {
            if (tier == RectAdLayoutEngine.TIER_COMPACT) {
                return Dp(MIN_VIDEO_MEDIA_SIZE_DP);
            }
            if (tier == RectAdLayoutEngine.TIER_REGULAR) {
                return Dp(144);
            }
            return Dp(180);
        }
        return Dp(MIN_IMAGE_MEDIA_SIZE_DP);
    }

    // The slot is already bounded by the card it sits in, so a tier's own
    // edge inset bought nothing (on a 96dp slot the old roomy value spent
    // 8% of the width on it). The one inset the cell keeps is the corner
    // clearance, the same on every tier: what the outer column spends, and
    // so what the engine has to budget for on both sides.
    int PaddingForTier(int tier) {
        return cornerInsetPx;
    }

    int GapForTier(int tier) {
        int tierGap;
        if (tier == RectAdLayoutEngine.TIER_COMPACT) {
            tierGap = Dp(1);
        } else if (tier == RectAdLayoutEngine.TIER_REGULAR) {
            tierGap = Dp(3);
        } else {
            tierGap = Dp(5);
        }
        return Math.min(tierGap, CellSpacingCapPx());
    }

    // The scrim block's own inset from the cell's edges - a hair on a
    // small cell, a few points on a large one, never a tier's whim.
    private int CellEdgePaddingPx() {
        return Clamp(
                Math.round(slotShortSidePx * CELL_EDGE_PADDING_RATIO)
              , Dp(1)
              , Dp(4));
    }

    // What this cell can afford to spend between its rows, whatever rung
    // the scorer climbed to.
    private int CellSpacingCapPx() {
        return Clamp(
                Math.round(slotShortSidePx * CELL_SPACING_RATIO)
              , Dp(1)
              , Dp(5));
    }

    int PreferredTier(int width, int height) {
        int shortSide = Math.min(width, height);
        if (shortSide >= Dp(280)) {
            return RectAdLayoutEngine.TIER_ROOMY;
        }
        if (shortSide >= Dp(150)) {
            return RectAdLayoutEngine.TIER_REGULAR;
        }
        return RectAdLayoutEngine.TIER_COMPACT;
    }

    int MinimumMediaLeftTextSlotWidth(
            RectAdLayoutEngine.LayoutPlan plan) {
        int minimumDp;
        if (plan.renderVideo) {
            if (plan.tier == RectAdLayoutEngine.TIER_ROOMY) {
                minimumDp = VIDEO_RAIL_MIN_WIDTH_ROOMY_DP;
            } else if (plan.tier
                    == RectAdLayoutEngine.TIER_REGULAR) {
                minimumDp = VIDEO_RAIL_MIN_WIDTH_REGULAR_DP;
            } else {
                minimumDp = VIDEO_RAIL_MIN_WIDTH_COMPACT_DP;
            }
            return Dp(minimumDp);
        } else if (plan.tier
                == RectAdLayoutEngine.TIER_ROOMY) {
            minimumDp = MEDIA_LEFT_TEXT_WIDTH_ROOMY_DP;
        } else if (plan.tier
                == RectAdLayoutEngine.TIER_REGULAR) {
            minimumDp = MEDIA_LEFT_TEXT_WIDTH_REGULAR_DP;
        } else {
            minimumDp = MEDIA_LEFT_TEXT_WIDTH_COMPACT_DP;
        }
        return Dp(minimumDp);
    }

    int Dp(float value) {
        return (int) Math.ceil(value * density);
    }

    private View BuildContent(
            RectAdLayoutEngine.LayoutPlan plan
          , boolean probe
          , AssetViews outViews
          , Drawable mainImage) {
        AssetViews views = outViews != null ? outViews : new AssetViews();
        int gap = GapForTier(plan.tier);
        FrameLayout root = new FrameLayout(activity);

        LinearLayout outer = new LinearLayout(activity);
        views.outer = outer;
        outer.setOrientation(LinearLayout.VERTICAL);
        outer.setGravity(Gravity.CENTER);
        // The corner clearance, spent here once for everything the column
        // holds - media band, side rail, texts, button. The scrim template
        // spends none here: the creative's blurred copy runs under the curve, the
        // picture over it and the block in front each keep the clearance on
        // their own.
        boolean mediaIsBackground = plan.template
                == RectAdLayoutEngine.TEMPLATE_MEDIA_BACKGROUND;
        onVeil = mediaIsBackground;
        int outerInset = mediaIsBackground ? 0 : cornerInsetPx;
        outer.setPadding(outerInset, outerInset, outerInset, outerInset);

        if (!plan.showMedia) {
            root.setBackgroundColor(AdTheme.Surface(activity));
            outer.setPadding(outerInset, outerInset + BadgeHeightPx(plan),
                    outerInset, outerInset);
            boolean inlineAction = plan.height < Dp(160);
            LinearLayout text = BuildIdentityAndText(views, plan, probe, !inlineAction);
            if (inlineAction) {
                LinearLayout row = new LinearLayout(activity);
                row.setGravity(Gravity.CENTER_VERTICAL);
                row.addView(text, new LinearLayout.LayoutParams(0, -2, 1f));
                AddCallToAction(row, views, plan, Dp(plan.actionGapDp), false);
                outer.addView(row, new LinearLayout.LayoutParams(-1, -2));
                views.insetContent = text;
                return FinishContentRoot(root, outer, views, plan);
            }
            views.insetContent = text;
            views.insetContentAvoidsBadges = false;
            outer.addView(text, new LinearLayout.LayoutParams(-1, -2));
            return FinishContentRoot(root, outer, views, plan);
        }

        if (mediaIsBackground) {
            View backgroundMedia = CreateMediaView(
                    plan
                  , views
                  , probe
                  , mainImage);
            // Its ground is the creative's blurred copy, which the root
            // paints over the whole cell (BuildNativeAdView): beside the
            // MediaView, never inside it - the SDK owns the MediaView's
            // children and they do not survive binding.
            // The fitted creative uses the whole frame; no inset ring.
            FrameLayout.LayoutParams backgroundMediaParams =
                    new FrameLayout.LayoutParams(
                            ViewGroup.LayoutParams.MATCH_PARENT
                          , ViewGroup.LayoutParams.MATCH_PARENT);
            backgroundMediaParams.setMargins(
                    0, 0, 0, 0);
            root.addView(backgroundMedia, backgroundMediaParams);

            View veil = new View(activity);
            root.addView(veil, new FrameLayout.LayoutParams(-1, -1));
            LinearLayout scrim = new LinearLayout(activity);
            views.headline = CreateText(nativeAd.getHeadline(), HeadlineSp(plan), true, NO_POLICY_TEXT_LIMIT_UNITS);
            scrim.addView(views.headline);
            AddIcon(scrim, views, plan.tier, gap, probe);
            AddBodyAndOptional(scrim, views, plan);
            AddCallToAction(scrim, views, plan, gap, true);
            views.scrim = scrim;
            views.attributionRow = ScrimContent.Arrange(scrim, views.headline,
                    views.advertiser, views.rating, views.body, views.icon,
                    views.callToAction, plan.width,
                    plan.height - BadgeHeightPx(plan) - BadgeEdgeInsetPx(), views.attribution, plan.height);
            ProtectionScrim.Attach(veil, scrim);
            outer.setGravity(Gravity.BOTTOM | Gravity.LEFT);
            outer.addView(scrim, new LinearLayout.LayoutParams(-1, -2));
            return FinishContentRoot(root, outer, views, plan);
        }

        View mediaView = CreateMediaView(
                plan
              , views
              , probe
              , mainImage);
        if (plan.template
                == RectAdLayoutEngine.TEMPLATE_MEDIA_LEFT) {
            if (plan.renderVideo) {
                BuildVideoMediaLeftContent(
                        outer
                      , mediaView
                      , views
                      , plan
                      , probe);
                return FinishContentRoot(root, outer, views, plan);
            }

            LinearLayout row = new LinearLayout(activity);
            row.setOrientation(LinearLayout.HORIZONTAL);
            row.setGravity(Gravity.CENTER_VERTICAL);
            LinearLayout.LayoutParams mediaLayoutParams =
                    new LinearLayout.LayoutParams(
                            plan.mediaWidth
                          , plan.mediaHeight);
            mediaLayoutParams.setMarginEnd(gap);
            row.addView(FrameBadgesOnMedia(mediaView, views), mediaLayoutParams);

            boolean callToActionBelow = plan.callToActionBelow;
            LinearLayout content = BuildIdentityAndText(
                    views
                  , plan
                  , probe
                  , !callToActionBelow);
            views.insetContent = content;
            views.insetContentAvoidsBadges = false;
            row.addView(
                    content
                  , new LinearLayout.LayoutParams(
                        0
                      , ViewGroup.LayoutParams.WRAP_CONTENT
                      , 1f));
            outer.addView(
                    row
                  , new LinearLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT
                      , ViewGroup.LayoutParams.WRAP_CONTENT));
            if (callToActionBelow) {
                AddCallToAction(outer, views, plan, gap, true);
                views.backdropFoot = row;
            }
            return FinishContentRoot(root, outer, views, plan);
        }

        if (plan.template
                == RectAdLayoutEngine.TEMPLATE_MEDIA_RIGHT) {
            LinearLayout row = new LinearLayout(activity);
            row.setOrientation(LinearLayout.HORIZONTAL);
            row.setGravity(Gravity.CENTER_VERTICAL);

            boolean callToActionBelow = plan.callToActionBelow;
            LinearLayout content = BuildIdentityAndText(
                    views
                  , plan
                  , probe
                  , !callToActionBelow);
            views.insetContent = content;
            views.insetContentAvoidsBadges = false;
            row.addView(
                    content
                  , new LinearLayout.LayoutParams(
                        0
                      , ViewGroup.LayoutParams.WRAP_CONTENT
                      , 1f));

            LinearLayout.LayoutParams sideMediaParams =
                    new LinearLayout.LayoutParams(
                            plan.mediaWidth
                          , plan.mediaHeight);
            sideMediaParams.setMarginStart(gap);
            row.addView(FrameBadgesOnMedia(mediaView, views), sideMediaParams);
            outer.addView(
                    row
                  , new LinearLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT
                      , ViewGroup.LayoutParams.WRAP_CONTENT));
            if (callToActionBelow) {
                AddCallToAction(outer, views, plan, gap, true);
                views.backdropFoot = row;
            }
            return FinishContentRoot(root, outer, views, plan);
        }

        // The image media takes the plan's size as its floor and absorbs
        // whatever height the slot has left over, so free space enlarges
        // the picture instead of sitting as an empty band inside the
        // text block. The minimums keep the engine's natural measure -
        // and so the validator's math - exactly the plan's.
        mediaView.setMinimumWidth(plan.mediaWidth);
        mediaView.setMinimumHeight(plan.mediaHeight);
        LinearLayout.LayoutParams mediaLayoutParams =
                new LinearLayout.LayoutParams(
                        plan.mediaWidth
                      , 0
                      , 1f);
        mediaLayoutParams.gravity = Gravity.CENTER_HORIZONTAL;
        mediaLayoutParams.bottomMargin = gap;
        if (mediaView instanceof IconMediaView) {
            // The band runs out through the column's edge clearance on
            // three sides: the icon takes what of it its corners leave clear
            // of the curve (IconMediaView).
            mediaLayoutParams.width = ViewGroup.LayoutParams.MATCH_PARENT;
            mediaLayoutParams.leftMargin = -outer.getPaddingLeft();
            mediaLayoutParams.rightMargin = -outer.getPaddingRight();
            mediaLayoutParams.topMargin = -outer.getPaddingTop();
            outer.setClipToPadding(false);
        }
        outer.addView(mediaView, mediaLayoutParams);

        LinearLayout content = BuildHeadlineAndActionStack(
                views
              , plan
              , probe);
        views.insetContent = content;
        views.insetContentAvoidsBadges = false;
        outer.addView(
                content
              , new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.WRAP_CONTENT));
        return FinishContentRoot(root, outer, views, plan);
    }

    private View FinishContentRoot(
            FrameLayout root
          , LinearLayout outer
          , AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        KeepIconMediaOffCurve(root, views);
        boolean fillsAvailableHeight =
                plan.template
                        == RectAdLayoutEngine.TEMPLATE_MEDIA_TOP
                || plan.template
                        == RectAdLayoutEngine
                                .TEMPLATE_MEDIA_BACKGROUND;
        root.addView(
                outer
              , new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , fillsAvailableHeight
                            ? ViewGroup.LayoutParams.MATCH_PARENT
                            : ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.CENTER));
        AddBadgeOverlays(root, views);
        ConfigureInsetContent(views, plan);
        ConfigureBadgeOverlays(views, plan);
        ApplyMarkDodges(views, plan);
        AllocateListing(views, plan);
        return root;
    }

    // No text may lie under the AdChoices mark. A text the layout puts there
    // gives up just the width it shares with the mark, through its right
    // margin - width is cheaper than height in a small cell - and the tree is
    // laid out again, since a narrower text may wrap and push another under
    // the mark.
    void DodgeAdChoicesMark(
            ProbeLayout probe
          , RectAdLayoutEngine.LayoutPlan plan
          , int width
          , int height) {
        plan.headlineMarkDodge = 0;
        plan.bodyMarkDodge = 0;
        plan.advertiserMarkDodge = 0;
        plan.ratingMarkDodge = 0;
        plan.callToActionMarkDodge = 0;
        ApplyMarkDodges(probe.views, plan);
        if (probe.views.adChoicesReserve == null) return;

        AssetViews views = probe.views;
        for (int pass = 0; pass < AD_CHOICES_DODGE_PASSES; ++pass) {
            probe.root.measure(
                    View.MeasureSpec.makeMeasureSpec(
                            width
                          , View.MeasureSpec.EXACTLY)
                  , View.MeasureSpec.makeMeasureSpec(
                            height
                          , View.MeasureSpec.EXACTLY));
            probe.root.layout(0, 0, width, height);
            Rect mark = BoundsIn(probe.root, views.adChoicesReserve);
            if (mark == null) return;

            int headline = MarkOverlapPx(probe.root, views.headline, mark);
            int body = MarkOverlapPx(probe.root, views.body, mark);
            int advertiser =
                    MarkOverlapPx(probe.root, views.advertiser, mark);
            int rating = MarkOverlapPx(probe.root, views.rating, mark);
            int callToAction =
                    MarkOverlapPx(probe.root, views.callToAction, mark);
            if (headline + body + advertiser + rating + callToAction == 0) {
                return;
            }
            plan.headlineMarkDodge += headline;
            plan.bodyMarkDodge += body;
            plan.advertiserMarkDodge += advertiser;
            plan.ratingMarkDodge += rating;
            plan.callToActionMarkDodge += callToAction;
            ApplyMarkDodges(views, plan);
        }
    }

    private int MarkOverlapPx(View root, View view, Rect mark) {
        if (view == null || view.getVisibility() != View.VISIBLE) return 0;

        Rect bounds = BoundsIn(root, view);
        if (bounds == null || !Rect.intersects(bounds, mark)) return 0;
        return bounds.right - mark.left + Dp(AD_CHOICES_DODGE_GAP_DP);
    }

    private static Rect BoundsIn(View root, View descendant) {
        if (!(root instanceof ViewGroup) || descendant == null) return null;

        Rect rect = new Rect(
                0
              , 0
              , descendant.getWidth()
              , descendant.getHeight());
        try {
            ((ViewGroup) root).offsetDescendantRectToMyCoords(
                    descendant
                  , rect);
        } catch (IllegalArgumentException exception) {
            return null;
        }
        return rect;
    }

    private static void ApplyMarkDodges(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        ApplyMarkDodge(views, views.headline, plan.headlineMarkDodge);
        ApplyMarkDodge(views, views.body, plan.bodyMarkDodge);
        ApplyMarkDodge(views, views.advertiser, plan.advertiserMarkDodge);
        ApplyMarkDodge(views, views.rating, plan.ratingMarkDodge);
        ApplyMarkDodge(
                views
              , views.callToAction
              , plan.callToActionMarkDodge);
    }

    private static void ApplyMarkDodge(
            AssetViews views
          , View view
          , int dodge) {
        if (view == null
                || !(view.getLayoutParams()
                        instanceof ViewGroup.MarginLayoutParams)) {
            return;
        }

        ViewGroup.MarginLayoutParams params =
                (ViewGroup.MarginLayoutParams) view.getLayoutParams();
        Integer base = views.baseRightMargins.get(view);
        if (base == null) {
            base = params.rightMargin;
            views.baseRightMargins.put(view, base);
        }
        if (params.rightMargin == base + dodge) return;

        params.rightMargin = base + dodge;
        view.setLayoutParams(params);
    }

    // One anchor per block: where the icon stands alone above the text,
    // the text centers under it. A centered icon over left-aligned lines
    // reads as two blocks that never agreed with each other.
    private void CentreBlockUnderIcon(AssetViews views) {
        CentreUnderIcon(views.headline);
        CentreUnderIcon(views.body);
        CentreUnderIcon(views.advertiser);
        CentreUnderIcon(views.rating);
    }

    private static void CentreUnderIcon(View view) {
        if (view == null) return;

        if (view instanceof TextView) {
            ((TextView) view).setGravity(Gravity.CENTER_HORIZONTAL);
        }
        ViewGroup.LayoutParams params = view.getLayoutParams();
        if (params instanceof LinearLayout.LayoutParams) {
            ((LinearLayout.LayoutParams) params).gravity =
                    Gravity.CENTER_HORIZONTAL;
            view.setLayoutParams(params);
        } else if (params instanceof FrameLayout.LayoutParams) {
            // The headline stands in its own slot.
            ((FrameLayout.LayoutParams) params).gravity =
                    Gravity.CENTER_HORIZONTAL;
            view.setLayoutParams(params);
        }
    }

    // The picture in a frame of its own size, which the badge and the
    // AdChoices reserve join (AddBadgeOverlays) so they keep its corners
    // wherever the row places it.
    private View FrameBadgesOnMedia(View mediaView, AssetViews views) {
        // The stand-in slot carries its corner marks.
        if (mediaView instanceof IconMediaView) return mediaView;

        FrameLayout frame = new FrameLayout(activity);
        frame.addView(
                mediaView
              , new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.MATCH_PARENT));
        views.badgeHost = frame;
        // The probe sizes the slot for each plan: the frame, the picture
        // filling it.
        views.mediaSlot = frame;
        return frame;
    }

    private void AddBadgeOverlays(
            FrameLayout root
          , AssetViews views) {
        FrameLayout host = views.badgeHost != null ? views.badgeHost : root;
        views.attribution = new NativeTextView(activity);
        views.attribution.setText(ATTRIBUTION_TEXT);
        views.attribution.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        views.attribution.setTextColor(AdTheme.ATTRIBUTION_TEXT);
        views.attribution.setGravity(Gravity.CENTER);
        views.attribution.setIncludeFontPadding(false);
        views.attribution.setPadding(0, 0, 0, 0);
        views.attribution.setClickable(false);
        views.attribution.setFocusable(false);
        GradientDrawable attributionBackground = new GradientDrawable();
        attributionBackground.setShape(GradientDrawable.RECTANGLE);
        attributionBackground.setColor(AdTheme.ATTRIBUTION);
        views.attribution.setBackground(attributionBackground);
        if (views.attributionRow != null) {
            LinearLayout.LayoutParams badge = new LinearLayout.LayoutParams(Dp(26), Dp(18));
            badge.rightMargin = Dp(8);
            views.attributionRow.addView(views.attribution, 0, badge);
        } else host.addView(views.attribution);

        if (nativeAd.getAdChoicesInfo() != null) {
            views.adChoicesReserve = new View(activity);
            views.adChoicesReserve.setClickable(false);
            views.adChoicesReserve.setFocusable(false);
            host.addView(views.adChoicesReserve);
        }
    }

    private void ConfigureInsetContent(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        if (views.insetContent == null) return;

        if (plan.template
                    == RectAdLayoutEngine.TEMPLATE_MEDIA_LEFT
                && plan.renderVideo) {
            int edgePadding = Dp(VIDEO_RAIL_EDGE_PADDING_DP);
            views.insetContent.setPadding(
                    edgePadding, edgePadding, edgePadding, edgePadding);
            return;
        }

        // Only the badge strip is reserved - the badges have to stay visible.
        // Everything else meets the column's edge, the way the badges
        // already do; the corner clearance is the outer column's padding,
        // spent once, so nothing is added here.
        int topPadding = views.insetContentAvoidsBadges
                ? BadgeHeightPx(plan)
                : 0;
        views.insetContent.setPadding(0, topPadding, 0, 0);
        // The column beside the media is at least as tall as the media, so
        // its spacer can drop the button to the media's foot, and taller when
        // its texts need it: held to the media height, it would cut off what
        // does not fit while the measured height said all was well.
        if (RectAdLayoutEngine.IsMediaSide(plan.template)) {
            views.insetContent.setMinimumHeight(plan.mediaHeight);
        }
    }


    private void ConfigureBadgeOverlays(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        int badgeHeight = BadgeHeightPx(plan);
        // The badges sit on the root, outside the outer column, so they
        // carry the corner clearance themselves - on every template, the
        // scrim one included: only the picture runs under the curve. On the
        // picture's frame they are flush: the outer column already stands
        // the picture clear of the curve.
        int edgeInset = views.badgeHost != null ? 0 : BadgeEdgeInsetPx();
        if (views.attribution != null) {
            int attributionWidth = AttributionWidthPx(plan, badgeHeight);
            views.attribution.setTextSize(
                    TypedValue.COMPLEX_UNIT_PX
                  , Math.max(
                        1f
                      , 11 * density * badgeHeight
                        / Math.max(1, (int) (ATTRIBUTION_HEIGHT_DP * density))));
            FrameLayout.LayoutParams attributionParams =
                    new FrameLayout.LayoutParams(
                            attributionWidth
                          , badgeHeight
                          , Gravity.TOP | Gravity.LEFT);
            attributionParams.leftMargin = views.attributionTop >= 0
                    ? views.attributionLeft
                    : edgeInset;
            attributionParams.topMargin = views.attributionTop >= 0
                    ? views.attributionTop
                    : edgeInset;
            if (views.attributionRow == null) views.attribution.setLayoutParams(attributionParams);
        }
        if (views.adChoicesReserve != null) {
            int markSize = Dp(AD_CHOICES_MARK_DP);
            FrameLayout.LayoutParams adChoicesParams =
                    new FrameLayout.LayoutParams(
                            Math.min(markSize, plan.width)
                          , Math.min(markSize, plan.height)
                          , Gravity.TOP | Gravity.RIGHT);
            adChoicesParams.rightMargin = edgeInset;
            adChoicesParams.topMargin = edgeInset;
            views.adChoicesReserve.setLayoutParams(adChoicesParams);
        }
    }

    private int BadgeHeightPx(RectAdLayoutEngine.LayoutPlan plan) {
        return Math.max(MIN_ATTRIBUTION_SIZE_PX,
                Math.min((int) (ATTRIBUTION_HEIGHT_DP * density), Math.min(plan.width, plan.height)));
    }

    private int AttributionWidthPx(
            RectAdLayoutEngine.LayoutPlan plan
          , int badgeHeight) {
        int desiredWidth = Math.round(
                badgeHeight * ATTRIBUTION_ASPECT_RATIO);
        int maximumWidth = Math.max(
                MIN_ATTRIBUTION_SIZE_PX
              , plan.width - badgeHeight);
        return Clamp(
                desiredWidth
              , MIN_ATTRIBUTION_SIZE_PX
              , Math.min(Dp(ATTRIBUTION_WIDTH_DP), maximumWidth));
    }

    int VideoRailMinimumHeightPx(RectAdLayoutEngine.LayoutPlan plan) {
        return Math.max(VideoRailIconSizeForTier(plan.tier),
                CallToActionHeightPx(plan)) + 2 * Dp(VIDEO_RAIL_EDGE_PADDING_DP);
    }

    private int VideoRailHeightPx(RectAdLayoutEngine.LayoutPlan plan) {
        int height = Math.max(0, plan.height - 2 * cornerInsetPx);
        return plan.callToActionBelow
                ? height - plan.mediaHeight - GapForTier(plan.tier)
                : height;
    }

    private void BuildVideoMediaLeftContent(
            LinearLayout outer
          , View mediaView
          , AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , boolean probe) {
        int gap = GapForTier(plan.tier);
        LinearLayout row = new LinearLayout(activity);
        row.setOrientation(plan.callToActionBelow
                ? LinearLayout.VERTICAL : LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER);
        LinearLayout.LayoutParams mediaParams = new LinearLayout.LayoutParams(
                plan.mediaWidth, plan.mediaHeight);
        mediaParams.gravity = Gravity.CENTER;
        if (plan.callToActionBelow) mediaParams.bottomMargin = gap;
        else mediaParams.rightMargin = gap;
        row.addView(FrameBadgesOnMedia(mediaView, views), mediaParams);

        LinearLayout rail = BuildVideoSideRail(views, plan, probe);
        views.videoRail = rail;
        views.insetContent = rail;
        views.insetContentAvoidsBadges = false;
        row.addView(rail, new LinearLayout.LayoutParams(
                plan.callToActionBelow ? ViewGroup.LayoutParams.MATCH_PARENT : 0,
                VideoRailHeightPx(plan), plan.callToActionBelow ? 0f : 1f));
        outer.addView(row, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                plan.height - 2 * cornerInsetPx));
    }

    private LinearLayout BuildVideoSideRail(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , boolean probe) {
        int gap = GapForTier(plan.tier);
        boolean bottom = plan.callToActionBelow;
        LinearLayout rail = new LinearLayout(activity);
        rail.setOrientation(bottom ? LinearLayout.HORIZONTAL : LinearLayout.VERTICAL);
        rail.setGravity(Gravity.CENTER_VERTICAL | Gravity.START);
        AddSizedIcon(rail, views, VideoRailIconSizeForTier(plan.tier),
                bottom ? Math.max(gap, Dp(8)) : 0, probe);
        if (!bottom && views.icon != null) {
            LinearLayout.LayoutParams iconParams =
                    (LinearLayout.LayoutParams) views.icon.getLayoutParams();
            iconParams.bottomMargin = gap;
            views.icon.setLayoutParams(iconParams);
        }
        LinearLayout texts = new LinearLayout(activity);
        texts.setOrientation(LinearLayout.VERTICAL);
        texts.setGravity(Gravity.CENTER_VERTICAL | Gravity.START);
        views.headline = CreateText(nativeAd.getHeadline(), HeadlineSp(plan),
                true, NO_POLICY_TEXT_LIMIT_UNITS);
        ApplyTextMode(plan.marqueeHeadline, views.headline, HeadlineMaxLines(plan));
        views.headline.setIncludeFontPadding(false);
        views.headline.setGravity(Gravity.START | Gravity.CENTER_VERTICAL);
        texts.addView(views.headline, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        AddBodyAndOptional(texts, views, plan);
        rail.addView(texts, new LinearLayout.LayoutParams(
                bottom ? 0 : ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT, bottom ? 1f : 0f));
        AddCallToAction(rail, views, plan, gap, !bottom);
        if (views.callToAction != null) {
            views.callToAction.setSingleLine(false);
            views.callToAction.setMaxLines(2);
            views.callToAction.setGravity(Gravity.CENTER);
            if (bottom) {
                LinearLayout.LayoutParams ctaParams =
                        (LinearLayout.LayoutParams) views.callToAction.getLayoutParams();
                ctaParams.width = ViewGroup.LayoutParams.WRAP_CONTENT;
                ctaParams.height = CallToActionHeightPx(plan);
                ctaParams.topMargin = 0;
                ctaParams.leftMargin = gap;
                views.callToAction.setLayoutParams(ctaParams);
            }
        }
        if (views.body != null) {
            int edge = Dp(VIDEO_RAIL_EDGE_PADDING_DP);
            int railWidth = plan.width - 2 * cornerInsetPx
                    - (bottom ? 0 : plan.mediaWidth + gap) - 2 * edge;
            int railHeight = VideoRailHeightPx(plan) - 2 * edge;
            int widthSpec = View.MeasureSpec.makeMeasureSpec(Math.max(1, railWidth),
                    View.MeasureSpec.EXACTLY);
            int freeSpec = View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED);
            for (int lines = BodyMaxLines(plan); lines >= 1; --lines) {
                views.body.setMaxLines(lines);
                rail.measure(widthSpec, freeSpec);
                if (rail.getMeasuredHeight() <= railHeight) break;
            }
            if (rail.getMeasuredHeight() > railHeight) {
                views.body.setVisibility(View.GONE);
                rail.measure(widthSpec, freeSpec);
            }
            if (rail.getMeasuredHeight() > railHeight && views.icon != null) {
                views.icon.setVisibility(View.GONE);
            }
        }
        return rail;
    }

    private boolean IconNeedsOwnRow(RectAdLayoutEngine.LayoutPlan plan, int width) {
        if (width < Dp(MIN_ICON_ROW_TEXT_WIDTH_DP)) return true;
        TextView probe = CreateText(nativeAd.getHeadline(), HeadlineSp(plan), true, NO_POLICY_TEXT_LIMIT_UNITS);
        probe.setSingleLine(false);
        probe.setHorizontallyScrolling(false);
        // Four lines answer the only question: does the headline exceed three?
        probe.setMaxLines(4);
        probe.setEllipsize(TextUtils.TruncateAt.END);
        probe.measure(View.MeasureSpec.makeMeasureSpec(width, View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED));
        return probe.getLineCount() > 3;
    }

    private LinearLayout BuildIdentityAndText(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , boolean probe) {
        return BuildIdentityAndText(views, plan, probe, true);
    }

    private LinearLayout BuildIdentityAndText(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , boolean probe
          , boolean includeCallToAction) {
        int gap = GapForTier(plan.tier);
        LinearLayout content = new LinearLayout(activity);
        content.setOrientation(LinearLayout.VERTICAL);
        content.setGravity(Gravity.CENTER_VERTICAL);

        // The same floor the scrim template applies: the icon only shares
        // the headline's line while the line keeps a usable text width. In a
        // narrow column beside the media it stands alone instead, and the
        // texts follow below at the column's full width.
        int textColumnWidth =
                Math.max(0, plan.width - (plan.showMedia ? plan.mediaWidth + gap : 0)
                        - 2 * cornerInsetPx);
        boolean iconStandsAlone = plan.showIcon
                && HasRenderableIcon()
                && IconNeedsOwnRow(plan, textColumnWidth - IconSizeForTier(plan.tier) - gap);
        if (iconStandsAlone) {
            AddIcon(content, views, plan.tier, 0, probe);
            if (views.icon != null) {
                LinearLayout.LayoutParams iconParams =
                        (LinearLayout.LayoutParams)
                                views.icon.getLayoutParams();
                iconParams.gravity = Gravity.CENTER_HORIZONTAL;
                iconParams.bottomMargin = gap;
                views.icon.setLayoutParams(iconParams);
            }
        }

        LinearLayout identity = new LinearLayout(activity);
        identity.setOrientation(LinearLayout.HORIZONTAL);
        identity.setGravity(Gravity.CENTER_VERTICAL);
        if (plan.showIcon && !iconStandsAlone) {
            AddIcon(identity, views, plan.tier, gap, probe);
        }

        views.headline = CreateText(
                nativeAd.getHeadline()
              , HeadlineSp(plan)
              , true
              , NO_POLICY_TEXT_LIMIT_UNITS);
        ApplyTextMode(
                plan.marqueeHeadline
              , views.headline
              , HeadlineMaxLines(plan));
        views.headline.setIncludeFontPadding(false);
        FrameLayout headlineSlot = new FrameLayout(activity);
        headlineSlot.addView(
                views.headline
              , new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.WRAP_CONTENT
                  , ViewGroup.LayoutParams.WRAP_CONTENT));
        identity.addView(
                headlineSlot
              , new LinearLayout.LayoutParams(
                    0
                  , ViewGroup.LayoutParams.WRAP_CONTENT
                  , 1f));
        content.addView(
                identity
              , new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.WRAP_CONTENT));

        AddBodyAndOptional(content, views, plan);
        if (!plan.showMedia && views.icon != null && views.advertiser != null) {
            LinearLayout row = new LinearLayout(activity);
            row.setGravity(Gravity.CENTER_VERTICAL);
            int index = content.indexOfChild(views.advertiser);
            content.removeView(views.advertiser);
            row.addView(views.advertiser, new LinearLayout.LayoutParams(0, -2, 1f));
            content.addView(row, index, new LinearLayout.LayoutParams(-1, -2));
            views.attributionRow = row;
        }

        if (includeCallToAction) {
            AddCallToAction(content, views, plan, gap, true);
        }
        if (iconStandsAlone) CentreBlockUnderIcon(views);
        return content;
    }

    // Under the picture on top: the text centred in the band the picture
    // leaves, the button at the foot with the icon beside it.
    private LinearLayout BuildHeadlineAndActionStack(
            AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , boolean probe) {
        int gap = GapForTier(plan.tier);
        LinearLayout content = new LinearLayout(activity);
        content.setOrientation(LinearLayout.VERTICAL);
        content.setGravity(Gravity.CENTER_VERTICAL);

        // The text takes the whole band above the button and centres itself
        // in it rather than clinging to the top edge with the space left
        // underneath.
        LinearLayout textParent = new LinearLayout(activity);
        textParent.setOrientation(LinearLayout.VERTICAL);
        textParent.setGravity(Gravity.CENTER_VERTICAL);
        views.headline = CreateText(
                nativeAd.getHeadline()
              , HeadlineSp(plan)
              , true
              , NO_POLICY_TEXT_LIMIT_UNITS);
        ApplyTextMode(
                plan.marqueeHeadline
              , views.headline
              , HeadlineMaxLines(plan));
        textParent.addView(
                views.headline
              , new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.WRAP_CONTENT));
        AddBodyAndOptional(textParent, views, plan);
        content.addView(
                textParent
              , new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , 0
                  , 1f));

        LinearLayout actionRow = new LinearLayout(activity);
        actionRow.setOrientation(LinearLayout.HORIZONTAL);
        actionRow.setGravity(Gravity.CENTER_VERTICAL);
        if (views.icon == null) {
            if (plan.showIcon) {
                // The icon rides the button's row, so it takes the button's
                // height - a tier-sized icon would stretch the whole row and
                // spend height the media above it needs more.
                AddSizedIcon(
                        actionRow
                      , views
                      , Math.min(
                            IconSizeForTier(plan.tier)
                          , CallToActionHeightPx(plan))
                      , gap
                      , probe);
            }
        }
        AddCallToAction(actionRow, views, plan, gap, true);
        if (views.callToAction != null) {
            LinearLayout.LayoutParams callToActionParams =
                    (LinearLayout.LayoutParams)
                            views.callToAction.getLayoutParams();
            callToActionParams.width = 0;
            callToActionParams.weight = 1f;
            callToActionParams.setMarginStart(0);
            callToActionParams.topMargin = 0;
            views.callToAction.setLayoutParams(callToActionParams);
        }
        // With an icon beside it, the icon already fixes this row's height; a
        // shorter button saves nothing back and only breaks the row's line.
        // The button takes the icon's height and its label follows its box.
        if (views.callToAction != null
                && views.icon != null
                && views.icon.getParent() == actionRow) {
            int rowHeight = Math.min(
                    IconSizeForTier(plan.tier)
                  , CallToActionHeightPx(plan));
            views.callToAction.setMinHeight(rowHeight);
            views.callToAction.setMinimumHeight(rowHeight);
            ((CallToActionButton) views.callToAction)
                    .ApplyLabelSize(rowHeight);
        }

        LinearLayout.LayoutParams actionRowParams =
                new LinearLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT
                      , ViewGroup.LayoutParams.WRAP_CONTENT);
        actionRowParams.topMargin = Dp(plan.actionGapDp);
        content.addView(actionRow, actionRowParams);
        return content;
    }

    private void AddBodyAndOptional(
            LinearLayout parent
          , AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan) {
        if (plan.showAdvertiser) {
            views.advertiser = CreateText(
                    nativeAd.getAdvertiser()
                  , AdvertiserSp(plan)
                  , false
                  , NO_POLICY_TEXT_LIMIT_UNITS);
            views.advertiser.setTextColor(SecondaryTextColor());
            ApplyTextMode(
                    plan.marqueeSecondary
                  , views.advertiser
                  , AdvertiserMaxLines(plan));
            views.advertiser.setIncludeFontPadding(false);
            parent.addView(views.advertiser, WrapContentParams());
        }

        double starRating = ResolveStarRating();
        if (plan.showRating && starRating > 0d) {
            views.rating = CreateText(
                    String.format(Locale.US, "%.1f", starRating)
                  , OptionalSp(plan)
                  , false
                  , NO_POLICY_TEXT_LIMIT_UNITS);
            views.rating.setText(NativeAdStarRatingView.RatingText(
                    (float) starRating
                  , onVeil || AdTheme.IsDark(activity)));
            views.rating.setContentDescription(
                    NativeAdStarRatingView.RatingDescription((float) starRating));
            views.rating.setTextColor(SecondaryTextColor());
            parent.addView(views.rating, WrapContentParams());
        }
        String bodyValue = nativeAd.getBody();
        if (plan.showBody && !TextUtils.isEmpty(bodyValue)) {
            views.body = CreateText(
                    bodyValue
                  , BodySp(plan)
                  , false
                  , NO_POLICY_TEXT_LIMIT_UNITS);
            NativeLayoutRules.WatchBody(views.body);
            ApplyTextMode(
                    plan.marqueeBody
                  , views.body
                  , BodyMaxLines(plan));
            if (plan.bodyLineLimit > 0) views.body.setEllipsize(TextUtils.TruncateAt.END);
            views.body.setTextColor(SecondaryTextColor());
            views.body.setIncludeFontPadding(false);
            parent.addView(views.body, WrapContentParams());
        }

    }

    private int SecondaryTextColor() {
        return onVeil
                ? Color.parseColor(SECONDARY_TEXT_COLOR)
                : AdTheme.Grey(activity);
    }

    private static LinearLayout.LayoutParams WrapContentParams() {
        return new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT
              , ViewGroup.LayoutParams.WRAP_CONTENT);
    }

    private void AddIcon(
            LinearLayout parent
          , AssetViews views
          , int tier
          , int gap
          , boolean probe) {
        AddSizedIcon(
                parent
              , views
              , IconSizeForTier(tier)
              , gap
              , probe);
    }

    private void AddSizedIcon(
            LinearLayout parent
          , AssetViews views
          , int size
          , int gap
          , boolean probe) {
        NativeAd.Image iconAsset =
                nativeAd.getIcon();
        if (!HasRenderableIcon()) return;

        views.icon = new ImageView(activity);
        views.icon.setScaleType(ImageView.ScaleType.CENTER_INSIDE);
        views.icon.setImageDrawable(iconAsset.getDrawable());
        // The radius follows whatever size the plan settles on.
        AdTheme.ShapeIcon(views.icon);
        views.icon.setMinimumWidth(size);
        views.icon.setMinimumHeight(size);

        LinearLayout.LayoutParams layoutParams =
                new LinearLayout.LayoutParams(size, size);
        layoutParams.setMarginEnd(gap);
        parent.addView(views.icon, layoutParams);
    }

    private void AddCallToAction(
            LinearLayout parent
          , AssetViews views
          , RectAdLayoutEngine.LayoutPlan plan
          , int gap
          , boolean fullWidth) {
        String callToActionValue = nativeAd.getCallToAction();
        if (TextUtils.isEmpty(callToActionValue)) return;

        // A translucent theme keeps the platform's Material button chrome
        // out of the call to action; it paints its own background below.
        views.callToAction = new CallToActionButton(
                new ContextThemeWrapper(
                        activity
                      , android.R.style.Theme_Translucent_NoTitleBar));
        views.callToAction.setText(
                RectAdLayoutValidator.TruncatePolicyText(
                        callToActionValue
                      , NO_POLICY_TEXT_LIMIT_UNITS));
        views.callToAction.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        views.callToAction.setAllCaps(false);
        views.callToAction.setGravity(Gravity.CENTER);
        views.callToAction.setSingleLine(false);
        views.callToAction.setHorizontallyScrolling(false);
        views.callToAction.setEllipsize(TextUtils.TruncateAt.END);
        views.callToAction.setHyphenationFrequency(
                Layout.HYPHENATION_FREQUENCY_FULL);
        views.callToAction.setIncludeFontPadding(false);
        int callToActionMinWidth =
                Math.min(Dp(CTA_MIN_WIDTH_DP), plan.width / 2);
        views.callToAction.setMinWidth(callToActionMinWidth);
        views.callToAction.setMinimumWidth(callToActionMinWidth);
        int callToActionHeight = CallToActionHeightPx(plan);
        views.callToAction.setMinHeight(callToActionHeight);
        views.callToAction.setMinimumHeight(callToActionHeight);
        int verticalPadding = CtaVerticalPadding(plan.tier);
        ((CallToActionButton) views.callToAction)
                .ApplyLabelSize(callToActionHeight);
        int horizontalPadding = CtaHorizontalPadding(plan.tier);
        views.callToAction.setPadding(
                horizontalPadding
              , verticalPadding
              , horizontalPadding
              , verticalPadding);
        views.callToAction.setTextColor(Color.parseColor(CTA_TEXT_COLOR));
        GradientDrawable callToActionBackground = new GradientDrawable();
        callToActionBackground.setShape(GradientDrawable.RECTANGLE);
        callToActionBackground.setColor(AdTheme.Primary(activity));
        // A pill: the radius is past any height the tiers give the button.
        callToActionBackground.setCornerRadius(Dp(1000));
        views.callToAction.setStateListAnimator(null);
        // The full-screen ad gets this for free from the platform button
        // background; this one paints its own, so the pressed state has to come
        // back with it or the button looks dead under a finger.
        views.callToAction.setBackground(
                new RippleDrawable(
                        ColorStateList.valueOf(
                                Color.parseColor(CTA_RIPPLE_COLOR))
                      , callToActionBackground
                      , callToActionBackground));

        LinearLayout.LayoutParams layoutParams =
                new LinearLayout.LayoutParams(
                        fullWidth
                                ? ViewGroup.LayoutParams.MATCH_PARENT
                                : ViewGroup.LayoutParams.WRAP_CONTENT
                       , callToActionHeight);
        layoutParams.gravity = Gravity.CENTER;
        ((NativeCallToActionButton) views.callToAction).compact = !fullWidth;
        if (fullWidth) layoutParams.topMargin = Dp(plan.actionGapDp);
        else layoutParams.setMarginStart(gap);
        parent.addView(views.callToAction, layoutParams);
    }

    private View CreateMediaView(
            RectAdLayoutEngine.LayoutPlan plan
          , AssetViews views
          , boolean probe
          , Drawable mainImage) {
        if (plan.iconMedia) return CreateIconMedia(plan, views);

        // The primary asset is always registered as a MediaView. Registering an
        // ImageView through setImageView() is what makes AdMob stop filling the
        // unit, not drawing the pixels with an ImageView.
        MediaView mediaView = new MediaView(activity);
        // The picture is always shown whole, on a see-through ground: what
        // the fitted picture leaves shows the creative's blurred copy behind
        // it (CreativeBackdrop).
        mediaView.setBackgroundColor(Color.TRANSPARENT);
        boolean heightFill = plan.template == RectAdLayoutEngine.TEMPLATE_MEDIA_BACKGROUND
                && mainImage != null && mainImage.getIntrinsicHeight() > 0
                && mainImage.getIntrinsicWidth() / (float) mainImage.getIntrinsicHeight()
                        > plan.width / (float) plan.height;
        ImageView.ScaleType imageScale = heightFill
                ? ImageView.ScaleType.CENTER_CROP : ImageView.ScaleType.FIT_CENTER;
        mediaView.setImageScaleType(imageScale);
        views.media = mediaView;
        views.mediaSlot = mediaView;
        if (probe) return mediaView;

        if (plan.renderVideo) {
            MediaContent mediaContent = nativeAd.getMediaContent();
            if (mediaContent == null || !mediaContent.hasVideoContent()) {
                throw new IllegalStateException(MEDIA_CONTENT_REQUIRED_MESSAGE);
            }
            mediaView.setMediaContent(mediaContent);
            return mediaView;
        }

        // Still fallback, drawn through a child of the MediaView exactly as
        // OverlayAdContentView does. Handing MediaContent to this view
        // instead would let a video creative auto-play in a slot that is below
        // the video size minimum.
        if (mainImage == null) {
            throw new IllegalStateException(
                    "Main image is required for an image fallback layout");
        }
        ImageView fallbackImageView = new ImageView(activity);
        fallbackImageView.setScaleType(imageScale);
        fallbackImageView.setAdjustViewBounds(false);
        fallbackImageView.setImageDrawable(mainImage);
        mediaView.addView(
                fallbackImageView
              , new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT
                  , ViewGroup.LayoutParams.MATCH_PARENT));
        return mediaView;
    }

    // No MediaView: the slot is the icon's. On a plan without the icon's own
    // cell this is the icon, and registered as it. The marks sit on the
    // icon's corners, on every template.
    private View CreateIconMedia(
            RectAdLayoutEngine.LayoutPlan plan
          , AssetViews views) {
        IconMediaView slot =
                new IconMediaView(activity, nativeAd.getIcon().getDrawable());
        if (!plan.showIcon) views.icon = slot.icon;
        views.media = slot;
        views.mediaSlot = slot;
        views.badgeHost = slot;
        return slot;
    }

    // The icon standing in for the picture keeps its corners off the cell's
    // curve, whichever template holds it.
    private void KeepIconMediaOffCurve(View root, AssetViews views) {
        if (views.media instanceof IconMediaView) {
            ((IconMediaView) views.media).Within(root, roundCornerPx);
        }
    }

    // Two modes, no middle ground. Wrapped: the value is laid out in full over
    // as many lines as it is allowed, and if it does not fit the candidate is
    // rejected rather than cut. Scrolling: one line that marquees, so the whole
    // value is still readable and the layout gets its height back. The timings
    // are the platform's own - 1200ms still, 30dp per second, 1200ms before it
    // repeats - the cadence every Android app that does this uses. The mode is
    // per text - the plan carries separate flags for the headline and for the
    // secondary lines - so the headline stays whole while a body scrolls.
    private void ApplyTextMode(
            boolean marquee
          , TextView text
          , int maxLines) {
        if (text == null) return;

        if (marquee) {
            text.setSingleLine(true);
            text.setMaxLines(1);
            text.setHorizontallyScrolling(true);
            text.setEllipsize(TextUtils.TruncateAt.MARQUEE);
            text.setMarqueeRepeatLimit(-1);
            text.setSelected(true);
            // The scrolling line fades at its ends rather than cutting a letter in
            // half at the edge.
            text.setHorizontalFadingEdgeEnabled(true);
            text.setFadingEdgeLength(Math.round(12 * text.getResources().getDisplayMetrics().density));
            return;
        }

        // One allowed line is not a license to scroll: a single-line text that
        // fits - or can be nudged to fit - is shown still and whole, and only
        // the ladder's scrolling rungs may move it.
        text.setSingleLine(maxLines <= 1);
        text.setMaxLines(Math.max(1, maxLines));
        text.setHorizontallyScrolling(false);
        text.setEllipsize(TextUtils.TruncateAt.END);
        text.setSelected(false);
    }

    private int HeadlineMaxLines(
            RectAdLayoutEngine.LayoutPlan plan) {
        // The fit ladder measures the whole candidate before accepting it.
        int height = plan.renderVideo ? VideoRailHeightPx(plan) : plan.height;
        return Math.max(1, height / Math.max(1, Dp(HEADLINE_MIN_SP)));
    }

    // Beside the media and under it the body takes the lines it needs: the
    // space bounds it through the fit ladder, and the media grows only into
    // what the whole text leaves.
    private int BodyMaxLines(
            RectAdLayoutEngine.LayoutPlan plan) {
        if (plan.bodyLineLimit > 0) return plan.bodyLineLimit;
        int height = plan.renderVideo ? VideoRailHeightPx(plan) : plan.height;
        return Math.max(1, height / Math.max(1, Dp(SECONDARY_MIN_SP)));
    }

    private int AdvertiserMaxLines(
            RectAdLayoutEngine.LayoutPlan plan) {
        int height = plan.renderVideo ? VideoRailHeightPx(plan) : plan.height;
        return Math.max(1, height / Math.max(1, Dp(SECONDARY_MIN_SP)));
    }

    private boolean ShouldPrioritizeMediaSize(
            RectAdLayoutEngine.LayoutPlan plan) {
        if (plan.renderVideo) return true;
        if (!RectAdLayoutEngine.IsMediaSide(plan.template)) {
            return false;
        }

        // Beside the picture the column has the cell's whole height whatever
        // the picture's size: its lines are bounded by the fit ladder, which
        // scrolls a text only when the wrapped one does not fit.
        return plan.tier == RectAdLayoutEngine.TIER_COMPACT;
    }

    private TextView CreateText(
            String value
          , float sizeSp
          , boolean bold
          , int policyTextLimitUnits) {
        TextView text = new NativeTextView(activity);
        text.setText(
                RectAdLayoutValidator.TruncatePolicyText(
                        value
                      , policyTextLimitUnits));
        text.setTextColor(onVeil ? Color.WHITE : AdTheme.Ink(activity));
        text.setTextSize(sizeSp);
        text.setSingleLine(false);
        text.setHorizontallyScrolling(false);
        text.setHyphenationFrequency(Layout.HYPHENATION_FREQUENCY_FULL);
        if (bold) text.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        // An asset the creative never sent is not a blank line to
        // reserve: it leaves no trace at all.
        if (value == null || value.trim().isEmpty()) {
            text.setVisibility(View.GONE);
        }
        return text;
    }


    private int IconSizeForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) return Dp(24);
        if (tier == RectAdLayoutEngine.TIER_REGULAR) return Dp(36);
        return Dp(48);
    }

    private int VideoRailIconSizeForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) {
            return Dp(VIDEO_RAIL_ICON_COMPACT_DP);
        }
        if (tier == RectAdLayoutEngine.TIER_REGULAR) {
            return Dp(VIDEO_RAIL_ICON_REGULAR_DP);
        }
        return Dp(VIDEO_RAIL_ICON_ROOMY_DP);
    }

    private int VideoRailCallToActionHeightForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) {
            return Dp(VIDEO_RAIL_CTA_HEIGHT_COMPACT_DP);
        }
        if (tier == RectAdLayoutEngine.TIER_REGULAR) {
            return Dp(VIDEO_RAIL_CTA_HEIGHT_REGULAR_DP);
        }
        return Dp(VIDEO_RAIL_CTA_HEIGHT_ROOMY_DP);
    }

    // Every text size passes through the plan's scale, so a candidate that has
    // to shrink to fit shrinks as a whole and keeps its proportions.
    private float Scaled(
            RectAdLayoutEngine.LayoutPlan plan
          , float sizeSp) {
        return sizeSp * Math.max(0.1f, plan.textScale);
    }

    float HeadlineSp(
            RectAdLayoutEngine.LayoutPlan plan) {
        return Math.max(
                HEADLINE_MIN_SP
              , Scaled(plan, HeadlineSpForTier(plan.tier)))
                * plan.headlineNudge;
    }

    private float BodySp(RectAdLayoutEngine.LayoutPlan plan) {
        return Math.max(
                SECONDARY_MIN_SP
              , Scaled(plan, BodySpForTier(plan.tier)))
                * plan.bodyNudge;
    }

    private float AdvertiserSp(RectAdLayoutEngine.LayoutPlan plan) {
        return OptionalSp(plan) * plan.advertiserNudge;
    }

    private float OptionalSp(RectAdLayoutEngine.LayoutPlan plan) {
        return Math.max(
                SECONDARY_MIN_SP
              , Scaled(plan, OptionalSpForTier(plan.tier)));
    }

    private float HeadlineSpForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) return 14f;
        if (tier == RectAdLayoutEngine.TIER_REGULAR) return 16f;
        return 17f;
    }

    private float BodySpForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) return 12f;
        if (tier == RectAdLayoutEngine.TIER_REGULAR) return 13f;
        return 14f;
    }

    private float OptionalSpForTier(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) return 11f;
        return 12f;
    }

    int CallToActionHeightPx(
            RectAdLayoutEngine.LayoutPlan plan) {
        return Dp(plan.actionHeightDp);
    }

    private int CtaVerticalPadding(int tier) {
        if (tier == RectAdLayoutEngine.TIER_COMPACT) return Dp(1);
        if (tier == RectAdLayoutEngine.TIER_REGULAR) return Dp(2);
        return Dp(4);
    }

    private int CtaHorizontalPadding(int tier) {
        int tierPadding;
        if (tier == RectAdLayoutEngine.TIER_COMPACT) {
            tierPadding = Dp(3);
        } else if (tier == RectAdLayoutEngine.TIER_REGULAR) {
            tierPadding = Dp(8);
        } else {
            tierPadding = Dp(10);
        }
        return Math.min(
                tierPadding
              , Math.round(slotShortSidePx * CELL_CTA_PADDING_RATIO));
    }

    private static int Clamp(int value, int min, int max) {
        return Math.max(min, Math.min(max, value));
    }
}