using System;
using UnityEngine;
using UnityEngine.UI;

namespace RiseOn.Ads.Platforms.Editor {
    // The font and TextGenerator settings are shared by measurement and drawing. A Text lays its lines out at its canvas's
    // scale and rounds them there, so the measure works at that same scale and reports points.
    internal sealed class EditorNativeTextMeasure : INativeTextMeasure {
        internal static readonly Font Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private readonly float pixels;
        internal EditorNativeTextMeasure(float pixels) { this.pixels = pixels > 0 ? pixels : 1; }
        internal static FontStyle Style(NativeTextRole role) => role is NativeTextRole.Headline or NativeTextRole.Action ? FontStyle.Bold : FontStyle.Normal;
        // As Text passes them: extents in canvas units, scaleFactor in pixels per unit; lines come back in pixels.
        private TextGenerationSettings Settings(NativeTextRole role, double size, double width) => new() {
            font = Font, fontSize = (int)size, fontStyle = Style(role), color = Color.white,
            lineSpacing = 1, scaleFactor = pixels, richText = false, textAnchor = TextAnchor.UpperLeft,
            generationExtents = new((float)width, 100000), horizontalOverflow = HorizontalWrapMode.Wrap,
            verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true, updateBounds = true
        };
        public double Height(NativeTextRole role, double size, string text, double width, int maxLines, out int lines) {
            lines = 0;
            if (string.IsNullOrEmpty(text) || width <= 0 || size <= 0) return 0;
            var generator = new TextGenerator();
            generator.Populate(text, Settings(role, size, width));
            lines = generator.lineCount;
            var kept = maxLines > 0 ? Math.Min(lines, maxLines) : lines;
            if (kept == 0) return 0;
            // Lines step by their top, which runs a pixel past each line's own height; summing heights falls short.
            var last = generator.lines[kept - 1];
            return (generator.lines[0].topY - last.topY + last.height) / pixels;
        }
        public double Width(NativeTextRole role, double size, string text) {
            var settings = Settings(role, size, 100000);
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            return new TextGenerator().GetPreferredWidth(text ?? "", settings) / pixels;
        }
        internal string Ellipsis(NativeTextRole role, double size, string text, double width, int lines) {
            if (string.IsNullOrEmpty(text) || lines <= 0 || width <= 0) return "";
            Height(role, size, text, width, 0, out var count);
            if (count <= lines && (lines != 1 || Width(role, size, text) <= width)) return text;
            var low = 0;
            var high = text.Length;
            while (low < high) {
                var mid = (low + high + 1) / 2;
                Height(role, size, text.Substring(0, mid) + "…", width, 0, out count);
                if (count <= lines && (lines != 1 || Width(role, size, text.Substring(0, mid) + "…") <= width)) low = mid;
                else high = mid - 1;
            }
            if (low > 0 && char.IsHighSurrogate(text[low - 1])) low--;
            return Width(role, size, "…") <= width ? text.Substring(0, low).TrimEnd() + "…" : "";
        }
    }

