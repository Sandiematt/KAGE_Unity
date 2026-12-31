using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// Soma, the Silent Blademaster, as a cut-out: what shows until his sprite set is there, and in the studios that draw part sets. A plain kosode and hakama in old gold with a lemon collar, walnut hair
    /// tied at the nape, a soot belt, an odachi with nothing on it that has no use, and the short sword in his belt.
    /// </summary>
    public sealed class SomaPartSet : IPartSet
    {
        public static readonly Color Lemon = Ink("EAD46A"), Pale = Ink("FCEEA4"), Soot = Ink("2C2422");
        public string Id => Soma.Id;

        public RigDef Build(CharacterDef c)
        {
            var gold = Paint("80601A", "B8902A", "D2AC44");
            var soot = Paint("1E1817", "2C2422", "52443E");
            var hair = Paint("2C1F19", "423025", "806246");
            var iron = Ink("423E40"); var wrap = Ink("32282A"); var worn = Ink("70583A"); var brass = Ink("C4983E"); var steel = Ink("CCD2D5"); var hone = Ink("FBFCFB");

            var a = new SubBossDrawing("SOMA", 0.94f, Ink("F0DC96"), Lemon, gold, soot);
            a.FlowingFigure();

            // the hakama: two long falls of pleats from the belt to the instep
            a.Drape("HakamaBack", B.Hips, Slot.BackPlates, 900, 402, SoftPresets.Tails,
                Path(850, 390).LineTo(960, 394).CubicTo(982, 520, 1000, 660, 1016, 778).LineTo(888, 782).QuadTo(856, 600, 850, 390).Bind(), gold,
                Stroke(gold.shade, 6, 900, 430, 918, 600, 930, 770), Stroke(gold.shade, 6, 936, 430, 958, 600, 976, 770), Stroke(gold.lit, 4, 908, 430, 926, 600, 938, 768));
            a.Drape("HakamaNear", B.Hips, Slot.FrontPlates + 1, 880, 402, SoftPresets.Tails,
                Path(834, 394).LineTo(944, 396).CubicTo(954, 520, 960, 660, 964, 778).LineTo(818, 780).QuadTo(818, 580, 834, 394).Bind(), gold,
                Stroke(gold.shade, 6, 860, 430, 852, 600, 848, 770), Stroke(gold.shade, 6, 892, 430, 892, 600, 892, 772), Stroke(gold.shade, 6, 922, 430, 928, 600, 934, 770),
                Stroke(gold.lit, 4, 868, 430, 860, 600, 856, 768), Stroke(gold.lit, 4, 900, 430, 900, 600, 900, 770), Stroke(Lemon, 3, 820, 764, 890, 768, 962, 764));

            a.Piece("Kosode", B.Chest, Slot.Torso,
                Curve(822, 230, 872, 212, 934, 230, 948, 300, 944, 398, 884, 408, 826, 398, 812, 300), gold,
                Stroke(gold.shade, 6, 900, 262, 894, 330, 902, 396), Stroke(gold.shade, 5, 920, 262, 926, 330, 922, 394), Stroke(gold.lit, 5, 872, 280, 868, 340, 872, 394));
            a.Piece("LemonCollar", B.Chest, Slot.Torso + 1, Curve(838, 218, 860, 212, 868, 232, 850, 300, 848, 392, 830, 392, 828, 300, 830, 240), new Tone(Lemon * .8f, Lemon, Pale));
            a.Piece("Collar", B.Neck, Slot.Neck, Curve(824, 212, 868, 196, 904, 212, 908, 238, 862, 230, 826, 240), new Tone(Lemon * .8f, Lemon, Pale));
            a.Piece("Belt", B.Hips, Slot.FrontPlates + 2, Curve(826, 376, 884, 382, 946, 376, 948, 410, 884, 416, 824, 410), soot,
                Stroke(gold.mid, 7, 826, 382, 884, 388, 946, 382), Stroke(gold.mid, 7, 826, 404, 884, 410, 946, 404));
            a.Piece("Knot", B.Hips, Slot.FrontPlates + 3, Curve(818, 384, 850, 384, 850, 400, 818, 400), gold, Stroke(gold.lit, 9, 834, 376, 834, 400, 836, 452));

            a.Piece("NearSleeveTop", B.ArmNU, Slot.NearArm + 1, Curve(882, 238, 926, 246, 946, 326, 942, 384, 902, 386, 880, 318), gold, Stroke(gold.shade, 5, 906, 252, 920, 320, 918, 380));
            a.Drape("NearSleeve", B.ArmNL, Slot.NearArm + 2, 922, 376, SoftPresets.Tails,
                Path(900, 364).LineTo(946, 366).CubicTo(958, 410, 960, 450, 956, 474).LineTo(892, 468).QuadTo(892, 410, 900, 364).Bind(), gold, Stroke(Lemon, 3, 894, 458, 924, 464, 955, 462));

            a.ShadowFace("Face", Slot.Head,
                Path(796, 136).CubicTo(818, 118, 860, 120, 880, 144).CubicTo(896, 174, 880, 206, 852, 222).CubicTo(834, 228, 812, 228, 800, 218)
                    .QuadTo(792, 208, 794, 200).QuadTo(782, 196, 786, 188).QuadTo(784, 176, 796, 168).Bind(),
                Path(796, 168).QuadTo(814, 166, 832, 158).QuadTo(818, 172, 798, 176).Bind());
            a.WhiteEyes(Path(796, 178).QuadTo(812, 173, 832, 170).CubicTo(822, 180, 808, 185, 800, 184).QuadTo(796, 183, 796, 178).Bind());
            a.Piece("Hair", B.Head, Slot.HeadTop,
                Path(796, 150).QuadTo(800, 108, 852, 102).QuadTo(904, 106, 910, 160).QuadTo(912, 200, 892, 216).QuadTo(872, 196, 866, 172).LineTo(858, 214).QuadTo(846, 184, 842, 160).QuadTo(820, 158, 796, 150).Bind(), hair,
                Stroke(hair.shade, 4, 812, 142, 852, 122, 902, 150), Stroke(hair.shade, 4, 848, 160, 884, 158, 908, 184), Stroke(hair.lit, 5, 822, 124, 852, 112, 886, 124));
            a.Drape("HairTail", B.Head, Slot.HeadTop - 1, 900, 204, SoftPresets.Tails,
                Path(892, 198).LineTo(914, 202).CubicTo(934, 260, 936, 330, 926, 400).QuadTo(908, 330, 892, 198).Bind(), hair, Stroke(hair.lit, 4, 904, 214, 920, 300, 922, 384));
            a.Piece("HairTie", B.Head, Slot.HeadTop + 1, Oval(902, 202, 13, 9), new Tone(Lemon * .8f, Lemon, Pale));

            // the odachi, along its hit line. The way it lies in his hand over his shoulder is the way it lies in the scabbard.
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * SomaMoves.BladeLength;
            void Length(string name, float from, float to, float half, Color color, int sub, PartRole role = PartRole.Metal) =>
                Add(d, name, B.Sword, 4, color, AlongSword(d, from, -half, to, -half, to, half, from, half), sub, role, swordLayer: true);
            Length("OdachiGrip", -.35f, .07f, .021f, wrap, 0);
            Length("OdachiWorn", -.05f, .05f, .022f, worn, 1);
            Length("OdachiWornBack", -.26f, -.15f, .022f, worn, 1);
            Length("OdachiPommel", -.37f, -.33f, .026f, iron, 1);
            Length("OdachiGuard", .07f, .095f, .062f, iron, 2);
            Length("OdachiCollar", .095f, .13f, .030f, brass, 2, PartRole.Trim);
            Add(d, "OdachiBlade", B.Sword, 4, steel, AlongSword(d, .12f, -.036f, .70f, -.030f, 1.08f, .020f, 1.25f, .085f, 1.23f, .095f, 1.05f, .068f, .70f, .040f, .12f, .034f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "OdachiEdge", B.Sword, 4, hone, AlongSword(d, .12f, -.036f, .70f, -.030f, 1.08f, .020f, 1.25f, .085f, 1.06f, .036f, .70f, -.014f, .12f, -.020f), 2, PartRole.Trim, swordLayer: true);

            // the short one, tied shut in his belt
            a.Piece("ShortSheath", B.Hips, Slot.BackPlates + 1, Curve(836, 384, 850, 376, 962, 452, 954, 464), soot, Stroke(Lemon, 5, 858, 382, 854, 392, 850, 400));
            a.Piece("ShortGrip", B.Hips, Slot.FrontPlates + 4, Curve(800, 360, 808, 352, 842, 378, 836, 388), soot, Stroke(iron, 7, 836, 372, 840, 382, 836, 392));
            return d;
        }
    }
}
