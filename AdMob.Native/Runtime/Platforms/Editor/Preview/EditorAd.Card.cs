using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    // The full-screen card, as the device draws it: OverlayAdContentView's
    // BuildCard and FitCard on Android, ran_arrangeCard and ran_fitCard on
    // iOS. In portrait the creative, listing and action stay together,
    // centered in the safe area. The app open card keeps its rounded surface
    // over the dimmed game. In landscape the picture takes the left.
    // The picture yields first when the screen is short, then the body's
    // lines, then the icon.
    internal sealed partial class EditorAd {
        private const int   CardCornerDp              = 20;
        private const int   CardMarginDp              = 16;
        private const int   CardMaxWidthDp            = 440;
        private const int   CardLandscapeMaxWidthDp   = 760;
        private const int   CardLandscapeMaxHeightDp  = 420;
        private const float CardLandscapeMediaShare   = .58f;
        private const float CardPortraitMediaShare    = .6f;
        // The end card's picture, at most: the app is what the page is about.
        private const float EndCardMediaShare         = .4f;
        // The interstitial's listing row: two lines of name, two of pitch.
        private const int   StripHeadlineMaxLines     = 2;
        private const int   StripBodyMaxLines         = 2;
        private const int   CardPaddingDp             = 20;
        private const int   CardIconDp                = 56;
        private const int   CardSmallIconDp           = 40;
        private const int   EndCardIconDp             = 88;
        private const int   CardCallToActionHeightDp  = 48;
        private const int   CardControlInsetDp        = 12;
        private const int   CardControlTopDp          = 8;
        private const int   CardBodyMaxLines          = 3;
        private const float IconCornerRatio           = .22f;
        // The hairline round an icon's tile, in points, and its color.
        private const float IconEdgeDp                = .5f;
        private const string IconEdgeObjectName       = "Icon Edge";
        private static readonly Color iconEdgeColor   = new(0f, 0f, 0f, .12f);
        // The preview's creative is drawn at 16:9, the shape most native
        // media arrives in.
        private const float CardMediaAspect           = 16f / 9f;
        // The way out, so a full finger target.
        private const int   AppBarHeightDp            = 48;
        private const int   AppBarGapDp               = 8;
        private const int   AppBarNameGapDp           = 24;
        private const int   AppBarIconDp              = 26;
        private const float AppBarSpinDegreesPerSecond = 360f;
        private const string AppBarContinueText       = "Continue to app";
        private const string CardObjectName           = "Card";
        private const string AppBarObjectName         = "App Bar";

        // The Ads placeholders' AdChoices inset from a card's corner.
        private const int CardAdChoicesInsetDp = 6;
        // The text and the button of a face spread over the screen, at most,
        // so a tablet's lines stay readable while the picture spans it.
        private const int BleedTextMaxWidthDp = 560;

        private bool          cardLayout;
        private Text          halfBodyText;
        private bool          cardLandscape;
        private RectTransform card;
        private RectTransform cardEdge;
        private LayoutElement cardMedia;
        private LayoutElement cardIcon;
        private LayoutElement cardBody;
        private Text          cardBodyText;
        private LayoutElement cardHeadline;
        private int           cardHeadlineSize;
        private Text          cardAdvertiser;
        private int           faceBodyLines, faceHeadlineLines, faceAdvertiserLines;
        private RectTransform cardInfo;
        private RectTransform cardFoot;
        private RectTransform missingCreativeContent;
        private RectTransform missingCreativeIcon;
        private RectTransform missingCreativeBackdrop;
        private Text missingHeadline, missingMetadata, missingBody;
        private RectTransform missingCta;
        // The device's blurred copy of the creative the end card's
        // banner and the interstitial's stage stand on, behind the card
        // (PlaceCardBadges).
        private RectTransform cardBackdrop;
        // The interstitial's app strip, read from the left.
        private bool          cardStrip;
        private RectTransform appBar;
        private Text          appBarName;
        private RectTransform appBarSpinner;
        private GameObject    appBarReady;

        // The interstitial and the end card: the card's arrangement spread
        // over the whole screen on the theme's surface, as the networks' own
        // full-screen ads; only the app open ad keeps the card over the game.
        private static bool Bleeds(EditorAdConfig config) =>
                config.Layout is not FullScreenLayout.AppOpen;

        private RectTransform CreateCard(
            RectTransform panel
          , EditorAdConfig config) {
            cardLandscape = Screen.width > Screen.height;
            var endCard = config.Layout is FullScreenLayout.EndCard;
            var bleeds = Bleeds(config);
            cardFoot = null;
            cardStrip = bleeds && !endCard && !cardLandscape && ApplePreview;
            cardEdge = null;

            var cardObject = new GameObject(
                CardObjectName
              , typeof(RectTransform)
              , typeof(Image)
              , typeof(EditorAdaptiveLayoutGroup));
            cardObject.transform.SetParent(panel, false);
            card = cardObject.GetComponent<RectTransform>();
            card.anchorMin = card.anchorMax = new(.5f, .5f);
            card.pivot = new(.5f, .5f);
            var shape = cardObject.GetComponent<Image>();
            shape.color = Theme.Surface;
            if (bleeds) {
                // See-through, as the device's: the creative's backdrop
                // stands behind it, on the surface the panel paints.
                cardObject.AddComponent<Mask>().showMaskGraphic = false;
                if (cardBackdrop == null) {
                    cardBackdrop = CreateCreativeBackdrop(
                        panel
                      , CardObjectName + " Backdrop");
                }
                cardBackdrop.SetSiblingIndex(card.GetSiblingIndex());
            }
            // The card is the ad: a press anywhere on it is the ad's click,
            // and the panel around it is not.
            var cardButton = cardObject.AddComponent<Button>();
            cardButton.targetGraphic = shape;
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.AddListener(
                () => TryOpenUrl(TestAdClickUrl, ClickLogText));
            panel.GetComponent<Button>().interactable = false;
            var layout = cardObject.GetComponent<EditorAdaptiveLayoutGroup>();
            layout.IsVertical = !cardLandscape;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            // The columns stretch; the picture keeps the creative's width.
            layout.childForceExpandWidth = false;
            // In landscape the picture keeps the creative's height, centered
            // beside the column.
            layout.childForceExpandHeight = false;
            if (cardLandscape) layout.childAlignment = TextAnchor.MiddleCenter;

            var iconSize = endCard ? EndCardIconDp : CardIconDp;
            if (cardLandscape) {
                cardMedia = CardMedia(card);
                // On the full-screen face the text's column keeps the
                // controls' strip at its top.
                cardInfo = CardColumn(
                    card
                  , bleeds
                          ? Mathf.Max(CardPaddingDp, Mathf.RoundToInt(ControlSizeDp + 2 * CardControlTopDp))
                          : CardPaddingDp
                  , CardPaddingDp);
                cardInfo.GetComponent<LayoutElement>().flexibleWidth = 1f;
                if (endCard) {
                    EndCardListing(cardInfo, iconSize);
                } else if (ApplePreview) {
                    var identity = CardRow(cardInfo, 12);
                    identity.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                    cardIcon = CreateIcon(identity, iconSize);
                    var names = CardColumn(identity, 0, 0);
                    names.GetComponent<VerticalLayoutGroup>().padding = new(0, 0, 0, 0);
                    CardIdentity(names, false);
                } else {
                    cardIcon = CardIcon(cardInfo, iconSize);
                    CardIdentity(cardInfo, false);
                }
            } else if (endCard) {
                // The end card is the app's store page, as the networks draw
                // the card after a video: the creative as the page's banner
                // across the top, then the listing read from the left - the
                // big icon beside the name and the advertiser, the figures a
                // store shows, the pitch - and the button at the foot.
                cardMedia = CardMedia(card);
                cardInfo = CardColumn(card, CardPaddingDp, CardPaddingDp);
                EndCardListing(cardInfo, iconSize);
            } else if (bleeds && ApplePreview) {
                // The interstitial is the creative's stage, as Google's own
                // full-screen native ads are: the picture as large as it goes
                // in the middle of what the app's strip leaves; the strip at
                // the foot, read from the left as a store's listing row - the
                // icon beside the name, the pitch, then the button.
                cardMedia = CardMedia(card);
                cardInfo = CardColumn(card, CardPaddingDp, CardPaddingDp);
                cardInfo.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                var row = new GameObject(
                    "Row"
                  , typeof(RectTransform)
                  , typeof(HorizontalLayoutGroup)
                  , typeof(LayoutElement)).GetComponent<RectTransform>();
                row.SetParent(cardInfo, false);
                var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
                rowLayout.childAlignment = TextAnchor.MiddleLeft;
                rowLayout.spacing = 12;
                rowLayout.childControlWidth = rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
                cardIcon = CreateIcon(row, iconSize);
                var identity = CardColumn(row, 0, 0);
                identity.GetComponent<VerticalLayoutGroup>().padding = new(0, 0, 0, 0);
                identity.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                CardIdentity(identity, false);
                foreach (var text in identity.GetComponentsInChildren<Text>()) {
                    text.alignment = TextAnchor.UpperLeft;
                }
            } else {
                cardMedia = CardMedia(card);
                cardInfo = CardColumn(card, CardPaddingDp, CardPaddingDp);
                cardIcon = CardIcon(cardInfo, iconSize);
                CardIdentity(cardInfo, false);
            }
            var bodyGap = CardSpacer(cardInfo, 0f).GetComponent<LayoutElement>();
            bodyGap.minHeight = bodyGap.preferredHeight = 8f;
            cardBodyText = CardText(cardInfo, bodySource, 14, Theme.Gray);
            cardBodyText.lineSpacing = 1.15f;
            if (cardStrip) cardBodyText.alignment = TextAnchor.UpperLeft;
            cardBody = cardBodyText.GetComponent<LayoutElement>();
            CardCallToAction(cardInfo, config.AdUnitId);

            // The badges on the card's corners, over its picture: the card
            // is the ad and the panel around it is not.
            adChoicesRect = CreateBadges(card);
            // On the card, outside its layout.
            attributionRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            adChoicesRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            SetTopLeftRect(
                attributionRect
              , new(CardMediaInset(bleeds), -CardMediaInset(bleeds))
              , new(AttributionWidthDp, AttributionHeightDp));
            PlaceAdChoices(adChoicesRect, 0f);
            return card;
        }

        private static Transform CardSpacer(RectTransform parent, float weight) {
            var spacer = new GameObject("Space", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(parent, false);
            var layout = spacer.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 0f;
            layout.flexibleHeight = weight;
            return spacer.transform;
        }

        private LayoutElement CardMedia(RectTransform parent) {
            var inset = Mathf.RoundToInt(CardMediaInset(Bleeds(config)));
            EditorMediaGraphic frameCopy = null;
            if (inset > 0) {
                // In a frame that holds it off the edges it meets
                // (CardMediaInset in landscape, CardCornerClearance in
                // portrait), painted with the creative's blurred copy out to
                // the card's rounded edges, as on the device: the rounding
                // cuts the copy, the picture stands clear of it.
                var frame = new GameObject(
                    "MediaFrame"
                  , typeof(RectTransform)
                  , typeof(CanvasRenderer)
                  , typeof(EditorMediaGraphic)
                  , typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
                frame.SetParent(parent, false);
                var frameSize = frame.gameObject.AddComponent<LayoutElement>();
                if (cardLandscape) frameSize.flexibleHeight = 1f;
                else frameSize.flexibleWidth = 1f;
                frameCopy = frame.GetComponent<EditorMediaGraphic>();
                frameCopy.BlurredCopy = true;
                frameCopy.raycastTarget = false;
                var frameLayout = frame.GetComponent<HorizontalLayoutGroup>();
                frameLayout.padding = cardLandscape
                        ? new(inset, 0, inset, inset)
                        : new(0, 0, 0, 0);
                frameLayout.childAlignment = TextAnchor.MiddleCenter;
                frameLayout.childControlWidth = frameLayout.childControlHeight = true;
                frameLayout.childForceExpandWidth = frameLayout.childForceExpandHeight = false;
                parent = frame;
            }
            var media = CreateMedia(
                parent
              , MediaText(config)
              , 0f
              , out mediaLabel);
            media.flexibleHeight = 0f;
            if (frameCopy != null) {
                frameCopy.Creative = media.GetComponent<RectTransform>();
            }
            // The card's edge frames the picture; a rim of its own would
            // draw a second one inside it.
            foreach (Transform child in media.transform) {
                if (child.name == "Stroke") child.gameObject.SetActive(false);
            }
            return media;
        }

        private static RectTransform CardColumn(
            RectTransform parent
          , int top
          , int bottom) {
            var columnObject = new GameObject(
                DetailsObjectName
              , typeof(RectTransform)
              , typeof(VerticalLayoutGroup)
              , typeof(LayoutElement));
            columnObject.transform.SetParent(parent, false);
            var column = columnObject.GetComponent<VerticalLayoutGroup>();
            column.padding = new(CardPaddingDp, CardPaddingDp, top, bottom);
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            columnObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            return columnObject.GetComponent<RectTransform>();
        }

        private LayoutElement CardIcon(RectTransform parent, int size) {
            // A holder centers the icon in the stretched column.
            var holder = new GameObject(
                IconObjectName
              , typeof(RectTransform)
              , typeof(HorizontalLayoutGroup)
              , typeof(LayoutElement));
            holder.transform.SetParent(parent, false);
            var row = holder.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.padding = new(0, 0, 0, 12);

            return CreateIcon(holder.transform, size);
        }

        // The end card's listing, centered: the icon on a line of its own,
        // The listing uses only assets supplied by the ad.
        private void EndCardListing(RectTransform info, int iconSize) {
            info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            cardIcon = CardIcon(info, iconSize);
            CardIdentity(info, true);

            CardText(info, StarRatingText, 13, Theme.Gray);

        }

        // A row in the card's column, its children centered down it, the given
        // points apart.
        private static RectTransform CardRow(RectTransform parent, int spacing) {
            var row = new GameObject(
                "Row"
              , typeof(RectTransform)
              , typeof(HorizontalLayoutGroup)
              , typeof(LayoutElement)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.spacing = spacing;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            return row;
        }

        private void CardIdentity(RectTransform parent, bool endCard) {
            cardHeadlineSize = endCard ? 22 : 20;
            headlineText = CardText(
                parent, headlineSource, cardHeadlineSize, Theme.Ink);
            headlineText.fontStyle = FontStyle.Bold;
            cardHeadline = headlineText.GetComponent<LayoutElement>();
            // The advertiser a step under the headline and over the body: the
            // ink at 70%, where the body is the gray.
            var advertiserColor = Theme.Ink;
            advertiserColor.a = .7f;
            cardAdvertiser = CardText(parent, advertiserSource, 13, advertiserColor);
            // The end card adds its rating after the identity.
            if (!endCard) CardText(parent, StarRatingText, 13, Theme.Gray);
        }

        private static Text CardText(
            Transform parent
          , string value
          , int fontSize
          , Color color) {
            var label = CreateOverlayText(
                parent
              , value
              , fontSize
              , TextAnchor.UpperCenter
              , color);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.gameObject.AddComponent<LayoutElement>();
            return label;
        }

        private void CardCallToAction(RectTransform parent, string adUnitId) {
            callToActionLayoutElement = CreateCallToAction(
                parent
              , adUnitId
              , CardCallToActionHeightDp
              , 16
              , out callToActionText);
            var image = callToActionLayoutElement.GetComponent<Image>();
            callToActionText.fontStyle = FontStyle.Bold;
            // The gap above the button, as a spacer the column lays out.
            var spacer = new GameObject("Gap", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(parent, false);
            spacer.transform.SetSiblingIndex(image.transform.GetSiblingIndex());
            var gap = spacer.GetComponent<LayoutElement>();
            gap.minHeight = gap.preferredHeight = 24f;
        }

        // Paints the image as a rounded rectangle of this radius, the same
        // sliced sprite the rect ad's corners use; see ApplyRoundedCorners
        // for the multiplier.
        private static void Round(Image image, float radius) {
            image.sprite = RoundedRectSprite(radius);
            image.type = Image.Type.Sliced;
            var canvas = image.canvas;
            image.pixelsPerUnitMultiplier =
                    canvas != null ? canvas.referencePixelsPerUnit : 100f;
        }

        // The device's rule: the card sits in what the controls leave, its
        // width capped, and in portrait the picture takes what the text
        // leaves, up to its own proportions and its share of the card.
        private void RefreshCard(float uiScale) {
            if (!previewPicture) {
                RefreshCardWithoutPicture(this, uiScale);
                ApplyAppOpenCoverage(this, uiScale);
                return;
            }
            if (Screen.width > Screen.height != cardLandscape) {
                // The arrangement itself turns: built again, as the device
                // builds its face again for a new screen.
                Destroy(card.gameObject);
                if (cardEdge != null) Destroy(cardEdge.gameObject);
                content = CreateCard(panel, config);
                // Back under the controls, where the first build put them.
                card.SetAsFirstSibling();
                if (cardEdge != null) cardEdge.SetAsFirstSibling();
            }

            var safe = Screen.safeArea;
            var safeTop = (Screen.height - safe.yMax) / uiScale;
            var safeBottom = safe.yMin / uiScale;
            var safeLeft = safe.xMin / uiScale;
            var safeRight = (Screen.width - safe.xMax) / uiScale;
            var width = Screen.width / uiScale;
            var height = Screen.height / uiScale;
            var hasAppBar = HasAppBar(config);
            var bleeds = Bleeds(config);
            // The controls never take a strip across the top. A landscape
            // full-screen face has two gaps of its own beside its picture:
            // one control stands right of the picture, the other at the
            // screen's right edge, both over the text's column. A landscape
            // card takes a column at each side for them; a full-screen
            // portrait face lets them stand over its picture's corners or
            // beside it. Only the app open card without its bar keeps the
            // strip.
            const float ControlColumn = ControlSizeDp + 2 * CardControlInsetDp;
            var sideReserve = cardLandscape && !hasAppBar && !bleeds ? ControlColumn : 0f;
            var topReserve = safeTop + (hasAppBar
                    ? AppBarHeightDp + 2 * AppBarGapDp
                    : cardLandscape || bleeds
                            ? 0f
                            : ControlSizeDp + 2 * CardControlTopDp);
            var margin = bleeds ? 0f : CardMarginDp;
            if (!cardLandscape) topReserve += margin;
            var bottomReserve = safeBottom + margin;
            var availableWidth = Mathf.Max(
                0f, width - safeLeft - safeRight - 2 * Mathf.Max(margin, sideReserve));
            var cardWidth = bleeds
                    ? availableWidth
                    : Mathf.Min(
                          availableWidth
                        , cardLandscape ? CardLandscapeMaxWidthDp : CardMaxWidthDp);
            var maxHeight = Mathf.Max(0f, height - topReserve - bottomReserve);
            if (bleeds && !cardLandscape) {
                // The text and the button no wider than a tablet reads well.
                var side = Mathf.RoundToInt(
                    Mathf.Max(0f, (cardWidth - BleedTextMaxWidthDp) / 2f) + CardPaddingDp);
                foreach (var column in new[] { cardInfo, cardFoot }) {
                    if (column == null) continue;

                    var group = column.GetComponent<VerticalLayoutGroup>();
                    group.padding.left = group.padding.right = side;
                }
            }

            ResetCardGiveWay();
            var gap = cardInfo.Find("Gap")?.GetComponent<LayoutElement>();
            if (gap != null) gap.minHeight = gap.preferredHeight = 24f;
            if (cardLandscape) {
                cardInfo.GetComponent<VerticalLayoutGroup>().padding.top = 12;
                cardInfo.GetComponent<VerticalLayoutGroup>().padding.bottom = 12;
            }
            // The body's cap needs its true width, so one pass first.
            card.sizeDelta = new(cardWidth, maxHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            ClampCardBody(1000);
            ClampCardHeadline(1000);
            ClampCardAdvertiser(this, 1000);
            float cardHeight;
            if (cardLandscape) {
                cardHeight = bleeds ? maxHeight : Mathf.Min(maxHeight, CardLandscapeMaxHeightDp);
                var mediaInset = Mathf.Round(CardMediaInset(bleeds));
                var mediaRoom = cardHeight - 2f * mediaInset;
                var mediaWidth = Mathf.Min(
                    cardWidth * CardLandscapeMediaShare
                  , mediaRoom * CardMediaAspect);
                // The creative's own height at that width: no letterbox.
                var mediaHeight = Mathf.Min(mediaRoom, mediaWidth / CardMediaAspect);
                if (!bleeds) {
                    var frame = cardMedia.transform.parent.GetComponent<HorizontalLayoutGroup>();
                    frame.padding.left = Mathf.RoundToInt(CardCornerClearance(mediaHeight, cardHeight));
                    frame.padding.top = frame.padding.bottom = 0;
                    frame.childAlignment = TextAnchor.UpperCenter;
                }
                cardMedia.minWidth = cardMedia.preferredWidth = mediaWidth;
                cardMedia.minHeight = cardMedia.preferredHeight = mediaHeight;
                cardMedia.flexibleWidth = 0f;
                cardMedia.flexibleHeight = 0f;
                var infoLayout = cardInfo.GetComponent<LayoutElement>();
                infoLayout.minHeight = infoLayout.preferredHeight = -1f;
                for (var step = 0; ; ++step) {
                    card.sizeDelta = new(cardWidth, cardHeight);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                    RefitFaceText(this);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                    if (LayoutUtility.GetPreferredHeight(cardInfo) <= cardHeight
                            || !GiveFaceSpace(this, step)) {
                        break;
                    }
                }
                // The face no taller than what it holds, centered in its room:
                // the picture then reaches the face's top, where the badge and
                // the AdChoices mark sit.
                cardHeight = Mathf.Min(
                    cardHeight
                  , Mathf.Max(
                        mediaHeight + 2f * mediaInset
                      , LayoutUtility.GetPreferredHeight(cardInfo)));
                infoLayout.minHeight = infoLayout.preferredHeight = cardHeight;
            } else {
                var naturalMediaHeight = cardWidth / CardMediaAspect;
                // The app open card's picture in its frame, kept off the
                // card's rounding (CardCornerClearance).
                var mediaFrame = bleeds
                        ? null
                        : cardMedia.transform.parent.GetComponent<HorizontalLayoutGroup>();
                var frameTop = bleeds ? 0 : CardPaddingDp;
                // The end card's picture gives the app the middle; the
                // interstitial's is the face.
                var mediaCap = maxHeight * (!bleeds
                        ? CardPortraitMediaShare
                        : config.Layout is FullScreenLayout.EndCard ? EndCardMediaShare : 1f);
                // The controls stand in the face's top corners. The picture
                // either keeps under the strip they stand in, at the face's
                // whole width, or rises to the face's top between the columns
                // they stand in; the larger picture wins.
                const float Strip = 0f;
                var cardGroup = card.GetComponent<EditorAdaptiveLayoutGroup>();
                var mediaHeight = 0f;
                var top = 0;
                for (var step = 0; ; ++step) {
                    cardGroup.padding.top = 0;
                    if (mediaFrame != null) {
                        frameTop = cardInfo.GetComponent<VerticalLayoutGroup>().padding.bottom;
                        mediaFrame.padding.top = frameTop;
                    }
                    cardMedia.minHeight = cardMedia.preferredHeight = 0f;
                    card.sizeDelta = new(cardWidth, maxHeight);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                    RefitFaceText(this);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                    // The group's height, not the card's: the card's rounded
                    // sprite, scaled to the canvas, asks for far more.
                    var room = maxHeight - cardGroup.preferredHeight;
                    mediaHeight = Mathf.Min(
                        naturalMediaHeight
                      , Mathf.Min(mediaCap, room - (bleeds ? Strip : 0f)));
                    top = bleeds ? (int) Strip : 0;
                    if (bleeds) {
                        var between = Mathf.Min(
                            (cardWidth - 2 * ControlColumn) / CardMediaAspect
                          , Mathf.Min(mediaCap, room));
                        var underWidth = Mathf.Min(cardWidth, mediaHeight * CardMediaAspect);
                        if (between * CardMediaAspect * between > underWidth * mediaHeight) {
                            mediaHeight = between;
                            top = 0;
                        }
                    } else {
                        // App-open controls live in the app bar above the card.
                        frameTop = cardInfo.GetComponent<VerticalLayoutGroup>().padding.bottom;
                    }
                    if (mediaHeight >= MediaMinSizeDp || !GiveFaceSpace(this, step)) {
                        break;
                    }
                }
                cardGroup.padding.top = top;
                if (mediaFrame != null) mediaFrame.padding.top = frameTop;
                cardMedia.minHeight = cardMedia.preferredHeight =
                        Mathf.Max(0f, mediaHeight);
                // No wider than the creative at that height.
                cardMedia.minWidth = cardMedia.preferredWidth =
                        Mathf.Min(cardWidth, mediaHeight * CardMediaAspect);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                // Center the complete creative/listing/action block, not its parts.
                cardHeight = Mathf.Min(maxHeight, cardGroup.preferredHeight);
            }

            card.sizeDelta = new(cardWidth, cardHeight);
            // Centered in what the controls leave, as the device pads its
            // container.
            card.anchoredPosition = new(
                (safeLeft - safeRight) / 2f
              , (bottomReserve - topReserve) / 2f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            if (cardEdge != null) {
                cardEdge.sizeDelta = card.sizeDelta + new Vector2(2f, 2f);
                cardEdge.anchoredPosition = card.anchoredPosition;
            }

            FitFaceAction(this);
            PlaceCardBadges();
            PlaceCardControls(safeTop, safeLeft, safeRight, cardLandscape && bleeds);
            AnchorFaceControls(this);
            if (hasAppBar) {
                if (appBar == null) CreateAppBar(panel);
                PlaceAppBar(width, safeTop, safeRight);
            }
            ApplyAppOpenCoverage(this, uiScale);

            static void ApplyAppOpenCoverage(EditorAd context, float uiScale) {
                if (Bleeds(context.config)) return;
                context.GetComponent<Canvas>().additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                var surface = context.card.GetComponent<Graphic>();
                var blur = context.previewPicture ? context.card.Find("MediaFrame")?.GetComponent<Graphic>()
                        : context.previewIcon ? context.missingCreativeBackdrop?.GetComponent<Graphic>() : null;
                var occluder = Vector4.zero;
                if (blur != null && blur.gameObject.activeInHierarchy) {
                    var corners = new Vector3[4];
                    blur.rectTransform.GetWorldCorners(corners);
                    Vector2 min = context.card.InverseTransformPoint(corners[0]);
                    Vector2 max = context.card.InverseTransformPoint(corners[2]);
                    min -= context.card.rect.center;
                    max -= context.card.rect.center;
                    occluder = new Vector4(min.x, min.y, max.x, max.y);
                }
                foreach (var graphic in context.card.GetComponentsInChildren<Graphic>(true)) {
                    if (graphic is Text || graphic.transform.IsChildOf(context.attributionRect)
                            || graphic.transform.IsChildOf(context.adChoicesRect)) continue;
                    var coverage = graphic.GetComponent<EditorRoundedCoverage>();
                    if (coverage == null) coverage = graphic.gameObject.AddComponent<EditorRoundedCoverage>();
                    // One base paints the true curve; opaque children stay inside its AA band.
                    var isBase = graphic == surface || graphic == blur;
                    coverage.Configure(context.card, CardCornerDp,
                            isBase || graphic.color.a < .999f ? 0f : 1.5f / uiScale,
                            graphic == surface ? occluder : Vector4.zero);
                }
            }

            // No picture: the icon is the creative; with neither asset the
            // marks belong to the face, below its controls.
            static void RefreshCardWithoutPicture(EditorAd context, float uiScale) {
                context.card.GetComponent<EditorAdaptiveLayoutGroup>().enabled = false;
                foreach (Transform child in context.card) {
                    if (child != context.attributionRect && child != context.adChoicesRect && child != context.missingCreativeContent) child.gameObject.SetActive(false);
                }
                if (context.cardBackdrop != null) context.cardBackdrop.gameObject.SetActive(false);
                if (context.missingCreativeContent == null) {
                    context.missingCreativeContent = new GameObject("Text Face", typeof(RectTransform)).GetComponent<RectTransform>();
                    context.missingCreativeContent.SetParent(context.card, false);
                    context.missingCreativeIcon = context.CreateIcon(context.missingCreativeContent, EndCardIconDp).GetComponent<RectTransform>();
                    context.missingHeadline = CreateOverlayText(context.missingCreativeContent, context.headlineSource, 24, TextAnchor.MiddleCenter, Theme.Ink);
                    context.missingHeadline.fontStyle = FontStyle.Bold;
                    context.missingMetadata = CreateOverlayText(context.missingCreativeContent, context.advertiserSource + " · " + StarRatingText, AdvertiserFontSize, TextAnchor.MiddleCenter, Theme.Gray);
                    context.missingBody = CreateOverlayText(context.missingCreativeContent, context.bodySource, 14, TextAnchor.MiddleCenter, Theme.Gray);
                    context.missingCta = context.CreateCallToAction(context.missingCreativeContent, context.config.AdUnitId, CardCallToActionHeightDp, 16, out var label).GetComponent<RectTransform>();
                }
                LayoutMissingFace(context, uiScale);

                static void LayoutMissingFace(EditorAd context, float uiScale) {
                    var safe = context.SafePanel();
                    var bleeds = Bleeds(context.config);
                    var landscape = Screen.width > Screen.height;
                    var bar = HasAppBar(context.config);
                    var barHeight = bar ? AppBarHeightDp + 2f * AppBarGapDp : 0f;
                    var margin = bleeds ? 0f : CardMarginDp;
                    var width = bleeds ? safe.width : Mathf.Min(safe.width - 2f * margin, landscape ? CardLandscapeMaxWidthDp : CardMaxWidthDp);
                    var height = safe.height - barHeight - 2f * margin;
                    var pad = context.previewIcon ? 20f : 24f;
                    var corner = bleeds ? 0f : Mathf.Ceil(CardCornerDp * .293f);
                    var side = context.previewIcon && landscape;
                    var slotSize = context.previewIcon ? Mathf.Min(side ? width * .48f : width, side ? height : height * .48f) : 0f;
                    var textWidth = side ? width - slotSize - 2f * pad : width - 2f * pad;
                    context.missingHeadline.fontSize = 20;
                    var titleLine = TextLineHeight(context.missingHeadline);
                    var creativeGap = context.previewIcon && !side ? 24f : 0f;
                    var listingRoom = height - (side ? 0f : slotSize + creativeGap) - 2f * pad;
                    var textRoom = listingRoom - 8f - 12f - 48f;
                    var title = Mathf.Min(TextHeight(context.missingHeadline, textWidth) + 1f,
                            TextLinesHeight(context.missingHeadline, Mathf.Max(1, WholeLinesThatFit(context.missingHeadline, textRoom - TextLineHeight(context.missingMetadata)))));
                    var metadata = Mathf.Min(TextHeight(context.missingMetadata, textWidth) + 1f,
                            TextLinesHeight(context.missingMetadata, Mathf.Max(1, WholeLinesThatFit(context.missingMetadata, textRoom - title))));
                    var bodyLine = TextLineHeight(context.missingBody);
                    var body = TextHeight(context.missingBody, textWidth) + 1f;
                    var actionGap = 24f;
                    if (title + 8f + metadata + 12f + body + actionGap + 48f > listingRoom) actionGap = 12f;
                    body = Mathf.Min(body, TextLinesHeight(context.missingBody, WholeLinesThatFit(context.missingBody, listingRoom - title - 8f - metadata - 12f - actionGap - 48f)));
                    context.missingBody.gameObject.SetActive(body >= bodyLine);
                    var listing = title + 8f + metadata + (body >= bodyLine ? 12f + body : 0f) + actionGap + 48f;
                    var blockHeight = slotSize + creativeGap + listing;
                    var contentHeight = side ? Mathf.Max(slotSize, listing + 2f * pad) : blockHeight + 2f * pad;
                    var faceHeight = bleeds ? height : Mathf.Min(height, contentHeight);
                    context.card.sizeDelta = new(width, faceHeight);
                    context.card.anchoredPosition = new((safe.x - (context.panel.rect.width - safe.xMax)) / 2f, (context.panel.rect.height - safe.yMax - safe.y - barHeight) / 2f);
                    Stretch(context.missingCreativeContent);
                    var textX = side ? slotSize + pad : pad;
                    var blockTop = (faceHeight - blockHeight) / 2f;
                    var y = side ? (faceHeight - listing) / 2f : blockTop + slotSize + creativeGap;
                    if (!context.previewIcon) y = (faceHeight - listing) / 2f;
                    SetTopLeftRect(context.missingHeadline.rectTransform, new(textX, -y), new(textWidth, title));
                    y += title + 8f;
                    SetTopLeftRect(context.missingMetadata.rectTransform, new(textX, -y), new(textWidth, metadata));
                    y += metadata + (body >= bodyLine ? 12f : 0f);
                    SetTopLeftRect(context.missingBody.rectTransform, new(textX, -y), new(textWidth, body));
                    y += body + actionGap;
                    var actionWidth = Mathf.Min(360f, textWidth);
                    var label = context.missingCta.GetComponentInChildren<Text>();
                    ActionRect(context.missingCta, label, textX + (textWidth - actionWidth) / 2f, y, actionWidth, 48f);
                    context.missingCreativeIcon.gameObject.SetActive(context.previewIcon);
                    if (context.missingMediaSlot == null) {
                        context.missingMediaSlot = new GameObject("Icon Media Slot", typeof(RectTransform)).GetComponent<RectTransform>();
                        context.missingMediaSlot.SetParent(context.card, false);
                    }
                    context.missingMediaSlot.gameObject.SetActive(context.previewIcon);
                    if (context.previewIcon) {
                        SetTopLeftRect(context.missingMediaSlot, new(side ? 0f : (width - slotSize) / 2f, side ? -(faceHeight - slotSize) / 2f : -blockTop), new(slotSize, slotSize));
                        context.missingCreativeIcon.SetParent(context.missingMediaSlot, false);
                        var sharp = Mathf.Min(slotSize, CreativeIconLimit());
                        SetTopLeftRect(context.missingCreativeIcon, new((slotSize - sharp) / 2f, -(slotSize - sharp) / 2f), new(sharp, sharp));
                        if (context.missingCreativeBackdrop == null) context.missingCreativeBackdrop = CreateCreativeBackdrop(bleeds ? context.panel : context.card, "Icon Backdrop");
                        context.missingCreativeBackdrop.gameObject.SetActive(true);
                        if (bleeds) {
                            context.missingCreativeBackdrop.SetAsLastSibling();
                            context.missingCreativeBackdrop.SetSiblingIndex(context.card.GetSiblingIndex());
                        } else context.missingCreativeBackdrop.SetAsFirstSibling();
                        var copy = context.missingCreativeBackdrop.GetComponent<EditorMediaGraphic>();
                        copy.Creative = context.missingCreativeIcon;
                        copy.IconCopy = true;
                        var backdropSize = bleeds
                                ? side ? new Vector2(safe.x + slotSize, context.panel.rect.height) : new Vector2(context.panel.rect.width, safe.y + blockTop + slotSize)
                                : side ? new Vector2(slotSize, faceHeight) : new Vector2(width, blockTop + slotSize);
                        SetTopLeftRect(context.missingCreativeBackdrop, Vector2.zero, backdropSize);
                        context.PlaceBadgesOnPicture(context.card, context.missingMediaSlot);
                        if (!bleeds) context.InsetCardMarks();
                    } else {
                        if (context.missingCreativeBackdrop != null) context.missingCreativeBackdrop.gameObject.SetActive(false);
                        context.SurfaceMarks(context.card, corner);
                    }
                    context.attributionRect.SetAsLastSibling();
                    context.adChoicesRect.SetAsLastSibling();
                    if (context.cardEdge != null) {
                        context.cardEdge.sizeDelta = context.card.sizeDelta + new Vector2(2f, 2f);
                        context.cardEdge.anchoredPosition = context.card.anchoredPosition;
                    }
                    context.PlaceCardControls(safe.y, safe.x, context.panel.rect.width - safe.xMax, false);
                    AnchorFaceControls(context);
                    context.StyleControls();
                    if (bar) {
                        if (context.appBar == null) context.CreateAppBar(context.panel);
                        context.PlaceAppBar(Screen.width / uiScale, safe.y, context.panel.rect.width - safe.xMax);
                    }
                }
            }

            static void FitFaceAction(EditorAd context) {
                var rect = context.callToActionLayoutElement.GetComponent<RectTransform>();
                var width = Mathf.Min(360f, rect.rect.width);
                // Layout owns the row; only its painted button is width capped.
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                rect.anchoredPosition = new((context.cardInfo.rect.width - width) / 2f + width * rect.pivot.x - context.cardInfo.rect.width * rect.anchorMin.x, rect.anchoredPosition.y);
                context.callToActionText.fontSize = 16;
                context.callToActionText.fontStyle = FontStyle.Bold;
                Round(rect.GetComponent<Image>(), 24f);
            }

            static void RefitFaceText(EditorAd context) {
                context.ClampCardBody(context.faceBodyLines);
                context.ClampCardHeadline(context.faceHeadlineLines);
                ClampCardAdvertiser(context, context.faceAdvertiserLines);
            }

            static bool GiveFaceSpace(EditorAd context, int step) {
                if (step == 0) {
                    var group = context.cardInfo.GetComponent<VerticalLayoutGroup>();
                    group.padding.top = 12;
                    group.padding.bottom = context.cardLandscape || !Bleeds(context.config) ? 12 : 0;
                    group.spacing = Mathf.Min(group.spacing, 12f);
                    var gap = context.cardInfo.Find("Gap")?.GetComponent<LayoutElement>();
                    if (gap != null) gap.minHeight = gap.preferredHeight = 12f;
                    return true;
                }
                if (context.cardIcon.preferredHeight > CardSmallIconDp) {
                    context.SizeCardIcon(CardSmallIconDp);
                    return true;
                }
                var lines = WholeLinesThatFit(context.cardBodyText, context.cardBody.preferredHeight);
                if (context.cardBodyText.gameObject.activeSelf && lines > 1) {
                    context.ClampCardBody(lines - 1);
                    return true;
                }
                if (context.cardBodyText.gameObject.activeSelf) {
                    context.cardBodyText.gameObject.SetActive(false);
                    return true;
                }
                // Lower-priority fields give way before the headline.
                if (context.faceAdvertiserLines > 1) {
                    ClampCardAdvertiser(context, context.faceAdvertiserLines - 1);
                    return true;
                }
                if (context.faceHeadlineLines > 1) {
                    context.ClampCardHeadline(context.faceHeadlineLines - 1);
                    return true;
                }
                return false;
            }

            static void ClampCardAdvertiser(EditorAd context, int lines) {
                var layout = context.cardAdvertiser.GetComponent<LayoutElement>();
                ClampCardText(context.cardAdvertiser, layout, context.advertiserSource, lines, 1f);
                context.faceAdvertiserLines = WholeLinesThatFit(context.cardAdvertiser, layout.preferredHeight);
            }

            static void AnchorFaceControls(EditorAd context) {
                if (HasAppBar(context.config)) return;
                context.AnchorPanelControls();
            }
        }

        private void PlaceCardBadges() {
            PlaceBadgesOnPicture(card, cardMedia.GetComponent<RectTransform>());
            if (!Bleeds(config)) InsetCardMarks();
            if (cardBackdrop == null) return;

            // Across the screen from its top edge to the foot of the picture -
            // the interstitial's to the top of the app's strip, the stage the
            // picture stands in the middle of - or in landscape down from its
            // left edge to the picture's right: the controls stand on it,
            // clear of the creative.
            var corners = new Vector3[4];
            cardMedia.GetComponent<RectTransform>().GetWorldCorners(corners);
            var panelRect = panel.rect;
            var bottomRight = panel.InverseTransformPoint(corners[3]);
            var foot = bottomRight.y;
            cardBackdrop.GetComponent<EditorMediaGraphic>().Creative =
                    cardMedia.GetComponent<RectTransform>();
            cardBackdrop.anchoredPosition = Vector2.zero;
            cardBackdrop.sizeDelta = cardLandscape
                    ? new(bottomRight.x - panelRect.xMin, panelRect.height)
                    : new(panelRect.width, panelRect.yMax - foot);
            cardBackdrop.gameObject.SetActive(cardMedia.gameObject.activeSelf);
        }

        // How far the app open card's landscape picture stands in from the
        // card's left, top and bottom: by what the card's rounding takes from
        // a corner, no more - its own corners touch the curve, and not a
        // pixel of the creative is cut. Nothing on the full-screen faces,
        // whose corners are square.
        private static float CardMediaInset(bool bleeds) =>
                bleeds ? 0f : Mathf.Ceil(CardCornerDp * rectAdCornerInsetRatio);

        // How far down from the app open card's top a picture this wide,
        // centered, has to start for its top corners to stay inside the
        // card's rounding: the radius down across the card's whole width,
        // nothing once it stands a radius in from the sides, and between the
        // two where the curve passes over its corner.
        private static float CardCornerClearance(float width, float faceWidth) {
            var inFromSide = (faceWidth - width) / 2f;
            if (inFromSide >= CardCornerDp) return 0f;
            var across = CardCornerDp - Mathf.Max(0f, inFromSide);
            return Mathf.Ceil(
                CardCornerDp - Mathf.Sqrt(CardCornerDp * CardCornerDp - across * across));
        }

        // The badge and the AdChoices mark on the picture's top corners,
        // their centers on one line: the picture is the ad and what is
        // around it is not.
        // The Ad tag's corners as the build target's device draws them,
        // wherever it stands: all four slightly round on iOS, square on
        // Android.
        private void ShapeBadge() {
            var image = attributionRect.GetComponent<Image>();
            if (UnityEditor.EditorUserBuildSettings.activeBuildTarget is UnityEditor.BuildTarget.iOS) {
                Round(image, BadgeCornerDp);
            } else {
                image.sprite = null;
                image.type = Image.Type.Simple;
            }
        }

        // Flush on the picture's top corners, which are square everywhere.
        private void PlaceBadgesOnPicture(RectTransform frame, RectTransform media) {
            var corners = new Vector3[4];
            media.GetWorldCorners(corners);
            var topLeft = frame.InverseTransformPoint(corners[1]);
            var topRight = frame.InverseTransformPoint(corners[2]);
            var frameRect = frame.rect;
            var left = topLeft.x - frameRect.xMin;
            var right = frameRect.xMax - topRight.x;
            var top = frameRect.yMax - topLeft.y;
            SetTopLeftRect(
                attributionRect
              , new(left, -top)
              , new(AttributionWidthDp, AttributionHeightDp));
            ShapeBadge();
            SetTopRightRect(
                adChoicesRect
              , new(-right, -top)
              , new(AdChoicesSizeDp, AdChoicesSizeDp));
        }

        private void ResetCardGiveWay() {
            var group = cardInfo.GetComponent<VerticalLayoutGroup>();
            group.padding.top = cardLandscape ? 12 : 24;
            group.padding.bottom = cardLandscape ? 12 : Bleeds(config) ? 0 : CardPaddingDp;
            faceBodyLines = 1000;
            faceHeadlineLines = faceAdvertiserLines = 1000;
            cardBodyText.gameObject.SetActive(true);
            cardBody.preferredHeight = -1f;
            cardBody.minHeight = -1f;
            cardBodyText.text = bodySource;
            headlineText.fontSize = cardHeadlineSize;
            headlineText.text = headlineSource;
            cardHeadline.preferredHeight = -1f;
            cardHeadline.minHeight = -1f;
            SizeCardIcon(
                config.Layout is FullScreenLayout.EndCard
                        ? EndCardIconDp
                        : CardIconDp);
        }

        // Measure baseline spacing before capping whole lines.
        private void ClampCardBody(int lines) {
            faceBodyLines = lines;
            ClampCardText(cardBodyText, cardBody, bodySource, lines, 1.15f);
        }

        private void ClampCardHeadline(int lines) {
            ClampCardText(headlineText, cardHeadline, headlineSource, lines, 1f);
            faceHeadlineLines = WholeLinesThatFit(headlineText, cardHeadline.preferredHeight);
        }

        private static void ClampCardText(
            Text label
          , LayoutElement layout
          , string value
          , int lines
          , float spacing) {
            label.text = value;
            var natural = TextHeight(label, Mathf.Max(1f, label.rectTransform.rect.width)) + 1f;
            var height = Mathf.Min(natural, TextLinesHeight(label, Mathf.Max(1, lines)));
            layout.minHeight = layout.preferredHeight = height;
            Ellipsize(label, value, label.rectTransform.rect.width, height);
        }

        // Always start from the source, including when all of it now fits.
        private static void Ellipsize(Text label, string value, float width, float height) {
            label.text = value;
            if (width <= 0f || height < TextLineHeight(label) - .1f) {
                label.text = "";
                return;
            }
            var settings = label.GetGenerationSettings(new Vector2(width, height));
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Truncate;
            var generator = new TextGenerator();
            generator.Populate(value, settings);
            var plain = System.Text.RegularExpressions.Regex.Replace(value, "<[^>]*>", "");
            if (generator.characterCountVisible >= plain.Length && TextHeight(label, width) <= height + .1f) return;
            value = plain;
            // Character visibility alone includes partially clipped last lines.
            var low = 0;
            var high = value.Length;
            var result = "…";
            while (low <= high) {
                var count = (low + high) / 2;
                var candidate = value[..count].TrimEnd() + "…";
                label.text = candidate;
                generator.Populate(candidate, settings);
                if (generator.characterCountVisible >= candidate.Length && TextHeight(label, width) <= height + .1f) {
                    result = candidate;
                    low = count + 1;
                } else high = count - 1;
            }
            label.text = result;
        }

        private void SizeCardIcon(float size) {
            cardIcon.minWidth = cardIcon.preferredWidth = size;
            cardIcon.minHeight = cardIcon.preferredHeight = size;
            var image = cardIcon.GetComponent<Image>();
            if (image != null) Round(image, size * IconCornerRatio);
            if (image != null) EdgeIcon(image.transform, size * IconCornerRatio);
        }

        // The discs and their glyphs in the backdrop's colors.
        private void StyleControls() {
            foreach (var control in new[] {
                         closeButton != null ? closeButton.gameObject : null
                       , countdownControl }) {
                if (control == null) continue;

                var image = control.GetComponent<Image>();

                image.color = DiscColor;
                foreach (var graphic in control.GetComponentsInChildren<Graphic>(true)) {
                    if (graphic != image) graphic.color = GlyphColor;
                }
            }
            SyncAppBar();
        }

        // nearPicture: the left control stands right of the picture.
        private void PlaceCardControls(
            float safeTop
          , float safeLeft
          , float safeRight
          , bool nearPicture) {
            var left = safeLeft;
            if (nearPicture && cardMedia.gameObject.activeSelf) {
                var parent = (RectTransform) card.parent;
                var corners = new Vector3[4];
                cardMedia.GetComponent<RectTransform>().GetWorldCorners(corners);
                left = parent.InverseTransformPoint(corners[2]).x - parent.rect.xMin;
            }
            foreach (var (control, onLeft) in new[] {
                         (closeButton != null ? closeButton.gameObject : null
                        , closeControlOnLeft)
                       , (countdownControl, countdownControlOnLeft) }) {
                if (control == null) continue;

                var rect = control.GetComponent<RectTransform>();
                var size = new Vector2(ControlSizeDp, ControlSizeDp);
                var y = -(safeTop + CardControlTopDp);
                if (onLeft) {
                    SetTopLeftRect(rect, new(left + CardControlInsetDp, y), size);
                } else {
                    SetTopRightRect(rect, new(-(safeRight + CardControlInsetDp), y), size);
                }
            }
        }

        private static bool HasAppBar(EditorAdConfig config) {
            return config.Layout is FullScreenLayout.AppOpen
                && !config.Close.RedirectOnClose;
        }

        // The app's return bar keeps both rounded ends visible.
        private void CreateAppBar(RectTransform panel) {
            var barObject = new GameObject(
                AppBarObjectName
              , typeof(RectTransform)
              , typeof(Image)
              , typeof(Button)
              , typeof(HorizontalLayoutGroup));
            barObject.transform.SetParent(panel, false);
            appBar = barObject.GetComponent<RectTransform>();
            var shape = barObject.GetComponent<Image>();
            Round(shape, AppBarHeightDp / 2f);
            shape.color = Theme.Surface;
            var row = barObject.GetComponent<HorizontalLayoutGroup>();
            row.padding = new(14, AppBarHeightDp / 2 + 8, 0, 0);
            row.spacing = 10;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            barObject.GetComponent<Button>().onClick.AddListener(() => {
                if (countdownRemaining > 0f) return;
                Dismiss(false);
            });

            var gameIcon = CreateIcon(barObject.transform, AppBarIconDp);
            // The game's own icon where the project has one.
            var icons = UnityEditor.PlayerSettings.GetIcons(
                UnityEditor.Build.NamedBuildTarget.Unknown
              , UnityEditor.IconKind.Any);
            var picture = gameIcon.GetComponentInChildren<RawImage>();
            if (picture != null && icons.Length > 0 && icons[0] != null) {
                picture.texture = icons[0];
            }

            var name = CardText(
                barObject.transform, Application.productName, 15, Theme.Ink);
            name.alignment = TextAnchor.MiddleLeft;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            appBarName = name;

            // The spinner and Continue to app share one slot as wide as the
            // wider, so the bar keeps its length when one replaces the other.
            var slot = new GameObject("State", typeof(RectTransform), typeof(LayoutElement));
            slot.transform.SetParent(barObject.transform, false);
            var slotLayout = slot.GetComponent<LayoutElement>();

            var spinnerObject = new GameObject(
                "Spinner", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            spinnerObject.transform.SetParent(slot.transform, false);
            var spinnerRect = spinnerObject.GetComponent<RectTransform>();
            spinnerRect.anchorMin = spinnerRect.anchorMax = new(1f, .5f);
            spinnerRect.pivot = new(.5f, .5f);
            spinnerRect.sizeDelta = new(20f, 20f);
            spinnerRect.anchoredPosition = new(-10f, 0f);
            var spinnerImage = spinnerObject.GetComponent<Image>();
            spinnerImage.sprite = ArcSprite();
            spinnerImage.color = Theme.Primary;
            spinnerImage.raycastTarget = false;
            var spinnerLayout = spinnerObject.GetComponent<LayoutElement>();
            spinnerLayout.minWidth = spinnerLayout.preferredWidth = 20f;
            spinnerLayout.minHeight = spinnerLayout.preferredHeight = 20f;
            appBarSpinner = spinnerObject.GetComponent<RectTransform>();

            // The action, so it weighs as much as the name beside it.
            var go = CardText(
                slot.transform, AppBarContinueText + "  ›", 15, Theme.Ink);
            go.alignment = TextAnchor.MiddleRight;
            go.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(go.rectTransform);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            // Wider by the gap after the name, the slot's content held right.
            slotLayout.minWidth = slotLayout.preferredWidth =
                    Mathf.Max(20f, go.preferredWidth) + AppBarNameGapDp - row.spacing;
            slotLayout.minHeight = slotLayout.preferredHeight = 20f;
            appBarReady = go.gameObject;
            SyncAppBar();
        }

        // Keep both rounded ends inside the safe area.
        private void PlaceAppBar(float width, float safeTop, float safeRight) {
            var row = appBar.GetComponent<HorizontalLayoutGroup>();
            row.padding.right = 14;
            var stateWidth = LayoutUtility.GetPreferredWidth(appBar.Find("State") as RectTransform);
            var fixedWidth = row.padding.left + AppBarIconDp + 2f * row.spacing + stateWidth + row.padding.right;
            var safeLeft = Screen.safeArea.xMin / ResolveUIScale();
            var nameWidth = Mathf.Min(appBarName.preferredWidth, Mathf.Max(0f, width - safeLeft - safeRight - 2f * AppBarGapDp - fixedWidth));
            var nameLayout = appBarName.GetComponent<LayoutElement>();
            nameLayout.minWidth = nameLayout.preferredWidth = nameWidth;
            Ellipsize(appBarName, Application.productName, nameWidth, 20f);
            var barWidth = row.padding.left + AppBarIconDp + 2 * row.spacing
                    + nameWidth
                    + LayoutUtility.GetPreferredWidth(appBar.Find("State") as RectTransform)
                    + row.padding.right;
            SetTopRightRect(
                appBar
              , new(-(safeRight + AppBarGapDp), -(safeTop + AppBarGapDp))
              , new(barWidth, AppBarHeightDp));
            LayoutRebuilder.ForceRebuildLayoutImmediate(appBar);
        }

        // Where the app bar is the way out, it shows the countdown's state
        // and the corner controls stay out of sight. The countdown keeps
        // running underneath, because Update reads it.
        private void SyncAppBar() {
            if (config == null || !cardLayout || !HasAppBar(config)) return;

            var done = countdownRemaining <= 0f;
            if (closeButton != null) {
                closeButton.transform.localScale = Vector3.zero;
            }
            if (countdownControl != null) {
                countdownControl.transform.localScale = Vector3.zero;
            }
            if (appBarSpinner != null) appBarSpinner.gameObject.SetActive(!done);
            if (appBarReady != null) appBarReady.SetActive(done);
        }

        private void SpinAppBar() {
            if (appBarSpinner == null || !appBarSpinner.gameObject.activeSelf) return;

            appBarSpinner.Rotate(
                0f, 0f, -AppBarSpinDegreesPerSecond * Time.unscaledDeltaTime);
        }

        // Three quarters of a ring, as the platform spinners draw it.
        private static Sprite arcSprite;

        private static Sprite ArcSprite() {
            if (arcSprite != null) return arcSprite;

            const int Size = 64;
            const float Outer = Size * .5f - 1f;
            const float Stroke = 7f;
            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; ++y) {
                for (var x = 0; x < Size; ++x) {
                    var p = new Vector2(x + .5f - Size * .5f, y + .5f - Size * .5f);
                    var angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    if (angle < 0f) angle += 360f;
                    var ring = Mathf.Abs(p.magnitude - (Outer - Stroke * .5f));
                    var alpha = angle <= 270f
                            ? Mathf.Clamp01(Stroke * .5f + .5f - ring)
                            : 0f;
                    pixels[y * Size + x] = new Color32(
                        255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) {
                wrapMode   = TextureWrapMode.Clamp
              , filterMode = FilterMode.Bilinear
              , hideFlags  = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            arcSprite = Sprite.Create(
                texture, new Rect(0f, 0f, Size, Size), new Vector2(.5f, .5f));
            arcSprite.hideFlags = HideFlags.HideAndDontSave;
            return arcSprite;
        }
    }
}