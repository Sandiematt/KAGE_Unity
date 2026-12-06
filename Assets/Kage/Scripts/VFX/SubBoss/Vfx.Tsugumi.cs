using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi, the Memory Courier (Act II sub-boss I). One motif, the <b>Courier's Fan</b> (docs/act2-subbosses-vfx.md): a small rose-gold glint
    /// at her throwing hand that swells into each release, and a short rose-gold trail on each kunai. The high, mid and low throws read by order and
    /// height alone: each glint builds where the hand will let go, each trail stays at its kunai's height, and the low kunai also draws a faint line
    /// on the floor under it. Her other tells borrow the same glint; contacts are a small rose-gold nick. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color TsugumiGlintCore = KMath.Hex("#FFF3E8");
        public static readonly Color TsugumiGlint = KMath.Hex("#F0C2A4");      // rose-gold, lit
        public static readonly Color TsugumiGlintDeep = KMath.Hex("#C98E72");  // rose-gold, in shadow

        const float KunaiTrailLength = 0.42f;    // the three kunai leave 10 and 17 frames apart (1.8 m and 3.1 m at 11 m/s): the trails never meet

        // =========================================================================================== Courier's Fan

        /// <summary>
        /// Courier's Fan, from its tell frame: a rose-gold glint rides the throwing hand and builds into each release, from the tell for the first
        /// kunai and over the last 8 frames for the next two, then goes out on the release frame as the kunai's own trail takes over. The release frames
        /// come from the move (<see cref="MoveDef.projectileFrame"/>, <see cref="MoveDef.extraThrows"/>).
        /// </summary>
        public void TsugumiFanGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            var releases = new List<int>(3);
            if (m.projectile != null && m.projectileFrame >= 0) releases.Add(m.projectileFrame);
            foreach (var t in m.extraThrows) releases.Add(t.frame);
            if (releases.Count == 0) return;
            releases.Sort();
            float start = f.MoveTime;
            float life = (m.total + 6) / 60f;
            Track("TsugumiFanGlint", AddHDR(1.7f), Order + 64, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                int i = 0;
                while (i < releases.Count && t >= releases[i]) i++;
                if (i >= releases.Count) return false;
                float from = i == 0 ? start : Mathf.Max(releases[i - 1] + 1f, releases[i] - 8f);
                float k = Mathf.Clamp01((t - from) / Mathf.Max(1f, releases[i] - 1f - from));
                k *= k;
                if (k <= 0.01f) return true;
                Vector2 hand = f.rig.World(B.HandN, f.NearBladeBaseLocal);
                float size = Mathf.Lerp(0.05f, 0.16f, k), rot = 14f + 22f * k;
                GlintShape(rib, hand, size, rot, TsugumiGlint.WithA(0.75f * (0.4f + 0.6f * k)), TsugumiGlint.WithA(0f));
                GlintShape(rib, hand, size * 0.45f, rot, TsugumiGlintCore.WithA(0.5f + 0.5f * k), TsugumiGlintCore.WithA(0f));
                return true;
            });
        }

        /// <summary>
        /// One thrown kunai's trail (the fan's flight cue, riding the projectile): a short tapered rose-gold streak behind the grip with a pale core,
        /// no longer than the distance flown. A <see cref="HitLevel.Low"/> kunai also draws a faint rose-gold line on the floor under its trail.
        /// Ends on the frame the kunai is gone.
        /// </summary>
        public void TsugumiKunaiTrail(Vector2 pos, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var proj = follow.GetComponent<Projectile>();
            bool low = proj != null && proj.Def != null && proj.Def.hit != null && proj.Def.hit.level == HitLevel.Low;
            float travel = a.dir.x < 0f ? -1f : 1f;
            Vector2 spawn = pos;
            float floor = (a.owner != null && a.owner.rig != null ? a.owner.rig.groundY : 0f) + 0.02f;
            float life = Mathf.Max(0.25f, a.seconds) + 0.2f;
            Track("TsugumiKunaiTrail", AddHDR(1.5f), Order + 31, life, (rib, u) =>
            {
                if (follow == null) return false;
                Vector2 p = follow.position;
                Vector2 back = new(-travel, 0f);
                Vector2 head = p + back * 0.17f;                          // the grip end of the knife
                float len = Mathf.Min(KunaiTrailLength, Mathf.Max(0f, Mathf.Abs(head.x - spawn.x)));
                if (len < 0.02f) return true;
                Vector2 tail = head + back * len;
                Streak(rib, tail, head, 0.026f, TsugumiGlint.WithA(0.7f));
                Streak(rib, tail + back * (-len * 0.35f), head, 0.009f, TsugumiGlintCore.WithA(0.95f));
                if (low) Streak(rib, new Vector2(tail.x, floor) + back * (len * 0.25f), new Vector2(head.x, floor), 0.008f, TsugumiGlintDeep.WithA(0.55f));
                return true;
            });
        }

        // =========================================================================================== her other tells

        /// <summary>The same rose-gold glint, once, on the knife about to cut (Courier Step, Dash Cut, Rising Knife, Return to Sender).</summary>
        public void TsugumiKnifeGlint(Fighter f, Vector2 pos, bool heavy)
        {
            Vector2 at = f != null && f.rig != null ? f.rig.World(B.Sword, f.BladeTipLocal * 0.8f) : pos + Vector2.up;
            MotifGlint(at, heavy ? 0.17f : 0.13f, TsugumiGlint.WithA(0.75f), TsugumiGlintCore, heavy ? 0.2f : 0.16f);
        }

        // =========================================================================================== contact & guard

        /// <summary>A kunai or knife landed: a small rose-gold nick across the line of the blow and a few sparks along it.</summary>
        public void TsugumiNick(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, heavy ? 0.22f : 0.16f, TsugumiGlint.WithA(0.8f), TsugumiGlintCore, heavy ? 0.12f : 0.1f);
            Needle(p - across * 0.15f - d * 0.03f, p + across * 0.15f + d * 0.03f, 0.008f, TsugumiGlint, TsugumiGlintCore, 0.12f, 2.4f);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 5 : 3); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-35f, 35f)) * Random.Range(3f, 6f), TsugumiGlint, 0.02f, 0.18f);
        }

        /// <summary>A kunai or knife was guarded: a pale glint on the guard and a few rose-gold sparks flicked back.</summary>
        public void TsugumiGuardFlick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            MotifGlint(p, 0.14f, TsugumiGlint.WithA(0.7f), Color.white, 0.09f);
            float back = KMath.Ang(-d);
            for (int i = 0; i < 3; i++)
                Spark(p, KMath.Dir(back + Random.Range(-50f, 50f)) * Random.Range(2.5f, 5f), TsugumiGlint, 0.018f, 0.16f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>Between moves: nothing in Delivery; in Return to Sender, now and then one faint rose-gold mote off a memory vial on her hat.</summary>
        public void TsugumiAura(Fighter f, int level)
        {
            if (level < 1 || Random.value > 0.5f) return;
            Vector2 head = f.rig.World(B.Head, Vector2.zero);
            Vector2 vial = head + new Vector2(Random.value < 0.5f ? -0.3f : 0.3f, 0.04f);
            Embers(vial, new Vector2(-f.facing * 0.15f, Random.Range(0.25f, 0.45f)), TsugumiGlint.WithA(0.7f), 0.026f, 0.5f);
        }

        /// <summary>Return to Sender begins: one rose-gold ring off her chest and a glint at the throwing hand.</summary>
        public void TsugumiPhaseBurst(Fighter f)
        {
            Vector2 c = f.Pos + Vector2.up * 0.95f;
            Ring(c, 0.1f, 0.9f, 0.035f, TsugumiGlint.WithA(0.8f), 0.32f, false, 1f, 2.2f);
            MotifGlint(f.rig.World(B.HandN, f.NearBladeBaseLocal), 0.2f, TsugumiGlint.WithA(0.8f), TsugumiGlintCore, 0.24f);
        }
    }

    /// <summary>Tsugumi's combat look: small rose-gold nicks and guard flicks. Her moves open no trail window, so she has no blade trail of her own.</summary>
    public sealed class TsugumiLook : CombatLook
    {
        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.TsugumiNick(p, dir, w.heavy || w.knockdown || crit);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.TsugumiGuardFlick(p, dir);
            return true;
        }
    }
}
