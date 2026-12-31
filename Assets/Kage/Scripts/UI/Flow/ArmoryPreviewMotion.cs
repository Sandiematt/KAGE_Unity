using System;
using UnityEngine;

namespace Kage
{
    /// <summary>Where the weapon illustration of the Armory's preview is at a moment, in the preview's own px (y down) and radians.</summary>
    public struct BladePose
    {
        public float X, Y, Angle, ScaleY;
    }

    /// <summary>
    /// The slow turn of the weapon illustration on the Armory's Weapons tab (JS startPreview): the blade sways by 0.08 rad about -0.48, bobs 6 px up
    /// and down and turns about its length (a vertical squash between 50% and 100%) in front of the sun. A pure function of time and the blade's drawn length.
    /// </summary>
    public static class ArmoryPreviewMotion
    {
        /// <summary>The preview canvas of the JS Armory (left 0, top 96, 1000 x 640 design px).</summary>
        public const float Width = 1000f, Height = 640f;

        /// <summary>The drawn length of a weapon: <c>min(w * 0.78, (len || 80) * 4.1)</c>.</summary>
        public static float DrawnLength(int len)
        {
            return Math.Min(Width * 0.78f, (len > 0 ? len : 80) * 4.1f);
        }

        public static BladePose At(float t, float length)
        {
            float ang = -0.48f + (float)Math.Sin(t * 0.9) * 0.08f;
            float sx = (float)Math.Cos(t * 0.7) * 0.25f + 0.75f;
            return new BladePose
            {
                Angle = ang,
                ScaleY = sx,
                X = Width * 0.5f - length * 0.42f * (float)Math.Cos(ang),
                Y = Height * 0.5f - length * 0.42f * (float)Math.Sin(ang) + (float)Math.Sin(t * 1.3) * 6f,
            };
        }
    }

    /// <summary>
    /// Casts a flat dark shadow silhouette of the previewed weapon onto the crimson sun and backdrop behind Kage on the Armory's Weapons tab
    /// (owner order 2026-12-29), swaying gently via <see cref="ArmoryPreviewMotion"/> so the held weapon stays the sole coloured weapon on screen.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ArmoryBladeSway : MonoBehaviour
    {
        struct WeaponFrame
        {
            public float PivotU, PivotV, Scale, Cx, Cy;
            public WeaponFrame(float pu, float pv, float s, float cx, float cy)
            {
                PivotU = pu; PivotV = pv; Scale = s; Cx = cx; Cy = cy;
            }
        }

        // True content centre (pivotU, pivotV in Unity UV space) and framing over the crimson sun (holder 1000 x 640, stage y 96..736)
        // so every weapon's signature shape protrudes clearly beside Kage and stays inside x [137..797], y [145..671] across the full sway.
        static readonly WeaponFrame DefaultFrame = new WeaponFrame(0.42f, 0.50f, 0.85f, 480f, 336f);
        static WeaponFrame FrameOf(string weaponId)
        {
            switch (weaponId)
            {
                case "mumei":     return new WeaponFrame(0.349f, 0.501f, 1.32f, 492f, 328f);
                case "kagetsu":   return new WeaponFrame(0.334f, 0.479f, 1.32f, 492f, 332f);
                case "tsubame":   return new WeaponFrame(0.341f, 0.501f, 1.48f, 488f, 328f);
                case "shizuka":   return new WeaponFrame(0.333f, 0.487f, 1.28f, 488f, 334f);
                case "onikiri":   return new WeaponFrame(0.337f, 0.509f, 1.08f, 474f, 338f);
                case "mizuchi":   return new WeaponFrame(0.489f, 0.501f, 0.62f, 464f, 344f);
                case "yamigama":  return new WeaponFrame(0.500f, 0.500f, 0.88f, 494f, 338f);
                case "nichirin":  return new WeaponFrame(0.489f, 0.501f, 0.62f, 464f, 344f);
                case "iwakudaki": return new WeaponFrame(0.500f, 0.500f, 0.70f, 448f, 356f);
                case "kannuki":   return new WeaponFrame(0.317f, 0.519f, 1.48f, 488f, 330f);
                case "hibari":    return new WeaponFrame(0.338f, 0.499f, 1.32f, 492f, 332f);
                case "tetsugan":  return new WeaponFrame(0.500f, 0.501f, 0.84f, 464f, 344f);
                case "yamaneko":  return new WeaponFrame(0.305f, 0.500f, 1.42f, 488f, 330f);
                case "shiranui":  return new WeaponFrame(0.500f, 0.501f, 0.62f, 464f, 344f);
                case "kurokiba":  return new WeaponFrame(0.500f, 0.500f, 0.80f, 468f, 362f);
                case "nisshoku":  return new WeaponFrame(0.500f, 0.500f, 1.10f, 474f, 318f);
                case "ryujin":    return new WeaponFrame(0.500f, 0.500f, 0.70f, 464f, 344f);
                case "tenkai":    return new WeaponFrame(0.500f, 0.500f, 0.71f, 464f, 344f);
                default:          return DefaultFrame;
            }
        }

        // Shadow layers tuned for URP Linear colour space:
        // - Backlit crimson rim (#942126, 4 cardinal copies at +-5 px, 11% alpha): invisible over the red sun, gently lifts dark sky beside it.
        // - Soft penumbra (#0f0205, 4 diagonal copies at +-5 px, 18% alpha) + core (#0f0205, 80% alpha): single flat wine-black silhouette, soft edge.
        const float RimOffset = 5f, RimAlpha = 0.11f;
        const float PenOffset = 5f, PenAlpha = 0.18f;
        const float CoreAlpha = 0.80f;

        static readonly Vector2[] RimOffsets =
        {
            new Vector2(RimOffset, 0f), new Vector2(-RimOffset, 0f),
            new Vector2(0f, RimOffset), new Vector2(0f, -RimOffset),
        };
        static readonly Vector2[] PenOffsets =
        {
            new Vector2(PenOffset, PenOffset), new Vector2(-PenOffset, PenOffset),
            new Vector2(PenOffset, -PenOffset), new Vector2(-PenOffset, -PenOffset),
        };

        static Material rimMat, shadowMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            rimMat = null;
            shadowMat = null;
        }

