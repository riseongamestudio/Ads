package com.riseon.ads.admobnative;

import android.graphics.drawable.Drawable;
import android.text.Layout;
import android.text.TextUtils;
import android.util.Log;
import android.util.TypedValue;
import android.view.View;
import android.widget.TextView;

import com.google.android.gms.ads.MediaContent;
import com.google.android.gms.ads.nativead.NativeAd;

import java.util.ArrayList;

final class RectAdLayoutEngine {
    // Media templates also host the centred text-only fallback.
    static final int TEMPLATE_MEDIA_LEFT = 0;
    static final int TEMPLATE_MEDIA_TOP = 1;
    // The media is the whole slot, everything else lives on a protection scrim
    // over its bottom edge. This is the template that serves squarish slots
    // where neither a media band nor a media column fits beside the text.
    static final int TEMPLATE_MEDIA_BACKGROUND = 2;
    // Mirror of MEDIA_LEFT. On both, the badge and the AdChoices mark stand
    // on the picture's top corners, so the text column keeps no strip.
    static final int TEMPLATE_MEDIA_RIGHT = 3;
    private static final int TEMPLATE_COUNT = TEMPLATE_MEDIA_RIGHT + 1;
    private static final int[] MEDIA_TEMPLATES = {
            TEMPLATE_MEDIA_LEFT
          , TEMPLATE_MEDIA_TOP
          , TEMPLATE_MEDIA_BACKGROUND
          , TEMPLATE_MEDIA_RIGHT
    };

    static final int TIER_COMPACT = 0;
    static final int TIER_REGULAR = 1;
    static final int TIER_ROOMY = 2;

    private static final String TAG = "RectAd";
    private static final float MIN_NATIVE_AD_DP = 32f;
    private static final int WIDTH_REFINEMENT_PASSES = 4;
    private static final int WIDTH_REFINEMENT_SAMPLES = 6;
    private static final int MEDIA_EXPANSION_ITERATIONS = 14;
    private static final int SIDE_ICON_FIT_ITERATIONS = 6;
    private static final int OPTIONAL_BODY = 1;
    private static final int OPTIONAL_ADVERTISER = 1 << 1;
    private static final int OPTIONAL_RATING = 1 << 2;
    // The icon is optional in exactly the way body, advertiser and rating
    // are. It is the widest of them, so in a narrow slot dropping it is
    // often what leaves the headline enough room to satisfy its minimum.
    private static final int OPTIONAL_ICON = 1 << 3;
    private static final int OPTIONAL_VARIANT_COUNT = 1 << 4;
    private static final int MIN_VISIBLE_TEXT_SLOT_PX = 1;
    private static final int MAX_EXPANDED_MEDIA_PLANS = 8;
    // Size is what a player sees, so it is scored as drawn: the headline by
    // the size it ends up at, the media by the share of the cell it visibly
    // takes. Assets come first, so the whole headline range (6-17sp) and a
    // full cell of media together stay under one asset: size picks between
    // layouts showing the same things, never between showing and dropping.
    private static final long HEADLINE_SP_WEIGHT = 400L;
    private static final long MEDIA_AREA_PERCENT_WEIGHT = 50L;
    private static final float UNKNOWN_VIDEO_ASPECT_RATIO = 1f;
    private static final float DEFAULT_IMAGE_ASPECT_RATIO = 1.91f;
    private static final float MIN_MEDIA_ASPECT_RATIO = 0.2f;
    private static final float MAX_MEDIA_ASPECT_RATIO = 5f;
    // Within one layout, whole always beats moving when nothing else is
    // traded away: a text a hair too long for its lines is shrunk alone, in
    // small steps down to a floor, before any rung is allowed to scroll it.
    private static final float NUDGE_TEXT_STEP = 0.92f;
    private static final float NUDGE_TEXT_FLOOR = 0.7f;
    private static final int NUDGE_TEXT_MAX_STEPS = 5;
    private static final int TEXT_MODE_WRAPPED = 0;
    private static final int TEXT_MODE_SECONDARY_MARQUEE = 1;
    private static final int TEXT_MODE_ALL_MARQUEE = 2;
    // Text is worth more still than moving, and worth more big than small -
    // in that order only while it stays readable. Whole text gets the first
    // rungs down to 0.7x; past that, one secondary line scrolling at a larger
    // size beats dragging the entire group into illegibility just so a long
    // body can sit whole, so the scrolling rungs interleave from there. A
    // scrolling rung still always sits below a size that wrapping has already
    // failed at, and the headline joins the scroll only after every stiller
    // rung is exhausted. Rungs whose mode has no text to act on are skipped.
    private static final int[] TEXT_LADDER_MODES = {
            TEXT_MODE_WRAPPED
          , TEXT_MODE_WRAPPED
          , TEXT_MODE_WRAPPED
          , TEXT_MODE_SECONDARY_MARQUEE
          , TEXT_MODE_SECONDARY_MARQUEE
          , TEXT_MODE_WRAPPED
          , TEXT_MODE_SECONDARY_MARQUEE
          , TEXT_MODE_ALL_MARQUEE
          , TEXT_MODE_ALL_MARQUEE
          , TEXT_MODE_ALL_MARQUEE
    };
    private static final float[] TEXT_LADDER_SCALES = {
            1f, 0.85f, 0.7f, 0.8f, 0.65f, 0.55f, 0.5f, 0.8f, 0.65f, 0.5f
    };

    static final class LayoutPlan {
        int template;
        int tier;
        boolean showMedia;
        boolean renderVideo;
        // The media slot shows the icon, and no MediaView is registered: the
        // creative has no picture, or none of its picture's layouts fits the
        // cell at the 120dp the policy holds a MediaView to. Leaving the
        // picture out is allowed; a main image or video is not a required
        // asset.
        boolean iconMedia;
        boolean showBody;
        boolean showAdvertiser;
        boolean showRating;
        boolean showIcon;
        // On a side template, the button in a row of its own under the
        // picture's row rather than in the text column beside it. Both are
        // tried: a picture the cell's full height beside the text and the
        // button, or one sized to leave the button its row.
        boolean callToActionBelow;
        int width;
        int height;
        int mediaWidth;
        int mediaHeight;
        int measuredContentHeight;
        int actionHeightDp = 48;
        int actionGapDp = 12;
        float textScale = 1f;
        // Marquee is decided per text, not per plan: the headline only ever
        // scrolls after scrolling just the secondary lines was not enough,
        // so a layout never moves more text than the space actually demands.
        boolean marqueeHeadline;
        boolean marqueeSecondary;
        boolean marqueeBody;
        int bodyLineLimit;
        // How far each text was shrunk on the probe to show whole
        // (NudgeCutTextsWhole), replayed on the tree bound for real.
        float headlineNudge = 1f;
        float bodyNudge = 1f;
        float advertiserNudge = 1f;
        // Right margins that keep each text clear of the AdChoices mark,
        // found on the probe and replayed on the tree bound for real.
        int headlineMarkDodge;
        int bodyMarkDodge;
        int advertiserMarkDodge;
        int ratingMarkDodge;
        int callToActionMarkDodge;
        long score;
    }

    // Text scale and marquee mode are not part of the key: ConfigureProbeLayout
    // re-applies them to a cached tree, so one tree serves the whole scale
    // ladder instead of a fresh build per attempt.
    private static final class CachedProbeLayout {
        final RectAdViewFactory.ProbeLayout probe;
        final boolean showBody;
        final boolean showAdvertiser;
        final boolean showRating;
        final boolean showIcon;
        final boolean callToActionBelow;
        final int actionHeightDp;
        final int actionGapDp;

