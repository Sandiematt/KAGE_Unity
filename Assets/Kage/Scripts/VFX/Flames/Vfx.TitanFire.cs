using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The fire of Takashi's Susanoo, alive. Until 2027-01-02 it was a piece of the giant's picture that was only stretched up and down. Now the giant stands in it: a deep fire behind its back that frames it against the
    /// sky, a bright one along the hem of its armour that is low where Takashi stands, more on its shoulder plates and at its eye. And what is going to strike burns: the hand or the blade, from the moment it is
    /// drawn back, higher and higher until it comes. That and the light on the limb (<see cref="TakashiSusanooView"/>) are what its blows are read by.
    /// </summary>
    public partial class Vfx
    {
        internal void TitanBurns(Fighter f, TitanWatch w)
        {
            if (f?.rig == null) return;
            bool On() => f != null && f.rig != null && w.Now == TitanWatch.State.Stands && w.View != null;
            float Clock() => f.ctx != null ? f.ctx.Clock.Frame / 60f : 0f;
            // it grows out of the deck as the giant bursts out of him
            float Grown() => Brush.Out(Mathf.Clamp01(w.Age / 22f));
            Track("TitanFireBehind", Flames.Paint(FlamePaint.Deep), BehindBoth(f, 13), float.PositiveInfinity, (r, _) =>
            {
                if (!On()) return false;
                float t = Clock(), up = Grown(), face = f.facing, lean = w.View.Blown;
                Vector2 p = new(f.Pos.x, f.Floor - .03f);
                for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * 1.02f, high = (i is 0 or 5 ? 2.5f : i is 1 or 4 ? 3.9f : 4.9f) * (1f + .10f * Mathf.Sin(t * 1.7f + i * 1.9f));
                    Flames.Stand(r, FlameKind.Pyre, p + new Vector2(face * (x - .25f), 0f), high * up, t * (.62f + .05f * (i % 3)) + i * .37f, lean * high * .9f - face * .12f * high, wide: 1.05f, flip: i % 2 == 0, alpha: .96f);
                }
                return true;
            });
            // the same place among the two as the front of its armour, a duel lifts him and lets him down again
            foreach (int order in new[] { FightBuilder.FoeSortOrder, FightBuilder.PlayerSortOrder })
            {
                int mine = order;
                // under the near plate, the near arm and the blade, and over everything else of it
                Track("TitanFirePlates", Flames.Paint(FlamePaint.Gold), mine + 3, float.PositiveInfinity, (r, _) =>
                {
                    if (!On()) return false;
                    if (f.rig.baseOrder != mine) return true;
                    Plates(r, w.View, Clock(), Grown(), w.View.Blown, f.facing);
                    Strikes(r, f, w.View, Clock(), f.facing, false);
                    return true;
                });
                Track("TitanFire", Flames.Paint(FlamePaint.Gold), mine + 5, float.PositiveInfinity, (r, _) =>
                {
                    if (!On()) return false;
                    if (f.rig.baseOrder != mine) return true;
                    var view = w.View;
                    float t = Clock(), up = Grown(), face = f.facing, floor = f.Floor - .03f, lean = view.Blown, seen = Mathf.Lerp(.45f, 1f, view.Veil);
                    // the hem: high at both sides, and hardly there where he stands in it, or Kage
                    Flames.Start();
                    const int n = 26;
                    for (int i = 0; i <= n; i++)
                    {
                        float v = i / (float)n * 2f - 1f, side = Mathf.Abs(v);
                        float x = f.Pos.x + v * 3.05f, kage = f.opponent != null ? Mathf.Lerp(.30f, 1f, Mathf.InverseLerp(.45f, 1.1f, Mathf.Abs(x - f.opponent.Pos.x))) : 1f;
                        Flames.To(new Vector2(x, floor), Vector2.up, kage * Mathf.Lerp(.34f, 1f, Mathf.InverseLerp(.22f, .62f, side)) * Mathf.Lerp(1f, .55f, Mathf.InverseLerp(.8f, 1f, side)), side > .97f ? .6f : 0f);
                    }
                    Flames.Lay(r, 1.55f * up, t * .9f, new Vector2(lean * 1.4f, 0f), alpha: seen);
                    Strikes(r, f, view, t, face, true);
                    return true;
                });
            }
        }

        /// <summary>On its shoulder plates, and a thread from its eye.</summary>
        static void Plates(Ribbon r, TakashiSusanooView view, float t, float up, float lean, float face)
        {
            (Vector2 a, Vector2 b) = view.NearPlate;
            for (int i = 0; i < 4; i++)
                Flames.Stand(r, FlameKind.Pyre, Vector2.Lerp(a, b, .12f + .26f * i), (1.55f + .30f * Mathf.Sin(i * 2.1f)) * up, t * (.85f + .07f * i) + i * .41f, lean * 1.1f - face * .36f, wide: .9f, flip: i % 2 == 0, afloat: .5f);
            (a, b) = view.FarPlate;
            for (int i = 0; i < 2; i++)
                Flames.Stand(r, FlameKind.Pyre, Vector2.Lerp(a, b, .25f + .4f * i), (1.15f - .15f * i) * up, t * (.9f + .1f * i) + i * .63f, lean - face * .26f, wide: .9f, flip: i % 2 == 1, afloat: .8f);
            Flames.Stand(r, FlameKind.Lick, view.EyesAt + new Vector2(-face * .05f, 0f), .95f * up, t * 1.1f, -face * .42f, turn: face * 38f, wide: .8f, afloat: .9f);
        }

        /// <summary>The fist that is drawn back, or the blade: as it is held back the fire on it grows, and the blow leaves it behind. A tall one behind it and a low one before it, so that the steel and the fingers are read.</summary>
        static void Strikes(Ribbon r, Fighter f, TakashiSusanooView view, float t, float face, bool before)
        {
            var (limb, held) = view.Aims;
            if (held <= .02f || limb == TakashiSusanooView.Limb_.Trunk) return;
            float grow = Brush.Out(held);
            if (limb == TakashiSusanooView.Limb_.Blade)
            {
                Flames.Start();
                Vector2 hilt = view.AlongBlade(.10f), tip = view.AlongBlade(1f), d = (tip - hilt).normalized, n = new(-d.y, d.x);
                if (Mathf.Abs(n.y) > .15f ? n.y < 0f : n.x * face > 0f) n = -n;
                Vector2 way = (Vector2.up * .8f + n * (.45f + d.y * d.y)).normalized;
                float sag = (tip - hilt).magnitude * (before ? .03f : .085f);
                const int cuts = 16;
                for (int i = 0; i <= cuts; i++)
                {
                    float v = i / (float)cuts;
                    // it runs up the blade from the guard, and is at the point as the blow comes
                    Flames.To(Vector2.Lerp(hilt, tip, v) - n * (sag * 4f * v * (1f - v)), way, .55f + .45f * v, Mathf.Clamp01((v - grow * 1.1f) * 6f) * .8f + (v < .04f ? .5f : 0f));
                }
                Flames.Lay(r, (before ? .62f : 1.65f) * (.5f + .5f * grow), before ? t * 1.15f : t, view.BladeLag * (before ? .4f : 1f), before ? .4f : 0f);
                return;
            }
            Vector2 at = limb == TakashiSusanooView.Limb_.Far ? view.FarHand : view.NearHand;
            if (before)
            {
                for (int i = -1; i <= 1; i += 2) Flames.Stand(r, FlameKind.Lick, at + new Vector2(i * .30f, -.10f), 1.25f * grow, t * 1.2f + i * .3f, view.HandLag.x * .4f + i * .15f, wide: 1.1f, flip: i < 0, afloat: .9f);
                return;
            }
            for (int i = 0; i < 3; i++)
                Flames.Stand(r, FlameKind.Pyre, at + new Vector2((i - 1) * .36f, -.55f + .14f * Mathf.Abs(i - 1)), (i == 1 ? 2.7f : 1.9f) * grow, t * (1f + .12f * i) + i * .4f, view.HandLag.x * .5f + (i - 1) * .26f, wide: 1.1f, flip: i == 0, afloat: .8f);
        }

        // ---------------------------------------------------------------- what it sets alight
        /// <summary>A pillar of fire out of the broken deck: up in a few frames, then it is eaten away.</summary>
        void TitanPillar(Vector2 foot, float high, float wide, float life, float wait, int seed, int order = Order + 24, FlamePaint paint = FlamePaint.Gold)
        {
            float last = life * 1.5f;
            Dyn("TitanPillar", Flames.Paint(paint), order, last + wait, false, (r, u) =>
            {
                float t = (u * (last + wait) - wait) / last;
                if (t <= 0f) return;
                float up = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t * 3.4f)), gone = Brush.Smooth(.34f, 1f, t);
                Flames.Stand(r, FlameKind.Pyre, foot - Vector2.up * .03f, high * 1.25f * up, t * last + seed * .17f, .10f * high * Mathf.Sin(seed * 2.3f), gone * .82f, .2f * (1f - t), 1f, Mathf.Clamp(wide / (high * .55f), .8f, 1.9f), flip: seed % 2 == 0);
            });
        }

        /// <summary>A row of fire that goes with something on the deck until <paramref name="still"/> says no more.</summary>
        void TitanGroundFire(string name, int order, System.Func<(float left, float right, float floor, float height, float eaten)?> still)
        {
            Track(name, Flames.Paint(FlamePaint.Gold), order, 6f, (r, u) =>
            {
                if (still() is not { } at) return false;
                Flames.Ground(r, at.left, at.right, at.floor - .03f, at.height, u * 6f, .2f, at.eaten);
                return true;
            });
        }
    }
}
