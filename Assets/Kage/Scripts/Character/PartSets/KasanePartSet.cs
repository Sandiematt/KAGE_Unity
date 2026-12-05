using UnityEngine;
using static Kage.SubBossDrawing;
using static Kage.OpponentKit;

namespace Kage
{
    /// <summary>The Ledger Warden: a broad ivory mantle over an aubergine robe, with one flowing ledger stole.</summary>
    public sealed class KasanePartSet : IPartSet
    {
        public static readonly Color Accent = Ink("B48AE6"), Eye = Ink("E0CCFF"), InkCloth = Ink("17141E");
        public string Id => Kasane.Id;

        public RigDef Build(CharacterDef c)
        {
            var silk = Paint("211B2B", "49354F", "806382");
            var iron = Paint("20232D", "434958", "8C98AC");
            var paper = Paint("635868", "C4B8B3", "F4E6CF");
            var hair = Paint("100E14", "231E2A", "45394D");
            var a = new SubBossDrawing("KASANE", 1.10f, Eye, Accent, silk, iron);
            a.Figure();
            a.Drape("WardenMantle", B.Chest, Slot.Pelvis - 1, 925,243, SoftPresets.Cape,
                Path(868,216).CubicTo(914,198,970,232,978,290).QuadTo(967,404,1036,527)
                    .QuadTo(1005,562,952,576).CubicTo(914,527,924,455,899,401)
                    .QuadTo(870,317,868,216).Bind(), paper,
                Mark(silk.mid,Path(961,322).QuadTo(960,431,1016,524).QuadTo(986,545,960,548)
                    .QuadTo(941,469,935,417).Bind()),
                Stroke(paper.lit,5,949,260,941,390,1003,508));
            a.Piece("MantleShoulder", B.ArmNU, Slot.NearArm + 1,
                Path(884,245).QuadTo(927,215,951,255).QuadTo(963,285,964,324)
                    .QuadTo(932,341,900,321).QuadTo(879,284,884,245).Bind(), paper,
                Stroke(paper.lit,5,902,249,938,237,950,282),
                Stroke(iron.mid,4,905,316,930,330,959,316));
            a.Face(Eye, 844, 175, 50, HollowAnimeBody.Profile.Gaunt);
            a.Piece("TiedHair", B.Head, Slot.HeadTop,
                Path(789,153).QuadTo(798,98,857,114).QuadTo(896,113,901,158)
                .LineTo(934,152).QuadTo(928,172,911,176).LineTo(944,188)
                .QuadTo(911,208,884,178).QuadTo(866,137,824,151).Bind(), hair,
                Stroke(hair.lit, 4, 813,136, 856,112, 888,150));
            a.Piece("Hachigane", B.Head, Slot.HeadTop + 1, Curve(791,150, 840,138, 893,148, 896,159, 838,153, 790,165), iron,
                Stroke(Accent, 3, 795,161, 836,146, 888,156));
            a.Piece("LedgerHaori", B.Chest, Slot.Torso,
                Path(828,226).QuadTo(870,210,926,237).QuadTo(950,278,931,352)
                .LineTo(948,418).QuadTo(886,438,803,416).QuadTo(831,356,800,298)
                .QuadTo(789,257,828,226).Bind(), silk,
                Stroke(silk.lit, 5, 835,232, 831,288, 900,398),
                Stroke(Accent, 4, 819,237, 851,310, 888,351));
            a.Piece("MantleCollar", B.Chest, Slot.TorsoTrim,
                Path(838,219).QuadTo(863,238,882,218).QuadTo(931,222,954,257)
                    .QuadTo(910,257,876,283).QuadTo(837,308,796,300)
                    .QuadTo(803,251,838,219).Bind(), paper,
                Stroke(paper.lit,5,809,286,830,257,841,230),
                Stroke(silk.mid,4,801,293,833,302,869,279),
                Mark(iron.shade,Oval(870,268,9,8)), Mark(Accent,Oval(870,267,5,5)));
            a.Drape("CoatHem", B.Hips, Slot.FrontPlates, 881,407, SoftPresets.Cape,
                Path(811,393).QuadTo(865,413,931,386).CubicTo(931,465,956,526,985,590)
                    .QuadTo(932,606,902,569).QuadTo(886,537,875,482).QuadTo(871,553,812,619)
                    .QuadTo(829,544,806,476).QuadTo(797,426,811,393).Bind(), silk,
                Stroke(paper.mid,3,815,601,850,551,865,490),
                Mark(silk.shade,Path(904,425).QuadTo(901,529,961,580).QuadTo(923,565,909,537).Bind()));
            a.Drape("LedgerStole", B.Chest, Slot.FrontPlates + 1, 835,232, SoftPresets.Tails,
                Path(825,222).QuadTo(842,224,855,241).QuadTo(845,320,859,390)
                    .CubicTo(878,473,852,532,808,558).QuadTo(804,544,796,530).QuadTo(850,477,829,388)
                    .QuadTo(813,305,825,222).Bind(), paper,
                Stroke(paper.lit,3,831,245,825,320,841,385),
                Stroke(silk.shade,3,835,279,840,288,833,303),
                Stroke(silk.shade,3,833,315,845,325,835,339),
                Stroke(silk.mid,4,813,519,821,527,830,528),
                Stroke(silk.mid,3,807,526,815,535,824,536),
                Mark(Accent,Oval(842,366,6,9)));
            a.Piece("VioletObi", B.Hips, Slot.Belt, Curve(810,387, 868,400, 931,382, 935,405, 868,425, 812,411), silk,
                Stroke(Accent, 6, 815,402, 867,416, 932,393));
            return a.rig;
        }
    }
}
