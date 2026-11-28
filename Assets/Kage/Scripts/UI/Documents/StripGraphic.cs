using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// A ribbon along a path whose width changes from point to point (SAN-150: a blade's cut in stone, deep through the middle and thin at its
    /// ends). Points are in px from the node's top-left, y down, as <see cref="PolyLine"/>'s are; each point's width is its own. Built as a
    /// strip of quads, so it never fails to fill however thin or long it is.
    /// </summary>
    public sealed class StripGraphic : MaskableGraphic
    {
        [SerializeField] Vector2[] pts = new Vector2[0];
        [SerializeField] float[] widths = new float[0];

        public void Set(Vector2[] points, float[] width, Color c)
        {
            pts = points; widths = width; color = c;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (pts == null || widths == null || pts.Length < 2 || widths.Length < pts.Length) return;
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                var dir = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = new Vector2(-dir.y, dir.x);
                float half = widths[i] * 0.5f;
                var a = pts[i] + nrm * half;
                var b = pts[i] - nrm * half;
                vh.AddVert(new Vector3(a.x, -a.y, 0f), color, Vector2.zero);
                vh.AddVert(new Vector3(b.x, -b.y, 0f), color, Vector2.zero);
            }
            for (int i = 0; i + 1 < n; i++)
            {
                int k = i * 2;
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k + 1, k + 3, k + 2);
            }
        }
    }
}
