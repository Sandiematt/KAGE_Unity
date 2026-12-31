using System;

namespace Kage.Rules
{
    /// <summary>
    /// The place an encounter of a road is fought in, beyond its flat floor (SAN-315, ADR-0018): its ledges and its climbs. Empty by default, and a road
    /// whose encounters are all empty is as flat as it always was. Positions are JS pixels, x along the road and heights over its floor.
    /// </summary>
    public sealed class RoadArena
    {
        public RoadLedge[] Ledges = new RoadLedge[0];
        public RoadClimb[] Climbs = new RoadClimb[0];

        public bool Empty => Ledges.Length == 0 && Climbs.Length == 0;
    }

    /// <summary>A level to stand on: a fighter jumps up through it, stands on it, walks off its edge and drops through it.</summary>
    public sealed class RoadLedge
    {
        /// <summary>Its name on this road, which a climb is put on it by.</summary>
        public string Id;
        /// <summary>Its left and right end (px along the road).</summary>
        public double From, To;
        /// <summary>Its top, px over the road's floor. A jump reaches 135 px and one with a second jump 230, at their best.</summary>
        public double Top;
        /// <summary>The deck to draw: plank, stone, hanging or scaffold. All four let a fighter drop through.</summary>
        public string Look = "plank";
    }

    /// <summary>A marked place to climb (a chain, a ladder, a post): Up takes hold of it, and its top puts the climber on a ledge.</summary>
    public sealed class RoadClimb
    {
        /// <summary>Where it hangs (px along the road): under the ledge it leads to, or just off its end.</summary>
        public double X;
        /// <summary>Its lower end, px over the road's floor.</summary>
        public double Foot;
        /// <summary>The ledge at its top (<see cref="RoadLedge.Id"/>).</summary>
        public string Onto;
        /// <summary>What to climb: chain or studs.</summary>
        public string Look = "chain";
    }

    /// <summary>A <see cref="RoadLedge"/> in metres.</summary>
    public sealed class StretchLedge
    {
        public string Id;
        public double From, To, Top;
        public string Look = "plank";
    }

    /// <summary>A <see cref="RoadClimb"/> in metres, with the ledge at its top found.</summary>
    public sealed class StretchClimb
    {
        public double X, Foot;
        public StretchLedge Onto;
        public string Look;
    }

    /// <summary>A <see cref="RoadArena"/> in metres (<see cref="StretchEncounter.Arena"/>).</summary>
    public sealed class StretchArena
    {
        /// <summary>How far off the end of its ledge a climb may hang, in metres.</summary>
        public const double ClimbReach = 0.6;

        public StretchLedge[] Ledges = new StretchLedge[0];
        public StretchClimb[] Climbs = new StretchClimb[0];

        public bool Empty => Ledges.Length == 0 && Climbs.Length == 0;

        /// <summary>
        /// Reads an encounter's arena. A ledge shorter than a metre or without a height, a climb onto a ledge that isn't there and one that doesn't reach it are mistakes
        /// in the road's data, so they throw (<see cref="InvalidOperationException"/>).
        /// </summary>
        public static StretchArena From(RoadArena arena, string where)
        {
            var a = new StretchArena();
            if (arena == null || arena.Empty) return a;
            a.Ledges = new StretchLedge[arena.Ledges.Length];
            for (int i = 0; i < a.Ledges.Length; i++)
            {
                var l = arena.Ledges[i];
                if (l.To - l.From < 115 || l.Top <= 0) throw new InvalidOperationException($"{where}: ledge '{l.Id}' is shorter than a metre or has no height");
                a.Ledges[i] = new StretchLedge { Id = l.Id, Look = l.Look, From = JsUnits.PxToMetres(l.From), To = JsUnits.PxToMetres(l.To), Top = JsUnits.PxToMetres(l.Top) };
            }
            a.Climbs = new StretchClimb[arena.Climbs.Length];
            for (int i = 0; i < a.Climbs.Length; i++)
            {
                var c = arena.Climbs[i];
                var onto = c.Onto == null ? null : Array.Find(a.Ledges, l => l.Id == c.Onto);
                if (onto == null) throw new InvalidOperationException($"{where}: a climb leads to ledge '{c.Onto}', which is not there");
                double x = JsUnits.PxToMetres(c.X), foot = JsUnits.PxToMetres(c.Foot);
                if (foot >= onto.Top || x < onto.From - ClimbReach || x > onto.To + ClimbReach)
                    throw new InvalidOperationException($"{where}: the climb at {c.X} px does not reach ledge '{c.Onto}'");
                a.Climbs[i] = new StretchClimb { X = x, Foot = foot, Onto = onto, Look = c.Look };
            }
            return a;
        }
    }
}
