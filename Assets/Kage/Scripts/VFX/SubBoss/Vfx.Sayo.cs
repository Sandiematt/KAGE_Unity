using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo, the Quiet Hand (Act II sub-boss II). One motif, the <b>Slow Hand</b> (docs/act2-subbosses-vfx.md): a thin indigo highlight held on the
    /// kodachi through the windup, which traces one short arc when the blade moves. When the unguardable overhead follows, her raised hands carry
    /// the warning in the red of a tell that cannot be guarded. Her other cuts read from their poses; contacts are a thin indigo nick. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color SayoIndigoCore = KMath.Hex("#E6E4FF");
        public static readonly Color SayoIndigo = KMath.Hex("#6D67E8");

        /// <summary>The move cue every one of Sayo's moves plays on its first frame: Slow Hand and the overhead draw their motif; the rest draw nothing.</summary>
        public void SayoMoveCue(string moveId, Vector2 pos, in CueArgs a)
        {
            var f = a.owner;
            if (f == null || f.move == null || f.move.id != moveId) return;
            if (moveId == SayoAbilities.Slow) SayoSlowHand(f);
            else if (moveId == SayoAbilities.Overhead) SayoOverheadWarning(f);
        }

        // =========================================================================================== Slow Hand

        /// <summary>
        /// Slow Hand: the thin indigo line on the kodachi from frame 4, held while she waits for the late parry, and one short arc over the cut
        /// (the four frames to the beat and two after). The beat is the move's first hit window.
        /// </summary>
        public void SayoSlowHand(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || m.hits.Count == 0) return;
            int beat = m.hits[0].from;
            BladeHoldArc(f, m, 4, beat - 4, beat + 2, SayoIndigo, SayoIndigoCore, 0.009f, 0.045f, 2.4f, 0.12f, 110f);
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

        // =========================================================================================== contact & guard

        /// <summary>The kodachi landed: a thin indigo needle along the cut and a small pale glint; a heavy cut crosses it.</summary>
        public void SayoNick(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, heavy ? 0.18f : 0.13f, SayoIndigo.WithA(0.85f), SayoIndigoCore, heavy ? 0.11f : 0.09f, 2f);
            Needle(p - d * 0.2f, p + d * 0.3f, 0.008f, SayoIndigo, SayoIndigoCore, 0.13f, 2.4f);
            if (heavy) Needle(p - across * 0.16f, p + across * 0.16f, 0.006f, SayoIndigo, SayoIndigoCore, 0.11f, 2.2f);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 4 : 2); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-25f, 25f)) * Random.Range(3.5f, 6.5f), SayoIndigoCore, 0.018f, 0.16f);
        }

        /// <summary>The kodachi was guarded: a small pale glint and a short indigo line across the guard.</summary>
        public void SayoGuardTick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, 0.13f, SayoIndigo.WithA(0.8f), Color.white, 0.09f, 2f);
            Needle(p - across * 0.12f, p + across * 0.12f, 0.006f, SayoIndigo, SayoIndigoCore, 0.1f, 2.2f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>Between moves: nothing in Quiet Hand; in Second Hand, now and then a faint indigo hairline runs the kodachi.</summary>
        public void SayoAura(Fighter f, int level)
        {
            if (level < 1 || Random.value > 0.35f) return;
            Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, f.BladeTipLocal);
            Needle(Vector2.Lerp(g, tip, 0.25f), tip, 0.004f, SayoIndigo.WithA(0.6f), SayoIndigoCore.WithA(0.7f), 0.16f, 2f);
        }

        /// <summary>Second Hand begins: one indigo line along the kodachi and a thin indigo ring off her chest.</summary>
        public void SayoPhaseBurst(Fighter f)
        {
            Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, f.BladeTipLocal);
            Needle(g, tip, 0.008f, SayoIndigo, SayoIndigoCore, 0.24f, 2.6f);
            Ring(f.Pos + Vector2.up * 0.98f, 0.1f, 0.85f, 0.03f, SayoIndigo.WithA(0.85f), 0.32f, false, 1f, 2.2f);
        }
    }

    /// <summary>Sayo's combat look: thin indigo nicks and guard ticks. Her moves open no trail window; Slow Hand draws its own arc.</summary>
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
