using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The figure under the sprites: ridged cap, three courses of tiles down the back, three claws to a hand.</summary>
    public sealed class OrderStalkerPartSet : IPartSet
    {
        public string Id => OrderStalker.Id;
        static readonly Tone Cloth = Paint("0E0F12", "212227", "464A52");
        static readonly Tone Tile = Paint("15161A", "3A3F48", "5C636E");
        static readonly Tone Iron = Paint("26282D", "70757C", "A0A5AB");
        static readonly Color Bone = Ink("E5DDC9");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("EAVES STALKER", .84f, Iron.lit, Bone, Cloth, Iron);
            a.Figure();
            a.Piece("Lowest tiles", B.Chest, Slot.BackPlates, V(856,330, 1010,352, 1000,388, 972,378, 950,400, 922,384, 896,402, 862,384), Tile,
                Stroke(Bone, 5, 866,384, 930,383, 1000,386));
            a.Piece("Middle tiles", B.Chest, Slot.BackPlates + 1, V(852,278, 992,296, 990,336, 958,326, 936,346, 906,330, 880,348, 856,330), Tile,
                Stroke(Bone, 5, 858,330, 920,329, 988,334));
            a.Piece("Jerkin", B.Chest, Slot.Torso, Curve(820,246, 866,226, 922,252, 916,398, 828,396), Cloth,
                Stroke(Iron.mid, 8, 826,312, 872,330, 918,310), Stroke(Bone, 7, 826,384, 868,393, 914,383));
            a.Piece("Upper tiles", B.Chest, Slot.TorsoTrim, V(836,222, 930,214, 976,248, 972,286, 940,274, 916,292, 886,274, 850,284), Tile,
                Stroke(Bone, 5, 850,280, 910,276, 970,282), Mark(Ink("F0C946"), V(838,250, 852,238, 866,250, 852,264)));
            a.Piece("Face", B.Head, Slot.Head, Curve(796,124, 862,100, 902,140, 886,214, 804,212), Paint("040508", "050608", "0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white, Path(798,164).LineTo(840,152).QuadTo(820,180, 798,164).Bind(), 1.6f, role: PartRole.Eye);
            a.Piece("Cap", B.Head, Slot.HeadTop, V(762,140, 792,92, 846,66, 904,86, 944,150, 900,140, 838,128), Tile,
                Stroke(Bone, 7, 766,138, 838,127, 938,146), Stroke(Iron.lit, 6, 790,96, 846,70, 902,88));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderStalker.Claw;
            for (int i = -1; i <= 1; i++)
            {
                float y = i * .05f;
                Add(d, "Claw", B.Sword, 4, Iron.lit, AlongSword(d, .04f,y - .014f, .2f,y * 1.2f - .02f, .35f,y * .6f, .2f,y * 1.2f + .014f, .04f,y + .014f), role: PartRole.Metal, swordLayer: true);
            }
            a.Piece("Near claws", B.HandN, Slot.NearHand + 1, V(884,462, 800,440, 736,470, 800,462, 720,492, 804,482, 742,522, 812,500, 890,490), Iron);
            return d;
        }
    }
}
