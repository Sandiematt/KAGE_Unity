using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The figure under the sprites: hood, leather apron, and a frame with two kegs one over the other, higher than his head.</summary>
    public sealed class OrderPowderPartSet : IPartSet
    {
        public string Id => OrderPowder.Id;
        static readonly Tone Cloth = Paint("121215", "26262A", "38393E");
        static readonly Tone Stave = Paint("1E1B1C", "2F2A29", "423B37");
        static readonly Tone Iron = Paint("3B3E43", "767980", "A0A5AB");
        static readonly Tone Wood = Paint("3A322B", "625648", "7E705D");
        static readonly Color Bone = Ink("E2DAC5");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("POWDER BEARER", .95f, Iron.lit, Bone, Cloth, Iron);
            a.Figure();
            a.Piece("Frame", B.Chest, Slot.BackPlates, V(934,60, 950,60, 962,416, 1046,420, 1046,434, 944,432), Wood);
            Keg(a, "Lower keg", 252, Slot.BackPlates + 1);
            Keg(a, "Upper keg", 84, Slot.BackPlates + 1);
            a.Piece("Apron", B.Chest, Slot.Torso, Curve(800,250, 850,224, 926,246, 944,330, 926,404, 806,404, 786,330), Cloth,
                Stroke(Bone, 7, 790,344, 866,356, 940,344), Stroke(Iron.mid, 8, 812,260, 860,300, 924,404));
            a.Piece("Hood", B.Head, Slot.Head, Curve(798,136, 852,104, 904,134, 908,214, 852,232, 800,208), Paint("08080A", "17171A", "2A2B2F"),
                Stroke(Bone, 9, 800,140, 850,130, 902,140));
            a.Glow("Eye", B.Head, Slot.Face, Color.white, Path(798,166).LineTo(842,156).QuadTo(820,182, 798,166).Bind(), 1.6f, role: PartRole.Eye);
            a.Piece("Slow match", B.Head, Slot.Face + 1, V(806,196, 770,188, 752,170, 760,166, 778,180, 808,188), Paint("867A63", "D6CDB4", "E2DAC5"),
                Mark(Ink("F6C436"), V(744,172, 752,160, 764,166, 758,178)));
            return a.rig;
        }

        static void Keg(SubBossDrawing a, string name, float top, int slot) =>
            a.Piece(name, B.Chest, slot, V(962,top, 1046,top, 1062,top + 52, 1062,top + 104, 1046,top + 156, 962,top + 156, 946,top + 104, 946,top + 52), Stave,
                Stroke(Iron.lit, 9, 952,top + 30, 1004,top + 33, 1056,top + 30), Stroke(Iron.lit, 9, 952,top + 126, 1004,top + 129, 1056,top + 126),
                Mark(Bone, V(1004,top + 54, 1024,top + 84, 1004,top + 104, 984,top + 84)));
    }
}
