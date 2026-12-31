using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Moro, the Conduit Warden, as a cut-out: what shows until his sprite set is there, and in the studios that draw part sets. A coil of sulphur cable on his back with a glazed insulator standing out of it, a
    /// great arm of pipe, an amber coat, a lacquer cap with a lantern on the brow, clogs on porcelain teeth, and the copper in his hand.
    /// </summary>
    public sealed class MoroPartSet : IPartSet
    {
        public static readonly Color Glaze = Ink("A8F0D2"), Pale = Ink("FFFFFF"), Lacquer = Ink("281F21");
        public string Id => Moro.Id;

        public RigDef Build(CharacterDef c)
        {
            var amber = Paint("8E5612", "D98E1F", "F4BE5C");
            var cable = Paint("8A6A12", "E3C229", "FAE680");
            var lacquer = Paint("120D0E", "281F21", "5A4A4A");
            var bronze = Paint("3A2614", "6C4A28", "AC7C40");
            var glaze = Paint("5E8E7C", "92B6A0", "CCE2D0");
            var copper = Paint("5E2E18", "AC5C34", "E8A878");
            var twine = Ink("281E1A"); var lining = Ink("4A2612"); var pane = Ink("FFF0C4");

            var a = new SubBossDrawing("MORO", 1.35f, Ink("F0DC96"), cable.mid, amber, lacquer);
            a.FlowingFigure();

            // the insulator and its line, behind the coil
            a.Piece("Mast", B.Chest, Slot.BackPlates, Curve(948, 214, 966, 206, 1024, 118, 1006, 110), bronze);
            a.Piece("Bells", B.Chest, Slot.BackPlates + 1, Curve(988, 116, 1032, 132, 1050, 96, 1038, 60, 1016, 66, 1002, 92), glaze,
                Stroke(glaze.shade, 4, 994, 110, 1016, 118, 1036, 122), Stroke(glaze.shade, 4, 1006, 90, 1024, 98, 1044, 100), Stroke(glaze.lit, 5, 1000, 100, 1008, 84, 1018, 70));
            a.Drape("BackLine", B.Chest, Slot.BackPlates - 1, 1030, 62, SoftPresets.Strip,
                Path(1022, 56).CubicTo(1080, 60, 1128, 200, 1146, 420).LineTo(1132, 422).CubicTo(1112, 210, 1070, 84, 1026, 74).Bind(), cable,
                Stroke(twine, 14, 1064, 90, 1068, 96, 1072, 104), Stroke(twine, 14, 1106, 190, 1109, 200, 1111, 210), Stroke(twine, 14, 1130, 310, 1131, 320, 1132, 330), Mark(copper.mid, V(1130, 400, 1148, 398, 1150, 440, 1134, 440)));
            a.Piece("Hank", B.Chest, Slot.Torso - 2, Oval(958, 288, 84, 96), cable,
                Mark(cable.shade, Oval(960, 290, 62, 74)), Mark(cable.mid, Oval(960, 290, 56, 68)), Mark(cable.shade, Oval(960, 292, 40, 50)), Mark(cable.lit, Oval(960, 292, 34, 44)), Mark(lacquer.mid, Oval(962, 294, 18, 24)),
                Stroke(twine, 16, 918, 206, 936, 232, 948, 262), Stroke(twine, 16, 1040, 300, 1010, 304, 984, 304), Stroke(twine, 16, 920, 372, 936, 350, 948, 324));

            a.Drape("CoatHem", B.Hips, Slot.FrontPlates - 1, 880, 400, SoftPresets.Tails,
                Path(806, 390).LineTo(956, 388).CubicTo(984, 470, 1008, 540, 1030, 600).LineTo(980, 586).LineTo(944, 602).LineTo(900, 572).LineTo(856, 566).LineTo(792, 540).QuadTo(790, 466, 806, 390).Bind(), amber,
                Stroke(lining, 12, 796, 530, 880, 560, 1016, 586), Stroke(amber.shade, 5, 846, 410, 846, 480, 834, 536), Stroke(amber.shade, 5, 916, 408, 940, 486, 964, 566));
            a.Piece("CoatBreast", B.Chest, Slot.Torso, Curve(804, 232, 868, 210, 934, 230, 948, 306, 940, 402, 872, 414, 804, 402, 792, 300), amber,
                Stroke(lining, 14, 862, 214, 828, 292, 822, 398), Stroke(amber.shade, 5, 902, 250, 912, 330, 908, 400));
            a.Piece("BellyCable", B.Hips, Slot.Belt, Curve(790, 350, 872, 364, 958, 346, 966, 430, 876, 448, 788, 432), cable,
                Stroke(cable.shade, 5, 792, 370, 874, 386, 960, 368), Stroke(cable.shade, 5, 790, 390, 874, 406, 962, 388), Stroke(cable.shade, 5, 790, 410, 874, 426, 964, 408), Stroke(twine, 15, 842, 356, 840, 400, 844, 444));
            a.Piece("NeckCable", B.Neck, Slot.Neck, Curve(816, 208, 868, 190, 912, 210, 918, 248, 864, 256, 818, 246), cable, Stroke(cable.shade, 4, 818, 226, 866, 214, 914, 228), Stroke(cable.shade, 4, 820, 240, 866, 234, 916, 242));

            // the great arm is the far one of the skeleton: it holds his line
            a.PieceSub("GreatShoulder", B.ArmFU, Slot.FarArm + 2, 1, Oval(856, 268, 50, 48), lacquer, Stroke(bronze.lit, 8, 814, 292, 856, 320, 900, 294), Mark(bronze.lit, Oval(856, 256, 11, 11)));
            a.PieceSub("Winding", B.ArmFU, Slot.FarArm + 1, 0, Curve(808, 300, 878, 296, 868, 392, 792, 388), cable, Stroke(cable.shade, 5, 806, 322, 842, 330, 876, 320), Stroke(cable.shade, 5, 802, 344, 838, 352, 874, 342), Stroke(cable.shade, 5, 798, 366, 834, 374, 870, 364));
            a.PieceSub("Conduit", B.ArmFL, Slot.FarArm + 2, 0, Curve(780, 376, 862, 384, 852, 470, 744, 460), lacquer, Stroke(bronze.lit, 15, 778, 384, 820, 396, 862, 392), Stroke(bronze.lit, 17, 746, 452, 796, 466, 850, 460),
                Stroke(copper.mid, 7, 756, 432, 802, 444, 852, 440), Mark(bronze.lit, Oval(808, 418, 10, 10)));
            a.Piece("SmallWrap", B.ArmNL, Slot.NearArm + 2, Curve(906, 372, 946, 376, 936, 440, 898, 436), cable, Stroke(cable.shade, 4, 904, 390, 922, 396, 944, 392), Stroke(cable.shade, 4, 902, 408, 920, 414, 942, 410), Stroke(cable.shade, 4, 900, 424, 918, 430, 938, 426));

            a.ShadowFace("Face", Slot.Head,
                Path(792, 138).CubicTo(816, 118, 862, 120, 882, 144).CubicTo(898, 174, 882, 208, 854, 224).CubicTo(832, 232, 806, 232, 790, 222).QuadTo(782, 212, 788, 202).QuadTo(778, 197, 782, 188).QuadTo(784, 176, 792, 170).Bind(),
                Path(792, 168).QuadTo(812, 168, 834, 158).QuadTo(818, 172, 796, 176).Bind());
            a.WhiteEyes(Path(792, 179).QuadTo(809, 174, 830, 168).CubicTo(822, 182, 806, 188, 797, 187).QuadTo(792, 185, 792, 179).Bind());
            a.Piece("Cap", B.Head, Slot.HeadTop, Path(786, 160).QuadTo(792, 104, 850, 94).QuadTo(906, 100, 916, 158).LineTo(930, 222).LineTo(872, 216).LineTo(866, 170).QuadTo(826, 162, 786, 160).Bind(), lacquer,
                Stroke(bronze.lit, 7, 862, 172, 892, 166, 920, 168), Stroke(bronze.lit, 5, 868, 192, 896, 188, 924, 192), Stroke(cable.mid, 5, 872, 212, 900, 210, 930, 216));
            a.Piece("Peak", B.Head, Slot.HeadTop + 1, Curve(752, 168, 806, 152, 868, 156, 866, 166, 808, 166), lacquer, Stroke(bronze.lit, 4, 758, 166, 810, 156, 866, 160));
            a.Piece("LanternRoof", B.Head, Slot.HeadTop + 2, Curve(778, 74, 800, 48, 806, 34, 814, 50, 842, 70, 812, 80), lacquer, Stroke(bronze.lit, 4, 780, 74, 810, 80, 840, 70));
            a.Piece("LanternCage", B.Head, Slot.HeadTop + 1, Curve(792, 76, 830, 74, 826, 116, 800, 118), bronze);
            a.Glow("LanternPane", B.Head, Slot.HeadTop + 1, pane, Curve(797, 81, 825, 79, 822, 110, 803, 112), 1.6f, 3);
            foreach (var (bone, slot, x) in new[] { (B.FootN, Slot.NearFoot, 0f), (B.FootF, Slot.FarFoot, 120f) })
            {
                a.PieceSub("ClogBoard", bone, slot, 1, Curve(776 + x, 792, 866 + x, 792, 866 + x, 803, 776 + x, 802), lacquer);
                a.PieceSub("ClogTooth", bone, slot, 2, Curve(790 + x, 803, 808 + x, 803, 810 + x, 820, 788 + x, 820), glaze);
                a.PieceSub("ClogTooth", bone, slot, 2, Curve(836 + x, 803, 854 + x, 803, 856 + x, 820, 834 + x, 820), glaze);
            }

            // the copper: a bronze collar, a glazed bell and a fork, along his hit line
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * MoroMoves.BladeLength;
            void Length(string name, float from, float to, float half, Color color, int sub) =>
                Add(d, name, B.Sword, 4, color, AlongSword(d, from, -half, to, -half, to, half, from, half), sub, PartRole.Metal, swordLayer: true);
            Length("Cable", -.30f, .10f, .030f, cable.mid, 0);
            foreach (float x in new[] { -.20f, -.06f }) Length("Twine", x - .02f, x + .02f, .035f, twine, 1);
            Length("CopperCollar", .08f, .15f, .042f, bronze.mid, 1);
            Length("Bell", .15f, .20f, .070f, glaze.mid, 1);
            foreach (float s in new[] { -1f, 1f })
                Add(d, "Fork", B.Sword, 4, copper.mid, AlongSword(d, .20f, .008f * s, .27f, .070f * s, .36f, .076f * s, .43f, .022f * s, .36f, .040f * s, .28f, .036f * s, .22f, -.006f * s), 1, PartRole.Metal, swordLayer: true);
            return d;
        }
    }
}
