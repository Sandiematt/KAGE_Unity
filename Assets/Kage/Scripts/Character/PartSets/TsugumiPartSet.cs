using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>A sweeping pale travelling coat, violet sash, dark bob and lacquer Hakobi-gasa with two memory vials.</summary>
    public sealed class TsugumiPartSet : IPartSet
    {
        public string Id => Tsugumi.Id;

        public RigDef Build(CharacterDef c)
        {
            var ash = Paint("413848", "AB9FAF", "E7DCE7");
            var wraps = Paint("17141D", "2D2834", "594D65");
            var leather = Paint("100D12", "241D28", "503D50");
            var accent = TsugumiPalette.Accent;
            var a = new SubBossDrawing("TSUGUMI", 0.86f, TsugumiPalette.Rim, accent, ash, wraps);
            a.Figure();
            var lining = Paint("24192F", "50335F", "9470AB");
            a.Drape("CourierCoatBack", B.Chest, Slot.Pelvis - 1, 916, 246, SoftPresets.Cape,
                Path(884,229).QuadTo(929,217,944,271).CubicTo(946,373,957,473,1037,569)
                    .QuadTo(1003,581,968,563).QuadTo(939,538,923,499).QuadTo(930,550,955,593)
                    .CubicTo(865,573,884,418,871,309).QuadTo(867,260,884,229).Bind(), ash,
                Mark(lining.mid, Path(925,358).CubicTo(931,459,958,526,1007,559).QuadTo(959,538,933,475).Bind()),
                Stroke(ash.lit,4,931,310,925,453,987,548));
            a.Drape("CourierSash", B.Chest, 0, 888,234, SoftPresets.Strip,
                Path(874,221).CubicTo(932,201,976,252,1023,240).QuadTo(1068,230,1092,205)
                    .CubicTo(1071,264,1014,282,974,264).QuadTo(923,241,884,246).Bind(), lining,
                Stroke(lining.lit,3,920,229,997,281,1075,227));
            a.Drape("CourierFrontHem", B.Hips, Slot.FrontPlates, 851,409, SoftPresets.Tails,
                Path(818,394).QuadTo(863,410,891,399).QuadTo(880,466,885,527)
                    .QuadTo(862,565,811,597).QuadTo(836,526,814,467).QuadTo(804,427,818,394).Bind(), ash,
                Mark(lining.mid, Path(822,470).QuadTo(843,533,822,577).QuadTo(850,549,858,526).Bind()),
                Stroke(ash.lit,4,828,423,850,482,833,546));
            a.Piece("CourierSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(888,247).QuadTo(916,231,937,261).QuadTo(943,307,955,333)
                    .QuadTo(939,351,910,348).QuadTo(886,316,880,282).QuadTo(877,261,888,247).Bind(), ash,
                Stroke(lining.lit,6,909,339,934,345,951,332));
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
                Stroke(ash.lit, 4, 844, 225, 876, 256, 824, 390),
                Stroke(wraps.lit, 3, 849, 234, 869, 266, 833, 378),
                Stroke(accent, 3, 850, 292, 841, 305, 829, 300),
                Stroke(accent, 2, 843, 302, 845, 310, 839, 319),
                Mark(accent, Oval(843, 302, 4, 3)));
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
                    .LineTo(876, 217).LineTo(869, 230).LineTo(853, 209).QuadTo(850, 172, 824, 156).Bind(), leather,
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
            var vialPositions = new[] { 742f, 934f }; // Two large accents; keep the face and hat silhouette clear.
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
