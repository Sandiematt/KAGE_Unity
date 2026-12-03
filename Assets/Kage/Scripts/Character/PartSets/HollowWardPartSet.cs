using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using H = Kage.HollowPalette;

namespace Kage
{
    /// <summary>
    /// The Hollow Ward's look (SAN-159): the Hollows' memory of a door that stays shut. The broadest of the road Hollows: a square-shouldered
    /// mantle over a wrapped chest, a flat plank mask with one violet crack down it under a deep hood, paper seals (shide) hanging from a
    /// rope sash and one long torn tail behind. Drawn in code on Kage's skeleton like <see cref="HollowFlickerPartSet"/>, in the shared
    /// <see cref="HollowPalette"/>; the staff in its hands is the spear family's visual (<see cref="SpearVisual"/>).
    /// </summary>
    public sealed class HollowWardPartSet : IPartSet
    {
        public string Id => HollowWard.Id;

        static readonly Tone Cloak = new(H.ClothFar, H.Cloth, H.ClothLit);
        static readonly Tone Binding = new(H.WrapDark, H.Wrap, H.Mask);
        static readonly Tone Plank = new(H.MaskDark, H.Mask, H.MaskLit);
        static readonly Tone Paper = new(H.Steel, H.MaskLit, H.Eye);

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("HOLLOW WARD", 0.86f, H.Rim, H.VioletDeep, Cloak, Binding);
            a.Figure();
            a.Piece("Chest_Plates", B.Chest, Slot.Torso,
                Path(806, 226).QuadTo(850, 206, 905, 224).CubicTo(950, 240, 962, 288, 946, 326)
                    .QuadTo(930, 366, 940, 412).QuadTo(878, 436, 818, 410)
                    .QuadTo(830, 360, 806, 322).QuadTo(782, 270, 806, 226).Bind(), Binding,
                Mark(Cloak.mid, Path(800, 262).LineTo(940, 258).LineTo(936, 290).LineTo(806, 296).Bind()),
                Mark(Cloak.mid, Path(808, 322).LineTo(944, 318).LineTo(938, 350).LineTo(818, 354).Bind()),
                Stroke(H.Violet, 4, 833, 378, 878, 372, 928, 344));
            a.Piece("Mantle_Plate", B.Chest, Slot.FrontPlates,
                Path(786, 232).QuadTo(840, 196, 910, 214).QuadTo(962, 232, 972, 280)
                    .QuadTo(930, 262, 872, 268).QuadTo(822, 274, 786, 300).QuadTo(770, 266, 786, 232).Bind(), Cloak,
                Mark(Cloak.lit, Path(796, 238).QuadTo(850, 208, 906, 224).QuadTo(850, 232, 800, 262).Bind()),
                Mark(H.Violet, Path(790, 296).QuadTo(830, 276, 876, 276).QuadTo(832, 292, 794, 312).Bind()));
            a.Piece("Rope_Sash", B.Hips, Slot.FrontPlates,
                Path(814, 380).QuadTo(868, 404, 928, 378).LineTo(930, 410).QuadTo(868, 436, 810, 412).Bind(), Binding,
                Mark(Binding.lit, Path(822, 392).QuadTo(868, 412, 920, 392).QuadTo(870, 420, 822, 402).Bind()));
            for (int i = 0; i < 3; i++)
            {
                float x = 830 + i * 38;
                a.Drape("Shide_" + (i + 1), B.Hips, Slot.FrontPlates, x, 414, SoftPresets.Strip,
                    Path(x - 11, 410).LineTo(x + 11, 410).LineTo(x + 14, 472 + i * 10).LineTo(x + 2, 462 + i * 10)
                        .LineTo(x - 4, 480 + i * 10).LineTo(x - 13, 466 + i * 10).Bind(), Paper,
                    Mark(H.Violet, Path(x - 3, 420).LineTo(x + 3, 420).LineTo(x + 4, 450).LineTo(x - 4, 450).Bind()));
            }
            a.Drape("Tail_Long", B.Hips, Slot.BackPlates, 916, 407, SoftPresets.Haori,
                Path(861, 389).QuadTo(913, 398, 936, 381).CubicTo(940, 492, 986, 614, 1084, 690)
                    .QuadTo(1030, 676, 988, 640).QuadTo(1010, 700, 1006, 732)
                    .CubicTo(924, 664, 896, 548, 875, 474).Bind(), Cloak,
                Mark(H.Violet, Path(950, 566).QuadTo(968, 596, 988, 620).LineTo(972, 612)
                    .QuadTo(990, 644, 1002, 660).QuadTo(970, 636, 950, 566).Bind()));

            a.Piece("Hood", B.Head, Slot.Head,
                Path(746, 168).CubicTo(752, 118, 812, 86, 868, 98)
                    .CubicTo(930, 112, 942, 188, 908, 226).QuadTo(884, 240, 880, 258)
                    .QuadTo(852, 230, 812, 226).QuadTo(770, 218, 752, 196).QuadTo(744, 184, 746, 168).Bind(), Cloak,
                Mark(Cloak.lit, Path(756, 160).CubicTo(772, 122, 820, 98, 862, 108)
                    .QuadTo(822, 114, 790, 140).QuadTo(772, 156, 756, 160).Bind()));
            a.Piece("Face", B.Head, Slot.HeadTop,
                Path(796, 152).QuadTo(840, 140, 870, 152).QuadTo(878, 190, 864, 220)
                    .QuadTo(836, 232, 806, 222).QuadTo(790, 190, 796, 152).Bind(),
                new Tone(H.FaceDark, H.Face, H.MaskDark));
            a.Piece("Door_Mask", B.Head, Slot.Face,
                Path(794, 150).LineTo(872, 148).QuadTo(880, 186, 868, 224).LineTo(800, 226).QuadTo(786, 188, 794, 150).Bind(), Plank,
                Mark(H.Violet, Path(836, 150).LineTo(842, 150).LineTo(838, 176).LineTo(846, 200).LineTo(836, 226).LineTo(832, 226).LineTo(836, 198).LineTo(830, 174).Bind()),
                Mark(Plank.shade, Path(800, 168).LineTo(870, 166).LineTo(870, 172).LineTo(800, 174).Bind()));
            Add(a.rig, "Eye", B.Head, Slot.Face, H.Eye,
                Path(846, 180).QuadTo(858, 174, 870, 176).QuadTo(858, 186, 846, 186).Bind(),
                2, PartRole.Eye, false, glow: 2.6f);
            return a.rig;
        }
    }
}
