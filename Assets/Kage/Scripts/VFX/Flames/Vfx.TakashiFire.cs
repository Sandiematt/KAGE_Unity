using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>
    /// What burns on Takashi in his last phase: the ring-guard sword, from its guard to its point, and nothing else of him (the owner, 2027-01-02: "only keep the fire in the sword, not on Takashi's body").
    /// Until that day the sword's fire was part of his drawings, one stiff shape in all of them that turned with the blade, which is why it never burned.
    /// <para>The fire stands up whichever way the blade points, is left behind by a swing and catches up with it, and grows while the edge is live. It lies in two rows, one behind his drawing and a lower one before
    /// it, so the blade is in it and is still read. Everything goes by his own time (<see cref="TakashiVoid.Now"/>): a hit-stop holds it.</para>
    /// </summary>
    public partial class Vfx
    {
        sealed class SunFire
        {
            /// <summary>How much of it burns, and how high it has grown. It is drawn out of the scabbard in flames and goes home without.</summary>
            public float sword, grown;
            /// <summary>How far behind the blade its fire is, at the guard and at the point, metres.</summary>
            public Vector2 lagGuard, lagTip;
            public Vector2 guard, tip, chest;
            public float clock;
            public int last = -1;
            public bool there;
        }

        /// <summary>A blade shorter than this in the drawing is in its scabbard: drawn it is 2.1 m, sheathed at most 1.5.</summary>
        const float SwordOut = 1.7f;

        /// <summary>Burns until he is not in that phase any more. Asked for again by <see cref="TakashiVoid"/> when it has not been drawn for some frames.</summary>
        internal void TakashiFire(Fighter f, TakashiVoid w)
        {
            if (f?.rig == null) return;
            var s = new SunFire();
            bool Burns() => f != null && f.rig != null && f.isActiveAndEnabled && f.state != FState.KO && TakashiAbilities.In(f, TakashiAbilities.InfiniteSilence);
            int Behind() => (f.Sprites != null ? f.Sprites.Body.sortingOrder : f.rig.baseOrder) - 1;
            var paint = Flames.Paint(FlamePaint.Sun);
            // his place among the two changes as they strike: two layers for each of the two places he may have
            foreach (int order in new[] { FightBuilder.FoeSortOrder, FightBuilder.PlayerSortOrder })
            {
                int mine = order;
                Track("TakashiFireBehind", paint, mine - 1, float.PositiveInfinity, (r, _) =>
                {
                    if (!Burns()) return false;
                    Kindle(f, w, s);
                    if (!s.there || Behind() != mine - 1) return true;
                    Blade(r, s, f, 1.10f, 0f, 0f);
                    return true;
                });
                Track("TakashiFireBefore", paint, mine + 1, float.PositiveInfinity, (r, _) =>
                {
                    if (!Burns()) return false;
                    if (!s.there || Behind() != mine - 1) return true;
                    Blade(r, s, f, .58f, .45f, .05f);
                    return true;
                });
            }
        }

        /// <summary>Where everything is now, and how far the fire is behind it.</summary>
        static void Kindle(Fighter f, TakashiVoid w, SunFire s)
        {
            if (w.Now == s.last) return;
            float dt = s.last < 0 ? 1f / 60f : Mathf.Clamp(w.Now - s.last, 1, 6) / 60f;
            bool first = s.last < 0;
            s.last = w.Now;
            s.clock += dt;
            if (f.ctx != null) w.FireAt = f.ctx.Clock.Frame;
            Now(f);
            Vector2 guard = Weapon(f, .10f), tip = Weapon(f, 1f), chest = Chest(f);
            bool jumped = first || (chest - s.chest).sqrMagnitude > 1.2f;          // a step through the air, a warp: nothing trails across the stage
            Vector2 a = jumped ? Vector2.zero : (guard - s.guard) / dt, b = jumped ? Vector2.zero : (tip - s.tip) / dt;
            (s.guard, s.tip, s.chest) = (guard, tip, chest);
            float ease = 1f - Mathf.Exp(-13f * dt);
            s.lagGuard = Vector2.Lerp(s.lagGuard, Vector2.ClampMagnitude(-a * .045f, .5f), ease);
            s.lagTip = Vector2.Lerp(s.lagTip, Vector2.ClampMagnitude(-b * .045f, 1.25f), ease);
            bool enters = f.IsAttacking && f.move == TakashiAbilities.ExpansionMove && f.moveFrame < 104, drawn = (tip - guard).magnitude > SwordOut * .9f;
            s.sword = Mathf.MoveTowards(s.sword, drawn && !enters ? 1f : 0f, dt * (drawn ? 5f : 9f));
            bool live = f.IsAttacking && f.move.hits.Count > 0 && f.MoveTime >= f.move.hits[0].from - 5 && f.MoveTime <= Fighter.LastActiveFrame(f.move) + 3
                || f.IsAttacking && f.move.id == TakashiAbilities.SwordRush && f.moveFrame is >= TakashiAbilities.RushCalls - 8 and < TakashiAbilities.RushGreat;
            s.grown = Mathf.MoveTowards(s.grown, live ? 1f : 0f, dt * (live ? 9f : 2.6f));
            s.there = !f.Vanished;
        }

        /// <summary>A row along the back of the blade, which hangs through a little between its ends.</summary>
        static void Blade(Ribbon r, SunFire s, Fighter f, float height, float from, float up)
        {
            if (s.sword <= .01f) return;
            Vector2 along = s.tip - s.guard, d = along.normalized, n = new(-d.y, d.x);
            // the side its fire stands on is the upper one; upright, the one away from Kage
            if (Mathf.Abs(n.y) > .12f ? n.y < 0f : n.x * f.facing > 0f) n = -n;
            // straight up, and the more the blade itself points there, the more off its side
            Vector2 way = (Vector2.up + n * (.30f + 1.25f * d.y * d.y)).normalized;
            float length = along.magnitude, floor = Floor(f);
            Flames.Start();
            const int cuts = 12;
            for (int i = 0; i <= cuts; i++)
            {
                float t = i / (float)cuts;
                Vector2 p = s.guard + along * t - n * (.060f * length * 4f * t * (1f - t)) + n * up, lag = Vector2.Lerp(s.lagGuard, s.lagTip, t) / Mathf.Max(.2f, height);
                float high = Mathf.Lerp(.55f, 1f, Mathf.Clamp01(t * 2.2f)) * Mathf.Lerp(1f, .55f, Mathf.Clamp01((t - .72f) / .28f));
                Flames.To(p, way * (1f + .35f * s.grown) + lag * .8f, high, p.y < floor + .04f ? 1f : t < .04f ? .55f : t > .96f ? .6f : 0f);       // what is in the deck does not burn
            }
            Flames.Lay(r, height * s.sword, s.clock, from: from, eaten: .5f * (1f - s.sword), flare: .12f * s.grown);
        }

        /// <summary>An explosion out of the game's fire.</summary>
        internal void FireBurst(Vector2 at, float radius, FlamePaint paint, float life = .62f, int order = Order + 34, float floor = float.NegativeInfinity)
        {
            float turn = Random.Range(-25f, 25f);
            bool flip = Random.value < .5f;
            Dyn("FireBurst", Flames.Paint(paint, true), order, life, false, (r, u) => Flames.Explode(r, at, radius, Mathf.Max(.02f, u), turn, flip, floor: floor));
        }
    }
}
