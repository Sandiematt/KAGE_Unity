using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi, the Borrowed Face (Act II sub-boss III): <b>everything happens twice, the second time fainter</b> (docs/act2-subbosses-vfx.md). A Hollow that copied an intelligence
    /// operative out of a stored memory: it has her stance, her mask and her blink, and none of her name. Its light is its own echo lavender with a pearl edge (the pearl of its
    /// sleeve) in an outline of near-black plum. Tears in the air, theatre masks on strings, spectral doubles, cuts that come back as outlines. Nothing of Akari's, no glass, no ink.
    /// <para>Every place comes from the drawing on show (<see cref="UtsushiSeen"/>), and whatever belongs to a move follows that move's own clock.</para>
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color UtsushiEcho = Utsushi.Echo;                 // echo lavender, its accent and the Hollows' colour
        /// <summary>The same lavender, deeper: the body of every piece.</summary>
        public static readonly Color UtsushiEchoDeep = KMath.Hex("#8B78E6");
        public static readonly Color UtsushiPearl = KMath.Hex("#FFF1D8");         // the pearl of its mask sleeve: edges, open eyes

        /// <summary>How far behind its stroke an echo runs (seconds), and how far it is set back (metres, away from its facing).</summary>
        public const float UtsushiEchoDelay = 0.08f, UtsushiEchoSetBack = 0.1f;

        // =========================================================================================== broken off

        /// <summary>
        /// What is left in real seconds of everything a move has put into the air once Utsushi is struck out of that move: six frames, which run on through the hit-stop of the blow that did it. Masks
        /// lose their thread and burst, threads fall, doubles are gone. Nothing of a move that is over hangs over the two of them.
        /// </summary>
        const float UtsushiGone = 0.1f;

        /// <summary>It has been struck, thrown or stopped, and does nothing of its own.</summary>
        internal static bool UtsushiStruck(Fighter f) =>
            f != null && f.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO;

        /// <summary>
        /// The clock of a piece that belongs to a move. It is the effect's own until the fighter is struck; from then on what the piece still needs to end passes within <see cref="UtsushiGone"/>. A
        /// piece made while it was down already (the change of phase) keeps its time.
        /// </summary>
        sealed class UtsushiRush
        {
            readonly Fighter _f;
            bool _free;
            float _from = -1f, _fast = 1f;

            public UtsushiRush(Fighter f) { _f = f; _free = !UtsushiStruck(f); }

            /// <summary>The seconds <paramref name="fx"/> has lived, on this clock. <paramref name="left"/>: how long it takes to end from here at its own pace.</summary>
            public float At(Fx fx, float left)
            {
                bool struck = UtsushiStruck(_f);
                if (!struck) _free = true;
                else if (_free && _from < 0f)
                {
                    _from = fx.t;
                    _fast = Mathf.Max(1f, left / UtsushiGone);
                    fx.unscaled = true;
                }
                return _from < 0f ? fx.t : _from + (fx.t - _from) * _fast;
            }
        }

        /// <summary><see cref="Dyn"/> for a piece of one of <paramref name="f"/>'s moves: it hurries to its end when the move is broken off.</summary>
        void UtsushiDyn(Fighter f, string name, Material mat, int order, float life, bool unscaled, System.Action<Ribbon, float> build)
        {
            DynFx fx = null;
            var rush = new UtsushiRush(f);
            fx = Dyn(name, mat, order, life, unscaled, (rib, u) =>
            {
                float q = fx == null ? u : rush.At(fx, life - fx.t) / life;
                if (q < 1f) build(rib, q);
                else fx.life = Mathf.Min(fx.life, fx.t);
            });
        }

        /// <summary><see cref="Track"/> for a piece of one of <paramref name="f"/>'s moves, which takes <paramref name="tail"/> seconds to end by itself once the move is over.</summary>
        void UtsushiTrack(Fighter f, float tail, string name, Material mat, int order, float maxLife, System.Func<Ribbon, float, bool> build)
        {
            DynFx fx = null;
            var rush = new UtsushiRush(f);
            fx = Dyn(name, mat, order, maxLife, false, (rib, u) =>
            {
                float q = fx == null ? u : rush.At(fx, tail) / maxLife;
                if ((q >= 1f || !build(rib, q)) && fx != null) fx.life = Mathf.Min(fx.life, fx.t);
            });
        }

        // =========================================================================================== glints

        /// <summary>
        /// Stolen Fang: the light runs up the blade of each cut over the seven frames before it, first the right crescent, then the left. A one-blow move, or one nobody named, glints on the blade
        /// that strikes.
        /// </summary>
        public void UtsushiFangGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            float life = UtsushiLasting(m);
            Track("UtsushiFangGlint", AddHDR(1.6f), Order + 64, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                int k = UtsushiNextBlow(m, t);
                if (k < 0) return false;
                float q = (t - (m.hits[k].from - 9f)) / 8f;
                if (q <= 0f || q >= 1f) return true;
                foreach (var point in m.hits[k].points)
                {
                    bool left = point == HitPoint.BladeN;
                    if (!left && point != HitPoint.Blade) continue;
                    Vector2 at = UtsushiSeen.Blade(f, left, Mathf.Lerp(0.15f, 0.92f, KMath.Smooth01(q)));
                    float s = 0.2f * Mathf.Sin(q * Mathf.PI);
                    GlintShape(rib, at, s, 14f + 30f * q, UtsushiEchoDeep, UtsushiEchoDeep.WithA(0f));
                    GlintShape(rib, at, s * 0.5f, 14f + 30f * q, UtsushiPearl, UtsushiPearl.WithA(0f));
                }
                return true;
            });
        }

        // =========================================================================================== contact & guard

        /// <summary>
        /// A blow landed: a small bowed cut across it with a pearl edge, a short hard flash, and <see cref="UtsushiEchoDelay"/> later the same cut a little behind as an outline. A heavy one
        /// is twice as long, and a mask breaks behind the one it struck, unless <paramref name="mask"/> says the blow has its own. On real time: it opens through the hit-stop.
        /// <paramref name="lean"/>: the second phase's face, and a stronger echo. <paramref name="behind"/>: where that mask lies among the pictures.
        /// </summary>
        public void UtsushiNick(Vector2 p, Vector2 dir, bool heavy, bool lean = false, float floor = float.MinValue, bool mask = true, int behind = FightBuilder.FoeSortOrder - 22, bool thrust = false)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            // low down it runs along the floor, not into it
            if (p.y < floor + 0.6f && d.y < 0f && Mathf.Abs(d.x) > 0.05f) d = new Vector2(Mathf.Sign(d.x), 0.2f).normalized;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, heavy ? 0.36f : 0.2f, UtsushiEchoDeep.WithA(0.9f), UtsushiPearl, heavy ? 0.12f : 0.09f, 1.9f, KMath.Ang(across) + 8f);
            float size = heavy ? 0.5f : 0.36f, life = (heavy ? 0.26f : 0.19f) + UtsushiEchoDelay, seed = Random.value;
            float tip = d.x >= 0f ? 1f : -1f;
            // a thrust goes in at one point and through: a short cut across it, long splinters
            float wide = thrust ? 0.55f * size : size;
            Vector2 span = KMath.Rot(across * wide, -12f * tip), bow = d * (wide * 0.42f);
            Dyn("UtsushiNick", MeshKit.Alpha, Order + 58, life, true, (rib, u) =>
            {
                float t = u * life;
                UtsushiEchoCut(rib, p - d * (0.1f + 0.05f * size) + Vector2.down * 0.02f, span * 1.2f, bow * 1.15f, wide * 0.32f, (t - UtsushiEchoDelay) / (life - UtsushiEchoDelay), true, lean ? 0.75f : 0.5f);
                UtsushiEchoCut(rib, p, span, bow, wide * 0.34f, t / (life - UtsushiEchoDelay));
                // splinters along the blow
                int n = heavy ? 5 : 4;
                float q = Mathf.Clamp01(t / 0.16f), far = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.2f + q));
                for (int k = 0; k < n && q < 1f; k++)
                {
                    Vector2 way = KMath.Rot(d, (k - (n - 1) * 0.5f) * 21f + 12f * (Hash(k, seed) - 0.5f));
                    float to = size * (0.9f + 0.7f * Hash(k + 5, seed)) * (thrust ? 1.35f : 1f) * far, from = to * q * q, half = (heavy ? 0.028f : 0.026f) * (1f - q);
                    Kite(rib, p + d * 0.05f, way, from, to, half, UtsushiVoid, 0.009f, 0.65f);
                    Kite(rib, p + d * 0.05f, way, from, to, half, k % 2 == 0 ? UtsushiPearl : UtsushiEchoDeep, 0f, 0.65f);
                }
                // the spark itself, whole on the first frame
                float burn = Mathf.Clamp01(t / 0.1f);
                UtsushiStar(rib, p, (heavy ? 0.6f : 0.4f) * (0.85f + 0.6f * burn) * (1f - burn * burn), KMath.Ang(across) + 8f + 30f * burn);
            });
            if (heavy && mask) UtsushiMaskCrack(p, d, lean, floor, behind);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 5 : 2); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-34f, 34f)) * Random.Range(3f, 6.5f), i % 2 == 0 ? UtsushiPearl : UtsushiEchoDeep, 0.02f, Random.Range(0.14f, 0.24f));
        }

        /// <summary>A blow was stopped on a guard: two pearl-edged shards run out along the guard, one splinter comes back, and their outline a beat later.</summary>
        public void UtsushiGuardTick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float along = KMath.Ang(new Vector2(-d.y, d.x));
            MotifGlint(p, 0.17f, UtsushiEchoDeep.WithA(0.85f), UtsushiPearl, 0.09f, 1.9f);
            const float whole = 0.13f, life = whole + UtsushiEchoDelay;
            Dyn("UtsushiGuard", MeshKit.Alpha, Order + 58, life, true, (rib, u) =>
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float q = (u * life - (pass == 0 ? UtsushiEchoDelay : 0f)) / whole;       // the echo first, under it
                    if (q < 0f || q >= 1f) continue;
                    float far = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.25f + q)), half = 0.034f * (1f - q);
                    Vector2 at = pass == 0 ? p - d * 0.09f : p;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 way = k == 2 ? -d : KMath.Dir(along + (k == 0 ? 6f : 186f));
                        float to = (k == 2 ? 0.2f : 0.36f - 0.06f * k) * far, from = to * q * q;
                        if (pass == 0)
                        {
                            UtsushiCord(rib, at + way * from, at + way * to, 0.005f * (1f - q), UtsushiEchoDeep.WithA(0.6f));
                            continue;
                        }
                        Kite(rib, at, way, from, to, half, UtsushiVoid, 0.013f);
                        Kite(rib, at, way, from, to, half, UtsushiEchoDeep);
                        Kite(rib, at, way, from, Mathf.Lerp(from, to, 0.8f), half * 0.42f, UtsushiPearl);
                    }
                }
            });
            for (int i = 0; i < 3; i++) Spark(p, KMath.Dir(along + (i % 2 == 0 ? 0f : 180f) + Random.Range(-20f, 20f)) * Random.Range(2.5f, 4.5f), UtsushiPearl, 0.018f, 0.16f);
        }

        /// <summary>A blow that has landed hard is struck once more by its double, a step behind it, a dark shape with a lavender line. Gone in a third of a second.</summary>
        public void UtsushiAgain(Fighter f)
        {
            if (f != null && f.rig != null) UtsushiDouble(f, UtsushiPuppet.Reeled, 0.3f, new Vector2(-f.facing * 0.42f, 0f), true, 0.03f);
        }

        /// <summary>Its throw slams Kage down: the floor is struck, a mask breaks over him, and the threads that held him fly off.</summary>
        public void UtsushiSlam(Vector2 at, float face)
        {
            UtsushiFloorRing(at, 1.15f);
            UtsushiNick(at + Vector2.up * 0.34f, Vector2.up, true, false, at.y);
        }

        // =========================================================================================== presence

        /// <summary>
        /// Between moves: nothing in Borrowed Face. In Borrowed Blade, now and then, the outline of the smile it wore slips off its head and is gone, or a cut string stirs at one of
        /// its hands.
        /// </summary>
        public void UtsushiAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || f.Vanished || UtsushiStruck(f) || Random.value > 0.35f) return;
            float face = f.facing;
            if (Random.value < 0.45f)
            {
                bool left = Random.value < 0.5f;
                float way = Random.value < 0.5f ? 1f : -1f;
                UtsushiDyn(f, "UtsushiPuppetThread", MeshKit.Alpha, Order + 14, 0.7f, false, (rib, u) =>
                {
                    if (f == null || f.rig == null || f.Vanished) return;
                    Vector2 hand = UtsushiSeen.Hand(f, left), end = hand + new Vector2(way * 0.2f * Mathf.Sin(u * 5f), 0.55f * Mathf.Sin(u * Mathf.PI));
                    UtsushiHungCord(rib, hand, (hand + end) * 0.5f + new Vector2(-way * 0.16f, 0f), end, 0f, Mathf.Sin(u * Mathf.PI), 0.01f, UtsushiEchoDeep);
                });
                return;
            }
            Vector2 head = UtsushiSeen.Head(f);
            UtsushiDyn(f, "UtsushiMaskEcho", MeshKit.Alpha, BehindBoth(f, 12), 0.75f, false, (rib, u) =>
                UtsushiMask(rib, head + new Vector2(-face * 0.5f * KMath.Apply(Ease.OutQuad, u), 0.16f * u), 0.23f, 16f * face * u, 0, false, 1f - u, 0.6f * Mathf.Sin(u * Mathf.PI), true));
        }
    }

    /// <summary>
    /// Utsushi's combat look: the cut of both drawn crescents and its echo, a contact that is nicked twice, and its own glint. What its moves draw besides hangs on their
    /// cues (<see cref="Vfx.UtsushiCue"/>).
    /// </summary>
    public sealed class UtsushiLook : CombatLook
    {
        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade || slot == TrailSlot.BladeN ? new UtsushiEchoTrail(parent, order, f, slot == TrailSlot.BladeN) : null;

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            // a mask of the play strikes with all it has, whatever it borrowed
            bool heavy = w.heavy || w.knockdown || crit || InPlay(a, w), drawn = a != null && a.rig != null;
            if (!drawn) { v.UtsushiNick(p, dir, heavy, PhaseTwo(a)); return true; }
            p = UtsushiSeen.Lands(a, w, p);
            v.UtsushiNick(p, dir, heavy, PhaseTwo(a), a.rig.groundY, !HasMasks(a.move), Vfx.BehindBoth(a, 22), w.strikeVector == StrikeVector.Thrust);
            if (w.knockdown || w.launch || crit)
            {
                // the heaviest blows, once they have landed: the air is torn, and its double strikes them again behind it
                // (not behind its answer to a caught blow: two crossed cuts lie over that place already)
                if (a.move == null || a.move.id != UtsushiAbilities.CounterAnswer) v.UtsushiWound(p, dir, Vfx.BehindBoth(a, 25));
                v.UtsushiAgain(a);
            }
            return true;
        }

        /// <summary>One of the three masks of the Masquerade strikes. Its echo strikes as an echo does.</summary>
        static bool InPlay(Fighter a, HitWindow w) => a != null && a.move != null && a.move.id.StartsWith("utsushi.mask") && a.move.hits.Contains(w);

        /// <summary>Its arts bring the masks that break on their blows with them.</summary>
        static bool HasMasks(MoveDef m) => m != null && (m.id == UtsushiAbilities.Fang || m.id == UtsushiAbilities.Palm || m.id == UtsushiAbilities.CounterAnswer || m.id.StartsWith(UtsushiAbilities.Crescent));

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.UtsushiGuardTick(p, dir);
            return true;
        }

        /// <summary>Its throw strikes the floor with Kage.</summary>
        public override bool Quake(Fighter f, Vector2 ground)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.UtsushiSlam(new Vector2(ground.x, f != null && f.rig != null ? f.rig.groundY : ground.y), f != null ? f.facing : 1f);
            return true;
        }

        /// <summary>The light on what strikes next: pearl, or red on its hands when no guard stops it.</summary>
        public override bool Glint(Fighter f)
        {
            Vfx.I?.UtsushiGlint(f);
            return true;
        }
    }
}
