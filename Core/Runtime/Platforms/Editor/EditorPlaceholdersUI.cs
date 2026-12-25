using System;
using System.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Platforms.Editor {
    /// <summary>
    /// The pack's placeholders as Play mode draws them, each on a canvas of its own at its layer of <see cref="AdsEditorLayers"/>, sized in device points as on a phone 360 points across.<br/>
    /// Each is laid out the way the pack's own native ads are, a layout drawn from many networks' ads, whatever the mediation, in the light or dark appearance the Editor's theme has, filled as a test ad: the mediation that would serve it as the advertiser, with its icon, and the format's name on the picture.<br/>
    /// An interstitial fills the screen, as the networks' own do, and closes at once.<br/>
    /// A rewarding format is an app's store page with its video, the reward counted down for five seconds in a pill that closes it once earned, then its end card.<br/>
    /// An app open ad is a bar back to the game over the same card, the game dimmed behind, and closes from that bar once two seconds have passed.<br/>
    /// The interstitial and the card hold the same: the picture at the top, or the left on a wide screen, then the logo, the headline, the advertiser, the pitch and an Install pill, centered.<br/>
    /// A banner and an MRec sit where the page's Formats section places them in the safe area.
    /// </summary>
    internal sealed class EditorPlaceholdersUI : IEditorPlaceholders {
        private const float RewardSeconds = 5;

        // AdMob may hold an app open ad's close up to two seconds, showing no countdown.
        private const float AppOpenCloseSeconds = 2;

        // The part of an adaptive icon's 108dp layers a launcher shows: the middle 72dp.
        private static readonly Rect adaptiveVisible = new(1 / 6f, 1 / 6f, 2 / 3f, 2 / 3f);

        // Where each mediation pack keeps its icon, from the pack's folder.
        private const string IconPath = "/Editor/MediationIcon.png";

        private const string Headline = "Test Ad";
        private const string Install  = "Install";
        // The numeric score; the store page draws its star as a vector path.
        private const string Rating   = "4.8";

        // Ads in a device's light and dark appearance, as Material 3 colors them.
        private static readonly Palette light = new() {
            Page = Color.white, Surface = Color.white, Ink = new(.12f, .12f, .12f, 1), Gray = new(.27f, .28f, .27f, 1), Line = new(.88f, .89f, .9f, 1),
            Primary = new(.04f, .34f, .82f, 1), OnPrimary = Color.white
        };

        private static readonly Palette dark = new() {
            Page = new(.21f, .2f, .21f, 1), Surface = new(.16f, .16f, .17f, 1), Ink = new(.89f, .89f, .89f, 1), Gray = new(.77f, .78f, .77f, 1), Line = new(.33f, .33f, .35f, 1),
            // The call to action stays a saturated fill on a dark page too: a pale one reads as the weakest thing there.
            Primary = new(.1f, .45f, .91f, 1), OnPrimary = Color.white
        };

        // The appearance of the placeholder being built: the Editor's own theme, read as it shows.
        private static Palette colors = light;

        // The marks' colors, the same in either appearance, as the pack's native ads draw them: the Ad tag's gray holds white text at 6:1.
        private static readonly Color tag           = new(.373f, .388f, .408f, 1);
        private static readonly Color adChoicesChip = new(.918f, .918f, .918f, 1);
        // The marks' corners, in points: round on iOS, square on other targets.
        private static float MarkCorner => EditorUserBuildSettings.activeBuildTarget is BuildTarget.iOS ? 4 : 0;
        // The hairline round an icon's tile, as the pack's native ads draw it.
        private static readonly Color iconEdge = new(0, 0, 0, .12f);

        private GameObject banner;
        private GameObject mRec;

        public void ShowFullScreen(Type mediation, AdFormat format, IAdShowListener listener) => EditorThread.Run(() => {
            colors = Theme();
            var ad   = new Content(mediation, format);
            var root = Canvas("Ad Placeholder", AdsEditorLayers.FullScreenAd, true);
            // An app open ad dims the game rather than hiding it: the game is right there, and the card still reads on its own. An interstitial is the theme's
            // surface edge to edge; a rewarding format's page draws its own.
            var back = Box(root.transform, format switch {
                AdFormat.AppOpen                                      => new Color(0, 0, 0, .5f)
              , AdFormat.Rewarded or AdFormat.RewardedInterstitial => Color.black
              , _                                                     => colors.Surface
            });
            Stretch(back.rectTransform);
            back.raycastTarget = true;

            var area   = SafeArea(root.transform);
            var holder = root.AddComponent<EditorFullScreenPlaceholder>();
            switch (format) {
                case AdFormat.Rewarded:
                case AdFormat.RewardedInterstitial:
                    Rewarded(back.rectTransform, area, ad, holder, listener);
                    break;
                case AdFormat.AppOpen:
                    AppOpen(area, ad, holder, listener);
                    break;
                default:
                    Interstitial(area, ad, holder, listener);
                    break;
            }

            listener.OnDisplayed();

            // The card's arrangement spread over the screen, the close disc in its top right corner.
            static void Interstitial(RectTransform area, Content ad, EditorFullScreenPlaceholder holder, IAdShowListener listener) {
                var surface = NativeFace((RectTransform)area.root, ad, NativeForm.Interstitial);
                holder.Begin(listener, 0, surface.Control.GetComponent<Button>(), null, null, null, null, null);
            }

            // An app's video ad as a store page: its icon and name, its ratings, the video, the pitch and a wide Install button in reach of the thumb;
            // the reward counted down in a pill at the top right that closes it once earned; then the end card over the page.
            static void Rewarded(RectTransform back, RectTransform area, Content ad, EditorFullScreenPlaceholder holder, IAdShowListener listener) {
                back.GetComponent<Image>().color = colors.Page;
                var column = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
                column.SetParent(area, false);
                var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childAlignment         = TextAnchor.UpperCenter;
                layout.spacing                = 18;
                layout.childControlWidth      = layout.childControlHeight = true;
                layout.childForceExpandWidth  = true;
                layout.childForceExpandHeight = false;

                // The name and tagline centered together on the icon's middle.
                var app = Fixed(column, 80);
                Icon(app, ad.Icon, ad.Advertiser, new Vector2(0, .5f), new Vector2(20, 0), 80, 18);
                Place(Label(app, Headline, 26, colors.Ink, FontStyle.Bold, TextAnchor.UpperLeft).rectTransform, new Vector2(0, 1), new Vector2(116, -12), new Vector2(228, 34));
                Place(Label(app, $"{ad.Advertiser} · {FormatName(ad.Format)}", 14, colors.Gray, FontStyle.Normal, TextAnchor.UpperLeft).rectTransform, new Vector2(0, 1), new Vector2(116, -48), new Vector2(228, 20));

                // The store's figures between two hairlines: the rating, the category, the developer.
                var figures = Fixed(column, 66);
                Hairline(figures, 16, true);
                Hairline(figures, 16, false);
                Figure(figures, 0, "RATINGS", "4.8");
                Figure(figures, 1, "CATEGORY", "Games");
                Figure(figures, 2, "DEVELOPER", ad.Advertiser);

                // The video, its pause and sound in a dark square flush on its bottom left corner as a video ad's player draws them, the Ad tag and the
                // AdChoices flush on its top corners. On a tall screen its band takes the height
                // the page leaves, the video across its middle on the creative's blurred copy, so the page has no dead gap; on a wide one the copy runs
                // from the screen's left edge to the video's right, the screen's height.
                var video = new GameObject("Video", typeof(RectTransform), typeof(RectMask2D), typeof(EditorAspectHeight)).GetComponent<RectTransform>();
                video.SetParent(column, false);
                var band = video.GetComponent<EditorAspectHeight>();
                var stage = CreativeCopy(video, ad);
                Stretch(stage);
                var pane = CreativeCopy(back, ad);
                var media = Media(video, ad);
                CenterOn(stage, media);
                CenterOn(pane, media);
                media.anchorMin = new Vector2(0, .5f);
                media.anchorMax = new Vector2(1, .5f);
                media.offsetMin = media.offsetMax = Vector2.zero;
                var across = media.gameObject.AddComponent<AspectRatioFitter>();
                across.aspectMode  = AspectRatioFitter.AspectMode.WidthControlsHeight;
                across.aspectRatio = 16 / 9f;
                holder.Video = media.GetComponentInChildren<EditorMediaGraphic>();
                VideoControls(media, holder);
                Marks(media);

                var pitch = Fixed(column, 64);
                var body  = Label(pitch, ad.Body, 15, colors.Gray, FontStyle.Normal, TextAnchor.UpperCenter);
                Stretch(body.rectTransform);
                body.rectTransform.offsetMin = new Vector2(28, 0);
                body.rectTransform.offsetMax = new Vector2(-28, 0);

                var install = Cta(area, 16, Install, colors.Primary, colors.OnPrimary, 24, ad.Url);

                // A tall screen stacks the page down a column no wider than a store page on a tablet; a wide one puts the video at the left,
                // as tall as fits under the pill, and the app, its figures, the pitch and Install down the right.
                Responsive(area, size => {
                    var wide = size.x > size.y;
                    layout.spacing = wide ? 6 : 18;
                    band.Flexible = !wide;
                    pane.gameObject.SetActive(wide);
                    if (!wide) {
                        video.SetParent(column, false);
                        video.SetSiblingIndex(2);
                        var margin = Mathf.Max(0, (size.x - 600) / 2);
                        Span(column, margin, margin, 84, 56, true);
                        margin = Mathf.Max(24, (size.x - 360) / 2);
                        Span(install, margin, margin, 20, 48);
                        return;
                    }

                    var width = Mathf.Min(size.x / 2 - 32, (size.y - 72) * 16 / 9);
                    video.SetParent(area, false);
                    Place(video, new Vector2(0, .5f), new Vector2(16, -8), new Vector2(width, width * 9 / 16));
                    Place(pane, new Vector2(0, .5f), Vector2.zero, new Vector2(Screen.safeArea.xMin / Points() + 16 + width, back.rect.height));
                    var left = 16 + width + 16;
                    Span(column, left, 16, 76, 56, true);
                    var actionMargin = Mathf.Max(8, (size.x - left - 16 - 360) / 2);
                    Span(install, left + actionMargin, 16 + actionMargin, 16, 48);
                });

                var end = EndCard(area, ad);
                var reward = RewardPill(area);
                holder.Begin(listener, RewardSeconds, reward.Button, null, reward.Cross, reward.Text, null, end.Group, pageCopy: end.PageCopy);

                // The player's controls as a video ad draws them: a translucent dark square flush on the picture's bottom left corner, the pause then the sound
                // in it, white; sized as measured on a device.
                static void VideoControls(Transform parent, EditorFullScreenPlaceholder holder) {
                    // Black at 30%: the video under it keeps seven tenths of its light, as measured.
                    var back = Box(parent, Shade(.3f));
                    Place(back.rectTransform, Vector2.zero, Vector2.zero, new Vector2(72, 40));
                    foreach (var (pause, x) in new[] { (true, 8f), (false, 40f) }) {
                        var target = Box(back.transform, Color.clear);
                        target.name          = pause ? "Pause" : "Sound";
                        target.raycastTarget = true;
                        Place(target.rectTransform, Vector2.zero, new Vector2(pause ? 0 : 36, 0), new Vector2(36, 40));
                        var button = target.gameObject.AddComponent<Button>();
                        button.transition = Selectable.Transition.None;
                        var glyph = new GameObject("Glyph", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorVideoGlyphGraphic)).GetComponent<EditorVideoGlyphGraphic>();
                        glyph.transform.SetParent(target.transform, false);
                        glyph.Pause         = pause;
                        glyph.raycastTarget = false;
                        Place(glyph.rectTransform, Vector2.zero, new Vector2(x - (pause ? 0 : 36), 8), new Vector2(24, 24));
                        if (!pause) holder.Sound = glyph;
                        button.onClick.AddListener(() => {
                            if (pause) glyph.paused = holder.TogglePause();
                            else holder.ToggleSound();
                            glyph.SetVerticesDirty();
                        });
                    }
                }

                // The pill a rewarded ad counts down in, at the top right, level with the Ad tag: its text, then, once the reward is earned, the close cross at its round end,
                // and the whole pill closes the ad. Colored as every format's close disc, over the page.
                static (Button Button, Text Text, GameObject Cross) RewardPill(RectTransform area) {
                    var (fill, ink) = Disc();
                    var body        = Box(area, fill, 18);
                    body.raycastTarget = true;
                    Place(body.rectTransform, Vector2.one, new Vector2(-12, -9), new Vector2(206, 36));
                    var text = Label(body.transform, "", 14, ink, FontStyle.Normal, TextAnchor.MiddleLeft);
                    Span(text.rectTransform, 16, 40, 0, 0, true);
                    var end = Group(body.transform);
                    Place(end, new Vector2(1, .5f), new Vector2(-3, 0), new Vector2(30, 30));
                    Cross(end, ink);
                    var button = body.gameObject.AddComponent<Button>();
                    // Held without a sign, as Google holds it: no disabled tint.
                    button.transition = Selectable.Transition.None;
                    return (button, text, end.gameObject);

                    // Reward controls use white ink over a dark veil.
                    static (Color Disc, Color Ink) Disc() {
                        return (Shade(.6f), Color.white);
                    }

                    static GameObject Cross(Transform parent, Color color) {
                        var cross   = new GameObject("Cross", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorCrossGraphic));
                        var graphic = cross.GetComponent<EditorCrossGraphic>();
                        cross.transform.SetParent(parent, false);
                        graphic.color         = color;
                        graphic.raycastTarget = false;
                        Stretch(cross.GetComponent<RectTransform>());
                        return cross;
                    }
                }

                // The rewarded end card overlays a blurred store page.
                static (GameObject Group, RawImage PageCopy) EndCard(RectTransform area, Content ad) {
                    var group = Group(area);
                    var copy  = new GameObject("Page Copy", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                    copy.transform.SetParent(group, false);
                    copy.raycastTarget = false;
                    copy.enabled       = false;
                    // Google's veil leaves the page two fifths of its light.
                    var veil = Box(group, Shade(.6f)).rectTransform;
                    // Safe area pixels become canvas points.
                    Responsive(area, _ => {
                        var safe = Screen.safeArea;
                        foreach (var cover in new[] { copy.rectTransform, veil }) {
                            Stretch(cover);
                            cover.offsetMin = -safe.min / Points();
                            cover.offsetMax = new Vector2(Screen.width - safe.xMax, Screen.height - safe.yMax) / Points();
                        }
                    });

                    var center = new Vector2(.5f, .5f);
                    // The store row fits between the app name and Install.
                    var card   = Box(group, colors.Page, 28).rectTransform;
                    Place(card, center, Vector2.zero, new Vector2(296, 338));
                    Icon(card, ad.Icon, ad.Advertiser, center, new Vector2(0, 85), 104, 24);
                    Place(Label(card, Headline, 28, colors.Ink, FontStyle.Bold, TextAnchor.MiddleCenter).rectTransform, center, new Vector2(0, -10), new Vector2(256, 38));
                    var store = EditorUserBuildSettings.activeBuildTarget is BuildTarget.iOS ? "App Store" : "Google Play";
                    Place(Label(card, store, 12, colors.Gray, FontStyle.Normal, TextAnchor.MiddleCenter).rectTransform, center, new Vector2(0, -47), new Vector2(256, 20));
                    Place(Cta(card, 16, Install, colors.Primary, colors.OnPrimary, 24, ad.Url), center, new Vector2(0, -113), new Vector2(248, 48));
                    // Shrunk to fit a screen on its side.
                    Responsive(area, size => card.localScale = Vector3.one * Mathf.Min(1, (size.y - 24) / 338));
                    group.gameObject.SetActive(false);
                    return (group.gameObject, copy);
                }

                // One of the store page's figures, in the column at its index of three: the caption over the value, on the same lines in every column; a divider before all but the first.
                static void Figure(RectTransform parent, int index, string caption, string value) {
                    var cell = new GameObject(caption, typeof(RectTransform)).GetComponent<RectTransform>();
                    cell.SetParent(parent, false);
                    cell.anchorMin = new Vector2(index / 3f, 0);
                    cell.anchorMax = new Vector2((index + 1) / 3f, 1);
                    cell.offsetMin = cell.offsetMax = Vector2.zero;
                    Place(Label(cell, caption, 10, colors.Gray, FontStyle.Normal, TextAnchor.MiddleCenter).rectTransform, new Vector2(.5f, .5f), new Vector2(0, 12), new Vector2(110, 14));
                    Place(Label(cell, value, 16, colors.Ink, FontStyle.Bold, TextAnchor.MiddleCenter).rectTransform, new Vector2(.5f, .5f), new Vector2(0, -8), new Vector2(110, 22));
                    if (index == 0) {
                        var star = new GameObject("Star", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorNativeStarGraphic)).GetComponent<EditorNativeStarGraphic>();
                        star.transform.SetParent(cell, false); star.color = new(0.984f, .737f, .016f); star.raycastTarget = false;
                        Place(star.rectTransform, new(.5f, .5f), new(-28, -8), new(16, 16));
                        return;
                    }

                    var divider = Box(cell, colors.Line).rectTransform;
                    Place(divider, new Vector2(0, .5f), Vector2.zero, new Vector2(1, 30));
                }

                // A child of a layout group as tall as the given points.
                static RectTransform Fixed(Transform parent, float height) {
                    var rect = new GameObject("Row", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
                    rect.SetParent(parent, false);
                    rect.GetComponent<LayoutElement>().preferredHeight = height;
                    return rect;
                }

                // A hairline across the parent, the given points in from its sides, at its top or its bottom.
                static void Hairline(RectTransform parent, float inset, bool top) {
                    var line = Box(parent, colors.Line).rectTransform;
                    line.anchorMin        = new Vector2(0, top ? 1 : 0);
                    line.anchorMax        = new Vector2(1, top ? 1 : 0);
                    line.pivot            = new Vector2(.5f, top ? 1 : 0);
                    line.sizeDelta        = new Vector2(-2 * inset, 1 / Points());
                    line.anchoredPosition = Vector2.zero;
                }

                // The creative in the advertiser's colors, the format's name on it over a smaller Test ad when labelled.
                // The device's blurred copy of the creative (CreativeBackdrop on Android, RANCreativeBackdrop on iOS).
                static RectTransform CreativeCopy(Transform parent, Content ad) {
                    var copy = new GameObject("Creative Copy", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorMediaGraphic)).GetComponent<EditorMediaGraphic>();
                    copy.transform.SetParent(parent, false);
                    copy.From          = ad.From;
                    copy.To            = ad.To;
                    copy.BlurredCopy   = true;
                    copy.raycastTarget = false;
                    return copy.rectTransform;
                }

                // The copy centered on its creative, as the device's.
                static void CenterOn(RectTransform copy, RectTransform creative) {
                    copy.GetComponent<EditorMediaGraphic>().Creative = creative;
                }

                static RectTransform Media(Transform parent, Content ad, bool labelled = true) {
                    // The light discs run past the creative's edges; the mask cuts them there.
                    var media = new GameObject("Media", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                    media.SetParent(parent, false);
                    var graphic = new GameObject("Creative", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorMediaGraphic)).GetComponent<EditorMediaGraphic>();
                    graphic.transform.SetParent(media, false);
                    Stretch(graphic.rectTransform);
                    graphic.From          = ad.From;
                    graphic.To            = ad.To;
                    graphic.raycastTarget = false;
                    if (!labelled) return media;

                    var small = ad.Format is AdFormat.MRec;
                    var name  = Label(media, FormatName(ad.Format), small ? 24 : 32, Color.white, FontStyle.Bold, TextAnchor.LowerCenter);
                    Span(name.rectTransform, 12, 12, 0, 0, true);
                    name.rectTransform.anchorMin = new Vector2(0, .5f);
                    name.rectTransform.offsetMin = new Vector2(12, small ? -2 : -4);
                    var test = Label(media, "Test ad", small ? 12 : 15, new Color(1, 1, 1, .8f), FontStyle.Normal, TextAnchor.UpperCenter);
                    Span(test.rectTransform, 12, 12, 0, 0, true);
                    test.rectTransform.anchorMax = new Vector2(1, .5f);
                    test.rectTransform.offsetMax = new Vector2(-12, small ? -4 : -6);
                    return media;
                }

                // The Ad tag and the AdChoices flush on the parent's top corners.
                static void Marks(Transform parent) {
                    Tag(parent, "Ad", new Vector2(0, 1), Vector2.zero);
                    AdChoices(parent, Vector2.one, Vector2.zero);
                }
            }

            // No cross, but a bar back to the game at the top, the theme's surface with its left end round, running off the right edge and as long as it holds:
            // the game's icon and name, then in one slot a spinner while the close is held and Continue to app after. The bar says where the way out leads,
            // which a cross does not; under it the card, the game dimmed around both.
            static void AppOpen(RectTransform area, Content ad, EditorFullScreenPlaceholder holder, IAdShowListener listener) {
                var surface = NativeFace((RectTransform)area.root, ad, NativeForm.AppOpen);
                surface.Input.Control = NativeControl.Timer;
                surface.Apply();
                var gate = surface.gameObject.AddComponent<EditorNativeGate>();
                gate.Begin(surface, AppOpenCloseSeconds);
                holder.Begin(listener, AppOpenCloseSeconds, surface.ReturnPill.GetComponent<Button>(), null, null, null, null, null);
            }
        });

        private const float MRecPoints = AdMRecSettings.HeightInUnits;
        public float MRecHeight => MRecPoints * Points();

        public float BannerHeight(AdBannerSettings settings) {
            var scale = Points();
            if (scale <= 0) return 0;
            return (settings.Adaptive ? AnchoredAdaptiveHeight(Mathf.FloorToInt(Screen.safeArea.width / scale), Screen.height / scale) : 50) * scale;
        }

        // Google play-services-ads-api 25.5.0: AdSize -> internal.util.client.zzf.zzk (javap).
        // https://developers.google.com/admob/unity/banner/anchored-adaptive
        // MAX documents the same 50-point minimum and 15% cap; use Google's 90-point cap for both targets.
        // https://support.applovin.com/en/max/unity/ad-formats/banner-and-mrec-ads
        private static float AnchoredAdaptiveHeight(int width, float screenHeight) {
            var height = width > 655 ? width / 728f * 90
                       : width > 632 ? 81
                       : width > 526 ? width / 468f * 60
                       : width > 432 ? 68
                       : width / 320f * 50;
            // Java Math.round rounds halves up, unlike Mathf.RoundToInt.
            var rounded = Mathf.FloorToInt(height + .5f);
            var cap = Mathf.Min(90, Mathf.FloorToInt(Mathf.FloorToInt(screenHeight + .5f) * .15f + .5f));
            return Mathf.Max(50, Mathf.Min(rounded, cap));
        }

        // An adaptive banner follows the safe area's width and the network's anchored height.
        public void ShowBanner(Type mediation, AdBannerSettings settings) => EditorThread.Run(() => {
            if (banner) Object.Destroy(banner);
            colors = Theme();
            banner = Banner(new Content(mediation, AdFormat.Banner), settings.Adaptive, settings.Position);

            // A standard or adaptive box at its place in the safe area, framed by a hairline, 12 points in on both sides: the logo, the headline
            // over the Ad tag and the advertiser with its rating, and the Install pill; the AdChoices in the top right corner, clear of the pill's round end.
            static GameObject Banner(Content ad, bool adaptive, AdScreenPosition position) {
                var box   = Slot("Banner Placeholder", new Vector2(320, 50), adaptive, position);
                var inner = (RectTransform) box.GetChild(0);
                if (adaptive) Responsive(box.parent, size => {
                    var screenHeight = ((RectTransform) box.root).rect.height;
                    var height = AnchoredAdaptiveHeight(Mathf.FloorToInt(size.x), screenHeight);
                    box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                });

                Icon(inner, ad.Icon, ad.Advertiser, new Vector2(0, .5f), new Vector2(12, 0), 36, 8);
                var install = Cta(inner, 14, Install, colors.Primary, colors.OnPrimary, 16, ad.Url);
                Place(install, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(88, 32));
                AdChoices(inner, Vector2.one, Vector2.zero);
                AppLines(inner, ad, 60, 112, 4, 14);
                return box.root.gameObject;

                // The headline over the Ad tag, unless the ad carries it elsewhere, and the advertiser with its rating, left aligned, the given points from the
                // parent's sides and its top; the headline as large as given.
                static void AppLines(RectTransform parent, Content ad, float left, float right, float top, float points, bool tagged = true) {
                    var headline = Label(parent, Headline, points, colors.Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                    headline.rectTransform.anchorMin = new Vector2(0, 1);
                    headline.rectTransform.anchorMax = Vector2.one;
                    headline.rectTransform.offsetMin = new Vector2(left, -(top + 21));
                    headline.rectTransform.offsetMax = new Vector2(-right, -top);
                    if (tagged) Tag(parent, "Ad", new Vector2(0, 1), new Vector2(left, -(top + 22)));
                    var advertiser = Label(parent, $"{ad.Advertiser} · {Rating}", 12, colors.Gray, FontStyle.Normal, TextAnchor.MiddleLeft);
                    advertiser.rectTransform.anchorMin = new Vector2(0, 1);
                    advertiser.rectTransform.anchorMax = Vector2.one;
                    advertiser.rectTransform.offsetMin = new Vector2(tagged ? left + 32 : left, -(top + 40));
                    advertiser.rectTransform.offsetMax = new Vector2(-right, -(top + 22));
                }
            }
        });

        public void HideBanner() => EditorThread.Run(() => {
            if (banner) Object.Destroy(banner);
            banner = null;
        });

        public void ShowMRec(Type mediation, AdMRecSettings settings) => EditorThread.Run(() => {
            if (mRec) Object.Destroy(mRec);
            colors = Theme();
            mRec = MRec(new Content(mediation, AdFormat.MRec), settings.Position);

            // The picture over the top part, the Ad tag and the AdChoices flush on its corners; under it the logo, the headline over the Ad tag and the advertiser,
            // and the Install pill across the foot, the logo, the text and the pill on the same 12 point edges.
            static GameObject MRec(Content ad, AdScreenPosition position) {
                var box = Slot("MRec Placeholder", new Vector2(300, MRecPoints), false, position);
                box.GetComponent<Image>().enabled = false;
                box.GetChild(0).GetComponent<Image>().enabled = false;
                var surface = EditorNativeSurface.Create(box, new NativeLayoutInput {
                    Form = NativeForm.InFeed, Width = 300, Height = 250, MediaAspect = 16d / 9,
                    IconAspect = ad.Icon ? 1 : 0, Headline = Headline, Advertiser = ad.Advertiser, Body = ad.Body, Action = Install
                });
                surface.Icon = ad.Icon; surface.Surface = colors.Surface; surface.Ink = colors.Ink; surface.Gray = colors.Gray; surface.Primary = colors.Primary;
                EditorNativeSurface.Set((RectTransform)surface.transform, new(0, 0, 300, 250)); surface.Apply();
                surface.Click = () => EditorAdPage.Open(ad.Url);
                return box.root.gameObject;
            }
        });

        public void HideMRec() => EditorThread.Run(() => {
            if (mRec) Object.Destroy(mRec);
            mRec = null;
        });

        // A layer shared by the rewarded pill and end card.
        private static RectTransform Group(Transform parent) {
            var group = new GameObject("Group", typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(parent, false);
            Stretch(group);
            return group;
        }

        private static EditorNativeSurface NativeFace(RectTransform root, Content ad, NativeForm form) {
            var surface = EditorNativeSurface.Create(root, new NativeLayoutInput {
                Form = form, Control = NativeControl.Close, MediaAspect = 16d / 9, IconAspect = ad.Icon ? 1 : 0,
                Headline = Headline, Advertiser = ad.Advertiser, Body = ad.Body, Action = Install
            });
            surface.Icon = ad.Icon; surface.Surface = colors.Surface; surface.Ink = colors.Ink; surface.Gray = colors.Gray; surface.Primary = colors.Primary;
            surface.Click = () => EditorAdPage.Open(ad.Url);
            var pixels = root.GetComponent<Canvas>().scaleFactor;
            Responsive(root, _ => {
                var input = surface.Input;
                input.Width = root.rect.width; input.Height = root.rect.height;
                input.InsetLeft = Screen.safeArea.xMin / pixels; input.InsetRight = (Screen.width - Screen.safeArea.xMax) / pixels;
                input.InsetTop = (Screen.height - Screen.safeArea.yMax) / pixels; input.InsetBottom = Screen.safeArea.yMin / pixels;
                EditorNativeSurface.Set((RectTransform)surface.transform, new(0, 0, input.Width, input.Height));
                surface.Apply();
            });
            return surface;
        }

        // Lays parts out from the parent's size in device points, now and each time it changes.
        private static void Responsive(Transform parent, Action<Vector2> layout) {
            var watcher = new GameObject("Responsive", typeof(RectTransform), typeof(EditorResized)).GetComponent<EditorResized>();
            var rect    = (RectTransform) watcher.transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            watcher.Resized = layout;
            watcher.Check();
        }

        // The box a banner or an MRec is drawn in: the given device points at its place in the safe area, or as wide as the safe area; its opaque surface fills the slot.
        private static RectTransform Slot(string name, Vector2 points, bool fullWidth, AdScreenPosition position) {
            var root   = Canvas(name, AdsEditorLayers.OverGame);
            var area   = SafeArea(root.transform);
            var box    = Box(area, colors.Surface);
            var rect   = box.rectTransform;
            var anchor = Anchor(position);
            rect.anchorMin        = fullWidth ? new Vector2(0, anchor.y) : anchor;
            rect.anchorMax        = fullWidth ? new Vector2(1, anchor.y) : anchor;
            rect.pivot            = anchor;
            rect.sizeDelta        = new Vector2(fullWidth ? 0 : points.x, points.y);
            rect.anchoredPosition = Vector2.zero;
            box.raycastTarget     = true;
            root.GetComponent<EditorPlaceholderInput>().BlockingRect = rect;
            var inner = Box(rect, colors.Surface).rectTransform;
            Stretch(inner);

            return rect;

            static Vector2 Anchor(AdScreenPosition position) {
                switch (position) {
                    case AdScreenPosition.TopLeft:     return new Vector2(0, 1);
                    case AdScreenPosition.Top:         return new Vector2(.5f, 1);
                    case AdScreenPosition.TopRight:    return new Vector2(1, 1);
                    case AdScreenPosition.Center:      return new Vector2(.5f, .5f);
                    case AdScreenPosition.BottomLeft:  return new Vector2(0, 0);
                    case AdScreenPosition.Bottom:      return new Vector2(.5f, 0);
                    case AdScreenPosition.BottomRight: return new Vector2(1, 0);
                    default:                           throw new ArgumentOutOfRangeException(nameof(position), position, null);
                }
            }
        }

        // The icon on a white rounded tile, as the pack's native ads lay one, so a transparent icon stays clear on a dark page, a hairline round the tile so
        // its rounding reads where the icon's own ground is the page's color. The icon sits inside the tile's corners rather than clipped to them, which keeps
        // the tile's edge smooth; a clipped one is for an icon drawn to its edges, as a launcher's is: the game's own, without the hairline.
        // With no icon, a neutral vector mark.
        private static RectTransform Icon(Transform parent, Texture icon, string name, Vector2 anchor, Vector2 position, float size, float corner, bool clip = false) {
            var tile = Box(parent, Color.white, corner);
            Place(tile.rectTransform, anchor, position, new Vector2(size, size));
            if (clip) tile.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (icon) {
                var image = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(tile.transform, false);
                image.texture       = icon;
                image.raycastTarget = false;
                Stretch(image.rectTransform, clip ? 0 : corner * .3f);
            } else {
                tile.color = colors.Line;
                var mark = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorNativePlaceholderIconGraphic)).GetComponent<EditorNativePlaceholderIconGraphic>();
                mark.transform.SetParent(tile.transform, false); mark.color = colors.Gray; mark.raycastTarget = false; Stretch(mark.rectTransform);

            }

            if (!clip) {
                var edge = Box(tile.transform, iconEdge);
                edge.sprite = EditorShapes.RoundedRing(Mathf.Max(1, Mathf.RoundToInt(corner * Points())), Mathf.Max(1, Mathf.RoundToInt(.5f * Points())));
                edge.type   = Image.Type.Sliced;
                edge.pixelsPerUnitMultiplier = Points();
                Stretch(edge.rectTransform);
            }

            return tile.rectTransform;
        }

        // A gray tag with white bold text, one size on every format: four corners round on iOS, square on other targets, as the AdChoices chip's.
        private static void Tag(Transform parent, string text, Vector2 anchor, Vector2 position) {
            var image = Box(parent, tag, MarkCorner);
            var box = image.rectTransform;
            Place(box, anchor, position, new Vector2(text.Length * 7 + 12, 18));
            Stretch(Label(box, text, 11, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter).rectTransform);
        }

        // The AdChoices mark, 15 points square: its glyph on a light chip, round on iOS and square on other targets, as the Ad tag's.
        private static void AdChoices(Transform parent, Vector2 anchor, Vector2 position) {
            var chip = Box(parent, adChoicesChip, MarkCorner).rectTransform;
            Place(chip, anchor, position, new Vector2(15, 15));
            var glyph = new GameObject("AdChoices", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorAdChoicesGraphic)).GetComponent<EditorAdChoicesGraphic>();
            glyph.transform.SetParent(chip, false);
            glyph.raycastTarget = false;
            Stretch(glyph.rectTransform);
        }

        private static RectTransform Cta(Transform parent, float points, string label, Color fill, Color color, float corner, string url) {
            var button = Box(parent, fill, corner);
            button.raycastTarget = true;
            Opens(button.gameObject.AddComponent<Button>(), url);
            var text = Label(button.transform, label, points, color, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button.rectTransform;

            // A press on the call to action opens the site, as a real ad's opens its store or page; the ad stays up.
            static void Opens(Button button, string url) {
                if (!string.IsNullOrEmpty(url)) button.onClick.AddListener(() => EditorAdPage.Open(url));
            }
        }

        // The close in the safe area's top right corner, as AdMob places it, colored as every format's close disc over the given backdrop.

        private static string FormatName(AdFormat format) {
            switch (format) {
                case AdFormat.RewardedInterstitial: return "Rewarded Interstitial";
                case AdFormat.AppOpen:              return "App Open";
                default:                            return format.ToString();
            }
        }

        private static GameObject Canvas(string name, int sortingOrder, bool fullScreen = false) {
            var root   = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            // Laid out in device points: text, glyphs and sprites rasterize at the screen's own pixels.
            canvas.scaleFactor  = Points();
            var input = root.AddComponent<EditorPlaceholderInput>();
            if (fullScreen) input.BlockingRect = (RectTransform)root.transform;
            Object.DontDestroyOnLoad(root);
            return root;
        }

        // The device's safe area, which the Device Simulator sets and the Game view leaves as the whole screen.
        private static RectTransform SafeArea(Transform parent) {
            var area = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(parent, false);
            var safe = Screen.safeArea;
            area.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            area.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            area.offsetMin = area.offsetMax = Vector2.zero;
            return area;
        }

        private static Image Box(Transform parent, Color color, float corner = 0) {
            var image = new GameObject("Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color         = color;
            image.raycastTarget = false;
            if (corner > 0) {
                image.sprite = EditorShapes.Rounded(Mathf.Max(1, Mathf.RoundToInt(corner * Points())));
                image.type   = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = Points();
            }

            return image;
        }

        private static Text Label(Transform parent, string text, float points, Color color, FontStyle style, TextAnchor alignment) {
            var label = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font               = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize           = Mathf.RoundToInt(points);
            label.fontStyle          = style;
            label.alignment          = alignment;
            label.color              = color;
            label.text               = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow   = VerticalWrapMode.Truncate;
            label.raycastTarget      = false;
            return label;
        }

        // At the anchor, its pivot there too, offset and sized in device points.
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size) {
            rect.anchorMin        = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta        = size;
        }

        // Across the parent, the sides in device points from its edges; at its bottom with the given height, at its top when asked,
        // or between the two offsets when stretched.
        private static void Span(RectTransform rect, float left, float right, float bottom, float height, bool stretched = false, bool atTop = false) {
            if (stretched) {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(left, bottom);
                rect.offsetMax = new Vector2(-right, -height);
                return;
            }

            var y = atTop ? 1 : 0;
            rect.anchorMin        = new Vector2(0, y);
            rect.anchorMax        = new Vector2(1, y);
            rect.pivot            = new Vector2(.5f, y);
            rect.sizeDelta        = new Vector2(-(left + right), height);
            rect.anchoredPosition = new Vector2((left - right) / 2, atTop ? -bottom : bottom);
        }

        private static void Stretch(RectTransform rect, float inset = 0) {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;
        }

        private static Palette Theme() {
            return EditorGUIUtility.isProSkin ? dark : light;
        }

        // Black at the given alpha as a phone blends it, in gamma: a project in linear space blends a translucent black lighter, so the alpha rises to match.
        private static Color Shade(float alpha) {
            return new Color(0, 0, 0, QualitySettings.activeColorSpace is ColorSpace.Linear ? 1 - Mathf.Pow(1 - alpha, 2.2f) : alpha);
        }

        /// <summary>The Editor theme's surface, the panels' own: what the half-screen cover shows.</summary>
        internal static Color SurfaceColor => Theme().Surface;

        // Pixels per device point, as on a phone 360 points across, the most common width: the Game view's dpi is the monitor's,
        // which would draw a phone-sized view's placeholders a third of their size.
        internal static float Points() {
            return Mathf.Min(Screen.width, Screen.height) / 360f;
        }

        private sealed class Palette {
            public Color Page, Surface, Ink, Gray, Line, Primary, OnPrimary;
        }

        // What a placeholder fills its ad with: the mediation as the advertiser, with the icon its pack ships, and a pitch naming the format.
        private readonly struct Content {
            public readonly AdFormat  Format;
            public readonly string    Advertiser;
            public readonly Texture2D Icon;
            public readonly string    Body;
            public readonly Color     From;
            public readonly Color     To;
            // Where its call to action leads: the mediation's own site, as a real ad leads to its advertiser's.
            public readonly string    Url;

            public Content(Type mediation, AdFormat format) {
                Format     = format;
                Advertiser = AdMediationNames.Of(mediation);
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(mediation.Assembly);
                Icon = package != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(package.assetPath + IconPath) : null;
                Body = $"This {FormatName(format)} test ad stands in for {Advertiser}'s. On a device, the real ad shows here.";
                (From, To) = Brand(Advertiser);
                Url        = Site(Advertiser);

                static string Site(string advertiser) {
                    switch (advertiser) {
                        case "AdMob":     return "https://admob.google.com/home/";
                        case "MAX":       return "https://www.applovin.com/en/monetization";
                        case "LevelPlay": return "https://unity.com/products/levelplay";
                        default:          return null;
                    }
                }

                // The mediations' brand colors, darkest first, so their ads tell apart at a glance; a slate for any other.
                static (Color, Color) Brand(string advertiser) {
                    switch (advertiser) {
                        case "AdMob":     return (new Color(.09f, .28f, .66f), new Color(.26f, .52f, .96f));
                        case "MAX":       return (new Color(.03f, .1f, .22f), new Color(0, .6f, .72f));
                        case "LevelPlay": return (new Color(.12f, .09f, .25f), new Color(.47f, .33f, .95f));
                        default:          return (new Color(.16f, .18f, .24f), new Color(.36f, .4f, .52f));
                    }
                }
            }

        }
    }

    /// <summary>
    /// A full-screen placeholder's close: for a rewarding format, five seconds counted down in real time, as the game is paused under it, on the reward pill, then the end card; for an app open ad, its close held two seconds behind a spinner, as AdMob may hold it; for the others, the close at once.<br/>
    /// Only a format with its reward label rewards.
    /// </summary>
    internal sealed class EditorFullScreenPlaceholder : MonoBehaviour {
        internal EditorMediaGraphic Video;
        internal EditorVideoGlyphGraphic Sound;
        private AudioSource audioSource;
        private AudioClip audioClip;
        private bool muted, audioPaused, audioEnded;
        private IAdShowListener listener;
        private Button button;
        private Text count, reward;
        private GameObject cross, endCard, waiting;
        private RectTransform progress;
        private RawImage pageCopy;
        private Texture2D ownedPageCopy;
        private bool copying;
        private float seconds, startAt, pausedAt;
        private int shownSecond = int.MinValue;
        private bool paused, pausedByPage, closed, rewarded;

        // Capture the page before the end card appears.
        private const float CopyLead = .25f;
        // Downsample in device points, then blur by about four points.
        private const float CopyPixelPoints = 1.5f;
        private const int BlurPasses   = 3;
        private const int BlurRadius   = 2;

        public void Begin(IAdShowListener listener, float closeAfter, Button close, Text count, GameObject cross, Text reward,
                RectTransform progress, GameObject endCard, GameObject waiting = null, RawImage pageCopy = null) {
            this.listener = listener; button = close; this.count = count; this.cross = cross; this.reward = reward;
            this.progress = progress; this.endCard = endCard; this.waiting = waiting; this.pageCopy = pageCopy;
            if (Video) {
                audioClip = Music();
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.loop = true;
                audioSource.spatialBlend = 0;
                audioSource.volume = .7f;
                audioSource.ignoreListenerPause = audioSource.ignoreListenerVolume = false;
                audioSource.clip = audioClip;
                audioSource.mute = EditorUtility.audioMasterMute;
                audioSource.Play();
            }
            seconds = closeAfter; startAt = Time.realtimeSinceStartup; button.onClick.AddListener(Close); Update();

            // Original two-second phrase; soft attacks and releases also join the loop at zero.
            static AudioClip Music() {
                const int Rate = 44100;
                const float Beat = .25f;
                var notes = new[] { 523.251f, 659.255f, 783.991f, 659.255f, 880f, 783.991f, 587.33f, 659.255f };
                var pcm = new float[Rate * 2];
                for (var i = 0; i < pcm.Length; ++i) {
                    var t = i / (float)Rate;
                    var step = (int)(t / Beat);
                    var noteTime = t - step * Beat;
                    var noteFade = Mathf.SmoothStep(0, 1, Mathf.Min(noteTime, Beat - noteTime) / .025f);
                    var phase = 2 * Mathf.PI * notes[step] * noteTime;
                    var melody = (.12f * Mathf.Sin(phase) + .02f * Mathf.Sin(2 * phase)) * noteFade;
                    var bassTime = t % .5f;
                    var bassFade = Mathf.SmoothStep(0, 1, Mathf.Min(bassTime, .5f - bassTime) / .035f);
                    var bass = .055f * Mathf.Sin(2 * Mathf.PI * (step < 4 ? 130.813f : 195.998f) * bassTime) * bassFade;
                    var loopFade = Mathf.SmoothStep(0, 1, Mathf.Min(t, (pcm.Length - 1 - i) / (float)Rate) / .035f);
                    pcm[i] = (melody + bass) * loopFade;
                }
                var clip = AudioClip.Create("Editor ad music", pcm.Length, 1, Rate, false);
                clip.hideFlags = HideFlags.HideAndDontSave;
                clip.SetData(pcm, 0);
                return clip;
            }
        }
        internal bool TogglePause() {
            var now = Time.realtimeSinceStartup;
            if (!paused && now - startAt >= seconds) return false;
            Pause(!paused); Update(); return paused;
        }
        private void Pause(bool value) {
            var now = Time.realtimeSinceStartup;
            if (value) pausedAt = now; else startAt += now - pausedAt;
            paused = value;
        }
        internal void ToggleSound() {
            muted = !muted;
            UpdateAudio(audioEnded);
        }
        private void UpdateAudio(bool done) {
            if (!audioSource) return;
            audioSource.mute = muted || EditorUtility.audioMasterMute;
            var silent = audioSource.mute || AudioListener.volume <= 0;
            if (Sound && Sound.muted != silent) {
                Sound.muted = silent;
                Sound.SetVerticesDirty();
            }
            if (done) {
                if (!audioEnded) audioSource.Stop();
                audioEnded = true;
            } else if (!audioEnded && paused != audioPaused) {
                if (paused) audioSource.Pause(); else audioSource.UnPause();
                audioPaused = paused;
            }
        }
        private void Update() {
            if (listener is null || closed) return;
            // The ad waits under its own page. A video the player paused stays paused after it.
            if (EditorAdPage.IsOpen ? !paused : pausedByPage) {
                pausedByPage = EditorAdPage.IsOpen;
                Pause(pausedByPage);
            }
            var left = seconds - ((paused ? pausedAt : Time.realtimeSinceStartup) - startAt);
            var done = left <= 0; button.interactable = done;
            UpdateAudio(done);
            if (Video) Video.SetPlaybackTime(Mathf.Clamp(seconds - left, 0, seconds));
            var second = done ? 0 : Mathf.CeilToInt(left);
            if (second != shownSecond) {
                shownSecond = second;
                if (count) count.text = done ? "" : second.ToString();
                if (reward) reward.text = done ? "Reward granted" : second is 1 ? "Reward in 1 second" : $"Reward in {second} seconds";
            }
            if (cross) cross.SetActive(done);
            if (progress) progress.anchorMax = new(seconds > 0 ? Mathf.Clamp01(1 - left / seconds) : 1, 1);
            if (endCard) endCard.SetActive(done);
            if (waiting) waiting.SetActive(!done);
            if (done && reward && !rewarded) {
                rewarded = true; listener.OnRewarded();
            }
            if (pageCopy && !copying && left <= CopyLead) {
                copying = true;
                StartCoroutine(CopyPage(this));
            }

            // Batchmode has no end-of-frame yield; its fallback is the veil.
            static IEnumerator CopyPage(EditorFullScreenPlaceholder context) {
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                Texture2D copy;
                try {
                    copy = Blurred(shot);
                } finally {
                    Destroy(shot);
                }
                if (!context.pageCopy) {
                    Destroy(copy);
                    yield break;
                }

                context.ReleaseCopy();
                context.ownedPageCopy = copy;
                context.pageCopy.texture = copy;
                context.pageCopy.enabled = true;

                static Texture2D Blurred(Texture2D shot) {
                    var scale  = Mathf.Min(1, 1 / (CopyPixelPoints * EditorPlaceholdersUI.Points()));
                    var width  = Mathf.Max(1, Mathf.RoundToInt(shot.width * scale));
                    var height = Mathf.Max(1, Mathf.RoundToInt(shot.height * scale));
                    var source = shot.GetPixels();
                    var pixels = new Color[width * height];
                    // Each small pixel the mean of the block it covers.
                    for (var y = 0; y < height; ++y) {
                        var fromY = y * shot.height / height;
                        var toY   = Mathf.Max(fromY + 1, (y + 1) * shot.height / height);
                        for (var x = 0; x < width; ++x) {
                            var fromX = x * shot.width / width;
                            var toX   = Mathf.Max(fromX + 1, (x + 1) * shot.width / width);
                            var sum   = Color.clear;
                            for (var sy = fromY; sy < toY; ++sy) {
                                for (var sx = fromX; sx < toX; ++sx) sum += source[sy * shot.width + sx];
                            }

                            pixels[y * width + x] = sum / ((toX - fromX) * (toY - fromY));
                        }
                    }

                    var scratch = new Color[pixels.Length];
                    for (var pass = 0; pass < BlurPasses; ++pass) {
                        BoxBlur(pixels, scratch, width, height, 1, width);
                        BoxBlur(scratch, pixels, height, width, width, 1);
                    }

                    var copy = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                    copy.SetPixels(pixels);
                    copy.Apply();
                    return copy;
                }
            }
        }

        // One pass along each line: the mean of the pixels within the radius, the edge pixel standing in past the ends.
        private static void BoxBlur(Color[] from, Color[] to, int length, int lines, int step, int lineStep) {
            for (var line = 0; line < lines; ++line) {
                var start = line * lineStep;
                for (var i = 0; i < length; ++i) {
                    var sum = Color.clear;
                    for (var k = -BlurRadius; k <= BlurRadius; ++k) sum += from[start + Mathf.Clamp(i + k, 0, length - 1) * step];
                    to[start + i * step] = sum / (2 * BlurRadius + 1);
                }
            }
        }

        internal void Close() {
            if (closed || listener is null) return;
            closed = true;
            ReleaseAudio();
            Destroy(gameObject); listener.OnClosed();
        }
        private void ReleaseAudio() {
            if (audioSource) {
                audioSource.Stop();
                audioSource.clip = null;
                Destroy(audioSource);
            }
            if (audioClip) Destroy(audioClip);
            audioSource = null;
            audioClip = null;
        }
        private void ReleaseCopy() {
            if (ownedPageCopy) Destroy(ownedPageCopy);
            ownedPageCopy = null;
        }

        private void OnDestroy() {
            ReleaseAudio();
            ReleaseCopy();
            if (closed || listener is null) return;
            closed = true; listener.OnClosed();
        }
    }
}