        CachedProbeLayout(
                RectAdViewFactory.ProbeLayout probe
              , LayoutPlan plan) {
            this.probe = probe;
            showBody = plan.showBody;
            showAdvertiser = plan.showAdvertiser;
            showRating = plan.showRating;
            showIcon = plan.showIcon;
            callToActionBelow = plan.callToActionBelow;
            actionHeightDp = plan.actionHeightDp;
            actionGapDp = plan.actionGapDp;
        }
    }

    private final NativeAd nativeAd;
    private int requestedX;
    private int requestedY;
    private final int requestedWidth;
    private final int requestedHeight;
    private final RectAdViewFactory viewFactory;
    private final RectAdLayoutValidator validator;
    private final ArrayList<CachedProbeLayout> probeLayouts =
            new ArrayList<>();
    private final String[] rejectionReasons = new String[TEMPLATE_COUNT];

    RectAdLayoutEngine(
            NativeAd nativeAd
          , int requestedX
          , int requestedY
          , int requestedWidth
          , int requestedHeight
          , RectAdViewFactory viewFactory
          , RectAdLayoutValidator validator) {
        this.nativeAd = nativeAd;
        this.requestedX = requestedX;
        this.requestedY = requestedY;
        this.requestedWidth = requestedWidth;
        this.requestedHeight = requestedHeight;
        this.viewFactory = viewFactory;
        this.validator = validator;
    }

    void SetPosition(int xPx, int yPx) {
        requestedX = xPx;
        requestedY = yPx;
    }

    LayoutPlan ChoosePlan(
            int screenWidth
          , int screenHeight
          , boolean hasVideo
          , boolean hasMainImage) {
        ArrayList<LayoutPlan> plans = ChoosePlans(
                screenWidth
              , screenHeight
              , hasVideo
              , hasMainImage);
        return plans.isEmpty() ? null : plans.get(0);
    }

    ArrayList<LayoutPlan> ChoosePlans(
            int screenWidth
          , int screenHeight
          , boolean hasVideo
          , boolean hasMainImage) {
        ResetRejectionReasons();
        ArrayList<LayoutPlan> plans = new ArrayList<>();
        int minAdPx = viewFactory.Dp(MIN_NATIVE_AD_DP);
        if (requestedWidth < minAdPx || requestedHeight < minAdPx) {
            Log.e(
                    TAG
                  , "Rect ad requested rect is below the "
                            + MIN_NATIVE_AD_DP + "dp minimum");
            return plans;
        }
        int desiredWidth = Math.min(screenWidth, requestedWidth);
        int desiredHeight = Math.min(screenHeight, requestedHeight);
        if (desiredWidth < minAdPx || desiredHeight < minAdPx) {
            Log.e(
                    TAG
                  , "Rect ad content surface clamps requested rect below the "
                            + MIN_NATIVE_AD_DP + "dp minimum");
            return plans;
        }

        ArrayList<Integer> widths = new ArrayList<>();
        int widthStep = 1;
        AddWidth(widths, desiredWidth, screenWidth);

        // Video takes a video layout or none: Google serves video only into
        // a MediaView of 120dp or more, and the validator flags any smaller
        // one, or none, once the bound ad carries video. A rect that cannot
        // host one fails the layout, and the pool offers the ad to its other
        // places (NativeAdPool). A picture takes its own layouts; only when
        // none of them fits does the icon stand in for it, in the same
        // layouts. A creative with no picture starts there.
        ArrayList<LayoutPlan> variants = new ArrayList<>();
        if (hasVideo) {
            CollectVariants(
                    variants
                  , true
                  , false
                  , widths
                  , desiredWidth
                  , desiredHeight
                  , screenWidth
                  , screenHeight);
        } else {
            if (hasMainImage) {
                CollectVariants(
                        variants
                      , false
                      , false
                      , widths
                      , desiredWidth
                      , desiredHeight
                      , screenWidth
                      , screenHeight);
            }
            if (variants.isEmpty() && viewFactory.HasRenderableIcon()) {
                CollectVariants(
                        variants
                      , false
                      , true
                      , widths
                      , desiredWidth
                      , desiredHeight
                      , screenWidth
                      , screenHeight);
            }
            if (variants.isEmpty()) {
                // No compliant media/stand-in slot: retain a supplied icon
                // in the centered identity/listing composition instead.
                for (int tier = TIER_COMPACT; tier <= TIER_ROOMY; ++tier) {
                    for (int mask = 0; mask < OPTIONAL_ICON; ++mask) {
                        UpdateVariantBest(variants, EvaluatePlan(TEMPLATE_MEDIA_TOP, tier,
                                false, false, false,
                                (mask & OPTIONAL_BODY) != 0,
                                (mask & OPTIONAL_ADVERTISER) != 0,
                                (mask & OPTIONAL_RATING) != 0,
                                viewFactory.HasRenderableIcon(), false, desiredWidth, desiredWidth, desiredHeight,
                                screenWidth, screenHeight));
                    }
                }
            }
        }

        AddRefinedPlans(
                plans
              , variants
              , widthStep
              , desiredWidth
              , desiredHeight
              , screenWidth
              , screenHeight);
        FinalizePlanList(plans);

        Clear();
        return plans;
    }


    // Every variant of one kind of media: each optional asset on or off, at
    // every tier and width, the best of each kept.
    private void CollectVariants(
            ArrayList<LayoutPlan> variants
          , boolean video
          , boolean iconMedia
          , ArrayList<Integer> widths
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight) {
        // A compact CTA is considered only after every standard layout fails.
        for (int height : new int[] {48, 44, 40, 36, 32}) {
            actionHeightForSearch = height;
            CollectVariantsAtActionHeight(variants, video, iconMedia, widths,
                    desiredWidth, desiredHeight, screenWidth, screenHeight);
            if (!variants.isEmpty()) break;
        }
        actionHeightForSearch = 0;
    }

    private int actionHeightForSearch;

    private void CollectVariantsAtActionHeight(
            ArrayList<LayoutPlan> variants
          , boolean video
          , boolean iconMedia
          , ArrayList<Integer> widths
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight) {
        boolean hasBody = !TextUtils.isEmpty(nativeAd.getBody());
        boolean hasAdvertiser =
                !TextUtils.isEmpty(nativeAd.getAdvertiser());
        boolean hasRating = viewFactory.HasValidStarRating();
        boolean hasIcon = viewFactory.HasRenderableIcon();
        for (int tier = TIER_COMPACT; tier <= TIER_ROOMY; ++tier) {
            for (int width : widths) {
                for (int optionalMask = 0;
                     optionalMask < OPTIONAL_VARIANT_COUNT;
                     ++optionalMask) {
                    boolean showBody =
                            (optionalMask & OPTIONAL_BODY) != 0;
                    boolean showAdvertiser =
                            (optionalMask & OPTIONAL_ADVERTISER) != 0;
                    boolean showRating =
                            (optionalMask & OPTIONAL_RATING) != 0;
                    boolean showIcon =
                            (optionalMask & OPTIONAL_ICON) != 0;
                    if ((showBody && !hasBody)
                            || (showAdvertiser && !hasAdvertiser)
                            || (showRating && !hasRating)
                            || (showIcon && !hasIcon)) {
                        continue;
                    }

                    // Video never serves as a background: a veil over a
                    // playing video is a viewability problem, not a
                    // layout.
                    if (video) {
                        for (int below = 0; below < 2; ++below) {
                            UpdateVariantBest(
                                    variants
                                  , EvaluatePlan(
                                        TEMPLATE_MEDIA_LEFT
                                      , tier
                                      , true
                                      , true
                                      , false
                                      , showBody
                                      , showAdvertiser
                                      , showRating
                                      , showIcon
                                      , below == 1
                                      , width
                                      , desiredWidth
                                      , desiredHeight
                                      , screenWidth
                                      , screenHeight));
                        }
                        continue;
                    }
                    for (int template : MEDIA_TEMPLATES) {
                        // The icon never serves as one either: veiled under
                        // the text it shows nothing the text's own icon does
                        // not.
                        if (iconMedia
                                && template == TEMPLATE_MEDIA_BACKGROUND) {
                            continue;
                        }
                        // Standing in as the picture, the icon is shown
                        // once: a second copy beside the headline repeats it.
                        if (iconMedia && showIcon) continue;
                        int ways = IsMediaSide(template) ? 2 : 1;
                        for (int below = 0; below < ways; ++below) {
                            UpdateVariantBest(
                                    variants
                                  , EvaluatePlan(
                                        template
                                      , tier
                                      , true
                                      , false
                                      , iconMedia
                                      , showBody
                                      , showAdvertiser
                                      , showRating
                                      , showIcon
                                      , below == 1
                                      , width
                                      , desiredWidth
                                      , desiredHeight
                                      , screenWidth
                                      , screenHeight));
                        }
                    }
                }
            }
        }
    }

