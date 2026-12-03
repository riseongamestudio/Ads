using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    // The test creative: AdMob's blues on a diagonal under soft light
    // discs, as a promo card is drawn. The discs stay inside the box, as
    // nothing here clips them.
    internal sealed class EditorMediaGraphic : MaskableGraphic {
        private const int GlowSegments = 48;

        private static readonly Color fromColor =
                new(0.09f, 0.28f, 0.66f, 1f);
        private static readonly Color toColor =
                new(0.26f, 0.52f, 0.96f, 1f);
        private static readonly Color glowColor =
                new(1f, 1f, 1f, 0.09f);
        // The copy's longer side in pixels before its blur, the samples a
        // pixel takes along each side, and the blur's passes and radius: the
        // device's.
        private const int CopyLongSide = 48;
        private const int Samples = 4;
        private const int BlurPasses = 3;
        private const int BlurRadius = 2;
        // The share of a line of text its glyphs cover: what is left of a
        // word once a blur has melted it.
        private const float Ink = 0.35f;
        private bool blurredCopy;
        private Texture2D copy;
        private Texture2D iconPixels;
        internal bool IconCopy { get; set; }

        // The device's blurred copy of the creative that a picture stands on
        // where it meets a rounded edge: the creative as drawn - its blues,
        // its discs, its words - shrunk to a few dozen pixels and
        // box-blurred, as the device blurs its copy.
        internal bool BlurredCopy {
            get => blurredCopy;
            set {
                blurredCopy = value;
                SetVerticesDirty();
            }
        }

        // The creative a copy is of, which it is centered on as the
        // device's.
        internal RectTransform Creative {
            get => creative;
            set {
                creative = value;
                SetVerticesDirty();
            }
        }

        private RectTransform creative;
        private Rect creativeSeen;
        private readonly Vector3[] corners = new Vector3[4];

        public override Texture mainTexture =>
                blurredCopy && copy ? copy : s_WhiteTexture;

        protected override void OnDestroy() {
            base.OnDestroy();
            if (copy) DestroyImmediate(copy);
            if (iconPixels) DestroyImmediate(iconPixels);
        }

        // The creative moves with the layout, the copy's own rect not
        // always.
        private void LateUpdate() {
            if (blurredCopy && creative && CreativeRect() != creativeSeen) {
                SetVerticesDirty();
            }
        }

        // The creative in this graphic's own space.
        private Rect CreativeRect() {
            creative.GetWorldCorners(corners);
            Vector2 min = rectTransform.InverseTransformPoint(corners[0]);
            Vector2 max = rectTransform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // A copy as the device places it: centered on the creative, its
        // shape, no smaller than it, and over the whole band.
        private static Rect CopyAround(Rect creative, Rect band) {
            var center = creative.center;
            var scale = Mathf.Max(
                1f
              , 2f * Mathf.Max(
                    Mathf.Max(center.x - band.xMin, band.xMax - center.x)
                            / creative.width
                  , Mathf.Max(center.y - band.yMin, band.yMax - center.y)
                            / creative.height));
            var size = creative.size * scale;
            return new(center - size / 2f, size);
        }

        // Each disc as its center's share of the box and its radius's
        // share of the box's shorter side.
        private static readonly Vector3[] glows = {
            new(0.78f, 0.70f, 0.18f)
          , new(0.20f, 0.26f, 0.16f)
          , new(0.62f, 0.16f, 0.10f)
        };

        protected override void OnPopulateMesh(VertexHelper vertexHelper) {
            vertexHelper.Clear();
            var rect = GetPixelAdjustedRect();
            if (blurredCopy) {
                PopulateCopy(this, vertexHelper, rect);
                return;
            }

            var start = vertexHelper.currentVertCount;
            vertexHelper.AddVert(
                new(rect.xMin, rect.yMin)
              , At(rect, rect.xMin, rect.yMin)
              , new(0f, 0f));
            vertexHelper.AddVert(
                new(rect.xMin, rect.yMax)
              , At(rect, rect.xMin, rect.yMax)
              , new(0f, 1f));
            vertexHelper.AddVert(
                new(rect.xMax, rect.yMax)
              , At(rect, rect.xMax, rect.yMax)
              , new(1f, 1f));
            vertexHelper.AddVert(
                new(rect.xMax, rect.yMin)
              , At(rect, rect.xMax, rect.yMin)
              , new(1f, 0f));
            vertexHelper.AddTriangle(start, start + 1, start + 2);
            vertexHelper.AddTriangle(start + 2, start + 3, start);

            var side = Mathf.Min(rect.width, rect.height);
            foreach (var glow in glows) {
                EditorGraphicUtility.AddCircle(
                    vertexHelper
                  , new(
                        Mathf.Lerp(rect.xMin, rect.xMax, glow.x)
                      , Mathf.Lerp(rect.yMin, rect.yMax, glow.y))
                  , side * glow.z
                  , glowColor
                  , GlowSegments);
            }

            static Color At(Rect rect, float x, float y) => Color.Lerp(
                fromColor
              , toColor
              , ((x - rect.xMin) / rect.width
                        + (y - rect.yMin) / rect.height) / 2f);

            // The copy laid over its field - the creative drawn larger around
            // its own center - the band cutting it.
            static void PopulateCopy(EditorMediaGraphic context, VertexHelper vertexHelper, Rect rect) {
                context.creativeSeen = context.creative ? context.CreativeRect() : default;
                var seen = context.creativeSeen.width > 0f && context.creativeSeen.height > 0f;
                var field = seen ? CopyAround(context.creativeSeen, rect) : rect;
                DrawCopy(context, seen ? context.creativeSeen.size : rect.size);
                var start = vertexHelper.currentVertCount;
                foreach (var (x, y) in new[] {
                    (rect.xMin, rect.yMin)
                  , (rect.xMin, rect.yMax)
                  , (rect.xMax, rect.yMax)
                  , (rect.xMax, rect.yMin)
                }) {
                    vertexHelper.AddVert(
                        new Vector3(x, y)
                      , context.color
                      , new Vector2(
                            (x - field.xMin) / field.width
                          , (y - field.yMin) / field.height));
                }

                vertexHelper.AddTriangle(start, start + 1, start + 2);
                vertexHelper.AddTriangle(start + 2, start + 3, start);

                // The creative of the given size drawn small - the gradient, the
                // discs, each line of its text as the light its glyphs shed - then
                // blurred.
                static void DrawCopy(EditorMediaGraphic context, Vector2 size) {
                    var scale = CopyLongSide / Mathf.Max(size.x, size.y);
                    var width = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
                    var height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
                    var lines = Lines(context);
                    var pixels = new Color[width * height];
                    for (var y = 0; y < height; ++y) {
                        for (var x = 0; x < width; ++x) {
                            var sum = Color.clear;
                            for (var sy = 0; sy < Samples; ++sy) {
                                for (var sx = 0; sx < Samples; ++sx) {
                                    sum += Drawn(
                                        new(
                                            (x + (sx + 0.5f) / Samples) / width
                                          , (y + (sy + 0.5f) / Samples) / height)
                                      , size
                                      , lines);
                                }
                            }

                            pixels[y * width + x] = context.IconCopy
                                    ? IconPixels(context).GetPixelBilinear((x + .5f) / width, (y + .5f) / height)
                                    : sum / (Samples * Samples);
                        }
                    }

                    var scratch = new Color[pixels.Length];
                    for (var pass = 0; pass < BlurPasses; ++pass) {
                        BoxBlur(pixels, scratch, width, height, 1, width);
                        BoxBlur(scratch, pixels, height, width, width, 1);
                    }

                    if (!context.copy || context.copy.width != width || context.copy.height != height) {
                        if (context.copy) DestroyImmediate(context.copy);
                        context.copy = new(width, height, TextureFormat.RGBA32, false, QualitySettings.activeColorSpace is ColorSpace.Linear) {
                            wrapMode = TextureWrapMode.Clamp
                          , filterMode = FilterMode.Bilinear
                          , hideFlags = HideFlags.HideAndDontSave
                        };
                    }

                    context.copy.SetPixels(pixels);
                    context.copy.Apply();
                    // Geometry can replace the texture without a material rebuild.
                    context.canvasRenderer.SetTexture(context.copy);

                    static Texture2D IconPixels(EditorMediaGraphic context) {
                        if (context.iconPixels) return context.iconPixels;
                        var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorAd).Assembly);
                        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(package.assetPath + "/Editor/AdMobIcon.png");
                        var path = UnityEditor.AssetDatabase.GetAssetPath(asset);
                        context.iconPixels = new(2, 2, TextureFormat.RGBA32, false);
                        context.iconPixels.LoadImage(System.IO.File.ReadAllBytes(path));
                        return context.iconPixels;
                    }

                    // The creative's color at a point given as its share of the
                    // creative.
                    static Color Drawn(
                            Vector2 at
                          , Vector2 size
                          , List<(Rect Box, Color Color)> lines) {
                        var linear = QualitySettings.activeColorSpace is ColorSpace.Linear;
                        var drawn = Color.Lerp(
                            linear ? fromColor.linear : fromColor
                          , linear ? toColor.linear : toColor
                          , (at.x + at.y) / 2f);
                        var side = Mathf.Min(size.x, size.y);
                        foreach (var glow in glows) {
                            var offset = (at - new Vector2(glow.x, glow.y)) * size;
                            if (offset.magnitude <= side * glow.z) {
                                drawn = Over(drawn, glowColor);
                            }
                        }

                        foreach (var (box, ink) in lines) {
                            if (box.Contains(at)) drawn = Over(drawn, ink);
                        }

                        return drawn;

                        static Color Over(Color under, Color over) {
                            var mixed = Color.Lerp(
                                under
                              , QualitySettings.activeColorSpace is ColorSpace.Linear ? over.linear : over
                              , over.a);
                            mixed.a = 1f;
                            return mixed;
                        }
                    }

                    // Each line of text on the creative: the box its glyphs take, as a
                    // share of the creative, and their color at the share of it they
                    // cover.
                    static List<(Rect Box, Color Color)> Lines(EditorMediaGraphic context) {
                        var lines = new List<(Rect, Color)>();
                        if (!context.creative) return lines;

                        var whole = context.creative.rect;
                        foreach (var text in context.creative.GetComponentsInChildren<Text>()) {
                            if (!text.enabled || string.IsNullOrEmpty(text.text)) continue;

                            var box = text.rectTransform.rect;
                            var width = Mathf.Min(box.width, text.preferredWidth);
                            var height = Mathf.Min(box.height, text.preferredHeight);
                            var anchor = (int) text.alignment;
                            var x = Mathf.Lerp(box.xMin, box.xMax - width, anchor % 3 / 2f);
                            var y = Mathf.Lerp(box.yMax - height, box.yMin, anchor / 3 / 2f);
                            var min = Share(context, text, whole, x, y);
                            var max = Share(context, text, whole, x + width, y + height);
                            lines.Add((
                                Rect.MinMaxRect(
                                    Mathf.Min(min.x, max.x)
                                  , Mathf.Min(min.y, max.y)
                                  , Mathf.Max(min.x, max.x)
                                  , Mathf.Max(min.y, max.y))
                              , new Color(
                                    text.color.r
                                  , text.color.g
                                  , text.color.b
                                  , text.color.a * Ink)));
                        }

                        return lines;

                        static Vector2 Share(EditorMediaGraphic context, Text text, Rect whole, float px, float py) {
                            Vector2 local = context.creative.InverseTransformPoint(
                                text.rectTransform.TransformPoint(new Vector3(px, py)));
                            return new(
                                (local.x - whole.xMin) / whole.width
                              , (local.y - whole.yMin) / whole.height);
                        }
                    }

                    // One pass along each line: the mean of the pixels within the
                    // radius, the edge pixel standing in past the ends.
                    static void BoxBlur(
                            Color[] from
                          , Color[] to
                          , int length
                          , int lines
                          , int step
                          , int lineStep) {
                        for (var line = 0; line < lines; ++line) {
                            var start = line * lineStep;
                            for (var i = 0; i < length; ++i) {
                                var sum = Color.clear;
                                for (var k = -BlurRadius; k <= BlurRadius; ++k) {
                                    sum += from[
                                        start + Mathf.Clamp(i + k, 0, length - 1) * step];
                                }

                                to[start + i * step] = sum / (2 * BlurRadius + 1);
                            }
                        }
                    }
                }
            }

        }



    }

    // Round at output resolution so small tiles keep a smooth edge.
    internal sealed class EditorIconGraphic : RawImage {
        private Texture source;
        private Texture2D readable, rounded;
        private int seenWidth, seenHeight;

        public override Texture mainTexture {
            get {
                var scale = canvas != null ? canvas.scaleFactor : 1f;
                var width = Mathf.Clamp(Mathf.RoundToInt(rectTransform.rect.width * scale), 2, 1024);
                var height = Mathf.Clamp(Mathf.RoundToInt(rectTransform.rect.height * scale), 2, 1024);
                if (source != texture) {
                    source = texture;
                    if (readable) DestroyImmediate(readable);
                    var path = UnityEditor.AssetDatabase.GetAssetPath(source);
                    readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (System.IO.File.Exists(path)) readable.LoadImage(System.IO.File.ReadAllBytes(path));
                    seenWidth = 0;
                }
                if (!readable) return base.mainTexture;
                if (width != seenWidth || height != seenHeight) {
                    seenWidth = width;
                    seenHeight = height;
                    if (rounded) DestroyImmediate(rounded);
                    rounded = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear,
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    var pixels = new Color[width * height];
                    var half = new Vector2(width, height) / 2f;
                    var radius = Mathf.Min(width, height) * .22f;
                    for (var y = 0; y < height; ++y) {
                        for (var x = 0; x < width; ++x) {
                            var p = new Vector2(x + .5f, y + .5f) - half;
                            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + Vector2.one * radius;
                            var distance = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                            var pixel = readable.GetPixelBilinear((x + .5f) / width, (y + .5f) / height);
                            pixel.a *= Mathf.Clamp01(.5f - distance);
                            pixels[y * width + x] = pixel;
                        }
                    }
                    rounded.SetPixels(pixels);
                    rounded.Apply();
                }
                return rounded;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            base.OnPopulateMesh(mesh);
            canvasRenderer.SetTexture(mainTexture);
        }

        protected override void OnDestroy() {
            if (readable) DestroyImmediate(readable);
            if (rounded) DestroyImmediate(rounded);
            base.OnDestroy();
        }
    }

    // The creative stays bright above a short ramp into the reading block.
    internal sealed class EditorProtectionGraphic : MaskableGraphic {
        private float blockHeight;
        internal float BlockHeight {
            set { blockHeight = value; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var solidTop = Mathf.Min(rect.yMax, rect.yMin + blockHeight);
            var rampTop = Mathf.Min(rect.yMax, solidTop + 48f);
            Band(mesh, rect, rect.yMin, solidTop, .75f, .75f);
            for (var step = 0; step < 16; ++step) {
                var from = step / 16f;
                var to = (step + 1) / 16f;
                Band(mesh, rect, Mathf.Lerp(solidTop, rampTop, from), Mathf.Lerp(solidTop, rampTop, to), .75f * (1f - from), .75f * (1f - to));
            }

            static void Band(VertexHelper mesh, Rect rect, float bottom, float top, float a, float b) {
                var start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(rect.xMin, bottom), Ink(a), Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMin, top), Ink(b), Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMax, top), Ink(b), Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMax, bottom), Ink(a), Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);

                static Color Ink(float alpha) => new(0f, 0f, 0f, QualitySettings.activeColorSpace is ColorSpace.Linear
                        ? 1f - Mathf.Pow(1f - alpha, 2.2f) : alpha);
            }
        }
    }

    // Only an overflowing row headline moves, inside its own mask.
    internal sealed class EditorRowMarquee : MonoBehaviour {
        private void Update() => Sample(Time.unscaledTime);

        internal void Sample(float elapsed) {
            var clip = (RectTransform) transform;
            if (clip.childCount == 0) return;
            var text = (RectTransform) clip.GetChild(0);
            var overflow = Mathf.Max(0f, text.rect.width - clip.rect.width);
            var travel = Mathf.Max(0f, elapsed % (overflow / 24f + 3f) - 1.5f) * 24f;
            text.anchoredPosition = new(-Mathf.Min(overflow, travel), 0f);
        }
    }

}