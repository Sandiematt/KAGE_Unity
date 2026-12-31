using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The braid, the bone sleeves and the wide trousers over bare feet, for where the sheets are not loaded.</summary>
    public sealed class OrderDancerPartSet : IPartSet
    {
        public string Id => OrderDancer.Id;
        static readonly Tone Black = Paint("0D0E12", "222328", "484B53");
        static readonly Tone Linen = Paint("9E9580", "BEB59E", "E0D8C4");
        static readonly Tone Skin = Paint("2C231F", "5C4C43", "7C685B");
        static readonly Color Bone = Ink("E0D8C4");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("VOW DANCER", .85f, Black.lit, Bone, Black, Black);
            a.Figure();
            a.Piece("Vest", B.Chest, Slot.Torso, Curve(818,240, 862,216, 922,240, 926,320, 918,396, 826,396, 812,312), Black,
                Stroke(Bone, 6, 850,226, 872,300, 838,384));
            a.Piece("Sash", B.Hips, Slot.FrontPlates, V(818,384, 930,382, 934,416, 814,418), Paint("4A4E54", "60656C", "767A80"));
            a.Piece("Trousers", B.Hips, Slot.BackPlates, Curve(820,404, 930,404, 1010,560, 1016,676, 940,706, 880,590, 830,706, 762,678, 772,556), Black,
                Mark(Black.lit, V(846,430, 860,430, 824,660, 806,656)), Mark(Black.lit, V(910,430, 922,430, 968,650, 950,656)));
            a.Piece("Sleeve", B.ArmNL, Slot.NearHand + 1, Curve(904,344, 946,350, 964,420, 936,462, 896,452, 886,396), Linen, Stroke(Linen.shade, 6, 930,362, 942,420, 922,452));
            a.Piece("Face", B.Head, Slot.Head, Curve(795,123, 863,99, 903,140, 887,216, 802,214), Paint("040508", "050608", "0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white, Path(798,161).LineTo(842,149).QuadTo(819,180,798,161).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Drawn hair", B.Head, Slot.HeadTop, Curve(792,140, 806,90, 860,70, 912,92, 918,150, 880,130), Black, Stroke(Bone, 9, 792,138, 850,130, 914,140));
            a.Piece("Braid", B.Head, Slot.HeadTop, Curve(896,84, 944,88, 978,150, 986,240, 976,318, 952,316, 958,236, 944,152, 902,112), Black,
                Mark(Ink("F0C942"), V(904,84, 924,84, 926,108, 906,110)), Stroke(Bone, 8, 950,176, 964,178, 978,172), Stroke(Bone, 8, 960,250, 973,254, 986,250));
            a.Piece("Bare foot", B.FootN, Slot.NearHand, Curve(784,790, 818,776, 850,766, 862,800, 850,812, 790,812), Skin);
            return a.rig;
        }
    }
}
