using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RiseOn.Ads.Platforms.Editor {
    /// <summary>A sample creative and its small, blurred backdrop.</summary>
    internal sealed class EditorMediaGraphic : MaskableGraphic {
        // Keep the sample discs recognizable through the native blur.
        private static readonly Color glow = new(1, 1, 1, .24f);
        private static readonly Vector3[] glows = { new(.86f, .82f, .42f), new(.1f, .12f, .3f), new(.7f, .05f, .16f) };

        // Android/iOS: 48 sample pixels, radius two, three box passes; no dimming.
        private const int CopyLongSide = 48;
        private const int Samples = 4;
        private const int BlurPasses = 3;
        private const int BlurRadius = 2;
        private const float Ink = .35f;

        public Color From = new(.2f, .22f, .3f, 1);
        public Color To = new(.35f, .38f, .5f, 1);
        public bool BlurredCopy;
        public RectTransform Creative;

        private Rect creativeSeen;
        private RectTransform sourceSeen;
        private EditorMediaGraphic source;
        private Texture2D copy;
        private Color[] pixels, scratch, ground, ink;
        private readonly Vector3[] corners = new Vector3[4];
        private readonly Vector3[] discs = new Vector3[glows.Length];
        private float playbackTime, copiedTime = -1;

        public override Texture mainTexture => BlurredCopy && copy ? copy : s_WhiteTexture;

        // The player supplies elapsed video time, including pauses.
        internal void SetPlaybackTime(float time) {
            if (playbackTime.Equals(time)) return;
            playbackTime = time;
            SetVerticesDirty();
        }

        private void LateUpdate() {
            if (!BlurredCopy) return;
            if (Creative && (Creative != sourceSeen || CreativeRect() != creativeSeen)) {
                SetVerticesDirty();
                return;
            }
            if (copy && source && !copiedTime.Equals(source.playbackTime)) RefreshCopy();
        }

        protected override void OnDestroy() {
            if (copy) DestroyImmediate(copy);
            base.OnDestroy();
        }

        private Rect CreativeRect() {
            Creative.GetWorldCorners(corners);
            Vector2 min = rectTransform.InverseTransformPoint(corners[0]);
            Vector2 max = rectTransform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (BlurredCopy) {
                creativeSeen = Creative ? CreativeRect() : default;
                if (Creative != sourceSeen) {
                    sourceSeen = Creative;
                    source = Creative ? Creative.GetComponentInChildren<EditorMediaGraphic>() : null;
                }
                var seen = creativeSeen.width > 0 && creativeSeen.height > 0;
                var field = seen ? EditorShapes.CopyAround(creativeSeen, rect) : rect;
                PrepareCopy(this, seen ? creativeSeen.size : rect.size);
                RefreshCopy();
                mesh.AddVert(new Vector3(rect.xMin, rect.yMin), color, Uv(field, rect.xMin, rect.yMin));
                mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Uv(field, rect.xMin, rect.yMax));
                mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Uv(field, rect.xMax, rect.yMax));
                mesh.AddVert(new Vector3(rect.xMax, rect.yMin), color, Uv(field, rect.xMax, rect.yMin));
                mesh.AddTriangle(0, 1, 2);
                mesh.AddTriangle(2, 3, 0);
                return;
            }

            EditorShapes.Diagonal(mesh, rect, From, To);
            PositionDiscs(playbackTime);
            var side = Mathf.Min(rect.width, rect.height);
            foreach (var disc in discs) {
                var center = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, disc.x), Mathf.Lerp(rect.yMin, rect.yMax, disc.y));
                EditorShapes.Circle(mesh, center, side * disc.z, glow, 48);
            }

            static Vector2 Uv(Rect field, float x, float y) => new((x - field.xMin) / field.width, (y - field.yMin) / field.height);

            // Only layout changes rebuild the static gradient and text coverage.
            static void PrepareCopy(EditorMediaGraphic context, Vector2 size) {
                var scale = CopyLongSide / Mathf.Max(1, Mathf.Max(size.x, size.y));
                var width = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
                var height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
                if (!context.copy || context.copy.width != width || context.copy.height != height) {
                    if (context.copy) DestroyImmediate(context.copy);
                    context.copy = new Texture2D(width, height, TextureFormat.RGBA32, false, QualitySettings.activeColorSpace is ColorSpace.Linear) {
                        wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
                    };
                    context.pixels = new Color[width * height];
                    context.scratch = new Color[context.pixels.Length];
                    context.ground = new Color[context.pixels.Length];
                    context.ink = new Color[context.pixels.Length];
                }
                var linear = QualitySettings.activeColorSpace is ColorSpace.Linear;
                var from = linear ? context.From.linear : context.From;
                var to = linear ? context.To.linear : context.To;
                Array.Clear(context.ink, 0, context.ink.Length);
                for (var y = 0; y < height; ++y) for (var x = 0; x < width; ++x)
                    context.ground[y * width + x] = Color.Lerp(from, to, ((x + .5f) / width + (y + .5f) / height) / 2);
                if (!context.Creative) return;
                var creative = context.Creative.rect;
                foreach (var text in context.Creative.GetComponentsInChildren<Text>()) {
                    if (!text.enabled || string.IsNullOrEmpty(text.text)) continue;
                    var box = text.rectTransform.rect;
                    var w = Mathf.Min(box.width, text.preferredWidth);
                    var h = Mathf.Min(box.height, text.preferredHeight);
                    var anchor = (int)text.alignment;
                    var x = Mathf.Lerp(box.xMin, box.xMax - w, anchor % 3 / 2f);
                    var y = Mathf.Lerp(box.yMax - h, box.yMin, anchor / 3 / 2f);
                    var min = Share(context.Creative, text, creative, x, y);
                    var max = Share(context.Creative, text, creative, x + w, y + h);
                    var line = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
                    var tint = linear ? text.color.linear : text.color;
                    for (var py = 0; py < height; ++py) for (var px = 0; px < width; ++px) {
                        var coverage = Mathf.Max(0, Mathf.Min((px + 1f) / width, line.xMax) - Mathf.Max(px / (float)width, line.xMin)) * width
                                     * Mathf.Max(0, Mathf.Min((py + 1f) / height, line.yMax) - Mathf.Max(py / (float)height, line.yMin)) * height;
                        var alpha = text.color.a * Ink * coverage;
                        var at = py * width + px;
                        var mixed = context.ink[at] * (context.ink[at].a * (1 - alpha)) + tint * alpha;
                        mixed.a = context.ink[at].a + alpha * (1 - context.ink[at].a);
                        // Store straight color on partially covered pixels.
                        if (mixed.a > 0) {
                            mixed.r /= mixed.a; mixed.g /= mixed.a; mixed.b /= mixed.a;
                        }
                        context.ink[at] = mixed;
                    }
                }

                static Vector2 Share(RectTransform root, Text text, Rect creative, float x, float y) {
                    Vector2 local = root.InverseTransformPoint(text.rectTransform.TransformPoint(new Vector3(x, y)));
                    return new Vector2((local.x - creative.xMin) / creative.width, (local.y - creative.yMin) / creative.height);
                }
            }
        }

        private void PositionDiscs(float time) {
            for (var i = 0; i < glows.Length; ++i) {
                var disc = glows[i];
                disc.x += .1f * (Mathf.Sin(time * .5f + i * 2) - Mathf.Sin(i * 2));
                disc.y += .08f * (Mathf.Sin(time * .4f + i) - Mathf.Sin(i));
                discs[i] = disc;
            }
        }

        // Reuse the sample, scratch and texture on every video frame.
        private void RefreshCopy() {
            copiedTime = source ? source.playbackTime : 0;
            PositionDiscs(copiedTime);
            var width = copy.width;
            var height = copy.height;
            var side = Mathf.Min(width, height);
            for (var y = 0; y < height; ++y) for (var x = 0; x < width; ++x) {
                var at = y * width + x;
                var value = ground[at];
                foreach (var disc in discs) {
                    var dx = x + .5f - disc.x * width;
                    var dy = y + .5f - disc.y * height;
                    var radius = side * disc.z;
                    var distance = dx * dx + dy * dy;
                    if (distance >= (radius + .71f) * (radius + .71f)) continue;
                    var coverage = 1f;
                    if (distance > Mathf.Max(0, radius - .71f) * Mathf.Max(0, radius - .71f)) {
                        var hits = 0;
                        for (var sy = 0; sy < Samples; ++sy) for (var sx = 0; sx < Samples; ++sx) {
                            var px = dx + (sx + .5f) / Samples - .5f;
                            var py = dy + (sy + .5f) / Samples - .5f;
                            if (px * px + py * py <= radius * radius) ++hits;
                        }
                        coverage = hits / (float)(Samples * Samples);
                    }
                    value = Color.Lerp(value, Color.white, glow.a * coverage);
                }
                value = Color.Lerp(value, ink[at], ink[at].a);
                value.a = 1;
                pixels[at] = value;
            }
            for (var pass = 0; pass < BlurPasses; ++pass) {
                BoxBlur(pixels, scratch, width, height, 1, width);
                BoxBlur(scratch, pixels, height, width, width, 1);
            }
            copy.SetPixels(pixels);
            copy.Apply(false, false);
            canvasRenderer.SetTexture(copy);

            static void BoxBlur(Color[] from, Color[] to, int length, int lines, int step, int lineStep) {
                // Sliding sums keep the same clamped kernel; samples are opaque.
                for (var line = 0; line < lines; ++line) {
                    var start = line * lineStep;
                    var first = from[start];
                    var red = first.r * (BlurRadius + 1);
                    var green = first.g * (BlurRadius + 1);
                    var blue = first.b * (BlurRadius + 1);
                    for (var k = 1; k <= BlurRadius; ++k) {
                        var sample = from[start + Mathf.Min(k, length - 1) * step];
                        red += sample.r; green += sample.g; blue += sample.b;
                    }
                    const float Weight = 1f / (2 * BlurRadius + 1);
                    for (var i = 0; i < length; ++i) {
                        to[start + i * step] = new Color(red * Weight, green * Weight, blue * Weight, 1);
                        var leaving = from[start + Mathf.Max(i - BlurRadius, 0) * step];
                        var entering = from[start + Mathf.Min(i + BlurRadius + 1, length - 1) * step];
                        red += entering.r - leaving.r;
                        green += entering.g - leaving.g;
                        blue += entering.b - leaving.b;
                    }
                }
            }
        }
    }

    /// <summary>
    /// The AdChoices mark as the SDK draws it on a device: a cyan i in a ring on a white rounded tile, the same in either appearance.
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
                    float coverage = 0f, tile = 0f;
                    for (var sy = 0; sy < 4; ++sy) for (var sx = 0; sx < 4; ++sx) {
                        var at = new Vector2(x + (sx + .5f) / 4f, y + (sy + .5f) / 4f);
                        var p = (at - new Vector2(width, height) / 2f) / side;
                        var ring = Mathf.Abs(p.magnitude - .32f) <= .056f;
                        var dot = Vector2.Distance(p, new(0f, .144f)) <= .06f;
                        var stem = Vector2.Distance(p, new(0f, Mathf.Clamp(p.y, -.16f, .032f))) <= .048f;
                        if (ring || dot || stem) coverage += 1f / 16f;
                        // The tile: a square of the mark's side with corners rounded by a fifth of it.
                        if (new Vector2(Mathf.Max(Mathf.Abs(p.x) - .3f, 0f), Mathf.Max(Mathf.Abs(p.y) - .3f, 0f)).magnitude <= .2f) tile += 1f / 16f;
                    }
                    var ink = Color.Lerp(Color.white, new Color(0f, .68f, .8f), coverage / Mathf.Max(tile, coverage, 1e-4f));
                    ink.a = Mathf.Max(tile, coverage);
                    pixels[y * width + x] = ink;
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
    /// One mark for every close of every format, AdMob.Native's and the device's included: arms of 5 and strokes of 3 on the 30 disc, as Android and iOS draw them.
    /// </summary>
    internal sealed class EditorCrossGraphic : MaskableGraphic {
        // Shares of the disc's side: a stroke's center line from the middle to its end, and half its width; the round ends add the half width to the ink.
        private const float Reach      = 1 / 6f;
        private const float HalfStroke = .05f;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect   = GetPixelAdjustedRect();
            var reach  = Mathf.Min(rect.width, rect.height) * Reach;
            var stroke = Mathf.Min(rect.width, rect.height) * HalfStroke;
            var feather = EditorShapes.Feather(this);
            EditorShapes.Line(mesh, rect.center + new Vector2(-reach, -reach), rect.center + new Vector2(reach, reach), stroke, color, feather);
            EditorShapes.Line(mesh, rect.center + new Vector2(-reach, reach), rect.center + new Vector2(reach, -reach), stroke, color, feather);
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
            var feather = EditorShapes.Feather(this);
            EditorShapes.Line(mesh, tip + new Vector2(-side * .26f, side * .28f), tip, stroke, color, feather);
            EditorShapes.Line(mesh, tip + new Vector2(-side * .26f, -side * .28f), tip, stroke, color, feather);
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
            // The arc turns, not the transform, which would turn around its pivot.
            var start = -(Time.realtimeSinceStartup % 1) * 360;
            EditorShapes.Arc(mesh, rect.center, radius, start, start + 270, radius * .14f, color, 32, EditorShapes.Feather(this));
        }

        private void Update() {
            SetVerticesDirty();
        }
    }

    /// <summary>A texture inside a rounded rectangle, its edge faded over a pixel; a stencil mask would leave the curve jagged.</summary>
    internal sealed class EditorRoundedImage : MaskableGraphic {
        private const int Steps = 12;
        private Texture texture;
        private Vector4 radii;
        private Rect uv = new(0, 0, 1, 1);
        private Vector4 hard;

        public override Texture mainTexture => texture ? texture : s_WhiteTexture;

        internal Texture Texture {
            get => texture;
            set { texture = value; SetMaterialDirty(); }
        }

        internal float Radius { set => Radii = Vector4.one * value; }

        /// <summary>Each corner's radius: top right, top left, bottom left, bottom right.</summary>
        internal Vector4 Radii {
            get => radii;
            set { radii = value; SetVerticesDirty(); }
        }

        internal Rect UvRect {
            get => uv;
            set { uv = value; SetVerticesDirty(); }
        }

        /// <summary>Sides drawn without the feather, where the shape meets another one edge to edge: right, top, left, bottom.<br/>
        /// Two feathers on one seam leave a line that neither side's colour explains.</summary>
        internal Vector4 Hard {
            get => hard;
            set { hard = value; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect  = GetPixelAdjustedRect();
            var limit = Mathf.Min(rect.width, rect.height) / 2;
            var edge  = EditorShapes.Feather(this);
            var corners = new[] { new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin) };
            var inward  = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            mesh.AddVert(Vertex(rect.center, rect, uv, color, 1));
            for (var k = 0; k < 4; k++) {
                var round  = Mathf.Min(radii[k], limit);
                var center = corners[k] + inward[k] * round;
                for (var i = 0; i <= Steps; i++) {
                    var angle  = (k * 90 + i * 90f / Steps) * Mathf.Deg2Rad;
                    var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    // The side this normal faces: the corner's first side up to its middle, the next one after.
                    var width  = hard[2 * i < Steps ? k : (k + 1) % 4] > 0 ? 0 : edge;
                    mesh.AddVert(Vertex(center + normal * Mathf.Max(0, round - width), rect, uv, color, 1));
                    mesh.AddVert(Vertex(center + normal * (round + width), rect, uv, color, width > 0 ? 0 : 1));
                }
            }

            const int Count = 4 * (Steps + 1);
            for (var i = 0; i < Count; i++) {
                int inner = 1 + 2 * i, next = 1 + 2 * ((i + 1) % Count);
                mesh.AddTriangle(0, inner, next);
                mesh.AddTriangle(inner, inner + 1, next + 1);
                mesh.AddTriangle(inner, next + 1, next);
            }

            static UIVertex Vertex(Vector2 position, Rect rect, Rect uv, Color color, float alpha) {
                var vertex = UIVertex.simpleVert;
                vertex.position = position;
                vertex.uv0      = new Vector2(uv.x + (position.x - rect.xMin) / rect.width * uv.width, uv.y + (position.y - rect.yMin) / rect.height * uv.height);
                color.a        *= alpha;
                vertex.color    = color;
                return vertex;
            }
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
        public float maxWidth => -1;
        public float maxHeight => -1;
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

        // Half a screen pixel in the graphic's units: a feather this wide either side of an edge smooths it at any canvas scale.
        public static float Feather(Graphic graphic) => .5f / (graphic.canvas ? graphic.canvas.scaleFactor : 1);

        public static void Circle(VertexHelper mesh, Vector2 center, float radius, Color color, int segments = 24, float feather = 0) {
            var start  = mesh.currentVertCount;
            var stride = feather > 0 ? 2 : 1;
            Vertex(mesh, center, color);
            for (var i = 0; i < segments; i++) {
                var angle = i * Mathf.PI * 2 / segments;
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vertex(mesh, center + along * Mathf.Max(0, radius - feather), color);
                if (feather > 0) Vertex(mesh, center + along * (radius + feather), Faded(color));
            }

            for (var i = 0; i < segments; i++) {
                int inner = start + 1 + i * stride, next = start + 1 + (i + 1) % segments * stride;
                mesh.AddTriangle(start, inner, next);
                if (feather <= 0) continue;
                mesh.AddTriangle(inner, inner + 1, next + 1);
                mesh.AddTriangle(next + 1, next, inner);
            }
        }

        // A band along a circle between two angles in degrees, counterclockwise from the right.
        public static void Arc(VertexHelper mesh, Vector2 center, float radius, float from, float to, float halfWidth, Color color, int segments = 32, float feather = 0) {
            var bands = Bands(halfWidth, feather);
            var start = mesh.currentVertCount;
            for (var i = 0; i <= segments; i++) {
                var angle = Mathf.Lerp(from, to, i / (float) segments) * Mathf.Deg2Rad;
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                foreach (var (offset, solid) in bands) Vertex(mesh, center + along * (radius + offset), solid ? color : Faded(color));
            }

            Strips(mesh, start, bands.Length, segments);
        }

        public static void Ring(VertexHelper mesh, Vector2 center, float radius, float halfWidth, Color color) {
            Arc(mesh, center, radius, 0, 360, halfWidth, color, 48);
        }

        // A bar from one point to another, as wide as twice the half-width.
        public static void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float halfWidth, Color color, float feather = 0) {
            var bands = Bands(halfWidth, feather);
            var side  = Vector2.Perpendicular((to - from).normalized);
            var start = mesh.currentVertCount;
            foreach (var end in new[] { from, to })
                foreach (var (offset, solid) in bands) Vertex(mesh, end + side * offset, solid ? color : Faded(color));
            Strips(mesh, start, bands.Length, 1);
        }

        // A stroke with round ends.
        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float halfWidth, Color color, float feather = 0) {
            Stroke(mesh, from, to, halfWidth, color, feather);
            Circle(mesh, from, halfWidth, color, 12, feather);
            Circle(mesh, to, halfWidth, color, 12, feather);
        }

        // Offsets across a band of the half-width from its middle line, inked or clear; a feather fades each side over its width.
        private static (float Offset, bool Solid)[] Bands(float halfWidth, float feather) => feather > 0
            ? new[] { (-halfWidth - feather, false), (Mathf.Min(0, feather - halfWidth), true), (Mathf.Max(0, halfWidth - feather), true), (halfWidth + feather, false) }
            : new[] { (-halfWidth, true), (halfWidth, true) };

        // Quads between rows of the band's vertices, one row per step along it.
        private static void Strips(VertexHelper mesh, int start, int width, int steps) {
            for (var i = 0; i < steps; i++)
                for (var j = 0; j < width - 1; j++) {
                    int at = start + i * width + j, next = at + width;
                    mesh.AddTriangle(at, at + 1, next + 1);
                    mesh.AddTriangle(next + 1, next, at);
                }
        }

        private static Color Faded(Color color) => new(color.r, color.g, color.b, 0);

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
}