using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>A light courier's silhouette in bind space: ash haori, satchel, bob and the flat Hakobi-gasa hung with memory vials.</summary>
    public sealed class TsugumiPartSet : IPartSet
    {
        public string Id => Tsugumi.Id;

        public RigDef Build(CharacterDef c)
        {
            var ash = new Tone(TsugumiPalette.AshDeep, TsugumiPalette.Ash, TsugumiPalette.AshLit);
            var wraps = Paint("17141D", "2D2834", "594D65");
            var leather = Paint("100D12", "241D28", "503D50");
            var accent = TsugumiPalette.Accent;
            var a = new SubBossDrawing("TSUGUMI", 0.86f, TsugumiPalette.Rim, accent, ash, wraps);
            a.Figure();
            a.rig.scarfBack = accent;
            a.Face(TsugumiPalette.Eye, 844, 175, 46, new HollowAnimeBody.Profile
            {
                nose = 0.68f, up = 0.09f, lip = 1.3f, chin = 0.74f, jaw = 0.84f, brow = 0.2f,
            });

            a.Drape("AshHaoriHem", B.Chest, Slot.Pelvis - 1, 908, 267, SoftPresets.Cape,
                Path(886, 245).QuadTo(927, 235, 935, 278).CubicTo(950, 352, 932, 432, 974, 496)
                    .QuadTo(948, 516, 911, 524).QuadTo(891, 485, 895, 425).QuadTo(909, 339, 886, 245).Bind(), ash,
                Stroke(ash.lit, 4, 924, 322, 911, 445, 950, 503));
            a.Piece("AshHaori", B.Chest, Slot.Torso,
                Path(835, 220).QuadTo(887, 211, 920, 244).QuadTo(937, 269, 921, 309)
                    .QuadTo(907, 352, 920, 401).QuadTo(872, 422, 817, 397)
                    .QuadTo(832, 363, 810, 309).QuadTo(796, 258, 835, 220).Bind(), ash,
                Mark(wraps.shade, Curve(834, 228, 870, 246, 860, 300, 835, 365, 818, 386, 818, 290)),
                Stroke(ash.lit, 8, 844, 225, 876, 256, 824, 390),
                Stroke(wraps.lit, 3, 849, 234, 869, 266, 833, 378),
                Stroke(accent, 3, 850, 292, 841, 305, 829, 300),
                Stroke(accent, 2, 843, 302, 845, 310, 839, 319),
                Mark(accent, Oval(843, 302, 4, 3)),
                Mark(wraps.lit, Oval(883, 289, 2, 1.5f)),
                Mark(wraps.lit, Oval(892, 322, 2, 1.5f)),
                Mark(wraps.lit, Oval(868, 362, 2, 1.5f)));
            a.Piece("SatchelStrap", B.Chest, Slot.TorsoTrim,
                Path(887, 223).LineTo(901, 229).QuadTo(879, 321, 833, 399)
                    .LineTo(822, 395).QuadTo(867, 312, 887, 223).Bind(), leather,
                Stroke(leather.lit, 2, 893, 230, 872, 321, 830, 396));
            a.Piece("CourierSatchel", B.Hips, Slot.Belt,
                Path(827, 388).QuadTo(850, 392, 876, 414).LineTo(866, 459)
                    .QuadTo(837, 465, 808, 444).QuadTo(811, 414, 827, 388).Bind(), leather,
                Stroke(leather.lit, 4, 824, 405, 839, 432, 874, 421),
                Mark(accent, Oval(846, 428, 4, 5)));

            a.Piece("CourierBob", B.Head, Slot.HeadTop - 1,
                Path(824, 140).QuadTo(856, 124, 881, 153).QuadTo(902, 184, 886, 226)
                    .LineTo(876, 217).LineTo(869, 230).LineTo(853, 209).QuadTo(850, 172, 824, 156).Bind(), ash,
                Stroke(wraps.lit, 4, 855, 144, 894, 166, 878, 211));
            var brim = Paint("0C0B0E", "19171D", "302C38");
            a.Piece("HakobiGasa", B.Head, Slot.HeadTop,
                Path(729, 149).QuadTo(791, 135, 837, 113).QuadTo(850, 111, 866, 123)
                    .QuadTo(916, 146, 952, 151).QuadTo(961, 156, 953, 161)
                    .QuadTo(847, 150, 738, 159).QuadTo(729, 158, 729, 149).Bind(), brim,
                Stroke(wraps.lit, 3, 735, 153, 842, 144, 953, 157),
                Stroke(ash.shade, 2, 845, 116, 801, 138, 762, 148),
                Stroke(ash.shade, 2, 845, 116, 833, 135, 811, 146),
                Stroke(ash.shade, 2, 850, 117, 871, 134, 888, 147),
                Stroke(ash.shade, 2, 854, 118, 896, 139, 931, 150));
            var cord = Paint("43394C", "A89AB6", "CDC2D8");
            a.Piece("ChinCord", B.Head, Slot.Face + 1,
                Band(2.5f, QuadXy(Frame.Ref, 866, 153, 866, 214, 828, 218)), cord);

            var glass = Paint("2E2445", "615384", "C9B4FF");
            var vialPositions = new[] { 742f, 772f, 934f };      // the front two clear of her eye under the brim
            for (int i = 0; i < vialPositions.Length; i++)
            {
                float x = vialPositions[i], y = 155f + i * 2f;
                a.Piece($"VialCord{i}", B.Head, Slot.HeadTop + 1,
                    Band(2f, QuadXy(Frame.Ref, x, y, x, y + 10f, x - 2f, y + 19f)), cord);
                a.Piece($"MemoryVial{i}", B.Head, Slot.HeadTop + 2,
                    Curve(x - 7f, y + 18f, x + 3f, y + 18f, x + 5f, y + 32f, x - 1f, y + 37f, x - 8f, y + 31f), glass,
                    Mark(accent, Oval(x - 1f, y + 30f, 3f, 4f)),
                    Mark(leather.lit, Oval(x - 2f, y + 19f, 4f, 2f)),
                    Stroke(TsugumiPalette.Eye, 2, x + 1f, y + 22f, x + 2f, y + 26f, x + 2f, y + 29f));
            }
            return a.rig;
        }
    }
}
