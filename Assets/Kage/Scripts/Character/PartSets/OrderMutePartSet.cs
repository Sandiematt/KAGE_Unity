using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Folded cap, wrapped mouth and split train over narrow greaves.</summary>
    public sealed class OrderMutePartSet : IPartSet
    {
        public string Id => OrderMute.Id;
        static readonly Tone Coat = Paint("0E0F12", "202126", "464A50");
        static readonly Tone Iron = Paint("15161A", "464A50", "6D7075");
        static readonly Color Bone = Ink("E5DDC9");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("MUTE TWIN", .79f, Iron.lit, Bone, Coat, Iron);
            a.Figure();
            a.Piece("Split train", B.Hips, Slot.BackPlates,
                V(862,390, 926,395, 1088,669, 1058,726, 960,548, 1034,709, 994,672), Coat,
                Stroke(Bone, 6, 1029,674, 1053,672, 1082,666));
            a.Piece("Cuirass", B.Chest, Slot.Torso, Curve(815,250, 863,224, 921,248, 918,394, 828,394), Coat,
                Stroke(Iron.mid, 11, 820,304, 873,329, 922,308), Stroke(Bone, 7, 826,382, 866,391, 915,381));
            a.Piece("Collar", B.Chest, Slot.TorsoTrim, Curve(805,221, 914,210, 912,248, 850,260, 801,240), Iron);
            a.Piece("Face", B.Head, Slot.Head, Curve(795,123, 863,99, 903,140, 887,216, 802,214),
                Paint("040508", "050608", "0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white,
                Path(798,161).LineTo(842,149).QuadTo(819,180,798,161).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Vow", B.Head, Slot.Face, Curve(789,174, 896,169, 889,210, 802,218),
                Paint("6D7075", "D1CAB9", "E5DDC9"), Stroke(Iron.mid, 4, 794,195, 848,187, 895,188));
            a.Piece("Court cap", B.Head, Slot.HeadTop, V(782,141, 799,93, 836,17, 950,9, 915,85, 910,137), Coat,
                Stroke(Iron.lit, 7, 790,127, 853,121, 912,126), Mark(Iron.mid, V(804,93, 839,22, 859,23, 822,90)));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderMute.Edge;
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
