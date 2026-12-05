using System;
using RiseOn.Ads.Platforms.Editor;
using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    internal sealed partial class EditorAd : MonoBehaviour {
        private const float SlideDurationSeconds = .3f;
        private const string TestAdClickUrl = "https://admob.google.com/home/";
        private enum Slide { None, In, Out }
        private Action onDismissed, onDisplayed;
        private EditorAdConfig config;
        private CanvasGroup canvasGroup;
        private CanvasScaler canvasScaler;
        private RectTransform panel, closeButton, appBar;
        private EditorNativeSurface surface;
        private Slide slide;
        private float slideElapsed, countdownRemaining;
        private bool slideOutOnClose, dismissed, externalUrlOpening, externalUrlFocusLost;
        private bool closeOnLeft, timerOnLeft, previewPicture = true, previewIcon = true, previewVideo;
        private string headlineSource = "Test Ad", advertiserSource = "AdMob";
        private string bodySource = "This native test ad stands in for AdMob's. On a device, the real ad shows here.";
        private int lastWidth, lastHeight, lastCount = -1;
        private Rect lastSafe;
        internal bool IsLayoutUnrenderable => surface != null && !surface.Result.Renderable;
        internal string LayoutFailure => surface.Result.Reason;

        internal static EditorAd Show(EditorAdConfig config, Action onDismissed) => Show(config, onDismissed, null, false, false);
        internal static EditorAd Show(EditorAdConfig config, Action onDismissed, Action onDisplayed, bool slideIn, bool slideOutOnClose) {
            var root = new GameObject("Native Editor Ad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(EditorAd));
            var ad = root.GetComponent<EditorAd>();
            ad.config = config; ad.onDismissed = onDismissed; ad.onDisplayed = onDisplayed;
            ad.slideOutOnClose = config.Mode == EditorAdMode.Collapsible && slideOutOnClose;
            ad.countdownRemaining = config.Close.Cooldown;
            ad.closeOnLeft = config.Close.CloseSide switch { CloseSide.Left => true, CloseSide.Right => false, _ => UnityEngine.Random.value < .5f };
            ad.timerOnLeft = config.Close.TimerSide switch {
                TimerSide.Left => true, TimerSide.Right => false, TimerSide.SameAsClose => ad.closeOnLeft,
                TimerSide.OppositeOfClose => !ad.closeOnLeft, _ => UnityEngine.Random.value < .5f
            };
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = config.Mode switch { EditorAdMode.FullScreen => EditorSortingOrder.FullScreenAd, EditorAdMode.Collapsible => EditorSortingOrder.HalfScreenAd, _ => EditorSortingOrder.RectAd };
            ad.canvasGroup = root.GetComponent<CanvasGroup>();
            ad.canvasScaler = root.GetComponent<CanvasScaler>(); ad.canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            var panelObject = new GameObject("Panel", typeof(RectTransform)); panelObject.transform.SetParent(root.transform, false);
            ad.panel = panelObject.GetComponent<RectTransform>();
            ad.surface = EditorNativeSurface.Create(ad.panel, new NativeLayoutInput());
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorAd).Assembly);
            ad.surface.Icon = package != null ? UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(package.assetPath + "/Editor/AdMobIcon.png") : null;
            ad.surface.Click = () => ad.TryOpenUrl(TestAdClickUrl, "Native preview click");
            ad.surface.Close = () => ad.Close();
            ad.RefreshResponsiveLayout(true);
            ad.closeButton = ad.surface.Control; ad.appBar = ad.surface.ReturnPill;
            ad.AddAction(ad.surface.Action, ad.surface.Click);
            ad.AddAction(ad.surface.Choices, () => ad.TryOpenUrl("https://support.google.com/My-Ad-Center-Help/answer/12155764", "Native AdChoices preview click"));
            ad.AddAction(ad.closeButton, ad.Close); ad.AddAction(ad.appBar, ad.Close);
            CreateInput(ad);
            if (config.Mode == EditorAdMode.Collapsible && slideIn) ad.BeginSlide(Slide.In);
            return ad;

            static void CreateInput(EditorAd context) {
                context.inputSettings = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>();
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorAd).Assembly);
                context.inputSettings.themeStyleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(package.assetPath + "/Editor/NativeAdPreview.tss");
                if (context.inputSettings.themeStyleSheet == null) throw new InvalidOperationException("Native ad preview theme is missing.");
                context.inputSettings.scaleMode = UnityEngine.UIElements.PanelScaleMode.ConstantPixelSize;
                context.inputSettings.sortingOrder = context.GetComponent<Canvas>().sortingOrder + .5f;
                context.inputDocument = context.gameObject.AddComponent<UnityEngine.UIElements.UIDocument>();
                context.inputDocument.panelSettings = context.inputSettings;
                context.RebuildInput();
            }
        }

        internal void SetPreviewAssets(bool picture, bool icon) { previewPicture = picture; previewIcon = icon; RefreshResponsiveLayout(true); }
        internal void SetPreviewVideo(bool video) { previewVideo = video; RefreshResponsiveLayout(true); }
        internal void SetPreviewText(string headline, string advertiser, string body) {
            headlineSource = headline; advertiserSource = advertiser; bodySource = body; RefreshResponsiveLayout(true);
        }
        internal void SetPosition(Vector2Int position) { config.SetPosition(position); RefreshResponsiveLayout(true); }
        internal void SetVisible(bool visible) { if (!dismissed) gameObject.SetActive(visible); }
        internal void Release() => Finish(false);
        internal void Dismiss(bool slideOut) { if (slideOut && config.Mode == EditorAdMode.Collapsible) StartSlideOut(); else Finish(true); }
        private void Close() {
            if (countdownRemaining > 0) return;
            if (config.Close.RedirectOnClose) { TryOpenUrl(TestAdClickUrl, "Native preview close"); Finish(true); }
            else Dismiss(slideOutOnClose);
        }
        // A ratio under the floors still shows the panel, at the floors, with one warning per ratio: the safe part keeps one mark,
        // and the whole view keeps the size AdMob serves native ads at.
        internal static float ResolveHalfScreenPanelHeight(float ratio) {
            var clamped = float.IsFinite(ratio) ? Mathf.Clamp01(ratio) : .5f;
            float scale = ResolveUIScale(), inset = Screen.safeArea.yMin, asked = Screen.height * clamped + inset;
            float shown = Mathf.Max(asked, Mathf.Ceil((float)NativeLayout.PanelFloor * scale) + inset, Mathf.Ceil((float)NativeLayout.AdMin * scale));
            if (shown > asked && warnedRatio != clamped) {
                warnedRatio = clamped;
                Debug.LogWarning($"Collapsible height ratio {clamped} gives {asked} px, under the floors ({NativeLayout.PanelFloor} dp safe, {NativeLayout.AdMin} dp whole); showing {shown} px");
            }
            return Mathf.Min(Screen.height, shown);
        }
        private static float warnedRatio = float.NaN;
        private static float ResolveUIScale() => Screen.dpi >= 120 ? Screen.dpi / 160f : Mathf.Max(.01f, Mathf.Min(Screen.width, Screen.height) / 360f);

        private void RefreshResponsiveLayout(bool force) {
            if (surface == null) return;
            var count = Mathf.Max(0, Mathf.CeilToInt(countdownRemaining));
            if (!force && lastWidth == Screen.width && lastHeight == Screen.height && lastSafe == Screen.safeArea && lastCount == count) return;
            lastWidth = Screen.width; lastHeight = Screen.height; lastSafe = Screen.safeArea; lastCount = count;
            var scale = ResolveUIScale(); canvasScaler.scaleFactor = scale;
            var input = surface.Input;
            input.Form = config.Mode switch {
                EditorAdMode.RectAd => NativeForm.InFeed, EditorAdMode.Collapsible => NativeForm.Collapsible,
                _ => config.Layout switch { FullScreenLayout.AppOpen => NativeForm.AppOpen, FullScreenLayout.EndCard => NativeForm.EndCard, _ => NativeForm.Interstitial }
            };
            var rectAd = config.Mode == EditorAdMode.RectAd;
            var height = rectAd ? config.SizePx.y : config.Mode == EditorAdMode.Collapsible ? ResolveHalfScreenPanelHeight(config.HeightRatio) : Screen.height;
            var width = rectAd ? config.SizePx.x : Screen.width;
            input.Width = width / scale; input.Height = height / scale;
            input.Headline = headlineSource ?? ""; input.Advertiser = advertiserSource ?? ""; input.Body = bodySource ?? ""; input.Action = "Install";
            input.MediaAspect = previewPicture ? 16d / 9 : 0;
            input.IconAspect = previewIcon && surface.Icon != null ? surface.Icon.width / (double)surface.Icon.height : 0;
            input.Video = previewVideo && previewPicture;
            input.Control = rectAd ? NativeControl.None : count > 0 ? NativeControl.Timer : NativeControl.Close;
            input.ControlLeft = count > 0 ? timerOnLeft : closeOnLeft;
            var safe = Screen.safeArea;
            var y = Screen.height - height;
            input.InsetLeft = rectAd ? 0 : safe.xMin / scale; input.InsetRight = rectAd ? 0 : (Screen.width - safe.xMax) / scale;
            input.InsetTop = rectAd ? 0 : Mathf.Max(0, Screen.height - safe.yMax - y) / scale; input.InsetBottom = rectAd ? 0 : safe.yMin / scale;
            var dark = UnityEditor.EditorGUIUtility.isProSkin;
            surface.Surface = dark ? new(.16f, .16f, .17f) : Color.white;
            surface.Ink = dark ? new(.89f, .89f, .89f) : new(.12f, .12f, .12f);
            surface.Gray = dark ? new(.77f, .78f, .77f) : new(.27f, .28f, .27f);
            surface.Apply(count);
            panel.anchorMin = panel.anchorMax = config.Mode == EditorAdMode.Collapsible ? Vector2.zero : new(0, 1);
            panel.pivot = config.Mode == EditorAdMode.Collapsible ? Vector2.zero : new(0, 1);
            panel.sizeDelta = new((float)input.Width, (float)input.Height);
            panel.anchoredPosition = rectAd ? new(config.PositionPx.x / scale, -config.PositionPx.y / scale) : Vector2.zero;
            EditorNativeSurface.Set((RectTransform)surface.transform, new(0, 0, input.Width, input.Height));
            var back = panel.GetComponent<Image>();
            if (input.Form == NativeForm.AppOpen) {
                if (back == null) back = panel.gameObject.AddComponent<Image>();
                back.color = new(0, 0, 0, .5f);
            }
        }
        private void BeginSlide(Slide direction) {
            slide = direction;
            slideElapsed = 0f;
            // UI Toolkit retains touches on the moving panel without activating assets.
            canvasGroup.interactable = false;
            ApplySlideOffset();
            SyncInput();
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
            SyncInput();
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
            SyncInput();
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

        private void LateUpdate() { RefreshResponsiveLayout(false); ApplySlideOffset(); SyncInput(); }
        private void Update() {
            if (slide != Slide.None) { AdvanceSlide(); return; }
            if (!externalUrlOpening && countdownRemaining > 0) countdownRemaining = Mathf.Max(0, countdownRemaining - Time.unscaledDeltaTime);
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

        private void Finish(bool notify) {
            if (!this || dismissed) return;
            dismissed = true; var callback = notify ? onDismissed : null; onDismissed = onDisplayed = null;
            gameObject.SetActive(false); Destroy(gameObject); callback?.Invoke();
        }
    }
}