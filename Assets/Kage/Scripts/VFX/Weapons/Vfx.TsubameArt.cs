using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// What the storm does for Thousand Swallows (<see cref="ThousandSwallowsArt"/>, docs/weapon-vfx/tsubame.md): the same thin struck bolts, teeth and torn
        /// shades as in a fight, and none of them slides. The art has a storm of its own and ticks it.
        /// </summary>
        public sealed partial class TsubameStorm
        {
            /// <summary>One frame of the gathering: arcs jump from fang to fang, closer together as it goes on, and now and then one goes into the deck.</summary>
            internal void ArtGather(int f)
            {
                int every = f < 14 ? 6 : 4;
                if (f % every == 0) Strike(default, default, 0.014f + 0.0004f * f, 0.055f, 7, every + 2, 1, ride: Ride.Across, bow: f % (2 * every) == 0 ? 0.16f : -0.1f, tail: 0.7f, head: 0.7f);
                if (f % 5 == 1) Along(f % 2 == 0 ? Ride.Main : Ride.Off, 4, swing: false);
                if (f % 9 != 4) return;
                Vector2 tip = Blade(f % 2 == 0, 1f), to = new(tip.x + (f % 2 == 0 ? 0.16f : -0.2f), Floor);
                Strike(tip, to, 0.016f, 0.08f, 7, 6, 1, tail: 0.6f, head: 0.9f);
                Put(Mark.Deck, to, 90f, 0.2f, 7);
            }

            /// <summary>
            /// He goes through the foe: one bolt from where he was to the foe and on to where he stands now, struck whole. The tooth in the foe leans another way
            /// each time.
            /// </summary>
            internal void ArtPass(Vector2 from, Vector2 through, Vector2 to, int blow)
            {
                float half = 0.026f + 0.002f * blow;
                Strike(from, through, half, 0.12f, Corner(from, through), 11, 2, real: true, tail: 0.35f, head: 1f);
                Strike(through, to, half, 0.12f, Corner(through, to), 10, 2, real: true, tail: 1f, head: 0.5f, after: 1);
                float angle = KMath.Ang(through - from);
                Put(blow == 5 ? Mark.Heavy : Mark.Hit, through, angle, blow == 5 ? 1.3f : 0.95f, 9);
                Scatter(through, angle, 70f, 7 + blow, 7f);
                if (to.y < Floor + 1.3f) Put(Mark.Deck, new Vector2(to.x, Floor), 90f, 0.26f, 8, 1);
            }

            static int Corner(Vector2 a, Vector2 b) => Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 0.15f), 4, MostSegments);

            /// <summary>He leaves himself behind, torn. It stands there until <see cref="ArtRelease"/>: none of it goes out before. Thinner than in a fight, for there are five.</summary>
            internal void ArtShade(int frames) => Shade(Vector2.zero, frames * 2 + 24, 0.25f);

            /// <summary>The breath before: a hair of light up each fang, and nothing else.</summary>
            internal void ArtSign()
            {
                Along(Ride.Main, 6, swing: false);
                Along(Ride.Off, 6, 1, false);
            }

            /// <summary>
            /// Every shade strikes at once: a bolt from each through the foe, and over them the cross of two, nearly four metres long, struck again on a new path
            /// every two or three frames. Light runs along the deck both ways.
            /// </summary>
            internal void ArtRelease(Vector2 at, Vector2[] shades, float face)
            {
                foreach (var shade in Shades()) shade.Hurry(5f * Frame);
                for (int i = 0; i < shades.Length; i++)
                {
                    Vector2 from = shades[i], on = at + (at - from).normalized * 0.45f;
                    Strike(from, on, 0.022f, 0.1f, Corner(from, on), 9, 1, real: true, tail: 0.8f, head: 0.3f);
                }
                Put(Mark.Heavy, at, 0f, 2f, 16);
                Scatter(at, 90f, 180f, 26, 10f);
                const float far = 1.95f, high = 1.25f;
                Vector2 under = new(at.x, Floor), a = new(far * face, high), b = new(far * face, -high);
                Vector2 Over(Vector2 p) => new(p.x, Mathf.Max(p.y, Floor + 0.03f));
                Strike(at - a * 0.95f, at + a, 0.056f, 0.16f, 14, 18, 4, real: true, tail: 0.5f, head: 0.5f, after: 1);
                Strike(at - b * 0.95f, Over(at + b), 0.056f, 0.16f, 14, 18, 4, real: true, tail: 0.5f, head: 0.5f, after: 2);
                Strike(at, under, 0.03f, 0.1f, 6, 11, 1, real: true, tail: 1f, head: 1f, after: 3);
                Put(Mark.Deck, under, 90f, 0.5f, 12, 3);
                for (int side = -1; side <= 1; side += 2) Strike(under, under + new Vector2(1.7f * side, 0f), 0.026f, 0.05f, 10, 12, 1, real: true, after: 4);
                WeaponAccents.Play("VFX_Kage_Tsubame_Cross", at, 1.6f, face, owner: _f, real: true);
            }
        }
    }
}
