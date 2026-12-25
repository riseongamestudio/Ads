using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Ads {
    /// <summary>A ring that empties as the countdown runs. Its color is <c>color</c>, the track's <c>border-color</c> and its thickness <c>--ring-width</c>.</summary>
    [UxmlElement]
    public sealed partial class AdBreakRing : VisualElement {
        private static readonly CustomStyleProperty<float> width = new("--ring-width");

        private float left = 1;
        private float thickness = 3;

        /// <summary>1 for full, 0 for empty.</summary>
        internal float Left {
            set {
                left = value;
                MarkDirtyRepaint();
            }
        }

        public AdBreakRing() {
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(style => {
                if (style.customStyle.TryGetValue(width, out var value)) thickness = value;
                MarkDirtyRepaint();
            });
        }

        private void Draw(MeshGenerationContext context) {
            var painter = context.painter2D;
            var center  = new Vector2(layout.width, layout.height) / 2;
            var radius  = (Mathf.Min(layout.width, layout.height) - thickness) / 2;
            if (radius <= 0) return;

            painter.lineWidth = thickness;
            painter.lineCap   = LineCap.Round;
            Arc(resolvedStyle.borderTopColor, 1);
            if (left > 0) Arc(resolvedStyle.color, left);

            void Arc(Color color, float amount) {
                painter.strokeColor = color;
                painter.BeginPath();
                painter.Arc(center, radius, -90, -90 + 360 * amount);
                painter.Stroke();
            }
        }
    }
}