using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The steps from floor to floor of an arena with ledges, read off its data once (SAN-340): jump up through, leap across, climb, drop through. A foe's mind asks for
    /// the first step from his floor to Kage's (<see cref="Next"/>). There is no path search over the ground: an arena has a handful of floors, and between two of them
    /// there is a step or there is none. A null ledge is the road's floor.
    /// </summary>
    public sealed class ArenaWays
    {
        public enum Kind { Jump, Leap, Climb, Drop }

        public sealed class Step
        {
            public Kind Kind;
            public ArenaFloors.Ledge From, To;
            /// <summary>Where it can be begun from, world x.</summary>
            public float Left, Right;
            /// <summary>The side a leap goes to.</summary>
            public int Side;
            public ArenaFloors.Climb Climb;

            /// <summary>The nearest place to <paramref name="x"/> to begin it from.</summary>
            public float Begin(float x) => Mathf.Clamp(x, Left, Right);
            /// <summary>Where it ends when it is begun at <paramref name="x"/>.</summary>
            public float End(float x) => Kind switch
            {
                Kind.Climb => Climb.LandsAt,
                Kind.Leap => Side > 0 ? To.Left + Inset : To.Right - Inset,
                _ => x,
            };
        }

        /// <summary>The highest ledge a jump with a second one leads to: at its best it is 2.04 m (ADR-0018), and a foe times it well.</summary>
        public const float JumpsUp = 2.01f;
        /// <summary>The widest gap a leap crosses, and how far down it may end.</summary>
        public const float LeapsOver = 1.25f, LeapsDown = 1.6f;
        /// <summary>He stands this far in from an end to begin or end a step.</summary>
        const float Inset = .3f;
        const int MostSteps = 5;
        /// <summary>What a step costs that comes up right where Kage stands, in metres of walking.</summary>
        const float IntoHim = 4f;

        readonly List<Step> _steps = new();
        public IReadOnlyList<Step> Steps => _steps;

        public ArenaWays(ArenaFloors floors) : this(floors.Ledges, floors.Climbs) { }

        internal ArenaWays(IReadOnlyList<ArenaFloors.Ledge> ledges, IReadOnlyList<ArenaFloors.Climb> climbs)
        {
            foreach (var to in ledges)
            {
                Rise(null, to);
                foreach (var from in ledges) if (from != to && from.Encounter == to.Encounter) Rise(from, to);
            }
            foreach (var c in climbs)
            {
                Hold(null, c);
                foreach (var from in ledges) if (from != c.Onto && from.Spans(c.X, .1f)) Hold(from, c);
            }
            foreach (var from in ledges) Fall(from, ledges);
        }

        static float Top(ArenaFloors.Ledge l) => l?.Top ?? 0f;

        void Rise(ArenaFloors.Ledge from, ArenaFloors.Ledge to)
        {
            float up = to.Top - Top(from);
            if (up > JumpsUp) return;
            float left = from == null ? to.Left : Mathf.Max(from.Left, to.Left), right = from == null ? to.Right : Mathf.Min(from.Right, to.Right);
            if (right > left)
            {
                if (up < .1f) return;
                float inset = Mathf.Min(Inset, (right - left) / 2f);
                _steps.Add(new Step { Kind = Kind.Jump, From = from, To = to, Left = left + inset, Right = right - inset });
            }
            else if (left - right <= LeapsOver && up >= -LeapsDown)
            {
                int side = to.Middle > from.Middle ? 1 : -1;
                float at = side > 0 ? from.Right - Inset / 2f : from.Left + Inset / 2f;
                _steps.Add(new Step { Kind = Kind.Leap, From = from, To = to, Left = at, Right = at, Side = side });
            }
        }

        void Hold(ArenaFloors.Ledge from, ArenaFloors.Climb c)
        {
            float at = Top(from);
            if (at < c.Foot - Fighter.TakesHoldAbove || at > c.Top - Fighter.LeavesTopBelow) return;
            _steps.Add(new Step { Kind = Kind.Climb, From = from, To = c.Onto, Left = c.X, Right = c.X, Climb = c });
        }

        /// <summary>Through a ledge, onto whatever lies under each part of it.</summary>
        void Fall(ArenaFloors.Ledge from, IReadOnlyList<ArenaFloors.Ledge> ledges)
        {
            var cuts = new List<float> { from.Left, from.Right };
            foreach (var l in ledges)
                if (l != from && l.Top < from.Top)
                    foreach (float x in new[] { l.Left, l.Right }) if (x > from.Left && x < from.Right) cuts.Add(x);
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                if (cuts[i + 1] - cuts[i] < Inset) continue;
                float middle = (cuts[i] + cuts[i + 1]) / 2f;
                ArenaFloors.Ledge under = null;
                foreach (var l in ledges) if (l != from && l.Top < from.Top && l.Spans(middle) && (under == null || l.Top > under.Top)) under = l;
                _steps.Add(new Step { Kind = Kind.Drop, From = from, To = under, Left = cuts[i] + .1f, Right = cuts[i + 1] - .1f });
            }
        }

        /// <summary>
        /// The first step of the shortest way from <paramref name="from"/> to <paramref name="to"/> for who stands at <paramref name="x"/>, or null when nothing leads there.
        /// A way that ends right where Kage stands (<paramref name="kage"/>) counts longer.
        /// </summary>
        public Step Next(ArenaFloors.Ledge from, ArenaFloors.Ledge to, float x, float kage, bool climbs)
        {
            float best = float.MaxValue;
            return from == to ? null : Search(from, to, x, kage, climbs, 0UL, MostSteps, 0f, ref best);
        }

        static ulong Bit(ArenaFloors.Ledge l) => 1UL << ((l == null ? 0 : l.Index + 1) & 63);

        Step Search(ArenaFloors.Ledge from, ArenaFloors.Ledge to, float x, float kage, bool climbs, ulong been, int left, float cost, ref float best)
        {
            if (left == 0) return null;
            been |= Bit(from);
            Step first = null;
            foreach (var s in _steps)
            {
                var on = s.To;
                if (on is { Out: true })
                {
                    if (s.Kind != Kind.Drop) continue;      // a broken ledge is no way up, and who drops onto it goes on to the floor
                    on = null;
                }
                if (s.From != from || (been & Bit(on)) != 0 || (s.Kind == Kind.Climb && !climbs)) continue;
                float at = s.Begin(x), end = s.End(at), sum = cost + Mathf.Abs(at - x) + Effort(s);
                if (on == to && s.Kind is Kind.Climb or Kind.Leap && Mathf.Abs(end - kage) < 1f) sum += IntoHim;
                if (sum >= best) continue;
                if (on == to) (best, first) = (sum, s);
                else if (Search(on, to, end, kage, climbs, been, left - 1, sum, ref best) != null) first = s;
            }
            return first;
        }

        static float Effort(Step s) => s.Kind switch { Kind.Jump => 1f, Kind.Leap => 1.5f, Kind.Climb => 1f + s.Climb.Top - Mathf.Max(s.Climb.Foot, Top(s.From)), _ => .5f };
    }
}