    // One drawing tree for Core placeholders and the AdMob.Native preview. Only Apply assigns asset rects.
    internal sealed class EditorNativeSurface : MonoBehaviour {
        internal NativeLayoutInput Input;
        internal NativeLayoutResult Result { get; private set; }
        internal RectTransform Control => control.rectTransform;
        internal RectTransform ReturnPill => returnPill.rectTransform;
        internal RectTransform Action => action.rectTransform;
        internal RectTransform Choices => (RectTransform)frame.Find("Choices");
        internal Action Close;
        internal Action Click;
        internal Texture Icon;
        internal Color Surface = Color.white, Ink = new(.12f, .12f, .12f), Gray = new(.27f, .28f, .27f), Primary = new(.04f, .34f, .82f);
        // The close and timer control, alike over any picture, panel or theme, as on Android and iOS:
        // a dark disc with white strokes, 5.7:1 even where the disc sits on white.
        private static readonly Color ControlDisc = new(0, 0, 0, .6f);
        private RectTransform frame;
        // Rounded shapes are meshes with a pixel's feather: a sprite stretched to the canvas scale goes soft, a stencil mask leaves curves jagged.
        // The frame's visible edge comes from the pieces tiling it, the surface behind the copy and the media, each feathered once;
        // a backing a pixel inside fills the seam between them without a second feather darkening the curve.
        private EditorRoundedImage frameShape, backing, surface, blur, veil, actionShape, tab, control;
        private Image returnPill;
        private RawImage creative, icon;
        private EditorRoundedImage appIcon;
        private Text headline, advertiser, body, action, badge, count, returnText;
        private EditorCrossGraphic cross;
        private EditorSpinnerGraphic spinner;
        private EditorNativeTimerGraphic timerGlyph;
        private Texture2D picture, blurred;
        private Texture seenTexture;
        private bool built;
        private EditorNativeTextMeasure measure;
        private int remaining;
        internal double Top => Result != null && Result.HasTab ? Math.Min(Result.Frame.Y, Result.Tab.Y) : 0;

        internal static EditorNativeSurface Create(Transform parent, NativeLayoutInput input) {
            var root = new GameObject("Native Surface", typeof(RectTransform), typeof(EditorNativeSurface));
            root.transform.SetParent(parent, false);
            var surface = root.GetComponent<EditorNativeSurface>();
            surface.Input = input;
            return surface;
        }

