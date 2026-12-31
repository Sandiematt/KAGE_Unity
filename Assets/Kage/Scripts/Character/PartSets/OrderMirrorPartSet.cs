using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Bowl helmet, riding coat and the left-hand mirror.</summary>
    public sealed class OrderMirrorPartSet : IPartSet
    {
        public string Id => OrderMirror.Id;
        static readonly Tone Coat = Paint("0E0F12", "202126", "464A50");
        static readonly Tone Iron = Paint("15161A", "464A50", "6D7075");
        static readonly Color Bone = Ink("E5DDC9");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("MIRROR GUARD", .85f, Iron.lit, Bone, Coat, Iron);
            a.Figure();
            a.Piece("Riding coat", B.Hips, Slot.BackPlates,
                V(813,379, 927,378, 1063,596, 757,518), Coat,
                Stroke(Bone, 6, 764,507, 903,543, 1050,581),
                Mark(Iron.mid, V(860,398, 877,398, 888,530, 863,526)),
                Mark(Iron.mid, V(895,398, 908,398, 987,557, 965,552)));
            a.Piece("Cuirass", B.Chest, Slot.Torso, Curve(815,250, 863,224, 921,248, 918,394, 828,394), Coat,
                Stroke(Iron.mid, 11, 820,304, 873,329, 922,308), Stroke(Bone, 7, 826,382, 866,391, 915,381));
            a.Piece("Collar", B.Chest, Slot.TorsoTrim, Curve(805,221, 914,210, 912,248, 850,260, 801,240), Iron);
            a.Piece("Face", B.Head, Slot.Head, Curve(795,123, 863,99, 903,140, 887,216, 802,214),
                Paint("040508", "050608", "0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white,
                Path(798,161).LineTo(842,149).QuadTo(819,180,798,161).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Neck plates", B.Head, Slot.HeadTop, V(863,120, 917,119, 966,213, 884,210), Coat,
                Stroke(Iron.lit, 6, 883,182, 916,185, 953,184));
            a.Piece("Bowl helmet", B.Head, Slot.HeadTop, Curve(764,138, 787,71, 836,51, 904,57, 929,133), Coat,
                Stroke(Bone, 8, 770,128, 848,124, 925,128), Mark(Ink("F0C942"), V(801,123, 819,106, 836,123, 819,140)));
            var bronze = Paint("221811", "4D3023", "A36F49");
            a.Piece("Bronze rim", B.HandN, Slot.NearHand + 1,
                Curve(805,456, 838,365, 910,327, 981,365, 1014,456, 981,547, 910,585, 838,547), bronze);
            a.Piece("Polished face", B.HandN, Slot.NearHand + 2,
                Curve(828,456, 852,387, 910,356, 968,387, 992,456, 968,525, 910,556, 852,525),
                Paint("8E959D", "C7C2B6", "E5DDC9"), Stroke(Bone, 12, 850,437, 855,395, 903,382));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderMirror.Edge;
            Add(d, "Short sword", B.Sword, 4, Bone, AlongSword(d, .08f,-.03f, .63f,-.027f,
                .738f,0, .63f,.027f, .08f,.03f), role: PartRole.Metal, swordLayer: true);
            Add(d, "Fuller", B.Sword, 4, Iron.lit, AlongSword(d, .08f,0, .723f,0, .63f,.024f,
                .08f,.027f), 1, PartRole.Metal, false, swordLayer: true);
            Add(d, "Grip", B.Sword, 4, Coat.mid, AlongSword(d, -.15f,-.021f, .07f,-.021f,
                .07f,.021f, -.15f,.021f), swordLayer: true);
            Add(d, "Guard", B.Sword, 4, Iron.lit, AlongSword(d, .05f,-.085f, .08f,-.085f,
                .08f,.085f, .05f,.085f), 2, PartRole.Metal, swordLayer: true);
            return d;
        }
    }
}