    private void AddRefinedPlans(
            ArrayList<LayoutPlan> destination
          , ArrayList<LayoutPlan> variants
          , int widthStep
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight) {
        for (LayoutPlan variant : variants) {
            LayoutPlan refined = RefinePlanWidth(
                    variant
                  , widthStep
                  , desiredWidth
                  , desiredHeight
                  , screenWidth
                  , screenHeight);
            if (refined != null) destination.add(refined);
        }
    }

    private void FinalizePlanList(ArrayList<LayoutPlan> plans) {
        SortPlansByScore(plans);
        PruneDominatedPlans(plans);
        int expandedMediaPlans = 0;
        // The best of each arrangement grows whatever its rank: a picture
        // beside the text starts at its floor and ranks low until grown.
        boolean[] familyGrown = new boolean[2 * TEMPLATE_COUNT];
        for (int index = 0; index < plans.size(); ++index) {
            LayoutPlan plan = plans.get(index);
            if (!plan.showMedia) continue;

            int family = 2 * plan.template + (plan.callToActionBelow ? 1 : 0);
            boolean firstOfFamily = !familyGrown[family];
            familyGrown[family] = true;
            if (!firstOfFamily
                    && expandedMediaPlans >= MAX_EXPANDED_MEDIA_PLANS) {
                continue;
            }

            LayoutPlan expanded = ExpandMediaWithinPlan(plan);
            if (expanded != null) plans.set(index, expanded);
            ++expandedMediaPlans;
        }
        SortPlansByScore(plans);
        // Spend available wrapping space before accepting a moving body.
        if (!plans.isEmpty()) {
            LayoutPlan first = plans.get(0);
            if (first.showBody && first.marqueeSecondary && !first.renderVideo) {
                for (int index = 1; index < plans.size(); ++index) {
                    LayoutPlan wrapped = plans.get(index);
                    if (wrapped.marqueeSecondary || wrapped.marqueeHeadline
                            || wrapped.width != first.width || wrapped.height != first.height
                            || wrapped.showMedia != first.showMedia
                            || wrapped.renderVideo != first.renderVideo
                            || wrapped.iconMedia != first.iconMedia
                            || wrapped.showBody != first.showBody
                            || wrapped.showAdvertiser != first.showAdvertiser
                            || wrapped.showRating != first.showRating
                            || wrapped.showIcon != first.showIcon
                            || wrapped.actionHeightDp < first.actionHeightDp) continue;
                    plans.remove(index);
                    plans.add(0, wrapped);
                    break;
                }
            }
        }
    }

    void Clear() {
        probeLayouts.clear();
    }

    String DescribeLastRejections() {
        StringBuilder result = new StringBuilder();
        for (int template = 0; template < rejectionReasons.length; ++template) {
            String reason = rejectionReasons[template];
            if (reason == null) continue;
            if (result.length() > 0) result.append("; ");
            result.append(TemplateName(template))
                    .append('=')
                    .append(reason);
        }
        return result.toString();
    }

    private LayoutPlan EvaluatePlan(
            int template
          , int tier
          , boolean showMedia
          , boolean renderVideo
          , boolean iconMedia
          , boolean showBody
          , boolean showAdvertiser
          , boolean showRating
          , boolean showIcon
          , boolean callToActionBelow
          , int candidateWidth
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight) {
        // Measure the standard before allowing a compact exception.
        for (int actionHeight : actionHeightForSearch > 0
                ? new int[] {actionHeightForSearch} : new int[] {48, 44, 40, 36, 32}) {
            for (int actionGap : new int[] {12, 8}) {
                LayoutPlan result = EvaluateActionPlan(template, tier, showMedia, renderVideo, iconMedia, showBody, showAdvertiser, showRating, showIcon, callToActionBelow, candidateWidth, desiredWidth, desiredHeight, screenWidth, screenHeight, actionHeight, actionGap);
                if (result != null) return result;
            }
        }
        return null;
    }

