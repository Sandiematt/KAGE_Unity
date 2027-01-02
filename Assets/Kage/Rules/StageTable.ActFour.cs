using static Kage.Rules.RoadLayout;

namespace Kage.Rules
{
    static partial class ActFourStages
    {
        const string Shade = "hollow_shade", Husk = "hollow_husk", Flicker = "hollow_flicker", Ward = "hollow_ward", Mimic = "hollow_mimic";
        const string Stalker = "hollow_stalker", Dancer = "hollow_dancer", Pike = "hollow_halberdier", Mute = "hollow_mute", Breaker = "hollow_breaker";

        public static readonly CampaignChapter HollowPoint = new CampaignChapter
        {
            Id = "act4", Name = "Act IV", Title = "Hollow Point", Place = "The road to the Witness", Diff = 4,
            Stages = new[]
            {
                Road("act4.stretch1", "The Fractured Threshold", 1010,
                    Flat(W(Shade, Shade), W(Husk, Shade), W(Shade, Shade, Shade)),
                    Flat(W(Husk, Shade), W(Shade, Husk, Shade)),
                    Flat(W(Husk, Husk, Shade), W(Shade, Shade, Husk), W(Shade, Husk, Shade, Husk))),
                Road("act4.stretch2", "The Thunder Scar", 1035,
                    Flat(W(Stalker), W(Flicker, Stalker), W(Ward, Flicker)),
                    Flat(W(Stalker, Ward), W(Flicker, Stalker, Flicker), W(Ward, Stalker, Ward)),
                    In(Scar, W(Flicker, Ward), W(Stalker, Ward, Flicker), W(Stalker, Flicker, Ward, Stalker))),
                Duel("act4.sub1", "hollow_raikon", "雷", 1065),

                Road("act4.stretch3", "The Shattered Courtyard", 1090,
                    Flat(W(Mimic, Shade), W(Shade, Ward), W(Mimic, Shade, Mimic)),
                    Flat(W(Ward, Mimic), W(Shade, Mimic, Shade), W(Ward, Shade, Ward)),
                    Flat(W(Mimic, Ward, Shade), W(Shade, Ward, Mimic), W(Ward, Mimic, Mimic, Shade))),
                Road("act4.stretch4", "The Ringed Abyss", 1115,
                    Flat(W(Dancer), W(Mimic, Dancer), W(Flicker, Mimic, Flicker)),
                    Flat(W(Flicker, Dancer), W(Mimic, Dancer, Mimic), W(Flicker, Mimic)),
                    In(Ring, W(Dancer, Flicker, Dancer), W(Mimic, Dancer, Flicker), W(Dancer, Flicker, Mimic, Dancer))),
                Duel("act4.sub2", "hollow_akari", "霧", 1145),

                Road("act4.stretch5", "The Fading Archive", 1170,
                    Flat(W(Pike), W(Pike, Ward)),
                    Flat(W(Husk, Pike), W(Ward, Pike, Ward), W(Husk, Ward, Husk)),
                    Flat(W(Pike, Husk, Pike), W(Ward, Husk, Pike)),
                    Flat(W(Pike, Ward, Pike), W(Husk, Pike, Husk), W(Ward, Pike, Husk, Pike))),
                Road("act4.stretch6", "The Silent Fracture", 1195,
                    Flat(W(Mute), W(Mute, Mute)),
                    In(Seam, W(Husk, Mimic), W(Mute, Mimic, Mute), W(Mimic, Husk, Mimic)),
                    Flat(W(Husk, Husk), W(Mute, Husk, Mute)),
                    In(SplitVault, W(Mimic, Husk), W(Mute, Mimic, Mute), W(Mute, Husk, Mimic, Mute))),
                Duel("act4.sub3", "hollow_takashi", "父", 1225),

                Road("act4.stretch7", "The Memory Vein", 1245,
                    Flat(W(Breaker), W(Shade, Breaker, Shade), W(Flicker, Shade, Husk)),
                    Flat(W(Breaker, Ward, Flicker), W(Mimic, Husk, Mimic)),
                    Flat(W(Shade, Ward, Shade), W(Breaker, Mimic, Husk)),
                    Flat(W(Flicker, Breaker, Flicker), W(Ward, Husk, Mimic), W(Breaker, Shade, Ward, Breaker))),
                // Ward, Husk, Flicker and Shade finish at the first gate. The final two gates bring the heavier sets in their place.
                Road("act4.stretch8", "Hollow Point Approach", 1265,
                    Flat(W(Ward, Flicker, Shade), W(Husk, Ward, Husk)),
                    In(Teeth, W(Stalker, Mimic), W(Mimic, Stalker, Mimic), W(Stalker, Mimic, Stalker)),
                    Flat(W(Pike, Breaker), W(Dancer, Pike, Mimic)),
                    In(LastSpan, W(Mute, Mute), W(Stalker, Breaker, Dancer), W(Mute, Pike, Breaker, Mute))),
                Duel("act4.boss", "corrupted_rem", "弟", 1300, StageKind.Boss),
            },
        };

        public static readonly CampaignChapter Witness = new CampaignChapter
        {
            Id = "witness", Name = "Act V", Title = "The Witness", Place = "Architect of Echoes",
            Stages = new[] { Duel("act5.witness", "witness", "鏡", 0, StageKind.Boss, true) },
        };

        static CampaignStage Road(string id, string name, int power, params Stand[] fights)
        {
            var stage = Layout(Location.HollowPoint, id, name, fights);
            stage.RecommendedPower = power;
            if (id == "act4.stretch8") stage.Road.SwapAfterGate = 1;
            return stage;
        }

        static CampaignStage Duel(string id, string enemy, string kanji, int power, string kind = StageKind.SubBoss, bool preview = false)
        {
            var foe = JsTables.Enemy(enemy);
            return new CampaignStage
            {
                Id = id, Kind = kind, Name = kind == StageKind.SubBoss ? foe.Name + ", " + foe.Title : foe.Name, Location = Location.HollowPoint, RecommendedPower = power,
                Enemy = enemy, Foe = foe.Name, FoeTitle = foe.Title, Kanji = kanji, ComingSoon = preview,
            };
        }
    }
}
