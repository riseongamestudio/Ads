using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;
namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    // The in-Editor stand-in for a device native ad. It mirrors the device
    // renderer's representative layouts - the stacked overlay with its
    // full-bleed media and corner controls, and the rect ad as either
    // the scrim-over-media template or the media-top column - so a developer
    // sees in play mode roughly what the device will draw, without any of
    // the device's loading behavior.
    internal sealed partial class EditorAd : MonoBehaviour {
        private enum RectAdTier {
            Compact
          , Regular
          , Roomy
        }

        private const string AdObjectName           = "Native Editor Ad";
        private const string BuiltInFontName        = "LegacyRuntime.ttf";
        private const string AdAttributionText      = "Ad";
        private const string AdChoicesText          = "AdChoices";
        // Filled as a test ad, AdMob as the advertiser with its icon.
        private string       headlineSource           = "Test Ad";
        private string       advertiserSource         = "AdMob";
        // As the device writes the rating, a star and the score.
        // Five stars filled to the score in Google's yellow, then the score,
        // as the device draws the rating; 4.8 fills the fifth all but a
        // sliver, which a glyph cannot show.
        private const string StarRatingText         = "<Color=#FBBC04>★★★★★</Color> 4.8";
        private string       bodySource               = "This native test ad stands in for AdMob's. On a device, the real ad shows here.";
        private string       callToActionSource       = "Install";
        // Where the pack keeps the advertiser's icon, from its folder.
        private const string AdvertiserIconPath     = "/Editor/AdMobIcon.png";
        private const string ClickLogText           = "Native ad preview click";
        // The preview stands in for an AdMob ad, so a click leads to AdMob.
        private const string TestAdClickUrl         = "https://admob.google.com/home/";
        private const string AdChoicesUrl           = "https://support.google.com/My-Ad-Center-Help/answer/12155764";
        private const string AdChoicesClickLogText  = "Native AdChoices preview click";
        private const string PanelObjectName        = "Native Ad Panel";
        private const string BackdropObjectName     = "Backdrop";
        private const string ContentAreaObjectName  = "Content Area";
        private const string ContentObjectName      = "Content";
        private const string DetailsObjectName      = "Details";
        private const string IdentityRowObjectName  = "Identity Row";
        private const string IdentityTextObjectName = "Identity Text";
        private const string IconObjectName         = "Icon";
        private const string IconText               = "APP";
        private const string MediaObjectName        = "Media";
        private const string ScrimObjectName        = "Scrim";
        private const string CloseObjectName        = "Close";
        private const string CountdownObjectName    = "Countdown";
        // U+2715, the mark the device draws. U+00D7 - the multiplication
        // sign that used to stand here - is a math operator: thinner, and
        // sitting on the math axis rather than centered in its box.
        private const string CloseText                = "✕";

        // The device spends 5dp a side, not the 20dp gutters an early build
        // had - and only on text: the media bleeds edge to edge.
        private const int ContentHorizontalPaddingDp = 5;
        private const int ContentSpacingDp           = 4;
        // The device's control strip: CONTROL_STRIP_HEIGHT_DP on Android,
        // kRANControlStripHeight on iOS. Both are 30.
        private const int ControlSizeDp         = 30;
        // Shared 18dp marks; only a smaller cell can shrink them.
        private const int AdChoicesSizeDp                = 18;
        // A control's disc is 30dp; a press counts this far around it.
        private const int ControlTouchSlopDp = 9;
        // The stacked half panel's text and button, in from the screen's
        // edges; the picture runs edge to edge. STACKED_TEXT_INSET_DP.
        private const int StackedTextInsetDp = 16;
        private const int HalfBottomPaddingDp = 8;
        // The gap under the half panel's picture: kRANMediaLowerSeam on iOS.
        private const int HalfMediaLowerSeamDp = 8;
        // The half panel's controls, in from its sides.
        private const int HalfMarkInsetDp = 6;
        // The Ad tag's corners: a small rounding, not round ends.
        private const float BadgeCornerDp = 4f;
        // The half panel's strip: the 30dp disc with 6dp above and below.
        // HALF_CONTROL_STRIP_DP on Android, kRANHalfControlStrip on iOS.
        private const int HalfControlStripDp = 42;
        private const int AttributionWidthDp  = 26;
        private const int AttributionHeightDp    = 18;
        private const int AttributionFontSize    = 11;
        private const int IconSizeDp             = 36;
        private const int IconGapDp              = 8;
        private const int IconFontSize           = 10;
        private const float MaxIconRowWidthRatio = 0.33f;
        private const int MediaMinSizeDp         = 120;
        // The device rule verbatim: a headline line beside an icon keeps at
        // least this width, otherwise the icon stands alone and the text
        // takes the full width below it.
        private const int MinIconRowTextWidthDp        = 72;
        private const int RectAdCtaMinHeightDp         = 18;
        private const int RectAdCtaMaxHeightDp         = 36;
        // The device's compact tier: the headline a step above the lines
        // under it, those at Material's smallest label (RectAdViewFactory).
        private const int RectAdCompactFontSize        = 14;
        private const int RectAdSecondaryFontSize      = 11;
        private const float RectAdTextHeightMultiplier = 1.2f;
        private const int RectAdCtaMinFontSize         = 10;
        private const int RectAdAttributionMinFontSize = 5;
        private const int MinBadgeSizePx               = 15;
        private const int RectAdRegularShortSideDp     = 150;
        private const int RectAdRoomyShortSideDp       = 280;
        private const int RectAdCompactIconDp          = 24;
        private const int RectAdRegularIconDp          = 36;
        private const int RectAdRoomyIconDp            = 48;
        private const int RectAdCompactGapDp           = 1;
        private const int RectAdRegularGapDp           = 3;
        private const int RectAdRoomyGapDp             = 5;
        private const int FullScreenHeadlineFontSize   = 18;
        private const int CompactHeadlineFontSize      = 15;
        private const int AdvertiserFontSize           = 12;
        private const int BodyFontSize                 = 13;
        private const int MediaLabelFontSize           = 15;
        // The device's own numbers, not a size that merely looks close:
        // OverlayAdContentView draws these at CLOSE_TEXT_SIZE_SP 20 and
        // COUNTDOWN_TEXT_SIZE_SP 15 inside a 30dp box. This canvas works in
        // dp already, so sp carries over unchanged. Close is deliberately
        // the larger of the two - that difference is part of the look.
        private const int CloseFontSize              = 20;
        private const int CountdownFontSize          = 15;
        private const int CallToActionFontSize       = 16;
        private const int CallToActionHeightDp       = 48;
        private const float CanvasMatchWidthOrHeight = 0.5f;
        private const float ScreenChangeTolerance    = 0.001f;
        // The device's half-screen floor: MinPanelHeightDp on Android,
        // kRANMinPanelHeight on iOS. Both are 48.
        private const int   MinPanelHeightDp   = 48;
        private const float DefaultHeightRatio = 0.5f;
        // The device's slide: SLIDE_DURATION_MS on Android, kRANSlideDuration
        // on iOS. Timed on the unscaled clock, because whatever stands
        // behind the panel may be holding the game at a time scale of zero.
        private const float SlideDurationSeconds         = 0.25f;
        private const float TextHeightMultiplier         = 1.5f;
        private const float AndroidBaselineDpi           = 160f;
        private const float MinDeviceSimulatorDpi        = 160f;
        private const float RectAdCtaShortSideRatio      = 0.18f;
        private const float RectAdBadgeShortSideRatio    = 0.10f;
        private const float RectAdAttributionAspectRatio = 4f / 3f;
        private const float RectAdCtaFontHeightRatio     = 0.5f;
        // How far a straight-edged asset has to stand back from a rounded
        // corner of radius r so that its own corner just touches the arc:
        // d = r * (1 - 1 / sqrt 2). The device's number, computed the
        // device's way (ceil in pixels) before it is scaled for the canvas.
        private static readonly float rectAdCornerInsetRatio =
                1f - Mathf.Sqrt(.5f);
        // Text is sized by the box it sits in. The same preview draws a 96dp
        // feed cell and a full screen, so one point size cannot serve both:
        // it looks lost in the roomy box and cramped in the tight one. These
        // are the share of the box a label's cap height should take, with a
        // floor so it stays legible and a ceiling so it never shouts.
        private const float IconTextBoxRatio         = 0.26f;
        private const int   IconTextMinSize          = 5;
        private const int   IconTextMaxSize          = 16;
        private const float CallToActionTextBoxRatio = 0.40f;
        private const int   CallToActionTextMinSize  = 7;
        private const int   CallToActionTextMaxSize  = 18;
        private const float MediaLabelBoxRatio       = 0.085f;
        private const int   MediaLabelMinSize        = 6;
        private const int   MediaLabelMaxSize        = 18;
        private const float AttributionTextBoxRatio  = 0.62f;
        private const int   AttributionTextMinSize   = 4;
        private const int   AttributionTextMaxSize   = 12;
        private static readonly Vector2 referenceResolution =
                new(360f, 800f);
        // Over a picture's veil, whatever the theme.
        private static readonly Color secondaryTextColor =
                new(1f, 1f, 1f, 0.8f);
        // The close and the timer are tonal discs, as the device draws them:
        // a faint tint of what is behind them (#14000000, or #24FFFFFF over
        // what is dark) and a glyph in the theme's secondary ink. Over the
        // panel the tint is blended here, opaque, so a linear project shows
        // the device's color; over the dimmed game around the app open ad's
        // card only a translucent white can follow what shows through.
        // Over the creative's blurred copy, which takes any color the creative
        // has: the device's dark translucent disc (#66000000) and white glyph.
        private Color DiscColor => EndCardBackdrop || HalfBackdrop
                ? Shade(.4f)
                : DimmedBackdrop
                ? new(1f, 1f, 1f, QualitySettings.activeColorSpace is ColorSpace.Linear
                        ? Mathf.Pow(.14f, 2.2f)
                        : .14f)
                : Color.Lerp(
                    Theme.Surface
                  , DarkSurface ? Color.white : Color.black
                  , DarkSurface ? .14f : .078f);
        private Color GlyphColor => EndCardBackdrop || HalfBackdrop
                ? Color.white
                : DimmedBackdrop || DarkSurface
                ? new(.89f, .89f, .89f, 1f)
                : new(.267f, .278f, .275f, 1f);
        private bool DimmedBackdrop => cardLayout && !Bleeds(config);
        // The end card's controls stand on its copy of the creative in
        // portrait; in landscape they stand on the listing.
        private bool EndCardBackdrop =>
                cardLayout && config.Layout is FullScreenLayout.EndCard && !cardLandscape
                && (previewPicture || previewIcon);
        // The half panel's controls stand on its copy of the creative.
        private bool HalfBackdrop =>
                config.Mode is EditorAdMode.Collapsible
                && creativeBackdrop != null
                && creativeBackdrop.gameObject.activeSelf;
        // A gray pill with white text, solid: Google's gray 700, as the
        // device draws it.
        private static readonly Color attributionColor =
                new(.373f, .388f, .408f, 1f);

        // The device's light and dark appearance, the Ads placeholders'
        // Material 3 colors: surface, ink, gray and the call to action.
        private sealed class Palette {
            public Color Surface, Ink, Gray, Primary;
        }

        private static readonly Palette lightPalette = new() {
            Surface = Color.white, Ink = new(.12f, .12f, .12f, 1f), Gray = new(.27f, .28f, .27f, 1f), Primary = new(.04f, .34f, .82f, 1f)
        };

        private static readonly Palette darkPalette = new() {
            Surface = new(.16f, .16f, .17f, 1f), Ink = new(.89f, .89f, .89f, 1f), Gray = new(.77f, .78f, .77f, 1f), Primary = new(.1f, .45f, .91f, 1f)
        };

        // The Editor's theme stands in for the device's.
        private static bool DarkTheme => UnityEditor.EditorGUIUtility.isProSkin;
        private static Palette Theme => DarkTheme ? darkPalette : lightPalette;
        // What the controls stand on: dark when the palette's surface is.
        private static bool DarkSurface => Theme.Surface.grayscale < .5f;

        private enum Slide {
            None
          , In
          , Out
        }

        private Action onDismissed;
        private Action onDisplayed;
        private EditorAdConfig config;
        private CanvasGroup canvasGroup;
        private Slide slide;
        private float slideElapsed;
        private bool slideOutOnClose;
        private CanvasScaler canvasScaler;
        private RectTransform panel;
        private RectTransform content;
        private RectTransform attributionRect;
        private RectTransform adChoicesRect;
        private Image panelGraphic;
        // Rect ads only: the clearance every asset keeps from the rounded
        // corners, in canvas units; 0 on a square cell.
        private float rectAdCornerInset;
        // The device's blurred copy of the creative behind the half
        // panel's strip and picture, and behind a rect cell's picture
        // (PlaceCreativeBackdrops).
        private RectTransform creativeBackdrop;
        private RectTransform creativeBackdropMedia;
        private bool creativeBackdropWhole;
        private EditorAdaptiveLayoutGroup contentLayout;
        private LayoutElement mediaLayoutElement;
        private LayoutElement detailsLayoutElement;
        private VerticalLayoutGroup detailsLayout;
        private EditorProtectionGraphic halfScrim;
        private bool previewPicture = true;
        private bool previewIcon = true;
        private bool rectProtection;
        private bool fallbackRail;
        private RectTransform halfFallbackIcon;
        private Text halfMetadata;
        private RectTransform rowHeadlineClip;

        // Used by the capture harness to cover missing creative assets.
        internal void SetPreviewAssets(bool picture, bool icon) {
            previewPicture = picture;
            previewIcon = icon;
            RefreshResponsiveLayout(true);
        }
        private RectTransform identityRowRect;
        private RectTransform identityTextRect;
        private LayoutElement iconLayoutElement;
        private Text mediaLabel;
        private Text headlineText;
        private LayoutElement headlineLayoutElement;
        private Text callToActionText;
        private LayoutElement callToActionLayoutElement;
        private Text attributionText;
        private Button closeButton;
        private GameObject countdownControl;
        private Text countdownText;
        private bool closeControlOnLeft;
        private bool countdownControlOnLeft;
        private float countdownRemaining;
        private float lastUIScale = -1f;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;
        private bool dismissed;
        private bool externalUrlOpening;
        private bool externalUrlFocusLost;

        internal static EditorAd Show(
            EditorAdConfig config
          , Action onDismissed) {
            return Show(config, onDismissed, null, false, false);
        }

        // onDisplayed is only ever called for a slide: it is the moment the
        // panel arrives. Without one the panel is there as soon as this
        // returns, and the caller reports it itself.
        internal static EditorAd Show(
            EditorAdConfig config
          , Action onDismissed
          , Action onDisplayed
          , bool slideIn
          , bool slideOutOnClose) {
            var previewObject = new GameObject(
                AdObjectName
              , typeof(RectTransform)
              , typeof(Canvas)
              , typeof(CanvasScaler)
              , typeof(GraphicRaycaster)
              , typeof(CanvasGroup)
              , typeof(EditorAd));
            var preview = previewObject.GetComponent<EditorAd>();
            preview.Initialize(
                config
              , onDismissed
              , onDisplayed
              , slideIn
              , slideOutOnClose);
            return preview;
        }

        internal void Dismiss(bool slideOut) {
            if (slideOut) {
                StartSlideOut();
                return;
            }
            Finish(true);
        }

        internal void Release() {
            Finish(false);
        }

        internal void SetVisible(bool visible) {
            if (!this || dismissed) return;

            gameObject.SetActive(visible);
        }

        internal void SetPosition(Vector2Int positionPx) {
            if (!this || dismissed || config == null) return;

            config.SetPosition(positionPx);
            RefreshResponsiveLayout(true);
        }

        private void Initialize(
            EditorAdConfig config
          , Action dismissedCallback
          , Action displayedCallback
          , bool slideIn
          , bool slideOutOnClose) {
            this.config = config;
            onDismissed = dismissedCallback;
            onDisplayed = displayedCallback;
            canvasGroup = GetComponent<CanvasGroup>();
            // Only the half-screen panel slides; the other two are always
            // there at once and leave the same way.
            var slides = config.Mode is EditorAdMode.Collapsible;
            this.slideOutOnClose = slides && slideOutOnClose;

            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ResolveCanvasSortingOrder(config.Mode);

            canvasScaler = GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode =
                    CanvasScaler.ScaleMode.ConstantPixelSize;
            canvasScaler.scaleFactor = ResolveUIScale();

            panel = CreatePanel(config);
            cardLayout = config.Mode is EditorAdMode.FullScreen;
            if (cardLayout) {
                // The card carries its own badges.
                content = CreateCard(panel, config);
            } else if (config.Mode is EditorAdMode.RectAd) {
                content = CreateRectAdContent(panel, config);
            } else {
                content = CreateContent(panel, config);
            }
            if (!cardLayout) adChoicesRect = CreateBadges(panel);
            CreateControls(panel, config);
            StyleControls();
            Canvas.ForceUpdateCanvases();
            RefreshResponsiveLayout(true);

            // The preview never touches the time scale, so it can never
            // restart a game that something else is holding stopped.
            if (slides && slideIn) BeginSlide(Slide.In);
        }

        private static int ResolveCanvasSortingOrder(
            EditorAdMode mode) {
            return mode switch {
                EditorAdMode.FullScreen =>
                        EditorSortingOrder.FullScreenAd
              , EditorAdMode.Collapsible =>
                        EditorSortingOrder.HalfScreenAd
              , _ => EditorSortingOrder.RectAd
            };
        }

        private RectTransform CreatePanel(
            EditorAdConfig config) {
            var panelObject = new GameObject(
                PanelObjectName
              , typeof(RectTransform)
              , typeof(CanvasRenderer)
              , typeof(EditorRoundedStencilImage)
              , typeof(Button));
            panelObject.transform.SetParent(transform, false);

            var panel = panelObject.GetComponent<RectTransform>();
            ApplyPanelRect(
                panel
              , config
              , ResolveUIScale());

            panelGraphic = panelObject.GetComponent<Image>();
            panelGraphic.color = PanelColor(config);
            var backgroundIsClickable =
                    config.Mode is not EditorAdMode.RectAd;
            panelGraphic.raycastTarget = backgroundIsClickable;

            var panelButton = panelObject.GetComponent<Button>();
            panelButton.targetGraphic = panelGraphic;
            panelButton.transition = Selectable.Transition.None;
            panelButton.interactable = backgroundIsClickable;
            if (backgroundIsClickable) {
                panelButton.onClick.AddListener(
                    () => TryOpenUrl(
                        TestAdClickUrl
                      , ClickLogText));
            }
            if (config.Mode is EditorAdMode.RectAd
                    && config.RoundCornerPx > 0) {
                ApplyRoundedCorners(panelObject, panel, config);
            }
            return panel;
        }

        // A geometric curve keeps MSAA coverage in the stencil. Sprite-alpha
        // masks threshold coverage and turn an otherwise smooth curve into steps.
        private void ApplyRoundedCorners(
            GameObject panelObject
          , RectTransform panel
          , EditorAdConfig config) {
            ((EditorRoundedStencilImage)panelGraphic).cornerRadius = config.RoundCornerPx / ResolveUIScale();
            panelGraphic.color = Color.white;
            var mask = panelObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var backdropObject = new GameObject(
                BackdropObjectName
              , typeof(RectTransform)
              , typeof(Image));
            backdropObject.transform.SetParent(panel, false);
            backdropObject.transform.SetAsFirstSibling();
            Stretch(backdropObject.GetComponent<RectTransform>());
            var backdrop = backdropObject.GetComponent<Image>();
            backdrop.color = PanelColor(config);
            backdrop.raycastTarget = false;
        }

        // One sliced sprite per radius: the four corner cells hold the arc,
        // the center stretches. Rasterized from the rounded box's distance
        // field, the way the close glyph is, so the edge is anti-aliased
        // at any preview scale.
        private static readonly Dictionary<(int, int), Sprite> roundedRectSprites =
                new();

        // ring: only a band of that width along the edge.
        private static Sprite RoundedRectSprite(float radius, float ring = 0f) {
            const int TexelsPerUnit = 4;
            var r = Mathf.Max(1, Mathf.RoundToInt(radius * TexelsPerUnit));
            var band = ring * TexelsPerUnit;
            var key = (r, Mathf.RoundToInt(band));
            if (roundedRectSprites.TryGetValue(key, out var cached)
                    && cached != null) {
                return cached;
            }

            var size = 2 * r + 2;
            var half = new Vector2(size * .5f, size * .5f);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; ++y) {
                for (var x = 0; x < size; ++x) {
                    var p = new Vector2(x + .5f, y + .5f) - half;
                    var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y))
                          - half
                          + Vector2.one * r;
                    var d = Vector2.Max(q, Vector2.zero).magnitude
                          + Mathf.Min(Mathf.Max(q.x, q.y), 0f)
                          - r;
                    var alpha = Mathf.Clamp01(.5f - d)
                          * (band > 0f ? Mathf.Clamp01(band + .5f + d) : 1f);
                    pixels[y * size + x] = new Color32(
                        255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                wrapMode   = TextureWrapMode.Clamp
              , filterMode = FilterMode.Bilinear
              , hideFlags  = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            var sprite = Sprite.Create(
                texture
              , new Rect(0f, 0f, size, size)
              , new Vector2(.5f, .5f)
              , TexelsPerUnit
              , 0
              , SpriteMeshType.FullRect
              , new Vector4(r, r, r, r));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            roundedRectSprites[key] = sprite;
            return sprite;
        }

        // The device's number, computed the device's way - ceil in pixels -
        // then scaled for the canvas.
        private static float ResolveRectAdCornerInset(
            EditorAdConfig config
          , float uiScale) {
            if (config.RoundCornerPx <= 0) return 0f;
            return Mathf.Ceil(config.RoundCornerPx * rectAdCornerInsetRatio)
                 / uiScale;
        }

        private static void ApplyPanelRect(
            RectTransform panel
          , EditorAdConfig config
          , float uiScale) {
            if (config.Mode is EditorAdMode.FullScreen) {
                panel.anchorMin = Vector2.zero;
                panel.anchorMax = Vector2.one;
                panel.pivot = new(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
                panel.sizeDelta = Vector2.zero;
                panel.offsetMin = Vector2.zero;
                panel.offsetMax = Vector2.zero;
                return;
            }

            if (config.Mode is EditorAdMode.Collapsible) {
                // The device's height, fixed by the ratio and the screen and
                // never by the content, so it is the same number the ad
                // publishes as its PanelHeight before it shows.
                var resolvedHeight =
                        ResolveHalfScreenPanelHeight(config.HeightRatio)
                      / uiScale;
                panel.anchorMin = new(0f, 0f);
                panel.anchorMax = new(1f, 0f);
                panel.pivot = new(0.5f, 0f);
                panel.anchoredPosition = Vector2.zero;
                panel.sizeDelta = new(0f, Mathf.Max(resolvedHeight, MinPanelHeightDp + Screen.safeArea.yMin / uiScale));
                return;
            }

            var screenWidth = Screen.width / uiScale;
            var screenHeight = Screen.height / uiScale;
            var width = Mathf.Min(
                screenWidth
              , Mathf.Max(1f, config.SizePx.x / uiScale));
            var height = Mathf.Min(
                screenHeight
              , Mathf.Max(1f, config.SizePx.y / uiScale));
            var x = Mathf.Clamp(
                config.PositionPx.x / uiScale
              , 0f
              , Mathf.Max(0f, screenWidth - width));
            var y = Mathf.Clamp(
                config.PositionPx.y / uiScale
              , 0f
              , Mathf.Max(0f, screenHeight - height));
            panel.anchorMin = new(0f, 1f);
            panel.anchorMax = new(0f, 1f);
            panel.pivot = new(0f, 1f);
            panel.anchoredPosition = new(
                x
              , -y);
            panel.sizeDelta = new(width, height);
        }

        // ------------------------------------------------------------------
        // Overlay content - the stacked layout the device renders: media
        // bleeding edge to edge, the identity row, the body and a full-width
        // call to action, with the corner controls overlaid at the top.
        // ------------------------------------------------------------------

        private RectTransform CreateContent(
            RectTransform panel
          , EditorAdConfig config) {
            var fullScreen = config.Mode is EditorAdMode.FullScreen;
            var contentObject = new GameObject(
                ContentObjectName
              , typeof(RectTransform)
              , typeof(EditorAdaptiveLayoutGroup));
            contentObject.transform.SetParent(panel, false);

            var content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            // Below the control strip: the disc's own height on a full-screen
            // face, the half panel's strip with room around the disc.
            content.offsetMin = Vector2.zero;
            content.offsetMax = new(0f, -(fullScreen ? ControlSizeDp : HalfControlStripDp));

            contentLayout =
                    contentObject
                            .GetComponent<EditorAdaptiveLayoutGroup>();
            ConfigureContentLayout(contentLayout);
            if (fullScreen) {
                contentLayout.childAlignment = TextAnchor.LowerCenter;
            }

            mediaLayoutElement =
                    CreateMedia(
                        content
                      , MediaText(config)
                      , MediaMinSizeDp
                      , out mediaLabel);
            if (!fullScreen) {
                // The strip and the picture on the creative's blurred copy,
                // as the end card's banner: the panel's rounded corners cut
                // the copy, never the creative.
                creativeBackdrop = CreateCreativeBackdrop(
                    panel
                  , "Creative Backdrop");
                creativeBackdrop.SetSiblingIndex(content.GetSiblingIndex());
                creativeBackdropMedia =
                        mediaLayoutElement.GetComponent<RectTransform>();
                creativeBackdrop.GetComponent<EditorMediaGraphic>().Creative =
                        creativeBackdropMedia;
                creativeBackdropWhole = false;
            }

            var detailsObject = new GameObject(
                DetailsObjectName
              , typeof(RectTransform)
              , typeof(VerticalLayoutGroup)
              , typeof(LayoutElement));
            detailsObject.transform.SetParent(content, false);
            detailsLayoutElement =
                    detailsObject.GetComponent<LayoutElement>();
            detailsLayoutElement.flexibleWidth = 1f;
            detailsLayout =
                    detailsObject.GetComponent<VerticalLayoutGroup>();
            detailsLayout.spacing = ContentSpacingDp;
            detailsLayout.padding = new(
                StackedTextInsetDp, StackedTextInsetDp, 0, HalfBottomPaddingDp);
            detailsLayout.childAlignment = TextAnchor.MiddleLeft;
            detailsLayout.childControlWidth = true;
            detailsLayout.childControlHeight = true;
            detailsLayout.childForceExpandWidth = true;
            detailsLayout.childForceExpandHeight = false;

            var identityTextParent =
                    CreateIdentityRow(detailsObject.transform);
            // On the theme's surface, as the panel is.
            var primaryColor = Theme.Ink;
            var secondaryColor = Theme.Gray;
            var headlineFontSize = fullScreen
                    ? FullScreenHeadlineFontSize
                    : CompactHeadlineFontSize;
            headlineText = CreateText(
                identityTextParent
              , headlineSource
              , headlineFontSize
              , TextAnchor.MiddleLeft
              , primaryColor);
            headlineLayoutElement =
                    headlineText.GetComponent<LayoutElement>();

            CreateText(
                identityTextParent
              , advertiserSource
              , AdvertiserFontSize
              , TextAnchor.MiddleLeft
              , secondaryColor);
            CreateText(
                identityTextParent
              , StarRatingText
              , AdvertiserFontSize
              , TextAnchor.MiddleLeft
              , secondaryColor);
            halfBodyText = CreateText(
                detailsObject.transform
              , bodySource
              , BodyFontSize
              , TextAnchor.MiddleLeft
              , secondaryColor);

            callToActionLayoutElement = CreateCallToAction(
                detailsObject.transform
              , config.AdUnitId
              , CallToActionHeightDp
              , CallToActionFontSize
              , out callToActionText);
            return content;
        }

        private static void ConfigureContentLayout(
            EditorAdaptiveLayoutGroup layout) {
            layout.IsVertical = true;
            layout.spacing = ContentSpacingDp;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private Transform CreateIdentityRow(Transform parent) {
            var identityRowObject = new GameObject(
                IdentityRowObjectName
              , typeof(RectTransform)
              , typeof(HorizontalLayoutGroup)
              , typeof(LayoutElement));
            identityRowObject.transform.SetParent(parent, false);
            identityRowRect =
                    identityRowObject.GetComponent<RectTransform>();

            var identityRowLayout =
                    identityRowObject.GetComponent<HorizontalLayoutGroup>();
            identityRowLayout.spacing = IconGapDp;
            identityRowLayout.childAlignment = TextAnchor.MiddleLeft;
            identityRowLayout.childControlWidth = true;
            identityRowLayout.childControlHeight = true;
            identityRowLayout.childForceExpandWidth = false;
            identityRowLayout.childForceExpandHeight = false;

            var identityRowLayoutElement =
                    identityRowObject.GetComponent<LayoutElement>();
            identityRowLayoutElement.minHeight = IconSizeDp;
            identityRowLayoutElement.flexibleWidth = 1f;

            iconLayoutElement = CreateIcon(
                identityRowObject.transform
              , IconSizeDp);

            var identityTextObject = new GameObject(
                IdentityTextObjectName
              , typeof(RectTransform)
              , typeof(VerticalLayoutGroup)
              , typeof(LayoutElement));
            identityTextObject.transform.SetParent(
                identityRowObject.transform
              , false);
            identityTextRect =
                    identityTextObject.GetComponent<RectTransform>();

            var identityTextLayout =
                    identityTextObject.GetComponent<VerticalLayoutGroup>();
            identityTextLayout.childAlignment = TextAnchor.MiddleLeft;
            identityTextLayout.childControlWidth = true;
            identityTextLayout.childControlHeight = true;
            identityTextLayout.childForceExpandWidth = true;
            identityTextLayout.childForceExpandHeight = false;

            var identityTextLayoutElement =
                    identityTextObject.GetComponent<LayoutElement>();
            identityTextLayoutElement.flexibleWidth = 1f;
            return identityTextObject.transform;
        }

        private LayoutElement CreateIcon(
            Transform parent
          , int sizeDp) {
            var iconObject = new GameObject(
                IconObjectName
              , typeof(RectTransform)
              , typeof(Image)
              , typeof(Button)
              , typeof(LayoutElement));
            iconObject.transform.SetParent(parent, false);

            var image = iconObject.GetComponent<Image>();
            image.color = Theme.Primary;
            // The texture carries the rounded edge's coverage.
            Round(image, sizeDp * IconCornerRatio);

            var layout = iconObject.GetComponent<LayoutElement>();
            layout.minWidth = sizeDp;
            layout.minHeight = sizeDp;
            layout.preferredWidth = sizeDp;
            layout.preferredHeight = sizeDp;

            var button = iconObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(
                () => TryOpenUrl(
                    TestAdClickUrl
                  , ClickLogText));

            var icon = AdvertiserIcon();
            if (icon) {
                image.color = Color.clear;
                var picture = new GameObject(
                    IconObjectName
                  , typeof(RectTransform)
                  , typeof(EditorIconGraphic));
                picture.transform.SetParent(iconObject.transform, false);
                var rawImage = picture.GetComponent<RawImage>();
                rawImage.texture = icon;
                rawImage.raycastTarget = false;
                Stretch(rawImage.rectTransform);
                EdgeIcon(iconObject.transform, sizeDp * IconCornerRatio);
                return layout;
            }

            var label = CreateOverlayText(
                iconObject.transform
              , IconText
              , IconFontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            Stretch(label.rectTransform);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            ScaleToBox(
                label
              , label.rectTransform
              , IconTextBoxRatio
              , IconTextMinSize
              , IconTextMaxSize
              , followsShortSide: true);
            EdgeIcon(iconObject.transform, sizeDp * IconCornerRatio);
            return layout;
        }

        // The hairline round an icon's tile, as the device draws it: the
        // rounding reads where the icon's own ground is the surface's color.
        // Over the icon, inside its rounding; sized again with the icon.
        private static void EdgeIcon(Transform icon, float radius) {
            if (icon.GetComponentInChildren<EditorIconGraphic>() != null) return;
            var edge = icon.Find(IconEdgeObjectName)?.GetComponent<Image>();
            if (edge == null) {
                edge = new GameObject(
                    IconEdgeObjectName
                  , typeof(RectTransform)
                  , typeof(Image)).GetComponent<Image>();
                edge.transform.SetParent(icon, false);
                edge.color = iconEdgeColor;
                edge.raycastTarget = false;
                Stretch(edge.rectTransform);
            }

            edge.transform.SetAsLastSibling();
            edge.sprite = RoundedRectSprite(radius, ring: IconEdgeDp);
            edge.type = Image.Type.Sliced;
            var canvas = edge.canvas;
            edge.pixelsPerUnitMultiplier =
                    canvas != null ? canvas.referencePixelsPerUnit : 100f;
        }


        // Black at the given alpha as the device blends it, in gamma: a
        // project in linear space blends a translucent black lighter, so the
        // alpha rises to match.
        private static Color Shade(float alpha) =>
                new(0f, 0f, 0f, QualitySettings.activeColorSpace is ColorSpace.Linear
                        ? 1f - Mathf.Pow(1f - alpha, 2.2f)
                        : alpha);

        // Where the creative has nothing else to show.
        private static Color PanelColor(EditorAdConfig config) => config.Mode switch {
            // The game dimmed around an app open ad's card, as AdMob's own.
            EditorAdMode.FullScreen when config.Layout is FullScreenLayout.AppOpen => Shade(.72f)
            // Everything else, the interstitial and the end card spread over the screen included: the theme's surface.
          , _ => Theme.Surface
        };

        // The format's name on the creative, over what it may carry.
        private static string MediaText(EditorAdConfig config) {
            var format = config.FormatName;
            return config.AllowsVideo
                    ? format + "\nTest ad · image or video"
                    : format + "\nTest ad · image";
        }

        private static Texture2D AdvertiserIcon() {
            var package =
                    UnityEditor.PackageManager.PackageInfo.FindForAssembly(
                        typeof(EditorAd).Assembly);
            return package != null
                    ? UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                        package.assetPath + AdvertiserIconPath)
                    : null;
        }

        private static float CreativeIconLimit() {
            var icon = AdvertiserIcon();
            return icon != null ? 2f * Mathf.Min(icon.width, icon.height) / ResolveUIScale() : EndCardIconDp;
        }

        private LayoutElement CreateMedia(
            Transform parent
          , string text
          , float minimumHeight
          , out Text label) {
            var mediaObject = new GameObject(
                MediaObjectName
              , typeof(RectTransform)
              , typeof(CanvasRenderer)
              , typeof(EditorMediaGraphic)
              , typeof(Button)
              , typeof(LayoutElement));
            mediaObject.transform.SetParent(parent, false);

            var graphic =
                    mediaObject.GetComponent<EditorMediaGraphic>();
            graphic.raycastTarget = true;

            var button = mediaObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(
                () => TryOpenUrl(
                    TestAdClickUrl
                  , ClickLogText));

            var layout = mediaObject.GetComponent<LayoutElement>();
            layout.minHeight = minimumHeight;
            layout.flexibleHeight = 1f;

            label = CreateOverlayText(
                mediaObject.transform
              , text
              , MediaLabelFontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            Stretch(label.rectTransform);
            ScaleToBox(
                label
              , label.rectTransform
              , MediaLabelBoxRatio
              , MediaLabelMinSize
              , MediaLabelMaxSize
              , followsShortSide: true);
            return layout;
        }

        private LayoutElement CreateCallToAction(
            Transform parent
          , string adUnitId
          , int heightDp
          , int fontSize
          , out Text label) {
            var buttonObject = new GameObject(
                callToActionSource
              , typeof(RectTransform)
              , typeof(Image)
              , typeof(Button)
              , typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);

            var image = buttonObject.GetComponent<Image>();
            image.color = Theme.Primary;
            Round(image, heightDp / 2f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(
                () => TryOpenUrl(
                    TestAdClickUrl
                  , $"{ClickLogText}. Ad unit ID: {adUnitId}"));

            var layout = buttonObject.GetComponent<LayoutElement>();
            layout.minHeight = heightDp;
            layout.preferredHeight = heightDp;

            label = CreateOverlayText(
                buttonObject.transform
              , callToActionSource
              , fontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            label.fontStyle = FontStyle.Bold;
            Stretch(label.rectTransform);

            return layout;
        }

        // ------------------------------------------------------------------
        // Rect ad content - the two representative device templates. A
        // compact cell renders the protection block over media. A
        // larger cell renders the media-top column.
        // ------------------------------------------------------------------

        private RectTransform CreateRectAdContent(
            RectTransform panel
          , EditorAdConfig config) {
            rectAdCornerInset = ResolveRectAdCornerInset(config, ResolveUIScale());
            return CreateContent(panel, config);
        }

        private static RectAdTier ResolveRectAdTier(float shortSide) {
            if (shortSide >= RectAdRoomyShortSideDp) {
                return RectAdTier.Roomy;
            }
            if (shortSide >= RectAdRegularShortSideDp) {
                return RectAdTier.Regular;
            }
            return RectAdTier.Compact;
        }

        private static int ResolveRectAdGap(RectAdTier tier) {
            return tier switch {
                RectAdTier.Roomy => RectAdRoomyGapDp
              , RectAdTier.Regular => RectAdRegularGapDp
              , _ => RectAdCompactGapDp
            };
        }

        private static int ResolveRectAdIconSize(RectAdTier tier) {
            return tier switch {
                RectAdTier.Roomy => RectAdRoomyIconDp
              , RectAdTier.Regular => RectAdRegularIconDp
              , _ => RectAdCompactIconDp
            };
        }

        // The policy floor the device applies to a registered MediaView,
        // a still picture's as well as a video's.
        private const int RectAdMediaFloorDp = 120;

        // ------------------------------------------------------------------
        // Badges and controls
        // ------------------------------------------------------------------

        private RectTransform CreateBadges(RectTransform panel) {
            var attributionObject = new GameObject(
                AdAttributionText
              , typeof(RectTransform)
              , typeof(Image));
            attributionObject.transform.SetParent(panel, false);
            attributionRect =
                    attributionObject.GetComponent<RectTransform>();
            SetTopLeftRect(
                attributionRect
              , Vector2.zero
              , new(
                    AttributionWidthDp
                  , AttributionHeightDp));
            var attributionImage = attributionObject.GetComponent<Image>();
            attributionImage.color = attributionColor;
            ShapeBadge();
            attributionText = CreateOverlayText(
                attributionObject.transform
              , AdAttributionText
              , AttributionFontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            Stretch(attributionText.rectTransform);
            attributionText.fontStyle = FontStyle.Bold;
            attributionText.horizontalOverflow = HorizontalWrapMode.Overflow;
            ScaleToBox(
                attributionText
              , attributionText.rectTransform
              , AttributionTextBoxRatio
              , AttributionTextMinSize
              , AttributionTextMaxSize);

            var adChoicesObject = new GameObject(
                AdChoicesText
              , typeof(RectTransform)
              , typeof(CanvasRenderer)
              , typeof(EditorAdChoicesGraphic)
              , typeof(Button));
            adChoicesObject.transform.SetParent(panel, false);
            var adChoicesRect =
                    adChoicesObject.GetComponent<RectTransform>();
            PlaceAdChoices(adChoicesRect, safeTopInset: 0f);
            var graphic =
                    adChoicesObject
                            .GetComponent<EditorAdChoicesGraphic>();
            graphic.raycastTarget = true;
            var button = adChoicesObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(
                () => TryOpenUrl(
                    AdChoicesUrl
                  , AdChoicesClickLogText));
            return adChoicesRect;
        }

        private void CreateControls(
            RectTransform panel
          , EditorAdConfig config) {
            if (config.Mode is EditorAdMode.RectAd) return;

            // Random is resolved once per presentation, the way the device
            // does it; the relative timer modes then read that answer.
            var closeOnLeft = config.Close.CloseSide switch {
                CloseSide.Left  => true
              , CloseSide.Right => false
              , _                  => UnityEngine.Random.value < 0.5f
            };
            closeControlOnLeft = closeOnLeft;
            closeButton = CreateControlButton(
                panel
              , CloseObjectName
              , CloseText
              , CloseFontSize
              , closeOnLeft);
            DrawCloseGlyph(closeButton);
            // Closes at once, where a device waits for the redirect to take
            // the screen before closing. There is nothing to wait for here:
            // opening a URL hands it to the desktop browser and the Editor
            // never loses focus, so the wait would only ever end on its
            // timeout.
            // A redirect close never slides: on a device the redirect is
            // already taking the screen.
            closeButton.onClick.AddListener(() => {
                if (config.Close.RedirectOnClose) {
                    TryOpenUrl(TestAdClickUrl, ClickLogText);
                    Finish(true);
                    return;
                }
                Dismiss(slideOutOnClose);
            });

            countdownControlOnLeft = config.Close.TimerSide switch {
                TimerSide.Left            => true
              , TimerSide.Right           => false
              , TimerSide.SameAsClose     => closeOnLeft
              , TimerSide.OppositeOfClose => !closeOnLeft
              , _                         => UnityEngine.Random.value < 0.5f
            };
            countdownControl = CreateControlText(
                panel
              , CountdownObjectName
              , config.Close.Cooldown.ToString()
              , CountdownFontSize
              , countdownControlOnLeft
              , out countdownText);
            countdownText.fontStyle = FontStyle.Bold;
            countdownRemaining = config.Close.Cooldown;

            var countdownFinished = config.Close.Cooldown <= 0;
            closeButton.gameObject.SetActive(countdownFinished);
            countdownControl.SetActive(!countdownFinished);
        }

        // The close mark's geometry, the device's own two numbers: it spans
        // this share of the box's shorter side, in strokes this thick.
        private const float CloseGlyphSpanRatio = .34f;
        private const float CloseGlyphStrokeDp  = 3f;

        // Drawn, not typed - the device draws two strokes because U+2715 has
        // no single font behind it across OEMs, so a typed mark never looks
        // the same twice. The preview mirrors the geometry with two bars.
        // Rasterized once, the way the device draws it: every pixel takes
        // its alpha from its distance to the two strokes - a capsule field,
        // so the round caps and the anti-aliasing fall out of the geometry
        // instead of being glued on from sprites. One Image, one sprite,
        // the same silhouette Android's Canvas and iOS's CAShapeLayer paint.
        private static Sprite closeGlyphSprite;

        private static Sprite CloseGlyphSprite() {
            if (closeGlyphSprite != null) return closeGlyphSprite;

            // Four texels per unit keeps the edge crisp at any preview scale.
            const int TexelsPerUnit = 4;
            var size   = Mathf.RoundToInt(ControlSizeDp * TexelsPerUnit);
            var center = new Vector2(size * .5f, size * .5f);
            var half   = size * CloseGlyphSpanRatio * .5f;
            var radius = CloseGlyphStrokeDp * TexelsPerUnit * .5f;
            var a1 = center + new Vector2(-half, -half);
            var b1 = center + new Vector2( half,  half);
            var a2 = center + new Vector2(-half,  half);
            var b2 = center + new Vector2( half, -half);

            var pixels = new Color32[size * size];
            for (var y = 0; y < size; ++y) {
                for (var x = 0; x < size; ++x) {
                    var p = new Vector2(x + .5f, y + .5f);
                    var d = Mathf.Min(
                        DistanceToSegment(p, a1, b1)
                      , DistanceToSegment(p, a2, b2));
                    // One texel of falloff past the stroke's edge.
                    var alpha = Mathf.Clamp01(radius + .5f - d);
                    pixels[y * size + x] = new Color32(
                        255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                wrapMode   = TextureWrapMode.Clamp
              , filterMode = FilterMode.Bilinear
              , hideFlags  = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();

            closeGlyphSprite = Sprite.Create(
                texture
              , new Rect(0f, 0f, size, size)
              , new Vector2(.5f, .5f)
              , TexelsPerUnit);
            closeGlyphSprite.hideFlags = HideFlags.HideAndDontSave;
            return closeGlyphSprite;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b) {
            var ab = b - a;
            var t  = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // The close mark drawn, not typed - U+2715 has no single font behind
        // it across OEMs, so the device strokes it and the preview rasterizes
        // the same strokes.
        private static void DrawCloseGlyph(Button closeButton) {
            var label = closeButton.GetComponentInChildren<Text>();
            if (label != null) label.text = string.Empty;

            var glyph = new GameObject(
                "CloseGlyph"
              , typeof(RectTransform)
              , typeof(Image));
            glyph.transform.SetParent(closeButton.transform, false);
            Stretch(glyph.GetComponent<RectTransform>());

            var image = glyph.GetComponent<Image>();
            image.sprite         = CloseGlyphSprite();
            image.color          = Color.white;
            image.preserveAspect = true;
            image.raycastTarget  = false;
        }

        private static Button CreateControlButton(
            RectTransform panel
          , string objectName
          , string text
          , int fontSize
          , bool onLeft) {
            var buttonObject = new GameObject(
                objectName
              , typeof(RectTransform)
              , typeof(Image)
              , typeof(Button));
            buttonObject.transform.SetParent(panel, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            SetControlRect(rect, onLeft);

            // Its colors follow the backdrop: StyleControls.
            var image = buttonObject.GetComponent<Image>();
            Round(image, ControlSizeDp / 2f);
            // A press just around the disc is the control's, a 48dp target.
            image.raycastPadding = -ControlTouchSlopDp * Vector4.one;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            var label = CreateOverlayText(
                buttonObject.transform
              , text
              , fontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            Stretch(label.rectTransform);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return button;
        }

        private static GameObject CreateControlText(
            RectTransform panel
          , string objectName
          , string text
          , int fontSize
          , bool onLeft
          , out Text label) {
            var controlObject = new GameObject(
                objectName
              , typeof(RectTransform)
              , typeof(Image));
            controlObject.transform.SetParent(panel, false);
            var controlRect =
                    controlObject.GetComponent<RectTransform>();
            SetControlRect(controlRect, onLeft);
            var image = controlObject.GetComponent<Image>();
            Round(image, ControlSizeDp / 2f);

            label = CreateOverlayText(
                controlObject.transform
              , text
              , fontSize
              , TextAnchor.MiddleCenter
              , Color.white);
            Stretch(label.rectTransform);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return controlObject;
        }

        // The half panel's strip holds the controls alone, both sides in by
        // the panel's inset, the disc in the strip's middle.
        private static void SetControlRect(
            RectTransform rect
          , bool onLeft
          , float topInset = 0f) {
            var y = -(topInset + (HalfControlStripDp - ControlSizeDp) / 2f);
            if (onLeft) {
                SetTopLeftRect(
                    rect
                  , new(HalfMarkInsetDp, y)
                  , new(ControlSizeDp, ControlSizeDp));
            } else {
                SetTopRightRect(
                    rect
                  , new(-HalfMarkInsetDp, y)
                  , new(ControlSizeDp, ControlSizeDp));
            }
        }

        private static Text CreateText(
            Transform parent
          , string text
          , int fontSize
          , TextAnchor alignment
          , Color color
          , float heightMultiplier = TextHeightMultiplier) {
            var label = CreateOverlayText(
                parent
              , text
              , fontSize
              , alignment
              , color);
            var layout = label.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = fontSize * heightMultiplier;
            layout.preferredHeight = layout.minHeight;
            return label;
        }

        // Every label that lives inside a box of its own gets its size from
        // that box rather than from a constant.
        private static void ScaleToBox(
            Text label
          , RectTransform box
          , float ratio
          , int minimumSize
          , int maximumSize
          , bool followsShortSide = false) {
            label.gameObject
                    .AddComponent<EditorScaledText>()
                    .Configure(
                        box
                      , ratio
                      , minimumSize
                      , maximumSize
                      , followsShortSide);
        }

        private static Text CreateOverlayText(
            Transform parent
          , string text
          , int fontSize
          , TextAnchor alignment
          , Color color) {
            var textObject = new GameObject(
                text
              , typeof(RectTransform)
              , typeof(Text));
            textObject.transform.SetParent(parent, false);

            var label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>(
                BuiltInFontName);
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        // The device's blurred copy of the creative behind a picture
        // that meets a rounded edge (CreativeBackdrop on Android,
        // RANCreativeBackdrop on iOS), from the parent's top left corner.
        private static RectTransform CreateCreativeBackdrop(
            Transform parent
          , string name) {
            var copyObject = new GameObject(
                name
              , typeof(RectTransform)
              , typeof(CanvasRenderer)
              , typeof(EditorMediaGraphic));
            copyObject.transform.SetParent(parent, false);
            var copy = copyObject.GetComponent<EditorMediaGraphic>();
            copy.BlurredCopy = true;
            copy.raycastTarget = false;
            var rect = copyObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new(0f, 1f);
            return rect;
        }

        // The half panel's and the rect cell's copy: the whole cell, or from
        // the panel's top edge to the picture's foot across its width.
        private void PlaceCreativeBackdrop() {
            if (creativeBackdrop == null || creativeBackdropMedia == null) return;

            var onMedia = creativeBackdropMedia.gameObject.activeInHierarchy;
            creativeBackdrop.gameObject.SetActive(onMedia);
            if (!onMedia) return;

            var panelRect = panel.rect;
            creativeBackdrop.anchoredPosition = Vector2.zero;
            if (creativeBackdropWhole) {
                creativeBackdrop.sizeDelta = panelRect.size;
                return;
            }
            var corners = new Vector3[4];
            creativeBackdropMedia.GetWorldCorners(corners);
            var foot = panel.InverseTransformPoint(corners[0]).y;
            if (!previewPicture && detailsLayout != null) {
                detailsLayout.GetComponent<RectTransform>().GetWorldCorners(corners);
                foot = panel.InverseTransformPoint(corners[1]).y;
            }
            creativeBackdrop.sizeDelta = new(
                panelRect.width
              , Mathf.Max(0f, panelRect.yMax - foot));
        }

        private static void Stretch(RectTransform rect) {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetTopLeftRect(
            RectTransform rect
          , Vector2 position
          , Vector2 size) {
            rect.anchorMin = new(0f, 1f);
            rect.anchorMax = new(0f, 1f);
            rect.pivot = new(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // The mark hugs the corner, the way the SDK draws it. Both the build
        // and the safe-inset pass come through here, so neither can undo the
        // other.
        private void PlaceAdChoices(
            RectTransform adChoices
          , float safeTopInset) {
            if (adChoices == null) return;

            // On a card, in from its corner; the half panel's, off its own.
            var inset = cardLayout ? CardAdChoicesInsetDp : HalfMarkInsetDp;
            SetTopRightRect(
                adChoices
              , new(-inset, -inset - safeTopInset)
              , new(AdChoicesSizeDp, AdChoicesSizeDp));
        }

        private static void SetTopRightRect(
            RectTransform rect
          , Vector2 position
          , Vector2 size) {
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // ------------------------------------------------------------------
        // Half-screen height and slide
        // ------------------------------------------------------------------

        // The device's resolver, in Screen pixels: the ratio of the screen's
        // height, never under the 48dp floor and never over the screen.
        internal static float ResolveHalfScreenPanelHeight(float heightRatio) {
            var ratio = float.IsFinite(heightRatio)
                    ? Mathf.Clamp01(heightRatio)
                    : DefaultHeightRatio;
            float screenHeight = Screen.height;
            return Mathf.Min(
                screenHeight
              , Mathf.Max(
                    screenHeight * ratio
                  , MinPanelHeightDp * ResolveUIScale()));
        }

        private void BeginSlide(Slide direction) {
            slide = direction;
            slideElapsed = 0f;
            // Touches on the panel are swallowed while it moves: its graphics
            // still catch the raycast, and nothing answers it.
            canvasGroup.interactable = false;
            ApplySlideOffset();
        }

        // A panel caught on its way in turns round where it stands.
        private void StartSlideOut() {
            if (dismissed || slide is Slide.Out) return;

            var turnedAt = slide is Slide.In
                    ? 1f - SlideProgress()
                    : 0f;
            BeginSlide(Slide.Out);
            slideElapsed = turnedAt * SlideDurationSeconds;
            ApplySlideOffset();
        }

        private float SlideProgress() {
            return Mathf.Clamp01(slideElapsed / SlideDurationSeconds);
        }

        private void AdvanceSlide() {
            slideElapsed += Time.unscaledDeltaTime;
            if (SlideProgress() < 1f) return;

            var finished = slide;
            slide = Slide.None;
            if (finished is Slide.Out) {
                Finish(true);
                return;
            }

            ApplySlideOffset();
            canvasGroup.interactable = true;
            var displayed = onDisplayed;
            onDisplayed = null;
            displayed?.Invoke();
        }

        // Squared both ways - easing out on the way in, in on the way out -
        // which is what lets a panel caught mid-slide turn round from the
        // point it had reached: the share still off screen after p of the way
        // in is (1 - p)^2, and after 1 - p of the way out it is the same.
        private void ApplySlideOffset() {
            if (panel == null
                    || config == null
                    || config.Mode is not EditorAdMode.Collapsible) {
                return;
            }

            var progress = SlideProgress();
            var hidden = slide switch {
                Slide.In  => (1f - progress) * (1f - progress)
              , Slide.Out => progress * progress
              , _         => 0f
            };
            panel.anchoredPosition = new(0f, -panel.rect.height * hidden);
        }

        // ------------------------------------------------------------------
        // Responsive refresh
        // ------------------------------------------------------------------

        private void LateUpdate() {
            RefreshResponsiveLayout(false);
            // After the refresh, which puts the panel back at rest whenever
            // the screen changes under a slide.
            ApplySlideOffset();
        }

        private void RefreshResponsiveLayout(bool force) {
            if (dismissed
                    || config == null
                    || panel == null
                    || content == null) {
                return;
            }

            var uiScale = ResolveUIScale();
            if (!force
                    && Screen.width == lastScreenWidth
                    && Screen.height == lastScreenHeight
                    && Screen.safeArea == lastSafeArea
                    && Mathf.Abs(uiScale - lastUIScale)
                            <= ScreenChangeTolerance) {
                return;
            }

            RestoreListingSources(this);
            canvasScaler.scaleFactor = uiScale;
            ApplyPanelRect(panel, config, uiScale);
            Canvas.ForceUpdateCanvases();
            if (cardLayout) {
                RefreshCard(uiScale);
                FitFinalListingText(this);
                lastScreenWidth = Screen.width;
                lastScreenHeight = Screen.height;
                lastSafeArea = Screen.safeArea;
                lastUIScale = uiScale;
                return;
            }
            RefreshPanelLayout(this);
            FitFinalListingText(this);
            ApplyRoundedEdge(this);
            StyleControls();

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;
            lastUIScale = uiScale;

            static void ApplyRoundedEdge(EditorAd context) {
                if (context.config.Mode is not EditorAdMode.RectAd || context.config.RoundCornerPx <= 0) return;
                var mask = context.panel.GetComponent<Mask>();
                if (mask != null) mask.enabled = false;
                context.panelGraphic.enabled = false;
                context.GetComponent<Canvas>().additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                var surface = context.panel.Find(BackdropObjectName).GetComponent<Graphic>();
                var blur = context.creativeBackdrop != null && context.creativeBackdrop.gameObject.activeInHierarchy
                        ? context.creativeBackdrop.GetComponent<Graphic>() : null;
                var occluder = Vector4.zero;
                if (blur != null) {
                    var corners = new Vector3[4];
                    blur.rectTransform.GetWorldCorners(corners);
                    Vector2 min = context.panel.InverseTransformPoint(corners[0]);
                    Vector2 max = context.panel.InverseTransformPoint(corners[2]);
                    min -= context.panel.rect.center;
                    max -= context.panel.rect.center;
                    occluder = new Vector4(min.x, min.y, max.x, max.y);
                }
                // Marks stay inside the curve without coverage clipping their glyphs.
                var radius = context.config.RoundCornerPx / ResolveUIScale();
                var clearance = Mathf.Ceil(radius * .293f);
                foreach (var mark in new[] { context.attributionRect, context.adChoicesRect }) {
                    var corners = new Vector3[4];
                    mark.GetWorldCorners(corners);
                    var left = mark == context.attributionRect;
                    var top = context.panel.InverseTransformPoint(left ? corners[1] : corners[2]);
                    var x = left ? top.x - context.panel.rect.xMin : context.panel.rect.xMax - top.x;
                    var y = context.panel.rect.yMax - top.y;
                    if (x >= radius || y >= radius) continue;
                    var delta = new Vector3((left ? 1f : -1f) * Mathf.Max(0f, clearance - x),
                            -Mathf.Max(0f, clearance - y), 0f);
                    mark.anchoredPosition += (Vector2)mark.parent.InverseTransformVector(context.panel.TransformVector(delta));
                }
                foreach (var graphic in context.panel.GetComponentsInChildren<Graphic>(true)) {
                    if (graphic == context.panelGraphic || graphic is Text
                            || graphic.transform.IsChildOf(context.attributionRect)
                            || graphic.transform.IsChildOf(context.adChoicesRect)) continue;
                    var coverage = graphic.GetComponent<EditorRoundedCoverage>();
                    if (coverage == null) coverage = graphic.gameObject.AddComponent<EditorRoundedCoverage>();
                    // The blur replaces the surface beneath it, including the outer AA band.
                    var isBase = graphic == surface || graphic == blur;
                    var translucent = graphic == context.halfScrim || graphic.color.a < .999f;
                    coverage.Configure(context.panel, context.config.RoundCornerPx / ResolveUIScale(),
                            isBase || translucent ? 0f : 1.5f / ResolveUIScale(),
                            graphic == surface && blur != null ? occluder : Vector4.zero);
                }
            }

            static void RestoreListingSources(EditorAd context) {
                if (context.headlineText != null) context.headlineText.text = context.headlineSource;
                if (context.halfBodyText != null) context.halfBodyText.text = context.bodySource;
                if (context.cardBodyText != null) context.cardBodyText.text = context.bodySource;
                if (context.cardAdvertiser != null) context.cardAdvertiser.text = context.advertiserSource;
                if (context.missingHeadline != null) context.missingHeadline.text = context.headlineSource;
                if (context.missingBody != null) context.missingBody.text = context.bodySource;
                if (context.missingMetadata != null) context.missingMetadata.text = context.advertiserSource + " · " + StarRatingText;
                if (context.callToActionText != null) context.callToActionText.text = context.callToActionSource;
            }

            static void FitFinalListingText(EditorAd context) {
                if (context.headlineText != null && (context.rowHeadlineClip == null || !context.rowHeadlineClip.gameObject.activeInHierarchy || !context.rowHeadlineClip.GetComponent<EditorRowMarquee>().enabled)) Fit(context.headlineText, context.headlineSource);
                Fit(context.halfMetadata, context.panelMetadataSource ?? context.advertiserSource);
                Fit(context.halfBodyText, context.bodySource);
                Fit(context.cardAdvertiser, context.advertiserSource);
                Fit(context.cardBodyText, context.bodySource);
                Fit(context.missingHeadline, context.headlineSource);
                Fit(context.missingMetadata, context.advertiserSource + " · " + StarRatingText);
                Fit(context.missingBody, context.bodySource);
                Fit(context.callToActionText, context.callToActionSource);

                static void Fit(Text label, string source) {
                    if (label == null || !label.gameObject.activeInHierarchy) return;
                    Ellipsize(label, source, label.rectTransform.rect.width, label.rectTransform.rect.height);
                }
            }

            static void RefreshPanelLayout(EditorAd context) {
                context.PrepareHalfAssets();
                var safe = context.SafePanel();
                SetTopLeftRect(context.content, new(safe.x, -safe.y), safe.size);
                var width = safe.width;
                var height = safe.height;
                var details = context.detailsLayout.GetComponent<RectTransform>();
                if (context.mediaSlot == null) {
                    context.mediaSlot = new GameObject("Media Slot", typeof(RectTransform)).GetComponent<RectTransform>();
                    context.mediaSlot.SetParent(context.content, false);
                }
                context.mediaSlot.gameObject.SetActive(false);
                if (context.railSurface != null) context.railSurface.gameObject.SetActive(false);
                if (context.videoControls != null) context.videoControls.gameObject.SetActive(false);
                context.attributionRect.SetParent(context.content, false);
                context.adChoicesRect.SetParent(context.content, false);
                var cell = context.config.Mode is EditorAdMode.RectAd;
                var row = !cell && height < 120f && !(ApplePreview && context.previewPicture && width > 500f && height >= 90f);
                if (row) {
                    PlaceCompactRow(context, width, height);
                    context.AnchorPanelControls();
                    return;
                }
                var corner = cell ? Mathf.Ceil(context.config.RoundCornerPx / ResolveUIScale() * .293f) : 0f;
                if (!context.previewPicture && !context.previewIcon) {
                    context.iconLayoutElement.gameObject.SetActive(false);
                    if (height < 96f) TextOnlyRow(context, details, width, height);
                    else if (cell && height < 160f) TextOnlyStandard(context, details, width, height);
                    else {
                        var block = Listing(context, details, width, height - AdChoicesSizeDp - corner, false, 0);
                        var pad = width < 160f ? 8f : 16f;
                        var top = AdChoicesSizeDp + corner;
                        SetTopLeftRect(details, new(0f, -(top + (height - top - block + pad) / 2f)), new(width, block));
                    }
                    context.SurfaceMarks(context.content, corner);
                    context.creativeBackdrop.gameObject.SetActive(false);
                    context.AnchorPanelControls();
                    return;
                }

                context.mediaSlot.gameObject.SetActive(true);
                var picture = context.HalfCreative();
                picture.SetParent(context.mediaSlot, false);
                var aspect = context.previewPicture ? CardMediaAspect : 1f;
                var side = width > 1.8f * height;
                var belowVideo = 0f;
                if (context.previewVideo) {
                    var besideVideo = Mathf.Min(height, Mathf.Max(0f, width - Mathf.Clamp(width * .38f, 160f, 320f)) / aspect);
                    belowVideo = Mathf.Min(width / aspect, Mathf.Max(1f, height - 99f));
                    side = besideVideo > belowVideo;
                }
                var scrim = false;
                float slotX = 0f, slotY = 0f, slotWidth, slotHeight;
                if (side) {
                    // Maximize the fitted video across both possible rails.
                    var railWidth = Mathf.Clamp(width * .38f, 160f, 320f);
                    var beside = Mathf.Min(height, (width - railWidth) / aspect);
                    side = !context.previewVideo || beside >= belowVideo;
                    slotWidth = Mathf.Min(width - railWidth, height * aspect);
                    slotHeight = height;
                    slotX = (width - railWidth - slotWidth) / 2f;
                    var textWidth = width - slotWidth - slotX;
                    var block = Listing(context, details, textWidth, height, false, 0, true);
                    SetTopLeftRect(details, new(slotX + slotWidth, -(height - block) / 2f), new(textWidth, block));
                    ThemeRail(context, details);
                } else { slotWidth = slotHeight = 0f; }
                if (!side && context.previewVideo) {
                    slotHeight = belowVideo;
                    slotWidth = slotHeight * aspect;
                    slotX = (width - slotWidth) / 2f;
                    var block = Listing(context, details, width, height - slotHeight, false, 0, true);
                    SetTopLeftRect(details, new(0f, -slotHeight), new(width, block));
                } else if (!side) {
                    var mediaBudget = context.previewPicture ? 120f : Mathf.Min(120f, height * .3f);
                    var block = Listing(context, details, width, Mathf.Max(1f, height - mediaBudget - 8f), false, 2);
                    var room = height - block - 8f;
                    scrim = context.previewPicture && (room < MediaMinSizeDp || cell &&
                            (context.callToActionLayoutElement.GetComponent<RectTransform>().rect.height < 48f || !context.halfBodyText.gameObject.activeSelf));
                    if (scrim) {
                        block = Listing(context, details, width, height - AdChoicesSizeDp, true, 0);
                        SetTopLeftRect(details, new(0f, -(height - block)), new(width, block));
                        slotWidth = width;
                        slotHeight = height;
                    } else {
                        slotHeight = Mathf.Max(1f, room);
                        slotWidth = Mathf.Min(width, slotHeight * aspect);
                        slotHeight = Mathf.Min(slotHeight, width / aspect);
                        slotX = (width - slotWidth) / 2f;
                        // Controls remain beside the marks; there is no empty strip.
                        block = Listing(context, details, width, height - slotHeight - 8f, false, cell ? 0 : 2);
                        var listingTop = slotY + slotHeight + 8f;
                        listingTop += Mathf.Max(0f, height - listingTop - block) / 2f;
                        SetTopLeftRect(details, new(0f, -listingTop), new(width, block));
                    }
                }
                if (!context.previewPicture && Mathf.Min(slotWidth, slotHeight) < MediaMinSizeDp) {
                    PlaceIdentityPanel(context, details, width, height, corner);
                    context.AnchorPanelControls();
                    return;
                }
                SetTopLeftRect(context.mediaSlot, new(slotX, -slotY), new(slotWidth, slotHeight));
                var sharpHeight = Mathf.Min(slotHeight, slotWidth / aspect);
                if (!context.previewPicture) sharpHeight = Mathf.Min(sharpHeight, CreativeIconLimit());
                var sharpWidth = sharpHeight * aspect;
                if (scrim) { sharpWidth = slotWidth; sharpHeight = slotHeight; }
                SetTopLeftRect(picture, new((slotWidth - sharpWidth) / 2f, -(slotHeight - sharpHeight) / 2f), new(sharpWidth, sharpHeight));
                if (context.previewPicture) {
                    Stretch(context.mediaLabel.rectTransform);
                    context.mediaLabel.text = MediaText(context.config);
                    context.mediaLabel.GetComponent<EditorScaledText>().Configure(context.mediaLabel.rectTransform, MediaLabelBoxRatio, MediaLabelMinSize, MediaLabelMaxSize, true);
                    if (scrim) context.QuietScrimLabel(height, details.rect.height);
                }
                context.SetHalfScrim(scrim);
                if (scrim && context.halfScrim != null) {
                    var veil = context.halfScrim.rectTransform;
                    Stretch(veil);
                    veil.offsetMin = new(-safe.x, -(context.panel.rect.height - safe.yMax));
                    veil.offsetMax = new(context.panel.rect.width - safe.xMax, safe.y);
                    context.halfScrim.BlockHeight = details.rect.height + context.panel.rect.height - safe.yMax;
                }
                context.creativeBackdrop.gameObject.SetActive(true);
                context.creativeBackdropWhole = side || scrim;
                context.creativeBackdropMedia = picture;
                var copy = context.creativeBackdrop.GetComponent<EditorMediaGraphic>();
                copy.Creative = picture;
                copy.IconCopy = !context.previewPicture;
                context.creativeBackdrop.anchoredPosition = Vector2.zero;
                context.creativeBackdrop.sizeDelta = side || scrim ? context.panel.rect.size : new(context.panel.rect.width, safe.y + slotY + slotHeight);
                // A stand-in's slot carries the marks; a picture carries its own.
                var marked = context.previewPicture ? picture : context.mediaSlot;
                context.PlaceBadgesOnPicture(context.content, marked);
                if (corner > 0f && slotX < corner && slotY < corner) context.SurfaceMarks(context.content, corner);
                context.attributionRect.SetAsLastSibling();
                context.adChoicesRect.SetAsLastSibling();
                if (context.previewVideo && context.previewPicture) PlaceVideoControls(context, picture);
                context.AnchorPanelControls();

                static void PlaceIdentityPanel(EditorAd context, RectTransform details, float width, float height, float corner) {
                    context.mediaSlot.gameObject.SetActive(false);
                    if (context.railSurface != null) context.railSurface.gameObject.SetActive(false);
                    context.SetHalfScrim(false);
                    context.creativeBackdrop.gameObject.SetActive(false);
                    context.creativeBackdropMedia = null;
                    if (height < 120f) {
                        PlaceCompactRow(context, width, height, true);
                        SetTopRightRect(context.adChoicesRect, new(-corner, -corner), new(AdChoicesSizeDp, AdChoicesSizeDp));
                        return;
                    }
                    var block = Listing(context, details, width, height, false, 0, rail: width < 160f, identityOnly: true);
                    var top = (height - block + (width < 160f ? 8f : 16f)) / 2f;
                    SetTopLeftRect(details, new(0f, -top), new(width, block));
                    var metadata = context.halfMetadata.rectTransform;
                    context.attributionRect.SetParent(details, false);
                    SetTopLeftRect(context.attributionRect, new(metadata.anchoredPosition.x - AttributionWidthDp - 4f, metadata.anchoredPosition.y), new(AttributionWidthDp, AttributionHeightDp));
                    context.ShapeBadge();
                    SetTopRightRect(context.adChoicesRect, new(-corner, -corner), new(AdChoicesSizeDp, AdChoicesSizeDp));
                }

                static void ThemeRail(EditorAd context, RectTransform details) {
                    if (context.railSurface == null) {
                        context.railSurface = new GameObject("Listing Surface", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                        context.railSurface.SetParent(details, false);
                        context.railSurface.GetComponent<Image>().raycastTarget = false;
                    }
                    context.railSurface.gameObject.SetActive(true);
                    Stretch(context.railSurface);
                    context.railSurface.SetAsFirstSibling();
                    var image = context.railSurface.GetComponent<Image>();
                    var color = Theme.Surface;
                    color.a = color.grayscale > .5f ? .85f : .8f;
                    image.color = color;
                    Round(image, 8f);
                }

                // Allocate whole identity lines before spending the remainder on body.
                static float Listing(EditorAd context, RectTransform details, float width, float budget, bool scrim, int maxBodyLines, bool rail = false, bool identityOnly = false) {
                    if (rail && budget < 80f) {
                        context.iconLayoutElement.gameObject.SetActive(false);
                        TextOnlyRow(context, details, width, budget, false);
                        return budget;
                    }
                    var pad = width < 160f || rail ? 8f : 16f;
                    var inner = Mathf.Max(1f, width - 2f * pad);
                    var icon = context.previewIcon && (context.previewPicture || identityOnly) && (identityOnly || !rail || budget >= 180f) ? (rail ? 40f : 36f) : 0f;
                    var textLeft = pad + (icon > 0f && !rail ? icon + 8f : 0f);
                    var markReserve = identityOnly && !rail ? AdChoicesSizeDp + 4f : 0f;
                    var textWidth = Mathf.Max(1f, inner - (textLeft - pad) - markReserve);
                    // Keep identity icons beside usable text, or stack them above it.
                    var minTextWidth = identityOnly ? Mathf.Min(120f, width * .4f) : 120f;
                    if (textWidth < minTextWidth && icon > 0f && !rail) {
                        if (identityOnly) rail = true;
                        else icon = 0f;
                        textLeft = pad;
                        textWidth = inner - (identityOnly ? 0f : markReserve);
                    }
                    var metadataWidth = identityOnly ? Mathf.Max(1f, textWidth - AttributionWidthDp - 4f) : textWidth;
                    context.iconLayoutElement.gameObject.SetActive(icon > 0f);
                    context.headlineText.text = context.headlineSource;
                    context.headlineText.color = scrim ? Color.white : Theme.Ink;
                    context.headlineText.fontSize = 15;
                    context.headlineText.fontStyle = FontStyle.Bold;
                    context.headlineText.alignment = TextAnchor.UpperLeft;
                    context.headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    context.halfMetadata.fontSize = 12;
                    context.halfMetadata.color = scrim ? Color.white : Theme.Gray;
                    context.halfMetadata.alignment = TextAnchor.UpperLeft;
                    context.halfMetadata.horizontalOverflow = HorizontalWrapMode.Wrap;
                    context.halfMetadata.gameObject.SetActive(true);
                    context.halfMetadata.text = context.advertiserSource + " · " + StarRatingText;
                    if (context.halfMetadata.preferredWidth > metadataWidth) context.halfMetadata.text = context.advertiserSource + " · 4.8";
                    if (context.halfMetadata.preferredWidth > metadataWidth) context.halfMetadata.text = context.advertiserSource;
                    context.panelMetadataSource = context.halfMetadata.text;
                    context.halfBodyText.text = context.bodySource;
                    context.halfBodyText.fontSize = width < 160f ? 11 : 13;
                    context.halfBodyText.color = scrim ? Color.white : Theme.Gray;
                    context.halfBodyText.alignment = TextAnchor.UpperLeft;
                    context.halfBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var titleLine = TextLineHeight(context.headlineText);
                    var metaLine = identityOnly ? Mathf.Max(AttributionHeightDp, TextLineHeight(context.halfMetadata)) : TextLineHeight(context.halfMetadata);
                    var bodyLine = TextLineHeight(context.halfBodyText);
                    var topIcon = rail && icon > 0f ? icon + 8f : 0f;
                    var available = Mathf.Max(titleLine + metaLine, budget - topIcon - pad - 48f - 12f);
                    var title = Mathf.Min(TextHeight(context.headlineText, textWidth) + 1f, TextLinesHeight(context.headlineText, Mathf.Max(1, WholeLinesThatFit(context.headlineText, available - metaLine))));
                    var meta = Mathf.Min(TextHeight(context.halfMetadata, metadataWidth) + 1f, TextLinesHeight(context.halfMetadata, Mathf.Max(1, WholeLinesThatFit(context.halfMetadata, available - title))));
                    if (identityOnly) meta = Mathf.Max(meta, AttributionHeightDp);
                    var identity = Mathf.Max(icon > 0f && !rail ? icon : 0f, title + meta) + topIcon;
                    var natural = TextHeight(context.halfBodyText, inner) + 1f;
                    if (maxBodyLines > 0) natural = Mathf.Min(natural, TextLinesHeight(context.halfBodyText, maxBodyLines));
                    var ctaHeight = budget >= identity + 8f + 48f + pad ? 48f : Mathf.Clamp(budget - identity - 8f - pad, 32f, 44f);
                    var actionGap = budget >= identity + 12f + ctaHeight + pad ? 12f : 8f;
                    var room = budget - identity - actionGap - ctaHeight - pad;
                    var body = Mathf.Min(natural, TextLinesHeight(context.halfBodyText, WholeLinesThatFit(context.halfBodyText, room - 8f)));
                    // Reclaim spare icon height before omitting a whole body line.
                    if (rail && icon > 32f && body < natural) {
                        var reclaimed = Mathf.Min(icon - 32f, Mathf.Max(0f, natural - body));
                        icon -= reclaimed;
                        topIcon -= reclaimed;
                        identity -= reclaimed;
                        room += reclaimed;
                        body = Mathf.Min(natural, TextLinesHeight(context.halfBodyText, WholeLinesThatFit(context.halfBodyText, room - 8f)));
                    }
                    context.halfBodyText.gameObject.SetActive(body >= bodyLine);
                    if (icon > 0f) SetTopLeftRect(context.iconLayoutElement.GetComponent<RectTransform>(), new(pad, 0f), new(icon, icon));
                    SetTopLeftRect(context.headlineText.rectTransform, new(textLeft, -topIcon), new(textWidth, title));
                    context.panelMetadataSource = context.halfMetadata.text;
                    SetTopLeftRect(context.halfMetadata.rectTransform, new(textLeft + (identityOnly ? AttributionWidthDp + 4f : 0f), -(topIcon + title)), new(metadataWidth, meta));
                    SetTopLeftRect(context.halfBodyText.rectTransform, new(pad, -(identity + 8f)), new(inner, body));
                    var ctaY = identity + (body >= bodyLine ? 8f + body : 0f) + actionGap;
                    var actionWidth = Mathf.Min(360f, inner);
                    ActionRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), context.callToActionText, (width - actionWidth) / 2f, ctaY, actionWidth, ctaHeight);
                    var block = ctaY + ctaHeight + pad;
                    SetTopLeftRect(details, Vector2.zero, new(width, block));
                    return block;
                }

                static void TextOnlyStandard(EditorAd context, RectTransform details, float width, float height) {
                    const float Pad = 16f;
                    // The first line stands between the marks, without a separate band.
                    var textLeft = Mathf.Max(Pad, AttributionWidthDp + 4f);
                    var textWidth = width - textLeft - Mathf.Max(Pad, AdChoicesSizeDp + 4f);
                    context.headlineText.text = context.headlineSource;
                    context.headlineText.fontSize = 15;
                    context.headlineText.fontStyle = FontStyle.Bold;
                    context.headlineText.color = Theme.Ink;
                    context.headlineText.alignment = TextAnchor.UpperLeft;
                    context.headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    context.halfMetadata.text = context.advertiserSource + " · " + StarRatingText;
                    context.halfMetadata.fontSize = 12;
                    context.halfMetadata.color = Theme.Gray;
                    context.halfMetadata.alignment = TextAnchor.UpperLeft;
                    context.halfMetadata.horizontalOverflow = HorizontalWrapMode.Wrap;
                    context.halfMetadata.gameObject.SetActive(true);
                    if (context.halfMetadata.preferredWidth > textWidth) context.halfMetadata.text = context.advertiserSource + " · 4.8";
                    if (context.halfMetadata.preferredWidth > textWidth) context.halfMetadata.text = context.advertiserSource;
                    context.panelMetadataSource = context.halfMetadata.text;
                    context.halfBodyText.text = context.bodySource;
                    context.halfBodyText.fontSize = 13;
                    context.halfBodyText.color = Theme.Gray;
                    context.halfBodyText.alignment = TextAnchor.UpperLeft;
                    context.halfBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var room = height - 48f - 12f;
                    var title = Mathf.Min(TextHeight(context.headlineText, textWidth) + 1f,
                            TextLinesHeight(context.headlineText, Mathf.Max(1, WholeLinesThatFit(context.headlineText, room - TextLineHeight(context.halfMetadata)))));
                    var meta = Mathf.Min(TextHeight(context.halfMetadata, textWidth) + 1f,
                            TextLinesHeight(context.halfMetadata, Mathf.Max(1, WholeLinesThatFit(context.halfMetadata, room - title))));
                    var inner = width - 2f * Pad;
                    var body = Mathf.Min(TextHeight(context.halfBodyText, inner) + 1f,
                            TextLinesHeight(context.halfBodyText, WholeLinesThatFit(context.halfBodyText, room - title - meta - 8f)));
                    context.halfBodyText.gameObject.SetActive(body > 0f);
                    var block = title + meta + (body > 0f ? 8f + body : 0f) + 12f + 48f;
                    var y = (height - block) / 2f;
                    SetTopLeftRect(details, Vector2.zero, new(width, height));
                    SetTopLeftRect(context.headlineText.rectTransform, new(textLeft, -y), new(textWidth, title));
                    SetTopLeftRect(context.halfMetadata.rectTransform, new(textLeft, -(y + title)), new(textWidth, meta));
                    SetTopLeftRect(context.halfBodyText.rectTransform, new(Pad, -(y + title + meta + 8f)), new(inner, body));
                    var actionWidth = Mathf.Min(360f, inner);
                    ActionRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), context.callToActionText,
                            (width - actionWidth) / 2f, y + block - 48f, actionWidth, 48f);
                }

                static void TextOnlyRow(EditorAd context, RectTransform details, float width, float height, bool marks = true) {
                    var pad = 8f;
                    var top = marks ? AdChoicesSizeDp + 4f : pad;
                    var room = height - top - pad;
                    var ctaHeight = room >= 48f ? 48f : Mathf.Clamp(room, 32f, 44f);
                    context.callToActionText.fontSize = Mathf.RoundToInt(16f * ctaHeight / 48f);
                    var actionWidth = context.callToActionText.preferredWidth + 48f;
                    var textWidth = Mathf.Max(1f, width - 2f * pad - actionWidth - 12f);
                    context.headlineText.fontSize = 15;
                    context.headlineText.fontStyle = FontStyle.Bold;
                    context.headlineText.color = Theme.Ink;
                    context.headlineText.alignment = TextAnchor.UpperLeft;
                    context.headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    context.halfMetadata.fontSize = 12;
                    context.halfMetadata.color = Theme.Gray;
                    context.halfMetadata.text = context.advertiserSource + " \u00b7 " + StarRatingText;
                    context.halfMetadata.gameObject.SetActive(true);
                    if (context.halfMetadata.preferredWidth > textWidth) context.halfMetadata.text = context.advertiserSource + " \u00b7 4.8";
                    if (context.halfMetadata.preferredWidth > textWidth) context.halfMetadata.text = context.advertiserSource;
                    context.halfBodyText.fontSize = 13;
                    context.halfBodyText.color = Theme.Gray;
                    context.halfBodyText.text = context.bodySource;
                    var meta = TextLineHeight(context.halfMetadata);
                    var titleLine = TextLineHeight(context.headlineText);
                    var title = Mathf.Min(TextHeight(context.headlineText, textWidth) + 1f, Mathf.Max(titleLine, TextLinesHeight(context.headlineText, WholeLinesThatFit(context.headlineText, room - meta))));
                    var line = TextLineHeight(context.halfBodyText);
                    var body = Mathf.Min(TextHeight(context.halfBodyText, textWidth) + 1f, TextLinesHeight(context.halfBodyText, WholeLinesThatFit(context.halfBodyText, room - title - meta - 8f)));
                    var block = title + meta + (body >= line ? 8f + body : 0f);
                    SetTopLeftRect(details, Vector2.zero, new(width, height));
                    var y = top + (room - block) / 2f;
                    SetTopLeftRect(context.headlineText.rectTransform, new(pad, -y), new(textWidth, title));
                    context.panelMetadataSource = context.halfMetadata.text;
                    SetTopLeftRect(context.halfMetadata.rectTransform, new(pad, -(y + title)), new(textWidth, meta));
                    context.halfBodyText.gameObject.SetActive(body >= line);
                    SetTopLeftRect(context.halfBodyText.rectTransform, new(pad, -(y + title + meta + 8f)), new(textWidth, body));
                    if (body >= line) Ellipsize(context.halfBodyText, context.bodySource, textWidth, body);
                    ActionRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), context.callToActionText, width - pad - actionWidth, top + (room - ctaHeight) / 2f, actionWidth, ctaHeight);
                }

                static void PlaceCompactRow(EditorAd context, float width, float height, bool identityOnly = false) {
                    context.SetHalfScrim(false);
                    context.mediaLayoutElement.gameObject.SetActive(false);
                    if (context.halfFallbackIcon != null) context.halfFallbackIcon.gameObject.SetActive(false);
                    context.creativeBackdrop.gameObject.SetActive(false);
                    context.creativeBackdropMedia = null;
                    context.halfBodyText.gameObject.SetActive(false);
                    var details = context.detailsLayout.GetComponent<RectTransform>();
                    Stretch(details);
                    var rowWidth = identityOnly ? width - 16f : Mathf.Min(width - 16f, 560f);
                    var left = (width - rowWidth) / 2f;
                    var right = left + rowWidth;
                    var icon = Mathf.Min(48f, height - 16f);
                    var ctaHeight = Mathf.Clamp(height - 16f, 32f, 44f);
                    context.callToActionText.fontSize = Mathf.RoundToInt(16f * ctaHeight / 48f);
                    var ctaWidth = context.callToActionText.preferredWidth + 48f;
                    // Rect cells reserve the visible corner mark, without a close-control column.
                    if (identityOnly) right = Mathf.Min(right, width - AdChoicesSizeDp - 4f);
                    else {
                        if (right > width - AdChoicesSizeDp - 4f - ControlSizeDp) right = width - AdChoicesSizeDp - 8f - ControlSizeDp;
                        if (context.closeControlOnLeft || context.countdownControlOnLeft) left = Mathf.Max(left, 8f + ControlSizeDp + 8f);
                    }
                    context.iconLayoutElement.gameObject.SetActive(context.previewIcon);
                    if (context.previewIcon) {
                        SetTopLeftRect(context.iconLayoutElement.GetComponent<RectTransform>(), new(left, -(height - icon) / 2f), new(icon, icon));
                        left += icon + 8f;
                    }
                    ActionRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), context.callToActionText, right - ctaWidth, (height - ctaHeight) / 2f, ctaWidth, ctaHeight);
                    right -= ctaWidth + 8f;
                    var two = height >= 56f;
                    context.headlineText.fontSize = height >= 80f ? 18 : 15;
                    context.headlineText.fontStyle = FontStyle.Bold;
                    context.headlineText.color = Theme.Ink;
                    context.headlineText.alignment = TextAnchor.MiddleLeft;
                    var titleRoom = two ? height - 16f - AttributionHeightDp : 22f;
                    var textWidth = Mathf.Max(1f, right - left - (two ? 0f : AttributionWidthDp + 4f));
                    context.headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var titleLine = TextLineHeight(context.headlineText);
                    var natural = TextHeight(context.headlineText, textWidth) + 1f;
                    var titleHeight = Mathf.Min(natural, TextLinesHeight(context.headlineText, WholeLinesThatFit(context.headlineText, titleRoom)));
                    titleHeight = Mathf.Max(titleLine, titleHeight);
                    var textHeight = titleHeight + (two ? AttributionHeightDp : 0f);
                    var bodyHeight = 0f;
                    if (identityOnly && two) {
                        context.halfBodyText.text = context.bodySource;
                        context.halfBodyText.fontSize = 13;
                        context.halfBodyText.color = Theme.Gray;
                        context.halfBodyText.alignment = TextAnchor.UpperLeft;
                        context.halfBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                        var bodyRoom = height - 16f - textHeight - 8f;
                        bodyHeight = Mathf.Min(TextHeight(context.halfBodyText, textWidth) + 1f,
                            TextLinesHeight(context.halfBodyText, WholeLinesThatFit(context.halfBodyText, bodyRoom)));
                        context.halfBodyText.gameObject.SetActive(bodyHeight >= TextLineHeight(context.halfBodyText));
                        if (context.halfBodyText.gameObject.activeSelf) textHeight += 8f + bodyHeight;
                        else bodyHeight = 0f;
                    }
                    var y = (height - textHeight) / 2f;
                    if (bodyHeight > 0f) SetTopLeftRect(context.halfBodyText.rectTransform,
                        new(left, -(y + titleHeight + AttributionHeightDp + 8f)), new(textWidth, bodyHeight));
                    if (context.rowHeadlineClip == null) {
                        context.rowHeadlineClip = new GameObject("Headline Clip", typeof(RectTransform), typeof(RectMask2D), typeof(EditorRowMarquee)).GetComponent<RectTransform>();
                        context.rowHeadlineClip.SetParent(details, false);
                    }
                    context.rowHeadlineClip.gameObject.SetActive(true);
                    context.headlineText.transform.SetParent(context.rowHeadlineClip, false);
                    var scroll = natural > titleHeight + .1f && titleHeight < TextLinesHeight(context.headlineText, 2) - .1f;
                    context.headlineText.horizontalOverflow = scroll ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
                    var hx = left + (two ? 0f : AttributionWidthDp + 4f);
                    SetTopLeftRect(context.rowHeadlineClip, new(hx, -y), new(textWidth, titleHeight));
                    if (!scroll && natural > titleHeight + .1f) Ellipsize(context.headlineText, context.headlineSource, textWidth, titleHeight);
                    var titleWidth = scroll ? Mathf.Max(textWidth, context.headlineText.preferredWidth) : textWidth;
                    SetTopLeftRect(context.headlineText.rectTransform, Vector2.zero, new(titleWidth, titleHeight));
                    context.rowHeadlineClip.GetComponent<EditorRowMarquee>().enabled = scroll;
                    context.rowHeadlineClip.GetComponent<EditorRowMarquee>().Sample(0f);
                    SetTopLeftRect(context.attributionRect, new(left, -(two ? y + titleHeight : y + 2f)), new(AttributionWidthDp, AttributionHeightDp));
                    context.ShapeBadge();
                    context.halfMetadata.gameObject.SetActive(two);
                    context.halfMetadata.text = context.advertiserSource + " \u00b7 " + StarRatingText;
                    context.halfMetadata.fontSize = 12;
                    context.halfMetadata.color = Theme.Gray;
                    var metaWidth = Mathf.Max(1f, right - left - AttributionWidthDp - 4f);
                    if (context.halfMetadata.preferredWidth > metaWidth) context.halfMetadata.text = context.advertiserSource + " \u00b7 4.8";
                    if (context.halfMetadata.preferredWidth > metaWidth) context.halfMetadata.text = context.advertiserSource;
                    context.panelMetadataSource = context.halfMetadata.text;
                    SetTopLeftRect(context.halfMetadata.rectTransform, new(left + AttributionWidthDp + 4f, -(y + titleHeight)), new(metaWidth, AttributionHeightDp));
                    SetTopRightRect(context.adChoicesRect, Vector2.zero, new(AdChoicesSizeDp, AdChoicesSizeDp));
                }

                static void PlaceVideoControls(EditorAd context, RectTransform picture) {
                    if (context.videoControls == null) {
                        context.videoControls = new GameObject("Video Controls", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorVideoControlsGraphic)).GetComponent<RectTransform>();
                    }
                    context.videoControls.SetParent(picture, false);
                    context.videoControls.gameObject.SetActive(true);
                    SetTopLeftRect(context.videoControls, new(0f, -(picture.rect.height - 40f)), new(72f, 40f));
                }
            }

        }

        private bool MatchIconSizeToIdentityText() {
            if (config.Mode is EditorAdMode.RectAd
                    || identityRowRect == null
                    || identityTextRect == null
                    || iconLayoutElement == null) {
                return false;
            }

            var textHeight = Mathf.Max(
                identityTextRect.rect.height
              , LayoutUtility.GetPreferredHeight(identityTextRect));
            var maximumIconSize = Mathf.Max(
                IconSizeDp
              , identityRowRect.rect.width
                    * MaxIconRowWidthRatio);
            var resolvedIconSize = Mathf.Clamp(
                textHeight
              , IconSizeDp
              , maximumIconSize);
            if (Mathf.Approximately(
                        iconLayoutElement.preferredWidth
                      , resolvedIconSize)
                    && Mathf.Approximately(
                        iconLayoutElement.preferredHeight
                      , resolvedIconSize)) {
                return false;
            }

            iconLayoutElement.minWidth = resolvedIconSize;
            iconLayoutElement.minHeight = resolvedIconSize;
            iconLayoutElement.preferredWidth = resolvedIconSize;
            iconLayoutElement.preferredHeight = resolvedIconSize;
            return true;
        }

        private float ResolveSafeTopInset(float uiScale) {
            if (config.Mode is not EditorAdMode.FullScreen) {
                return 0f;
            }

            return Mathf.Max(
                0f
              , (Screen.height - Screen.safeArea.yMax) / uiScale);
        }

        private void ApplySafeTopInset(float safeTopInset) {
            if (config.Mode is EditorAdMode.RectAd) return;

            // Full screen: the content stays below the control band - the
            // device's avoidance keeps close and timer off the media.
            // Collapsible: the content stays below the control strip.
            if (config.Mode is EditorAdMode.FullScreen) {
                content.offsetMax = new(
                    -ContentHorizontalPaddingDp
                  , -(ControlSizeDp + safeTopInset));
            } else {
                content.offsetMax = new(0f, -HalfControlStripDp);
            }
            if (attributionRect != null) {
                SetTopLeftRect(
                    attributionRect
                  , new(HalfMarkInsetDp, -(HalfMarkInsetDp + safeTopInset))
                  , new(
                        AttributionWidthDp
                      , AttributionHeightDp));
            }
            if (closeButton != null) {
                SetControlRect(
                    closeButton.GetComponent<RectTransform>()
                  , closeControlOnLeft
                  , safeTopInset);
            }
            if (countdownControl != null) {
                SetControlRect(
                    countdownControl.GetComponent<RectTransform>()
                  , countdownControlOnLeft
                  , safeTopInset);
            }
        }

        private void ApplyBadgeRects(
            float safeTopInset
          , float uiScale) {
            if (config.Mode is EditorAdMode.RectAd) {
                var minimumBadgeSize = MinBadgeSizePx / uiScale;
                var badgeSize = ResolveRectAdBadgeSize(uiScale);
                var availableAttributionWidth = Mathf.Max(
                    minimumBadgeSize
                  , panel.rect.width
                            - badgeSize);
                var attributionWidth = Mathf.Max(minimumBadgeSize, Mathf.Min(AttributionWidthDp * badgeSize / AttributionHeightDp, availableAttributionWidth));
                // The badges sit on the panel, outside the content area, so
                // they carry the corner clearance themselves - on the scrim
                // template too: only the picture runs under the curve.
                if (attributionRect != null) {
                    SetTopLeftRect(
                        attributionRect
                      , new(rectAdCornerInset, -rectAdCornerInset)
                      , new(attributionWidth, badgeSize));
                    ShapeBadge();
                }
                if (adChoicesRect != null) {
                    SetTopRightRect(
                        adChoicesRect
                      , new(-rectAdCornerInset, -rectAdCornerInset)
                      , new(badgeSize, badgeSize));
                }
                return;
            }

            if (attributionRect != null) {
                SetTopLeftRect(
                    attributionRect
                  , new(HalfMarkInsetDp, -(HalfMarkInsetDp + safeTopInset))
                  , new(
                        AttributionWidthDp
                      , AttributionHeightDp));
                ShapeBadge();
            }
            PlaceAdChoices(adChoicesRect, safeTopInset);
        }

        // The row, stack and protection block share the same assets.
        private void FitHalfPanel() {
            if (cardLayout || mediaLayoutElement == null || detailsLayout == null) return;
            if (config.Mode is EditorAdMode.RectAd && !rectProtection) return;

            PrepareHalfAssets();
            var width = panel.rect.width;
            var height = panel.rect.height;
            Stretch(content);
            if (!rectProtection && height < 120f) {
                PlaceHalfRow(this, width, height);
                return;
            }

            if (!previewPicture && (!previewIcon || rectProtection || height < 260f)) {
                PlaceFallbackPanel(this, width, height);
                return;
            }
            var picture = HalfCreative();
            var details = detailsLayout.GetComponent<RectTransform>();
            var detailHeight = PlaceProtectionBlock(this, details, width, height, false);
            var aspect = previewPicture ? CardMediaAspect : 1f;
            var room = height - detailHeight - HalfMediaLowerSeamDp;
            var pictureHeight = Mathf.Min(room, width / aspect);
            if (!previewPicture) pictureHeight = Mathf.Min(pictureHeight, CreativeIconLimit());
            var pictureWidth = pictureHeight * aspect;
            var top = 0f;
            // Test the fitted creative before taking a strip across the panel.
            if (HalfControlsIntersect(this, (width - pictureWidth) / 2f, pictureWidth)) {
                top = HalfControlStripDp;
                pictureHeight = Mathf.Min(room - top, width / aspect);
                if (!previewPicture) pictureHeight = Mathf.Min(pictureHeight, CreativeIconLimit());
                pictureWidth = pictureHeight * aspect;
            }
            var scrim = picture != null && (rectProtection || previewPicture && pictureHeight < MediaMinSizeDp);
            SetHalfScrim(scrim);
            if (scrim) {
                PlaceProtectionBlock(this, details, width, height, true);
                if (picture != null) {
                    var inset = rectProtection ? rectAdCornerInset : 0f;
                    pictureHeight = height - 2f * inset;
                    if (!previewPicture) pictureHeight = Mathf.Min(pictureHeight, CreativeIconLimit());
                    pictureWidth = Mathf.Min(width - 2f * inset, pictureHeight * aspect);
                    SetTopLeftRect(picture, new((width - pictureWidth) / 2f, -inset), new(pictureWidth, pictureHeight));
                    if (previewPicture) QuietScrimLabel(height, details.rect.height);
                }
                PlaceHalfControls(this, true);
            } else {
                detailHeight = PlaceProtectionBlock(this, details, width, height, false);
                if (picture != null) {
                    var y = top;
                    if (!previewPicture) y += Mathf.Max(0f, height - top - pictureHeight - detailHeight - HalfMediaLowerSeamDp) / 2f;
                    SetTopLeftRect(picture, new((width - pictureWidth) / 2f, -y), new(pictureWidth, pictureHeight));
                    var detailTop = previewPicture ? y + pictureHeight + HalfMediaLowerSeamDp : height - detailHeight;
                    SetTopLeftRect(details, new(0f, -detailTop), new(width, detailHeight));
                } else {
                    var strip = config.Mode is EditorAdMode.RectAd ? 0f : HalfControlStripDp;
                    SetTopLeftRect(details, new(0f, -(strip + Mathf.Max(0f, height - strip - detailHeight) / 2f)), new(width, detailHeight));
                }
                PlaceHalfControls(this, false);
            }
            creativeBackdropWhole = scrim;
            creativeBackdropMedia = picture;
            if (creativeBackdrop != null) {
                creativeBackdrop.gameObject.SetActive(picture != null);
                var copy = creativeBackdrop.GetComponent<EditorMediaGraphic>();
                copy.Creative = picture;
                copy.IconCopy = !previewPicture;
            }

            static bool HalfControlsIntersect(EditorAd context, float left, float width) {
                foreach (var (control, onLeft) in new[] {
                             (context.closeButton != null ? context.closeButton.gameObject : null, context.closeControlOnLeft)
                           , (context.countdownControl, context.countdownControlOnLeft) }) {
                    if (control == null || !control.activeSelf) continue;
                    var x = onLeft ? HalfMarkInsetDp : context.panel.rect.width - HalfMarkInsetDp - ControlSizeDp;
                    if (left < x + ControlSizeDp && left + width > x) return true;
                }
                return false;
            }

            static void PlaceHalfRow(EditorAd context, float width, float height) {
                context.SetHalfScrim(false);
                context.mediaLayoutElement.gameObject.SetActive(false);
                if (context.halfFallbackIcon != null) context.halfFallbackIcon.gameObject.SetActive(false);
                context.creativeBackdrop.gameObject.SetActive(false);
                context.creativeBackdropMedia = null;
                context.halfBodyText.gameObject.SetActive(false);
                var details = context.detailsLayout.GetComponent<RectTransform>();
                Stretch(details);
                var left = 8f;
                var right = width - Mathf.Max(8f, AdChoicesSizeDp + 2f);
                PlaceHalfControls(context, false);
                foreach (var (control, onLeft) in new[] {
                             (context.closeButton != null ? context.closeButton.gameObject : null, context.closeControlOnLeft)
                           , (context.countdownControl, context.countdownControlOnLeft) }) {
                    if (control == null || !control.activeSelf) continue;
                    var rect = control.GetComponent<RectTransform>();
                    var x = onLeft ? left : right - ControlSizeDp;
                    if (!onLeft) x = Mathf.Min(x, width - AdChoicesSizeDp - 2f - ControlSizeDp);
                    SetTopLeftRect(rect, new(x, -(height - ControlSizeDp) / 2f), new(ControlSizeDp, ControlSizeDp));
                    if (onLeft) left = x + ControlSizeDp + 8f;
                    else right = x - 8f;
                }
                var twoLines = height >= 56f;
                var rowHeight = Mathf.Max(22f, height - 16f);
                var textHeight = twoLines ? Mathf.Min(48f, rowHeight) : 22f;
                var iconSize = Mathf.Min(48f, rowHeight);
                var titleHeight = twoLines ? textHeight - AttributionHeightDp : 22f;
                var titleSize = Mathf.Clamp(Mathf.RoundToInt(titleHeight * .7f), CompactHeadlineFontSize, FullScreenHeadlineFontSize);
                if (context.previewIcon) {
                    SetTopLeftRect(context.iconLayoutElement.GetComponent<RectTransform>(), new(left, -(height - iconSize) / 2f), new(iconSize, iconSize));
                    left += iconSize + 8f;
                }
                var ctaWidth = Mathf.Max(104f, context.callToActionText.preferredWidth + 32f);
                var ctaHeight = height - 16f;
                SetTopLeftRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), new(right - ctaWidth, -(height - ctaHeight) / 2f), new(ctaWidth, ctaHeight));
                Round(context.callToActionLayoutElement.GetComponent<Image>(), Mathf.Min(26f, ctaHeight / 2f));
                right -= ctaWidth + 8f;
                var y = (height - textHeight) / 2f;
                if (context.rowHeadlineClip == null) {
                    context.rowHeadlineClip = new GameObject("Headline Clip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                    context.rowHeadlineClip.SetParent(details, false);
                    context.rowHeadlineClip.gameObject.AddComponent<EditorRowMarquee>();
                }
                context.rowHeadlineClip.gameObject.SetActive(true);
                context.headlineText.transform.SetParent(context.rowHeadlineClip, false);
                context.headlineText.fontSize = titleSize;
                context.headlineText.fontStyle = FontStyle.Bold;
                context.headlineText.color = Theme.Ink;
                context.headlineText.alignment = TextAnchor.MiddleLeft;
                context.headlineText.horizontalOverflow = HorizontalWrapMode.Overflow;
                var badgeY = twoLines ? y + titleHeight : y + 2f;
                SetTopLeftRect(context.attributionRect, new(left, -badgeY), new(AttributionWidthDp, AttributionHeightDp));
                context.ShapeBadge();
                var headlineLeft = twoLines ? left : left + AttributionWidthDp + 4f;
                SetTopLeftRect(context.rowHeadlineClip, new(headlineLeft, -y), new(Mathf.Max(1f, right - headlineLeft), titleHeight));
                SetTopLeftRect(context.headlineText.rectTransform, Vector2.zero, new(Mathf.Max(context.rowHeadlineClip.rect.width, context.headlineText.preferredWidth), titleHeight));
                context.halfMetadata.gameObject.SetActive(twoLines);
                context.halfMetadata.text = context.advertiserSource + " · " + StarRatingText;
                context.halfMetadata.color = Theme.Gray;
                context.halfMetadata.fontSize = height >= 80f ? 14 : AdvertiserFontSize;
                var metadataWidth = Mathf.Max(1f, right - left - AttributionWidthDp - 4f);
                if (context.halfMetadata.preferredWidth > metadataWidth) context.halfMetadata.text = context.advertiserSource + " · 4.8";
                if (context.halfMetadata.preferredWidth > metadataWidth) context.halfMetadata.text = context.advertiserSource;
                SetTopLeftRect(context.halfMetadata.rectTransform, new(left + AttributionWidthDp + 4f, -(y + titleHeight)), new(Mathf.Max(1f, right - left - AttributionWidthDp - 4f), AttributionHeightDp));
                SetTopRightRect(context.adChoicesRect, Vector2.zero, new(AdChoicesSizeDp, AdChoicesSizeDp));
            }

            static void PlaceFallbackPanel(EditorAd context, float width, float height) {
                context.fallbackRail = context.previewIcon;
                var details = context.detailsLayout.GetComponent<RectTransform>();
                context.iconLayoutElement.gameObject.SetActive(false);
                if (context.previewIcon) context.halfFallbackIcon.SetParent(details, false);
                context.SetHalfScrim(false);
                var strip = context.config.Mode is EditorAdMode.RectAd ? 0f : HalfControlStripDp;
                var markRoom = context.previewIcon ? 0f : AdChoicesSizeDp + 2f;
                var room = height - strip - markRoom;
                var block = PlaceProtectionBlock(context, details, width, room, false);
                var first = float.PositiveInfinity;
                var last = float.NegativeInfinity;
                foreach (var child in new[] { context.headlineText.rectTransform, context.halfMetadata.rectTransform,
                             context.halfBodyText.rectTransform, context.callToActionLayoutElement.GetComponent<RectTransform>(),
                             context.previewIcon ? context.halfFallbackIcon : null }) {
                    if (child == null || !child.gameObject.activeSelf) continue;
                    var y = -child.anchoredPosition.y;
                    first = Mathf.Min(first, y);
                    last = Mathf.Max(last, y + child.rect.height);
                }
                var contentTop = strip + markRoom + (room - (last - first)) / 2f - first;
                SetTopLeftRect(details, new(0f, -contentTop), new(width, block));
                PlaceHalfControls(context, false);
                context.creativeBackdropWhole = context.previewIcon;
                context.creativeBackdropMedia = context.previewIcon ? context.halfFallbackIcon : null;
                context.creativeBackdrop.gameObject.SetActive(context.previewIcon);
                var copy = context.creativeBackdrop.GetComponent<EditorMediaGraphic>();
                copy.Creative = context.creativeBackdropMedia;
                copy.IconCopy = context.previewIcon;
            }

            static void PlaceHalfControls(EditorAd context, bool overPicture) {
                foreach (var (control, onLeft) in new[] {
                             (context.closeButton != null ? context.closeButton.gameObject : null, context.closeControlOnLeft)
                           , (context.countdownControl, context.countdownControlOnLeft) }) {
                    if (control == null) continue;
                    var rect = control.GetComponent<RectTransform>();
                    SetControlRect(rect, onLeft);
                    if (overPicture) rect.anchoredPosition = new(onLeft ? AttributionWidthDp + 2f : -AdChoicesSizeDp - 2f, -HalfMarkInsetDp);
                    rect.SetAsLastSibling();
                }
            }

            static float PlaceProtectionBlock(EditorAd context, RectTransform details, float width, float height, bool scrim) {
                var pad = height < 120f ? 8f : height < 200f ? 12f : 16f;
                var inner = width - 2f * pad;
                var wide = inner >= 480f;
                var iconSize = context.fallbackRail ? 48f : height < 120f ? 32f : height < 200f ? 36f : 40f;
                var actionGap = height < 120f ? 6f : 12f;
                var bodyGap = height < 120f ? 4f : 8f;
                var ctaHeight = context.rectProtection
                        ? Mathf.Clamp(Mathf.Min(width, height) * RectAdCtaShortSideRatio, RectAdCtaMinHeightDp, RectAdCtaMaxHeightDp)
                        : Mathf.Min(CallToActionHeightDp, Mathf.Max(32f, height * .24f));
                if (context.rectProtection) {
                    context.callToActionText.GetComponent<EditorScaledText>().Configure(
                        context.callToActionText.rectTransform, CallToActionTextBoxRatio, RectAdCtaMinFontSize, CallToActionTextMaxSize);
                }
                var ctaWidth = wide ? Mathf.Max(112f, context.callToActionText.preferredWidth + 48f) : inner;
                var textLeft = pad + (context.previewIcon ? iconSize + 12f : 0f);
                var textWidth = inner - (textLeft - pad) - (wide ? ctaWidth + 12f : 0f);
                var compactCell = context.rectProtection && Mathf.Min(width, height) < RectAdRegularShortSideDp;
                context.headlineText.fontSize = compactCell ? RectAdCompactFontSize : CompactHeadlineFontSize;
                context.halfMetadata.fontSize = compactCell ? RectAdSecondaryFontSize : AdvertiserFontSize;
                context.halfBodyText.fontSize = compactCell ? RectAdSecondaryFontSize : BodyFontSize;
                context.headlineText.fontStyle = FontStyle.Bold;
                context.headlineText.alignment = TextAnchor.UpperLeft;
                context.headlineText.color = scrim ? Color.white : context.fallbackRail ? lightPalette.Ink : Theme.Ink;
                context.halfMetadata.gameObject.SetActive(true);
                context.halfMetadata.text = context.advertiserSource + " · " + (scrim ? "★★★★★ 4.8" : StarRatingText);
                context.halfMetadata.color = scrim ? new Color(1f, 1f, 1f, .7f) : context.fallbackRail ? lightPalette.Gray : Theme.Gray;
                context.halfMetadata.alignment = TextAnchor.MiddleLeft;
                context.halfMetadata.horizontalOverflow = HorizontalWrapMode.Overflow;
                var headlineHeight = TextHeight(context.headlineText, textWidth);
                var metadataHeight = TextHeight(context.halfMetadata, 10000f);
                var identityBudget = height - pad - (wide ? 0f : actionGap + ctaHeight) - (scrim ? AdChoicesSizeDp : 0f);
                if (headlineHeight + metadataHeight > identityBudget) {
                    metadataHeight = 0f;
                    context.halfMetadata.gameObject.SetActive(false);
                }
                var identityHeight = Mathf.Max(context.previewIcon ? iconSize : 0f, headlineHeight + metadataHeight);
                if (wide) identityHeight = Mathf.Max(identityHeight, ctaHeight);
                var fixedHeight = identityHeight + (wide ? 0f : actionGap + ctaHeight) + pad;
                var bodyRoom = height - fixedHeight - (scrim ? AdChoicesSizeDp : 0f) - bodyGap;
                context.halfBodyText.text = context.bodySource;
                context.halfBodyText.alignment = TextAnchor.UpperLeft;
                context.halfBodyText.color = scrim ? new Color(1f, 1f, 1f, .85f) : context.fallbackRail ? lightPalette.Gray : Theme.Gray;
                var bodyNatural = TextHeight(context.halfBodyText, inner);
                var bodyLine = TextHeight(context.halfBodyText, 10000f);
                var bodyHeight = Mathf.Min(bodyNatural, Mathf.Floor(Mathf.Max(0f, bodyRoom) / bodyLine) * bodyLine);
                context.halfBodyText.gameObject.SetActive(bodyHeight >= bodyLine);
                var blockHeight = fixedHeight + (bodyHeight >= bodyLine ? bodyGap + bodyHeight : 0f);
                SetTopLeftRect(details, new(0f, -(height - blockHeight)), new(width, blockHeight));
                if (context.previewIcon) SetTopLeftRect(context.fallbackRail ? context.halfFallbackIcon : context.iconLayoutElement.GetComponent<RectTransform>(), new(pad, -(identityHeight - iconSize) / 2f), new(iconSize, iconSize));
                var textTop = (identityHeight - headlineHeight - metadataHeight) / 2f;
                SetTopLeftRect(context.headlineText.rectTransform, new(textLeft, -textTop), new(Mathf.Max(1f, textWidth), headlineHeight));
                SetTopLeftRect(context.halfMetadata.rectTransform, new(textLeft, -(textTop + headlineHeight)), new(Mathf.Max(1f, textWidth), metadataHeight));
                SetTopLeftRect(context.halfBodyText.rectTransform, new(pad, -(identityHeight + bodyGap)), new(inner, bodyHeight));
                if (context.halfBodyText.gameObject.activeSelf) Ellipsize(context.halfBodyText, context.bodySource, inner, bodyHeight);
                var ctaY = wide ? (identityHeight - ctaHeight) / 2f : blockHeight - pad - ctaHeight;
                SetTopLeftRect(context.callToActionLayoutElement.GetComponent<RectTransform>(), new(wide ? width - pad - ctaWidth : pad, -ctaY), new(ctaWidth, ctaHeight));
                Round(context.callToActionLayoutElement.GetComponent<Image>(), ctaHeight / 2f);
                if (scrim && context.halfScrim != null) context.halfScrim.BlockHeight = blockHeight;
                return blockHeight;
            }
        }

        private void PrepareHalfAssets() {
            fallbackRail = false;
            if (halfFallbackIcon != null) halfFallbackIcon.SetParent(content, false);
            contentLayout.enabled = false;
            detailsLayout.enabled = false;
            foreach (var group in identityRowRect.GetComponentsInChildren<LayoutGroup>(true)) group.enabled = false;
            var details = detailsLayout.transform;
            headlineText.transform.SetParent(details, false);
            iconLayoutElement.transform.SetParent(details, false);
            callToActionLayoutElement.transform.SetParent(details, false);
            identityRowRect.gameObject.SetActive(false);
            if (halfMetadata == null) {
                halfMetadata = CreateOverlayText(details, advertiserSource + " · " + StarRatingText,
                    AdvertiserFontSize, TextAnchor.MiddleLeft, Theme.Gray);
            }
            if (rowHeadlineClip != null) rowHeadlineClip.gameObject.SetActive(false);
            headlineText.gameObject.SetActive(true);
            headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
            headlineText.verticalOverflow = VerticalWrapMode.Truncate;
            mediaLayoutElement.gameObject.SetActive(previewPicture);
            iconLayoutElement.gameObject.SetActive(previewIcon);
            if (!previewPicture && previewIcon && halfFallbackIcon == null) {
                halfFallbackIcon = CreateIcon(content, IconSizeDp).GetComponent<RectTransform>();
            }
            if (halfFallbackIcon != null) halfFallbackIcon.gameObject.SetActive(!previewPicture && previewIcon);
            if (halfScrim != null) halfScrim.gameObject.SetActive(false);
            attributionRect.SetParent(panel, false);
            adChoicesRect.SetParent(panel, false);
            attributionRect.SetAsLastSibling();
            adChoicesRect.SetAsLastSibling();
        }

        private RectTransform HalfCreative() => previewPicture
                ? mediaLayoutElement.GetComponent<RectTransform>()
                : previewIcon ? halfFallbackIcon : null;

        private void QuietScrimLabel(float height, float blockHeight) {
            if (mediaLabel == null) return;
            var clearHeight = Mathf.Max(0f, height - blockHeight - 8f);
            var label = mediaLabel.rectTransform;
            mediaLabel.text = "Test ad · image";
            mediaLabel.GetComponent<EditorScaledText>().Configure(label, .2f, 10, 12);
            mediaLabel.color = new Color(1f, 1f, 1f, .75f);
            var tight = clearHeight < 40f;
            var inset = tight ? AttributionWidthDp + 2f : 0f;
            var boxHeight = tight ? AdChoicesSizeDp : clearHeight - AdChoicesSizeDp;
            var mediaWidth = label.parent.GetComponent<RectTransform>().rect.width;
            SetTopLeftRect(label, new(inset, tight ? 0f : -AdChoicesSizeDp), new(Mathf.Max(1f, mediaWidth - 2f * inset), boxHeight));
        }

        private static float TextHeight(Text label, float width) {
            var settings = label.GetGenerationSettings(new Vector2(Mathf.Max(1f, width), 10000f));
            return Mathf.Ceil(label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit);
        }

        private void SetHalfScrim(bool active) {
            if (active && halfScrim == null) {
                var veil = new GameObject(ScrimObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorProtectionGraphic));
                veil.transform.SetParent(content, false);
                Stretch(veil.GetComponent<RectTransform>());
                halfScrim = veil.GetComponent<EditorProtectionGraphic>();
                halfScrim.raycastTarget = false;
            }
            if (halfScrim == null) return;
            halfScrim.gameObject.SetActive(active);
            if (active) {
                halfScrim.transform.SetAsLastSibling();
                detailsLayout.transform.SetAsLastSibling();
                attributionRect.SetAsLastSibling();
                adChoicesRect.SetAsLastSibling();
            }
        }

        private float ResolveRectAdBadgeSize(float uiScale) {
            var minimumBadgeSize = MinBadgeSizePx / uiScale;
            var shortSide = Mathf.Min(
                panel.rect.width
              , panel.rect.height);
            return Mathf.Max(minimumBadgeSize, Mathf.Min(AdChoicesSizeDp, shortSide));
        }

        private static float ResolveUIScale() {
            if (float.IsFinite(Screen.dpi)
                    && Screen.dpi >= MinDeviceSimulatorDpi) {
                return Screen.dpi / AndroidBaselineDpi;
            }

            if (Screen.width <= 0
                    || Screen.height <= 0
                    || referenceResolution.x <= 0f
                    || referenceResolution.y <= 0f) {
                return 1f;
            }

            var widthScale = Screen.width / referenceResolution.x;
            var heightScale = Screen.height / referenceResolution.y;
            var logWidth = Mathf.Log(widthScale, 2f);
            var logHeight = Mathf.Log(heightScale, 2f);
            return Mathf.Max(
                Mathf.Epsilon
              , Mathf.Pow(
                    2f
                  , Mathf.Lerp(
                        logWidth
                      , logHeight
                      , CanvasMatchWidthOrHeight)));
        }

        private void TryOpenUrl(string url, string logMessage) {
            if (externalUrlOpening) return;

            externalUrlOpening = true;
            externalUrlFocusLost = false;
            Debug.Log($"{logMessage}: {url}");
            Application.OpenURL(url);
        }

        private void OnApplicationFocus(bool hasFocus) {
            if (!externalUrlOpening) return;
            if (!hasFocus) {
                externalUrlFocusLost = true;
                return;
            }
            if (!externalUrlFocusLost) return;

            externalUrlOpening = false;
            externalUrlFocusLost = false;
        }

        private void Update() {
            if (slide is not Slide.None) {
                AdvanceSlide();
                return;
            }
            SpinAppBar();

            if (countdownControl == null
                    || !countdownControl.activeSelf) {
                return;
            }

            countdownRemaining -= Time.unscaledDeltaTime;
            if (countdownRemaining > 0) {
                countdownText.text =
                        Mathf.CeilToInt(countdownRemaining).ToString();
                return;
            }

            countdownControl.SetActive(false);
            closeButton.gameObject.SetActive(true);
            SyncAppBar();
        }

        private void Finish(bool notify) {
            if (!this || dismissed) return;
            dismissed = true;

            var callback = notify ? onDismissed : null;
            onDismissed = null;
            onDisplayed = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            callback?.Invoke();
        }
    }
}