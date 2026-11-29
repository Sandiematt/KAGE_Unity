using System.Collections.Generic;
using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using O = Kage.OrderPalette;

namespace Kage
{
    /// <summary>The Order's rank-and-file cutter, with a white fox menpō, slate armour and a split patrol coat.</summary>
    public sealed class OrderFootmanPartSet : IPartSet
    {
        public string Id => OrderFootman.Id;

        static readonly Tone Cloth = new(O.ClothDeep, O.Cloth, Ink("536476"));
        static readonly Tone Armour = new(O.Lacquer, O.LacquerLit, Ink("71818E"));
        static readonly Tone Cord = new(Ink("402129"), O.Lacing, Ink("BE6462"));
        static readonly Tone Porcelain = new(O.MaskShade, O.Mask, Ink("F6F2E7"));

        public RigDef Build(CharacterDef c)
        {
            var figure = new SubBossDrawing("ORDER FOOTMAN", 0.96f, O.Rim, O.Lacing, Cloth, Armour);
            figure.Figure();
            Coat(figure);
            ArmourAndSash(figure);
            FoxMask(figure);
            Sword(figure.rig);
            return figure.rig;
        }

        static void Coat(SubBossDrawing a)
        {
            // The back panel fans away from the legs. The nearer panel rolls inward as the knee rises.
            a.Drape("BackSkirt", B.Hips, Slot.BackPlates, 910, 406, SoftPresets.Haori,
                Path(870,391).QuadTo(911,393,934,406).CubicTo(948,471,953,526,1026,562)
                    .QuadTo(989,565,964,546).QuadTo(981,575,1002,587)
                    .CubicTo(926,574,884,530,870,452).Bind(), Cloth,
                Mark(Cloth.lit, Path(922,429).CubicTo(940,479,945,524,992,550)
                    .QuadTo(944,535,922,469).Bind()));
            a.Drape("SplitCoat", B.Hips, Slot.FrontPlates, 852,411, SoftPresets.Tails,
                Path(819,393).QuadTo(863,410,920,393).CubicTo(914,462,921,517,947,556)
                    .QuadTo(912,551,887,522).CubicTo(872,557,846,594,806,609)
                    .CubicTo(834,550,807,500,814,451).Bind(), Cloth,
                Mark(Cloth.shade, Path(839,425).QuadTo(856,483,832,561)
                    .CubicTo(865,515,858,463,839,425).Bind()),
                Mark(Cloth.lit, Path(892,431).QuadTo(886,481,925,538)
                    .QuadTo(888,510,882,477).Bind()),
                Stroke(O.SilverMid, 4, 816,595, 862,563, 886,510));
            a.Piece("Saya", B.Hips, Slot.BackPlates + 1,
                Path(899,421).QuadTo(979,489,1061,535).QuadTo(1076,544,1062,549)
                    .QuadTo(982,516,888,439).Bind(), Armour,
                Stroke(O.Silver, 5, 1044,530, 1053,536, 1061,537));
        }

        static void ArmourAndSash(SubBossDrawing a)
        {
            a.Piece("Do", B.Chest, Slot.Torso,
                Path(842,226).QuadTo(882,214,917,240).QuadTo(948,267,940,304)
                    .CubicTo(932,339,915,361,923,399).QuadTo(865,428,817,397)
                    .QuadTo(829,366,813,322).QuadTo(798,270,842,226).Bind(), Armour,
                Mark(Armour.shade, Path(920,262).QuadTo(923,313,877,349)
                    .QuadTo(909,339,919,323).QuadTo(908,366,920,391).QuadTo(904,350,931,292).Bind()),
                Stroke(O.SilverDark, 5, 819,321, 858,349, 914,316),
                Stroke(O.SilverDark, 5, 825,348, 861,370, 911,340),
                Stroke(O.Lacing, 5, 829,319, 830,337, 844,348));
            a.Piece("Cowl", B.Chest, Slot.TorsoTrim,
                Path(833,216).QuadTo(866,236,889,215).QuadTo(916,221,923,247)
                    .QuadTo(886,259,851,298).QuadTo(829,278,811,268).QuadTo(816,238,833,216).Bind(), Cloth,
                Mark(Cloth.lit, Path(819,256).QuadTo(856,273,902,237)
                    .QuadTo(881,260,850,276).Bind()));
            a.Piece("Obi", B.Hips, Slot.Belt,
                Path(816,382).QuadTo(869,403,925,378).LineTo(925,405)
                    .QuadTo(869,433,815,409).Bind(), Cord,
                Stroke(Cord.lit, 4, 823,398, 863,414, 915,393));
            a.Piece("ArmN_Sode", B.ArmNU, Slot.NearArm + 1,
                Path(873,257).QuadTo(885,226,918,231).CubicTo(953,236,951,275,971,299)
                    .QuadTo(961,322,926,334).QuadTo(921,311,895,302).QuadTo(866,294,873,257).Bind(), Armour,
                Stroke(Armour.lit, 4, 879,254, 893,228, 921,241),
                Stroke(O.SilverMid, 4, 894,292, 925,314, 961,296),
                Mark(O.Silver, Ellipse(912,270,13,14,-18)),
                Mark(Armour.mid, Ellipse(912,270,9,10,-18)),
                Stroke(O.Silver, 4, 900,267, 911,270, 924,273));
        }

