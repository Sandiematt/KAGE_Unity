using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Gonryu, the Gate Warden, as a cut-out: what shows until his sprite set is there, and in the studios that draw part sets. A leaf of the gate with its ring on the near shoulder, a barred breast, an
    /// iron cap with a beam over the eyes, a grey beard in a gold cuff, ochre everywhere the iron leaves room for it, and the gate's bar.
    /// </summary>
    public sealed class GonryuPartSet : IPartSet
    {
        public static readonly Color Gold = Ink("DAA03A"), Pale = Ink("FAD480"), Umber = Ink("462A14");
        public string Id => Gonryu.Id;

        public RigDef Build(CharacterDef c)
        {
            var ochre = Paint("7E581A", "B8862B", "E2B458");
            var iron = Paint("1C1A1E", "302D32", "5E5964");
            var strap = Paint("2A272C", "46424A", "7A747E");
            var gold = Paint("965F20", "DAA03A", "FAD480");
            var umber = Paint("2A180B", "462A14", "704722");
            var hair = Paint("3A3638", "625C5C", "A29A94");
            var wood = Paint("38220F", "583923", "835A38");

            var a = new SubBossDrawing("GONRYU", 1.5f, Ink("F0C870"), gold.lit, ochre, iron);
            a.FlowingFigure();

            (Vector2[], Color) Stud(float x, float y, float r = 6.5f) => Mark(gold.mid, Oval(x, y, r, r));
            (Vector2[], Color) Gleam(float x, float y) => Mark(gold.lit, Oval(x - 1.5f, y - 2f, 2.6f, 2.6f));

            // the far leaf stands ahead of his chest like the other half of a gate
            a.Piece("FarLeaf", B.ArmFU, Slot.FarArm + 1,
                Curve(852, 214, 768, 232, 748, 250, 744, 402, 760, 414, 846, 398, 858, 380), iron,
                Stroke(gold.mid, 9, 754, 240, 800, 224, 852, 219),
                Stroke(strap.lit, 13, 748, 276, 800, 262, 852, 258), Stroke(strap.lit, 13, 748, 366, 800, 356, 852, 352),
                Stud(766, 271), Stud(800, 263), Stud(834, 258), Stud(766, 362), Stud(800, 355), Stud(834, 351));

            a.Drape("KosodeHem", B.Hips, Slot.FrontPlates - 1, 880, 408, SoftPresets.Tails,
                Path(796, 398).QuadTo(868, 422, 958, 392).CubicTo(972, 452, 996, 506, 1006, 548).QuadTo(930, 566, 876, 548)
                    .QuadTo(826, 566, 760, 552).QuadTo(786, 474, 796, 398).Bind(), ochre,
                Stroke(umber.mid, 14, 762, 546, 878, 558, 1004, 541),
                Stroke(ochre.shade, 5, 838, 420, 836, 484, 822, 540), Stroke(ochre.shade, 5, 916, 418, 930, 480, 950, 536));

            a.Piece("Breast", B.Chest, Slot.Torso,
                Curve(800, 226, 868, 208, 956, 226, 974, 300, 962, 400, 880, 416, 794, 400, 784, 300), iron,
                Stroke(iron.shade, 4, 828, 226, 822, 310, 830, 406), Stroke(iron.shade, 4, 870, 220, 868, 310, 872, 412), Stroke(iron.shade, 4, 914, 222, 920, 310, 914, 408),
                Stroke(gold.mid, 7, 802, 232, 870, 214, 954, 232),
                Stroke(strap.mid, 17, 788, 274, 874, 290, 970, 272), Stroke(strap.mid, 17, 792, 384, 876, 400, 964, 382),
                Mark(wood.mid, V(796, 322, 930, 326, 930, 350, 796, 346)), Mark(gold.mid, V(816, 314, 834, 314, 834, 358, 816, 358)), Mark(gold.mid, V(892, 316, 910, 316, 910, 360, 892, 360)),
                Stud(806, 278), Stud(846, 284), Stud(890, 284), Stud(934, 279), Stud(810, 390), Stud(850, 396), Stud(894, 396), Stud(936, 389));

            a.Piece("Sash", B.Hips, Slot.Belt, Curve(790, 386, 874, 404, 966, 382, 970, 412, 876, 434, 788, 416), umber,
                Stroke(ochre.lit, 9, 792, 402, 876, 420, 966, 398));
            a.Drape("CordEnds", B.Hips, Slot.BeltTrim, 838, 420, SoftPresets.Strip,
                Path(828, 414).LineTo(850, 416).QuadTo(848, 470, 842, 512).LineTo(824, 510).QuadTo(832, 460, 828, 414).Bind(), ochre, Mark(gold.mid, V(824, 492, 846, 494, 844, 506, 822, 504)));

            void Board(string name, float x, float y, float w, float h, int sub) => a.DrapeSub(name, B.Hips, Slot.FrontPlates, sub, x + w / 2f, y, SoftPresets.Plates,
                Path(x, y).LineTo(x + w, y).LineTo(x + w + 6, y + h).LineTo(x - 6, y + h).Bind(), iron,
                Stroke(iron.shade, 4, x + w * .5f, y + 4, x + w * .5f, y + h * .5f, x + w * .5f, y + h - 12),
                Stroke(strap.lit, 13, x - 4, y + h - 30, x + w * .5f, y + h - 28, x + w + 4, y + h - 30),
                Stroke(gold.mid, 9, x - 5, y + h - 4, x + w * .5f, y + h - 3, x + w + 5, y + h - 4),
                Stud(x + w * .27f, y + h - 30), Stud(x + w * .73f, y + h - 30));
            Board("HipFar", 782, 412, 52, 104, 0);
            Board("HipFront", 846, 420, 60, 106, 1);
            Board("HipNear", 916, 412, 64, 112, 2);

            // the near leaf: four boards under two straps, a gold hinge, and the ring to knock with. The ochre sleeve shows between it and the bracer.
            a.Piece("NearLeaf", B.ArmNU, Slot.NearArm + 2,
                Curve(862, 208, 996, 196, 1012, 214, 1022, 356, 1006, 372, 880, 376, 866, 360), iron,
                Stroke(iron.shade, 4, 902, 210, 904, 290, 910, 372), Stroke(iron.shade, 4, 938, 206, 942, 290, 946, 372), Stroke(iron.shade, 4, 974, 202, 980, 290, 984, 370),
                Stroke(gold.lit, 11, 866, 212, 936, 202, 1006, 200), Stroke(gold.mid, 9, 882, 370, 944, 372, 1008, 364),
                Stroke(strap.lit, 17, 866, 246, 940, 238, 1014, 234), Stroke(strap.lit, 17, 876, 340, 946, 336, 1018, 330),
                Stud(886, 244, 7), Stud(922, 240, 7), Stud(958, 238, 7), Stud(994, 235, 7), Stud(894, 339, 7), Stud(930, 337, 7), Stud(966, 335, 7), Stud(1002, 331, 7),
                Mark(strap.lit, Oval(940, 282, 17, 17)), Mark(gold.mid, Oval(940, 281, 11, 11)), Gleam(940, 281),
                Stroke(gold.mid, 5.5f, 928, 288, 924, 326, 943, 326), Stroke(gold.lit, 5.5f, 943, 326, 961, 324, 953, 288));

            a.ShadowFace("Face", Slot.Head,
                Path(790, 138).CubicTo(816, 118, 866, 120, 886, 144).CubicTo(904, 176, 886, 212, 858, 226).CubicTo(834, 236, 806, 236, 790, 228)
                    .QuadTo(780, 216, 786, 206).QuadTo(774, 200, 778, 190).QuadTo(782, 178, 790, 172).Bind(),
                Path(790, 170).QuadTo(812, 170, 836, 160).QuadTo(818, 174, 794, 178).Bind());
            a.WhiteEyes(Path(790, 180).QuadTo(808, 176, 832, 170).CubicTo(822, 184, 804, 190, 794, 188).QuadTo(790, 186, 790, 180).Bind());
            a.Drape("Beard", B.Head, Slot.Face + 1, 812, 206, SoftPresets.Strip,
                Path(784, 200).QuadTo(812, 210, 866, 196).QuadTo(862, 232, 836, 262).LineTo(838, 276).QuadTo(842, 300, 822, 322)
                    .QuadTo(806, 304, 806, 276).LineTo(804, 262).QuadTo(782, 236, 784, 200).Bind(), hair,
                Stroke(hair.shade, 3, 800, 210, 804, 240, 814, 260), Stroke(hair.lit, 3, 824, 208, 826, 236, 822, 260), Stroke(hair.shade, 3, 846, 204, 842, 234, 830, 260),
                Mark(gold.mid, V(802, 258, 840, 258, 840, 274, 802, 274)));
            a.Piece("Cap", B.Head, Slot.HeadTop,
                Path(782, 160).QuadTo(788, 104, 852, 92).QuadTo(908, 100, 918, 158).LineTo(924, 214).LineTo(870, 210).LineTo(866, 168).QuadTo(824, 158, 782, 160).Bind(), iron,
                Stroke(iron.shade, 4, 816, 116, 812, 134, 812, 156), Stroke(iron.shade, 4, 884, 110, 892, 150, 896, 210),
                Stroke(strap.lit, 13, 852, 94, 850, 124, 850, 158), Stud(851, 112, 5), Stud(850, 138, 5), Stud(852, 92, 7), Stud(882, 204, 5), Stud(908, 206, 5));
            a.Piece("Lintel", B.Head, Slot.HeadTop + 1, Curve(766, 152, 868, 146, 872, 166, 768, 174), strap, Stud(776, 163, 5.5f), Stud(800, 161, 5.5f), Stud(826, 159, 5.5f));

            a.Piece("GreaveStrap", B.LegNL, Slot.NearLeg + 2, Curve(802, 672, 868, 668, 870, 688, 804, 692), strap, Stud(816, 682, 5), Stud(836, 680, 5), Stud(856, 679, 5));

            // the bar, along his hit line
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * GonryuMoves.BladeLength;
            void Length(string name, float from, float to, float half, Color color, int sub) =>
                Add(d, name, B.Sword, 4, color, AlongSword(d, from, -half, to, -half, to, half, from, half), sub, PartRole.Metal, swordLayer: true);
            Length("BarGrip", -.62f, .34f, .045f, ochre.mid, 0);
            Length("BarFront", .30f, 1.56f, .080f, wood.mid, 1);
            Length("BarRear", -1.08f, -.56f, .080f, wood.mid, 1);
            Length("ShoeFront", 1.37f, 1.58f, .092f, iron.mid, 2);
            Length("ShoeRear", -1.10f, -.92f, .092f, iron.mid, 2);
            foreach (float x in new[] { .34f, .66f, .98f, -.60f }) Length("Band", x - .035f, x + .035f, .090f, iron.mid, 2);
            foreach (float x in new[] { .34f, .66f, .98f, 1.42f, 1.52f, -.60f, -.97f, -1.05f })
                foreach (float y in new[] { -.042f, .042f })
                    Add(d, "BarStud", B.Sword, 4, gold.mid, AlongSword(d, x - .02f, y - .02f, x + .02f, y - .02f, x + .02f, y + .02f, x - .02f, y + .02f), 3, PartRole.Trim, swordLayer: true);
            return d;
        }
    }
}