    private LayoutPlan EvaluateActionPlan(
            int template
          , int tier
          , boolean showMedia
          , boolean renderVideo
          , boolean iconMedia
          , boolean showBody
          , boolean showAdvertiser
          , boolean showRating
          , boolean showIcon
          , boolean callToActionBelow
          , int candidateWidth
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight, int actionHeight, int actionGap) {
        int minWidth = viewFactory.MinimumWidth(
                tier
              , showMedia ? viewFactory.MediaFloorPx(iconMedia, template) : 0);
        if (candidateWidth < minWidth) {
            RecordRejection(
                    template
                  , tier
                  , "width " + candidateWidth + "px < " + minWidth + "px");
            return null;
        }
        int width = candidateWidth;
        if (width <= 0 || width > screenWidth) {
            RecordRejection(
                    template
                  , tier
                  , "width " + width + "px is outside screen width "
                            + screenWidth + "px");
            return null;
        }

        LayoutPlan plan = new LayoutPlan();
        plan.template = template;
        plan.tier = tier;
        plan.showMedia = showMedia;
        plan.renderVideo = renderVideo;
        plan.iconMedia = iconMedia;
        plan.showBody = showBody
                && !TextUtils.isEmpty(nativeAd.getBody());
        plan.showAdvertiser = showAdvertiser
                && !TextUtils.isEmpty(nativeAd.getAdvertiser());
        plan.showIcon = showIcon;
        // Video may put its entire listing below; side listings keep the CTA.
        plan.callToActionBelow = callToActionBelow && IsMediaSide(template) && renderVideo;
        plan.showRating = showRating
                && viewFactory.HasValidStarRating();
        if (renderVideo) {
            plan.showIcon = viewFactory.HasRenderableIcon();
        }
        plan.width = width;

        plan.height = desiredHeight;
        plan.actionHeightDp = actionHeight;
        plan.actionGapDp = actionGap;
        if (renderVideo && !ResolveVideoRail(plan)) return null;
        if (!ResolveMediaDimensions(plan)) return null;
        if (showMedia && !renderVideo && template != TEMPLATE_MEDIA_BACKGROUND) {
            MediaFloorGeometry floor = MediaFloorGeometry.Floor(
                    viewFactory.MediaFloorPx(iconMedia, template), MediaAspectRatio(plan));
            if (ContentWidth(plan) < floor.width || ContentHeight(plan) < floor.height) return null;
            if (template == TEMPLATE_MEDIA_TOP && ContentHeight(plan) < floor.height
                    + viewFactory.CallToActionHeightPx(plan) + viewFactory.GapForTier(tier)) return null;
        }
        if (!renderVideo && IsMediaSide(template)
                && desiredHeight > viewFactory.Dp(180)
                && ContentWidth(plan) - plan.mediaWidth - viewFactory.GapForTier(tier)
                        < viewFactory.Dp(160)) return null;
        // Shrinking to fit mutates the media dimensions on the plan. Each
        // rung of the ladder has to start from the resolved size, or a shrink
        // that a later validation rejects poisons every attempt after it.
        int baseMediaWidth = plan.mediaWidth;
        int baseMediaHeight = plan.mediaHeight;

        int naturalContentHeight = 0;
        String lastFailure = null;
        boolean fitted = false;
        // Text is shown whole or it scrolls; it is never left cut off. The
        // ladder decides which, per rung: see TEXT_LADDER_MODES for the order
        // in which stillness and size are traded away.
        boolean hasSecondaryText = plan.showBody || plan.showAdvertiser;
        for (int rung = 0; rung < TEXT_LADDER_MODES.length; ++rung) {
            int textMode = TEXT_LADDER_MODES[rung];
            if (textMode == TEXT_MODE_SECONDARY_MARQUEE
                    && !hasSecondaryText) {
                continue;
            }
            plan.marqueeHeadline = textMode == TEXT_MODE_ALL_MARQUEE;
            plan.marqueeSecondary = !renderVideo && textMode != TEXT_MODE_WRAPPED;
            plan.marqueeBody = plan.marqueeSecondary;
            plan.bodyLineLimit = 0;
            if (renderVideo && plan.showBody && plan.marqueeHeadline) continue;
            plan.textScale = TEXT_LADDER_SCALES[rung];
            plan.headlineNudge = 1f;
            plan.bodyNudge = 1f;
            plan.advertiserNudge = 1f;
            plan.mediaWidth = baseMediaWidth;
            plan.mediaHeight = baseMediaHeight;
            RectAdViewFactory.ProbeLayout probeLayout =
                    GetProbeLayout(plan);
            viewFactory.ConfigureProbeLayout(probeLayout, plan);
            viewFactory.DodgeAdChoicesMark(
                    probeLayout
                  , plan
                  , width
                  , desiredHeight);
            View finalProbe = probeLayout.root;
            naturalContentHeight = MeasureNaturalContentHeight(
                    finalProbe
                  , width);
            if (naturalContentHeight > desiredHeight) {
                naturalContentHeight = ShrinkImageToFitHeight(
                        plan
                      , probeLayout
                      , width
                      , desiredHeight
                      , naturalContentHeight);
            }
            if (naturalContentHeight > desiredHeight) {
                lastFailure = "natural height " + naturalContentHeight
                        + "px > " + desiredHeight + "px at text x"
                        + plan.textScale;
                continue;
            }

            finalProbe.measure(
                    View.MeasureSpec.makeMeasureSpec(
                            width
                          , View.MeasureSpec.EXACTLY)
                  , View.MeasureSpec.makeMeasureSpec(
                            desiredHeight
                          , View.MeasureSpec.EXACTLY));
            finalProbe.layout(0, 0, width, desiredHeight);
            NudgeCutTextsWhole(
                    finalProbe
                  , probeLayout.views
                  , plan
                  , width
                  , desiredHeight);
            if (!validator.ValidateAssetGeometry(
                    finalProbe
                  , probeLayout.views
                  , plan
                  , false)) {
                String validationReason = validator.GetLastFailureReason();
                int sideNaturalHeight = FitSideIconToText(
                        plan
                      , probeLayout
                      , width
                      , desiredHeight);
                if (sideNaturalHeight >= 0) {
                    naturalContentHeight = sideNaturalHeight;
                    fitted = true;
                    break;
                }
                lastFailure = (validationReason == null
                        ? "asset geometry rejected"
                        : validationReason) + " at text x" + plan.textScale;
                continue;
            }

            fitted = true;
            break;
        }
        if (!fitted) {
            RecordRejection(template, tier, lastFailure);
            return null;
        }

        if (plan.showBody && plan.marqueeBody && !plan.renderVideo) {
            plan.marqueeBody = false;
            int bestLines = 0;
            for (int lines = 2; lines <= 8; lines++) {
                plan.bodyLineLimit = lines;
                RectAdViewFactory.ProbeLayout wrapped = GetProbeLayout(plan);
                viewFactory.ConfigureProbeLayout(wrapped, plan);
                int wrappedHeight = MeasureNaturalContentHeight(wrapped.root, width);
                wrapped.root.measure(View.MeasureSpec.makeMeasureSpec(width, View.MeasureSpec.EXACTLY),
                        View.MeasureSpec.makeMeasureSpec(desiredHeight, View.MeasureSpec.EXACTLY));
                wrapped.root.layout(0, 0, width, desiredHeight);
                if (wrappedHeight > desiredHeight
                        || !validator.ValidateAssetGeometry(wrapped.root, wrapped.views, plan, false)) break;
                bestLines = lines;
                naturalContentHeight = wrappedHeight;
                if (wrapped.views.body.getLineCount() < lines) break;
            }
            plan.marqueeBody = bestLines == 0;
            plan.bodyLineLimit = bestLines;
            viewFactory.ConfigureProbeLayout(GetProbeLayout(plan), plan);
        }
        plan.measuredContentHeight = naturalContentHeight;

        long movement = Math.abs(
                (long) Clamp(
                        requestedX
                      , 0
                      , Math.max(0, screenWidth - width))
                        - (long) requestedX)
                + Math.abs(
                (long) Clamp(
                        requestedY
                      , 0
                      , Math.max(0, screenHeight - desiredHeight))
                        - (long) requestedY);
        long whitespace = WhitespacePx(plan);
        int richness = 0;
        if (showMedia) richness += 8;
        if (renderVideo) richness += 3;
        if (plan.showBody) richness += 1;
        if (plan.showAdvertiser) richness += 1;
        if (plan.showRating) richness += 1;
        if (plan.showIcon) richness += 1;

        int preferredTier = viewFactory.PreferredTier(
                desiredWidth
              , desiredHeight);
        long tierPenalty = Math.abs(tier - preferredTier);
        // Weighted between a tier step and an asset, counted per scrolling
        // text: a layout that scrolls loses to one that shows the same text
        // whole, and one that scrolls everything loses to one that keeps its
        // headline still, but neither ever loses to a layout carrying fewer
        // assets. Scrolling is a price paid for an element, not a preference
        // of its own.
        long marqueePenalty = 0;
        if (plan.marqueeHeadline) ++marqueePenalty;
        if (plan.marqueeSecondary && hasSecondaryText) ++marqueePenalty;
        // Media sits on the left by preference - most people are
        // right-handed, so the text and the button belong under the thumb.
        // The mirror stays available for when only it fits, but it never wins
        // a tie.
        long sidePenalty =
                plan.template == TEMPLATE_MEDIA_RIGHT ? 1 : 0;
        // The background template is how media survives a cell that no band
        // layout can host, not a first choice: its picture sits under the veil
        // and the text, so it earns no media area, and the penalty keeps it
        // below a band showing the same assets.
        long backgroundPenalty =
                plan.template == TEMPLATE_MEDIA_BACKGROUND ? 6_000L : 0L;
        plan.score = movement * 1_000_000L
                + whitespace * 100L
                + tierPenalty * 1_000L
                + marqueePenalty * 3_000L
                + sidePenalty * 500L
                + backgroundPenalty
                - VisibleMediaPercent(plan) * MEDIA_AREA_PERCENT_WEIGHT
                - Math.round(viewFactory.HeadlineSp(plan) * HEADLINE_SP_WEIGHT)
                - richness * 10_000L;
        if (renderVideo) {
            plan.score -= (long) plan.mediaWidth * plan.mediaHeight * 1_000_000L;
        }
        return plan;
    }

