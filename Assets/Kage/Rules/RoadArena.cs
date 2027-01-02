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
        /// <summary>The places things to throw lie at and come to (SAN-339, docs/things-to-throw.md).</summary>
        public RoadThing[] Things = new RoadThing[0];
        /// <summary>No new thing comes while this many whole ones are in the arena.</summary>
        public int MostThings = 4;
        /// <summary>The spouts that stand in it and breathe fire by turns.</summary>
        public RoadSpout[] Spouts = new RoadSpout[0];

        /// <summary>Its floor is flat. There may be things on it all the same.</summary>
        public bool Empty => Ledges.Length == 0 && Climbs.Length == 0;
    }

    /// <summary>A place where a thing to pick up and throw lies, and where the next one comes some time after it has been taken.</summary>
    public sealed class RoadThing
    {
        public const string Crate = "crate", Lantern = "lantern", Jar = "jar", Keg = "keg";
        /// <summary>The iron ball with a clock in it: taken up or struck it ticks, and bursts. The dragon's head: thrown, it breathes fire from where it lands.</summary>
        public const string Bomb = "bomb", Flamer = "flamer";

        public static bool Known(string kind) => kind is Crate or Lantern or Jar or Keg or Bomb or Flamer;

        /// <summary>Where it is (px along the road).</summary>
        public double X;
        /// <summary>What lies there: crate, lantern, jar, keg, bomb or flamer, or several with a bar between them ("crate|jar"), and each time one of them is drawn.</summary>
        public string Kind = Crate;
        /// <summary>The ledge it lies on (<see cref="RoadLedge.Id"/>); null for the road's floor.</summary>
        public string On;
        /// <summary>Seconds from the taking of one to the coming of the next.</summary>
        public double Again = 12;
    }

    /// <summary>A bronze dragon's head that stands in an arena and breathes a stream of fire along its floor: it sputters first, then it burns, then it is quiet. It spares nobody.</summary>
    public sealed class RoadSpout
    {
        /// <summary>Where its mouth is (px along the road), and the way it breathes: 1 to the right, -1 to the left.</summary>
        public double X;
        public int Way = 1;
        /// <summary>The ledge it stands on; null for the road's floor.</summary>
        public string On;
        /// <summary>Seconds from one breath to the next, and when the first one comes.</summary>
        public double Every = 6, First = 4;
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

    /// <summary>A <see cref="RoadThing"/> in metres and frames.</summary>
    public sealed class StretchThing
    {
        public double X;
        public string[] Kinds;
        public StretchLedge On;
        public int Again;
    }

    /// <summary>A <see cref="RoadSpout"/> in metres and frames.</summary>
    public sealed class StretchSpout
    {
        public double X;
        public int Way, Every, First;
        public StretchLedge On;
    }

    /// <summary>A <see cref="RoadArena"/> in metres (<see cref="StretchEncounter.Arena"/>).</summary>
    public sealed class StretchArena
    {
        /// <summary>How far off the end of its ledge a climb may hang, in metres.</summary>
        public const double ClimbReach = 0.6;

        public StretchLedge[] Ledges = new StretchLedge[0];
        public StretchClimb[] Climbs = new StretchClimb[0];
        public StretchThing[] Things = new StretchThing[0];
        public StretchSpout[] Spouts = new StretchSpout[0];
        public int MostThings;

        public bool Empty => Ledges.Length == 0 && Climbs.Length == 0;

        /// <summary>
        /// Reads an encounter's arena. A ledge shorter than a metre or without a height, a climb onto a ledge that isn't there and one that doesn't reach it are mistakes
        /// in the road's data, so they throw (<see cref="InvalidOperationException"/>).
        /// </summary>
        public static StretchArena From(RoadArena arena, string where)
        {
            var a = new StretchArena();
            if (arena == null || (arena.Empty && arena.Things.Length == 0 && arena.Spouts.Length == 0)) return a;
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
            a.MostThings = arena.MostThings;
            a.Things = new StretchThing[arena.Things.Length];
            for (int i = 0; i < a.Things.Length; i++)
            {
                var t = arena.Things[i];
                var kinds = (t.Kind ?? "").Split('|');
                foreach (string kind in kinds)
                    if (!RoadThing.Known(kind)) throw new InvalidOperationException($"{where}: there is no thing '{kind}'");
                var on = t.On == null ? null : Array.Find(a.Ledges, l => l.Id == t.On);
                double x = JsUnits.PxToMetres(t.X);
                if (t.On != null && (on == null || x < on.From || x > on.To)) throw new InvalidOperationException($"{where}: the thing at {t.X} px does not lie on ledge '{t.On}'");
                a.Things[i] = new StretchThing { X = x, Kinds = kinds, On = on, Again = Math.Max(1, (int)Math.Round(t.Again * 60.0)) };
            }
            a.Spouts = new StretchSpout[arena.Spouts.Length];
            for (int i = 0; i < a.Spouts.Length; i++)
            {
                var s = arena.Spouts[i];
                var on = s.On == null ? null : Array.Find(a.Ledges, l => l.Id == s.On);
                double x = JsUnits.PxToMetres(s.X);
                if (s.On != null && (on == null || x < on.From || x > on.To)) throw new InvalidOperationException($"{where}: the spout at {s.X} px does not stand on ledge '{s.On}'");
                if (s.Way is not (1 or -1)) throw new InvalidOperationException($"{where}: the spout at {s.X} px breathes no way");
                a.Spouts[i] = new StretchSpout { X = x, Way = s.Way, On = on, Every = Math.Max(150, (int)Math.Round(s.Every * 60.0)), First = Math.Max(1, (int)Math.Round(s.First * 60.0)) };
            }
            return a;
        }
    }
}
