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
        private bool blurredCopy;

        // The device's blurred copy of the creative that a picture stands on
        // where it meets a rounded edge: the same blues, without the discs a
        // blur would melt.
        internal bool BlurredCopy {
            get => blurredCopy;
            set {
                blurredCopy = value;
                SetVerticesDirty();
            }
        }

        // The creative a copy is of, which it is centred on as the
        // device's: the creative's gradient run on past its edges.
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

        // A copy as the device places it: centred on the creative, its
        // shape, no smaller than it, and over the whole band.
        private static Rect CopyAround(Rect creative, Rect band) {
            var centre = creative.center;
            var scale = Mathf.Max(
                1f
              , 2f * Mathf.Max(
                    Mathf.Max(centre.x - band.xMin, band.xMax - centre.x)
                            / creative.width
                  , Mathf.Max(centre.y - band.yMin, band.yMax - centre.y)
                            / creative.height));
            var size = creative.size * scale;
            return new(centre - size / 2f, size);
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
            // The gradient's field: the graphic itself, or for a copy the
            // creative drawn larger around its own centre.
            creativeSeen = blurredCopy && creative ? CreativeRect() : default;
            var field = creativeSeen.width > 0f && creativeSeen.height > 0f
                    ? CopyAround(creativeSeen, rect)
                    : rect;
            Color At(float x, float y) => Color.LerpUnclamped(
                fromColor
              , toColor
              , ((x - field.xMin) / field.width
                        + (y - field.yMin) / field.height) / 2f);
            var start = vertexHelper.currentVertCount;
            vertexHelper.AddVert(
                new(rect.xMin, rect.yMin)
              , At(rect.xMin, rect.yMin)
              , new(0f, 0f));
            vertexHelper.AddVert(
                new(rect.xMin, rect.yMax)
              , At(rect.xMin, rect.yMax)
              , new(0f, 1f));
            vertexHelper.AddVert(
                new(rect.xMax, rect.yMax)
              , At(rect.xMax, rect.yMax)
              , new(1f, 1f));
            vertexHelper.AddVert(
                new(rect.xMax, rect.yMin)
              , At(rect.xMax, rect.yMin)
              , new(1f, 0f));
            vertexHelper.AddTriangle(start, start + 1, start + 2);
            vertexHelper.AddTriangle(start + 2, start + 3, start);
            if (blurredCopy) return;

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
        }

    }
}