using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Nagi, the Stilled Bell, as a cut-out: what shows until the sprite set is there, and in the studios that draw part sets. A saffron robe to the deck, a soot-green surplice over the shoulder, a hood of
    /// plaited straw, and a bronze bell without a tongue on a hand's breadth of cord.
    /// </summary>
    public sealed class NagiPartSet : IPartSet
    {
        public static readonly Color Bronze = Ink("5FC7A0"), Pale = Ink("F6E9BE"), Soot = Ink("2C332C"), Saffron = Ink("E09A1A");
        public string Id => Nagi.Id;

        public RigDef Build(CharacterDef c)
        {
            var saffron = Paint("94590C", "E09A1A", "F6C458");
            var soot = Paint("161B17", "2C332C", "4C5749");
            var straw = Paint("7E6430", "BE9C54", "E6CC8A");
            var bronze = Paint("2C4A3C", "6A6A38", "A89A58");
            var green = Ink("5FA088"); var line = Ink("6E3E08"); var cord = Ink("8E2E22");

            var a = new SubBossDrawing("NAGI", 1.0f, Ink("F0DC96"), saffron.mid, saffron, bronze);
            a.FlowingFigure();

            // the robe: a bell, narrow above and wide at the hem, with level waves on it
            a.Drape("RobeBack", B.Hips, Slot.BackPlates, 890, 392, SoftPresets.Tails,
                Path(832, 380).LineTo(952, 384).CubicTo(980, 520, 1012, 680, 1034, 812).LineTo(880, 814).QuadTo(838, 600, 832, 380).Bind(), saffron,
                Stroke(line, 6, 892, 420, 916, 600, 944, 790), Stroke(line, 5, 930, 420, 964, 600, 1000, 790));
            a.Drape("RobeFront", B.Hips, Slot.FrontPlates + 1, 872, 392, SoftPresets.Tails,
                Path(820, 384).LineTo(944, 386).CubicTo(960, 520, 976, 670, 984, 812).LineTo(776, 814).QuadTo(800, 560, 820, 384).Bind(), saffron,
                Stroke(line, 6, 858, 420, 848, 600, 830, 790), Stroke(line, 6, 902, 420, 910, 600, 916, 790),
                Stroke(Pale, 6, 786, 792, 880, 778, 980, 792), Stroke(Pale, 4, 792, 762, 880, 750, 974, 764), Stroke(Pale, 3, 798, 734, 880, 726, 966, 736));
            a.Piece("RobeBreast", B.Chest, Slot.Torso, Curve(818, 232, 870, 212, 934, 232, 948, 304, 942, 402, 880, 414, 820, 400, 806, 300), saffron,
                Stroke(line, 5, 906, 250, 914, 330, 908, 400));
            a.Piece("Surplice", B.Chest, Slot.Torso + 1, Curve(884, 214, 936, 226, 948, 280, 900, 360, 836, 408, 812, 392, 822, 350, 868, 290), soot,
                Stroke(soot.lit, 4, 900, 236, 880, 310, 830, 372), Stroke(soot.lit, 4, 930, 256, 904, 330, 846, 392));
            a.Piece("Collar", B.Neck, Slot.Neck, Curve(822, 214, 868, 196, 906, 214, 912, 244, 862, 236, 824, 244), soot);

            // the sleeves, nearly to the deck
            a.Drape("FarSleeve", B.ArmFL, Slot.FarArm + 1, 822, 386, SoftPresets.Tails,
                Path(846, 372).LineTo(790, 430).LineTo(764, 640).LineTo(846, 660).QuadTo(868, 470, 846, 372).Bind(), saffron, Stroke(line, 5, 820, 440, 806, 540, 800, 640), Stroke(Pale, 4, 768, 630, 806, 640, 846, 646));
            a.Piece("NearSleeveTop", B.ArmNU, Slot.NearArm + 1, Curve(880, 236, 930, 246, 952, 330, 948, 392, 902, 392, 878, 320), saffron, Stroke(line, 5, 910, 250, 926, 320, 922, 388));
            a.Drape("NearSleeve", B.ArmNL, Slot.NearArm + 2, 924, 380, SoftPresets.Tails,
                Path(896, 366).LineTo(954, 370).CubicTo(980, 450, 1000, 570, 996, 660).LineTo(880, 650).QuadTo(882, 470, 896, 366).Bind(), saffron,
                Stroke(line, 5, 926, 420, 940, 540, 944, 640), Stroke(Pale, 4, 884, 640, 936, 646, 994, 650));

            // the face: two closed white lines under the straw
            a.ShadowFace("Face", Slot.Head,
                Path(796, 136).CubicTo(818, 118, 860, 120, 880, 144).CubicTo(896, 174, 880, 206, 852, 222).CubicTo(834, 228, 812, 228, 800, 218)
                    .QuadTo(792, 208, 794, 200).QuadTo(784, 196, 788, 188).QuadTo(786, 176, 796, 168).Bind(),
                Path(796, 168).QuadTo(814, 166, 832, 158).QuadTo(818, 172, 798, 176).Bind());
            a.WhiteEyes(Path(797, 183).QuadTo(812, 187, 830, 180).QuadTo(812, 191, 797, 183).Bind());
            a.Piece("Hood", B.Head, Slot.HeadTop,
                Path(782, 176).QuadTo(790, 92, 850, 74).QuadTo(918, 90, 930, 190).QuadTo(934, 226, 926, 250).LineTo(880, 244).QuadTo(872, 200, 862, 172).QuadTo(824, 164, 782, 176).Bind(), straw,
                Stroke(straw.shade, 4, 800, 140, 850, 122, 904, 140), Stroke(straw.shade, 4, 790, 160, 850, 146, 916, 166), Stroke(straw.shade, 4, 872, 196, 900, 190, 930, 200),
                Stroke(straw.shade, 4, 878, 222, 902, 216, 930, 226), Stroke(straw.shade, 4, 812, 114, 850, 100, 888, 112));
            a.Piece("Tuft", B.Head, Slot.HeadTop + 1, Curve(838, 82, 842, 52, 852, 44, 860, 54, 864, 82), straw, Stroke(cord, 6, 838, 76, 851, 80, 864, 76));

            // the bell on its cord, along the hit line: mouth at the end
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * NagiMoves.BladeLength;
            void Length(string name, float from, float to, float half, float halfEnd, Color color, int sub) =>
                Add(d, name, B.Sword, 4, color, AlongSword(d, from, -half, to, -halfEnd, to, halfEnd, from, half), sub, PartRole.Metal, swordLayer: true);
            Length("Cord", -.12f, .04f, .012f, .012f, cord, 0);
            Length("Loop", .00f, .05f, .030f, .040f, bronze.mid, 1);
            Length("BellCrown", .04f, .12f, .070f, .120f, bronze.mid, 1);
            Length("BellBody", .12f, .36f, .120f, .150f, bronze.mid, 1);
            Length("Verdigris", .14f, .30f, -.020f, .090f, green, 2);
            Length("BellLip", .36f, .42f, .165f, .175f, bronze.lit, 2);
            return d;
        }
    }
}
