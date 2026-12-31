using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The figure under the sprites: a deep cowl with a tail, a narrow habit, and a lamp that hangs from a crook.</summary>
    public sealed class OrderLampPartSet : IPartSet
    {
        public string Id => OrderLamp.Id;
        static readonly Tone Cloth = Paint("111115", "232328", "42444B");
        static readonly Tone Iron = Paint("17181C", "4A4E54", "6A6F76");
        static readonly Color Bone = Ink("CAC1AB"), Flame = Ink("FAC42E");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("LAMP CASTER", .92f, Iron.lit, Bone, Cloth, Iron);
            a.Figure();
            a.Piece("Habit", B.Hips, Slot.BackPlates, V(806,376, 930,376, 976,520, 1000,690, 770,690, 788,520), Cloth,
                Stroke(Bone, 9, 806,392, 868,400, 930,390), Stroke(Iron.mid, 7, 846,420, 838,560, 822,682), Stroke(Iron.mid, 7, 900,420, 918,560, 934,682));
            a.Piece("Mantle", B.Chest, Slot.Torso, V(800,226, 926,222, 966,300, 984,372, 948,358, 930,384, 900,362, 868,390, 842,362, 806,384, 788,350, 784,296), Cloth,
                Stroke(Iron.lit, 7, 802,240, 862,254, 924,238));
            a.Piece("Cowl tail", B.Chest, Slot.BackPlates + 1, Curve(908,110, 968,136, 996,206, 1002,300, 994,364, 968,364, 970,290, 954,214, 906,172), Cloth,
                Mark(Bone, V(966,356, 1000,356, 996,386, 970,386)));
            a.Piece("Face", B.Head, Slot.Head, Curve(796,134, 852,108, 896,140, 890,210, 804,208), Paint("040508", "050608", "0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white, Path(798,164).LineTo(842,154).QuadTo(820,181, 798,164).Bind(), 1.6f, role: PartRole.Eye);
            a.Piece("Cowl", B.Head, Slot.HeadTop, Curve(776,110, 800,74, 866,54, 936,82, 962,142, 938,214, 884,236, 856,214, 866,150, 830,122), Cloth, Stroke(Bone, 7, 780,112, 832,122, 864,152));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderLamp.Pole;
            float l = OrderLamp.Pole;
            Add(d, "Pole", B.Sword, 4, Cloth.mid, AlongSword(d, -l,-.022f, l - .1f,-.022f, l - .1f,.022f, -l,.022f), swordLayer: true);
            Add(d, "Iron foot", B.Sword, 4, Iron.lit, AlongSword(d, -l - .06f,0, -l + .02f,-.04f, -l + .13f,-.036f, -l + .13f,.036f, -l + .02f,.04f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Curl", B.Sword, 4, Iron.lit, AlongSword(d, l - .14f,-.03f, l + .06f,-.03f, l + .2f,-.14f, l + .2f,-.3f, l + .1f,-.38f, l + .06f,-.33f, l + .13f,-.27f, l + .13f,-.17f, l + .03f,-.03f + .08f,
                l - .14f,.03f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Lamp", B.Sword, 4, Iron.mid, AlongSword(d, l + .1f,-.52f, l + .05f,-.36f, l - .3f,-.38f, l - .36f,-.5f, l - .3f,-.63f, l + .05f,-.66f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Flame", B.Sword, 4, Flame, AlongSword(d, l - .02f,-.51f, l - .14f,-.45f, l - .26f,-.46f, l - .28f,-.52f, l - .24f,-.58f, l - .13f,-.57f), 2, PartRole.Metal, false, swordLayer: true);
            return d;
        }
    }
}
