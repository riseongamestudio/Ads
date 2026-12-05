using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using RiseOn.Utils.Pause;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

// These tests set and violate saved Unity values to verify the pause contract.
#pragma warning disable PAUSE004

namespace RiseOn.Ads.Tests.PlayMode {
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public class PauseTests {
        private AdsSettings settings;
        private AdsHost host;
        private Mediation mediation;
        private ICoverPlatform savedCover;
        private Cover cover;
        private float savedTimeScale;
        private bool savedAudioPause;

        [SetUp]
        public void SetUp() {
            AdsSdk.ResetStatics();
            savedTimeScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
            Assert.That(IAudioPauseHandler.IsPaused, Is.False);
            Time.timeScale = .6f;
            AudioListener.pause = false;
            savedCover = CoverPlatform.Installed;
            cover = new Cover();
            CoverPlatform.Install(cover);
            settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.NativeInterstitial] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("pause-test"));
            host = new AdsHost(settings, new UniTaskCompletionSource());
            mediation = new Mediation();
            host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
        }

        [UnityTearDown]
        public IEnumerator TearDown() {
            cover.ThrowOnHide = false;
            host.Dispose();
            // Complete any posted close before restoring the test's global state.
            yield return null;
            CoverPlatform.Install(savedCover);
            Object.DestroyImmediate(settings);
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False, "Gameplay handle leaked");
            Assert.That(IAudioPauseHandler.IsPaused, Is.False, "Audio handle leaked");
            Time.timeScale = savedTimeScale;
            AudioListener.pause = savedAudioPause;
            AdsSdk.ResetStatics();
        }

        [UnityTest]
        public IEnumerator PausesBeforeShowAndRestoresSavedValuesAfterClose() {
            return UniTask.ToCoroutine(async () => {
                mediation.OnShow = AssertPaused;
                var task = Chain().Run();
                AssertPaused();
                Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Pending));
                mediation.Listener.OnDisplayed();
                mediation.Listener.OnClosed();
                var result = await task;
                Assert.That(result.Displayed, Is.EqualTo(1));
                AssertResumed();
                Assert.That(cover.Shows, Is.EqualTo(1));
                Assert.That(cover.Hides, Is.EqualTo(1));
            });
        }

        [UnityTest]
        public IEnumerator EditorPlaceholderCloseButtonResumesTheChain() {
            return UniTask.ToCoroutine(async () => {
                GameObject view = null;
                try {
                    mediation.OnShow = () => EditorPlaceholders.Installed.ShowFullScreen(typeof(PauseTests), AdFormat.AppOpen, mediation.Listener);
                    var task = Chain().Run();
                    await UniTask.Yield();
                    await UniTask.Yield();
                    view = GameObject.Find("Ad Placeholder");
                    Assert.That(view, Is.Not.Null);
                    AssertPaused();
                    await UniTask.Delay(TimeSpan.FromSeconds(2.2), ignoreTimeScale: true);
                    var close = view.GetComponent<UIDocument>().rootVisualElement.Q<Button>("close");
                    Assert.That(close.enabledInHierarchy, Is.True);
                    var position = close.worldBound.center;
                    using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = position })) close.SendEvent(down);
                    using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = position })) close.SendEvent(up);
                    await task;
                    AssertResumed();
                } finally {
                    if (view) Object.DestroyImmediate(view);
                }
            });
        }

        [UnityTest]
        public IEnumerator KeepsBothHandlesAcrossEveryStep() {
            return UniTask.ToCoroutine(async () => {
                mediation.OnShow = AssertPaused;
                var task = Chain().Then(AdFullScreenFormat.NativeInterstitial).Run();
                mediation.Listener.OnClosed();
                Assert.That(mediation.Shows, Is.EqualTo(2));
                AssertPaused();
                mediation.Listener.OnClosed();
                await task;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator AdCloseKeepsOuterMenuHandlesPaused() {
            return UniTask.ToCoroutine(async () => {
                using (IGameplayPauseHandler.Pause()) {
                    using (IAudioPauseHandler.Pause()) {
                        var task = Chain().Run();
                        mediation.Listener.OnClosed();
                        await task;
                        AssertPaused();
                    }
                    Assert.That(AudioListener.pause, Is.False);
                    Assert.That(Time.timeScale, Is.Zero);
                }
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator DisposingInnerMenuHandlesKeepsAdPaused() {
            return UniTask.ToCoroutine(async () => {
                var task = Chain().Run();
                using (IGameplayPauseHandler.Pause()) {
                    using (IAudioPauseHandler.Pause()) AssertPaused();
                }
                AssertPaused();
                mediation.Listener.OnClosed();
                await task;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator OldCloseDoesNotResumeAReplacementChain() {
            return UniTask.ToCoroutine(async () => {
                var first = Chain().Run();
                var oldListener = mediation.Listener;
                oldListener.OnClosed();
                var second = Chain().Run();
                await first;
                AssertPaused();
                oldListener.OnClosed();
                AssertPaused();
                mediation.Listener.OnClosed();
                await second;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator SdkFailureDisposesBothHandles() {
            return UniTask.ToCoroutine(async () => {
                var task = Chain().Run();
                LogAssert.Expect(LogType.Warning, new Regex("AdChain: .* failed"));
                mediation.Listener.OnFailed(new AdError(17, "test failure"));
                await task;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator ShowExceptionDisposesBothHandles() {
            return UniTask.ToCoroutine(async () => {
                mediation.OnShow = () => throw new InvalidOperationException("test show failure");
                LogAssert.Expect(LogType.Exception, new Regex("test show failure"));
                LogAssert.Expect(LogType.Warning, new Regex("AdChain: .* failed"));
                await Chain().Run();
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator CloseExceptionStillDisposesBothHandles() {
            return UniTask.ToCoroutine(async () => {
                cover.ThrowOnHide = true;
                var task = Chain().Run();
                LogAssert.Expect(LogType.Exception, new Regex("test close failure"));
                mediation.Listener.OnClosed();
                await task;
                AssertResumed();
                // A cleanup failure must also release the host's full-screen ownership.
                cover.ThrowOnHide = false;
                var next = Chain().Run();
                AssertPaused();
                mediation.Listener.OnClosed();
                await next;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator WorkerThreadCloseResumesOnUnityThread() {
            return UniTask.ToCoroutine(async () => {
                var thread = Thread.CurrentThread.ManagedThreadId;
                var task = Chain().Run();
                await UniTask.RunOnThreadPool(() => mediation.Listener.OnClosed());
                await task;
                Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(thread));
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator HostDisposalDisposesBothHandles() {
            return UniTask.ToCoroutine(async () => {
                var task = Chain().Run();
                host.Dispose();
                await task;
                AssertResumed();
                mediation.Listener.OnClosed();
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator NotReadyAndBusyDoNotLeakPauseRequests() {
            return UniTask.ToCoroutine(async () => {
                mediation.Ready = false;
                var missing = await Chain().Run();
                Assert.That(missing.Skip, Is.EqualTo(AdChainSkip.NotReady));
                AssertResumed();
                mediation.Ready = true;
                var first = Chain().Run();
                var busy = await Chain().Run();
                Assert.That(busy.Skip, Is.EqualTo(AdChainSkip.Busy));
                AssertPaused();
                mediation.Listener.OnClosed();
                await first;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator AudioAcquireFailureDisposesAlreadyAcquiredGameplayHandle() {
            return UniTask.ToCoroutine(async () => {
                using (IAudioPauseHandler.Pause()) {
                    // Simulate a caller violating the audio seam while its request is live.
                    AudioListener.pause = false;
                    try {
                        var exception = default(Exception);
                        try { await Chain().Run(); }
                        catch (Exception caught) { exception = caught; }
                        Assert.That(exception, Is.TypeOf<InvalidOperationException>());
                        Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
                        Assert.That(Time.timeScale, Is.EqualTo(.6f));
                    } finally {
                        AudioListener.pause = true;
                    }
                }
                var next = Chain().Run();
                mediation.Listener.OnClosed();
                await next;
                AssertResumed();
            });
        }

        [UnityTest]
        public IEnumerator RestoresAnAlreadyPausedAudioListener() {
            return UniTask.ToCoroutine(async () => {
                AudioListener.pause = true;
                var task = Chain().Run();
                mediation.Listener.OnClosed();
                await task;
                Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
                Assert.That(IAudioPauseHandler.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(.6f));
                Assert.That(AudioListener.pause, Is.True);
            });
        }

        private AdChain Chain() {
            return new AdChain(host, null).Then(AdFullScreenFormat.NativeInterstitial);
        }

        private static void AssertPaused() {
            Assert.That(IGameplayPauseHandler.IsPaused, Is.True);
            Assert.That(IAudioPauseHandler.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(AudioListener.pause, Is.True);
        }

        private static void AssertResumed() {
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
            Assert.That(IAudioPauseHandler.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(.6f));
            Assert.That(AudioListener.pause, Is.False);
        }

        private sealed class Mediation : IAdMediationFullScreen {
            public string Id => "pause-test";
            public bool IsInitialized => true;
            public bool Ready = true;
            public int Shows;
            public Action OnShow;
            public IAdShowListener Listener;

            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken token) {
                return UniTask.CompletedTask;
            }

            public void ApplyConsent(in ConsentState state) { }
            public bool Supports(AdFormat format) => true;
            public bool IsReady(AdFormat format) => Ready;
            public bool CallsBackOffLoop(AdFormat format) => true;
            public bool ShowsFromAnyThread(AdFormat format) => true;

            public void Show(AdFormat format, string placement, in AdCloseSettings close, IAdShowListener listener) {
                ++Shows;
                Listener = listener;
                OnShow?.Invoke();
            }

            public void Dispose() { }
        }

        private sealed class Cover : ICoverPlatform {
            public bool ThrowOnHide;
            public int Shows;
            public int Hides;

            public void ShowFullScreen() { ++Shows; }
            public void HideFullScreen() {
                ++Hides;
                if (ThrowOnHide) throw new InvalidOperationException("test close failure");
            }

            public void PrepareHalfScreen(float height) { }
            public void RevealHalfScreen() { }
            public void ConcealHalfScreen() { }
            public void RemoveHalfScreen() { }
        }
    }
}