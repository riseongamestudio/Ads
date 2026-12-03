using UnityEngine;
using UnityEngine.UI;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    internal sealed class EditorRoundedStencilImage : Image {
        internal float cornerRadius;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            if (cornerRadius <= 0f) { base.OnPopulateMesh(mesh); return; }
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var radius = Mathf.Min(cornerRadius, Mathf.Min(rect.width, rect.height) / 2f);
            var scale = canvas != null ? canvas.scaleFactor : 1f;
            var segments = Mathf.Clamp(Mathf.CeilToInt(radius * scale), 12, 128);
            mesh.AddVert(rect.center, color, new Vector2(.5f, .5f));
            var points = 4 * (segments + 1);
            for (var corner = 0; corner < 4; ++corner) {
                var center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                        corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                for (var step = 0; step <= segments; ++step) {
                    var angle = (corner * 90f + step * 90f / segments) * Mathf.Deg2Rad;
                    var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    mesh.AddVert(p, color, new Vector2(.5f, .5f));
                }
            }
            for (var i = 0; i < points; ++i) mesh.AddTriangle(0, i + 1, (i + 1) % points + 1);
        }
    }

    // Keep UV0, vertex colors and the graphic's own texture intact.
    internal sealed class EditorRoundedCoverage : BaseMeshEffect, IMaterialModifier {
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
                    shader = Shader.Find("Hidden/RiseOn/NativePreviewRounded"),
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