namespace Kage.Rules
{
    // The twelve climbing arenas of Act III's roads (SAN-356, ADR-0018), no two alike, in the order Kage comes to them. Every position here is counted from the arena's
    // left end, 0 to 1500 px, and heights from the road's floor; the gate is at 1500. What holds for each of them (Tools/kage_roads.py):
    //  - to every ledge there is a way from the floor: a jump of 215 px at most (a second jump reaches 230), a leap to the next one, or a climb;
    //  - nothing stands closer than 100 px to the gate, and no ledge is higher than 530 px, where the camera has to go far back;
    //  - bombs and dragon's heads to throw in every one of them, and in all but the first a dragon's head that stands there and breathes by turns (docs/things-to-throw.md). None breathes over the gate, or on
    //    the whole of a floor: there is a ledge over each stream, or a way round its end;
    //  - Halberdiers get ledges up to 383 px (his hook), a Hall Breaker up to 480 (his chop), the Mute Twins ways without a climb.
    static partial class ActThreeStages
    {
        // Road 1. The first of all: a low ledge with a bomb, one chain and a crate, all before the fight begins, and then a run of open floor for the Mirror Guard. No fire of the arena's own yet.
        static RoadArena TollYard(double left) => Arena(left, 3,
            new[] { Ledge("low", "plank", 130, 480, 185), Ledge("perch", "hanging", 570, 960, 400) },
            new[] { Climb(680, "perch") }, None,
            Thing("crate", 80), Thing("bomb", 330, "low"), Thing("bomb|flamer", 890, "perch", 15));

        // Road 2. Two flights of stone and over them a perch with a chain: the Eaves Stalker's seat.
        static RoadArena BarbicanSteps(double left) => Arena(left, 3,
            new[] { Ledge("first", "stone", 200, 540, 170), Ledge("second", "stone", 470, 850, 335), Ledge("perch", "hanging", 950, 1370, 520) },
            new[] { Climb(1160, "perch") }, new[] { Spout(1370, -1, every: 7) },
            Thing("crate|bomb", 270, "first"), Thing("flamer", 760, "second", 15), Thing("bomb", 900));

        // Road 3. One long gallery with a gap in it, at the height the Halberdier hooks up to from the aisle below.
        static RoadArena RecordShelves(double left) => Arena(left, 3,
            new[] { Ledge("west", "scaffold", 170, 690, 300), Ledge("east", "scaffold", 790, 1330, 300) },
            new[] { Climb(215, "west", look: "studs"), Climb(1290, "east") }, new[] { Spout(960, 1, every: 6.5) },
            Thing("flamer", 600, "west", 15), Thing("bomb", 740), Thing("bomb|crate", 1100, "east"));

        // Road 4. Two long pipes one over the other: three levels, and the Lamp Caster's fire lies on one at a time.
        static RoadArena ConduitPipes(double left) => Arena(left, 3,
            new[] { Ledge("lower", "stone", 230, 1040, 190), Ledge("upper", "hanging", 560, 1380, 375) },
            new[] { Climb(1310, "upper") }, new[] { Spout(600, 1, "upper", every: 7) },
            Thing("bomb", 330, "lower", 15), Thing("bomb", 1120, "upper", 15), Thing("flamer", 1180));

        // Road 5. A tower on either side with bombs on it, a cradle hung between them, and the drop in the middle.
        static RoadArena PumpTowers(double left) => Arena(left, 4,
            new[] { Ledge("west", "scaffold", 130, 450, 255), Ledge("cradle", "hanging", 545, 955, 430), Ledge("east", "scaffold", 1050, 1370, 255) },
            new[] { Climb(410, "west", look: "studs"), Climb(1090, "east") }, new[] { Spout(560, 1, every: 8) },
            Thing("bomb", 240, "west"), Thing("bomb", 1260, "east"), Thing("crate", 980), Thing("flamer", 680, "cradle", 15));

        // Road 5, its end. A high walk with a chain at each end and bombs to drop from it, and one pipe to stand on in the sump below.
        static RoadArena Sump(double left) => Arena(left, 4,
            new[] { Ledge("pipe", "stone", 590, 910, 190), Ledge("walk", "plank", 330, 1170, 380) },
            new[] { Climb(290, "walk"), Climb(1210, "walk") }, new[] { Spout(120, 1, every: 8) },
            Thing("bomb", 500, "walk"), Thing("bomb", 1000, "walk"), Thing("flamer", 750, "pipe"), Thing("crate", 1330));

        // Road 6. The bell's frame: three beams, each shorter than the one below, for a Dancer to go up and down.
        static RoadArena BellFrame(double left) => Arena(left, 3,
            new[] { Ledge("sill", "scaffold", 350, 1150, 175), Ledge("beam", "plank", 500, 1000, 345), Ledge("crown", "plank", 640, 870, 515) },
            new[] { Climb(1050, "beam") }, new[] { Spout(1385, -1, every: 7) },
            Thing("bomb", 180), Thing("crate|bomb", 420, "sill"), Thing("flamer", 750, "crown", 18));