    // Unused area, in rows of the cell's width: the band left under the
    // content, and beside a media band narrower than the column - the strips
    // either side of a picture on top are as empty as a gap under it.
    private long WhitespacePx(LayoutPlan plan) {
        long whitespace =
                Math.max(0, plan.height - plan.measuredContentHeight);
        if (plan.template == TEMPLATE_MEDIA_TOP
                && plan.showMedia
                && plan.width > 0) {
            whitespace += (long) Math.max(
                            0
                          , ContentWidth(plan) - plan.mediaWidth)
                    * plan.mediaHeight
                    / plan.width;
        }
        return whitespace;
    }

    private static long VisibleMediaPercent(LayoutPlan plan) {
        if (!plan.showMedia
                || plan.template == TEMPLATE_MEDIA_BACKGROUND
                || plan.width <= 0
                || plan.height <= 0) {
            return 0;
        }
        return Math.min(
                100L
              , 100L * plan.mediaWidth * plan.mediaHeight
                        / ((long) plan.width * plan.height));
    }

    // Beside the text the icon standing in for the picture gives way to it:
    // text that is not whole beside the icon at its starting size gets the
    // width of the largest icon, down to the icon's floor, it is whole
    // beside, before the rung gives up. The natural height at that icon, or
    // -1 when not even the floor leaves the text whole.
    private int FitSideIconToText(
            LayoutPlan plan
          , RectAdViewFactory.ProbeLayout probeLayout
          , int width
          , int desiredHeight) {
        if (!IsMediaSide(plan.template)
                || !plan.iconMedia
                || plan.mediaWidth <= 0
                || plan.mediaHeight <= 0) {
            return -1;
        }

        int floor = viewFactory.MediaFloorPx(true, plan.template);
        int startHeight = plan.mediaHeight;
        if (startHeight <= floor) return -1;

        double aspect = plan.mediaWidth / (double) plan.mediaHeight;
        if (TrySideIconHeight(plan, probeLayout, width, desiredHeight, floor, aspect) < 0) {
            return -1;
        }
        int best = floor;
        int low = floor + 1;
        int high = startHeight - 1;
        for (int iteration = 0;
             iteration < SIDE_ICON_FIT_ITERATIONS && low <= high;
             ++iteration) {
            int middle = (low + high) / 2;
            if (TrySideIconHeight(plan, probeLayout, width, desiredHeight, middle, aspect) >= 0) {
                best = middle;
                low = middle + 1;
            } else {
                high = middle - 1;
            }
        }
        // The probe and the plan's nudges left as the size chosen has them.
        return TrySideIconHeight(plan, probeLayout, width, desiredHeight, best, aspect);
    }

    // The natural height with the icon this tall, or -1 when the text beside
    // it is not whole.
    private int TrySideIconHeight(
            LayoutPlan plan
          , RectAdViewFactory.ProbeLayout probeLayout
          , int width
          , int desiredHeight
          , int height
          , double aspect) {
        plan.mediaHeight = height;
        plan.mediaWidth = Math.max(1, (int) Math.ceil(height * aspect));
        plan.headlineNudge = 1f;
        plan.bodyNudge = 1f;
        plan.advertiserNudge = 1f;
        viewFactory.ConfigureProbeLayout(probeLayout, plan);
        viewFactory.DodgeAdChoicesMark(
                probeLayout
              , plan
              , width
              , desiredHeight);
        View root = probeLayout.root;
        int naturalHeight = MeasureNaturalContentHeight(root, width);
        if (naturalHeight > desiredHeight) return -1;

        root.measure(
                View.MeasureSpec.makeMeasureSpec(
                        width
                      , View.MeasureSpec.EXACTLY)
              , View.MeasureSpec.makeMeasureSpec(
                        desiredHeight
                      , View.MeasureSpec.EXACTLY));
        root.layout(0, 0, width, desiredHeight);
        NudgeCutTextsWhole(
                root
              , probeLayout.views
              , plan
              , width
              , desiredHeight);
        return validator.ValidateAssetGeometry(
                root
              , probeLayout.views
              , plan
              , false)
                ? naturalHeight
                : -1;
    }

    // A still image gives up size before the plan gives up the image: on top
    // it frees height for the text below, beside the text it fits a cell
    // shorter than the tier's media size. Never under the media floor.
    private int ShrinkImageToFitHeight(
            LayoutPlan plan
          , RectAdViewFactory.ProbeLayout probeLayout
          , int width
          , int desiredHeight
          , int originalNaturalHeight) {
        if ((plan.template != TEMPLATE_MEDIA_TOP
                        && !IsMediaSide(plan.template))
                || !plan.showMedia
                || plan.renderVideo
                || plan.mediaWidth <= 0
                || plan.mediaHeight <= 0) {
            return originalNaturalHeight;
        }

        int originalMediaWidth = plan.mediaWidth;
        int originalMediaHeight = plan.mediaHeight;
        // The validator holds the slot to its floor, so shrinking below it
        // manufactures plans that can never validate.
        int minimumMediaSide =
                viewFactory.MediaFloorPx(plan.iconMedia, plan.template);
        double minimumScale = Math.max(
                minimumMediaSide / (double) originalMediaWidth
              , minimumMediaSide / (double) originalMediaHeight);
        if (minimumScale >= 1.0) return originalNaturalHeight;

        plan.mediaWidth = Math.max(
                minimumMediaSide
              , (int) Math.ceil(originalMediaWidth * minimumScale));
        plan.mediaHeight = Math.max(
                minimumMediaSide
              , (int) Math.ceil(originalMediaHeight * minimumScale));
        viewFactory.ConfigureProbeLayout(probeLayout, plan);
        int minimumNaturalHeight = MeasureNaturalContentHeight(
                probeLayout.root
              , width);
        if (minimumNaturalHeight > desiredHeight) {
            plan.mediaWidth = originalMediaWidth;
            plan.mediaHeight = originalMediaHeight;
            viewFactory.ConfigureProbeLayout(probeLayout, plan);
            return originalNaturalHeight;
        }

        int bestMediaWidth = plan.mediaWidth;
        int bestMediaHeight = plan.mediaHeight;
        int bestNaturalHeight = minimumNaturalHeight;
        java.util.HashMap<Long, Integer> measuredSizes = new java.util.HashMap<>();
        double low = minimumScale;
        double high = 1.0;
        for (int iteration = 0;
             iteration < MEDIA_EXPANSION_ITERATIONS;
             ++iteration) {
            double scale = (low + high) / 2.0;
            plan.mediaWidth = Math.max(
                    minimumMediaSide
                  , (int) Math.floor(originalMediaWidth * scale));
            plan.mediaHeight = Math.max(
                    minimumMediaSide
                  , (int) Math.floor(originalMediaHeight * scale));
            long geometry = ((long) plan.mediaWidth << 32) | (plan.mediaHeight & 0xffffffffL);
            Integer cachedHeight = measuredSizes.get(geometry);
            int naturalHeight;
            if (cachedHeight != null) {
                naturalHeight = cachedHeight;
            } else {
                viewFactory.ConfigureProbeLayout(probeLayout, plan);
                naturalHeight = MeasureNaturalContentHeight(probeLayout.root, width);
                measuredSizes.put(geometry, naturalHeight);
            }
            if (naturalHeight <= desiredHeight) {
                bestMediaWidth = plan.mediaWidth;
                bestMediaHeight = plan.mediaHeight;
                bestNaturalHeight = naturalHeight;
                low = scale;
            } else {
                high = scale;
            }
        }

        plan.mediaWidth = bestMediaWidth;
        plan.mediaHeight = bestMediaHeight;
        viewFactory.ConfigureProbeLayout(probeLayout, plan);
        return bestNaturalHeight;
    }

