using System.Collections.Generic;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The floors of a road that has ledges (SAN-315, ADR-0018): the ledges themselves, their colliders and the climbs that lead to them.
    /// <see cref="FightContext.Floors"/> holds it, and is null on every stage without a ledge: there the one floor is at height 0, and nothing of this runs.
    /// <para><b>One-way.</b> A ledge's collider touches nothing by itself but what is told to stand on it. Each fighter decides that for each ledge once a
    /// frame (Fighter.Floors.cs) and says so with <see cref="Ledge.Hold"/>; a ragdoll's body parts are told the same way. Whatever else is to rest on a
    /// ledge (SAN-339's boxes) does it like them, with <see cref="Hold"/>.</para>
    /// <para><b>The queries</b> are for whoever plans a way about the arena (SAN-340): the floor under a point, the ledges and climbs, and the climbs that lead to a
    /// ledge. Whether a fighter can climb is <see cref="Fighter.CanClimb"/>.</para>
    /// </summary>
    public sealed class ArenaFloors
    {
        /// <summary>A level over the road's floor, in metres.</summary>
        public sealed class Ledge
        {
            public readonly int Index;
            public readonly string Id;
            /// <summary>The encounter of the road it belongs to (its index).</summary>
            public readonly int Encounter;
            public readonly float Left, Right, Top;
            public float Middle => (Left + Right) / 2f;
            public BoxCollider2D Collider { get; internal set; }

            internal Ledge(int index, int encounter, StretchLedge l)
            {
                Index = index;
                Encounter = encounter;
                Id = l.Id;
                (Left, Right, Top) = ((float)l.From, (float)l.To, (float)l.Top);
            }

            /// <summary>A foe has broken it: for this while it holds nobody and nothing (<see cref="ArenaFloors.Break"/>).</summary>
            public bool Out => _out > 0;
            internal int _out;

            /// <summary>It is under <paramref name="x"/>, or no further than <paramref name="over"/> from its end. Never while it is out.</summary>
            public bool Under(float x, float over = 0f) => _out <= 0 && Spans(x, over);
            /// <summary>The same by its place alone, out or not.</summary>
            internal bool Spans(float x, float over = 0f) => x >= Left - over && x <= Right + over;

            /// <summary>Whether <paramref name="body"/> stands on it (true) or goes through it. Asked before it is set, so a contact is not made anew each frame.</summary>
            public void Hold(Collider2D body, bool on)
            {
                if (body == null || Collider == null) return;
                if (Physics2D.GetIgnoreCollision(body, Collider) == on) Physics2D.IgnoreCollision(body, Collider, !on);
            }
        }

        /// <summary>A place to climb, in metres.</summary>
        public sealed class Climb
        {
            public readonly int Index;
            public readonly int Encounter;
            public readonly float X, Foot;
            /// <summary>The ledge at its top.</summary>
            public readonly Ledge Onto;
            public readonly string Look;
            /// <summary>The height of its top, which is that of its ledge.</summary>
            public float Top => Onto.Top;
            /// <summary>World x where a climber's feet come down on the ledge: over the climb, or as far in as he needs to stand.</summary>
            public float LandsAt => Mathf.Clamp(X, Onto.Left + Mathf.Min(StepIn, Onto.Middle - Onto.Left), Onto.Right - Mathf.Min(StepIn, Onto.Right - Onto.Middle));
            const float StepIn = .4f;

            internal Climb(int index, int encounter, StretchClimb c, Ledge onto)
            {
                Index = index;
                Encounter = encounter;
                (X, Foot, Onto, Look) = ((float)c.X, (float)c.Foot, onto, c.Look);
            }
        }

        /// <summary>How thick a ledge's collider is, downwards from its top.</summary>
        public const float Thickness = .3f;
        /// <summary>A point this far under a ledge's top is still on it.</summary>
        public const float Slack = .06f;

        readonly List<Ledge> _ledges = new();
        readonly List<Climb> _climbs = new();
        readonly GameObject _root;

        public IReadOnlyList<Ledge> Ledges => _ledges;
        public IReadOnlyList<Climb> Climbs => _climbs;

        ArenaWays _ways;
        /// <summary>The steps between its floors, for a foe's mind (SAN-340).</summary>
        public ArenaWays Ways => _ways ??= new ArenaWays(this);

        /// <summary>The ledges and climbs of <paramref name="data"/>, their colliders under <paramref name="parent"/> (the fight's root). Null for a road without any.</summary>
        public static ArenaFloors Build(Transform parent, StretchData data) => data.HasLedges ? new ArenaFloors(parent, data) : null;

        ArenaFloors(Transform parent, StretchData data)
        {
            _root = new GameObject("Ledges");
            _root.transform.SetParent(parent, false);
            var made = new Dictionary<StretchLedge, Ledge>();
            for (int e = 0; e < data.Encounters.Length; e++)
            {
                var arena = data.Encounters[e].Arena;
                if (arena == null) continue;
                foreach (var l in arena.Ledges)
                {
                    var ledge = new Ledge(_ledges.Count, e, l);
                    var go = new GameObject("Ledge " + l.Id) { layer = PhysicsLayers.Ground };
                    go.transform.SetParent(_root.transform, false);
                    go.transform.localPosition = new Vector3((ledge.Left + ledge.Right) / 2f, ledge.Top, 0f);
                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(ledge.Right - ledge.Left, Thickness);
                    box.offset = new Vector2(0f, -Thickness / 2f);
                    ledge.Collider = box;
                    _ledges.Add(ledge);
                    made.Add(l, ledge);
                }
                foreach (var c in arena.Climbs) _climbs.Add(new Climb(_climbs.Count, e, c, made[c.Onto]));
            }
        }

        /// <summary>The colliders go; whoever stood on a ledge stands on the road's floor again.</summary>
        public void Dispose()
        {
            if (_root != null) MeshKit.DestroySafe(_root);
        }

        // ---------------- what stands on a ledge ----------------

        /// <summary>Whether a body that is no fighter (a box, a body part) is held by <paramref name="ledge"/> or goes through it.</summary>
        public void Hold(Collider2D body, Ledge ledge, bool on) => ledge.Hold(body, on);

        /// <summary>Lets <paramref name="body"/> through every ledge. For a new body: until told so, physics stops it on each of them from every side.</summary>
        public void LetThrough(Collider2D body)
        {
            foreach (var l in _ledges) l.Hold(body, false);
        }

        // ---------------- a ledge that breaks (SAN-339) ----------------

        /// <summary>A ledge has gone out (true), or is back. For the drawing.</summary>
        public event System.Action<Ledge, bool> DeckChanged;

        /// <summary>It is out for some seconds. Whoever stands on it falls on his next frame, and its steps are no way for a foe meanwhile (<see cref="ArenaWays"/>).</summary>
        public void Break(Ledge ledge, int frames)
        {
            bool was = ledge.Out;
            ledge._out = Mathf.Max(ledge._out, frames);
            if (!was && ledge.Out) DeckChanged?.Invoke(ledge, true);
        }

        /// <summary>
        /// Last thing in a frame (<see cref="StretchSession"/>): the ledges that are out come back in their time, and a blow of a foe who breaks them (<see cref="LedgeWay.Breaks"/>) has
        /// met the one his target stands on. He never breaks his own.
        /// </summary>
        internal void Tick(FightContext ctx)
        {
            foreach (var l in _ledges) if (l._out > 0 && --l._out == 0) DeckChanged?.Invoke(l, false);
            foreach (var s in ctx.Sweeps)
            {
                if (s.owner == null || s.owner.team == 0 || s.owner.Character?.ledgeWay != LedgeWay.Breaks || s.owner.opponent == null) continue;
                if (s.owner.opponent.FloorLedge is not { Out: false } ledge || s.owner.FloorLedge == ledge) continue;
                float high = Mathf.Max(s.from.y, s.to.y) + s.radius, low = Mathf.Min(s.from.y, s.to.y) - s.radius;
                if (high < ledge.Top - Thickness || low > ledge.Top || !ledge.Spans(s.to.x, s.radius)) continue;
                Break(ledge, Tuning.Get<LedgeTuning>().deckOut);
            }
        }

        // ---------------- queries ----------------

        /// <summary>The ledge a collider belongs to, or null.</summary>
        public Ledge LedgeOf(Collider2D collider)
        {
            foreach (var l in _ledges) if (l.Collider == collider) return l;
            return null;
        }

        /// <summary>The highest ledge at or under a point, or null where that is the road's floor.</summary>
        public Ledge LedgeUnder(Vector2 point, float over = 0f)
        {
            Ledge best = null;
            foreach (var l in _ledges)
                if (l.Under(point.x, over) && point.y >= l.Top - Slack && (best == null || l.Top > best.Top)) best = l;
            return best;
        }

        /// <summary>The height of the floor under a point: a ledge's top, or 0.</summary>
        public float FloorUnder(Vector2 point) => LedgeUnder(point)?.Top ?? 0f;

        /// <summary>The ledges of an encounter's arena, in the order of the road's data.</summary>
        public IEnumerable<Ledge> LedgesOf(int encounter)
        {
            foreach (var l in _ledges) if (l.Encounter == encounter) yield return l;
        }

        /// <summary>The climbs of an encounter's arena.</summary>
        public IEnumerable<Climb> ClimbsOf(int encounter)
        {
            foreach (var c in _climbs) if (c.Encounter == encounter) yield return c;
        }

        /// <summary>The nearest climb to <paramref name="x"/> that leads up to <paramref name="ledge"/> from the height <paramref name="from"/>, or null.</summary>
        public Climb ClimbTo(Ledge ledge, float x, float from = 0f)
        {
            Climb best = null;
            foreach (var c in _climbs)
                if (c.Onto == ledge && c.Foot <= from + Fighter.TakesHoldAbove && (best == null || Mathf.Abs(c.X - x) < Mathf.Abs(best.X - x))) best = c;
            return best;
        }

        /// <summary>The climb that feet at <paramref name="feet"/> can take hold of: within <paramref name="reach"/> sideways, and between its foot and its top.</summary>
        public Climb ClimbAt(Vector2 feet, float reach)
        {
            Climb best = null;
            foreach (var c in _climbs)
            {
                if (Mathf.Abs(c.X - feet.x) > reach || feet.y < c.Foot - Fighter.TakesHoldAbove || feet.y > c.Top - Fighter.LeavesTopBelow || c.Onto.Out) continue;
                if (best == null || Mathf.Abs(c.X - feet.x) < Mathf.Abs(best.X - feet.x)) best = c;
            }
            return best;
        }
    }
}
