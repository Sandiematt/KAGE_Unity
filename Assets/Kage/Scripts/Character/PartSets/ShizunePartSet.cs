using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Shizune, the First Disciple, as a cut-out: what shows until her sprite set is there, and in the studios that draw part sets. A straw gold coat to the deck with an umber band down its fronts,
    /// wide sleeves, grey hair in one knot with a pin through it, and a naginata with an ivory foot.
    /// </summary>
    public sealed class ShizunePartSet : IPartSet
    {
        public static readonly Color Straw = Ink("D9B85C"), Pale = Ink("F6E39E"), Umber = Ink("4E301B");
        public string Id => Shizune.Id;

        public RigDef Build(CharacterDef c)
        {
            var straw = Paint("96763A", "D9B85C", "F0D88A");
            var umber = Paint("2E1C10", "4E301B", "764D2D");
            var dark = Paint("140E10", "261C1C", "3E302E");
            var hair = Paint("5C5A62", "8E8C92", "CCCACE");
            var ivory = Ink("ECE2CA"); var gold = Ink("D6A646"); var lacquer = Ink("422218"); var steel = Ink("CED4D6"); var hone = Ink("FAFBFA");

            var a = new SubBossDrawing("SHIZUNE", 1.0f, Ink("F0DC96"), gold, dark, umber);
            a.FlowingFigure();

            // the coat: three long panels from the belt to the deck, the back one with a train
            a.Drape("CoatBack", B.Hips, Slot.BackPlates, 900, 392, SoftPresets.Tails,
                Path(830, 380).LineTo(962, 384).CubicTo(996, 520, 1040, 680, 1092, 806).LineTo(906, 812).QuadTo(842, 600, 830, 380).Bind(), straw,
                Stroke(umber.mid, 18, 910, 800, 1000, 804, 1086, 796), Stroke(gold, 4, 912, 780, 1000, 784, 1078, 776),
                Stroke(straw.shade, 6, 900, 420, 930, 600, 968, 770), Stroke(straw.shade, 5, 940, 420, 984, 600, 1030, 770));
            a.Drape("CoatNear", B.Hips, Slot.FrontPlates + 1, 880, 392, SoftPresets.Tails,
                Path(836, 384).LineTo(952, 386).CubicTo(964, 520, 976, 670, 982, 800).LineTo(822, 802).QuadTo(820, 560, 836, 384).Bind(), straw,
                Stroke(umber.mid, 18, 824, 790, 900, 794, 980, 788), Stroke(gold, 4, 826, 770, 900, 774, 976, 768),
                Stroke(umber.mid, 13, 840, 388, 826, 580, 828, 798),
                Stroke(straw.shade, 6, 882, 420, 878, 600, 872, 770), Stroke(straw.shade, 5, 922, 420, 934, 600, 938, 770),
                Mark(Pale, Oval(872, 716, 13, 9)), Mark(Pale, Oval(934, 740, 14, 10)), Mark(Ink("A87626"), Oval(906, 690, 10, 7)));

            a.Piece("CoatBreast", B.Chest, Slot.Torso,
                Curve(820, 232, 872, 214, 936, 232, 952, 300, 950, 402, 884, 414, 822, 400, 808, 300), straw,
                Stroke(umber.mid, 15, 866, 218, 838, 300, 838, 400), Stroke(ivory, 6, 852, 224, 832, 262, 826, 300),
                Stroke(straw.shade, 5, 906, 250, 914, 330, 910, 400));
            a.Piece("BreastCord", B.Chest, Slot.Torso + 1, Oval(836, 316, 10, 9), new Tone(ivory * .8f, ivory, Color.white), Stroke(ivory, 5, 834, 322, 830, 340, 832, 356), Stroke(ivory, 5, 840, 322, 844, 340, 842, 354));
            a.Piece("Collar", B.Neck, Slot.Neck, Curve(822, 214, 868, 196, 906, 214, 912, 244, 862, 236, 824, 244), umber, Stroke(gold, 4, 826, 216, 866, 200, 902, 216));

            // the sleeves, wide at the mouth
            a.Drape("FarSleeve", B.ArmFL, Slot.FarArm + 1, 822, 386, SoftPresets.Tails,
                Path(842, 372).LineTo(792, 440).LineTo(776, 540).LineTo(842, 556).QuadTo(866, 460, 842, 372).Bind(), straw, Stroke(umber.mid, 14, 788, 446, 776, 500, 784, 544));
            a.Piece("NearSleeveTop", B.ArmNU, Slot.NearArm + 1, Curve(880, 236, 930, 246, 952, 330, 948, 392, 902, 392, 878, 320), straw, Stroke(straw.shade, 5, 910, 250, 926, 320, 922, 388));
            a.Drape("NearSleeve", B.ArmNL, Slot.NearArm + 2, 924, 380, SoftPresets.Tails,
                Path(898, 366).LineTo(952, 370).CubicTo(972, 440, 984, 520, 980, 572).LineTo(884, 560).QuadTo(888, 450, 898, 366).Bind(), straw,
                Stroke(umber.mid, 15, 888, 552, 934, 560, 978, 564), Stroke(gold, 4, 890, 534, 934, 541, 976, 545), Mark(Pale, Oval(934, 506, 12, 9)));

            a.ShadowFace("Face", Slot.Head,
                Path(796, 136).CubicTo(818, 118, 860, 120, 880, 144).CubicTo(896, 174, 880, 206, 852, 222).CubicTo(834, 228, 812, 228, 800, 218)
                    .QuadTo(792, 208, 794, 200).QuadTo(784, 196, 788, 188).QuadTo(786, 176, 796, 168).Bind(),
                Path(796, 168).QuadTo(814, 166, 832, 158).QuadTo(818, 172, 798, 176).Bind());
            a.WhiteEyes(Path(796, 178).QuadTo(812, 172, 830, 168).CubicTo(822, 180, 808, 186, 800, 185).QuadTo(796, 184, 796, 178).Bind());
            a.Piece("Hair", B.Head, Slot.HeadTop,
                Path(796, 152).QuadTo(800, 108, 852, 102).QuadTo(904, 106, 912, 160).QuadTo(912, 206, 886, 220).QuadTo(866, 196, 862, 168).QuadTo(832, 164, 796, 152).Bind(), hair,
                Stroke(hair.shade, 4, 812, 142, 850, 120, 900, 136), Stroke(hair.shade, 4, 850, 162, 884, 150, 910, 150), Stroke(hair.lit, 5, 822, 124, 852, 112, 884, 122), Stroke(hair.shade, 4, 882, 212, 900, 184, 908, 158));
            a.Piece("Knot", B.Head, Slot.HeadTop + 1, Oval(926, 132, 24, 25), hair, Stroke(hair.shade, 4, 912, 124, 928, 118, 938, 132), Stroke(hair.shade, 4, 938, 134, 932, 148, 918, 144), Stroke(umber.lit, 5, 904, 118, 906, 134, 908, 150));
            a.Piece("Pin", B.Head, Slot.HeadTop + 2, Curve(906, 92, 912, 90, 950, 172, 944, 174), umber, Mark(ivory, Oval(908, 90, 6, 8)));

            // the naginata, along her hit line
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * ShizuneMoves.BladeLength;
            void Length(string name, float from, float to, float half, Color color, int sub, PartRole role = PartRole.Metal) =>
                Add(d, name, B.Sword, 4, color, AlongSword(d, from, -half, to, -half, to, half, from, half), sub, role, swordLayer: true);
            Length("Haft", -.80f, .90f, .022f, lacquer, 0);
            Length("Grip", -.38f, -.19f, .027f, umber.mid, 1);
            Length("GripAhead", .19f, .60f, .027f, umber.mid, 1);
            Length("Ferrule", -.84f, -.74f, .036f, ivory, 1, PartRole.Trim);
            Length("Sleeve", .73f, .90f, .032f, gold, 1, PartRole.Trim);
            Length("Guard", .895f, .915f, .075f, gold, 2, PartRole.Trim);
            Add(d, "Blade", B.Sword, 4, steel, AlongSword(d, .91f, -.034f, 1.20f, -.030f, 1.42f, .012f, 1.56f, .085f, 1.44f, .062f, 1.20f, .028f, .91f, .026f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Edge", B.Sword, 4, hone, AlongSword(d, .91f, -.034f, 1.20f, -.030f, 1.42f, .012f, 1.56f, .085f, 1.41f, .024f, 1.20f, -.016f, .91f, -.020f), 2, PartRole.Trim, swordLayer: true);
            return d;
        }
    }
}
