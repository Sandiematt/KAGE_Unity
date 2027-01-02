namespace Kage.Rules
{
    static partial class RoadLayout
    {
        // ---------------- one of each, counted from the arena's left end ----------------

        internal static RoadLedge Ledge(string id, string look, double from, double to, double top) => new RoadLedge { Id = id, Look = look, From = from, To = to, Top = top };

        internal static RoadClimb Climb(double x, string onto, double foot = 0, string look = "chain") => new RoadClimb { X = x, Onto = onto, Foot = foot, Look = look };

        internal static RoadThing Thing(string kind, double x, string on = null, double again = 12) => new RoadThing { Kind = kind, X = x, On = on, Again = again };

        /// <summary>A dragon's head on the floor, or on a ledge: its stream is 390 px long.</summary>
        internal static RoadSpout Spout(double x, int way, string on = null, double every = 7, double first = 5) => new RoadSpout { X = x, Way = way, On = on, Every = every, First = first };
        internal static readonly RoadSpout[] None = new RoadSpout[0];

        internal static RoadArena Arena(double left, int most, RoadLedge[] ledges, RoadClimb[] climbs, RoadSpout[] spouts, params RoadThing[] things)
        {
            foreach (var l in ledges) (l.From, l.To) = (l.From + left, l.To + left);
            foreach (var c in climbs) c.X += left;
            foreach (var t in things) t.X += left;
            foreach (var s in spouts) s.X += left;
            return new RoadArena { Ledges = ledges, Climbs = climbs, Things = things, Spouts = spouts, MostThings = most };
        }
    }
}
