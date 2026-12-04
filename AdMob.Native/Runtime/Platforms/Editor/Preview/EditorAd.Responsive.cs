using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    internal sealed partial class EditorAd {
        private bool previewVideo;
        private RectTransform mediaSlot, railSurface, videoControls;
        private RectTransform missingMediaSlot;

        internal void SetPreviewVideo(bool video) {
            previewVideo = video;
            RefreshResponsiveLayout(true);
        }

        private static bool ApplePreview => UnityEditor.EditorUserBuildSettings.activeBuildTarget is UnityEditor.BuildTarget.iOS;

        // Measure the safe intersection before allocating any child.
        private Rect SafePanel() {
            var scale = ResolveUIScale();
            var canvas = (RectTransform)GetComponent<Canvas>().transform;
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            var origin = canvas.InverseTransformPoint(corners[1]);
            var screen = canvas.rect;
            var x = origin.x - screen.xMin;
            var y = screen.yMax - origin.y;
            var safe = Screen.safeArea;
            var left = Mathf.Max(0f, safe.xMin / scale - x);
            var top = Mathf.Max(0f, (Screen.height - safe.yMax) / scale - y);
            var right = Mathf.Min(panel.rect.width, safe.xMax / scale - x);
            var bottom = Mathf.Min(panel.rect.height, (Screen.height - safe.yMin) / scale - y);
            return new Rect(left, top, Mathf.Max(1f, right - left), Mathf.Max(1f, bottom - top));
        }

        private static void ActionRect(RectTransform rect, Text label, float x, float y, float width, float height) {
            SetTopLeftRect(rect, new(x, -y), new(Mathf.Min(360f, width), height));
            Round(rect.GetComponent<Image>(), height / 2f);
            label.fontSize = Mathf.RoundToInt(16f * height / 48f);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.rectTransform);
        }

        internal void SetPreviewText(string headline, string advertiser, string body) {
            headlineSource = headline;
            advertiserSource = advertiser;
            bodySource = body;
            RefreshResponsiveLayout(true);
        }

        private string panelMetadataSource;

        private static float TextLineHeight(Text label) => TextLinesHeight(label, 1);

        // Line spacing applies between baselines, not to the first line.
        private static float TextLinesHeight(Text label, int lines) {
            if (lines <= 0) return 0f;
            var settings = label.GetGenerationSettings(new Vector2(10000f, 10000f));
            var generator = label.cachedTextGeneratorForLayout;
            var first = generator.GetPreferredHeight("Ag", settings) / label.pixelsPerUnit;
            var two = generator.GetPreferredHeight("Ag\nAg", settings) / label.pixelsPerUnit;
            return Mathf.Ceil(first + (lines - 1) * (two - first)) + 1f;
        }

        private static int WholeLinesThatFit(Text label, float height) {
            var first = TextLinesHeight(label, 1);
            var stride = TextLinesHeight(label, 2) - first;
            var lines = Mathf.Max(0, Mathf.FloorToInt((height - first) / Mathf.Max(1f, stride)) + 1);
            while (TextLinesHeight(label, lines + 1) <= height + .1f) ++lines;
            while (lines > 0 && TextLinesHeight(label, lines) > height + .1f) --lines;
            return lines;
        }

        private void SurfaceMarks(RectTransform frame, float inset) {
            SetTopLeftRect(attributionRect, new(inset, -inset), new(AttributionWidthDp, AttributionHeightDp));
            SetTopRightRect(adChoicesRect, new(-inset, -inset), new(AdChoicesSizeDp, AdChoicesSizeDp));
            ShapeBadge();
        }

        private float controlStrip;
        private bool reservingControls;

        private bool VisibleControlOnLeft() => closeButton != null && closeButton.gameObject.activeSelf && closeControlOnLeft
                || countdownControl != null && countdownControl.activeSelf && countdownControlOnLeft;
        private bool VisibleControlOnRight() => closeButton != null && closeButton.gameObject.activeSelf && !closeControlOnLeft
                || countdownControl != null && countdownControl.activeSelf && !countdownControlOnLeft;

        private Rect SafeContentPanel() {
            var safe = SafePanel();
            safe.yMin += controlStrip;
            return safe;
        }

        private void AnchorPanelControls() {
            Canvas.ForceUpdateCanvases();
            var safe = SafePanel();
            var row = config.Mode is EditorAdMode.Collapsible && content.rect.height < 120f && !mediaSlot.gameObject.activeSelf;
            foreach (var (control, left) in new[] { (closeButton != null ? closeButton.gameObject : null, closeControlOnLeft), (countdownControl, countdownControlOnLeft) }) {
                if (control == null || !control.activeSelf) continue;
                var x = left ? safe.x + 8f : safe.xMax - 8f - ControlSizeDp;
                var y = row && controlStrip <= 0f ? safe.y + (safe.height - ControlSizeDp) / 2f : safe.y + 6f;
                // A mark at this same height keeps its four-point clearance.
                var mark = left ? attributionRect : adChoicesRect;
                var point = panel.InverseTransformPoint(mark.TransformPoint(mark.rect.center));
                var markY = panel.rect.yMax - point.y;
                if (Mathf.Abs(markY - (y + ControlSizeDp / 2f)) < (ControlSizeDp + mark.rect.height) / 2f + 4f) {
                    var corners = new Vector3[4];
                    mark.GetWorldCorners(corners);
                    var edge = panel.InverseTransformPoint(left ? corners[2] : corners[1]);
                    x = edge.x - panel.rect.xMin + (left ? 4f : -4f - ControlSizeDp);
                }
                x = Mathf.Clamp(x, safe.x, safe.xMax - ControlSizeDp);
                SetTopLeftRect(control.GetComponent<RectTransform>(), new(x, -y), new(ControlSizeDp, ControlSizeDp));
                control.transform.SetAsLastSibling();
            }
        }

        // Refit once with a strip if the natural top position has no clear blur.
        private void ReserveControls() {
            if (reservingControls || config.Mode is EditorAdMode.RectAd || HasAppBar(config) && cardLayout) return;
            foreach (var control in new[] { closeButton, countdownControl != null ? countdownControl.GetComponent<RectTransform>() : null }) {
                if (control == null || !control.gameObject.activeSelf) continue;
                var bounds = ScreenRect(control);
                var obstructed = false;
                foreach (var action in actions) {
                    if (action.rect == null || action.rect == closeButton || !action.rect.gameObject.activeInHierarchy) continue;
                    if (bounds.Overlaps(ScreenRect(action.rect))) obstructed = true;
                }
                foreach (var text in panel.GetComponentsInChildren<Text>()) {
                    if (string.IsNullOrEmpty(text.text) || text.transform.IsChildOf(control)
                            || countdownControl != null && text.transform.IsChildOf(countdownControl.transform)) continue;
                    if (bounds.Overlaps(ScreenRect(text.rectTransform))) obstructed = true;
                }
                if (!obstructed) continue;
                controlStrip = HalfControlStripDp;
                reservingControls = true;
                RefreshResponsiveLayout(true);
                reservingControls = false;
                return;
            }
        }

        private void InsetCardMarks() {
            var inset = Mathf.Ceil(CardCornerDp * .293f);
            foreach (var mark in new[] { attributionRect, adChoicesRect }) {
                var corners = new Vector3[4];
                mark.GetWorldCorners(corners);
                var left = card.InverseTransformPoint(corners[1]);
                var right = card.InverseTransformPoint(corners[2]);
                var top = card.rect.yMax - left.y;
                if (top >= CardCornerDp) continue;
                var dx = left.x - card.rect.xMin < CardCornerDp
                        ? Mathf.Max(0f, inset - (left.x - card.rect.xMin))
                        : card.rect.xMax - right.x < CardCornerDp
                                ? -Mathf.Max(0f, inset - (card.rect.xMax - right.x)) : 0f;
                if (dx == 0f && left.x - card.rect.xMin >= CardCornerDp
                        && card.rect.xMax - right.x >= CardCornerDp) continue;
                var delta = new Vector3(dx, -Mathf.Max(0f, inset - top), 0f);
                mark.anchoredPosition += (Vector2)mark.parent.InverseTransformVector(card.TransformVector(delta));
            }
        }

    }
    internal sealed class EditorVideoControlsGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            EditorGraphicUtility.AddSolidQuad(mesh, r, new Color(0f, 0f, 0f, .3f));
            var p = new Vector2(r.xMin, r.yMin);
            EditorGraphicUtility.AddSolidQuad(mesh, new Rect(p.x + 13f, p.y + 13f, 3f, 14f), Color.white);
            EditorGraphicUtility.AddSolidQuad(mesh, new Rect(p.x + 20f, p.y + 13f, 3f, 14f), Color.white);
            EditorGraphicUtility.AddSolidQuad(mesh, new Rect(p.x + 43f, p.y + 17f, 5f, 6f), Color.white);
            var start = mesh.currentVertCount;
            foreach (var v in new[] { new Vector2(47f, 17f), new Vector2(53f, 12f), new Vector2(53f, 28f), new Vector2(47f, 23f) })
                mesh.AddVert(p + v, Color.white, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start + 2, start + 3, start);
            for (var ring = 0; ring < 2; ++ring) for (var i = 0; i < 16; ++i) {
                var angle = Mathf.Lerp(-.8f, .8f, i / 15f);
                var at = p + new Vector2(53f, 20f) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (5f + 4f * ring);
                EditorGraphicUtility.AddCircle(mesh, at, .7f, Color.white, 8);
            }
        }
    }

}