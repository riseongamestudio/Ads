using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Ads {
    /// <summary>The UI Toolkit window behind <see cref="AdsDebugger"/>.</summary>
    internal sealed class AdsDebuggerView : MonoBehaviour {
        private readonly CancellationTokenSource lifetime = new();
        private readonly List<Action> answers = new();
        private Label idValue;
        private Button copyButton;
        private string advertisingId;

        public static AdsDebuggerView Create() {
            var settings = Resources.Load<AdsSettings>(AdsSettings.ResourceName);
            var toolkit = AdsToolkitView.Create(nameof(AdsDebugger), settings ? settings.debuggerSortingOrder : 25000);
            var view = toolkit.gameObject.AddComponent<AdsDebuggerView>();
            var blocker = AdsToolkit.Box(toolkit.Document.rootVisualElement, "blocker", new Color(0, 0, 0, .7f));
            AdsToolkit.Fill(blocker);
            blocker.pickingMode = PickingMode.Position;
            blocker.SendToBack();
            toolkit.Area.style.justifyContent = Justify.Center;
            toolkit.Area.style.alignItems = Align.Center;
            var panel = new ScrollView { name = "debugger-panel" };
            panel.style.width = Length.Percent(92);
            panel.style.maxWidth = 560;
            panel.style.maxHeight = Length.Percent(94);
            panel.style.backgroundColor = AdsToolkitView.Surface;
            panel.style.paddingLeft = panel.style.paddingRight = panel.style.paddingTop = panel.style.paddingBottom = 12;
            toolkit.Area.Add(panel);
            AdsToolkit.Text(panel, "RiseOn Ads Debugger", 20);
            AdsToolkit.Text(panel, "Advertising ID: register it as a test device on the AdMob and LevelPlay dashboards");
            view.idValue = AdsToolkit.Text(panel, "Reading");
            view.copyButton = AdsToolkit.Button(panel, "copy", "Copy", view.Copy);
            view.copyButton.SetEnabled(false);
            if (Application.platform is RuntimePlatform.IPhonePlayer) {
                var tracking = ConsentFlow.State?.TrackingStatus;
                AdsToolkit.Text(panel, $"Tracking (ATT): {(tracking.HasValue ? tracking.Value.ToString() : "not asked yet")}");
                if (tracking is TrackingStatus.Denied) AdsToolkit.Button(panel, "settings", "Allow tracking in Settings", () => Application.OpenURL("app-settings:"));
            }
            var mediations = AdsSdk.RunningMediations;
            if (mediations.Count == 0) AdsToolkit.Text(panel, "No mediation is running yet: the pack starts them once the consent flow allows ads");
            foreach (var mediation in mediations) {
                if (mediation is not IAdMediationDebugger debugger) {
                    AdsToolkit.Text(panel, $"{mediation.Id}: no debugging tool");
                    continue;
                }
                Label note = null;
                AdsToolkit.Button(panel, mediation.Id, $"{mediation.Id}: {debugger.DebuggerName}", () => view.Open(debugger, note));
                note = AdsToolkit.Text(panel, "");
                note.style.display = DisplayStyle.None;
            }
            AdsToolkit.Button(panel, "close", "Close", AdsDebugger.Hide);
            ReadIdAsync(view).Forget();
            return view;

            static async UniTaskVoid ReadIdAsync(AdsDebuggerView context) {
                var (id, problem) = await AdvertisingId.ReadAsync(context.lifetime.Token);
                if (!context) return;
                context.advertisingId = id;
                context.idValue.text = id ?? problem;
                context.copyButton.SetEnabled(id != null);
            }
        }

        private void Update() {
            Action[] pending;
            lock (answers) {
                if (answers.Count == 0) return;
                pending = answers.ToArray();
                answers.Clear();
            }
            foreach (var answer in pending) answer();
        }

        private void OnDestroy() {
            lifetime.Cancel();
            lifetime.Dispose();
        }

        private void Copy() {
            GUIUtility.systemCopyBuffer = advertisingId;
            copyButton.text = "Copied";
        }

        private void Open(IAdMediationDebugger debugger, Label note) {
            note.style.display = DisplayStyle.None;
            debugger.OpenDebugger(problem => {
                lock (answers) {
                    answers.Add(() => {
                        note.text = problem;
                        note.style.display = problem != null ? DisplayStyle.Flex : DisplayStyle.None;
                    });
                }
            });
        }
    }
}