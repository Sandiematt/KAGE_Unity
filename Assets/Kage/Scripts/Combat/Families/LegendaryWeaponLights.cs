using UnityEngine;

namespace Kage
{
    /// <summary>Small, rig-owned inlays. Their meshes stay rigid so afterimages freeze the exact pose.</summary>
    public sealed class LegendaryWeaponLights : MonoBehaviour
    {
        readonly Transform[] lights = new Transform[8];
        Transform aura;
        Fighter owner;
        bool hammer;
        Vector2 axis, normal;
        float phase, heat, bindAngle;

        public static void Attach(FighterRig rig, bool hammer, Vector2 direction)
        {

            LegendaryWeaponLights motion = null;
            Color fire = KMath.Hex("#ffbb56"), moon = KMath.Hex("#d5a5ff");
            for (int i = 0; i < 8; i++)
            {
                // A kite has a bright point and a long tapered tail at fighting distance.
                float width = i == 0 ? 0.015f : 0.009f;
                float length = i == 0 ? 0.024f : 0.015f;
                if (hammer && i >= 4) { width *= 1.65f; length *= 1.9f; }
                if (!hammer && i >= 4) length *= 2.4f;
                var part = rig.AddFamilyPart("Relic_Inlay" + i, new[] {
                    new Vector2(-length,0), new Vector2(0,width), new Vector2(length*0.65f,0), new Vector2(0,-width)
                }, i == 0 ? Color.white : hammer ? fire : moon, PartRole.Trim, 6, false, 1.45f);
                var t = part.transform;
                if (i == 0)
                {
                    motion = t.gameObject.AddComponent<LegendaryWeaponLights>();
                    motion.owner = rig.GetComponentInParent<Fighter>();
                    motion.hammer = hammer;
                    motion.bindAngle = rig.def.bladeBindAngle;
                    motion.axis = KMath.Rot(direction, rig.def.bladeBindAngle);
                    motion.normal = new Vector2(-motion.axis.y, motion.axis.x);
                }
                motion.lights[i] = t;
            }
            // A dim radial falloff behind the joint. Family visibility also hides it on break or swap.
            const int sides = 24;
            var hull = new Vector2[sides];
            for (int i = 0; i < sides; i++) hull[i] = KMath.Dir(360f * i / sides) * 0.16f;
            Color tint = hammer ? fire : moon;
            var backlight = rig.AddFamilyPart("Relic_Aura", hull, tint, PartRole.Trim, -1);
            var mesh = backlight.GetComponent<MeshFilter>().sharedMesh;
            var vertices = new Vector3[sides + 1];
            var colors = new Color[sides + 1];
            var triangles = new int[sides * 3];
            colors[sides] = MeshKit.L(tint.WithA(0.32f));
            for (int i = 0; i < sides; i++)
            {
                vertices[i] = hull[i];
                colors[i] = MeshKit.L(tint.WithA(0f));
                triangles[3*i] = sides;
                triangles[3*i+1] = i;
                triangles[3*i+2] = (i+1) % sides;
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            motion.aura = backlight.transform;
            motion.aura.localPosition = motion.axis * (hammer ? 0.84f : 0.38f);
            motion.PoseLights();
        }

        void LateUpdate()
        {
            bool active = owner != null && (owner.InAttackMove || owner.state == FState.Ultimate);
            heat = Mathf.MoveTowards(heat, active ? 1f : 0f, Time.deltaTime * (active ? 6f : 2f));
            phase = Mathf.Repeat(phase + Time.deltaTime * (0.48f + heat * 0.92f), 40f);
            PoseLights();
        }

        void PoseLights()
        {
            aura.localScale = Vector3.one * (0.86f + heat * 0.68f + 0.12f * Mathf.Cos(phase * Mathf.PI * 2f));
            for (int i = 0; i < lights.Length; i++)
            {
                float u = Mathf.Repeat(phase + i * 0.25f, 1f);
                float wave = Mathf.Sin(Mathf.PI * u);
                Vector2 p;
                if (i == 0) p = hammer ? new Vector2(0.823f, 0f) : new Vector2(0.33f, 0f);
                else if (hammer && i < 4)
                    p = new Vector2(0.84f + 0.018f * Mathf.Sin(u * 4f * Mathf.PI),
                        (i % 2 == 0 ? -1 : 1) * u * 0.164f);
                else if (hammer)
                    p = new Vector2(0.84f + (i % 2 == 0 ? -1 : 1) * (0.13f + u * 0.045f),
                        (u - 0.5f) * (0.26f + heat * 0.16f));
                else
                {
                    // The first train traces the blade. The second orbits just outside its hooked edge.
                    float a = Mathf.Lerp(-1.8f, 0.54f, u);
                    float lift = i < 4 ? 0f : 0.039f + 0.034f * heat;
                    p = new Vector2(0.443f + (0.19f + lift) * Mathf.Cos(a),
                        0.162f + (0.158f + lift) * Mathf.Sin(a));
                }
                if (!hammer && i >= 4)
                    lights[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(axis.y, axis.x)*Mathf.Rad2Deg
                        + Mathf.Lerp(-13f,121f,u) - bindAngle);
                lights[i].localPosition = axis * p.x + normal * p.y;
                float pulse = i == 0 ? 0.78f + 0.32f * wave : wave * (0.66f + 0.68f * heat);
                lights[i].localScale = Vector3.one * pulse;
            }
        }
    }
}