        // Road 6, its end. Three landings round the bell's shaft, the highest in the middle, with a chain that hangs from it over the lowest.
        static RoadArena BellLoft(double left) => Arena(left, 3,
            new[] { Ledge("west", "plank", 120, 520, 200), Ledge("loft", "hanging", 450, 870, 480), Ledge("east", "stone", 920, 1390, 330) },
            new[] { Climb(490, "loft", 200), Climb(1340, "east", look: "studs") }, new[] { Spout(560, 1, every: 7) },
            Thing("bomb", 200, "west"), Thing("flamer", 700, "loft", 18), Thing("bomb|crate", 1060));

        // Road 7. Bunks: two low ones and a long one across them, all of plank, for the Hall Breaker to strike out.
        static RoadArena Bunks(double left) => Arena(left, 3,
            new[] { Ledge("west", "plank", 160, 500, 185), Ledge("east", "plank", 990, 1340, 185), Ledge("top", "plank", 420, 1070, 365) },
            new[] { Climb(745, "top") }, new[] { Spout(900, -1, every: 7.5) },
            Thing("crate", 250, "west"), Thing("bomb", 1240, "east"), Thing("bomb|flamer", 600, "top", 15));

        // Road 7, the second. A row of three planks with gaps to leap, so that one is left when one is out, and a small loft over the middle.
        static RoadArena WeaponRacks(double left) => Arena(left, 4,
            new[] { Ledge("a", "plank", 150, 480, 195), Ledge("b", "plank", 590, 910, 195), Ledge("c", "plank", 1020, 1350, 195), Ledge("loft", "hanging", 590, 910, 375) },
            new[] { Climb(950, "loft") }, new[] { Spout(1385, -1, every: 7.5) },
            Thing("bomb|crate", 230, "a"), Thing("bomb", 535), Thing("bomb", 1260, "c", 15), Thing("flamer", 750, "loft", 15));

        // Road 8. Two high landings that face each other over a low one: up on either side by climbing, or from the middle by a leap, as the Twins do.
        static RoadArena TwoLandings(double left) => Arena(left, 3,
            new[] { Ledge("west", "stone", 130, 440, 380), Ledge("middle", "stone", 500, 1000, 190), Ledge("east", "stone", 1060, 1380, 380) },
            new[] { Climb(170, "west", look: "studs"), Climb(1100, "east") }, new[] { Spout(95, 1, every: 9, first: 4), Spout(1390, -1, every: 9, first: 8.5) },
            Thing("bomb", 300, "west"), Thing("bomb|crate", 600, "middle"), Thing("flamer", 1250, "east", 15));

        // Road 8, its end. The stair that folds back on itself, a doorway over its foot, and every kind of thing.
        static RoadArena FoldingStair(double left) => Arena(left, 4,
            new[]
            {
                Ledge("first", "stone", 900, 1390, 175), Ledge("second", "stone", 430, 970, 330), Ledge("third", "hanging", 870, 1330, 470), Ledge("door", "plank", 130, 370, 470),
            },
            new[] { Climb(330, "door"), Climb(475, "second", look: "studs") }, new[] { Spout(850, -1, every: 7) },
            Thing("crate|bomb", 1150, "first"), Thing("bomb", 620, "second"), Thing("flamer", 1200, "third", 15), Thing("bomb", 220, "door", 18));

        // ---------------- one of each, counted from the arena's left end ----------------

        static RoadLedge Ledge(string id, string look, double from, double to, double top) => new RoadLedge { Id = id, Look = look, From = from, To = to, Top = top };

        static RoadClimb Climb(double x, string onto, double foot = 0, string look = "chain") => new RoadClimb { X = x, Onto = onto, Foot = foot, Look = look };

        static RoadThing Thing(string kind, double x, string on = null, double again = 12) => new RoadThing { Kind = kind, X = x, On = on, Again = again };

        /// <summary>A dragon's head on the floor, or on a ledge: its stream is 390 px long.</summary>
        static RoadSpout Spout(double x, int way, string on = null, double every = 7, double first = 5) => new RoadSpout { X = x, Way = way, On = on, Every = every, First = first };
        static readonly RoadSpout[] None = new RoadSpout[0];

        static RoadArena Arena(double left, int most, RoadLedge[] ledges, RoadClimb[] climbs, RoadSpout[] spouts, params RoadThing[] things)
        {
            foreach (var l in ledges) (l.From, l.To) = (l.From + left, l.To + left);
            foreach (var c in climbs) c.X += left;
            foreach (var t in things) t.X += left;
            foreach (var s in spouts) s.X += left;
            return new RoadArena { Ledges = ledges, Climbs = climbs, Things = things, Spouts = spouts, MostThings = most };
        }
    }
}
