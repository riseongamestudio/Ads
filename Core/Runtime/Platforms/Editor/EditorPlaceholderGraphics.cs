using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RiseOn.Ads.Platforms.Editor {
    /// <summary>A placeholder's creative: a diagonal gradient between two colors, under soft light discs, as a promo card is drawn.</summary>
    internal sealed class EditorMediaGraphic : MaskableGraphic {
        private static readonly Color glow = new(1, 1, 1, .09f);

        // Each disc as its center's share of the box and its radius's share of the box's shorter side.
        private static readonly Vector3[] glows = { new(.86f, .82f, .42f), new(.1f, .12f, .3f), new(.7f, .05f, .16f) };

        // The copy's longer side in pixels before its blur, the samples a pixel takes along each side, and the blur's passes and radius: the device's.
        private const int CopyLongSide = 48;
        private const int Samples      = 4;
        private const int BlurPasses   = 3;
        private const int BlurRadius   = 2;
        // The share of a line of text its glyphs cover: what is left of a word once a blur has melted it.
        private const float Ink = .35f;

        public Color From = new(.2f, .22f, .3f, 1);
        public Color To   = new(.35f, .38f, .5f, 1);

        // The device's blurred copy of the creative that a picture stands on where it meets a rounded edge: the creative as drawn - its blues, its
        // discs, its words - shrunk to a few dozen pixels and box-blurred, as the device blurs its copy.
        public bool BlurredCopy;

        // The creative a copy is of, which it is centered on as the device's.
        public RectTransform Creative;

        private Rect creativeSeen;
        private Texture2D copy;
        private readonly Vector3[] corners = new Vector3[4];

        public override Texture mainTexture => BlurredCopy && copy ? copy : s_WhiteTexture;

        // The creative moves with the layout, the copy's own rect not always.
        private void LateUpdate() {
            if (BlurredCopy && Creative && CreativeRect() != creativeSeen) SetVerticesDirty();
        }

        protected override void OnDestroy() {
            base.OnDestroy();
            if (copy) DestroyImmediate(copy);
        }

        // The creative in this graphic's own space.
        private Rect CreativeRect() {
            Creative.GetWorldCorners(corners);
            Vector2 min = rectTransform.InverseTransformPoint(corners[0]);
            Vector2 max = rectTransform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var side = Mathf.Min(rect.width, rect.height);
            Vector2 At(float x, float y) => new(Mathf.Lerp(rect.xMin, rect.xMax, x), Mathf.Lerp(rect.yMin, rect.yMax, y));

            if (BlurredCopy) {
                creativeSeen = Creative ? CreativeRect() : default;
                var seen  = creativeSeen.width > 0 && creativeSeen.height > 0;
                var field = seen ? EditorShapes.CopyAround(creativeSeen, rect) : rect;
                Copy(this, seen ? creativeSeen.size : rect.size);
                var start = mesh.currentVertCount;
                foreach (var (x, y) in new[] { (rect.xMin, rect.yMin), (rect.xMin, rect.yMax), (rect.xMax, rect.yMax), (rect.xMax, rect.yMin) }) {
                    mesh.AddVert(new Vector3(x, y), color, Uv(field, x, y));
                }

                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);
                return;
            }

            EditorShapes.Diagonal(mesh, rect, From, To);
            foreach (var disc in glows) EditorShapes.Circle(mesh, At(disc.x, disc.y), side * disc.z, glow, 48);

            // The copy laid over its field, the band cutting it.
            static Vector2 Uv(Rect field, float x, float y) => new((x - field.xMin) / field.width, (y - field.yMin) / field.height);

            // The creative of the given size drawn small - the gradient, the discs, each line of its text as the light its glyphs shed - then blurred.
            static void Copy(EditorMediaGraphic context, Vector2 size) {
                var scale  = CopyLongSide / Mathf.Max(size.x, size.y);
                var width  = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
                var height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
                var lines  = Lines(context);
                var pixels = new Color[width * height];
                for (var y = 0; y < height; ++y) {
                    for (var x = 0; x < width; ++x) {
                        var sum = Color.clear;
                        for (var sy = 0; sy < Samples; ++sy) {
                            for (var sx = 0; sx < Samples; ++sx) {
                                sum += Drawn(context, new Vector2((x + (sx + .5f) / Samples) / width, (y + (sy + .5f) / Samples) / height), size, lines);
                            }
                        }

                        pixels[y * width + x] = sum / (Samples * Samples);
                    }
                }

                var scratch = new Color[pixels.Length];
                for (var pass = 0; pass < BlurPasses; ++pass) {
                    BoxBlur(pixels, scratch, width, height, 1, width);
                    BoxBlur(scratch, pixels, height, width, width, 1);
                }

                if (!context.copy || context.copy.width != width || context.copy.height != height) {
                    if (context.copy) DestroyImmediate(context.copy);
                    context.copy = new Texture2D(width, height, TextureFormat.RGBA32, false, QualitySettings.activeColorSpace is ColorSpace.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                }

                context.copy.SetPixels(pixels);
                context.copy.Apply();
                // Geometry can replace the texture without a material rebuild.
                context.canvasRenderer.SetTexture(context.copy);

                // The creative's color at a point given as its share of the creative.
                static Color Drawn(EditorMediaGraphic context, Vector2 at, Vector2 size, List<(Rect Box, Color Color)> lines) {
                    var linear = QualitySettings.activeColorSpace is ColorSpace.Linear;
                    var color = Color.Lerp(linear ? context.From.linear : context.From, linear ? context.To.linear : context.To, (at.x + at.y) / 2);
                    var side  = Mathf.Min(size.x, size.y);
                    foreach (var disc in glows) {
                        if (((at - new Vector2(disc.x, disc.y)) * size).magnitude <= side * disc.z) color = Over(color, glow);
                    }

                    foreach (var (box, ink) in lines) {
                        if (box.Contains(at)) color = Over(color, ink);
                    }

                    return color;

                    static Color Over(Color under, Color over) {
                        var mixed = Color.Lerp(under, QualitySettings.activeColorSpace is ColorSpace.Linear ? over.linear : over, over.a);
                        mixed.a = 1;
                        return mixed;
                    }
                }

                // Each line of text on the creative: the box its glyphs take, as a share of the creative, and their color at the share of it they cover.
                static List<(Rect Box, Color Color)> Lines(EditorMediaGraphic context) {
                    var lines = new List<(Rect, Color)>();
                    if (!context.Creative) return lines;

                    var creative = context.Creative.rect;
                    foreach (var text in context.Creative.GetComponentsInChildren<Text>()) {
                        if (!text.enabled || string.IsNullOrEmpty(text.text)) continue;

                        var box    = text.rectTransform.rect;
                        var width  = Mathf.Min(box.width, text.preferredWidth);
                        var height = Mathf.Min(box.height, text.preferredHeight);
                        var anchor = (int) text.alignment;
                        var x      = Mathf.Lerp(box.xMin, box.xMax - width, anchor % 3 / 2f);
                        var y      = Mathf.Lerp(box.yMax - height, box.yMin, anchor / 3 / 2f);
                        var min = Share(context, text, creative, x, y);
                        var max = Share(context, text, creative, x + width, y + height);
                        lines.Add((Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y)),
                                   new Color(text.color.r, text.color.g, text.color.b, text.color.a * Ink)));
                    }

                    return lines;

                    static Vector2 Share(EditorMediaGraphic context, Text text, Rect creative, float px, float py) {
                        Vector2 local = context.Creative.InverseTransformPoint(text.rectTransform.TransformPoint(new Vector3(px, py)));
                        return new Vector2((local.x - creative.xMin) / creative.width, (local.y - creative.yMin) / creative.height);
                    }
                }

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

    /// <summary>
    /// The AdChoices mark's glyph as the pack's native ads show it on a device: a cyan i in a ring, the same in either appearance, over its chip.
    /// </summary>
    internal sealed class EditorAdChoicesGraphic : MaskableGraphic {
        private Texture2D glyph;
        private int seenWidth, seenHeight;
        public override Texture mainTexture => glyph != null ? glyph : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            var rect = GetPixelAdjustedRect();
            var scale = canvas != null ? canvas.scaleFactor : 1f;
            var width = Mathf.Clamp(Mathf.CeilToInt(rect.width * scale), 2, 256);
            var height = Mathf.Clamp(Mathf.CeilToInt(rect.height * scale), 2, 256);
            if (glyph == null || width != seenWidth || height != seenHeight) {
                if (glyph != null) DestroyImmediate(glyph);
                seenWidth = width; seenHeight = height;
                glyph = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color[width * height];
                var side = Mathf.Min(width, height);
                // Sample edge coverage at the rendered size, as in the native preview.
                for (var y = 0; y < height; ++y) for (var x = 0; x < width; ++x) {
                    var coverage = 0f;
                    for (var sy = 0; sy < 4; ++sy) for (var sx = 0; sx < 4; ++sx) {
                        var at = new Vector2(x + (sx + .5f) / 4f, y + (sy + .5f) / 4f);
                        var p = (at - new Vector2(width, height) / 2f) / side;
                        var ring = Mathf.Abs(p.magnitude - .32f) <= .056f;
                        var dot = Vector2.Distance(p, new(0f, .144f)) <= .06f;
                        var stem = Vector2.Distance(p, new(0f, Mathf.Clamp(p.y, -.16f, .032f))) <= .048f;
                        if (ring || dot || stem) coverage += 1f / 16f;
                    }
                    pixels[y * width + x] = new Color(0f, .68f, .8f, coverage);
                }
                glyph.SetPixels(pixels);
                glyph.Apply();
            }
            mesh.Clear();
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.up);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.one);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.right);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
            canvasRenderer.SetTexture(glyph);
        }

        protected override void OnDestroy() {
            if (glyph != null) DestroyImmediate(glyph);
            base.OnDestroy();
        }
    }

    /// <summary>
    /// A close cross of two strokes, drawn rather than typed, as fonts draw ✕ each their own way.<br/>
    /// One mark for every close of every format, AdMob.Native's and the device's included: Google's own, measured on a device, ink across 44% of its disc in strokes a tenth of it.
    /// </summary>
    internal sealed class EditorCrossGraphic : MaskableGraphic {
        // Shares of the disc's side: a stroke's center line from the middle to its end, and half its width; the round ends add the half width to the ink.
        private const float Reach      = .17f;
        private const float HalfStroke = .05f;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect   = GetPixelAdjustedRect();
            var reach  = Mathf.Min(rect.width, rect.height) * Reach;
            var stroke = Mathf.Min(rect.width, rect.height) * HalfStroke;
            EditorShapes.Line(mesh, rect.center + new Vector2(-reach, -reach), rect.center + new Vector2(reach, reach), stroke, color);
            EditorShapes.Line(mesh, rect.center + new Vector2(-reach, reach), rect.center + new Vector2(reach, -reach), stroke, color);
        }
    }

    /// <summary>A chevron pointing right, the way on to something: two round-ended strokes.</summary>
    internal sealed class EditorChevronGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect   = GetPixelAdjustedRect();
            var side   = Mathf.Min(rect.width, rect.height);
            var stroke = side * .07f;
            var tip    = rect.center + new Vector2(side * .14f, 0);
            EditorShapes.Line(mesh, tip + new Vector2(-side * .26f, side * .28f), tip, stroke, color);
            EditorShapes.Line(mesh, tip + new Vector2(-side * .26f, -side * .28f), tip, stroke, color);
        }
    }

    /// <summary>A video's controls: pause or play, and a speaker with waves or a muted cross.</summary>
    internal sealed class EditorVideoGlyphGraphic : MaskableGraphic {
        public bool Pause;
        internal bool paused;
        internal bool muted;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var side = Mathf.Min(rect.width, rect.height);
            Vector2 At(float x, float y) => rect.center + new Vector2(x, y) * side;
            if (Pause) {
                if (paused) {
                    EditorShapes.Triangle(mesh, At(-.2f, .32f), At(.3f, 0), At(-.2f, -.32f), color);
                    return;
                }

                EditorShapes.Quad(mesh, Rect.MinMaxRect(At(-.22f, -.3f).x, At(-.22f, -.3f).y, At(-.07f, .3f).x, At(-.07f, .3f).y), color, color);
                EditorShapes.Quad(mesh, Rect.MinMaxRect(At(.07f, -.3f).x, At(.07f, -.3f).y, At(.22f, .3f).x, At(.22f, .3f).y), color, color);
                return;
            }

            EditorShapes.Quad(mesh, Rect.MinMaxRect(At(-.36f, -.12f).x, At(-.36f, -.12f).y, At(-.2f, .12f).x, At(-.2f, .12f).y), color, color);
            EditorShapes.Triangle(mesh, At(-.2f, .12f), At(.04f, .32f), At(.04f, -.32f), color);
            EditorShapes.Triangle(mesh, At(-.2f, .12f), At(.04f, -.32f), At(-.2f, -.12f), color);
            if (muted) {
                EditorShapes.Line(mesh, At(.14f, .12f), At(.36f, -.12f), side * .05f, color);
                EditorShapes.Line(mesh, At(.14f, -.12f), At(.36f, .12f), side * .05f, color);
                return;
            }

            EditorShapes.Arc(mesh, At(.04f, 0), side * .18f, -50, 50, side * .035f, color);
            EditorShapes.Arc(mesh, At(.04f, 0), side * .32f, -50, 50, side * .035f, color);
        }
    }

    /// <summary>A loading spinner: three quarters of a ring, turning once a second in real time, as the game may be paused under it.</summary>
    internal sealed class EditorSpinnerGraphic : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect   = GetPixelAdjustedRect();
            var radius = Mathf.Min(rect.width, rect.height) * .4f;
            EditorShapes.Arc(mesh, rect.center, radius, 0, 270, radius * .14f, color);
        }

        private void Update() {
            rectTransform.localEulerAngles = new Vector3(0, 0, -Time.realtimeSinceStartup * 360 % 360);
        }
    }

    /// <summary>Hands its size to a placeholder's layout once built and each time it changes, as when the Game view turns from tall to wide.</summary>
    internal sealed class EditorResized : UIBehaviour {
        public Action<Vector2> Resized;

        private Vector2 laidOut;

        private void LateUpdate() {
            Check();
        }

        public void Check() {
            var size = ((RectTransform) transform).rect.size;
            if (size == laidOut || size.x <= 0 || size.y <= 0) return;

            laidOut = size;
            Resized?.Invoke(size);
        }
    }

    /// <summary>For a layout group: a height that follows the width at a ratio, as a picture of fixed proportions takes.</summary>
    internal sealed class EditorAspectHeight : UIBehaviour, ILayoutElement {
        public float Ratio = 9 / 16f;
        // Takes the column's spare height too, past its ratio.
        public bool Flexible;

        private RectTransform Rect => (RectTransform) transform;

        public float minWidth       => -1;
        public float preferredWidth => -1;
        public float flexibleWidth  => -1;
        public float minHeight      => Rect.rect.width * Ratio;
        public float preferredHeight => Rect.rect.width * Ratio;
        public float flexibleHeight => Flexible ? 1 : -1;
        public int   layoutPriority => 1;

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
    }

    internal static class EditorShapes {
        private static readonly Dictionary<int, Sprite> rounded = new();
        private static readonly Dictionary<(int, int), Sprite> rings = new();

        public static void Quad(VertexHelper mesh, Rect rect, Color bottom, Color top) {
            var start = mesh.currentVertCount;
            Vertex(mesh, new Vector2(rect.xMin, rect.yMin), bottom);
            Vertex(mesh, new Vector2(rect.xMin, rect.yMax), top);
            Vertex(mesh, new Vector2(rect.xMax, rect.yMax), top);
            Vertex(mesh, new Vector2(rect.xMax, rect.yMin), bottom);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        // From the bottom left corner to the top right one.
        // A creative's copy as the device places it: centered on the creative, its shape, no smaller than it, and over the whole band.
        public static Rect CopyAround(Rect creative, Rect band) {
            var center = creative.center;
            var scale = Mathf.Max(1, 2 * Mathf.Max(Mathf.Max(center.x - band.xMin, band.xMax - center.x) / creative.width,
                                                    Mathf.Max(center.y - band.yMin, band.yMax - center.y) / creative.height));
            var size = creative.size * scale;
            return new Rect(center - size / 2, size);
        }

        // The rect's part of the diagonal gradient laid over the field: from at the field's bottom left corner to to at its top right.
        public static void Diagonal(VertexHelper mesh, Rect rect, Color from, Color to, Rect field) {
            Color At(float x, float y) => Color.LerpUnclamped(from, to, ((x - field.xMin) / field.width + (y - field.yMin) / field.height) / 2);
            var start = mesh.currentVertCount;
            Vertex(mesh, new Vector2(rect.xMin, rect.yMin), At(rect.xMin, rect.yMin));
            Vertex(mesh, new Vector2(rect.xMin, rect.yMax), At(rect.xMin, rect.yMax));
            Vertex(mesh, new Vector2(rect.xMax, rect.yMax), At(rect.xMax, rect.yMax));
            Vertex(mesh, new Vector2(rect.xMax, rect.yMin), At(rect.xMax, rect.yMin));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        public static void Diagonal(VertexHelper mesh, Rect rect, Color from, Color to) {
            var middle = Color.Lerp(from, to, .5f);
            var start  = mesh.currentVertCount;
            Vertex(mesh, new Vector2(rect.xMin, rect.yMin), from);
            Vertex(mesh, new Vector2(rect.xMin, rect.yMax), middle);
            Vertex(mesh, new Vector2(rect.xMax, rect.yMax), to);
            Vertex(mesh, new Vector2(rect.xMax, rect.yMin), middle);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        public static void Triangle(VertexHelper mesh, Vector2 first, Vector2 second, Vector2 third, Color color) {
            var start = mesh.currentVertCount;
            Vertex(mesh, first, color);
            Vertex(mesh, second, color);
            Vertex(mesh, third, color);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        public static void Circle(VertexHelper mesh, Vector2 center, float radius, Color color, int segments = 24) {
            var start = mesh.currentVertCount;
            Vertex(mesh, center, color);
            for (var i = 0; i < segments; i++) {
                var angle = i * Mathf.PI * 2 / segments;
                Vertex(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color);
            }

            for (var i = 0; i < segments; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        // A band along a circle between two angles in degrees, counterclockwise from the right.
        public static void Arc(VertexHelper mesh, Vector2 center, float radius, float from, float to, float halfWidth, Color color, int segments = 32) {
            var start = mesh.currentVertCount;
            for (var i = 0; i <= segments; i++) {
                var angle = Mathf.Lerp(from, to, i / (float) segments) * Mathf.Deg2Rad;
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vertex(mesh, center + along * (radius - halfWidth), color);
                Vertex(mesh, center + along * (radius + halfWidth), color);
            }

            for (var i = 0; i < segments; i++) {
                var at = start + i * 2;
                mesh.AddTriangle(at, at + 1, at + 3);
                mesh.AddTriangle(at + 3, at + 2, at);
            }
        }

        public static void Ring(VertexHelper mesh, Vector2 center, float radius, float halfWidth, Color color) => Arc(mesh, center, radius, 0, 360, halfWidth, color, 48);

        // A bar from one point to another, as wide as twice the half-width.
        public static void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float halfWidth, Color color) {
            var side  = Vector2.Perpendicular((to - from).normalized) * halfWidth;
            var start = mesh.currentVertCount;
            Vertex(mesh, from - side, color);
            Vertex(mesh, from + side, color);
            Vertex(mesh, to + side, color);
            Vertex(mesh, to - side, color);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        // A stroke with round ends.
        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float halfWidth, Color color) {
            Stroke(mesh, from, to, halfWidth, color);
            Circle(mesh, from, halfWidth, color, 12);
            Circle(mesh, to, halfWidth, color, 12);
        }

        // A white box with corners of the radius in pixels, nine-sliced at it, its edge smoothed over one pixel; drawn once per radius.
        public static Sprite Rounded(int radius) {
            if (rounded.TryGetValue(radius, out var sprite) && sprite != null) return sprite;

            var size   = radius * 2 + 2;
            var half   = size / 2f;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++) {
                for (var x = 0; x < size; x++) {
                    var dx    = Mathf.Max(Mathf.Abs(x + .5f - half) - (half - radius), 0);
                    var dy    = Mathf.Max(Mathf.Abs(y + .5f - half) - (half - radius), 0);
                    var alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte) Mathf.RoundToInt(alpha * 255));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            sprite           = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            rounded[radius]  = sprite;
            return sprite;
        }

        // A white ring of the width in pixels along the edge of a box with corners of the radius, nine-sliced at it, its edges smoothed over one pixel;
        // drawn once per radius and width.
        public static Sprite RoundedRing(int radius, int width) {
            var key = (radius, width);
            if (rings.TryGetValue(key, out var sprite) && sprite != null) return sprite;

            var size   = radius * 2 + 2;
            var half   = size / 2f;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++) {
                for (var x = 0; x < size; x++) {
                    var dx    = Mathf.Max(Mathf.Abs(x + .5f - half) - (half - radius), 0);
                    var dy    = Mathf.Max(Mathf.Abs(y + .5f - half) - (half - radius), 0);
                    // How far in from the edge, across the corner's curve or straight in along a side.
                    var inside = dx > 0 && dy > 0 ? radius - Mathf.Sqrt(dx * dx + dy * dy) : radius - Mathf.Max(dx, dy);
                    var alpha  = Mathf.Clamp01(inside + .5f) * Mathf.Clamp01(width + .5f - inside);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte) Mathf.RoundToInt(alpha * 255));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            sprite           = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            rings[key]       = sprite;
            return sprite;
        }

        private static void Vertex(VertexHelper mesh, Vector2 position, Color color) {
            var vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color    = color;
            mesh.AddVert(vertex);
        }
    }

    // Keep UV0, vertex colors and the graphic's own texture intact.
    internal sealed class EditorCardCoverage : BaseMeshEffect, IMaterialModifier {
        private RectTransform panel;
        private float radius, inset;
        private Vector4 occluder;
        private Material coverage;

        internal void Configure(RectTransform value, float cornerRadius, float edgeInset, Vector4 coveredRect) {
            panel = value;
            radius = Mathf.Min(cornerRadius, Mathf.Min(value.rect.width, value.rect.height) / 2f);
            inset = edgeInset;
            occluder = coveredRect;
            graphic.SetVerticesDirty();
            graphic.SetMaterialDirty();
        }

        public Material GetModifiedMaterial(Material baseMaterial) {
            if (!IsActive() || panel == null) return baseMaterial;
            if (coverage == null) {
                coverage = new Material(baseMaterial) {
                    shader = Shader.Find("Hidden/RiseOn/PlaceholderRounded"),
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            coverage.SetVector("_PanelHalfSize", new Vector4(panel.rect.width / 2f - inset, panel.rect.height / 2f - inset, 0f, 0f));
            coverage.SetFloat("_PanelRadius", Mathf.Max(0f, radius - inset));
            coverage.SetVector("_BaseOccluder", occluder);
            return coverage;
        }

        public override void ModifyMesh(VertexHelper mesh) {
            if (!IsActive() || panel == null) return;
            var vertex = new UIVertex();
            for (var i = 0; i < mesh.currentVertCount; ++i) {
                mesh.PopulateUIVertex(ref vertex, i);
                Vector2 local = panel.InverseTransformPoint(transform.TransformPoint(vertex.position));
                local -= panel.rect.center;
                vertex.uv1 = new Vector4(local.x, local.y, 0f, 0f);
                mesh.SetUIVertex(vertex, i);
            }
        }

        protected override void OnDestroy() {
            if (coverage != null) DestroyImmediate(coverage);
            base.OnDestroy();
        }
    }
}