using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Ads {
    /// <summary>
    /// The popup of an ad break, on the root of a prefab with a <see cref="UIDocument"/>. The parts are the elements named <c>title</c>, <c>message</c>, <c>countdown</c>, <c>seconds</c>, <c>icon</c>, <c>start</c> and <c>skip</c>
    /// in the document; <c>panel</c> and any <see cref="AdBreakRing"/> are optional. Every part is needed, as any call may ask for it.<br/>
    /// The root carries the classes <c>riseon-ios</c> or <c>riseon-android</c>, and <c>riseon-dark</c> or <c>riseon-light</c>, also when the device changes while the popup is open; <c>riseon-icon</c> with a picture and <c>riseon-countdown</c> with a countdown.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class AdBreakView : MonoBehaviour {
        // A hitch or a return from the background must not eat the countdown.
        private const float LongestFrame = .1f;
        private const float LookPoll = .25f;

        private static readonly CustomStyleProperty<bool> fitCircle = new("--fit-circle");

        [SerializeField, Min(0), Tooltip("Seconds of the way in and of the way out.")] protected float fadeSeconds = .2f;

        private Label seconds;
        private List<AdBreakRing> rings;
        private float nextLookCheck;

        private enum Answer { None, Start, Skip }

        protected internal VisualElement Root => GetComponent<UIDocument>().rootVisualElement;

        /// <summary>False when the player skipped the ad.</summary>
        internal async UniTask<bool> RunAsync(AdBreakNotice notice, CancellationToken token) {
            var answer = Answer.None;
            var open   = false;
            Root.style.opacity = 0;
            Root.Q<Button>("start").clicked += () => Choose(Answer.Start);
            Root.Q<Button>("skip").clicked  += () => Choose(Answer.Skip);
            seconds = Root.Q<Label>("seconds");
            rings   = Root.Query<AdBreakRing>().ToList();
            Root.RegisterCallback<GeometryChangedEvent>(_ => KeepSafe());
            Fill(notice);
            RefreshLook();
            var left = notice.Seconds;
            Count(left, notice.Seconds);

            await EnterAsync(token);
            open = true;
            while (answer is Answer.None) {
                await UniTask.Yield(PlayerLoopTiming.Update, token);
                if (notice.HasStart) continue;

                left -= Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
                Count(Mathf.Max(0, left), notice.Seconds);
                if (left <= 0) break;
            }

            open = false;
            await ExitAsync(token);
            return answer is not Answer.Skip;

            void Choose(Answer choice) {
                if (open) answer = choice;
            }
        }

        /// <summary>Puts the notice into the parts and hides the ones it does not use.</summary>
        protected virtual void Fill(AdBreakNotice notice) {
            Write(Root.Q<Label>("title"), notice.Title);
            Write(Root.Q<Label>("message"), notice.Message);
            Write(Root.Q<Button>("start"), notice.StartText, notice.HasStart);
            Write(Root.Q<Button>("skip"), notice.SkipText, notice.CanSkip);
            Show(Root.Q("countdown"), !notice.HasStart);
            var icon = Root.Q("icon");
            Show(icon, notice.Icon != null);
            icon.style.backgroundImage = Background.FromSprite(notice.Icon);
            icon.RegisterCallback<CustomStyleResolvedEvent>(_ => FitIcon(icon, notice.Icon));
            icon.RegisterCallback<GeometryChangedEvent>(_ => FitIcon(icon, notice.Icon));
            Root.EnableInClassList("riseon-icon", notice.Icon != null);
            Root.EnableInClassList("riseon-countdown", !notice.HasStart);

            static void Write(TextElement part, string text, bool? show = null) {
                part.text = text;
                Show(part, show ?? !string.IsNullOrEmpty(text));
            }

            static void Show(VisualElement part, bool show) => part.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // In a round place, a coin may be larger than a box: the farthest point of the picture touches the circle. A sprite with the Tight mesh, Unity's default, knows its outline.
        private static void FitIcon(VisualElement icon, Sprite sprite) {
            if (sprite == null || !icon.customStyle.TryGetValue(fitCircle, out var fits) || !fits || !(icon.layout.width > 0)) {
                icon.style.backgroundSize      = StyleKeyword.Null;
                icon.style.backgroundPositionX = icon.style.backgroundPositionY = StyleKeyword.Null;
                return;
            }

            var outline = sprite.vertices;
            var bounds  = new Bounds(outline[0], Vector3.zero);
            foreach (var point in outline) bounds.Encapsulate(point);
            var reach  = outline.Max(point => Vector2.Distance(point, bounds.center));
            var radius = Mathf.Min(icon.layout.width, icon.layout.height) / 2;
            var scale  = radius / (reach * sprite.pixelsPerUnit);
            var size   = sprite.rect.size * scale;
            var center = ((Vector2) bounds.center * sprite.pixelsPerUnit + sprite.pivot) * scale;
            icon.style.backgroundSize      = new BackgroundSize(size.x, size.y);
            icon.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, icon.layout.width / 2 - center.x);
            icon.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, icon.layout.height / 2 - (size.y - center.y));
        }

        /// <summary>Every frame of the countdown.</summary>
        protected virtual void Count(float left, float total) {
            seconds.text = Mathf.CeilToInt(left).ToString();
            foreach (var ring in rings) ring.Left = total > 0 ? left / total : 0;
        }

        /// <summary>The way in; the countdown starts after it. The game is paused, so animate on unscaled time.</summary>
        protected virtual UniTask EnterAsync(CancellationToken token) => FadeAsync(0, 1, token);

        /// <summary>The way out; the ad shows after it.</summary>
        protected virtual UniTask ExitAsync(CancellationToken token) => FadeAsync(1, 0, token);

        protected virtual void Update() {
            if (Time.unscaledTime < nextLookCheck) return;
            nextLookCheck = Time.unscaledTime + LookPoll;
            RefreshLook();
        }

        private void RefreshLook() {
            Root.EnableInClassList("riseon-ios", PlatformSdk.IsIOS);
            Root.EnableInClassList("riseon-android", !PlatformSdk.IsIOS);
            Root.EnableInClassList("riseon-dark", PlatformSdk.IsDark);
            Root.EnableInClassList("riseon-light", !PlatformSdk.IsDark);
        }

        // Clear of the notch and of the system's bars.
        private void KeepSafe() {
            if (!(Root.layout.height > 0) || Screen.height == 0) return;
            var points = Root.layout.height / Screen.height;
            var safe   = Screen.safeArea;
            Root.style.paddingTop    = (Screen.height - safe.yMax) * points;
            Root.style.paddingBottom = safe.yMin * points;
            Root.style.paddingLeft   = safe.xMin * points;
            Root.style.paddingRight  = (Screen.width - safe.xMax) * points;
        }

        private async UniTask FadeAsync(float from, float to, CancellationToken token) {
            var panel = Root.Q("panel");
            for (var time = 0f; time < fadeSeconds; time += Mathf.Min(Time.unscaledDeltaTime, LongestFrame)) {
                Show(Mathf.Lerp(from, to, time / fadeSeconds));
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            Show(to);

            void Show(float amount) {
                var eased = 1 - (1 - amount) * (1 - amount);
                Root.style.opacity = eased;
                if (panel != null) panel.style.scale = Vector2.one * Mathf.Lerp(.92f, 1, eased);
            }
        }

        /// <summary>What an option would miss, for the page and the build.</summary>
        internal IEnumerable<string> MissingParts() {
            var document = GetComponent<UIDocument>();
            if (document.panelSettings == null) yield return "Panel Settings";
            if (document.visualTreeAsset == null) {
                yield return "Source Asset";
                yield break;
            }

            var tree = document.visualTreeAsset.CloneTree();
            foreach (var name in new[] { "title", "message", "seconds" }) {
                if (tree.Q<Label>(name) == null) yield return $"Label \"{name}\"";
            }

            foreach (var name in new[] { "countdown", "icon" }) {
                if (tree.Q(name) == null) yield return $"element \"{name}\"";
            }

            foreach (var name in new[] { "start", "skip" }) {
                if (tree.Q<Button>(name) == null) yield return $"Button \"{name}\"";
            }
        }
    }
}