    private int MeasureNaturalContentHeight(View view, int width) {
        view.measure(
                View.MeasureSpec.makeMeasureSpec(
                        width
                      , View.MeasureSpec.EXACTLY)
              , View.MeasureSpec.makeMeasureSpec(
                        0
                      , View.MeasureSpec.UNSPECIFIED));
        return Math.max(
                viewFactory.Dp(MIN_NATIVE_AD_DP)
              , view.getMeasuredHeight());
    }

    private LayoutPlan PickBetter(LayoutPlan current, LayoutPlan candidate) {
        if (candidate == null) return current;
        if (current == null || candidate.score < current.score) return candidate;
        return current;
    }

    private static void SortPlansByScore(ArrayList<LayoutPlan> plans) {
        for (int current = 1; current < plans.size(); ++current) {
            LayoutPlan plan = plans.get(current);
            int insertion = current;
            while (insertion > 0
                    && plan.score < plans.get(insertion - 1).score) {
                plans.set(insertion, plans.get(insertion - 1));
                --insertion;
            }
            plans.set(insertion, plan);
        }
    }

    private static void PruneDominatedPlans(
            ArrayList<LayoutPlan> plans) {
        ArrayList<LayoutPlan> selected = new ArrayList<>();
        for (LayoutPlan plan : plans) {
            boolean hasFamily = false;
            boolean hasRequiredOnlyFallback = false;
            for (LayoutPlan kept : selected) {
                if (!IsSameLayoutFamily(kept, plan)) continue;
                hasFamily = true;
                if (IsRequiredOnly(kept)) {
                    hasRequiredOnlyFallback = true;
                }
            }

            if (!hasFamily
                    || IsRequiredOnly(plan)
                            && !hasRequiredOnlyFallback) {
                selected.add(plan);
            }
        }
        plans.clear();
        plans.addAll(selected);
    }

    private static boolean IsSameLayoutFamily(
            LayoutPlan first
          , LayoutPlan second) {
        return first.template == second.template
                && first.tier == second.tier
                && first.showMedia == second.showMedia
                && first.renderVideo == second.renderVideo
                && first.iconMedia == second.iconMedia
                && first.callToActionBelow == second.callToActionBelow;
    }

    private static boolean IsRequiredOnly(LayoutPlan plan) {
        return !plan.showBody
                && !plan.showAdvertiser
                && !plan.showRating;
    }

    private void NudgeCutTextsWhole(
            View probeRoot
          , RectAdViewFactory.AssetViews views
          , LayoutPlan plan
          , int width
          , int height) {
        plan.headlineNudge = NudgeTextWhole(
                probeRoot
              , plan.marqueeHeadline ? null : views.headline
              , RectAdViewFactory.HEADLINE_MIN_SP
              , width
              , height);
        plan.bodyNudge = NudgeTextWhole(
                probeRoot
              , plan.marqueeBody ? null : views.body
              , RectAdViewFactory.SECONDARY_MIN_SP
              , width
              , height);
        plan.advertiserNudge = NudgeTextWhole(
                probeRoot
              , plan.marqueeSecondary ? null : views.advertiser
              , RectAdViewFactory.SECONDARY_MIN_SP
              , width
              , height);
    }

    // The size the text ends at, as a share of the size it started at.
    private static float NudgeTextWhole(
            View probeRoot
          , TextView text
          , float minimumSp
          , int width
          , int height) {
        if (text == null || text.getVisibility() != View.VISIBLE) return 1f;

        float start = text.getTextSize();
        float floor = Math.max(
                text.getTextSize() * NUDGE_TEXT_FLOOR
              , TypedValue.applyDimension(
                        TypedValue.COMPLEX_UNIT_SP
                      , minimumSp
                      , text.getResources().getDisplayMetrics()));
        for (int step = 0; step < NUDGE_TEXT_MAX_STEPS; ++step) {
            if (!IsTextCut(text)) break;

            float next = text.getTextSize() * NUDGE_TEXT_STEP;
            if (next < floor) break;

            text.setTextSize(TypedValue.COMPLEX_UNIT_PX, next);
            probeRoot.measure(
                    View.MeasureSpec.makeMeasureSpec(
                            width
                          , View.MeasureSpec.EXACTLY)
                  , View.MeasureSpec.makeMeasureSpec(
                            height
                          , View.MeasureSpec.EXACTLY));
            probeRoot.layout(0, 0, width, height);
        }
        return text.getTextSize() / start;
    }

    private static boolean IsTextCut(TextView text) {
        Layout layout = text.getLayout();
        if (layout == null || layout.getLineCount() == 0) return false;
        for (int line = 0; line < layout.getLineCount(); ++line) {
            if (layout.getEllipsisCount(line) > 0) return true;
        }
        return layout.getLineEnd(layout.getLineCount() - 1)
                < text.getText().length();
    }

    private RectAdViewFactory.ProbeLayout GetProbeLayout(
            LayoutPlan plan) {
        for (CachedProbeLayout cached : probeLayouts) {
            RectAdViewFactory.ProbeLayout probe = cached.probe;
            if (probe.template == plan.template
                    && probe.tier == plan.tier
                    && probe.showMedia == plan.showMedia
                    && probe.renderVideo == plan.renderVideo
                    && probe.iconMedia == plan.iconMedia
                    && cached.showBody == plan.showBody
                    && cached.showAdvertiser == plan.showAdvertiser
                    && cached.showRating == plan.showRating
                    && cached.showIcon == plan.showIcon
                    && cached.actionHeightDp == plan.actionHeightDp
                    && cached.actionGapDp == plan.actionGapDp
                    && cached.callToActionBelow == plan.callToActionBelow) {
                return probe;
            }
        }

        RectAdViewFactory.ProbeLayout probe =
                viewFactory.CreateProbe(plan);
        probeLayouts.add(new CachedProbeLayout(probe, plan));
        return probe;
    }

