using UnityEngine;
using UnityEngine.UI;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    // Sample the chip and ring at their actual output resolution.
    internal sealed class EditorAdChoicesGraphic : MaskableGraphic {
        private Texture2D chip;
        private int seenWidth, seenHeight;
        private bool seenApple;
        public override Texture mainTexture => chip != null ? chip : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            var rect = GetPixelAdjustedRect();
            var scale = canvas != null ? canvas.scaleFactor : 1f;
            var width = Mathf.Clamp(Mathf.CeilToInt(rect.width * scale), 2, 256);
            var height = Mathf.Clamp(Mathf.CeilToInt(rect.height * scale), 2, 256);
            var apple = UnityEditor.EditorUserBuildSettings.activeBuildTarget is UnityEditor.BuildTarget.iOS;
            if (chip == null || width != seenWidth || height != seenHeight || apple != seenApple) {
                if (chip != null) DestroyImmediate(chip);
                seenWidth = width; seenHeight = height; seenApple = apple;
                chip = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color[width * height];
                var side = Mathf.Min(width, height);
                var radius = apple ? Mathf.Min(4f * scale, side / 2f) : 0f;
                var ink = new Color(0f, .68f, .8f);
                var background = new Color(.918f, .918f, .918f);
                for (var y = 0; y < height; ++y) for (var x = 0; x < width; ++x) {
                    var sum = Color.clear;
                    for (var sy = 0; sy < 4; ++sy) for (var sx = 0; sx < 4; ++sx) {
                        var at = new Vector2(x + (sx + .5f) / 4f, y + (sy + .5f) / 4f);
                        var p = (at - new Vector2(width, height) / 2f) / (side * .8f);
                        var ring = Mathf.Abs(p.magnitude - .4f) <= .07f;
                        var dot = Vector2.Distance(p, new(0f, .18f)) <= .075f;
                        var stem = Vector2.Distance(p, new(0f, Mathf.Clamp(p.y, -.2f, .04f))) <= .06f;
                        var pixel = ring || dot || stem ? ink : background;
                        var q = new Vector2(Mathf.Abs(at.x - width / 2f), Mathf.Abs(at.y - height / 2f)) - new Vector2(width, height) / 2f + Vector2.one * radius;
                        var distance = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                        pixel.a = distance <= 0f ? 1f : 0f;
                        // Accumulate premultiplied color for a clean chip edge.
                        sum += new Color(pixel.r * pixel.a, pixel.g * pixel.a, pixel.b * pixel.a, pixel.a) / 16f;
                    }
                    if (sum.a > 0f) { sum.r /= sum.a; sum.g /= sum.a; sum.b /= sum.a; }
                    pixels[y * width + x] = sum;
                }
                chip.SetPixels(pixels);
                chip.Apply();
            }
            mesh.Clear();
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.up);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.one);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.right);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
            canvasRenderer.SetTexture(chip);
        }

        protected override void OnDestroy() {
            if (chip != null) DestroyImmediate(chip);
            base.OnDestroy();
        }
    }
}