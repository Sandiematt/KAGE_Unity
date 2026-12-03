using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>Plays the same crown fire on the head bone and on the matching equipment portrait.</summary>
    public sealed class LegendaryHelmetFire : MonoBehaviour
    {
        // The surface atlas uses the same eye-aligned portrait crop as bake_fire.py.
        const int Left = 64, Top = 16, Width = 384, Height = 336, Columns = 8, Rows = 4;
        static readonly Dictionary<string, Material> materials = new();
        readonly Vector2[] uv = new Vector2[4];
        Mesh quad;
        RawImage image;
        int lastFrame = -1;

        static Texture2D Atlas(string id) => Resources.Load<Texture2D>("Art/Fire_" + id);

        public static void AddPart(RigDef rig, string id)
        {
            Vector2 Point(float x, float y) => KageModel.P(837 - (x - 341) * .57f, 173 + (y - 248) * .57f);
            rig.parts.Add(new PartDef
            {
                name = "HelmetFire_" + id, helmetFire = id, role = PartRole.Detail,
                bone = B.Head, order = 85, rim = false, color = Color.white, glow = 1.12f,
                pts = new[] { Point(Left, Top + Height), Point(Left + Width, Top + Height),
                    Point(Left + Width, Top), Point(Left, Top) }
            });
        }

        public static void Bind(MeshRenderer renderer, Mesh mesh, string id)
        {
            if (!materials.TryGetValue(id, out var material) || material == null)
            {
                material = new Material(MeshKit.Alpha) { name = "Helmet Fire " + id, mainTexture = Atlas(id) };
                materials[id] = material;
            }
            renderer.sharedMaterial = material;
            var fire = renderer.gameObject.AddComponent<LegendaryHelmetFire>();
            fire.quad = mesh;
            mesh.MarkDynamic();
            fire.Update();
        }

        public static void BindPortrait(RawImage portrait, string id)
        {
            var image = new GameObject("Helmet Fire", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var rt = image.rectTransform;
            rt.SetParent(portrait.rectTransform, false);
            rt.anchorMin = new Vector2(Left / 480f, 1f - (Top + Height) / 464f);
            rt.anchorMax = new Vector2((Left + Width) / 480f, 1f - Top / 464f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.texture = Atlas(id);
            image.color = portrait.color;
            var fire = image.gameObject.AddComponent<LegendaryHelmetFire>();
            fire.image = image;
            fire.Update();
        }

        void Update()
        {
            int frame = (int)(Time.unscaledTimeAsDouble * 24d % (Columns * Rows));
            if (frame == lastFrame) return;
            lastFrame = frame;
            var rect = new Rect((frame % Columns) / (float)Columns, 1f - (1 + frame / Columns) / (float)Rows,
                1f / Columns, 1f / Rows);
            if (image != null) image.uvRect = rect;
            else if (quad != null)
            {
                uv[0] = rect.min;
                uv[1] = new Vector2(rect.xMax, rect.yMin);
                uv[2] = rect.max;
                uv[3] = new Vector2(rect.xMin, rect.yMax);
                quad.uv = uv;
            }
        }

        void OnDestroy()
        {
            if (quad == null) return;
            if (Application.isPlaying) Destroy(quad);
            else DestroyImmediate(quad);
        }
    }
}
