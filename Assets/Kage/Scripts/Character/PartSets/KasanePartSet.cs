using UnityEngine;
using static Kage.SubBossDrawing;
using static Kage.OpponentKit;

namespace Kage
{
    /// <summary>
    /// Kasane, the Ledger Warden: a dread-heavy dark-shrine executioner guarding Akari's final street.
    /// A heavy brow, blunt nose and broad underbite sit beneath the horned crest.
    /// Broad lacquered shoulder and skirt plates frame the warden's paper ledger stole.
    /// </summary>
    public sealed class KasanePartSet : IPartSet
    {
        public static readonly Color Accent = Ink("EC2A6F"), Eye = Ink("F57DB0"), InkCloth = Ink("0E0910");
        public static readonly Color Wine = Ink("3B0B18"), RoseGold = Ink("D4A188"), Hot = Ink("FFE3F0"), SealRed = Ink("B8123B");
        public string Id => Kasane.Id;

        public RigDef Build(CharacterDef c)
        {
            var obsidian = Paint("08050A", "17101B", "342336");
            var wine = Paint("21050D", "3B0B18", "7C1D3A");
            var iron = Paint("121018", "28222F", "5B5166");
            var agedIron = Paint("292331", "504553", "91848C");
            var bone = Paint("7F6E6A", "D6C6B9", "F2E6DA");
            var gold = Paint("6E4A3C", "CE9A7F", "F0CEBA");
            var hair = Paint("0A060B", "1B121D", "3D283D");

            var a = new SubBossDrawing("KASANE", 1.12f, Ink("F08AB0"), Accent, obsidian, iron);
            a.FlowingFigure();

            // Broad tattered obsidian-and-bone ceremonial mantle stamped with blood-red ledger seals
            a.Drape("WardenMantle", B.Chest, Slot.Pelvis - 1, 925, 243, SoftPresets.Cape,
                Path(864, 212).CubicTo(918, 192, 982, 226, 992, 290).QuadTo(982, 408, 1064, 540)
                    .CubicTo(1053, 575, 1011, 601, 982, 606)
                    .QuadTo(942, 580, 924, 520).CubicTo(908, 474, 916, 434, 896, 396)
                    .QuadTo(866, 314, 864, 212).Bind(), obsidian,
                Mark(wine.mid, Path(956, 318).QuadTo(966, 436, 1034, 536).QuadTo(996, 560, 962, 562)
                    .QuadTo(940, 478, 932, 418).Bind()),
                Mark(bone.mid, Path(904, 226).QuadTo(954, 232, 976, 286).QuadTo(964, 344, 948, 378)
                    .QuadTo(916, 356, 894, 304).Bind()),
                Stroke(gold.lit, 4.5f, 954, 256, 950, 392, 1024, 524),
                Mark(SealRed, Oval(944, 284, 8f, 9f)),
                Mark(SealRed, Oval(956, 326, 7f, 8f)),
                Stroke(obsidian.shade, 2.5f, 938, 282, 944, 286, 950, 282));

            // Hanging calligraphy paper talismans (ofuda) fluttering behind the waist
            a.Drape("OfudaBack", B.Hips, Slot.BackPlates, 934, 394, SoftPresets.Strip,
                Path(922, 392).LineTo(952, 386).QuadTo(976, 456, 1004, 520)
                    .LineTo(982, 528).LineTo(986, 546).LineTo(964, 530)
                    .QuadTo(942, 464, 922, 392).Bind(), bone,
                Stroke(obsidian.shade, 3.2f, 938, 408, 952, 452, 974, 496),
                Stroke(obsidian.shade, 2.6f, 932, 424, 946, 430, 956, 420),
                Mark(SealRed, Oval(972, 504, 6.5f, 7.5f)),
                Mark(Accent, Oval(972, 504, 3f, 3.5f)));

            // Overlapping sode lames flare out from a single massive shoulder cap.
            a.Piece("MantleShoulder", B.ArmNU, Slot.NearArm + 1,
                Path(867, 248).QuadTo(894, 202, 943, 207).QuadTo(973, 211, 991, 241)
                    .CubicTo(1011, 269, 1018, 291, 1018, 304).QuadTo(1014, 320, 993, 325)
                    .CubicTo(956, 340, 915, 339, 899, 323).QuadTo(878, 303, 867, 268)
                    .QuadTo(863, 256, 867, 248).Bind(), iron,
                Mark(bone.mid, Path(873, 247).QuadTo(900, 210, 941, 213).QuadTo(966, 218, 981, 242)
                    .QuadTo(931, 233, 884, 260).Bind()),
                Mark(wine.lit, Path(887, 272).QuadTo(935, 249, 993, 256).LineTo(1002, 263)
                    .QuadTo(937, 258, 890, 281).Bind()),
                Mark(wine.lit, Path(893, 292).QuadTo(949, 272, 1002, 280).LineTo(1008, 286)
                    .QuadTo(950, 282, 897, 300).Bind()),
                Stroke(gold.mid, 4, 904, 319, 946, 304, 1009, 308),
                Mark(gold.mid, V(913, 227, 929, 225, 932, 241, 916, 245)),
                Mark(SealRed, V(917, 230, 926, 229, 928, 239, 919, 241)));
            a.Piece("FarShoulder", B.ArmFU, Slot.FarArm + 1,
                Path(880, 228).QuadTo(823, 211, 793, 255).CubicTo(779, 271, 768, 298, 765, 317).QuadTo(763, 323, 768, 326)
                    .QuadTo(813, 332, 859, 310).QuadTo(884, 275, 880, 228).Bind(), iron,
                Mark(bone.shade, Path(870, 229).QuadTo(815, 226, 787, 267)
                    .QuadTo(828, 248, 868, 248).Bind()),
                Stroke(wine.lit, 5, 777, 299, 813, 278, 855, 278),
                Stroke(gold.mid, 3, 775, 318, 814, 301, 850, 299));

            // The brow projects over the nose. A heavy underbite carries the lower outline
            // forwards, then rolls under the chin and up to the ear in one broad curve.
            a.ShadowFace("Face", Slot.Head,
                Path(783, 146).CubicTo(810, 125, 864, 127, 884, 149)
                    .CubicTo(909, 181, 882, 218, 853, 231).CubicTo(832, 243, 805, 248, 786, 243)
                    .CubicTo(773, 240, 766, 227, 770, 218).QuadTo(773, 212, 783, 212)
                    .QuadTo(791, 211, 789, 207).QuadTo(784, 204, 783, 201)
                    .CubicTo(773, 203, 765, 200, 769, 192).QuadTo(773, 186, 781, 182)
                    .QuadTo(788, 176, 780, 174).CubicTo(767, 174, 772, 154, 783, 146).Bind(),
                Path(783, 166).QuadTo(811, 165, 840, 152).QuadTo(820, 168, 789, 172).Bind(),
                Path(773, 220).QuadTo(789, 216, 810, 214).QuadTo(797, 221, 775, 224).Bind(),
                Path(786, 236).CubicTo(817, 243, 852, 220, 871, 196)
                    .QuadTo(850, 233, 812, 239).QuadTo(797, 242, 786, 236).Bind());
            a.WhiteEyes(Path(782, 178).QuadTo(801, 178, 825, 167)
                .CubicTo(815, 180, 796, 188, 786, 185).QuadTo(782, 184, 782, 178).Bind());

            // Wild obsidian hair & tattered wine-obsidian shrine head ribbons
            a.Piece("TiedHair", B.Head, Slot.HeadTop - 1,
                Path(789, 153).QuadTo(798, 96, 858, 112).QuadTo(900, 110, 906, 158)
                    .LineTo(942, 148).QuadTo(936, 172, 916, 178).LineTo(954, 192)
                    .QuadTo(916, 212, 886, 180).QuadTo(866, 136, 824, 151).Bind(), hair,
                Stroke(wine.lit, 3.5f, 813, 134, 858, 110, 892, 150));

            a.DrapeSub("HeadTie", B.Head, Slot.HeadTop - 1, 1, 904, 154, SoftPresets.Strip,
                Path(896, 148).CubicTo(946, 142, 982, 176, 1028, 166).QuadTo(1020, 181, 996, 184).QuadTo(1010, 197, 1030, 196).CubicTo(984, 204, 944, 178, 894, 168).Bind(), wine,
                Stroke(gold.mid, 2.5f, 912, 156, 964, 176, 1012, 174));

            // Heavy riveted dark-shrine iron hachigane brow plate
            a.Piece("Hachigane", B.Head, Slot.HeadTop,
                Path(782, 152).QuadTo(838, 130, 902, 144).LineTo(906, 162)
                    .QuadTo(840, 150, 780, 168).Bind(), iron,
                Stroke(gold.lit, 3.5f, 786, 163, 838, 144, 898, 157),
                Stroke(wine.lit, 2.5f, 790, 154, 840, 137, 896, 149));

            // Curved obsidian-iron horns framing a rose-gold & HDR crimson blossom crest (maedate)
            a.PieceSub("IronHorns", B.Head, Slot.HeadTop + 1, 0,
                Path(798, 148).CubicTo(768, 134, 750, 100, 744, 68)
                    .QuadTo(768, 96, 794, 114).LineTo(816, 128)
                    .QuadTo(830, 100, 846, 70).QuadTo(850, 104, 836, 134)
                    .QuadTo(818, 146, 798, 148).Bind(), iron,
                Stroke(gold.lit, 3f, 752, 82, 774, 116, 804, 140),
                Stroke(gold.mid, 2.8f, 844, 80, 836, 110, 826, 136));

            a.PieceSub("BlossomCrest", B.Head, Slot.HeadTop + 1, 1,
                Path(812, 138).LineTo(796, 122).LineTo(806, 114).LineTo(800, 98).LineTo(816, 108)
                    .LineTo(824, 92).LineTo(830, 110).LineTo(842, 106).LineTo(834, 122)
                    .LineTo(838, 134).LineTo(824, 136).Bind(), gold,
                Mark(wine.mid, Oval(818, 120, 7f, 7f)));

            a.GlowMulti("CrestGlow", B.Head, Slot.HeadTop + 1, 2.8f, 2, PartRole.Trim,
                Mark(Accent, Oval(818, 120, 5.2f, 5.2f)),
                Mark(Hot, Oval(818, 120, 2.2f, 2.2f)));

            // Deep wine-lacquer & obsidian executioner haori
            a.Piece("LedgerHaori", B.Chest, Slot.Torso,
                Path(826, 224).QuadTo(870, 208, 930, 236).QuadTo(956, 278, 936, 354)
                    .QuadTo(940, 395, 952, 420).QuadTo(886, 442, 800, 418).QuadTo(830, 356, 798, 298)
                    .QuadTo(786, 256, 826, 224).Bind(), wine,
                Mark(obsidian.mid, Path(878, 222).QuadTo(928, 240, 944, 286).QuadTo(926, 354, 940, 414)
                    .QuadTo(892, 428, 868, 416).QuadTo(896, 344, 878, 222).Bind()),
                Stroke(gold.lit, 4f, 834, 232, 832, 290, 902, 400),
                Stroke(Accent, 3f, 818, 238, 850, 312, 890, 354));

            // Imposing obsidian-and-bone ceremonial mantle yoke with blood-red ledger seals & iron clasp
            a.Piece("MantleCollar", B.Chest, Slot.TorsoTrim,
                Path(834, 214).QuadTo(864, 238, 886, 214).QuadTo(942, 218, 972, 260)
                    .LineTo(948, 268).QuadTo(912, 264, 878, 292).QuadTo(834, 318, 782, 306)
                    .QuadTo(794, 250, 834, 214).Bind(), bone,
                Mark(obsidian.mid, Path(886, 220).QuadTo(936, 224, 962, 258).QuadTo(922, 256, 888, 278).Bind()),
                Stroke(gold.lit, 4.5f, 796, 292, 826, 258, 840, 224),
                Stroke(wine.mid, 4f, 788, 300, 832, 310, 874, 284),
                Mark(SealRed, Oval(822, 282, 7.5f, 8.5f)),
                Mark(iron.shade, Oval(870, 268, 11f, 10f)),
                Mark(gold.mid, Oval(870, 268, 7.5f, 7f)));

            // HDR glowing crimson ledger seals pulsing on his mantle yoke and clasp
            a.GlowMulti("MantleSealGlow", B.Chest, Slot.TorsoTrim, 2.5f, 2, PartRole.Trim,
                Mark(Accent, Oval(870, 268, 5.2f, 5.2f)),
                Mark(Hot, Oval(870, 268, 2.1f, 2.1f)),
                Mark(Accent.WithA(0.85f), Oval(822, 282, 4.2f, 5.2f)));

            // Broad lacquered armour skirts repeat the horizontal courses of the shoulder guard.
            a.Drape("CoatHem", B.Hips, Slot.FrontPlates, 881, 407, SoftPresets.Tails,
                Path(797, 395).QuadTo(861, 420, 940, 385).CubicTo(950, 450, 984, 506, 1012, 547)
                    .QuadTo(975, 577, 924, 575).QuadTo(887, 525, 874, 472)
                    .QuadTo(857, 537, 828, 585).QuadTo(782, 586, 754, 560)
                    .QuadTo(790, 478, 797, 395).Bind(), iron,
                Mark(wine.mid, Path(801, 419).QuadTo(834, 429, 861, 422).LineTo(851, 463)
                    .QuadTo(818, 466, 792, 455).Bind()),
                Mark(wine.mid, Path(890, 419).QuadTo(922, 416, 942, 404).LineTo(956, 449)
                    .QuadTo(930, 463, 905, 461).Bind()),
                Stroke(gold.mid, 5, 790, 471, 817, 482, 849, 477),
                Stroke(gold.mid, 5, 782, 503, 805, 516, 839, 510),
                Stroke(gold.mid, 5, 769, 540, 793, 554, 825, 551),
                Stroke(gold.mid, 5, 908, 475, 940, 475, 965, 461),
                Stroke(gold.mid, 5, 920, 509, 952, 509, 982, 492),
                Stroke(gold.mid, 5, 936, 548, 970, 543, 1000, 525));

            // Flowing bone-paper ceremonial ledger stole inscribed with sumi calligraphy & blood-red hanko seals
            a.Drape("LedgerStole", B.Chest, Slot.FrontPlates + 1, 835, 232, SoftPresets.Tails,
                Path(822, 220).QuadTo(844, 222, 858, 242).QuadTo(848, 322, 864, 396)
                    .CubicTo(884, 482, 856, 546, 804, 576).LineTo(796, 556).LineTo(786, 566)
                    .LineTo(790, 538).QuadTo(848, 482, 828, 390)
                    .QuadTo(810, 306, 822, 220).Bind(), bone,
                Stroke(gold.mid, 3f, 826, 240, 822, 320, 840, 388),
                Stroke(obsidian.shade, 3.5f, 836, 266, 842, 282, 834, 298),
                Stroke(obsidian.shade, 3.5f, 834, 312, 846, 326, 836, 344),
                Stroke(obsidian.shade, 3.2f, 842, 420, 848, 444, 834, 466),
                Stroke(obsidian.shade, 3.2f, 818, 500, 826, 514, 812, 526),
                Mark(SealRed, V(835, 358, 851, 358, 851, 378, 835, 378)),
                Mark(bone.mid, V(838, 361, 848, 361, 848, 375, 838, 375)),
                Stroke(Accent, 2.2f, 843, 361, 843, 368, 843, 375),
                Stroke(Accent, 2.0f, 839, 368, 843, 368, 847, 368),
                Mark(SealRed, V(805, 531, 819, 531, 819, 545, 805, 545)),
                Mark(Accent, V(808, 534, 816, 534, 816, 542, 808, 542)));

            a.Piece("WardenSuneate", B.LegNL, Slot.NearLeg + 2,
                Path(802, 670).QuadTo(826, 643, 855, 659).LineTo(866, 677)
                    .QuadTo(853, 712, 857, 753).LineTo(827, 767).LineTo(813, 749)
                    .QuadTo(817, 711, 802, 670).Bind(), agedIron,
                Mark(bone.mid, Path(806, 670).QuadTo(826, 651, 851, 662).LineTo(858, 676)
                    .QuadTo(832, 668, 815, 686).Bind()),
                Mark(iron.mid, V(822, 696, 837, 681, 832, 746, 824, 755)),
                Stroke(gold.mid, 4, 819, 702, 838, 693, 857, 695),
                Stroke(wine.lit, 5, 820, 730, 836, 721, 853, 723));

            // Secondary hanging calligraphy ofuda at the front waist
            a.DrapeSub("OfudaFront", B.Hips, Slot.FrontPlates + 1, 1, 898, 404, SoftPresets.Strip,
                Path(886, 402).LineTo(912, 396).QuadTo(920, 456, 932, 506)
                    .LineTo(912, 512).LineTo(902, 500).QuadTo(892, 452, 886, 402).Bind(), bone,
                Stroke(obsidian.shade, 2.8f, 898, 416, 904, 448, 912, 476),
                Mark(SealRed, Oval(914, 488, 5.5f, 6.5f)),
                Mark(Accent, Oval(914, 488, 2.5f, 3f)));

            // Heavy wine-and-obsidian shrine obi with tarnished rose-gold lacing and glowing crimson ledger buckle
            a.Piece("VioletObi", B.Hips, Slot.Belt,
                Curve(808, 386, 868, 400, 934, 380, 938, 407, 868, 428, 810, 414), wine,
                Stroke(gold.lit, 5f, 814, 402, 867, 417, 933, 392),
                Stroke(obsidian.shade, 3f, 814, 392, 868, 405, 932, 386),
                Mark(iron.shade, Oval(872, 408, 12f, 11f)));

            a.GlowMulti("ObiSealGlow", B.Hips, Slot.Belt, 2.4f, 2, PartRole.Trim,
                Mark(Accent, Oval(872, 408, 6.5f, 6.5f)),
                Mark(Hot, Oval(872, 408, 2.5f, 2.5f)));

            return a.rig;
        }
    }
}
