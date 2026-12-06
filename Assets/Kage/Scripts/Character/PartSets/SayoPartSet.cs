using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Sayo, the Quiet Hand, has a high cheekbone and narrow chin beneath a swept silver forelock.
    /// Her bound silver hair and forked scarf trail behind a short indigo riding jacket.
    /// </summary>
    public sealed class SayoPartSet : IPartSet
    {
        public string Id => Sayo.Id;

        public RigDef Build(CharacterDef c)
        {
            var indigo = Paint("0B0B17", "1A192E", "3C375A");
            var wine = Paint("21050D", "3B0B18", "7E1E3C");
            var silver = Paint("596078", "B6C0D5", "EFF3EF");
            var obsidian = Paint("07060C", "14101C", "2D2234");
            var gold = Paint("6F4C3E", "D4A188", "F4D3BE");
            var crimson = SayoPalette.Mist;
            var hot = SayoPalette.Hot;

            var a = new SubBossDrawing("SAYO", 0.82f, SayoPalette.Rim, crimson, indigo, obsidian);
            a.FlowingFigure();

            // Two short overlapping riding panels expose the legs below the fitted jacket.
            a.Drape("OperativeBackCoat", B.Chest, Slot.Pelvis - 1, 913, 250, SoftPresets.Cape,
                Path(883, 235).QuadTo(931, 215, 945, 268).QuadTo(925, 369, 946, 410)
                    .QuadTo(970, 462, 1014, 487).QuadTo(970, 494, 931, 466)
                    .LineTo(947, 501).QuadTo(890, 478, 879, 417).QuadTo(864, 332, 883, 235).Bind(), indigo,
                Mark(wine.mid, Path(915, 392).QuadTo(937, 448, 992, 481).QuadTo(944, 468, 922, 438).Bind()),
                Stroke(gold.mid, 3, 928, 358, 932, 432, 987, 473));

            // A long fork of silk streams horizontally from the fitted shoulder harness.
            a.Drape("MemoryRibbon", B.Neck, 0, 887, 224, SoftPresets.Strip,
                Path(873, 215).CubicTo(936, 175, 995, 226, 1032, 188).QuadTo(1064, 153, 1100, 158)
                    .QuadTo(1066, 173, 1051, 205).QuadTo(1031, 244, 989, 243)
                    .QuadTo(1026, 251, 1056, 231).QuadTo(1031, 271, 979, 259)
                    .CubicTo(937, 244, 910, 220, 879, 238).Bind(), wine,
                Mark(indigo.lit, Path(888, 216).QuadTo(929, 190, 978, 214).QuadTo(1000, 220, 1018, 214)
                    .QuadTo(996, 239, 956, 222).QuadTo(922, 207, 888, 221).Bind()),
                Stroke(gold.lit, 3, 922, 217, 975, 246, 1007, 240));
            a.Drape("SplitCoatFront", B.Hips, Slot.FrontPlates, 865, 412, SoftPresets.Tails,
                Path(817, 397).QuadTo(864, 415, 916, 390).QuadTo(918, 426, 936, 453)
                    .QuadTo(907, 458, 881, 432).CubicTo(873, 477, 824, 519, 798, 536)
                    .QuadTo(819, 472, 812, 427).Bind(), indigo,
                Mark(indigo.lit, Path(820, 416).QuadTo(844, 427, 867, 413)
                    .QuadTo(847, 452, 812, 501).QuadTo(829, 447, 820, 416).Bind()),
                Stroke(gold.lit, 3, 803, 524, 840, 478, 874, 423));

            // A swept silver shoulder and corded, indigo riding jacket frame her sword arm.
            a.Piece("TaperedSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(880, 245).QuadTo(900, 221, 936, 232).QuadTo(951, 242, 954, 265)
                    .CubicTo(948, 283, 959, 322, 935, 339)
                    .QuadTo(901, 332, 889, 299).QuadTo(878, 270, 880, 245).Bind(), indigo,
                Mark(Ink("A7A6BC"), Path(884, 247).QuadTo(903, 229, 933, 235)
                    .LineTo(949, 262).QuadTo(924, 249, 890, 273).Bind()),
                Mark(indigo.shade, Path(889, 258).QuadTo(911, 238, 937, 245)
                    .QuadTo(911, 245, 892, 264).Bind()),
                Stroke(gold.mid, 3, 896, 286, 918, 267, 942, 267),
                Stroke(crimson, 3, 908, 318, 922, 306, 940, 301));
            a.Piece("RidingSpat", B.LegNL, Slot.NearLeg + 2,
                Path(811, 669).QuadTo(830, 651, 855, 668).QuadTo(848, 709, 850, 752)
                    .LineTo(824, 765).QuadTo(825, 714, 811, 669).Bind(), indigo,
                Mark(Ink("AAA7BC"), Path(816, 670).QuadTo(834, 662, 847, 670)
                    .LineTo(838, 701).QuadTo(831, 686, 819, 685).Bind()),
                Stroke(gold.mid, 3, 840, 698, 834, 727, 835, 752));

            // A concave bridge and short upturned nose give way to a single tapered jaw.
            a.ShadowFace("Face", Slot.Head,
                Path(803, 145).CubicTo(826, 122, 866, 129, 875, 154)
                    .CubicTo(884, 186, 854, 206, 823, 225).QuadTo(809, 235, 807, 224)
                    .QuadTo(807, 218, 804, 216).QuadTo(798, 213, 805, 208)
                    .QuadTo(809, 204, 803, 205).QuadTo(797, 206, 799, 199)
                    .QuadTo(786, 199, 786, 188).CubicTo(796, 191, 805, 178, 800, 170)
                    .QuadTo(794, 160, 803, 145).Bind(),
                Path(814, 199).QuadTo(832, 181, 854, 174).QuadTo(842, 189, 823, 196)
                    .QuadTo(818, 199, 814, 199).Bind(),
                Path(809, 218).QuadTo(822, 217, 835, 206).QuadTo(825, 219, 810, 222).Bind());
            a.WhiteEyes(Path(801, 178).CubicTo(804, 169, 816, 166, 829, 165)
                .QuadTo(816, 179, 806, 180).QuadTo(802, 180, 801, 178).Bind());

            // A silver forelock and high, bound fall give the operative a swept-back silhouette.
            a.Piece("SilverForelock", B.Head, Slot.HeadTop,
                Path(785, 159).CubicTo(792, 117, 836, 91, 873, 109)
                    .QuadTo(900, 120, 905, 143).CubicTo(898, 165, 885, 183, 866, 192)
                    .QuadTo(879, 162, 866, 149).CubicTo(847, 137, 832, 143, 813, 153)
                    .QuadTo(796, 162, 785, 164).QuadTo(784, 163, 785, 159).Bind(), silver,
                Mark(silver.shade, Path(793, 150).QuadTo(825, 106, 871, 119)
                    .QuadTo(836, 120, 810, 144).QuadTo(801, 151, 793, 153).Bind()),
                Mark(indigo.mid, Path(851, 135).QuadTo(873, 118, 891, 134)
                    .QuadTo(880, 133, 875, 144).QuadTo(866, 134, 851, 137).Bind()));
            a.Drape("BoundFall", B.Head, Slot.Head - 1, 893, 133, SoftPresets.Strip,
                Path(882, 131).CubicTo(911, 60, 964, 93, 986, 132)
                    .QuadTo(1016, 174, 1049, 159).QuadTo(1017, 194, 978, 163)
                    .LineTo(996, 187).QuadTo(952, 175, 932, 142)
                    .QuadTo(914, 120, 899, 151).Bind(), silver,
                Mark(silver.shade, Path(900, 120).QuadTo(938, 86, 968, 137)
                    .QuadTo(944, 112, 921, 117).LineTo(900, 137).Bind()));
            a.PieceSub("HairClasp", B.Head, Slot.HeadTop, 1,
                V(882, 120, 897, 110, 912, 139, 897, 151), obsidian,
                Stroke(gold.lit, 4, 889, 117, 894, 132, 905, 144));

            // Fitted dark-indigo & wine operative coat with rose-gold spider-lily lapel trim
            a.Piece("OperativeCoat", B.Chest, Slot.Torso,
                Path(831, 223).QuadTo(870, 204, 914, 233).QuadTo(932, 254, 927, 288)
                    .QuadTo(904, 350, 917, 410).QuadTo(864, 434, 814, 408)
                    .QuadTo(829, 364, 807, 304).QuadTo(802, 252, 831, 223).Bind(), indigo,
                Mark(wine.mid, Path(840, 224).QuadTo(855, 258, 884, 274).QuadTo(852, 326, 824, 398)
                    .LineTo(815, 378).QuadTo(842, 312, 864, 278).QuadTo(834, 254, 828, 236).Bind()),
                Stroke(gold.lit, 3.2f, 894, 230, 882, 280, 834, 384),
                Stroke(crimson, 2.2f, 884, 238, 872, 282, 828, 378),
                Mark(obsidian.shade, Path(910, 274).QuadTo(880, 326, 896, 386).QuadTo(864, 346, 874, 312).Bind()));

            a.GlowMulti("ChestSakuraGlow", B.Chest, Slot.Torso, 2.3f, 2, PartRole.Trim,
                Mark(crimson, Oval(862, 282, 4.5f, 4.5f)),
                Mark(hot, Oval(862, 282, 1.8f, 1.8f)));

            // High dramatic wine-lacquer collar with rose-gold piping
            a.Piece("WrappedCollar", B.Chest, Slot.Torso + 1,
                Curve(826, 212, 854, 218, 894, 205, 906, 234, 882, 258, 838, 246), wine,
                Stroke(gold.lit, 3f, 834, 228, 860, 244, 896, 222));

            // Lacquered obsidian-wine scabbard with rose-gold fittings
            a.Piece("QuietSaya", B.Hips, Slot.Pelvis + 1,
                Curve(822, 388, 840, 386, 962, 484, 959, 495, 942, 490, 820, 405), obsidian,
                Stroke(wine.lit, 3f, 834, 398, 896, 444, 948, 484),
                Stroke(gold.lit, 4f, 828, 391, 836, 398, 840, 403),
                Stroke(gold.mid, 3.5f, 946, 480, 954, 486, 959, 490));

            // Wine-lacquer obi bound in rose-gold and glowing crimson knot
            a.Piece("Obi", B.Hips, Slot.Belt,
                Curve(818, 385, 865, 399, 918, 384, 922, 407, 875, 426, 818, 413), wine,
                Stroke(gold.lit, 3.5f, 823, 404, 865, 419, 916, 397),
                Stroke(crimson, 2.5f, 824, 395, 866, 408, 914, 390));

            a.Glow("ObiSealGlow", B.Hips, Slot.Belt, crimson, Oval(866, 408, 4.5f, 5.5f), intensity: 2.2f, sub: 2);

            return a.rig;
        }
    }
}
