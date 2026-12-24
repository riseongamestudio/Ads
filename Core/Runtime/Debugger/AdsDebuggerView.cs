using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using RiseOn.Platform;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Ads {
    /// <summary>The pack's UI Toolkit debugger; the game owns its EventSystem.</summary>
    internal sealed class AdsDebuggerView : MonoBehaviour {
        private readonly CancellationTokenSource lifetime = new();
        private readonly List<Action> answers = new();
        private PanelSettings panel;
        private VisualElement root;
        private VisualElement card;
        private Label idValue;
        private Button copyButton;
        private string advertisingId;
        private bool? dark;
        private IVisualElementScheduledItem fadeIn;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool ROAdsDebuggerIsDark();
#endif

        public static AdsDebuggerView Create() {
            var gameObject = new GameObject(nameof(AdsDebugger));
            DontDestroyOnLoad(gameObject);
            var view = gameObject.AddComponent<AdsDebuggerView>();
            try { view.Build(); }
            catch { Destroy(gameObject); throw; }
            return view;
        }

        private void Build() {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.sortingOrder = AdsSettings.Load().debuggerSortingOrder;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(390, 844);
            panel.match = .5f;
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("AdsDebuggerTheme");
            if (panel.themeStyleSheet == null) throw new InvalidOperationException("Ads debugger theme is missing.");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            root = document.rootVisualElement;
            root.name = "AdsDebugger";
            root.style.flexGrow = 1;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            root.style.backgroundColor = new Color(0, 0, 0, .6f);
            root.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            root.RegisterCallback<PointerUpEvent>(e => e.StopPropagation());
            card = new VisualElement { name = "Debugger panel" };
            card.style.width = 360;
            card.style.maxWidth = Length.Percent(94);
            card.style.maxHeight = Length.Percent(94);
            card.style.paddingLeft = card.style.paddingRight = 18;
            card.style.paddingTop = card.style.paddingBottom = 16;
            card.style.borderTopLeftRadius = card.style.borderTopRightRadius = card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 12;
            root.Add(card);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1;
            card.Add(scroll);
            var title = AddText(scroll, "Ads Debugger", 22);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            AddText(scroll, "Register the advertising ID as a test device on the AdMob and LevelPlay dashboards.");
            idValue = AddText(scroll, "Reading advertising ID");
            copyButton = AddButton(scroll, "Copy advertising ID", () => { GUIUtility.systemCopyBuffer = advertisingId; copyButton.text = "Copied"; });
            copyButton.SetEnabled(false);
            if (Application.platform is RuntimePlatform.IPhonePlayer) {
                var tracking = ConsentSdk.State?.TrackingStatus;
                AddText(scroll, $"Tracking (ATT): {(tracking.HasValue ? tracking.Value.ToString() : "not asked yet")}");
                if (tracking is TrackingStatus.Denied) AddButton(scroll, "Allow tracking in Settings", () => PlatformSdk.LeaveAsync(() => Application.OpenURL("app-settings:")).Forget());
            }
            var mediations = AdsSdk.RunningMediations;
            if (mediations.Count is 0) AddText(scroll, "No mediation is running. Check Ads startup and consent in Bootstrap.");
            foreach (var mediation in mediations) {
                if (mediation is not IAdMediationDebugger debugger) { AddText(scroll, $"{mediation.Id}: no debugging tool"); continue; }
                var note = AddText(scroll, "");
                note.style.display = DisplayStyle.None;
                AddButton(scroll, $"Open {mediation.Id}: {debugger.DebuggerName}", () => debugger.OpenDebugger(problem => {
                    lock (answers) answers.Add(() => { note.text = problem; note.style.display = problem == null ? DisplayStyle.None : DisplayStyle.Flex; });
                }));
            }
            var close = AddButton(scroll, "Close", AdsDebugger.Hide);
            root.RegisterCallback<NavigationCancelEvent>(e => { AdsDebugger.Hide(); e.StopPropagation(); });
            root.schedule.Execute(close.Focus).ExecuteLater(1);
            root.style.opacity = 0;
            fadeIn = root.schedule.Execute(() => root.style.opacity = Mathf.Min(1, root.resolvedStyle.opacity + .1f)).Every(16);
            UpdateAppearance();
            ReadIdAsync().Forget();

            static Label AddText(VisualElement parent, string value, int size = 14) {
                var label = new Label(value);
                label.style.fontSize = size;
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.marginBottom = 8;
                parent.Add(label); return label;
            }
            static Button AddButton(VisualElement parent, string value, Action clicked) {
                var button = new Button(clicked) { text = value };
                button.style.minHeight = 44;
                button.style.flexShrink = 0;
                button.style.whiteSpace = WhiteSpace.Normal;
                button.style.marginBottom = 6;
                parent.Add(button); return button;
            }
        }

        private async UniTaskVoid ReadIdAsync() {
            try {
                var (id, problem) = await AdvertisingId.ReadAsync(lifetime.Token);
                lifetime.Token.ThrowIfCancellationRequested();
                advertisingId = id;
                idValue.text = id ?? problem;
                copyButton.SetEnabled(id != null);
            } catch (OperationCanceledException) { }
        }

        private void Update() {
            UpdateAppearance();
            Action[] pending;
            lock (answers) { pending = answers.ToArray(); answers.Clear(); }
            foreach (var answer in pending) answer();
        }

        private void UpdateAppearance() {
            if (root == null) return;
            var current = ReadDark();
            if (dark != current) {
                dark = current;
                RiseOn.Core.UIToolkitTheme.Apply(root, current);
                card.style.backgroundColor = current ? new Color(.13f, .13f, .15f) : new Color(.97f, .97f, .98f);
                card.style.color = current ? Color.white : new Color(.1f, .1f, .12f);
                foreach (var button in card.Query<Button>().ToList()) {
                    button.style.backgroundColor = current ? new Color(.2f, .32f, .55f) : new Color(.84f, .89f, .98f);
                    button.style.color = current ? Color.white : new Color(.08f, .18f, .38f);
                }
            }
            var area = Screen.safeArea;
            root.style.paddingTop = (Screen.height - area.yMax) / panel.scale;
            root.style.paddingBottom = area.yMin / panel.scale;

            static bool ReadDark() {
#if UNITY_EDITOR
                return UnityEditor.EditorGUIUtility.isProSkin;
#else
                if (Application.platform is RuntimePlatform.Android) {
                    using var resources = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getResources");
                    using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
                    return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
                }
#if UNITY_IOS
                if (Application.platform is RuntimePlatform.IPhonePlayer) return ROAdsDebuggerIsDark();
#endif
                return false;
#endif
            }
        }

        internal void Close() {
            fadeIn?.Pause();
            if (root == null) { Destroy(gameObject); return; }
            var fade = root.schedule.Execute(() => {
                root.style.opacity = Mathf.Max(0, root.resolvedStyle.opacity - .15f);
                if (root.resolvedStyle.opacity <= .01f) Destroy(gameObject);
            }).Every(16);
            root.schedule.Execute(() => { fade.Pause(); if (this != null) Destroy(gameObject); }).ExecuteLater(180);
        }

        private void OnDestroy() {
            lifetime.Cancel(); lifetime.Dispose();
            if (panel != null) Destroy(panel);
        }
    }
}