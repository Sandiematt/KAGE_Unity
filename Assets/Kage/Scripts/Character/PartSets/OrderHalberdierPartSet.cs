using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Archive Pike. His hooked blade and long shaft share the spear family's grip.</summary>
    public sealed class OrderHalberdierPartSet : IPartSet
    {
        public string Id => OrderHalberdier.Id;
        static readonly Tone Black = Paint("08090C", "17181B", "35363A");
        static readonly Tone Iron = Paint("141618", "4B4E54", "777B7E");
        static readonly Color Bone = Ink("DFD7C1");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("ORDER HALBERDIER", .92f, Iron.lit, Bone, Black, Iron);
            a.Figure();
            a.Piece("Spine shield", B.Chest, Slot.BackPlates,
                V(907,211, 952,205, 1098,607, 1069,641, 933,384), Black,
                Stroke(Iron.lit, 9, 944,216, 1012,411, 1091,605),
                Stroke(Bone, 8, 1040,586, 1064,575, 1083,569));
            a.Piece("Split skirt", B.Hips, Slot.FrontPlates,
                V(821,390, 925,389, 986,685, 904,657, 871,492, 822,663, 746,694), Black,
                Mark(Iron.mid, V(826,402, 841,411, 783,668, 761,681)),
                Stroke(Iron.lit, 7, 754,670, 781,659, 824,643),
                Stroke(Iron.lit, 7, 903,638, 939,651, 982,663));
            a.Piece("Stacked iron", B.Chest, Slot.Torso, Curve(811,253, 852,220, 921,238,
                937,300, 921,394, 819,394, 805,316), Iron,
                Stroke(Black.shade, 12, 809,294, 866,317, 932,292),
                Stroke(Black.shade, 12, 815,344, 869,365, 928,343));
            a.Piece("Gorget", B.Chest, Slot.TorsoTrim, Curve(800,218, 917,205, 932,244,
                864,268, 800,251), Black, Stroke(Bone, 8, 805,236, 866,261, 924,226));
            a.Piece("Veil", B.Head, Slot.Head, Curve(797,136, 853,109, 900,142, 896,205,
                848,224, 804,205), Paint("040508","050608","0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white,
                Path(798,163).LineTo(843,154).QuadTo(821,181,798,163).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Raked fin", B.Head, Slot.HeadTop,
                V(770,149, 799,124, 802,92, 812,34, 838,-24, 880,-74, 946,-126, 930,-60, 922,14,
                    920,86, 906,117, 937,140), Black,
                Stroke(Bone, 7, 803,90, 813,34, 839,-23), Stroke(Bone, 7, 839,-23, 881,-72, 938,-118),
                Mark(Iron.mid, V(796,126, 810,95, 918,89, 900,119)),
                Stroke(Bone, 6, 773,147, 849,140, 931,138),
                Mark(Ink("E8C766"), V(834,121, 849,105, 862,120, 848,135)));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderHalberdier.Edge;
            Add(d, "Haft", B.Sword, 4, Black.mid, AlongSword(d, -.25f,-.024f, 1.82f,-.024f,
                1.82f,.024f, -.25f,.024f), swordLayer: true);
            Add(d, "Ferrule", B.Sword, 4, Bone, AlongSword(d, -.25f,-.04f, -.17f,-.04f,
                -.17f,.04f, -.25f,.04f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Hook and beard", B.Sword, 4, Iron.lit, AlongSword(d, 1.29f,-.28f,
                1.51f,-.13f, 1.55f,.1f, 1.30f,.23f, 1.6f,.17f, 1.74f,.04f, 1.76f,-.12f,
                1.87f,-.28f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Spike", B.Sword, 4, Bone, AlongSword(d, 1.71f,0, 1.83f,-.062f, 2.09f,0,
                1.83f,.062f), 2, PartRole.Metal, swordLayer: true);
            return d;
        }
    }
}
