using static Kage.Rules.RoadLayout;

namespace Kage.Rules
{
    // Heights in pixels. Even the upper landings are within hook reach. Every route also works without a chain.
    static partial class ActFourStages
    {
        static RoadArena Scar(double left) => Arena(left, 3,
            new[] { Ledge("shard", "stone", 180, 605, 170), Ledge("rim", "hanging", 675, 1250, 365) },
            new[] { Climb(1180, "rim") }, new[] { Spout(1360, -1) },
            Thing("bomb", 300, "shard"), Thing("flamer", 860, "rim", 15), Thing("crate", 650));

        static RoadArena Ring(double left) => Arena(left, 3,
            new[] { Ledge("lip", "stone", 130, 670, 185), Ledge("arch", "hanging", 345, 865, 355), Ledge("end", "stone", 960, 1350, 355) },
            new[] { Climb(1270, "end", look: "studs") }, new[] { Spout(440, 1, every: 8) },
            Thing("bomb", 240, "lip"), Thing("bomb|crate", 700, "arch"), Thing("flamer", 1110, "end", 16));

        static RoadArena Seam(double left) => Arena(left, 3,
            new[] { Ledge("west", "plank", 170, 630, 350), Ledge("east", "scaffold", 650, 1290, 185) },
            new[] { Climb(235, "west") }, new[] { Spout(110, 1, every: 8) },
            Thing("flamer", 510, "west", 16), Thing("bomb", 1020, "east"), Thing("bomb|crate", 620));

        static RoadArena SplitVault(double left) => Arena(left, 4,
            new[] { Ledge("shelf", "stone", 175, 535, 170), Ledge("span", "hanging", 470, 975, 355), Ledge("foot", "stone", 790, 1370, 170) },
            new[] { Climb(710, "span") }, new[] { Spout(1310, -1, "foot") },
            Thing("bomb", 310, "shelf"), Thing("crate", 570), Thing("bomb", 930, "foot"), Thing("flamer", 830, "span", 16));

        static RoadArena Teeth(double left) => Arena(left, 3,
            new[] { Ledge("fang", "stone", 210, 480, 190), Ledge("tooth", "plank", 595, 875, 365), Ledge("spur", "stone", 960, 1350, 200) },
            new[] { Climb(790, "tooth") }, new[] { Spout(1370, -1, every: 8) },
            Thing("bomb", 345, "fang"), Thing("flamer", 680, "tooth", 16), Thing("bomb|crate", 1240, "spur"));

        static RoadArena LastSpan(double left) => Arena(left, 4,
            new[] { Ledge("west", "plank", 130, 565, 365), Ledge("keel", "stone", 315, 1140, 180), Ledge("east", "plank", 735, 1390, 365) },
            new[] { Climb(195, "west"), Climb(1320, "east") }, new[] { Spout(565, 1, every: 8) },
            Thing("bomb", 415, "west"), Thing("flamer", 670, "keel", 16), Thing("bomb", 910, "east"), Thing("crate", 1230));
    }
}
