using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Tsugumi, the Memory Courier, has an aquiline shadow profile beneath her vial-hung
    /// Hakobi-gasa. An ivory wing mantle folds over the dark travelling coat.
    /// </summary>
    public sealed class TsugumiPartSet : IPartSet
    {
        public string Id => Tsugumi.Id;

        public RigDef Build(CharacterDef c)
        {
            var obsidian = Paint("09060B", "18111A", "362534");
            var wine = Paint("21050D", "3B0B18", "7A1E3A");
            var bone = Paint("847370", "D9CBBF", "F2E8DF");
            var lacquer = Paint("080509", "140B12", "301926");
            var gold = Paint("6E4B3E", "C89578", "F0CEBA");
            var crimson = TsugumiPalette.Accent;
            var sakura = TsugumiPalette.Eye;
            var hot = TsugumiPalette.Hot;

            var a = new SubBossDrawing("TSUGUMI", 0.86f, TsugumiPalette.Rim, crimson, obsidian, lacquer);
            a.FlowingFigure();

            // Tattered obsidian funerary cloak lined in deep wine lacquer with rose-gold filigree trim
            a.Drape("CourierCoatBack", B.Chest, Slot.Pelvis - 1, 916, 246, SoftPresets.Cape,
                Path(882, 226).QuadTo(932, 214, 952, 274).CubicTo(956, 378, 976, 480, 1062, 578)
                    .CubicTo(1045, 602, 985, 604, 956, 573).QuadTo(947, 564, 939, 551)
                    .QuadTo(941, 583, 942, 598)
                    .CubicTo(862, 576, 882, 418, 868, 306).QuadTo(864, 258, 882, 226).Bind(), obsidian,
                Mark(wine.mid, Path(924, 344).CubicTo(934, 456, 970, 534, 1034, 576).QuadTo(976, 558, 932, 476).Bind()),
                Stroke(gold.mid, 3.5f, 934, 302, 936, 452, 1018, 566),
                Stroke(crimson, 2.5f, 942, 568, 984, 580, 1026, 574));

            // Secondary pale-bone burial shroud fluttering beneath the cloak
            a.DrapeSub("AshHaoriHem", B.Chest, Slot.Pelvis - 1, 1, 908, 267, SoftPresets.Cape,
                Path(886, 245).QuadTo(927, 235, 938, 282).CubicTo(952, 356, 938, 438, 984, 506)
                    .QuadTo(976, 538, 944, 534).QuadTo(927, 532, 908, 532)
                    .QuadTo(890, 488, 894, 426).QuadTo(908, 340, 886, 245).Bind(), wine,
                Mark(bone.mid, Path(916, 444).QuadTo(934, 488, 962, 510).QuadTo(930, 514, 910, 482).Bind()),
                Stroke(gold.lit, 3f, 924, 322, 914, 445, 960, 504));

            // Streaming wine-silk funerary sash with rose-gold brocade spine
            a.Drape("CourierSash", B.Chest, 0, 888, 234, SoftPresets.Strip,
                Path(874, 220).CubicTo(934, 198, 982, 254, 1036, 236).QuadTo(1088, 222, 1126, 192)
                    .QuadTo(1120, 218, 1100, 234)
                    .CubicTo(1084, 272, 1022, 290, 974, 266).QuadTo(922, 240, 882, 246).Bind(), wine,
                Stroke(gold.lit, 3f, 916, 226, 1004, 282, 1106, 218),
                Stroke(crimson, 2f, 924, 234, 1010, 274, 1094, 224));

            // Tattered split funerary apron in front
            a.Drape("CourierFrontHem", B.Hips, Slot.FrontPlates, 851, 409, SoftPresets.Tails,
                Path(814, 392).QuadTo(862, 412, 894, 398).QuadTo(884, 468, 892, 536)
                    .CubicTo(890, 568, 837, 602, 804, 610)
                    .QuadTo(834, 530, 812, 468).QuadTo(800, 426, 814, 392).Bind(), obsidian,
                Mark(wine.mid, Path(820, 466).QuadTo(844, 532, 818, 586).QuadTo(852, 554, 864, 528).Bind()),
                Stroke(gold.mid, 3.5f, 826, 424, 848, 486, 826, 566),
                Mark(crimson, Oval(846, 524, 4.5f, 5.5f)),
                Mark(gold.lit, Oval(846, 524, 2f, 2.5f)));

            // The folded crane wing makes a pale bell over the courier's travelling coat.
            a.Drape("CourierWing", B.Chest, Slot.BackPlates, 912, 240, SoftPresets.Cape,
                Path(866, 220).QuadTo(934, 198, 966, 263).CubicTo(988, 308, 1006, 354, 1056, 398)
                    .CubicTo(1046, 412, 1025, 418, 999, 414).QuadTo(976, 411, 956, 398)
                    .QuadTo(932, 411, 902, 380).QuadTo(872, 324, 866, 220).Bind(), bone,
                Mark(bone.shade, Path(908, 248).QuadTo(958, 286, 981, 356).QuadTo(952, 330, 944, 323)
                    .QuadTo(955, 363, 974, 396).QuadTo(925, 354, 908, 248).Bind()),
                Stroke(gold.mid, 4, 926, 240, 955, 304, 1018, 379),
                Stroke(lacquer.lit, 3, 948, 328, 962, 367, 992, 397));
            a.Piece("CourierSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(877, 245).QuadTo(922, 211, 950, 257).QuadTo(960, 295, 978, 330)
                    .CubicTo(965, 354, 927, 357, 903, 333).QuadTo(884, 315, 877, 287).QuadTo(873, 261, 877, 245).Bind(), bone,
                Mark(wine.mid, Path(881, 254).QuadTo(906, 228, 936, 249).LineTo(944, 274)
                    .QuadTo(916, 253, 882, 274).Bind()),
                Mark(gold.mid, Oval(901, 255, 8, 8)), Mark(lacquer.mid, Oval(901, 255, 4, 4)),
                Stroke(bone.shade, 4, 897, 278, 903, 305, 920, 327),
                Stroke(bone.shade, 4, 912, 276, 922, 307, 943, 326));

            a.rig.scarfBack = crimson;

            // A long convex bridge turns under into a small tip. The round socket sits
            // high above the hollow cheek, clear of the hat brim in the crouched stance.
            a.ShadowFace("Face", Slot.Head,
                Path(796, 149).CubicTo(822, 129, 868, 131, 880, 158)
                    .CubicTo(894, 190, 871, 213, 848, 223).QuadTo(822, 237, 808, 227)
                    .QuadTo(800, 221, 804, 215).QuadTo(794, 214, 797, 207)
                    .QuadTo(802, 200, 795, 199).CubicTo(785, 200, 779, 211, 769, 210)
                    .CubicTo(770, 196, 787, 185, 790, 173).QuadTo(787, 158, 796, 149).Bind(),
                Path(772, 206).QuadTo(781, 190, 796, 182).QuadTo(793, 194, 772, 206).Bind(),
                Path(817, 201).CubicTo(833, 196, 850, 180, 859, 172)
                    .QuadTo(850, 198, 817, 204).Bind());
            a.WhiteEyes(Oval(806, 176, 8.2f, 9.3f, 14));

            // Obsidian-and-wine funerary haori with pale bone burial collar and chest blossom seal
            a.Piece("AshHaori", B.Chest, Slot.Torso,
                Path(833, 219).QuadTo(887, 210, 922, 244).QuadTo(940, 270, 923, 312)
                    .QuadTo(909, 354, 923, 403).QuadTo(872, 425, 815, 398)
                    .QuadTo(831, 363, 808, 309).QuadTo(794, 258, 833, 219).Bind(), obsidian,
                Mark(wine.mid, Curve(834, 226, 872, 246, 862, 302, 836, 368, 818, 388, 816, 290)),
                Mark(bone.mid, Path(833, 222).QuadTo(852, 248, 862, 286).LineTo(852, 294).QuadTo(834, 256, 822, 234).Bind()),
                Stroke(gold.lit, 3.5f, 842, 224, 874, 258, 824, 392),
                Stroke(crimson, 2.5f, 848, 234, 868, 266, 834, 378),
                Mark(gold.mid, Oval(843, 304, 6.5f, 6.5f)),
                Mark(wine.shade, Oval(843, 304, 3.8f, 3.8f)));

            a.Glow("ChestBlossomGlow", B.Chest, Slot.Torso, crimson, Oval(843, 304, 3.2f, 3.2f), intensity: 2.3f, sub: 2);

            // Lacquered courier satchel strap + funerary reliquary dispatch case with glowing crimson seal
            a.Piece("SatchelStrap", B.Chest, Slot.TorsoTrim,
                Path(887, 222).LineTo(902, 228).QuadTo(880, 321, 834, 400)
                    .LineTo(821, 396).QuadTo(867, 312, 887, 222).Bind(), lacquer,
                Stroke(gold.mid, 2.5f, 894, 230, 873, 321, 830, 396));

            a.Piece("CourierSatchel", B.Hips, Slot.Belt,
                Path(824, 386).QuadTo(852, 390, 880, 414).LineTo(869, 464)
                    .QuadTo(836, 470, 804, 446).QuadTo(808, 412, 824, 386).Bind(), lacquer,
                Mark(wine.mid, Path(812, 414).QuadTo(840, 434, 875, 420).LineTo(869, 456).QuadTo(838, 462, 809, 442).Bind()),
                Stroke(gold.lit, 3.5f, 820, 405, 839, 432, 876, 420),
                Stroke(gold.mid, 2.5f, 808, 444, 836, 464, 868, 458));

            a.GlowMulti("SatchelSealGlow", B.Hips, Slot.Belt, 2.5f, 2, PartRole.Trim,
                Mark(crimson, Oval(845, 430, 5.5f, 6.5f)),
                Mark(hot, Oval(845, 430, 2.2f, 2.8f)));

            // Sleek dark funerary bob hair
            a.Piece("CourierBob", B.Head, Slot.HeadTop - 1,
                Path(824, 140).QuadTo(856, 124, 884, 152).QuadTo(906, 184, 892, 234)
                    .LineTo(878, 222).LineTo(872, 240).LineTo(854, 214).QuadTo(850, 172, 824, 156).Bind(), lacquer,
                Stroke(wine.lit, 3.5f, 858, 144, 896, 168, 882, 220));

            // Tattered wine-silk mourning veils draped from the back and front brim of the wide Hakobi-gasa
            a.DrapeSub("HatVeilBack", B.Head, Slot.HeadTop - 1, 1, 948, 158, SoftPresets.Strip,
                Path(916, 154).LineTo(978, 156).CubicTo(988, 204, 1006, 250, 1022, 298)
                    .CubicTo(1004, 310, 983, 296, 969, 279).QuadTo(961, 289, 944, 272).QuadTo(932, 214, 916, 154).Bind(), wine,
                Stroke(gold.mid, 2.5f, 974, 164, 988, 222, 1012, 286),
                Stroke(crimson, 2f, 932, 164, 948, 226, 964, 294));

            a.DrapeSub("HatVeilFront", B.Head, Slot.Face + 1, 0, 718, 154, SoftPresets.Strip,
                Path(700, 152).LineTo(738, 154).QuadTo(732, 200, 742, 244)
                    .QuadTo(727, 254, 714, 240).QuadTo(703, 231, 694, 246)
                    .QuadTo(698, 196, 700, 152).Bind(), wine,
                Stroke(gold.mid, 2f, 704, 158, 704, 198, 700, 236));

            // Widened, razor-sharp ritual black-lacquer Hakobi-gasa with spire crown and tarnished rose-gold ribs
            a.Piece("HakobiGasa", B.Head, Slot.HeadTop,
                Path(688, 152).QuadTo(774, 134, 834, 104).LineTo(847, 88).LineTo(860, 104)
                    .QuadTo(924, 136, 986, 153).QuadTo(994, 158, 982, 163)
                    .QuadTo(846, 148, 700, 162).QuadTo(686, 160, 688, 152).Bind(), lacquer,
                Mark(wine.mid, Path(704, 156).QuadTo(846, 144, 976, 157).QuadTo(846, 152, 704, 156).Bind()),
                Stroke(gold.lit, 3.5f, 696, 155, 844, 142, 980, 157),
                Stroke(gold.mid, 2.2f, 847, 94, 796, 134, 734, 150),
                Stroke(gold.mid, 2.2f, 847, 94, 826, 132, 792, 147),
                Stroke(gold.mid, 2.2f, 847, 94, 874, 132, 902, 148),
                Stroke(gold.mid, 2.2f, 847, 94, 912, 136, 956, 151),
                Mark(gold.lit, Oval(847, 96, 6f, 4f)));

            a.Glow("HatCrownGlow", B.Head, Slot.HeadTop, crimson,
                Band(3f, QuadXy(Frame.Ref, 830, 108, 847, 102, 864, 108)), intensity: 2.3f, sub: 2);

            var cord = Paint("543832", "B98A74", "F0CEBA");
            a.PieceSub("ChinCord", B.Head, Slot.Face + 1, 1,
                Band(2.5f, QuadXy(Frame.Ref, 866, 153, 866, 214, 828, 218)), cord);

            // Glowing sakura-crimson glass memory vials containing drifting soul-petals (sorted above hat veils)
            var glass = Paint("2A0817", "591431", "C65585");
            var vialPositions = new[] { 704f, 966f };
            for (int i = 0; i < vialPositions.Length; i++)
            {
                float x = vialPositions[i], y = 156f + i * 2f;
                a.PieceSub($"VialCord{i}", B.Head, Slot.Face + 2, 0,
                    Band(2.2f, QuadXy(Frame.Ref, x, y, x, y + 12f, x - 2f, y + 22f)), cord);
                a.PieceSub($"MemoryVial{i}", B.Head, Slot.Face + 2, 1,
                    Curve(x - 10f, y + 20f, x + 6f, y + 20f, x + 9f, y + 40f, x - 1f, y + 49f, x - 11f, y + 39f), glass,
                    Mark(gold.lit, Oval(x - 2f, y + 21f, 6.5f, 3f)),
                    Mark(gold.mid, Oval(x - 1f, y + 48f, 4.8f, 2.5f)),
                    Stroke(gold.mid, 1.8f, x - 9f, y + 30f, x - 1f, y + 33f, x + 7f, y + 30f));
                // HDR glowing crimson-sakura soul elixir + drifting soul-petal specks inside the glass vial
                a.GlowMulti($"MemoryVialGlow{i}", B.Head, Slot.Face + 2, 2.8f, 2, PartRole.Trim,
                    Mark(crimson.WithA(0.92f), Oval(x - 1f, y + 36f, 6.0f, 8.4f)),
                    Mark(sakura, Oval(x - 1f, y + 37f, 3.6f, 5.4f)),
                    Mark(hot, Oval(x - 2.6f, y + 32f, 1.5f, 2.4f, 25f)),
                    Mark(hot, Oval(x + 1.4f, y + 38f, 1.4f, 2.2f, -20f)));
            }

            return a.rig;
        }
    }
}
