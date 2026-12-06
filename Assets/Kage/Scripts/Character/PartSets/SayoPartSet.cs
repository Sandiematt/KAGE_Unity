using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Sayo, the Quiet Hand: an unsettling dark-indigo and wine-lacquer Kasumi-ryu operative echo rebuilt from Akari's memory.
    /// Cracked/half-veiled pale porcelain shadow-mask with piercing HDR magenta eyes, razor-tapered split coat tails embroidered
    /// with spider-lily and sakura rose-gold trim, and an obsidian-wine scabbard for her glowing Quiet Kodachi.
    /// </summary>
    public sealed class SayoPartSet : IPartSet
    {
        public string Id => Sayo.Id;

        public RigDef Build(CharacterDef c)
        {
            var indigo = Paint("0B0B17", "1A192E", "3C375A");
            var wine = Paint("21050D", "3B0B18", "7E1E3C");
            var porcelain = Paint("887675", "EAE0D7", "FFF6EF");
            var obsidian = Paint("07060C", "14101C", "2D2234");
            var gold = Paint("6F4C3E", "D4A188", "F4D3BE");
            var crimson = SayoPalette.Mist;
            var magenta = SayoPalette.Silver;
            var hot = SayoPalette.Hot;

            var a = new SubBossDrawing("SAYO", 0.82f, SayoPalette.Rim, crimson, indigo, obsidian);
            a.Figure();

            // Razor-tapered swallowtail operative back coat lined in wine lacquer with spider-lily gold embroidery
            a.Drape("OperativeBackCoat", B.Chest, Slot.Pelvis - 1, 913, 250, SoftPresets.Cape,
                Path(885, 228).QuadTo(930, 214, 950, 276).CubicTo(940, 384, 982, 474, 1024, 622)
                    .QuadTo(986, 602, 944, 558).LineTo(918, 492).QuadTo(926, 566, 940, 628)
                    .CubicTo(860, 586, 886, 416, 870, 302).QuadTo(864, 260, 885, 228).Bind(), indigo,
                Mark(wine.mid, Path(924, 344).QuadTo(932, 478, 1002, 600).QuadTo(954, 558, 916, 456).Bind()),
                Stroke(gold.lit, 3.2f, 938, 294, 932, 446, 998, 594),
                Stroke(gold.mid, 2.2f, 956, 522, 976, 552, 992, 578),
                Stroke(crimson, 2.2f, 944, 534, 962, 556, 976, 566),
                Stroke(crimson, 2.0f, 910, 520, 922, 564, 932, 606));

            // Fluttering wine-silk memory streamer trailing from her hood collar
            a.Drape("MemoryRibbon", B.Neck, 0, 886, 224, SoftPresets.Strip,
                Path(878, 214).CubicTo(938, 198, 984, 240, 1044, 218).QuadTo(1082, 204, 1110, 184)
                    .LineTo(1092, 214).CubicTo(1042, 252, 982, 262, 936, 236)
                    .QuadTo(906, 224, 878, 232).Bind(), wine,
                Stroke(gold.lit, 2.5f, 902, 218, 994, 246, 1084, 206));

            // Razor-tapered split coat tails in front with rose-gold spider-lily/sakura embroidery
            a.Drape("SplitCoatFront", B.Hips, Slot.FrontPlates, 865, 412, SoftPresets.Tails,
                Path(814, 396).QuadTo(864, 418, 920, 394).CubicTo(912, 468, 944, 540, 968, 616)
                    .QuadTo(930, 596, 898, 554).LineTo(872, 474).QuadTo(862, 560, 800, 636)
                    .QuadTo(824, 548, 812, 484).QuadTo(804, 438, 814, 396).Bind(), indigo,
                Mark(wine.mid, Path(818, 492).QuadTo(844, 542, 810, 618).QuadTo(846, 562, 864, 492).Bind()),
                Mark(wine.mid, Path(904, 446).QuadTo(924, 514, 954, 598).QuadTo(920, 558, 894, 496).Bind()),
                Stroke(gold.lit, 2.8f, 812, 608, 850, 540, 868, 452),
                Stroke(gold.lit, 2.8f, 904, 434, 916, 514, 952, 592),
                Stroke(crimson, 2.2f, 824, 578, 842, 554, 852, 524),
                Stroke(crimson, 2.2f, 924, 534, 938, 564, 946, 586));

            // Razor-cut tapered operative sleeve with wine lining and rose-gold edge
            a.Piece("TaperedSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(890, 245).QuadTo(918, 230, 938, 258).QuadTo(944, 298, 954, 336)
                    .LineTo(930, 344).LineTo(916, 354).QuadTo(890, 314, 882, 278)
                    .QuadTo(881, 256, 890, 245).Bind(), indigo,
                Mark(wine.mid, Path(902, 326).QuadTo(926, 338, 948, 332).QuadTo(930, 352, 906, 340).Bind()),
                Stroke(gold.lit, 3.2f, 916, 256, 922, 294, 942, 330),
                Stroke(crimson, 2f, 906, 336, 928, 344, 946, 334));

            // Piercing HDR magenta eyes peering from the shadow
            a.Face(magenta, 845, 172, 45, HollowAnimeBody.Profile.Gaunt, eyeGlow: 2.8f);

            // Cracked pale-porcelain shadow-mask sculpting the upper cheekbone/temple below the glowing magenta eye
            a.PieceSub("PorcelainMask", B.Head, Slot.Face, 1,
                Path(796, 180).QuadTo(818, 176, 842, 182).QuadTo(862, 182, 874, 170)
                    .QuadTo(868, 198, 856, 214).QuadTo(834, 218, 808, 208)
                    .QuadTo(796, 198, 796, 180).Bind(), porcelain,
                Mark(porcelain.shade, Path(838, 182).QuadTo(862, 186, 856, 210).QuadTo(840, 216, 826, 212).QuadTo(848, 200, 838, 182).Bind()),
                Stroke(obsidian.shade, 3.5f, 804, 181, 826, 194, 842, 212),
                Stroke(obsidian.shade, 2.4f, 822, 193, 838, 191, 854, 183),
                Stroke(gold.mid, 2.2f, 799, 181, 828, 180, 868, 174));

            // HDR crimson-magenta energy bleeding through the fracture in her porcelain memory-mask
            a.GlowMulti("MaskCrackGlow", B.Head, Slot.Face, 2.8f, 3, PartRole.Trim,
                Mark(crimson, Band(2.8f, QuadXy(Frame.Ref, 805, 182, 826, 194, 841, 211))),
                Mark(hot, Band(1.3f, QuadXy(Frame.Ref, 806, 183, 826, 194, 840, 210))),
                Mark(crimson, Band(1.8f, QuadXy(Frame.Ref, 822, 193, 838, 191, 853, 184))));

            // Sharp sculpted dark-indigo & wine hood with rose-gold sakura temple pin
            a.Piece("PinnedHood", B.Head, Slot.HeadTop,
                Path(784, 158).CubicTo(790, 124, 820, 100, 856, 103).QuadTo(892, 106, 916, 136)
                    .CubicTo(918, 172, 922, 212, 946, 246).QuadTo(906, 238, 882, 214)
                    .QuadTo(880, 228, 884, 240).QuadTo(866, 226, 860, 204).QuadTo(886, 178, 862, 149)
                    .QuadTo(830, 134, 784, 158).Bind(), indigo,
                Mark(wine.mid, Path(890, 144).QuadTo(914, 172, 916, 214).QuadTo(906, 186, 886, 168).Bind()),
                Stroke(gold.lit, 3.2f, 792, 154, 834, 135, 888, 152),
                Stroke(crimson, 2.2f, 892, 178, 904, 212, 932, 234),
                Mark(gold.lit, Oval(868, 146, 6.5f, 6.5f)),
                Mark(crimson, Oval(868, 146, 3.2f, 3.2f)));

            // Half-veiled deep wine-lacquer gauze drawn cleanly OVER the lower half of the cracked porcelain mask
            a.PieceSub("KasumiVeil", B.Head, Slot.Face + 1, 0,
                Path(795, 197).QuadTo(820, 193, 845, 200).QuadTo(866, 198, 882, 184)
                    .QuadTo(878, 214, 864, 234).QuadTo(848, 224, 822, 220).QuadTo(799, 214, 795, 197).Bind(), wine,
                Stroke(gold.lit, 2.8f, 800, 201, 830, 207, 870, 196),
                Stroke(crimson, 2.2f, 804, 211, 832, 217, 860, 220));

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
