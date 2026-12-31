using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The gameplay skeleton and the stage drawing shared with the toll officer.</summary>
    public sealed class OrderGuardPartSet : IPartSet
    {
        public string Id => OrderGuard.Id;
        static readonly Tone Coat = Paint("101115", "1E2023", "43474A");
        static readonly Tone Iron = Paint("141619", "43474A", "717677");
        static readonly Color Bone = Ink("DBD4C0");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("FORTRESS GUARD", .94f, Iron.lit, Bone, Coat, Iron);
            a.Figure();
            a.Drape("Back skirt", B.Hips, Slot.BackPlates, 913, 408, SoftPresets.Haori,
                Path(863,390).LineTo(927,392).QuadTo(944,534,1036,685)
                    .LineTo(930,659).LineTo(862,459).Bind(), Coat,
                Stroke(Iron.lit, 5, 932,642, 968,655, 1021,665));
            a.Drape("Split coat", B.Hips, Slot.FrontPlates, 848, 402, SoftPresets.Tails,
                Path(815,393).LineTo(929,390).QuadTo(926,530,969,658)
                    .LineTo(908,639).LineTo(873,490).QuadTo(856,605,771,674)
                    .QuadTo(813,523,815,393).Bind(), Coat,
                Mark(Coat.lit, V(828,418, 849,443, 821,577, 795,625)),
                Stroke(Iron.lit, 5, 779,650, 828,615, 855,551));
            a.Piece("Cuirass", B.Chest, Slot.Torso, Curve(814,254, 852,220, 922,242,
                940,297, 921,392, 818,395, 804,313), Iron,
                Stroke(Coat.shade, 9, 808,315, 862,344, 931,317),
                Stroke(Coat.shade, 9, 816,361, 862,383, 925,355));
            a.Piece("Collar", B.Chest, Slot.TorsoTrim,
                Curve(806,220, 856,228, 909,209, 927,246, 861,272, 805,253), Coat,
                Stroke(Bone, 7, 807,236, 862,262, 921,227));
            a.Piece("Belt", B.Hips, Slot.Belt, V(813,382, 927,379, 927,410, 815,415), Coat,
                Stroke(Bone, 5, 814,388, 869,397, 926,384));
            a.Piece("Lantern hook", B.Hips, Slot.BeltTrim,
                Path(916,394).LineTo(933,394).LineTo(959,476).QuadTo(984,506,991,462)
                    .QuadTo(1007,516,950,495).LineTo(916,394).Bind(), Iron,
                Stroke(Bone, 6, 926,402, 961,524, 987,482));
            a.Piece("Veil", B.Head, Slot.Head, Curve(797,137, 844,111, 904,137,
                899,200, 850,224, 810,211, 793,176), Paint("050608","060709","0B0E12"),
                Stroke(Iron.lit, 5, 878,145, 881,198, 839,216));
            a.Glow("Eye", B.Head, Slot.Face, Color.white,
                Path(799,168).LineTo(841,154).QuadTo(820,180,799,168).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Iron hat", B.Head, Slot.HeadTop,
                V(704,149, 768,133, 783,104, 918,100, 932,127, 993,139, 992,152, 704,161), Iron,
                Mark(Coat.shade, V(769,135, 781,115, 924,113, 932,128)),
                Stroke(Bone, 5, 705,152, 855,142, 992,144),
                Mark(Ink("E8C766"), V(832,125, 845,111, 858,124, 846,137)));

            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderGuard.Edge;
            Add(d, "Sabre", B.Sword, 4, Bone, AlongSword(d, .08f,-.024f, .60f,-.024f, .66f,.018f,
                .08f,.018f), role: PartRole.Metal, swordLayer: true);
            Add(d, "Edge", B.Sword, 4, Color.white, AlongSword(d, .08f,-.024f, .60f,-.024f,
                .66f,.018f, .59f,-.013f, .08f,-.013f), 1, PartRole.Metal, false, swordLayer: true);
            Add(d, "Grip", B.Sword, 4, Coat.mid, AlongSword(d, -.18f,-.021f, .07f,-.021f,
                .07f,.021f, -.18f,.021f), swordLayer: true);
            Add(d, "Guard", B.Sword, 4, Iron.lit, AlongSword(d, .05f,-.073f, .08f,-.073f,
                .08f,.073f, .05f,.073f), 2, PartRole.Metal, swordLayer: true);
            return d;
        }
    }
}
