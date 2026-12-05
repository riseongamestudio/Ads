using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads.Platforms.Editor {
    /// <summary>UI Toolkit test ads, sized in device points and colored by the Editor skin.</summary>
    internal sealed class EditorPlaceholdersUI : IEditorPlaceholders {
        private GameObject banner;
        private GameObject mRec;
        internal static Color SurfaceColor => AdsToolkitView.Surface;

        internal static float Points() {
            return Mathf.Min(Screen.width, Screen.height) / 360f;
        }

        public float BannerHeight(AdBannerSettings settings) {
            var scale = Points();
            return Mathf.Round((settings.Adaptive ? AnchoredAdaptiveHeight(Mathf.FloorToInt(Screen.safeArea.width / scale), Screen.height / scale) : 50) * scale);

            // Google play-services-ads-api 25.5.0: AdSize -> internal.util.client.zzf.zzk (javap).
            // https://developers.google.com/admob/unity/banner/anchored-adaptive
            // MAX documents the same 50-point minimum and 15% cap; use Google's 90-point cap for both targets.
            // https://support.applovin.com/en/max/unity/ad-formats/banner-and-mrec-ads
            static float AnchoredAdaptiveHeight(int width, float screenHeight) {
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
        }

        public void ShowBanner(Type mediation, AdBannerSettings settings) {
            EditorThread.Run(() => {
                if (banner) Object.Destroy(banner);
                var view = AdsToolkitView.Create("Banner Placeholder", AdsEditorLayers.OverGame);
                banner = view.gameObject;
                var slot = Slot(view, "banner-slot", settings.Position, settings.Adaptive ? Screen.safeArea.width / Points() : 320, BannerHeight(settings) / Points());
                var ad = new Content(mediation, AdFormat.Banner);
                slot.style.flexDirection = FlexDirection.Row;
                slot.style.alignItems = Align.Center;
                Icon(slot, ad, 36);
                var lines = AdsToolkit.Box(slot, "app-lines", Color.clear);
                lines.style.flexGrow = 1;
                lines.style.flexShrink = 1;
                AdsToolkit.Text(lines, "Test Ad", 14);
                AdsToolkit.Text(lines, $"Ad · {ad.advertiser}", 11);
                var cta = Install(slot, ad);
                cta.style.width = 88;
                cta.style.minHeight = 32;
                cta.style.marginRight = 12;
                Marks(slot, false);
            });
        }

        public void HideBanner() {
            EditorThread.Run(() => {
                if (banner) Object.Destroy(banner);
                banner = null;
            });
        }

        public void ShowMRec(Type mediation, AdMRecSettings settings) {
            EditorThread.Run(() => {
                if (mRec) Object.Destroy(mRec);
                var view = AdsToolkitView.Create("MRec Placeholder", AdsEditorLayers.OverGame);
                mRec = view.gameObject;
                var slot = Slot(view, "mrec-slot", settings.Position, 300, 250);
                var ad = new Content(mediation, AdFormat.MRec);
                Media(slot, ad).style.height = 135;
                var row = AdsToolkit.Box(slot, "app", Color.clear);
                row.style.flexDirection = FlexDirection.Row;
                Icon(row, ad, 40);
                AdsToolkit.Text(row, $"Test Ad\n{ad.advertiser} · 4.8", 14);
                Install(slot, ad);
            });
        }

        public void HideMRec() {
            EditorThread.Run(() => {
                if (mRec) Object.Destroy(mRec);
                mRec = null;
            });
        }

        public void ShowFullScreen(Type mediation, AdFormat format, IAdShowListener listener) {
            EditorThread.Run(() => {
                var view = AdsToolkitView.Create("Ad Placeholder", AdsEditorLayers.FullScreenAd);
                var backdrop = AdsToolkit.Box(view.Document.rootVisualElement, "backdrop", format is AdFormat.AppOpen ? new Color(0, 0, 0, .72f) : SurfaceColor);
                AdsToolkit.Fill(backdrop);
                backdrop.pickingMode = PickingMode.Position;
                backdrop.SendToBack();
                var area = view.Area;
                var ad = new Content(mediation, format);
                var holder = view.gameObject.AddComponent<EditorFullScreenPlaceholder>();
                var rewarded = format is AdFormat.Rewarded or AdFormat.RewardedInterstitial;
                var appOpen = format is AdFormat.AppOpen;
                var page = AdsToolkit.Box(area, "page", SurfaceColor);
                AdsToolkit.Fill(page, 12);
                page.style.paddingTop = 48;
                var scroll = new ScrollView { name = "ad-content", verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
                scroll.style.flexGrow = 1;
                page.Add(scroll);
                var content = AdsToolkit.Box(scroll, "creative-layout", Color.clear);
                content.style.width = Length.Percent(100);
                var media = Media(content, ad);
                media.style.flexShrink = 0;
                var details = AdsToolkit.Box(content, "details", Color.clear);
                details.style.flexGrow = 1;
                details.style.flexShrink = 1;
                details.style.flexBasis = 0;
                details.style.minWidth = 0;
                details.style.alignItems = Align.Center;
                details.style.justifyContent = Justify.Center;
                details.style.paddingLeft = details.style.paddingRight = 16;
                Icon(details, ad, 64);
                if (rewarded) AdsToolkit.Text(details, "4.8 ★ · 10M+ downloads · Everyone", 12);
                AdsToolkit.Text(details, "Test Ad", 24);
                AdsToolkit.Text(details, $"{ad.advertiser} · ★★★★★ 4.8", 14);
                AdsToolkit.Text(details, $"This {FormatName(format)} test ad stands in for {ad.advertiser}'s. On a device, the real ad shows here.", 14);
                var install = Install(page, ad);
                install.style.minHeight = 48;
                install.style.marginLeft = install.style.marginRight = 16;
                content.RegisterCallback<GeometryChangedEvent>(_ => {
                    var wide = area.resolvedStyle.width > area.resolvedStyle.height;
                    content.style.flexDirection = wide ? FlexDirection.Row : FlexDirection.Column;
                    media.style.width = wide ? Length.Percent(54) : Length.Percent(100);
                    media.style.height = wide ? Mathf.Max(120, area.resolvedStyle.height - 140) : Mathf.Max(120, Mathf.Min(area.resolvedStyle.height * .45f, 340));
                });
                var close = AdsToolkit.Button(area, "close", appOpen ? $"{Application.productName} · Continue to app" : "×", holder.Close);
                close.style.position = Position.Absolute;
                close.style.top = 8;
                close.style.right = 12;
                close.style.minWidth = 40;
                close.style.minHeight = 40;
                close.style.backgroundColor = AdsToolkitView.IsDark ? new Color(.26f, .26f, .27f) : new Color(.92f, .92f, .92f);
                close.style.color = AdsToolkitView.Ink;
                var endCard = AdsToolkit.Box(area, "end-card", Color.clear);
                AdsToolkit.Fill(endCard);
                endCard.style.alignItems = Align.Center;
                endCard.style.justifyContent = Justify.Center;
                endCard.pickingMode = PickingMode.Position;
                var pageCopy = new Image { name = "page-copy", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
                AdsToolkit.Fill(pageCopy);
                pageCopy.style.display = DisplayStyle.None;
                endCard.Add(pageCopy);
                var veil = AdsToolkit.Box(endCard, "veil", new Color(0, 0, 0, .6f));
                AdsToolkit.Fill(veil);
                var card = AdsToolkit.Box(endCard, "card", SurfaceColor, 28);
                card.style.width = 296;
                card.style.maxHeight = Length.Percent(95);
                card.style.alignItems = Align.Center;
                card.style.paddingTop = card.style.paddingBottom = 24;
                Icon(card, ad, 104);
                AdsToolkit.Text(card, "Test Ad", 28);
                Install(card, ad).style.width = 248;
                Marks(card);
                endCard.style.display = DisplayStyle.None;
                close.BringToFront();
                if (rewarded) {
                    var controls = AdsToolkit.Box(media, "video-controls", new Color(0, 0, 0, .3f));
                    controls.style.position = Position.Absolute;
                    controls.style.bottom = controls.style.left = 0;
                    controls.style.flexDirection = FlexDirection.Row;
                    Button pause = null;
                    pause = AdsToolkit.Button(controls, "pause", "Ⅱ", () => pause.text = holder.TogglePause() ? "▶" : "Ⅱ");
                    Button sound = null;
                    var muted = false;
                    sound = AdsToolkit.Button(controls, "sound", "Sound", () => { muted = !muted; sound.text = muted ? "Muted" : "Sound"; });
                    foreach (var control in new[] { pause, sound }) {
                        control.style.backgroundColor = Color.clear;
                        control.style.marginLeft = control.style.marginRight = control.style.marginTop = control.style.marginBottom = 0;
                        control.style.minHeight = 40;
                    }
                    pause.style.width = 36;
                    sound.style.width = 56;
                }
                holder.Begin(listener, rewarded ? 5 : appOpen ? 2 : 0, close, rewarded, endCard, pageCopy);
                listener.OnDisplayed();
            });
        }

        private static VisualElement Slot(AdsToolkitView view, string name, AdScreenPosition position, float width, float height) {
            var slot = AdsToolkit.Box(view.Area, name, SurfaceColor);
            slot.pickingMode = PickingMode.Position;
            slot.style.position = Position.Absolute;
            slot.style.width = width;
            slot.style.height = height;
            slot.style.overflow = Overflow.Hidden;
            Place(slot, view.Area, position, width, height);
            view.Area.RegisterCallback<GeometryChangedEvent>(_ => Place(slot, view.Area, position, width, height));
            return slot;

            static void Place(VisualElement slot, VisualElement area, AdScreenPosition position, float width, float height) {
                var size = area.contentRect.size;
                var x = position is AdScreenPosition.TopLeft or AdScreenPosition.BottomLeft ? 0
                      : position is AdScreenPosition.TopRight or AdScreenPosition.BottomRight ? size.x - width : (size.x - width) / 2;
                var y = position is AdScreenPosition.Top or AdScreenPosition.TopLeft or AdScreenPosition.TopRight ? 0
                      : position is AdScreenPosition.Center ? (size.y - height) / 2 : size.y - height;
                slot.style.left = x;
                slot.style.top = y;
            }
        }

        private static Button Install(VisualElement parent, Content ad) {
            var button = AdsToolkit.Button(parent, "install", "Install", () => {
                if (!string.IsNullOrEmpty(ad.url)) Application.OpenURL(ad.url);
            });
            button.style.marginTop = button.style.marginBottom = 8;
            return button;
        }

        private static void Icon(VisualElement parent, Content ad, float size) {
            var tile = AdsToolkit.Box(parent, "icon", Color.white, size * .22f);
            tile.style.width = tile.style.height = size;
            tile.style.flexShrink = 0;
            tile.style.marginLeft = tile.style.marginRight = 12;
            tile.style.marginTop = tile.style.marginBottom = 8;
            if (ad.icon) {
                var image = new Image { image = ad.icon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                AdsToolkit.Fill(image, size * .06f);
                tile.Add(image);
            } else {
                var initial = AdsToolkit.Text(tile, ad.advertiser.Substring(0, 1), size / 2);
                AdsToolkit.Fill(initial);
                initial.style.color = Color.gray;
                initial.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
        }

        private static VisualElement Media(VisualElement parent, Content ad) {
            var media = AdsToolkit.Box(parent, "media", ad.from);
            media.style.alignItems = Align.Center;
            media.style.justifyContent = Justify.Center;
            media.generateVisualContent += context => {
                var size = media.contentRect.size;
                var mesh = context.Allocate(4, 6);
                mesh.SetNextVertex(new Vertex { position = new Vector3(0, 0, Vertex.nearZ), tint = ad.from });
                mesh.SetNextVertex(new Vertex { position = new Vector3(size.x, 0, Vertex.nearZ), tint = ad.to });
                mesh.SetNextVertex(new Vertex { position = new Vector3(size.x, size.y, Vertex.nearZ), tint = ad.to });
                mesh.SetNextVertex(new Vertex { position = new Vector3(0, size.y, Vertex.nearZ), tint = ad.from });
                foreach (var index in new ushort[] { 0, 1, 2, 2, 3, 0 }) mesh.SetNextIndex(index);
            };
            AdsToolkit.Text(media, FormatName(ad.format), 28).style.color = Color.white;
            AdsToolkit.Text(media, "Test ad", 14).style.color = Color.white;
            Marks(media);
            return media;
        }

        private static void Marks(VisualElement parent, bool tagged = true) {
            var tag = AdsToolkit.Text(parent, "Ad", 11);
            tag.style.display = tagged ? DisplayStyle.Flex : DisplayStyle.None;
            tag.style.position = Position.Absolute;
            tag.style.top = tag.style.left = 0;
            tag.style.backgroundColor = new Color(.373f, .388f, .408f);
            tag.style.color = Color.white;
            tag.style.paddingLeft = tag.style.paddingRight = 4;
            var choices = AdsToolkit.Text(parent, "▷", 11);
            choices.style.position = Position.Absolute;
            choices.style.top = choices.style.right = 0;
            choices.style.backgroundColor = new Color(.918f, .918f, .918f);
            choices.style.color = Color.gray;
            var corner = EditorUserBuildSettings.activeBuildTarget is BuildTarget.iOS ? 4 : 0;
            AdsToolkit.Round(tag, corner);
            AdsToolkit.Round(choices, corner);
        }

        private static string FormatName(AdFormat format) {
            return format switch {
                AdFormat.RewardedInterstitial => "Rewarded Interstitial",
                AdFormat.AppOpen => "App Open",
                _ => format.ToString()
            };
        }

        private readonly struct Content {
            internal readonly AdFormat format;
            internal readonly string advertiser;
            internal readonly Texture2D icon;
            internal readonly string url;
            internal readonly Color from;
            internal readonly Color to;

            internal Content(Type mediation, AdFormat format) {
                this.format = format;
                advertiser = AdMediationNames.Of(mediation);
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(mediation.Assembly);
                icon = package != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(package.assetPath + "/Editor/MediationIcon.png") : null;
                (url, from, to) = advertiser switch {
                    "AdMob" => ("https://admob.google.com/home/", new Color(.09f, .28f, .66f), new Color(.26f, .52f, .96f)),
                    "MAX" => ("https://www.applovin.com/en/monetization", new Color(.03f, .1f, .22f), new Color(0, .6f, .72f)),
                    "LevelPlay" => ("https://unity.com/products/levelplay", new Color(.12f, .09f, .25f), new Color(.47f, .33f, .95f)),
                    _ => (null, new Color(.16f, .18f, .24f), new Color(.36f, .4f, .52f))
                };
            }
        }
    }

    internal sealed class EditorFullScreenPlaceholder : MonoBehaviour {
        private IAdShowListener listener;
        private Button close;
        private VisualElement endCard;
        private Image pageCopy;
        private Texture2D ownedPageCopy;
        private bool copying;
        private const float CopyLead = .25f;
        private const float CopyPixelPoints = 1.5f;
        private const int BlurPasses = 3;
        private const int BlurRadius = 2;
        private bool rewarding;
        private bool paused;
        private bool closed;
        private float seconds;
        private float startAt;
        private float pausedAt;

        internal void Begin(IAdShowListener listener, float seconds, Button close, bool rewarding, VisualElement endCard, Image pageCopy) {
            this.listener = listener;
            this.seconds = seconds;
            this.close = close;
            this.rewarding = rewarding;
            this.endCard = endCard;
            this.pageCopy = pageCopy;
            startAt = Time.realtimeSinceStartup;
            Update();
        }

        internal bool TogglePause() {
            var now = Time.realtimeSinceStartup;
            if (!paused && now - startAt >= seconds) return false;
            if (paused) startAt += now - pausedAt;
            else pausedAt = now;
            paused = !paused;
            Update();
            return paused;
        }

        private void Update() {
            if (close == null) return;
            var left = seconds - ((paused ? pausedAt : Time.realtimeSinceStartup) - startAt);
            var done = left <= 0;
            close.SetEnabled(done);
            if (rewarding && !copying && left <= CopyLead && !Application.isBatchMode) {
                copying = true;
                StartCoroutine(CopyPage(this));
            }
            if (rewarding) {
                close.text = done ? "Reward granted ×" : $"Reward in {Mathf.CeilToInt(left)} seconds";
                if (done) {
                    endCard.style.display = DisplayStyle.Flex;
                    endCard.style.opacity = Mathf.Clamp01(-left / .15f);
                }
            } else if (seconds > 0 && !done) close.text = "Please wait";
            else if (seconds > 0) close.text = $"{Application.productName} · Continue to app";

            static IEnumerator CopyPage(EditorFullScreenPlaceholder context) {
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                Texture2D copy;
                try {
                    copy = Blurred(shot);
                } finally {
                    Destroy(shot);
                }
                if (!context) {
                    Destroy(copy);
                    yield break;
                }

                context.ReleaseCopy();
                context.ownedPageCopy = copy;
                context.pageCopy.image = copy;
                context.pageCopy.style.display = DisplayStyle.Flex;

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

                    // One pass along each line: the mean of the pixels within the radius, the edge pixel standing in past the ends.
                    static void BoxBlur(Color[] from, Color[] to, int length, int lines, int step, int lineStep) {
                        for (var line = 0; line < lines; ++line) {
                            var start = line * lineStep;
                            for (var i = 0; i < length; ++i) {
                                var sum = Color.clear;
                                for (var k = -BlurRadius; k <= BlurRadius; ++k) sum += from[start + Mathf.Clamp(i + k, 0, length - 1) * step];
                                to[start + i * step] = sum / (2 * BlurRadius + 1);
                            }
                        }
                    }
                }
            }
        }

        private void ReleaseCopy() {
            if (ownedPageCopy) Destroy(ownedPageCopy);
            ownedPageCopy = null;
        }

        internal void Close() {
            if (closed || !close.enabledSelf) return;
            closed = true;
            if (rewarding) listener.OnRewarded();
            Destroy(gameObject);
            listener.OnClosed();
        }

        private void OnDestroy() {
            ReleaseCopy();
            if (closed || listener == null) return;
            closed = true;
            listener.OnClosed();
        }
    }
}