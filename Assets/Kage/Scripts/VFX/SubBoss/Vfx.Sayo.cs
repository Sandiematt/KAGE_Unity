using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo, the Quiet Hand (Act II sub-boss II): <b>a still edge in mist</b> (docs/act2-subbosses-vfx.md). She was rebuilt from her teacher's memory and
    /// runs Akari's drills at half speed; her mask is the kasumi (mist) mask. Her light is the pink of her kodachi's edge with the silver of her forelock
    /// at its core, and her effects are quiet: hairlines, few sparks, mist that stays low. Slow Hand holds a thin line on the kodachi through the windup
    /// and traces one arc when the blade moves; Half Fang glints on the low-drawn blade before its two cuts; every other cut leaves one thin arc; Counter
    /// Stance holds a silver hairline and two kasumi bands while the counter is live. The unguardable overhead keeps the red of the three-colour rule on
    /// her raised hands. The signature pass (Vfx.SayoKasumi.cs) adds the screen haze, the half-speed strobe and the late line. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color SayoEdge = SayoPalette.Rim;                 // the kodachi's lit edge
        public static readonly Color SayoEdgeDeep = SayoPalette.Mist;            // the kodachi's edge glow
        public static readonly Color SayoSilver = KMath.Hex("#EFF3EF");          // her silver forelock, the light's core
        public static readonly Color SayoSilverShade = KMath.Hex("#B6C0D5");
        public static readonly Color SayoMist = KMath.Hex("#5B5680").WithA(0.32f); // the indigo of her coat, lifted to read as mist

        /// <summary>
        /// The move cue every one of Sayo's moves plays on its first frame: Slow Hand and the overhead draw their tells, Half Fang its glint, Counter
        /// Stance its stillness, and every cut its arc.
        /// </summary>
        public void SayoMoveCue(string moveId, Vector2 pos, in CueArgs a)
        {
            var f = a.owner;
            if (f == null || f.move == null || f.move.id != moveId) return;
            if (f.rig != null && f.move.hits.Count > 0)
            {
                SayoSilverCuts(f);
                if (moveId == SayoAbilities.Slow || moveId == SayoAbilities.Answer) SayoMoonrise(f);
            }
            switch (moveId)
            {
                case SayoAbilities.Slow: SayoSlowHand(f); break;
                case SayoAbilities.Overhead: SayoOverheadWarning(f); SayoCuts(f); break;
                case SayoAbilities.Fang: SayoHalfFang(f); break;
                case SayoAbilities.Counter: SayoCounterStance(f); break;
                case SayoAbilities.MistSweep:
                    if (f.move.hits.Count > 0)
                        BladeGlint(f, f.move, 4, f.move.hits[0].from - 2, 0.13f, SayoEdge.WithA(0.75f), SayoSilver, false, "SayoSweepGlint");
                    SayoCuts(f);
                    break;
                case SayoAbilities.QuietPierce:
                    if (f.move.hits.Count > 0)
                    {
                        int beat = f.move.hits[0].from;
                        BladeGlint(f, f.move, 4, beat - 2, 0.16f, SayoSilverShade.WithA(0.85f), SayoSilver, false, "SayoPierceGlint");
                        SayoLateLine(f, beat);
                    }
                    SayoCuts(f);
                    break;
                case SayoAbilities.Answer:
                    SayoCuts(f); SayoKaeshiCross(f); SayoBandsCut(f);
                    if (f.move.hits.Count > 0)
                    {
                        int beat = f.move.hits[0].from;
                        SayoStrobe(f, f.move, beat - 4, beat + 2);
                        SayoLateLine(f, beat);
                    }
                    break;
                default: SayoCuts(f); break;
            }
        }

        // =========================================================================================== Slow Hand

        /// <summary>
        /// Slow Hand: the thin pink line on the kodachi from frame 4, held while she waits for the late parry, and one short arc over the cut (the four
        /// frames to the beat and two after). The beat is the move's first hit window.
        /// </summary>
        public void SayoSlowHand(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || m.hits.Count == 0) return;
            int beat = m.hits[0].from;
            BladeHoldArc(f, m, 4, beat - 4, beat + 2, SayoEdgeDeep.WithA(0.85f), SayoSilver, 0.009f, 0.045f, 2.2f, 0.12f, 110f);
            SayoStrobe(f, m, beat - 4, beat + 2);
            SayoLateLine(f, beat);
        }

        /// <summary>
        /// The overhead (Slow Hand's follow-up on contact, or her answer to a held guard): a red glint and a soft red glow on the raised hands from the
        /// first frame, held until four frames before the beat, then out as the blade comes down. Unguardable: the red of the three-colour rule.
        /// </summary>
        public void SayoOverheadWarning(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            int off = m.hits[0].from - 4;
            float life = (m.total + 4) / 60f;
            Track("SayoOverheadWarning", AddHDR(2.4f), Order + 66, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                if (t >= off + 2f) return false;
                float a = Mathf.Clamp01((t - 1f) / 3f) * (1f - Mathf.Clamp01((t - off) / 2f));
                if (a <= 0.01f) return true;
                Vector2 hands = Vector2.Lerp(f.rig.World(B.HandF, f.rig.def.fistLocal), f.rig.World(B.HandN, f.rig.def.fistLocal), 0.5f) + Vector2.up * 0.03f;
                float breathe = 1f + 0.08f * Mathf.Sin(t * 0.55f);
                SoftBlob(rib, hands, 0.13f * breathe, 0.11f * breathe, UnguardableRed.WithA(0.38f * a), 0.25f, 16);
                GlintShape(rib, hands, 0.15f * breathe, 0f, Color.Lerp(Color.white, UnguardableRed, 0.35f).WithA(a), UnguardableRed.WithA(0f));
                return true;
            });
        }

        // =========================================================================================== her cuts

        /// <summary>One thin pink arc with a silver core for each blow of her current move.</summary>
        public void SayoCuts(Fighter f) => CutArcs(f, SayoEdgeDeep.WithA(0.85f), SayoSilver.WithA(0.95f), 0.04f, 2.1f, 100f);

        /// <summary>
        /// Half Fang: she draws the kodachi low and it glints (silver, on the blade) over the six frames before the first cut, as her tip describes;
        /// then one thin arc on each of the two cuts.
        /// </summary>
        public void SayoHalfFang(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || m == null || m.hits.Count == 0) return;
            int first = m.hits[0].from;
            BladeGlint(f, m, first - 7, first - 1, 0.15f, SayoSilverShade.WithA(0.8f), SayoSilver, false, "SayoFangGlint");
            SayoCuts(f);
            foreach (var h in m.hits) SayoStrobe(f, m, h.from - 4, h.from + 2);
        }

        /// <summary>
        /// Counter Stance, while the counter is live (<see cref="MoveDef.counterFrom"/>..<see cref="MoveDef.counterTo"/>): a silver hairline held on the
        /// raised kodachi, and two kasumi bands held still behind her (<see cref="SayoCounterBands"/>; they replace the floor ripple, which was water,
        /// Hisame's). All go out when the window closes or the answer takes the move.
        /// </summary>
        public void SayoCounterStance(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.counterFrom < 0) return;
            float from = m.counterFrom, to = m.counterTo;
            float life = (m.total + 6) / 60f;
            SayoCounterBands(f, m);
            Track("SayoCounterStance", AddHDR(1.6f), Order + 52, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                if (t >= to + 3f) return false;
                if (t < from) return true;
                float a = Mathf.Clamp01((t - from) / 5f) * (1f - Mathf.Clamp01((t - to) / 3f));
                if (a <= 0.01f) return true;
                Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                AkariInk.Segment(rib, Vector2.Lerp(g, tip, 0.3f), tip, 0.004f, SayoSilver.WithA(0.35f * a), SayoSilver.WithA(0.75f * a));
                return true;
            });
        }

        /// <summary>Kaeshi, the counter's answer: as its blow lands, one short silver needle crossing the cut where the blade is.</summary>
        public void SayoKaeshiCross(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            float at = m.hits[0].from;
            Track("SayoKaeshiCross", AddHDR(2.4f), Order + 56, (m.total + 6) / 60f, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                if (t < at) return true;
                float q = (t - at) / 8f;
                if (q >= 1f) return false;
                Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                Vector2 c = Vector2.Lerp(g, tip, 0.62f), d = (tip - g).sqrMagnitude > 1e-6f ? (tip - g).normalized : Vector2.right;
                Vector2 across = KMath.Rot(d, 70f);
                float grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q / 0.3f)), fade = 1f - KMath.Apply(Ease.InQuad, q);
                AkariInk.Segment(rib, c - across * 0.2f * grow, c + across * 0.2f * grow, 0.006f, SayoSilver.WithA(0.9f * fade), SayoSilver.WithA(0.9f * fade));
                return true;
            });
        }

        // =========================================================================================== contact & guard

        /// <summary>The kodachi landed: a thin pink needle along the cut and a small silver glint; a heavy cut crosses it.</summary>
        public void SayoNick(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, heavy ? 0.18f : 0.13f, SayoEdge.WithA(0.8f), SayoSilver, heavy ? 0.11f : 0.09f, 2f);
            Needle(p - d * 0.2f, p + d * 0.3f, 0.008f, SayoEdgeDeep, SayoSilver, 0.13f, 2.2f);
            if (heavy) Needle(p - across * 0.16f, p + across * 0.16f, 0.006f, SayoEdgeDeep, SayoSilver, 0.11f, 2f);
            if (heavy)
                Dyn("SayoCrossMoon", AddHDR(1.8f), Order + 53, 0.32f, true, (rib, u) =>
                {
                    SweepEdge(rib, p, d * 0.61f + across * 0.62f, -across * 0.24f, 0.15f, u, SayoEdgeDeep, SayoSilver);
                    SweepEdge(rib, p, d * 0.61f - across * 0.62f, across * 0.24f, 0.13f, (u - 0.15f) / 0.85f, SayoEdge, SayoSilver);
                });
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 4 : 2); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-25f, 25f)) * Random.Range(3.5f, 6.5f), SayoSilverShade.WithA(0.5f), 0.018f, 0.16f);
        }

        /// <summary>The kodachi was guarded: a small silver glint and a short pink line across the guard.</summary>
        public void SayoGuardTick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, 0.13f, SayoSilverShade.WithA(0.8f), Color.white, 0.09f, 2f);
            Needle(p - across * 0.12f, p + across * 0.12f, 0.006f, SayoEdgeDeep, SayoSilver, 0.1f, 2f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>
        /// Between moves: nothing in Quiet Hand; in Second Hand, now and then a small kasumi band drifting behind her knees (it replaces the mist curl,
        /// which was Hisame's), or a pink hairline along the kodachi.
        /// </summary>
        public void SayoAura(Fighter f, int level)
        {
            if (level < 1) return;
            float r = Random.value;
            if (r < 0.3f) SayoDriftBand(f);
            else if (r < 0.5f)
            {
                Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, f.BladeTipLocal);
                Needle(Vector2.Lerp(g, tip, 0.25f), tip, 0.004f, SayoEdge.WithA(0.55f), SayoSilver.WithA(0.7f), 0.16f, 1.8f);
            }
        }

        /// <summary>
        /// Second Hand begins: a pink-and-silver line along the kodachi, one thin pink ring off her chest, and three kasumi bands sweeping across her
        /// from back to front (<see cref="SayoKasumiWipe"/>).
        /// </summary>
        public void SayoPhaseBurst(Fighter f)
        {
            Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, f.BladeTipLocal);
            Needle(g, tip, 0.008f, SayoEdgeDeep, SayoSilver, 0.24f, 2.4f);
            Ring(f.Pos + Vector2.up * 0.98f, 0.1f, 0.85f, 0.03f, SayoEdgeDeep.WithA(0.7f), 0.32f, false, 1f, 1.8f);
            SayoKasumiWipe(f);
            SayoMoonrise(f, true);
        }
    }

    /// <summary>Sayo's combat look: thin pink nicks and silver guard ticks. Her moves open no trail window; her move cues draw their own arcs.</summary>
    public sealed class SayoLook : CombatLook
    {
        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.SayoNick(p, dir, w.heavy || w.knockdown || crit);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.SayoGuardTick(p, dir);
            return true;
        }
    }
}
