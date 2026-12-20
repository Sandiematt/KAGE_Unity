using Effekseer;
using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Earlier beats of these strings can still be on screen at the final cut.
        static bool WheelCombo(Fighter f) => f != null && f.IsAttacking &&
            f.move.id is AkariFight.DemonReelId or AkariFight.NightParadeId;

        // The additive Effekseer layer lasts eight frames even if the combat clock stops.
        sealed class AkariImpact : Fx
        {
            public EffekseerHandle handle;
            public override void Tick(float u) { }
            public override void Kill()
            {
                if (EffekseerSystem.IsValid && handle.exists) handle.Stop();
            }
        }

        internal void AkariImpactCore(EffekseerHandle handle) =>
            _live.Add(new AkariImpact { handle = handle, life = 8f / 60f, unscaled = true });

        // Mesh equivalent of AkariRide. Only the property block changes per instance.
        sealed class AkariMeshFx : Fx
        {
            public MeshRenderer ink;
            public readonly MaterialPropertyBlock paint = new();
            public Transform follow;
            public bool attached;
            public Vector2 origin;
            public System.Action<AkariMeshFx, float, Vector2> draw;

            public override void Tick(float u)
            {
                if (attached && !follow) { Cancel(); return; }
                draw(this, u, attached ? (Vector2)follow.position : origin);
            }

            public void Pose(Vector2 at, Vector3 size, Quaternion turn, float alpha, float dissolve = 0)
            {
                go.transform.SetPositionAndRotation(at, turn);
                go.transform.localScale = size;
                paint.SetFloat("_Dissolve", dissolve);
                paint.SetVector(MeshKit.PropColor, new Vector4(1, 1, 1, Mathf.Clamp01(alpha)));
                ink.SetPropertyBlock(paint);
            }

            public void Cancel()
            {
                t = life;
                if (ink) ink.enabled = false;
            }
        }

        AkariMeshFx Sculpt(Mesh mesh, Vector2 at, int order, int phase, float life,
            System.Action<AkariMeshFx, float, Vector2> draw, Transform follow = null, bool unscaled = false, bool jade = false)
        {
            var kit = AkariAttackEffects.Library;
            if (!mesh || !kit || !kit.wheelInk) return null;
            var ink = MeshKit.MakeRenderer(mesh.name, transform, mesh, kit.wheelInk, order);
            var fx = new AkariMeshFx { go = ink.gameObject, ink = ink, life = Mathf.Max(.05f, life), unscaled = unscaled,
                origin = at, draw = draw, follow = follow, attached = follow != null };
            int p = Mathf.Clamp(phase, 0, AkariFight.PhaseBase.Length - 1);
            fx.paint.SetColor("_PhaseBase", jade ? AkariPoison : AkariFight.PhaseBase[p]);
            fx.paint.SetColor("_PhaseHigh", jade ? Color.Lerp(AkariPoison, Color.white, .4f) : AkariFight.PhaseHigh[p]);
            fx.paint.SetColor("_PhaseDark", jade ? AkariPoisonDeep : AkariFight.PhaseDark[p]);
            _live.Add(fx);
            fx.Tick(0);
            return fx;
        }

        internal void AkariHellwheel(Vector2 at, float facing, int phase, AkariAttackEffects library)
        {
            float face = facing < 0 ? -1 : 1;
            var ring = Sculpt(library.wheel, at, HanaBehind + 10, phase, 32f / 60f, (fx, u, p) =>
            {
                float open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(fx.t * 10));
                float fade = Mathf.InverseLerp(.32f, 1, u);
                float r = (.36f + .72f * open) * (1 - .22f * fade);
                fx.Pose(p, new Vector3(face * r, r, r),
                    Quaternion.Euler(18f - 32f * u, -22f * face, face * (14f + u * (325f - 110f * u))),
                    (.38f + .46f * open) * (1 - fade), fade * fade);
            }, unscaled: true);
            if (ring != null) ring.go.name = "Akari_Hellwheel";
        }

        internal void AkariRelease(Vector2 at, int phase, float size, float facing)
        {
            float face = facing < 0 ? -1 : 1;
            var kit = AkariAttackEffects.Library;
            switch (phase)
            {
                case 0:
                    AkariCrescent(at, Vector2.right * face, size, phase);
                    break;
                case 1:
                    AkariFunnel(at - Vector2.up * size, 1.36f * size, 2.12f * size, face, phase, .39f, null);
                    break;
                case 2:
                    Sculpt(kit.oniFangs, at, HanaBehind + 10, phase, .43f, (fx, u, p) =>
                    {
                        float bite = KMath.Smooth01(Mathf.InverseLerp(.13f, .38f, u)) * Mathf.InverseLerp(.86f, .4f, u);
                        float fade = Mathf.InverseLerp(.45f, 1, u);
                        float w = size * (1.5f + .42f * Mathf.InverseLerp(0, .15f, u));
                        fx.paint.SetFloat("_Bite", bite);
                        fx.Pose(p, new Vector3(face * w, w, w), Quaternion.Euler(10, face * (22 - 32 * u), -face * 12),
                            .87f * (1 - fade), fade * fade);
                    }, unscaled: true);
                    break;
                case 3:
                    AkariLotus(at, phase, size * 2.25f, .5f, null, Vector2.zero, false);
                    break;
            }
        }

        internal System.Action AkariSun(Vector2 at)
        {
            var gold = KMath.Hex("#DFAC58");
            var sun = Sculpt(AkariAttackEffects.Library.bloodSunEye, at, HanaBehind + 6, 3, 82f / 60f, (fx, u, p) =>
            {
                float spread = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 6));
                float fade = Mathf.InverseLerp(.74f, 1, u);
                fx.paint.SetFloat("_SolarEye", 1);
                fx.paint.SetColor("_PhaseHigh", gold);
                fx.Pose(p, new Vector3(.45f + spread * 2.8f, 1.65f + .12f * spread, 1),
                    Quaternion.Euler(20 - 26 * spread, 7 * Mathf.Sin(6 * u), 0), .91f * spread * (1 - fade), fade);
            });
            return sun == null ? null : sun.Cancel;
        }

        internal void AkariCrescent(Vector2 at, Vector2 direction, float size, int phase)
        {
            Vector2 dir = direction.sqrMagnitude > .001f ? direction.normalized : Vector2.right;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float side = dir.x < 0 ? -1 : 1;
            Sculpt(AkariAttackEffects.Library.slashArc, at, HanaBehind + 11, phase, .25f, (fx, u, p) =>
            {
                float grow = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 3));
                float fade = Mathf.InverseLerp(.33f, 1, u);
                float turn = angle + side * (23 - 43 * u);
                fx.Pose(p + dir * (size * (.32f * grow + .2f * u)), new Vector3(1, .26f + grow * 1.37f, 1) * size,
                    Quaternion.Euler(0, side * (36 - 48 * u), turn), .76f * (1 - fade), fade * fade);
            }, unscaled: true);
        }

        internal void AkariLotus(Vector2 at, int phase, float width, float life, Transform follow, Vector2 offset,
            bool floor, bool jade = false)
        {
            Sculpt(AkariAttackEffects.Library.lotusBloom, at, floor ? AkariInk.FloorOrder + 2 : HanaBehind + 12, phase, life,
                (fx, u, p) =>
                {
                    float bloom = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(fx.t / Mathf.Min(.27f, life * .38f)));
                    float fade = Mathf.InverseLerp(.68f, 1, u);
                    float d = width * (.15f + .85f * bloom) * (1 - .27f * fade);
                    float tilt = floor ? 68 : 18 + 33 * (1 - bloom);
                    fx.Pose(p + offset, Vector3.one * d, Quaternion.Euler(tilt, 0, 54 * bloom + 25 * fx.t),
                        (jade ? .66f : .8f) * (1 - fade), fade * fade);
                }, follow, jade: jade);
        }

        void AkariSpike(Vector2 at, float halfWidth, float height, float life, int phase, Transform follow)
        {
            // Keep every facet inside the live column. The floor ring and ivory lane sort above it.
            Sculpt(AkariAttackEffects.Library.spikePillar, at, AkariInk.FloorOrder + 5, phase, life, (fx, u, p) =>
            {
                float rise = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(fx.t / .16f));
                float fade = Mathf.InverseLerp(.8f, 1, u);
                float w = halfWidth * .95f;
                fx.Pose(p, new Vector3(w, height * rise * (1 - fade * fade), w), Quaternion.identity,
                    .93f * (1 - fade), fade * fade);
            }, follow);
        }

        void AkariKunai(Vector2 at, Vector2 direction, float length, float life, int phase, Transform follow)
        {
            Vector2 last = at;
            Sculpt(AkariAttackEffects.Library.fanDart, at, Order + 33, phase, life, (fx, u, p) =>
            {
                if ((p - last).sqrMagnitude > 1e-6f) direction = (p - last).normalized;
                last = p;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90;
                Quaternion roll = Quaternion.AngleAxis(angle, Vector3.forward) * Quaternion.AngleAxis(fx.t * 780, Vector3.up);
                fx.Pose(p, Vector3.one * length, roll, 1);
            }, follow);
        }

        void AkariFunnel(Vector2 at, float width, float h, float lean, int phase, float life, Transform follow)
        {
            Sculpt(AkariAttackEffects.Library.tornadoFunnel, at, TwisterBodyOrder + 1, phase, life, (fx, u, p) =>
            {
                float grow = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / .15f));
                float fade = Mathf.InverseLerp(.84f, 1, u);
                fx.paint.SetFloat("_Wind", 1);
                fx.Pose(p, new Vector3(width, h * grow, width),
                    Quaternion.AngleAxis(-lean * 3, Vector3.forward) * Quaternion.AngleAxis(lean * fx.t * 345, Vector3.up), .63f * grow * (1 - fade), fade * fade);
            }, follow);
        }
    }
}