        static void FoxMask(SubBossDrawing a)
        {
            a.Drape("Hood_Tail", B.Head, 0, 889,168, SoftPresets.Strip,
                Path(880,147).CubicTo(929,139,921,205,958,211).QuadTo(982,217,999,198)
                    .CubicTo(974,254,931,237,911,203).QuadTo(899,182,878,179).Bind(), Cord,
                Mark(Cord.lit, Path(903,159).CubicTo(928,171,928,222,964,223)
                    .QuadTo(933,231,918,193).Bind()));
            a.Piece("Hood", B.Head, Slot.Head,
                Path(805,166).CubicTo(805,123,841,104,871,115).QuadTo(908,121,914,160)
                    .QuadTo(911,203,926,224).QuadTo(907,226,889,210)
                    .QuadTo(884,229,869,240).QuadTo(856,222,828,219).QuadTo(807,197,805,166).Bind(), Cloth,
                Mark(Cloth.lit, Path(867,122).QuadTo(901,126,901,168)
                    .QuadTo(893,147,880,142).Bind()));
            a.Piece("Ear_Far", B.Head, Slot.HeadTop,
                Path(849,137).QuadTo(872,105,886,65).QuadTo(899,100,890,143)
                    .QuadTo(875,150,849,137).Bind(), Armour);
            a.Piece("Mask", B.Head, Slot.Face,
                Path(803,151).QuadTo(811,136,817,127).QuadTo(822,98,813,65)
                    .QuadTo(846,83,855,120).QuadTo(880,125,887,148)
                    .CubicTo(892,177,869,194,847,201).QuadTo(834,222,815,224)
                    .QuadTo(789,222,769,204).QuadTo(790,196,797,179).QuadTo(802,169,803,151).Bind(), Porcelain,
                Mark(Armour.mid, Path(824,82).QuadTo(843,99,848,123).LineTo(830,132)
                    .QuadTo(833,107,824,82).Bind()),
                Mark(O.MaskShade, Path(884,151).QuadTo(880,181,841,192)
                    .QuadTo(823,218,796,213).QuadTo(820,232,841,207).QuadTo(879,194,884,151).Bind()),
                Mark(Cord.mid, Path(875,141).QuadTo(863,159,846,162)
                    .QuadTo(864,163,873,156).QuadTo(866,174,846,181).QuadTo(877,177,875,141).Bind()),
                Mark(O.Lacquer, Path(769,204).QuadTo(777,198,782,200)
                    .QuadTo(781,208,777,210).Bind()),
                Mark(O.Lacquer, Path(802,155).QuadTo(821,159,842,145)
                    .QuadTo(831,170,810,174).QuadTo(805,167,802,155).Bind()));
            Add(a.rig, "Eye", B.Head, Slot.Face, O.Eye,
                Path(812,163).QuadTo(822,161,831,156).QuadTo(823,167,814,168).Bind(),
                2, PartRole.Eye, false, glow: 1.7f);
        }

        // ---------------------------------------------------------------------------------------------- the cutter blade
        static void Sword(RigDef d)
        {
            // a straight blade lying on the hit line (guard (0.08, 0) to tip (0.80, 0.03)): drawn and hit line agree
            float Yc(float x) => 0.03f * (x - 0.08f) / 0.72f;
            var top = new List<float>();
            var bottom = new List<float>();
            const int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(0.07f, 0.76f, i / (float)n);
                top.Add(x); top.Add(Yc(x) + 0.0165f);
                bottom.Insert(0, Yc(x) - 0.0165f);
                bottom.Insert(0, x);
            }
            var blade = new List<float>(top) { 0.805f, 0.03f };
            blade.AddRange(bottom);
            Color rimDark = KMath.Hex("#050608");
            void S(string name, int sub, Color c, PartRole role, Vector2[] pts, bool rim = false, float glow = 1f)
            {
                var p = Add(d, name, B.Sword, 4, c, pts, sub, role, rim, rimDark, glow, true);
                p.rimGrow = 0.003f;
            }
            S("Blade", 0, O.Steel, PartRole.Metal, AlongSword(d, blade.ToArray()), true);
            S("Blade_Fuller", 1, Shade(O.Steel, 0.58f), PartRole.Metal, AlongSword(d, 0.12f, Yc(0.12f), 0.70f, Yc(0.70f), 0.70f, Yc(0.70f) + 0.006f, 0.12f, Yc(0.12f) + 0.006f));
            S("Blade_Edge", 1, Color.white, PartRole.Metal, AlongSword(d, 0.10f, Yc(0.10f) - 0.0165f, 0.74f, Yc(0.74f) - 0.0165f, 0.74f, Yc(0.74f) - 0.011f, 0.10f, Yc(0.10f) - 0.011f), false, 1.5f);
            S("Tsuka", 0, O.Lacquer, PartRole.Body, AlongSword(d, -0.17f, -0.014f, 0.03f, -0.014f, 0.03f, 0.014f, -0.17f, 0.014f), true);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.14f + i * 0.04f;
                S("Tsuka_Wrap" + i, 1, O.SilverDark, PartRole.Trim, AlongSword(d, x - 0.014f, 0f, x, -0.011f, x + 0.014f, 0f, x, 0.011f));
            }
            S("Kashira", 1, O.SilverMid, PartRole.Metal, AlongSword(d, -0.188f, -0.016f, -0.168f, -0.016f, -0.168f, 0.016f, -0.188f, 0.016f));
            // a square-cut tsuba
            S("Tsuba", 2, O.SilverMid, PartRole.Metal, AlongSword(d, 0.03f, -0.04f, 0.056f, -0.044f, 0.056f, 0.044f, 0.03f, 0.04f), true);
            S("Habaki", 2, O.Silver, PartRole.Metal, AlongSword(d, 0.056f, -0.017f, 0.076f, -0.016f, 0.076f, 0.016f, 0.056f, 0.017f));
        }
    }
}