        static Material FlatMaterial(ref Material cache, string hex)
        {
            if (cache != null) return cache;
            var shader = Resources.Load<Shader>("Kage/KageUnlit") ?? MeshKit.Shader;
            if (shader == null) return null;
            cache = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            cache.SetColor("_Color", Color.white);
            // an [HDR] colour of a shader is taken as linear light as it is: near-black came out violet
            var flat = Ui.Hex(hex);
            cache.SetColor("_FlashColor", QualitySettings.activeColorSpace == ColorSpace.Linear ? flat.linear : flat);
            cache.SetFloat("_Flash", 1f);
            cache.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cache.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return cache;
        }

        static void AddLayer(RectTransform parent, string name, Texture2D art, Material mat, Color color, Vector2 offset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = offset;
            var ri = go.AddComponent<UnityEngine.UI.RawImage>();
            ri.texture = art;
            ri.material = mat;
            ri.color = color;
            ri.raycastTarget = false;
        }

        RectTransform blade;
        float length, born, cx, cy;

        public static ArmoryBladeSway Build(RectTransform holder, Texture2D art, int weaponLen, string weaponId = null)
        {
            var f = FrameOf(weaponId);
            var node = Ui.Node(holder, "Blade", 0, 0, 1200f * f.Scale, 600f * f.Scale);
            node.pivot = new Vector2(f.PivotU, f.PivotV);

            // Kage/Unlit with _Flash = 1 replaces every pixel's RGB with one flat shadow tone while preserving big_w_*'s alpha.
            // If the shader is absent in a stripped test environment, fall back to black-multiplied RawImage (still a flat silhouette).
            var rim = FlatMaterial(ref rimMat, "#942126");
            var core = FlatMaterial(ref shadowMat, "#0f0205");
            if (rim != null)
            {
                var rimColor = new Color(1f, 1f, 1f, RimAlpha);
                for (int i = 0; i < RimOffsets.Length; i++)
                    AddLayer(node, "Rim_" + i, art, rim, rimColor, RimOffsets[i]);
            }
            var penColor = core != null ? new Color(1f, 1f, 1f, PenAlpha) : new Color(0f, 0f, 0f, PenAlpha);
            for (int i = 0; i < PenOffsets.Length; i++)
                AddLayer(node, "Pen_" + i, art, core, penColor, PenOffsets[i]);
            var coreColor = core != null ? new Color(1f, 1f, 1f, CoreAlpha) : new Color(0f, 0f, 0f, CoreAlpha);
            AddLayer(node, "Core", art, core, coreColor, Vector2.zero);

            var s = holder.gameObject.AddComponent<ArmoryBladeSway>();
            s.blade = node;
            s.length = ArmoryPreviewMotion.DrawnLength(weaponLen);
            s.cx = f.Cx;
            s.cy = f.Cy;
            s.born = UiClock.Now;
            s.Tick();
            return s;
        }

        void Update() { Tick(); }

        void Tick()
        {
            if (blade == null) return;
            float t = UiClock.Animate ? UiClock.Now - born : 0f;
            var p = ArmoryPreviewMotion.At(t, length);
            float bob = (float)Math.Sin(t * 1.3) * 6f;
            float breathe = Mathf.Lerp(0.93f, 1f, (p.ScaleY - 0.5f) * 2f);
            blade.anchoredPosition = new Vector2(cx, -(cy + bob));
            blade.localRotation = Quaternion.Euler(0f, 0f, -p.Angle * Mathf.Rad2Deg);
            blade.localScale = new Vector3(1f, breathe, 1f);
        }
    }
}
