using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi, the Borrowed Face (Act II sub-boss III): <b>echoes</b> (docs/act2-subbosses-vfx.md). A Hollow that copied an intelligence operative out of
    /// a stored memory: it has her stance, her mask and her blink, and none of her name. Its light is its own echo lavender with a pearl core (the pearl
    /// of its mask sleeve), and its effects show the copying: each cut leaves a thin lavender trace and a fainter copy of that trace follows a few frames
    /// behind; each contact is nicked twice. Stolen Blink marks its landing spot on the floor with a flat lavender ring (the "violet mark" of its tip)
    /// and leaves a ghost of its borrowed body where it stood. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color UtsushiEcho = Utsushi.Echo;                 // echo lavender, its accent and the Hollows' colour
        /// <summary>The same lavender, deeper: the body of every additive piece. The pale accent burns to white when added at HDR strength.</summary>
        public static readonly Color UtsushiEchoDeep = KMath.Hex("#8B78E6");
        public static readonly Color UtsushiPearl = KMath.Hex("#FFF1D8");         // the pearl of its mask sleeve, the light's core

        /// <summary>How far behind its stroke an echo runs (seconds), and how far it is set back (metres, away from its facing).</summary>
        public const float UtsushiEchoDelay = 0.08f, UtsushiEchoSetBack = 0.1f;

        // =========================================================================================== Stolen Blink

        /// <summary>
        /// Stolen Blink, from the frame after its landing spot is chosen (<see cref="Fighter.MarkedBlinkX"/>) to its arrival (the frame after the vanish):
        /// a flat lavender ring on the floor at the landing spot with a pearl ring inside it and a small glint over it. It tightens and brightens until the
        /// arrival, then goes out in 0.1 s; if the blink is cut short it goes out at once.
        /// </summary>
        public void UtsushiBlinkMark(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.vanishTo < 0) return;
            float arrive = m.vanishTo + 1, from = f.MoveTime;
            Vector2 c = new(f.MarkedBlinkX, f.rig.groundY + 0.015f);
            float life = (m.total + 6) / 60f, endAt = -1f;
            Track("UtsushiBlinkMark", AddHDR(1.8f), Order + 18, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float t = inMove ? f.MoveTime : float.MaxValue;
                if (endAt < 0f && t >= arrive) endAt = now;
                float gone = endAt < 0f ? 1f : 1f - Mathf.Clamp01((now - endAt) / 0.1f);
                if (gone <= 0f) return false;
                float build = endAt < 0f ? Mathf.Clamp01((t - from) / Mathf.Max(1f, arrive - from)) : 1f;
                float a = (0.35f + 0.55f * build * build) * gone;
                float rx = Mathf.Lerp(0.42f, 0.3f, build);
                FloorEllipse(rib, c, rx, rx * 0.2f, 0.018f, UtsushiEchoDeep.WithA(0.85f * a));
                FloorEllipse(rib, c, rx * 0.55f, rx * 0.11f, 0.01f, UtsushiPearl.WithA(0.45f * a));
                GlintShape(rib, c + Vector2.up * 0.05f, 0.08f + 0.07f * build, 0f, UtsushiPearl.WithA(0.75f * a), UtsushiEcho.WithA(0f));
                return true;
            });
        }

        /// <summary>
        /// The frame before Stolen Blink's vanish: a lavender ghost of its borrowed body where it stands, fading over 0.3 s, and the borrowed mask left
        /// hanging there to split (<see cref="UtsushiShedMask"/>, the signature pass). Echo Step plays the same cue and leaves only the ghost.
        /// </summary>
        public void UtsushiBlinkVanish(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Ghost(f.rig, UtsushiEcho, 0.3f);
            UtsushiRift(f, false);
            if (f.move != null && f.move.id == UtsushiAbilities.Blink) UtsushiShedMask(f);
        }

        /// <summary>Stolen Blink lands: a small pearl glint at its feet.</summary>
        public void UtsushiBlinkArrive(Fighter f, Vector2 pos)
        {
            Vector2 feet = f != null && f.rig != null ? new Vector2(f.Pos.x, f.rig.groundY + 0.07f) : pos;
            MotifGlint(feet, 0.16f, UtsushiEchoDeep.WithA(0.8f), UtsushiPearl, 0.14f, 1.8f, 0f);
            if (f == null || f.rig == null) return;
            UtsushiRift(f, true);
            if (f.move?.id == UtsushiAbilities.Blink) UtsushiMirrorCuts(f);
        }

        /// <summary>Stolen Fang: a small lavender glint on the raised blade over the seven frames before the first cut. The cuts are its echo trails.</summary>
        public void UtsushiFangGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || m == null || m.hits.Count == 0) return;
            int first = m.hits[0].from;
            BladeGlint(f, m, first - 8, first - 1, 0.14f, UtsushiEchoDeep.WithA(0.85f), UtsushiPearl, false, "UtsushiFangGlint");
        }

        // =========================================================================================== contact & guard

        /// <summary>
        /// A blade landed: a small lavender crescent nicked across the blow with a pearl edge and a pearl glint, then a fainter copy of the nick
        /// <see cref="UtsushiEchoDelay"/> later, a little behind, and a few pearl sparks.
        /// </summary>
        public void UtsushiNick(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            MotifGlint(p, heavy ? 0.18f : 0.14f, UtsushiEchoDeep.WithA(0.85f), UtsushiPearl, heavy ? 0.11f : 0.09f, 1.9f);
            EchoNick(p, d, 0f, 1f, heavy);
            EchoNick(p - d * 0.09f + Vector2.down * 0.02f, d, UtsushiEchoDelay, 0.38f, heavy);
            if (heavy) UtsushiMaskCrack(p, d);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 4 : 2); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-30f, 30f)) * Random.Range(3f, 5.5f), UtsushiEchoDeep.WithA(0.55f), 0.016f, 0.15f);
        }

        /// <summary>One crescent nick bulging along the blow, <paramref name="delay"/> seconds late, at <paramref name="gain"/> of full brightness. Unscaled: it opens in hit-stop.</summary>
        void EchoNick(Vector2 p, Vector2 d, float delay, float gain, bool heavy)
        {
            const float body = 0.16f;
            float life = body + delay, r = heavy ? 0.2f : 0.16f, mid = KMath.Ang(d);
            Vector2 c = p - d * r;
            Dyn("UtsushiNick", AddHDR(2f), Order + 58, life, true, (rib, u) =>
            {
                float t = u * life - delay;
                if (t < 0f) return;
                float q = Mathf.Clamp01(t / body);
                float grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q / 0.3f)), fade = 1f - KMath.Apply(Ease.InQuad, q);
                CrescentBand(rib, c, r, mid, 90f * Mathf.Lerp(0.5f, 1f, grow), 0.035f * fade + 0.005f, UtsushiEchoDeep.WithA(0.9f * gain * fade));
                CrescentBand(rib, c, r, mid, 70f * grow, 0.009f, UtsushiPearl.WithA(0.9f * gain * fade));
            });
        }

        /// <summary>A blade was guarded: a pearl glint and a short lavender line across the guard.</summary>
        public void UtsushiGuardTick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, 0.13f, UtsushiEchoDeep.WithA(0.8f), UtsushiPearl, 0.09f, 1.9f);
            Needle(p - across * 0.12f, p + across * 0.12f, 0.006f, UtsushiEchoDeep, UtsushiPearl, 0.1f, 2f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>
        /// Between moves: nothing in Borrowed Face; in Borrowed Blade, now and then a faint lavender crescent, the mask's outline, drifts off its face,
        /// or a puppet thread glints down to one of its hands.
        /// </summary>
        public void UtsushiAura(Fighter f, int level)
        {
            if (level < 1 || Random.value > 0.35f) return;
            if (Random.value < 0.35f) { UtsushiPuppetThread(f); return; }
            float face = f.facing;
            Vector2 head = f.rig.World(B.Head, Vector2.zero) + new Vector2(face * 0.04f, 0.02f);
            Dyn("UtsushiMaskEcho", AddHDR(1.5f), Order + 12, 0.7f, false, (rib, u) =>
            {
                float a = Mathf.Sin(u * Mathf.PI) * 0.4f;
                Vector2 c = head + new Vector2(-face * 0.12f * u, 0.18f * u);
                CrescentBand(rib, c, 0.13f, face > 0f ? 0f : 180f, 120f, 0.024f, UtsushiEchoDeep.WithA(a));
            });
        }

        /// <summary>
        /// Borrowed Blade begins: a theatre curtain drawn across it (<see cref="UtsushiCurtain"/>), a lavender ghost of its body set back a quarter metre,
        /// one lavender ring off its chest, and a fainter copy of the ring <see cref="UtsushiEchoDelay"/> later.
        /// </summary>
        public void UtsushiPhaseBurst(Fighter f)
        {
            UtsushiCurtain(f);
            UtsushiChorus(f, true);
            Vector2 c = f.Pos + Vector2.up * 1f;
            Ghost(f.rig, UtsushiEcho, 0.45f, new Vector2(-f.facing * 0.25f, 0f));
            Ring(c, 0.1f, 0.9f, 0.032f, UtsushiEchoDeep.WithA(0.8f), 0.32f, false, 1f, 1.6f);
            const float life = 0.32f;
            Vector2 c2 = c + new Vector2(-f.facing * UtsushiEchoSetBack, 0f);
            Dyn("EchoRing", AddHDR(2f), Order + 20, life + UtsushiEchoDelay, false, (rib, u) =>
            {
                float t = u * (life + UtsushiEchoDelay) - UtsushiEchoDelay;
                if (t < 0f) return;
                float q = Mathf.Clamp01(t / life);
                float r = Mathf.Lerp(0.1f, 0.9f, KMath.Apply(Ease.OutExpo, q)), w = Mathf.Lerp(0.022f, 0f, KMath.Apply(Ease.InQuad, q));
                Color col = UtsushiEchoDeep.WithA(0.4f * (1f - q));
                const int seg = 40;
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 d = KMath.Dir(i * 360f / seg);
                    rib.Add(c2 + d * (r + w * 0.5f), c2 + d * Mathf.Max(0f, r - w * 0.5f), col.WithA(0f), col);
                }
            });
        }
    }

    /// <summary>
    /// Utsushi's combat look: the echo trail on both blades, and crescent nicks that happen twice. Its blink and fang cues draw the floor mark, the ghost
    /// and the glint.
    /// </summary>
    public sealed class UtsushiLook : CombatLook
    {
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade || slot == TrailSlot.BladeN ? new UtsushiEchoTrail(parent, order, f) : null;

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.UtsushiNick(p, dir, w.heavy || w.knockdown || crit);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.UtsushiGuardTick(p, dir);
            return true;
        }
    }

    /// <summary>
    /// Utsushi's blade trail: a thin lavender band along the outer third of the blade's path with a pearl hairline on its edge, lasting
    /// <see cref="Main"/> seconds, and a second, fainter copy of the same stroke that runs <see cref="Vfx.UtsushiEchoDelay"/> behind it, set back
    /// <see cref="Vfx.UtsushiEchoSetBack"/> m from the way it faces: the borrowed motion repeating. Scaled time: both freeze in hit-stop.
    /// </summary>
    public sealed class UtsushiEchoTrail : SampledTrail
    {
        public const float Main = 0.2f;
        const float Total = Main + Vfx.UtsushiEchoDelay;

        public UtsushiEchoTrail(Transform parent, int order, Fighter f)
            : base("UtsushiEchoTrail", parent, Total, order, f,
                Vfx.I != null ? Vfx.I.AddHDR(1.5f) : MeshKit.Additive, Vfx.I != null ? Vfx.I.AddHDR(2.4f) : MeshKit.Additive) { }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            var band = ribs[0]; var edge = ribs[1];
            float face = owner != null ? owner.facing : 1f;
            Pass(band, null, secs, Vfx.UtsushiEchoDelay, new Vector2(-face * Vfx.UtsushiEchoSetBack, -0.02f), 0.34f);   // the echo, under
            Pass(band, edge, secs, 0f, Vector2.zero, 1f);                                                               // the stroke
        }

        /// <summary>One copy of the stroke as it was <paramref name="delay"/> seconds ago, moved by <paramref name="shift"/>, at <paramref name="gain"/> brightness.</summary>
        static void Pass(Ribbon band, Ribbon edge, List<Section> secs, float delay, Vector2 shift, float gain)
        {
            band.Break();
            edge?.Break();
            for (int i = 0; i < secs.Count; i++)
            {
                var s = secs[i];
                float age = (s.age * Total - delay) / Main;
                if (age < 0f || age >= 1f)
                {
                    band.Break();
                    edge?.Break();
                    continue;
                }
                float k = 1f - age, ramp = Mathf.Clamp01(s.along * 3f);
                Vector2 a = s.a + shift, b = s.b + shift;
                Color body = Vfx.UtsushiEchoDeep.WithA(0.8f * gain * k * k * ramp);
                band.Add(Vector2.LerpUnclamped(a, b, 1.02f), Vector2.LerpUnclamped(a, b, 0.7f), body, body.WithA(0f));
                if (edge == null) continue;
                Color c = Vfx.UtsushiPearl.WithA(0.85f * k * ramp);
                edge.Add(Vector2.LerpUnclamped(a, b, 1.0f), Vector2.LerpUnclamped(a, b, 0.965f), c, c.WithA(0f));
            }
            band.Break();
            edge?.Break();
        }
    }
}
