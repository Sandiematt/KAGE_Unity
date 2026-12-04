using UnityEngine;
using static Kage.SubBossDrawing;
using static Kage.OpponentKit;

namespace Kage
{
    /// <summary>Ledger leaves pasted to a dark haori, a swept-back knot and an iron brow band over the pale eye.</summary>
    public sealed class KasanePartSet : IPartSet
    {
        public static readonly Color Accent = Ink("B48AE6"), Eye = Ink("E0CCFF"), InkCloth = Ink("17141E");
        public string Id => Kasane.Id;

        public RigDef Build(CharacterDef c)
        {
            var silk = Paint("17141E", "302A39", "52485F");
            var iron = Paint("25252C", "464752", "9999A8");
            var paper = Paint("2E2B25", "4A463C", "6B6555");
            var hair = Paint("100E14", "231E2A", "45394D");
            var a = new SubBossDrawing("KASANE", 0.98f, Eye, Accent, silk, iron);
            a.Figure();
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
                Stroke(silk.lit, 10, 835,232, 831,288, 900,398),
                Stroke(Accent, 4, 819,237, 851,310, 888,351));
            a.Drape("CoatHem", B.Hips, Slot.FrontPlates, 881,407, SoftPresets.Cape,
                Path(811,393).QuadTo(865,413,931,386).QuadTo(940,481,973,523)
                .LineTo(913,546).LineTo(875,482).LineTo(876,553).LineTo(806,540)
                .QuadTo(831,477,811,393).Bind(), silk,
                Stroke(paper.lit, 5, 814,533, 844,551, 870,544));
            for (int i = 0; i < 3; i++)
            {
                int x = 825 + i * 28, y = 271 + i * 16;
                a.Piece("LedgerLeaf" + i, B.Chest, Slot.TorsoTrim, Curve(x,y, x+24,y-5, x+27,y+64, x+7,y+69), paper,
                    Stroke(paper.lit, 3, x+4,y+7, x+14,y+5, x+21,y+4),
                    Stroke(silk.shade, 3, x+9,y+14, x+13,y+27, x+12,y+45),
                    Stroke(silk.shade, 2, x+16,y+18, x+18,y+29, x+18,y+39));
            }
            a.Piece("VioletObi", B.Hips, Slot.Belt, Curve(810,387, 868,400, 931,382, 935,405, 868,425, 812,411), silk,
                Stroke(Accent, 6, 815,402, 867,416, 932,393));
            return a.rig;
        }
    }
}
