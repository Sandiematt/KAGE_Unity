using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using H = Kage.HollowPalette;

namespace Kage
{
    /// <summary>A twin-dagger echo in a beaked hood. The luminous fracture crosses its visor and reappears in the torn hem.</summary>
    public sealed class HollowFlickerPartSet : IPartSet
    {
        public string Id => HollowFlicker.Id;

        static readonly Tone Silk = new(H.ClothFar, H.Cloth, H.ClothLit);
        static readonly Tone Binding = new(H.WrapDark, H.Wrap, H.Mask);
        static readonly Tone Visor = new(H.MaskDark, H.Mask, H.MaskLit);

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("HOLLOW FLICKER", 0.79f, H.Rim, H.VioletDeep, Silk, Binding);
            a.Figure();
            a.Piece("Chest_Wraps", B.Chest, Slot.Torso,
                Path(819, 233).QuadTo(856, 212, 897, 230).CubicTo(938, 249, 946, 283, 931, 321)
                    .QuadTo(915, 362, 928, 408).QuadTo(870, 432, 819, 404)
                    .QuadTo(832, 354, 811, 319).QuadTo(784, 267, 819, 233).Bind(), Binding,
                Mark(Silk.mid, Path(803, 265).QuadTo(850, 289, 924, 259).QuadTo(895, 289, 827, 302).Bind()),
                Mark(Silk.mid, Path(815, 314).QuadTo(876, 336, 924, 309).QuadTo(886, 345, 825, 352).Bind()),
                Stroke(H.Mask, 4, 833, 373, 875, 367, 914, 339));
            a.Drape("Tatter_Long", B.Hips, Slot.BackPlates, 916, 407, SoftPresets.Haori,
                Path(861, 389).QuadTo(913, 398, 934, 381).CubicTo(932, 492, 972, 614, 1074, 678)
                    .QuadTo(1025, 669, 984, 632).QuadTo(1019, 686, 1022, 718)
                    .CubicTo(936, 653, 900, 541, 875, 474).Bind(), Silk,
                Mark(H.Violet, Path(944, 566).QuadTo(962, 595, 982, 617).LineTo(968, 610)
                    .QuadTo(984, 641, 996, 656).QuadTo(965, 632, 944, 566).Bind()));
            a.Piece("Sash", B.Hips, Slot.FrontPlates,
                Path(816, 381).QuadTo(868, 405, 925, 380).QuadTo(924, 451, 883, 477)
                    .QuadTo(842, 503, 809, 548).QuadTo(828, 477, 816, 381).Bind(), Silk,
                Mark(Silk.lit, Path(821, 400).QuadTo(869, 424, 913, 396)
                    .QuadTo(879, 434, 824, 414).Bind()));

            a.Drape("Tail_Far", B.Head, 0, 888, 150, SoftPresets.Strip,
                Path(876, 140).CubicTo(939, 125, 965, 185, 1038, 180)
                    .QuadTo(1006, 207, 970, 193).CubicTo(928, 180, 914, 158, 879, 164).Bind(), Binding);
            a.Drape("Tail_Near", B.Head, Slot.Neck, 890, 146, SoftPresets.Strip,
                Path(874, 132).CubicTo(942, 103, 989, 163, 1088, 134)
                    .QuadTo(1046, 176, 998, 171).CubicTo(947, 169, 926, 144, 881, 161).Bind(), Silk);
            a.Piece("Hood", B.Head, Slot.Head,
                Path(748, 149).CubicTo(778, 131, 809, 91, 862, 101)
                    .CubicTo(925, 110, 922, 181, 897, 211).QuadTo(878, 227, 874, 248)
                    .QuadTo(860, 219, 833, 214).QuadTo(858, 176, 839, 152)
                    .QuadTo(818, 134, 784, 149).QuadTo(765, 154, 748, 149).Bind(), Silk,
                Mark(Silk.lit, Path(759, 147).CubicTo(790, 133, 826, 98, 858, 111)
                    .QuadTo(831, 107, 802, 130).QuadTo(781, 146, 759, 147).Bind()));
            a.Piece("Face", B.Head, Slot.HeadTop,
                Path(807, 145).QuadTo(840, 134, 858, 160).QuadTo(872, 195, 847, 217)
                    .QuadTo(831, 236, 814, 225).QuadTo(811, 211, 800, 208)
                    .QuadTo(793, 204, 783, 203).QuadTo(800, 187, 800, 167).Bind(),
                new Tone(H.FaceDark, H.Face, H.MaskDark));
            a.Piece("Visor", B.Head, Slot.Face,
                Path(796, 163).QuadTo(826, 152, 857, 146).QuadTo(865, 164, 851, 178)
                    .QuadTo(820, 178, 795, 187).QuadTo(789, 174, 796, 163).Bind(), Visor,
                Mark(H.Violet, Path(844, 151).LineTo(838, 162).LineTo(844, 166)
                    .LineTo(832, 177).LineTo(837, 167).LineTo(832, 163).Bind()));
            Add(a.rig, "Eye", B.Head, Slot.Face, H.Eye,
                Path(798, 173).QuadTo(812, 168, 829, 165).QuadTo(816, 177, 799, 178).Bind(),
                2, PartRole.Eye, false, glow: 2.6f);
            return a.rig;
        }
    }
}
