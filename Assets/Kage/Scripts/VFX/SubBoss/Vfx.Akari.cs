using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Akari's crimson-blossom effects: magenta fan crescents, petals shed from the fans, the waltz's turning rings.</summary>
    public partial class Vfx
    {
        public static readonly Color AkariWine = KMath.Hex("#3B0B18");     // dark backing behind the energy
        public static readonly Color AkariMagenta = KMath.Hex("#EC2A6F");  // the fans' glowing edge
        public static readonly Color AkariHot = KMath.Hex("#F8A1CB");      // its hot line
        public static readonly Color AkariCore = KMath.Hex("#FFE3F0");     // white-pink core of a fresh cut
        public static readonly Color AkariPetal = KMath.Hex("#F57DB0");    // sakura petals
        public static readonly Color AkariPetalDeep = KMath.Hex("#D2215B");

        ParticleSystem _petals;

        /// <summary>Soft petals that drift: stretched along their flight, slowed by the air, falling slowly.</summary>
        ParticleSystem Petals => _petals != null ? _petals
            : (_petals = MakePS("Petals", MeshKit.SoftAlpha, Order + 33, false, ParticleSystemRenderMode.Stretch, drag: 2.4f, gravity: 0.22f, sizeEnd: 0.7f));

        /// <summary>One petal at <paramref name="p"/> flying at <paramref name="v"/>.</summary>
        public void Petal(Vector2 p, Vector2 v, float size = 0.045f, float life = 1.1f)
        {
            Color c = Color.Lerp(AkariPetal, AkariPetalDeep, Random.Range(0f, 0.6f)).WithA(Random.Range(0.75f, 0.95f));
            Emit(Petals, p, v, size * Random.Range(0.75f, 1.2f), life * Random.Range(0.8f, 1.15f), c);
        }

        /// <summary>A scatter of petals and magenta motes from <paramref name="p"/>, thrown along <paramref name="dir"/>.</summary>
        public void PetalBurst(Vector2 p, Vector2 dir, int n, float speed)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up;
            for (int i = 0; i < n; i++)
            {
                Vector2 v = KMath.Rot(d, Random.Range(-70f, 70f)) * (speed * Random.Range(0.35f, 1f)) + Vector2.up * Random.Range(0.2f, 0.9f);
                Petal(p + Random.insideUnitCircle * 0.05f, v);
                if (i % 3 == 0) Spark(p, v * 1.4f, AkariHot, Random.Range(0.03f, 0.05f), Random.Range(0.18f, 0.3f));
            }
        }

        /// <summary>
        /// A blossom cut where a fan's blow lands (docs/akari-fans-combat.md, "Concept pass"): a compact pink-white flash at the point of impact, a short
        /// magenta nick across the line of the blow over a dark wine fleck, and a few sharp petals thrown on; a heavy finish adds a short petal burst
        /// and a tight ring. Over it the hanafubuki pass bursts a blossom (<see cref="AkariHanaBurst"/>: a flash, a sakura shock ring, a bloom that
        /// shatters along the blow, small blossoms thrown out). <paramref name="owner"/> picks the phase palette.
        /// </summary>
        public void AkariBloomCut(Vector2 p, Vector2 dir, float scale, bool heavy, Fighter owner = null)
        {
            var pal = AkariPal(new CueArgs { owner = owner });
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            AkariHanaBurst(p, d, scale, pal, heavy, owner);
            Vector2 across = new(-d.y, d.x);
            AkariFlash(p, (heavy ? 0.34f : 0.24f) * scale, pal, heavy ? 0.1f : 0.07f, heavy);
            Dyn("AkariFleck", MeshKit.Alpha, Order + 46, 0.24f, true, (rib, u) =>
            {
                float w = 0.05f * scale * (1f - u);
                Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA(0.8f * (1f - u));
                AkariInk.Segment(rib, p - across * (0.2f * scale) - d * 0.03f, p + across * (0.2f * scale) + d * 0.03f, w, ink, ink);
            });
            Needle(p - across * (0.22f * scale) - d * 0.04f, p + across * (0.22f * scale) + d * 0.04f, 0.014f * scale, pal.main, pal.hi, 0.12f);
            AkariShardBurst(p, d, (heavy ? 5 : 3) + pal.phase, heavy ? 3.2f : 2.4f, 40f, pal, 0.1f, 0.45f);
            if (pal.phase > 0 || heavy) AkariImpactPetals(p, d, scale, pal, heavy);
            if (heavy) PetalBurst(p, d, 8, 2.6f);
        }

        // Broken blades of aura peel off the far side of the contact. The hole
        // between them keeps the strike point and the defender's pose visible.
        void AkariImpactPetals(Vector2 at, Vector2 dir, float scale, APal pal, bool heavy)
        {
            int count = Mathf.Max(2, 1 + pal.phase);
            float reach = (0.32f + 0.12f * pal.phase) * scale;
            Dyn("AkariImpactPetals", MeshKit.Alpha, Order + 47, 0.19f + 0.04f * pal.phase, true, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.42f));
                float tail = KMath.Apply(Ease.OutQuad, Mathf.InverseLerp(0.18f, 1f, u));
                for (int i = 0; i < count; i++)
                {
                    float side = (i & 1) == 0 ? 1f : -1f;
                    Vector2 aim = KMath.Rot(dir, side * (21f + (i / 2) * 38f));
                    Vector2 normal = new(-aim.y, aim.x);
                    float length = reach * (i < 2 ? 1f : 0.72f);
                    // On a heavy hit each hook breaks at its tip. The pieces carry
                    // the stroke forward, then roll over and fall as the ink cools.
                    if (heavy && u > .24f)
                    {
                        float fall = Mathf.InverseLerp(.24f, 1f, u);
                        float drift = KMath.Apply(Ease.OutQuad, fall);
                        Vector2 tip = at + length * (aim + normal * (side * .48f));
                        for (int j = 0; j < 2; j++)
                        {
                            Vector2 flight = KMath.Rot(aim, side * (34f - j * 42f));
                            Vector2 pos = tip + flight * (drift * length * (.64f - .24f * j))
                                + Vector2.down * (.23f * scale * fall * fall);
                            float len = scale * (.21f - .07f * j) * (1f - fall * fall);
                            AkariInk.Shard(rib, pos, KMath.Rot(flight, side * fall * 175f), len, .32f * len,
                                pal.hi.WithA(1f - fall), Color.Lerp(pal.main, pal.dark, fall), AkariInk.Ink.WithA(1f - fall));
                        }
                    }
                    for (int layer = 0; layer < 2; layer++)
                    {
                        float width = (layer == 0 ? 0.045f : -0.095f) * side * scale * (1f - u);
                        Color inner = (layer == 0 ? pal.hi : pal.main).WithA(1f - u);
                        Color outer = (layer == 0 ? pal.main : AkariInk.Ink).WithA(1f - u);
                        rib.Break();
                        for (int j = 0; j <= 12; j++)
                        {
                            float t = j / 12f, q = Mathf.Lerp(tail, head, t);
                            Vector2 spine = at + aim * (length * q) + normal * (side * length * 0.48f * q * q);
                            rib.Add(spine, spine + normal * (width * SinPos(Mathf.PI * t)), inner, outer);
                        }
                    }
                }
            });
        }

        /// <summary>A blow of hers taken on a guard: a thin edge flash on the fan and two petals knocked loose.</summary>
        public void AkariGuardFlash(Vector2 p, Vector2 dir, Fighter owner = null)
        {
            var pal = AkariPal(new CueArgs { owner = owner });
            Star(p, 0.22f, Color.white, pal.hi, 0.07f, 4, true, Order + 60, 0.4f);
            OrientedRing(p, dir, 0.04f, 0.2f, 0.03f, pal.main.WithA(0.8f), 0.14f, depth: 0.4f);
            PetalBurst(p, -dir, 2, 1.4f);
            AkariHanaGuard(p, dir, pal);
        }

        /// <summary>Two petal tips trace the turn at her boots. Follow the advancing step, then lift off the floor and unravel.</summary>
        public void AkariWaltzRing(Vector2 feet, float radius, Fighter owner = null, bool finish = false)
        {
            var pal = AkariPal(new CueArgs { owner = owner });
            float face = owner != null ? owner.facing : 1f;
            AkariRide("AkariWaltz", AddHDR(1.8f), AkariInk.FloorOrder - 1, finish ? .4f : .235f,
                owner != null ? owner.transform : null, feet, (rib, u, at) =>
            {
                if (owner != null && (owner.Vanished || !owner.Grounded || owner.health <= 0f)) return;
                float spread = KMath.Apply(Ease.OutCubic, u);
                float lift = KMath.Apply(Ease.InQuad, u) * (finish ? .54f : .2f);
                float r = radius * (.42f + .58f * spread);
                float fade = 1f - u * u;
                float sweep = 158f * Mathf.Clamp01(6f * u) * fade;
                for (int side = 0; side < 2; side++)
                {
                    float angle = side * 180f + spread * (finish ? 405f : 245f);
                    Vector2 tip = default;
                    rib.Break();
                    for (int i = 0; i <= 24; i++)
                    {
                        float t = i / 24f;
                        Vector2 d = KMath.Dir(angle - sweep * (1f - t));
                        float z = .5f - .5f * d.y;
                        tip = at + new Vector2(face * d.x * r, .11f + d.y * .105f * r + lift * t);
                        float w = (.012f + .027f * z) * SinPos(t * Mathf.PI) * fade;
                        rib.Add(tip + Vector2.up * w, tip - Vector2.up * w, pal.hi.WithA(t * fade), pal.main.WithA(.22f * fade));
                    }
                    Vector2 dir = KMath.Dir(angle + 90f);
                    dir.x *= face;
                    AkariInk.Shard(rib, tip, new Vector2(dir.x, dir.y * .18f + lift), .19f * fade, .062f * fade,
                        AkariCore.WithA(fade), pal.main.WithA(fade), pal.main.WithA(0f));
                }
            });
            for (int i = 0; i < 6; i++)
                Petal(feet + new Vector2(Random.Range(-radius, radius), Random.Range(0.1f, 1.4f)), new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.2f, 1.2f)));
        }
    }

    /// <summary>Akari's combat look: magenta crescents along her painted fans, blossom cuts and petals on contact.</summary>
    public sealed class AkariLook : CombatLook
    {
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot switch
        {
            TrailSlot.Blade => new AkariFanTrail(parent, order, f, false),
            TrailSlot.BladeN => new AkariFanTrail(parent, order, f, true),
            _ => null,
        };

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.AkariBloomCut(p, dir, w.heavy || crit ? 1.25f : 1f, w.heavy || w.knockdown || crit, a);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.AkariGuardFlash(p, dir, a);
            return false;
        }

        public override void Strike(Fighter attacker, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null || attacker == null || attacker.move == null) return;
            if (attacker.move.id == AkariAbilities.PetalWaltzId)
                v.AkariWaltzRing(attacker.Pos, w.heavy ? 1.28f : 1.05f, attacker, w.heavy);
        }
    }

    /// <summary>
    /// A war fan's magenta crescent along its real, painted path (<see cref="IAkariFanPainting.FanLine"/>, not the gameplay blade's line, which can
    /// sit a hand's width off the painted fan): a dark wine backing, a translucent magenta body, an additive magenta glow and a white-pink edge
    /// while fresh, the inner edge closing toward the rim as it ages. Petals peel off the rim as it moves. Gone in 0.22 s.
    /// </summary>
    public sealed class AkariFanTrail : SampledTrail
    {
        readonly bool near;

        public AkariFanTrail(Transform parent, int order, Fighter f, bool near)
            : base("AkariFanTrail" + (near ? "N" : "F"), parent, 0.22f, order, f, MeshKit.Alpha, MeshKit.Alpha,
                Vfx.I != null ? Vfx.I.AddHDR(2.0f) : MeshKit.Additive, Vfx.I != null ? Vfx.I.AddHDR(2.9f) : MeshKit.Additive)
        {
            this.near = near;
        }

        IAkariFanPainting Painting => owner != null && owner.rig != null ? owner.rig.Painting as IAkariFanPainting : null;

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            var m = Painting;
            if (m != null && m.FanLine(near, out var inner, out var outer)) { a = inner; b = outer; }
            base.Tick(emit, a, b);
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            var back = ribs[0]; var body = ribs[1]; var lit = ribs[2]; var edge = ribs[3];
            back.Break(); body.Break(); lit.Break(); edge.Break();
            // the phase's palette: a dark wine body, a narrow edge of the phase colour, a hot line only while fresh; faint while a rim crescent
            // already draws this fan's cut (Vfx.AkariRimCut), so the crescent is never doubled
            int p = Mathf.Clamp(AkariFight.PhaseOf(owner), 0, 3);
            Color main = AkariFight.PhaseBase[p], hi = AkariFight.PhaseHigh[p], dark = AkariFight.PhaseDark[p];
            Color wineInk = Color.Lerp(AkariInk.Ink, dark, 0.55f);
            float faint = Vfx.AkariRimFollowing(owner, near) ? 0.25f : 1f;
            for (int i = 0; i < secs.Count; i++)
            {
                var s = secs[i];
                float k = Mathf.Max(0f, 1f - s.age) * faint;
                float ramp = Mathf.Clamp01(s.along * 3f);
                float inner = Mathf.Lerp(0.15f, 0.82f, s.age);
                Color wine = wineInk.WithA(0.62f * k * ramp);
                back.Add(Vector2.LerpUnclamped(s.a, s.b, inner - 0.06f), Vector2.LerpUnclamped(s.a, s.b, 1.06f), wine.WithA(0f), wine);
                Color shade = Color.Lerp(wineInk, main, 0.18f).WithA(0.4f * Mathf.Pow(k, 1.2f) * ramp);
                body.Add(Vector2.LerpUnclamped(s.a, s.b, inner), Vector2.LerpUnclamped(s.a, s.b, 1.04f), shade.WithA(0f), shade);
                Color glow = main.WithA(0.95f * Mathf.Pow(k, 1.3f) * ramp);
                lit.Add(Vector2.LerpUnclamped(s.a, s.b, Mathf.Lerp(inner, 1.02f, 0.82f)), Vector2.LerpUnclamped(s.a, s.b, 1.025f), glow.WithA(0f), glow);
                float hot = Mathf.Clamp01(1f - s.age / 0.35f);
                Color core = Color.Lerp(hi, Color.white, 0.35f * hot).WithA(hot * ramp * faint);
                edge.Add(Vector2.LerpUnclamped(s.a, s.b, 0.975f), Vector2.LerpUnclamped(s.a, s.b, 1.025f), core.WithA(0f), core);
            }
        }

        protected override void OnMove(Vector2 pa, Vector2 pb, Vector2 a, Vector2 b, float dt)
        {
            var v = Vfx.I;
            if (v == null || dt <= 0f) return;
            Vector2 vel = (b - pb) / dt;
            if (vel.sqrMagnitude < 16f) return;
            if (Random.value < 0.55f) v.Petal(Vector2.Lerp(a, b, Random.Range(0.7f, 1.05f)), vel * 0.18f + Vector2.up * 0.3f);
            if (Random.value < 0.35f) v.Spark(b, vel * 0.25f, Vfx.AkariHot, Random.Range(0.025f, 0.04f), 0.2f);
        }
    }
}
