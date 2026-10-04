using UnityEngine;
using UnityEngine.UI;

namespace PengchengUniform
{
    // True circular corners, rendered natively without bundled textures or external UI assets.
    public sealed class PanelGraphic : Image
    {
        public float Radius = 10f;
        private const int CornerSegments = 8;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Clamp(Radius, 0, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (radius <= 0)
            {
                base.OnPopulateMesh(mesh);
                return;
            }
            Vector2[] centers = {
                new Vector2(rect.xMax - radius, rect.yMin + radius),
                new Vector2(rect.xMax - radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMin + radius)
            };
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = rect.center;
            mesh.AddVert(vertex);
            for (int corner = 0; corner < centers.Length; corner++)
            {
                for (int step = 0; step <= CornerSegments; step++)
                {
                    float angle = (-90 + corner * 90 + step * 90f / CornerSegments) * Mathf.Deg2Rad;
                    vertex.position = centers[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    mesh.AddVert(vertex);
                }
            }
            int points = centers.Length * (CornerSegments + 1);
            for (int i = 0; i < points; i++)
                mesh.AddTriangle(0, i + 1, (i + 1) % points + 1);
        }
    }
}
