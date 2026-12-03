using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using H = Kage.HollowPalette;

namespace Kage
{
    /// <summary>
    /// The Hollow Mimic's look (SAN-159): the Hollows' memory of Kage's own throw, so it wears his shape badly. The slimmest of the road
    /// Hollows: a hood with two fox-ear points like Kage's, a half mask split by a violet crack, a pale wound-scarf that streams behind it,
    /// a bandolier of echo kunai across the chest and one long torn tail. Drawn in code on Kage's skeleton like <see cref="HollowFlickerPartSet"/>,
    /// in the shared <see cref="HollowPalette"/>; the twin blades in its hands are the twin family's visual (<see cref="TwinVisual"/>).
    /// </summary>
    public sealed class HollowMimicPartSet : IPartSet
    {
        public string Id => HollowMimic.Id;

        static readonly Tone Silk = new(H.ClothFar, H.Cloth, H.ClothLit);
        static readonly Tone Binding = new(H.WrapDark, H.Wrap, H.Mask);
        static readonly Tone Mask = new(H.MaskDark, H.Mask, H.MaskLit);
        static readonly Tone Blade = new(H.SteelDark, H.Steel, H.Eye);

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("HOLLOW MIMIC", 0.76f, H.Rim, H.VioletDeep, Silk, Binding);
            a.Figure();
            a.Piece("Chest_Cross", B.Chest, Slot.Torso,
                Path(819, 233).QuadTo(856, 214, 897, 232).CubicTo(934, 250, 940, 284, 926, 322)
                    .QuadTo(912, 360, 924, 404).QuadTo(870, 426, 819, 402)
                    .QuadTo(830, 354, 812, 320).QuadTo(790, 268, 819, 233).Bind(), Silk,
                Mark(Silk.lit, Path(824, 244).QuadTo(860, 226, 892, 240).QuadTo(850, 256, 822, 290).Bind()),
                Stroke(H.Violet, 4, 826, 372, 872, 366, 918, 338));
            a.Piece("Kunai_Bandolier", B.Chest, Slot.FrontPlates,
                Path(808, 252).LineTo(836, 240).LineTo(934, 372).LineTo(906, 388).Bind(), Binding,
                Mark(Blade.mid, Path(846, 276).LineTo(856, 270).LineTo(866, 292).LineTo(856, 296).Bind()),
                Mark(Blade.mid, Path(868, 306).LineTo(878, 300).LineTo(888, 322).LineTo(878, 326).Bind()),
                Mark(Blade.mid, Path(890, 336).LineTo(900, 330).LineTo(910, 352).LineTo(900, 356).Bind()));
            a.Piece("Sash", B.Hips, Slot.FrontPlates,
                Path(816, 381).QuadTo(868, 405, 925, 380).QuadTo(920, 440, 876, 466)
                    .QuadTo(838, 488, 812, 520).QuadTo(826, 462, 816, 381).Bind(), Silk,
                Mark(Silk.lit, Path(821, 400).QuadTo(869, 424, 913, 396).QuadTo(879, 434, 824, 414).Bind()));
            a.Drape("Tatter_Long", B.Hips, Slot.BackPlates, 916, 407, SoftPresets.Haori,
                Path(861, 389).QuadTo(913, 398, 934, 381).CubicTo(928, 488, 962, 604, 1062, 670)
                    .QuadTo(1016, 664, 976, 628).QuadTo(1008, 680, 1010, 712)
                    .CubicTo(930, 648, 896, 540, 875, 474).Bind(), Silk,
                Mark(H.Violet, Path(940, 560).QuadTo(958, 590, 976, 612).LineTo(962, 606)
                    .QuadTo(978, 636, 988, 650).QuadTo(960, 628, 940, 560).Bind()));

            a.Drape("Scarf_Far", B.Neck, 0, 872, 220, SoftPresets.Strip,
                Path(864, 208).CubicTo(930, 196, 976, 250, 1062, 236)
                    .QuadTo(1026, 270, 986, 262).CubicTo(932, 258, 900, 244, 866, 240).Bind(), Binding);
            a.Drape("Scarf_Near", B.Neck, Slot.Neck, 876, 224, SoftPresets.Strip,
                Path(862, 214).CubicTo(934, 206, 990, 268, 1092, 250)
                    .QuadTo(1050, 288, 998, 280).CubicTo(942, 276, 912, 252, 868, 246).Bind(), Mask,
                Mark(H.Violet, Path(940, 232).LineTo(1000, 258).LineTo(1060, 252).LineTo(1000, 266).LineTo(936, 244).Bind()));
            a.Piece("Ear_Far", B.Head, 0,
                Path(826, 120).LineTo(838, 62).LineTo(872, 108).QuadTo(850, 112, 826, 120).Bind(), Silk);
            a.Piece("Ear_Near", B.Head, Slot.Neck,
                Path(786, 140).LineTo(780, 78).LineTo(826, 116).QuadTo(806, 124, 786, 140).Bind(), Silk,
                Mark(H.Violet, Path(790, 128).LineTo(786, 96).LineTo(810, 118).Bind()));
            a.Piece("Hood", B.Head, Slot.Head,
                Path(750, 152).CubicTo(770, 118, 810, 98, 858, 104)
                    .CubicTo(918, 112, 922, 182, 898, 214).QuadTo(878, 228, 874, 248)
                    .QuadTo(860, 220, 833, 214).QuadTo(852, 182, 836, 156)
                    .QuadTo(814, 140, 784, 152).QuadTo(766, 158, 750, 152).Bind(), Silk,
                Mark(Silk.lit, Path(760, 150).CubicTo(790, 130, 826, 106, 858, 114).QuadTo(828, 112, 800, 134).QuadTo(782, 148, 760, 150).Bind()));
            a.Piece("Face", B.Head, Slot.HeadTop,
                Path(807, 145).QuadTo(840, 134, 858, 160).QuadTo(872, 195, 847, 217)
                    .QuadTo(831, 236, 814, 225).QuadTo(811, 211, 800, 208)
                    .QuadTo(793, 204, 783, 203).QuadTo(800, 187, 800, 167).Bind(),
                new Tone(H.FaceDark, H.Face, H.MaskDark));
            a.Piece("Half_Mask", B.Head, Slot.Face,
                Path(792, 164).QuadTo(826, 148, 860, 150).QuadTo(868, 172, 854, 196)
                    .QuadTo(822, 190, 794, 198).QuadTo(786, 180, 792, 164).Bind(), Mask,
                Mark(H.Violet, Path(836, 152).LineTo(830, 166).LineTo(838, 172).LineTo(826, 190).LineTo(832, 174).LineTo(826, 168).Bind()));
            Add(a.rig, "Eye", B.Head, Slot.Face, H.Eye,
                Path(800, 174).QuadTo(814, 169, 830, 166).QuadTo(817, 178, 801, 179).Bind(),
                2, PartRole.Eye, false, glow: 2.6f);
            return a.rig;
        }
    }
}