    private LayoutPlan RefinePlanWidth(
            LayoutPlan selected
          , int coarseStep
          , int desiredWidth
          , int desiredHeight
          , int screenWidth
          , int screenHeight) {
        if (selected == null || coarseStep <= 1) return selected;

        int start = Math.max(desiredWidth, selected.width - coarseStep);
        int end = Math.min(screenWidth, selected.width + coarseStep);
        LayoutPlan best = selected;
        for (int pass = 0;
             pass < WIDTH_REFINEMENT_PASSES && start <= end;
             ++pass) {
            int span = end - start;
            int stride = Math.max(
                    1
                  , (int) Math.ceil(
                        span / (double) WIDTH_REFINEMENT_SAMPLES));
            for (int width = start; width <= end; width += stride) {
                best = PickBetter(
                        best
                      , EvaluatePlan(
                            selected.template
                          , selected.tier
                          , selected.showMedia
                          , selected.renderVideo
                          , selected.iconMedia
                          , selected.showBody
                          , selected.showAdvertiser
                          , selected.showRating
                          , selected.showIcon
                          , selected.callToActionBelow
                          , width
                          , desiredWidth
                          , desiredHeight
                          , screenWidth
                          , screenHeight));
            }
            best = PickBetter(
                    best
                  , EvaluatePlan(
                        selected.template
                      , selected.tier
                      , selected.showMedia
                      , selected.renderVideo
                      , selected.iconMedia
                      , selected.showBody
                      , selected.showAdvertiser
                      , selected.showRating
                      , selected.showIcon
                      , selected.callToActionBelow
                      , end
                      , desiredWidth
                      , desiredHeight
                      , screenWidth
                      , screenHeight));
            if (stride == 1) break;
            start = Math.max(desiredWidth, best.width - stride);
            end = Math.min(screenWidth, best.width + stride);
        }

        for (int width = start; width <= end; ++width) {
            best = PickBetter(
                    best
                  , EvaluatePlan(
                        selected.template
                      , selected.tier
                      , selected.showMedia
                      , selected.renderVideo
                      , selected.iconMedia
                      , selected.showBody
                      , selected.showAdvertiser
                      , selected.showRating
                      , selected.showIcon
                      , selected.callToActionBelow
                      , width
                      , desiredWidth
                      , desiredHeight
                      , screenWidth
                      , screenHeight));
        }
        return best;
    }

    private void UpdateVariantBest(
            ArrayList<LayoutPlan> variants
          , LayoutPlan candidate) {
        if (candidate == null) return;
        for (int index = 0; index < variants.size(); ++index) {
            LayoutPlan current = variants.get(index);
            if (current.template == candidate.template
                    && current.tier == candidate.tier
                    && current.showMedia == candidate.showMedia
                    && current.renderVideo == candidate.renderVideo
                    && current.iconMedia == candidate.iconMedia
                    && current.showBody == candidate.showBody
                    && current.showAdvertiser == candidate.showAdvertiser
                    && current.showRating == candidate.showRating
                    && current.showIcon == candidate.showIcon
                    && current.callToActionBelow
                            == candidate.callToActionBelow) {
                if (candidate.score < current.score) {
                    variants.set(index, candidate);
                }
                return;
            }
        }
        variants.add(candidate);
    }

    private LayoutPlan ExpandMediaWithinPlan(LayoutPlan plan) {
        if (plan == null
                || plan.renderVideo
                || !plan.showMedia
                || plan.mediaWidth <= 0
                || plan.mediaHeight <= 0) {
            return plan;
        }

        int contentWidth = ContentWidth(plan);
        int maxMediaWidth = contentWidth;
        if (IsMediaSide(plan.template)) {
            maxMediaWidth -= viewFactory.GapForTier(plan.tier)
                    + RequiredTextSlotWidth(plan);
        }
        if (plan.iconMedia && IsMediaSide(plan.template)) {
            maxMediaWidth = Math.min(maxMediaWidth, contentWidth / 2);
        }
        if (maxMediaWidth <= plan.mediaWidth) return plan;

        double maxScale = Math.min(
                maxMediaWidth / (double) plan.mediaWidth
              , ContentHeight(plan) / (double) plan.mediaHeight);
        if (maxScale <= 1.0) return plan;

        int baseWidth = plan.mediaWidth;
        int baseHeight = plan.mediaHeight;
        int bestWidth = baseWidth;
        int bestHeight = baseHeight;
        int bestNaturalHeight = plan.measuredContentHeight;
        double low = 1.0;
        double high = maxScale;
        RectAdViewFactory.ProbeLayout probe = GetProbeLayout(plan);

        for (int iteration = 0;
             iteration < MEDIA_EXPANSION_ITERATIONS;
             ++iteration) {
            double scale = (low + high) / 2.0;
            plan.mediaWidth = Math.max(
                    baseWidth
                  , (int) Math.floor(baseWidth * scale));
            plan.mediaHeight = Math.max(
                    baseHeight
                  , (int) Math.floor(baseHeight * scale));
            viewFactory.ConfigureProbeLayout(probe, plan);
            probe.root.measure(
                    View.MeasureSpec.makeMeasureSpec(
                            plan.width
                          , View.MeasureSpec.EXACTLY)
                  , View.MeasureSpec.makeMeasureSpec(
                            0
                          , View.MeasureSpec.UNSPECIFIED));
            int naturalHeight = Math.max(
                    viewFactory.Dp(MIN_NATIVE_AD_DP)
                  , probe.root.getMeasuredHeight());

            boolean fits = naturalHeight <= plan.height;
            if (fits) {
                probe.root.measure(
                        View.MeasureSpec.makeMeasureSpec(
                                plan.width
                              , View.MeasureSpec.EXACTLY)
                      , View.MeasureSpec.makeMeasureSpec(
                                plan.height
                              , View.MeasureSpec.EXACTLY));
                probe.root.layout(0, 0, plan.width, plan.height);
                fits = validator.ValidateAssetGeometry(
                        probe.root
                      , probe.views
                      , plan
                      , false);
            }

            if (fits) {
                bestWidth = plan.mediaWidth;
                bestHeight = plan.mediaHeight;
                bestNaturalHeight = naturalHeight;
                low = scale;
            } else {
                high = scale;
            }
        }

        long beforePercent = VisibleMediaPercent(plan);
        long beforeWhitespace = WhitespacePx(plan);
        plan.mediaWidth = bestWidth;
        plan.mediaHeight = bestHeight;
        plan.measuredContentHeight = bestNaturalHeight;
        // The plan was ranked at its smallest media; it is re-ranked at the
        // size it will be shown at.
        plan.score += (beforePercent - VisibleMediaPercent(plan))
                        * MEDIA_AREA_PERCENT_WEIGHT
                + (WhitespacePx(plan) - beforeWhitespace) * 100L;
        return plan;
    }

    // What the outer column leaves for content once the corner clearance
    // is spent on both sides: the width and height every media size is
    // resolved against, so a media band planned here lands inside the
    // column's padding instead of running over it into the corner. The
    // background template is the one exception and reads plan.width and
    // plan.height itself - its picture is meant to fill the cell.
    private int ContentWidth(LayoutPlan plan) {
        return plan.width - 2 * viewFactory.PaddingForTier(plan.tier);
    }

    private int ContentHeight(LayoutPlan plan) {
        return plan.height - 2 * viewFactory.PaddingForTier(plan.tier);
    }

    private boolean ResolveVideoRail(LayoutPlan plan) {
        float aspect = MediaAspectRatio(plan);
        int gap = viewFactory.GapForTier(plan.tier);
        int across = ContentWidth(plan);
        int high = ContentHeight(plan);
        int railWidth = RequiredTextSlotWidth(plan);
        int railHeight = viewFactory.VideoRailMinimumHeightPx(plan);
        int sideWidth = Math.min(across - railWidth - gap,
                (int) Math.floor(high * aspect));
        int sideHeight = (int) Math.floor(sideWidth / aspect);
        int bottomWidth = Math.min(across,
                (int) Math.floor((high - railHeight - gap) * aspect));
        int bottomHeight = (int) Math.floor(bottomWidth / aspect);
        boolean sideFits = sideWidth > 0 && sideHeight > 0
                && validator.IsPolicySafeVideoSize(sideWidth, sideHeight);
        boolean bottomFits = bottomWidth > 0 && bottomHeight > 0
                && validator.IsPolicySafeVideoSize(bottomWidth, bottomHeight);
        boolean bottom = bottomFits && (!sideFits
                || (long) bottomWidth * bottomHeight >= (long) sideWidth * sideHeight);
        if ((!sideFits && !bottomFits) || plan.callToActionBelow != bottom) return false;
        plan.mediaWidth = bottom ? bottomWidth : sideWidth;
        plan.mediaHeight = bottom ? bottomHeight : sideHeight;
        return true;
    }

