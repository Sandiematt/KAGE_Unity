using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane, the Ledger Warden (Act II sub-boss IV): <b>ledger and seal</b> (docs/act2-subbosses-vfx.md). He kept the ledger of every memory stored in
    /// the City of Echoes. His colours are his costume's: the rose-gold of his crown and trim on the chain weight, the pink of his sickle's edge, and seal
    /// red on the ledger stamp only. The brightest accent of his fight rides the moving weight; the windup tells the two casts apart (the full cast's
    /// turn overhead traces a faint circle that closes three frames before the release, the quick flick shows only a small point). A confirmed catch
    /// gets one small seal-red stamp on the caught fighter, and attention moves to the sickle: a thin line held on it, then one short arc for the reap.
    /// Ledger Fang's sickle glints twice before its two cuts, every sickle cut leaves one thin pink arc, and Ledger Step leaves and returns through a
    /// small curl of ink smoke. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color KasaneWeightCore = KasanePartSet.Hot;          // the hot core, porcelain pink
        public static readonly Color KasaneWeightGlow = KMath.Hex("#C98E6E");       // rose-gold: his crown and trim (mid-value, so it stays rose-gold when added)
        public static readonly Color KasaneLedgerRed = KasanePartSet.SealRed;        // the stamp's ink, the one seal red in his fight
        public static readonly Color KasaneLedgerEdge = KasanePartSet.Accent;
        public static readonly Color KasaneSickle = KMath.Hex("#F08AB0");           // the sickle's lit pink edge (his rim light)
        public static readonly Color KasaneSickleCore = KasanePartSet.Hot;
        public static readonly Color KasaneSmoke = KMath.Hex("#6E5E78").WithA(0.55f);  // his obsidian coat, lit: ink smoke that reads on a dark stage

        const float StreakLength = 0.6f;     // the weight's streak, metres: a mark of its motion, never the whole throw

        // =========================================================================================== the weight

        /// <summary>
        /// Ledger Chain or Weight Flick, from the windup: a hot rose-gold point on the weight with a soft glow and a short streak along its path, the
        /// brightest thing he shows. The full cast's turn traces a faint circle round the hand that closes as the windup ends; both casts pulse the
        /// point over the three frames before the release, the full cast harder. The streak becomes the throw line, and the accent fades as the chain
        /// comes home. A catch starts the reap, a new move, so the accent stops there and hands over to the stamp and the sickle.
        /// </summary>
        public void KasaneWeightAccent(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || !m.HasChainArc || m.hits.Count == 0) return;
            bool full = m.id == KasaneAbilities.Chain;
            int release = m.hits[0].from;
            float orbitFrom = m.chainArc[0].frame, closeAt = release - 3f, home = release + 14f;
            float life = (m.total + 6) / 60f;
            var streak = new List<Vector2>(12);
            var ring = new List<Vector2>(64);
            Track("KasaneWeightAccent", AddHDR(3f), Order + 58, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                bool manual = f.ctx != null && f.ctx.Clock.Manual;
                float alpha = manual ? 0f : Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
                float t = f.MoveTime + alpha * f.PlaybackRate;             // the same time the chain is drawn at (ChainVisual)
                if (t >= home) return false;
                if (t < orbitFrom) return true;
                var frame = RootFrame.Of(f.rig.transform);
                if (!frame.Valid) return true;
                Vector2 handRoot = frame.ToRoot(f.rig.World(B.HandN, f.rig.def.fistLocal));
                float floor = f.rig.groundY + 0.05f, reach = f.Weapon.reach;
                Vector2 At(float time)
                {
                    m.ChainAt(time, out float metres, out float ang, out _, out float spin);
                    Vector2 w = frame.ToWorld(handRoot + KMath.Dir(ang + spin) * (metres * reach));
                    if (w.y < floor) w.y = floor;
                    return w;
                }

                float a = 1f - Mathf.Clamp01((t - (release + 4f)) / 10f);       // fades as the chain comes home
                float wind = Mathf.Clamp01((t - orbitFrom) / Mathf.Max(1f, closeAt - orbitFrom));
                float pulse = t >= closeAt && t < release + 1f ? Mathf.Sin(Mathf.Clamp01((t - closeAt) / 4f) * Mathf.PI) : 0f;

                // the full cast's circle: the weight's own path since the windup began, round the hand where it is now
                if (full && t < release + 4f)
                {
                    ring.Clear();
                    float to = Mathf.Min(t, closeAt);
                    for (float x = orbitFrom; x < to; x += 0.5f) ring.Add(At(x));
                    ring.Add(At(to));
                    float ra = 0.32f * (0.5f + 0.5f * wind) * (1f - Mathf.Clamp01((t - release) / 4f));
                    TaperedPath(rib, ring, 0.011f, KasaneWeightGlow.WithA(ra), 0.35f);
                    float mint = wind * (1f - Mathf.Clamp01((t - closeAt) / 3f));
                    KasaneDie(rib, frame.ToWorld(handRoot), 0.58f * reach * wind, 135f * wind, mint * 0.46f);
                    // the count (signature pass): a bead clicks onto the circle each fifth of the windup, the fifth as it closes
                    float beadA = 1f - Mathf.Clamp01((t - release) / 4f);
                    for (int b = 0; b < 5; b++)
                    {
                        float at = orbitFrom + (b + 1) / 5f * (closeAt - orbitFrom);
                        if (t < at) break;
                        float pop = Mathf.Clamp01((t - at) / 3f), sz = 0.019f * (1f + 0.7f * Mathf.Sin(pop * Mathf.PI));
                        Vector2 bp = At(at);
                        SoftBlob(rib, bp, sz, sz, KasaneWeightGlow.WithA(0.8f * beadA), 0.75f, 10);
                        SoftBlob(rib, bp, sz * 0.4f, sz * 0.4f, KasaneWeightCore.WithA(0.8f * beadA), 0.7f, 8);
                        if (pop < 1f) GlintShape(rib, bp, 0.07f * (1f - pop), 0f, KasaneWeightCore.WithA((1f - pop) * beadA), KasaneWeightGlow.WithA(0f));
                    }
                }

                // the streak: its path back from the weight, at most 3.5 frames and StreakLength metres (the throw flies 2 m in a frame)
                streak.Clear();
                float from = Mathf.Max(orbitFrom, t - 3.5f), maxLen = full ? StreakLength : StreakLength * 0.75f, run = 0f;
                Vector2 prev = At(t);
                streak.Add(prev);
                for (int i = 1; i <= 28; i++)
                {
                    Vector2 q = At(Mathf.Lerp(t, from, i / 28f));
                    float d = (q - prev).magnitude;
                    if (run + d > maxLen) { if (d > 1e-5f) streak.Add(prev + (q - prev) * ((maxLen - run) / d)); break; }
                    run += d;
                    streak.Add(q);
                    prev = q;
                }
                streak.Reverse();
                TaperedPath(rib, streak, full ? 0.03f : 0.022f, KasaneWeightGlow.WithA(0.45f * a));

                // the point on the weight
                Vector2 p = streak[^1];
                float size = (full ? 0.05f + 0.025f * wind + 0.045f * pulse : 0.04f + 0.025f * pulse) * Mathf.Lerp(0.6f, 1f, a);
                SoftBlob(rib, p, size * 1.9f, size * 1.9f, KasaneWeightGlow.WithA(0.42f * a), 0.2f, 16);
                SoftBlob(rib, p, size * 0.6f, size * 0.6f, KasaneWeightCore.WithA(a), 0.7f, 12);
                if (pulse > 0.05f) GlintShape(rib, p, size * 2.3f * pulse, 0f, KasaneWeightCore.WithA(pulse), KasaneWeightGlow.WithA(0f));
                return true;
            });
        }

        // =========================================================================================== the catch and the reap

        /// <summary>
        /// A confirmed catch (the reap's first frame): one small seal-red ledger stamp pressed on the caught fighter, then the sickle: a thin pink line
        /// held on it from frame 3, and one short arc over the reap (three frames either side of its hit window).
        /// </summary>
        public void KasaneCatch(Fighter f, Vector2 pos)
        {
            var m = f != null ? f.move : null;
            int cut = m != null && m.hits.Count > 0 ? m.hits[0].from : 20;
            KasaneLedgerStamp(f != null ? f.opponent : null, pos, f, m, cut - 6);
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            BladeHoldArc(f, m, 3, cut - 3, cut + 3, KasaneSickle, KasaneSickleCore, 0.006f, 0.05f, 2.3f, 0.16f, 120f);
            KasaneChainLock(f, cut);
            KasaneScythes(f, true);
        }

        /// <summary>
        /// The ledger stamp: a small square seal (0.24 m) in seal-red ink with a lit pink edge, riding <paramref name="target"/>'s chest (or <paramref name="at"/>).
        /// It presses on over three frames, holds, and is gone by frame <paramref name="goneBy"/> of <paramref name="owner"/>'s <paramref name="move"/> (the
        /// reap), so it never shares the screen with the cut, whatever the reap's playback rate; with no move it runs <paramref name="goneBy"/> frames of its own.
        /// </summary>
        public void KasaneLedgerStamp(Fighter target, Vector2 at, Fighter owner = null, MoveDef move = null, float goneBy = 14f)
        {
            const float rot = -7f;
            float life = goneBy / 60f;
            Vector2 Where() => target != null && target.rig != null ? target.rig.World(B.Chest, Vector2.zero) + new Vector2(0f, 0.04f) : at;
            float aged = 0f;
            float Age(float u) => aged = Mathf.Max(aged, owner != null && move != null && owner.state == FState.Attack && owner.move == move
                ? Mathf.Clamp01(owner.MoveTime / goneBy) : Mathf.Clamp01(u * 2f));
            Track("KasaneStampInk", MeshKit.Alpha, Order + 60, life * 2f, (rib, u) =>
            {
                float k = Age(u);
                if (k >= 1f) return false;
                StampShape(rib, Where(), k, life, rot, KasaneLedgerRed, 0.92f, 1f);
                return true;
            });
            Track("KasaneStampEdge", AddHDR(1.8f), Order + 61, life * 2f, (rib, u) =>
            {
                float k = Age(u);
                if (k >= 1f) return false;
                StampShape(rib, Where(), k, life, rot, KasaneLedgerEdge, 0.8f, 0.4f);
                return true;
            });
        }

        static void StampShape(Ribbon rib, Vector2 c, float u, float life, float rot, Color col, float alpha, float widthMul)
        {
            float press = Mathf.Clamp01(u * life / 0.05f);
            float s = Mathf.Lerp(1.45f, 1f, KMath.Apply(Ease.OutCubic, press));
            float a = alpha * Mathf.Sqrt(press) * (1f - Mathf.Clamp01((u - 0.6f) / 0.4f));
            if (a <= 0.003f) return;
            Color k = col.WithA(a);
            float bw = 0.022f * s * widthMul, mw = 0.016f * s * widthMul;
            Vector2 P(float x, float y) => c + KMath.Rot(new Vector2(x, y) * s, rot);
            Vector2 tl = P(-0.12f, 0.12f), tr = P(0.12f, 0.12f), br = P(0.12f, -0.12f), bl = P(-0.12f, -0.12f);
            Vector2 ex = (tr - tl).normalized * (bw * 0.9f);
            AkariInk.Segment(rib, tl - ex, tr + ex, bw, k, k);           // the frame; top and bottom run past the corners to close them
            AkariInk.Segment(rib, bl - ex, br + ex, bw, k, k);
            AkariInk.Segment(rib, bl, tl, bw, k, k);
            AkariInk.Segment(rib, br, tr, bw, k, k);
            // the ledger mark: two entries and the line that settles them
            AkariInk.Segment(rib, P(-0.065f, 0.05f), P(0.065f, 0.05f), mw, k, k);
            AkariInk.Segment(rib, P(-0.075f, -0.045f), P(0.075f, -0.045f), mw, k, k);
            AkariInk.Segment(rib, P(0f, 0.08f), P(0f, -0.08f), mw, k, k);
        }

        // =========================================================================================== the sickle's other cuts, Ledger Step

        /// <summary>One thin pink arc with a hot core on the sickle (not the chain) for each blow of his current move.</summary>
        public void KasaneSickleCuts(Fighter f)
        {
            CutArcs(f, KasaneSickle.WithA(0.75f), KasaneSickleCore.WithA(0.9f), 0.04f, 2.1f, 110f);
            KasaneScythes(f);
        }

        /// <summary>
        /// Ledger Fang: the sickle glints twice before the cuts, as his tip describes (centred on cut−10 and cut−4, the second a little larger), then one
        /// thin pink arc on each of the two cuts.
        /// </summary>
        public void KasaneLedgerFang(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || m == null || m.hits.Count == 0) return;
            int cut = m.hits[0].from;
            BladeGlint(f, m, cut - 12, cut - 8, 0.13f, KasaneSickle.WithA(0.8f), KasaneSickleCore, false, "KasaneFangGlint");
            BladeGlint(f, m, cut - 6, cut - 2, 0.15f, KasaneSickle.WithA(0.85f), KasaneSickleCore, false, "KasaneFangGlint");
            KasaneSickleCuts(f);
            KasaneLedgerRules(f);
        }

        /// <summary>Ledger Step leaves, and again where he reappears: a small curl of ink smoke at his feet with one rose-gold ember.</summary>
        public void KasaneStepSmoke(Fighter f, Vector2 pos)
        {
            Vector2 feet = f != null && f.rig != null ? new Vector2(f.Pos.x, f.rig.groundY) : pos;
            SmokeCurl(feet, f != null ? f.facing : 1f, KasaneSmoke, KasaneWeightGlow.WithA(0.8f), 4, 1, 1.2f);
        }

        // =========================================================================================== contact & guard

        /// <summary>A blow landed: a small rose-gold glint and a few rose-gold iron sparks. No seal red: that is the stamp's.</summary>
        public void KasaneIronHit(Vector2 p, Vector2 dir, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            MotifGlint(p, heavy ? 0.2f : 0.15f, KasaneWeightGlow.WithA(0.8f), KasaneSickleCore, heavy ? 0.12f : 0.1f);
            if (heavy)
                Dyn("KasaneGoldStrike", AddHDR(1.8f), Order + 53, 0.3f, true, (rib, u) =>
                    KasaneDie(rib, p, 0.65f * KMath.Apply(Ease.OutExpo, u), 85f * u, 1f - u * u));
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 6 : 4); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-45f, 45f)) * Random.Range(3f, 6.5f), KasaneWeightGlow.WithA(0.5f), 0.02f, Random.Range(0.16f, 0.26f));
        }

        /// <summary>A blow was guarded: a pale glint and a few iron sparks thrown back off the guard.</summary>
        public void KasaneGuardSparks(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            MotifGlint(p, 0.14f, KasaneWeightGlow.WithA(0.7f), Color.white, 0.09f);
            float back = KMath.Ang(-d);
            for (int i = 0; i < 4; i++)
                Spark(p, KMath.Dir(back + Random.Range(-55f, 55f)) * Random.Range(2.5f, 5.5f), KasaneWeightGlow.WithA(0.5f), 0.018f, 0.18f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>Between moves: nothing in phase 1; in Balanced Accounts, now and then one faint rose-gold glint off the hanging weight.</summary>
        public void KasaneAura(Fighter f, int level)
        {
            if (level < 1 || Random.value > 0.4f) return;
            var chain = ChainVisual.LineOf(f.rig);
            Vector2 fundo = chain != null ? chain.WeightWorld : f.rig.World(B.HandN, Vector2.zero);
            Embers(fundo, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.25f, 0.45f)), KasaneWeightGlow.WithA(0.7f), 0.026f, 0.45f);
        }

        /// <summary>Balanced Accounts begins: a glint on the weight, one rose-gold ring off his chest, and the balance over his head settling level.</summary>
        public void KasanePhaseBurst(Fighter f)
        {
            var chain = ChainVisual.LineOf(f.rig);
            Vector2 fundo = chain != null ? chain.WeightWorld : f.rig.World(B.HandN, Vector2.zero);
            MotifGlint(fundo, 0.24f, KasaneWeightGlow.WithA(0.9f), KasaneWeightCore, 0.26f, 2.4f);
            Ring(f.Pos + Vector2.up * 1.05f, 0.1f, 1f, 0.035f, KasaneWeightGlow.WithA(0.8f), 0.34f, false, 1f, 1.4f);
            KasaneBalanceBeam(f);
            KasaneVault(f);
        }
    }

    /// <summary>
    /// Kasane's combat look: small rose-gold glints and iron sparks; the weight's blows and his heavy or critical ones also spill mon coins (the
    /// signature pass). His moves open no trail window; the weight and the sickle draw their own.
    /// </summary>
    public sealed class KasaneLook : CombatLook
    {
        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            bool heavy = w.heavy || w.knockdown || crit;
            v.KasaneIronHit(p, dir, heavy);
            int coins = CoinsFor(a, heavy);
            if (coins > 0) v.KasaneCoinSpill(p, dir, coins, a != null && a.rig != null ? a.rig.groundY : p.y - 1.1f);
            return true;
        }

        /// <summary>How many coins a landed blow spills: six for the full Ledger Chain's weight, four for the flick's, three for a heavy or critical blow.</summary>
        public static int CoinsFor(Fighter a, bool heavy)
        {
            string id = a != null && a.move != null ? a.move.id : null;
            if (id == KasaneAbilities.Chain) return 6;
            if (id == KasaneAbilities.Flick) return 4;
            return heavy ? 3 : 0;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.KasaneGuardSparks(p, dir);
            return true;
        }
    }
}