        private void Build() {
            built = true;
            frameShape = Glyph<EditorRoundedImage>(transform, "Frame"); frame = frameShape.rectTransform;
            backing = Glyph<EditorRoundedImage>(frame, "Backing");
            surface = Glyph<EditorRoundedImage>(frame, "Surface");
            blur = Glyph<EditorRoundedImage>(frame, "Media");
            creative = Raw(frame, "Creative");
            veil = Glyph<EditorRoundedImage>(frame, "Veil"); veil.color = new(0, 0, 0, .6f);
            icon = Raw(frame, "Icon");
            headline = Label(frame, "Headline"); advertiser = Label(frame, "Advertiser");
            body = Label(frame, "Body"); action = Label(frame, "Action");
            actionShape = Glyph<EditorRoundedImage>(frame, "Action Background"); actionShape.Radius = 24;
            actionShape.transform.SetSiblingIndex(action.transform.GetSiblingIndex());
            action.transform.SetParent(actionShape.transform, false);
            actionShape.gameObject.AddComponent<Button>().onClick.AddListener(() => Click?.Invoke());
            badge = Label(frame, "Ad"); badge.text = "Ad"; badge.fontSize = 11; badge.color = Color.white; badge.alignment = TextAnchor.MiddleCenter;
            var badgeBack = Box(frame, "Badge", new(.373f, .388f, .408f));
            badgeBack.transform.SetSiblingIndex(badge.transform.GetSiblingIndex()); badge.transform.SetParent(badgeBack.transform, false);
            var choices = new GameObject("Choices", typeof(RectTransform), typeof(CanvasRenderer), typeof(EditorAdChoicesGraphic));
            choices.transform.SetParent(frame, false);
            tab = Glyph<EditorRoundedImage>(transform, "Tab"); tab.Radius = 6;
            control = Glyph<EditorRoundedImage>(transform, "Control"); control.Radius = 15;
            control.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Input.Control == NativeControl.Close) Close?.Invoke(); });
            cross = Glyph<EditorCrossGraphic>(control.transform, "Cross");
            timerGlyph = Glyph<EditorNativeTimerGraphic>(control.transform, "Timer");
            count = Label(control.transform, "Countdown"); count.alignment = TextAnchor.MiddleCenter; count.fontSize = 15;
            returnPill = Glyph<EditorNativePillImage>(transform, "Return Pill"); returnPill.color = Surface;
            returnPill.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Input.Control == NativeControl.Close) Close?.Invoke(); });
            returnText = Label(returnPill.transform, "Return Label"); returnText.fontSize = 14; returnText.alignment = TextAnchor.MiddleLeft;
            returnText.horizontalOverflow = HorizontalWrapMode.Overflow;
            returnText.text = Application.productName + "   Continue to app";
            var target = UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(UnityEditor.BuildPipeline.GetBuildTargetGroup(UnityEditor.EditorUserBuildSettings.activeBuildTarget));
            // The icon wears the device's app icon shape: iOS rounds its corners, a stock Android launcher draws a circle.
            appIcon = Glyph<EditorRoundedImage>(returnPill.transform, "App Icon");
            appIcon.Radius = target == UnityEditor.Build.NamedBuildTarget.iOS ? 6 : 13;
            var icons = UnityEditor.PlayerSettings.GetIcons(target, UnityEditor.IconKind.Any);
            foreach (var texture in icons) { if (texture == null) continue; appIcon.Texture = texture; break; }
            if (appIcon.Texture == null) foreach (var texture in UnityEditor.PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, UnityEditor.IconKind.Any)) {
                if (texture == null) continue; appIcon.Texture = texture; break;
            }
            // Without a texture the graphic paints a white tile; a project without an icon shows none.
            appIcon.gameObject.SetActive(appIcon.Texture != null);
            Glyph<EditorChevronGraphic>(returnPill.transform, "Chevron");
            spinner = Glyph<EditorSpinnerGraphic>(returnPill.transform, "Spinner");
            picture = Picture();

            // A stand-in creative with its own content and edges, so its fit and the blur around it read as on a device.
            static Texture2D Picture() {
                const int width = 480, height = 270, samples = 4;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
                var pixels = new Color[width * height];
                for (var y = 0; y < height; y++) for (var x = 0; x < width; x++) {
                    var sum = Color.clear;
                    for (var sy = 0; sy < samples; sy++) for (var sx = 0; sx < samples; sx++)
                        sum += Scene((x + (sx + .5f) / samples) / width, (y + (sy + .5f) / samples) / height);
                    pixels[y * width + x] = sum / (samples * samples);
                }
                // Clamped: a repeating texture blends its top row into the bottom edge.
                texture.SetPixels(pixels); texture.wrapMode = TextureWrapMode.Clamp; texture.Apply();
                return texture;

                // Sky, sun, two hills and a field; v runs up, the sun's distance is in heights.
                static Color Scene(float u, float v) {
                    var color = Color.Lerp(new(.86f, .93f, 1f), new(.36f, .62f, .95f), v);
                    if (new Vector2((u - .725f) * 16 / 9f, v - .71f).magnitude <= .133f) color = new(1f, .8f, .26f);
                    if (v < .378f + .333f * (1 - Mathf.Abs(u - .3f) / .3f)) color = new(.2f, .5f, .34f);
                    if (v < .289f + .244f * (1 - Mathf.Abs(u - .72f) / .28f)) color = new(.13f, .4f, .27f);
                    if (v < .178f) color = new(.32f, .62f, .3f);
                    return color;
                }
            }
        }

        // The countdown is kept across relayouts, so a resize never shows a stale digit.
        internal void Apply(int remaining) { this.remaining = remaining; Apply(); }

        internal void Apply() {
            if (!built) Build();
            var canvas = GetComponentInParent<Canvas>();
            var measure = new EditorNativeTextMeasure(canvas ? canvas.scaleFactor : 1);
            this.measure = measure;
            Input.ReturnWidth = measure.Width(NativeTextRole.Advertiser, returnText.fontSize, Application.productName + "   Continue to app") + 82;
            Result = NativeLayout.Layout(Input, measure);
            var r = Result;
            var group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = r.Renderable ? 1 : 0; group.interactable = group.blocksRaycasts = r.Renderable;
            frame.gameObject.SetActive(r.Renderable);
            Set(frame, r.Frame, 0, Top);
            frameShape.color = Color.clear;
            var pixel = 1.0 / (canvas ? canvas.scaleFactor : 1);
            Paint(backing, r.Frame.Inset(pixel), true, r.Frame); backing.color = Surface; backing.Radius = (float)Math.Max(0, r.Radius - pixel);
            var copy = r.HasMedia ? r.Info : r.Frame;
            Paint(surface, copy, !copy.Empty, r.Frame); surface.color = Surface; surface.Radii = Corners(copy, r); surface.Hard = Inner(copy, r.Frame);
            var source = r.CreativeKind == NativeCreative.Icon ? Icon : picture;
            if (source != seenTexture) { seenTexture = source; if (blurred) DestroyImmediate(blurred); blurred = Blur(source); }
            Paint(blur, r.Media, r.HasMedia, r.Frame); blur.Texture = blurred; blur.Radii = Corners(r.Media, r); blur.Hard = Inner(r.Media, r.Frame);
            if (source) blur.UvRect = Fill(source.width / (float)source.height, r.Media);
            if (source) source.filterMode = FilterMode.Trilinear;
            Paint(creative, r.Creative, r.HasMedia, r.Frame); creative.texture = source;
            Paint(veil, r.Frame, r.Veil, r.Frame); veil.Radius = (float)r.Radius;
            Paint(icon, r.Icon, r.HasIcon, r.Frame); icon.texture = Icon;
            LabelAt(headline, NativeTextRole.Headline, Input.Headline, r.Headline, r.HasHeadline, r.HeadlineSize, r.HeadlineLines);
            LabelAt(advertiser, NativeTextRole.Advertiser, Input.Advertiser, r.Advertiser, r.HasAdvertiser, r.AdvertiserSize, 1);
            LabelAt(body, NativeTextRole.Body, Input.Body, r.Body, r.HasBody, r.BodySize, r.BodyLines);
            Paint(actionShape, r.Action, r.HasAction, r.Frame); actionShape.color = Primary;
            action.color = Color.white; action.fontSize = (int)r.ActionSize; action.fontStyle = FontStyle.Bold;
            action.text = measure.Ellipsis(NativeTextRole.Action, r.ActionSize, Input.Action, r.Action.W, 1);
            action.alignment = TextAnchor.MiddleCenter; Stretch(action.rectTransform);
            Paint(badge.transform.parent.GetComponent<Image>(), r.Badge, true, r.Frame); Stretch(badge.rectTransform);
            Set((RectTransform)frame.Find("Choices"), r.Choices, r.Frame.X, r.Frame.Y);
            Paint(tab, r.Tab, r.HasTab, new(0, Top, 0, 0)); tab.color = Surface;
            Paint(control, r.Control, r.HasControl, new(0, Top, 0, 0));
            control.color = ControlDisc;
            cross.color = count.color = Color.white;
            cross.gameObject.SetActive(Input.Control == NativeControl.Close); Stretch(cross.rectTransform);
            timerGlyph.gameObject.SetActive(Input.Control == NativeControl.Timer); timerGlyph.color = cross.color; Stretch(timerGlyph.rectTransform);
            count.gameObject.SetActive(Input.Control == NativeControl.Timer); count.text = remaining.ToString(); Stretch(count.rectTransform);
            Paint(returnPill, r.ReturnPill, r.HasReturnPill, new(0, Top, 0, 0)); returnPill.color = Surface;
            returnText.color = Ink; Set(returnText.rectTransform, new(46, 0, Math.Max(0, r.ReturnPill.W - Input.InsetRight - 82), r.ReturnPill.H));
            returnText.text = measure.Ellipsis(NativeTextRole.Advertiser, returnText.fontSize, Application.productName + "   Continue to app", returnText.rectTransform.rect.width, 1);
            Set(appIcon.rectTransform, new(12, 11, 26, 26));
            var chevron = returnPill.transform.Find("Chevron").GetComponent<Graphic>();
            chevron.color = Ink; chevron.gameObject.SetActive(Input.Control == NativeControl.Close);
            Set(chevron.rectTransform, new(r.ReturnPill.W - Input.InsetRight - 32, 14, 20, 20));
            spinner.gameObject.SetActive(Input.Control == NativeControl.Timer); spinner.color = Ink;
            Set(spinner.rectTransform, new(r.ReturnPill.W - Input.InsetRight - 32, 14, 20, 20));
        }

        private void LabelAt(Text view, NativeTextRole role, string text, NativeRect rect, bool visible, double size, int lines) {
            view.fontSize = (int)size; view.fontStyle = EditorNativeTextMeasure.Style(role);
            view.color = Result.Veil ? Color.white : role == NativeTextRole.Headline ? Ink : Gray;
            view.alignment = Result.ListingStyle == NativeListingStyle.Column ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            view.text = visible ? measure.Ellipsis(role, size, text, rect.W, lines) : "";
            Paint(view, rect, visible, Result.Frame);
        }
        private static Rect Fill(float aspect, NativeRect rect) {
            if (rect.Empty) return new(0, 0, 1, 1);
            var ratio = (float)(rect.W / rect.H);
            return aspect > ratio ? new((1 - ratio / aspect) / 2, 0, ratio / aspect, 1) : new(0, (1 - aspect / ratio) / 2, 1, aspect / ratio);
        }
        private static Texture2D Blur(Texture source) {
            if (!source) return null;
            var rt = RenderTexture.GetTemporary(48, 48, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Texture2D result;
            try {
                Graphics.Blit(source, rt); RenderTexture.active = rt;
                result = new Texture2D(48, 48, TextureFormat.RGBA32, true);
                result.ReadPixels(new(0, 0, 48, 48), 0, 0);
            } finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); }
            var pixels = result.GetPixels();
            for (var pass = 0; pass < 3; pass++) {
                var next = new Color[pixels.Length];
                for (var y = 0; y < 48; y++) for (var x = 0; x < 48; x++) {
                    var value = Color.clear;
                    for (var dy = -2; dy <= 2; dy++) for (var dx = -2; dx <= 2; dx++) value += pixels[Mathf.Clamp(y + dy, 0, 47) * 48 + Mathf.Clamp(x + dx, 0, 47)];
                    next[y * 48 + x] = value / 25;
                }
                pixels = next;
            }
            result.SetPixels(pixels); result.Apply(); result.wrapMode = TextureWrapMode.Clamp; return result;
        }
        private static Image Box(Transform parent, string name, Color color) {
            var view = Glyph<Image>(parent, name); view.color = color;
            return view;
        }

        // The frame's radius on each corner of the rect that lies on one of the frame's corners, square elsewhere.
        private static Vector4 Corners(NativeRect rect, NativeLayoutResult r) {
            var frame = r.Frame; var radius = (float)r.Radius;
            bool top = Near(rect.Y, frame.Y), bottom = Near(rect.Bottom, frame.Bottom), left = Near(rect.X, frame.X), right = Near(rect.Right, frame.Right);
            return new(top && right ? radius : 0, top && left ? radius : 0, bottom && left ? radius : 0, bottom && right ? radius : 0);

            static bool Near(double a, double b) => Math.Abs(a - b) < .5;
        }

        // The sides of a rect inside the frame, which meet another piece of it rather than the host: right, top, left, bottom.
        private static Vector4 Inner(NativeRect rect, NativeRect frame) => new(
            Math.Abs(rect.Right - frame.Right) < .5 ? 0 : 1, Math.Abs(rect.Y - frame.Y) < .5 ? 0 : 1,
            Math.Abs(rect.X - frame.X) < .5 ? 0 : 1, Math.Abs(rect.Bottom - frame.Bottom) < .5 ? 0 : 1);
        private static RawImage Raw(Transform parent, string name) => Glyph<RawImage>(parent, name);
        private static T Glyph<T>(Transform parent, string name) where T : Graphic {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T)); root.transform.SetParent(parent, false);
            var graphic = root.GetComponent<T>(); graphic.raycastTarget = true; return graphic;
        }
        private static Text Label(Transform parent, string name) {
            var text = Glyph<Text>(parent, name); text.font = EditorNativeTextMeasure.Font; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.lineSpacing = 1; return text;
        }
        private static void Paint(Graphic graphic, NativeRect rect, bool visible, NativeRect origin) {
            graphic.gameObject.SetActive(visible); Set(graphic.rectTransform, rect, origin.X, origin.Y);
        }
        internal static void Set(RectTransform rect, NativeRect value, double x = 0, double y = 0) {
            rect.anchorMin = rect.anchorMax = rect.pivot = new(0, 1);
            rect.anchoredPosition = new((float)(value.X - x), (float)(y - value.Y)); rect.sizeDelta = new((float)value.W, (float)value.H);
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDestroy() { if (picture) DestroyImmediate(picture); if (blurred) DestroyImmediate(blurred); }
    }

    internal sealed class EditorNativeTimerGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear(); var rect = rectTransform.rect;
            // From twelve o'clock clockwise round to nine, as on Android and iOS; angles here run counterclockwise.
            var radius  = Mathf.Min(rect.width, rect.height) * .4f;
            var feather = EditorShapes.Feather(this);
            EditorShapes.Arc(mesh, rect.center, radius, 180, 450, 1.5f, color, 48, feather);
            // Round ends, as both platforms cap the stroke.
            EditorShapes.Circle(mesh, rect.center + Vector2.left * radius, 1.5f, color, 12, feather);
            EditorShapes.Circle(mesh, rect.center + Vector2.up * radius, 1.5f, color, 12, feather);
        }
    }

    internal sealed class EditorNativeStarGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear(); var rect = rectTransform.rect; var radius = Mathf.Min(rect.width, rect.height) / 2;
            var previous = rect.center + new Vector2(0, radius);
            for (var i = 1; i <= 10; i++) {
                var angle = (90 + i * 36) * Mathf.Deg2Rad;
                var next = rect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * (i % 2 == 0 ? 1 : .42f);
                EditorShapes.Triangle(mesh, rect.center, previous, next, color); previous = next;
            }
        }
    }

    internal sealed class EditorNativePlaceholderIconGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear(); var rect = rectTransform.rect; var radius = Mathf.Min(rect.width, rect.height) * .12f;
            foreach (var offset in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(0, 1) })
                EditorShapes.Circle(mesh, rect.center + offset * radius * 1.8f, radius, color);
        }
    }

    internal sealed class EditorNativePillImage : Image {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear(); var rect = rectTransform.rect;
            var radius = Mathf.Min(24, rect.height / 2);
            var center = rect.center;
            var previous = new Vector2(rect.xMax, rect.yMax);
            var start = new Vector2(rect.xMin + radius, rect.yMax);
            EditorShapes.Triangle(mesh, center, previous, start, color); previous = start;
            for (var i = 1; i <= 24; i++) {
                var angle = (90 + i * 180f / 24) * Mathf.Deg2Rad;
                var next = new Vector2(rect.xMin + radius + Mathf.Cos(angle) * radius, rect.center.y + Mathf.Sin(angle) * radius);
                EditorShapes.Triangle(mesh, center, previous, next, color); previous = next;
            }
            var end = new Vector2(rect.xMax, rect.yMin);
            EditorShapes.Triangle(mesh, center, previous, end, color);
            EditorShapes.Triangle(mesh, center, end, new(rect.xMax, rect.yMax), color);
        }
    }
}