    private boolean ResolveMediaDimensions(LayoutPlan plan) {
        if (!plan.showMedia) {
            plan.mediaWidth = 0;
            plan.mediaHeight = 0;
            return true;
        }

        int contentWidth = ContentWidth(plan);
        if (contentWidth <= 0) {
            RecordRejection(
                    plan.template
                  , plan.tier
                  , "safe content width is " + contentWidth + "px");
            return false;
        }

        if (plan.renderVideo) return true;
        float aspect = MediaAspectRatio(plan);
        if (plan.template == TEMPLATE_MEDIA_BACKGROUND) {
            // Both dimensions carry the slot, the cell less its corner
            // clearance, so both are held to the slot's floor.
            int minSide =
                    viewFactory.MediaFloorPx(plan.iconMedia, plan.template);
            int mediaHeight = ContentHeight(plan);
            if (contentWidth < minSide || mediaHeight < minSide) {
                RecordRejection(
                        plan.template
                      , plan.tier
                      , "picture " + contentWidth + "x" + mediaHeight
                                + "px is under the media minimum");
                return false;
            }
            plan.mediaWidth = contentWidth;
            plan.mediaHeight = mediaHeight;
            return true;
        }
        if (plan.template == TEMPLATE_MEDIA_TOP) {
            plan.mediaWidth = contentWidth;
            plan.mediaHeight =
                    Math.max(1, (int) Math.ceil(contentWidth / aspect));
            return true;
        }

        // The icon standing in for the picture starts as large as the plan
        // leaves it, up to the picture's 120dp: as tall as the height left
        // once the button's row is off when the button sits under it, and as
        // wide as the width left beside the text's narrowest column. A
        // picture's 120dp often does not fit, and at its own floor the icon,
        // kept off the curve inside its slot, would fall under it.
        // ExpandMediaWithinPlan grows it on.
        int height = viewFactory.MediaSizeForTier(plan.tier);
        if (plan.iconMedia) {
            int room = ContentHeight(plan);
            if (plan.callToActionBelow) {
                room -= viewFactory.CallToActionHeightPx(plan)
                        + viewFactory.GapForTier(plan.tier);
            }
            int across = (int) Math.floor((contentWidth
                    - viewFactory.GapForTier(plan.tier)
                    - RequiredTextSlotWidth(plan)) / aspect);
            height = Math.max(
                    viewFactory.MediaFloorPx(true, plan.template)
                  , Math.min(height, Math.min(room, across)));
        }
        if (plan.iconMedia) height = Math.min(height,
                Math.max(1, (int) Math.floor(contentWidth / (2f * aspect))));
        int width = Math.max(1, (int) Math.ceil(height * aspect));

        int minimumTextWidth = RequiredTextSlotWidth(plan);
        int requiredWidth = width
                + viewFactory.GapForTier(plan.tier)
                + minimumTextWidth;
        if (requiredWidth > contentWidth) {
            RecordRejection(
                    plan.template
                  , plan.tier
                  , "media and text need " + requiredWidth
                            + "px > safe width " + contentWidth + "px");
            return false;
        }
        plan.mediaWidth = width;
        plan.mediaHeight = height;
        return true;
    }

    static boolean IsMediaSide(int template) {
        return template == TEMPLATE_MEDIA_LEFT
                || template == TEMPLATE_MEDIA_RIGHT;
    }

    private int RequiredTextSlotWidth(LayoutPlan plan) {
        if (IsMediaSide(plan.template)) {
            return Math.max(viewFactory.MinimumMediaLeftTextSlotWidth(plan),
                    NativeLayoutRules.ListingFloor(ContentWidth(plan),
                            viewFactory.Dp(120) / 120f));
        }
        return MIN_VISIBLE_TEXT_SLOT_PX
                + 2 * viewFactory.PaddingForTier(plan.tier);
    }

    private float MediaAspectRatio(LayoutPlan plan) {
        // The icon standing in for the picture is sized, scored and
        // weighed against the text by its own shape: a band wider than the
        // icon is room it never shows anything in.
        if (plan.iconMedia) {
            Drawable icon = nativeAd.getIcon() != null
                    ? nativeAd.getIcon().getDrawable()
                    : null;
            return icon != null
                    && icon.getIntrinsicWidth() > 0
                    && icon.getIntrinsicHeight() > 0
                    ? ClampAspect(icon.getIntrinsicWidth()
                            / (float) icon.getIntrinsicHeight())
                    : 1f;
        }
        if (plan.renderVideo) {
            MediaContent content = nativeAd.getMediaContent();
            if (content != null && content.getAspectRatio() > 0f) {
                return ClampAspect(content.getAspectRatio());
            }
            return UNKNOWN_VIDEO_ASPECT_RATIO;
        }

        Drawable image = viewFactory.FindMainImage();
        if (image != null
                && image.getIntrinsicWidth() > 0
                && image.getIntrinsicHeight() > 0) {
            return ClampAspect(
                    image.getIntrinsicWidth()
                            / (float) image.getIntrinsicHeight());
        }
        return DEFAULT_IMAGE_ASPECT_RATIO;
    }

    private static float ClampAspect(float aspect) {
        return Math.max(
                MIN_MEDIA_ASPECT_RATIO
              , Math.min(MAX_MEDIA_ASPECT_RATIO, aspect));
    }

    private void ResetRejectionReasons() {
        for (int template = 0; template < rejectionReasons.length; ++template) {
            rejectionReasons[template] = null;
        }
    }

    // Keeps the first few distinct reasons per template rather than only the
    // first: with one slot, every diagnosis of a slot that renders nothing was
    // made from whichever variant happened to fail first, which repeatedly
    // pointed at the wrong constraint.
    private static final int MAX_REJECTION_REASONS_PER_TEMPLATE = 3;

    private void RecordRejection(int template, int tier, String reason) {
        if (template < 0 || template >= rejectionReasons.length) return;

        String entry = TierName(tier) + ": " + reason;
        String existing = rejectionReasons[template];
        if (existing == null) {
            rejectionReasons[template] = entry;
            return;
        }
        if (existing.contains(reason)) return;

        int kept = existing.split(" \\| ", -1).length;
        if (kept >= MAX_REJECTION_REASONS_PER_TEMPLATE) return;

        rejectionReasons[template] = existing + " | " + entry;
    }

    private static void AddWidth(
            ArrayList<Integer> widths
          , int width
          , int screenWidth) {
        int resolved = Math.max(1, Math.min(screenWidth, width));
        if (!widths.contains(resolved)) widths.add(resolved);
    }

    static int Clamp(int value, int min, int max) {
        return Math.max(min, Math.min(max, value));
    }

    static String TemplateName(int template) {
        if (template == TEMPLATE_MEDIA_LEFT) return "MEDIA_LEFT";
        if (template == TEMPLATE_MEDIA_TOP) return "MEDIA_TOP";
        if (template == TEMPLATE_MEDIA_BACKGROUND) {
            return "MEDIA_BACKGROUND";
        }
        return "MEDIA_RIGHT";
    }

    static String TierName(int tier) {
        if (tier == TIER_COMPACT) return "COMPACT";
        if (tier == TIER_REGULAR) return "REGULAR";
        return "ROOMY";
    }

    static String MediaName(LayoutPlan plan) {
        if (!plan.showMedia) return "NONE";
        if (plan.iconMedia) return "ICON";
        return plan.renderVideo ? "VIDEO" : "IMAGE";
    }
}