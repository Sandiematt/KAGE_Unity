namespace Kage.Rules
{
    // The twelve climbing arenas of Act III's roads (SAN-356, ADR-0018), no two alike, in the order Kage comes to them. Every position here is counted from the arena's
    // left end, 0 to 1500 px, and heights from the road's floor; the gate is at 1500. What holds for each of them (Tools/kage_roads.py):
    //  - to every ledge there is a way from the floor: a jump of 215 px at most (a second jump reaches 230), a leap to the next one, or a climb;
    //  - nothing stands closer than 100 px to the gate, and no ledge is higher than 530 px, where the camera has to go far back;
    //  - Halberdiers get ledges up to 383 px (his hook), a Hall Breaker up to 480 (his chop), the Mute Twins ways without a climb.
    static partial class ActThreeStages
    {
        // Road 1. The first of all: a low ledge with a jar, one chain and a crate, all before the fight begins, and then a run of open floor for the Mirror Guard.
        static RoadArena TollYard(double left) => Arena(left, 3,
            new[] { Ledge("low", "plank", 130, 480, 185), Ledge("perch", "hanging", 570, 960, 400) },
            new[] { Climb(680, "perch") },
            Thing("crate", 80), Thing("jar", 330, "low"), Thing("jar", 890, "perch", 15));

        // Road 2. Two flights of stone and over them a perch with a chain: the Eaves Stalker's seat.
        static RoadArena BarbicanSteps(double left) => Arena(left, 3,
            new[] { Ledge("first", "stone", 200, 540, 170), Ledge("second", "stone", 470, 850, 335), Ledge("perch", "hanging", 950, 1370, 520) },
            new[] { Climb(1160, "perch") },
            Thing("crate", 270, "first"), Thing("crate|jar", 760, "second"), Thing("jar", 900));

        // Road 3. One long gallery with a gap in it, at the height the Halberdier hooks up to from the aisle below.
        static RoadArena RecordShelves(double left) => Arena(left, 3,
            new[] { Ledge("west", "scaffold", 170, 690, 300), Ledge("east", "scaffold", 790, 1330, 300) },
            new[] { Climb(215, "west", look: "studs"), Climb(1290, "east") },
            Thing("lantern", 600, "west", 15), Thing("crate", 740), Thing("jar|lantern", 1100, "east"));

        // Road 4. Two long pipes one over the other: three levels, and the Lamp Caster's fire lies on one at a time.
        static RoadArena ConduitPipes(double left) => Arena(left, 3,
            new[] { Ledge("lower", "stone", 230, 1040, 190), Ledge("upper", "hanging", 560, 1380, 375) },
            new[] { Climb(1310, "upper") },
            Thing("keg", 330, "lower", 15), Thing("lantern", 760, "upper", 15), Thing("jar", 1180));

        // Road 5. A tower on either side with kegs on it, a cradle hung between them, and the drop in the middle.
        static RoadArena PumpTowers(double left) => Arena(left, 4,
            new[] { Ledge("west", "scaffold", 130, 450, 255), Ledge("cradle", "hanging", 545, 955, 430), Ledge("east", "scaffold", 1050, 1370, 255) },
            new[] { Climb(410, "west", look: "studs"), Climb(1090, "east") },
            Thing("keg", 240, "west"), Thing("keg", 1260, "east"), Thing("crate", 750), Thing("jar|crate", 680, "cradle", 15));

        // Road 5, its end. A high walk with a chain at each end and kegs to drop from it, and one pipe to stand on in the sump below.
        static RoadArena Sump(double left) => Arena(left, 4,
            new[] { Ledge("pipe", "stone", 590, 910, 190), Ledge("walk", "plank", 330, 1170, 380) },
            new[] { Climb(290, "walk"), Climb(1210, "walk") },
            Thing("keg", 500, "walk"), Thing("keg", 1000, "walk"), Thing("jar", 750, "pipe"), Thing("crate", 1330));

        // Road 6. The bell's frame: three beams, each shorter than the one below, for a Dancer to go up and down.
        static RoadArena BellFrame(double left) => Arena(left, 3,
            new[] { Ledge("sill", "scaffold", 350, 1150, 175), Ledge("beam", "plank", 500, 1000, 345), Ledge("crown", "plank", 640, 870, 515) },
            new[] { Climb(1050, "beam") },
            Thing("crate", 180), Thing("jar", 420, "sill"), Thing("lantern", 750, "crown", 18));

        // Road 6, its end. Three landings round the bell's shaft, the highest in the middle, with a chain that hangs from it over the lowest.
        static RoadArena BellLoft(double left) => Arena(left, 3,
            new[] { Ledge("west", "plank", 120, 520, 200), Ledge("loft", "hanging", 450, 870, 480), Ledge("east", "stone", 920, 1390, 330) },
            new[] { Climb(490, "loft", 200), Climb(1340, "east", look: "studs") },
            Thing("jar", 200, "west"), Thing("lantern", 700, "loft", 18), Thing("crate", 1010));

        // Road 7. Bunks: two low ones and a long one across them, all of plank, for the Hall Breaker to strike out.
        static RoadArena Bunks(double left) => Arena(left, 3,
            new[] { Ledge("west", "plank", 160, 500, 185), Ledge("east", "plank", 990, 1340, 185), Ledge("top", "plank", 420, 1070, 365) },
            new[] { Climb(745, "top") },
            Thing("crate", 250, "west"), Thing("jar", 1240, "east"), Thing("crate", 600, "top", 15));

        // Road 7, the second. A row of three planks with gaps to leap, so that one is left when one is out, and a small loft over the middle.
        static RoadArena WeaponRacks(double left) => Arena(left, 4,
            new[] { Ledge("a", "plank", 150, 480, 195), Ledge("b", "plank", 590, 910, 195), Ledge("c", "plank", 1020, 1350, 195), Ledge("loft", "hanging", 590, 910, 375) },
            new[] { Climb(950, "loft") },
            Thing("jar|crate", 230, "a"), Thing("crate", 535), Thing("keg", 1260, "c", 15), Thing("lantern", 750, "loft", 15));

        // Road 8. Two high landings that face each other over a low one: up on either side by climbing, or from the middle by a leap, as the Twins do.
        static RoadArena TwoLandings(double left) => Arena(left, 3,
            new[] { Ledge("west", "stone", 130, 440, 380), Ledge("middle", "stone", 500, 1000, 190), Ledge("east", "stone", 1060, 1380, 380) },
            new[] { Climb(170, "west", look: "studs"), Climb(1100, "east") },
            Thing("jar", 300, "west"), Thing("crate", 600, "middle"), Thing("lantern", 1250, "east", 15));

        // Road 8, its end. The stair that folds back on itself, a doorway over its foot, and all four things.
        static RoadArena FoldingStair(double left) => Arena(left, 4,
            new[]
            {
                Ledge("first", "stone", 900, 1390, 175), Ledge("second", "stone", 430, 970, 330), Ledge("third", "hanging", 870, 1330, 470), Ledge("door", "plank", 130, 370, 470),
            },
            new[] { Climb(330, "door"), Climb(475, "second", look: "studs") },
            Thing("crate", 1150, "first"), Thing("jar", 620, "second"), Thing("lantern", 1200, "third", 15), Thing("keg", 220, "door", 18));

        // ---------------- one of each, counted from the arena's left end ----------------

        static RoadLedge Ledge(string id, string look, double from, double to, double top) => new RoadLedge { Id = id, Look = look, From = from, To = to, Top = top };

        static RoadClimb Climb(double x, string onto, double foot = 0, string look = "chain") => new RoadClimb { X = x, Onto = onto, Foot = foot, Look = look };

        static RoadThing Thing(string kind, double x, string on = null, double again = 12) => new RoadThing { Kind = kind, X = x, On = on, Again = again };

        static RoadArena Arena(double left, int most, RoadLedge[] ledges, RoadClimb[] climbs, params RoadThing[] things)
        {
            foreach (var l in ledges) (l.From, l.To) = (l.From + left, l.To + left);
            foreach (var c in climbs) c.X += left;
            foreach (var t in things) t.X += left;
            return new RoadArena { Ledges = ledges, Climbs = climbs, Things = things, MostThings = most };
        }
    }
}
