using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using O = Kage.OrderPalette;

namespace Kage
{
    /// <summary>The Order's dagger courier wears a close veil, a short riding coat and two sheaths crossed behind the hip.</summary>
    public sealed class OrderRunnerPartSet : IPartSet
    {
        public string Id => OrderRunner.Id;

        static readonly Tone Serge = new(O.ClothFar, O.Cloth, Ink("485B68"));
        static readonly Tone Steel = new(O.Lacquer, O.LacquerLit, O.SilverMid);
        static readonly Tone Cord = new(Ink("39252D"), O.Lacing, Ink("BD605D"));

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("ORDER RUNNER", 0.82f, O.Rim, O.Lacing, Serge, Steel);
            a.Figure();
            a.Piece("Sheath_Far", B.Hips, Slot.BackPlates,
                Capsule(941, 401, 988, 474, 10, 7), Steel);
            a.Piece("Sheath_Near", B.Hips, Slot.BackPlates + 1,
                Capsule(997, 391, 925, 479, 10, 7), Steel,
                Stroke(O.Silver, 5, 988, 391, 994, 398, 1001, 401));

            a.Piece("Hara", B.Chest, Slot.Torso,
                Path(830, 237).QuadTo(857, 214, 892, 226).CubicTo(926, 237, 946, 266, 936, 310)
                    .QuadTo(920, 358, 927, 396).QuadTo(877, 426, 817, 403)
                    .QuadTo(826, 361, 814, 321).QuadTo(793, 265, 830, 237).Bind(), Steel,
                Mark(Serge.lit, Path(823, 245).QuadTo(867, 296, 924, 359)
                    .LineTo(921, 375).QuadTo(874, 308, 817, 255).Bind()),
                Stroke(O.Silver, 3.5f, 821, 248, 865, 294, 887, 325),
                Mark(O.Lacing, Path(828, 347).QuadTo(844, 355, 861, 355)
                    .QuadTo(848, 361, 830, 357).Bind()));
            a.Piece("PatrolSkirt", B.Hips, Slot.FrontPlates,
                Path(815, 387).QuadTo(862, 408, 924, 382).QuadTo(919, 451, 950, 501)
                    .QuadTo(914, 499, 888, 477).QuadTo(862, 510, 808, 531)
                    .QuadTo(831, 466, 815, 387).Bind(), Serge,
                Mark(Serge.lit, Path(837, 420).QuadTo(850, 466, 819, 513)
                    .QuadTo(862, 470, 837, 420).Bind()));
            a.Drape("Sash_Tail", B.Hips, Slot.BackPlates, 920, 403, SoftPresets.Strip,
                Path(903, 394).CubicTo(958, 387, 963, 456, 1028, 470)
                    .QuadTo(993, 484, 961, 458).QuadTo(936, 435, 909, 415).Bind(), Cord);
            a.Piece("Obi", B.Hips, Slot.Belt,
                Path(817, 380).QuadTo(868, 405, 927, 378).LineTo(925, 402)
                    .QuadTo(869, 428, 816, 404).Bind(), Cord);

            a.Drape("Tail_Far", B.Head, 0, 891, 161, SoftPresets.Strip,
                Path(879, 152).CubicTo(923, 145, 949, 197, 998, 197)
                    .QuadTo(953, 219, 921, 183).QuadTo(905, 169, 879, 172).Bind(), Serge);
            a.Drape("Tail_Near", B.Head, Slot.Neck, 893, 150, SoftPresets.Strip,
                Path(882, 139).CubicTo(931, 127, 963, 166, 1031, 145)
                    .QuadTo(982, 184, 941, 168).QuadTo(910, 153, 885, 161).Bind(), Serge);
            a.Piece("Hood_Peak", B.Head, Slot.Head,
                Path(776, 144).CubicTo(803, 119, 828, 100, 864, 107)
                    .CubicTo(914, 111, 926, 159, 900, 204).QuadTo(883, 220, 876, 236)
                    .QuadTo(851, 226, 830, 201).QuadTo(848, 173, 831, 152)
                    .QuadTo(810, 140, 776, 144).Bind(), Serge,
                Mark(Serge.lit, Path(786, 139).QuadTo(829, 105, 867, 115)
                    .QuadTo(833, 116, 813, 134).Bind()));
            a.Piece("Face", B.Head, Slot.HeadTop,
                Path(805, 150).QuadTo(837, 143, 854, 165).QuadTo(860, 185, 848, 203)
                    .QuadTo(824, 218, 803, 202).QuadTo(797, 196, 785, 195)
                    .QuadTo(800, 181, 799, 168).Bind(), new Tone(O.SkinShade, O.Skin, Ink("C6B6A2")),
                Mark(O.Lacquer, Path(801, 164).QuadTo(817, 165, 836, 153)
                    .QuadTo(826, 168, 805, 171).Bind()));
            Add(a.rig, "Eye", B.Head, Slot.Face, O.Eye,
                Path(804, 171).QuadTo(812, 170, 824, 165).QuadTo(817, 174, 805, 175).Bind(),
                1, PartRole.Eye, false);
            a.Piece("Veil", B.Head, Slot.Face,
                Path(785, 191).QuadTo(817, 194, 856, 168).QuadTo(868, 187, 875, 210)
                    .QuadTo(858, 235, 828, 239).QuadTo(805, 232, 798, 214)
                    .QuadTo(786, 203, 785, 191).Bind(), Serge,
                Mark(Serge.lit, Path(794, 196).QuadTo(825, 199, 850, 179)
                    .QuadTo(830, 204, 802, 204).Bind()));
            return a.rig;
        }
    }
}
