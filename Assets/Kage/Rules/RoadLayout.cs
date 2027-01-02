namespace Kage.Rules
{
    static partial class RoadLayout
    {
        internal static string[] W(params string[] foes) => foes;

        /// <summary>One fight of a road: its waves, and what it is fought on.</summary>
        internal sealed class Stand
        {
            public string[][] Waves;
            public System.Func<double, RoadArena> Arena = _ => new RoadArena();
            /// <summary>From the arena's left end to where the fight begins.</summary>
            public double Enter;
        }

        internal static Stand Flat(params string[][] waves) => new Stand { Waves = waves, Enter = 700 };

        /// <summary>In a climbing arena, made for its place on the road.</summary>
        internal static Stand In(System.Func<double, RoadArena> arena, params string[][] waves) => In(arena, 320, waves);

        internal static Stand In(System.Func<double, RoadArena> arena, double enter, params string[][] waves) => new Stand { Waves = waves, Arena = arena, Enter = enter };

        /// <summary>
        /// Lays the fights out along the road: each has the 1500 px that a gate shuts (<see cref="StretchData.ArenaWidth"/>), and <see cref="Breath"/> of empty road lies before it.
        /// </summary>
        internal static CampaignStage Layout(Location location, string id, string name, params Stand[] fights)
        {
            var encounters = new RoadEncounter[fights.Length];
            double left = Breath;
            for (int i = 0; i < fights.Length; i++, left += Wide + Breath)
                encounters[i] = new RoadEncounter { X = left + fights[i].Enter, Gate = left + Wide, Waves = fights[i].Waves, Arena = fights[i].Arena(left) };
            return new CampaignStage
            {
                Id = id, Kind = StageKind.Stretch, Name = name, Location = location, Enemy = fights[0].Waves[0][0],
                Road = new StageRoad { Length = left + 100, Start = 160, Encounters = encounters },
            };
        }

        const double Wide = 1500, Breath = 500;
    }
}
