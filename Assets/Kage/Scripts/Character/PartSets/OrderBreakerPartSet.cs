using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Plank Splitter: the rope mane, the bare trunk and the crescent axe. "Cleaver_Blade" keeps the family from drawing a cleaver over it.</summary>
    public sealed class OrderBreakerPartSet : IPartSet
    {
        public string Id => OrderBreaker.Id;
        static readonly Tone Black = Paint("08090C", "17181B", "35363A");
        static readonly Tone Iron = Paint("141618", "4B4E54", "777B7E");
        static readonly Tone Skin = Paint("241D1B", "52453E", "705F54");
        static readonly Tone Rope = Paint("7E715A", "CEC3A6", "E4DBC3");
        static readonly Color Bone = Ink("DFD7C1");

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("ORDER BREAKER", .92f, Iron.lit, Bone, Skin, Black);
            a.Figure();
            a.Piece("Bare trunk", B.Chest, Slot.Torso, Curve(804,236, 862,212, 930,232, 946,300, 926,392, 818,394, 800,316), Skin,
                Stroke(Skin.shade, 7, 812,300, 846,316, 868,300), Stroke(Skin.shade, 6, 842,320, 846,352, 844,388));
            a.Piece("Rope belt", B.Hips, Slot.FrontPlates, V(814,384, 934,382, 938,408, 812,410), Rope, Stroke(Rope.shade, 5, 816,398, 872,404, 934,396));
            a.Piece("Broken plate", B.Chest, Slot.TorsoTrim, V(886,214, 946,232, 968,282, 950,304, 936,286, 922,306, 904,284, 890,296, 876,252), Black,
                Stroke(Bone, 6, 884,250, 922,262, 962,270), Mark(Ink("E8C766"), V(918,238, 930,250, 922,266, 910,254)));
            a.Piece("Veil", B.Head, Slot.Head, Curve(797,136, 853,109, 900,142, 896,205, 848,224, 804,205), Paint("040508","050608","0B0C10"));
            a.Glow("Eye", B.Head, Slot.Face, Color.white, Path(798,163).LineTo(843,154).QuadTo(821,181,798,163).Bind(), 1.7f, role: PartRole.Eye);
            a.Piece("Rope mane", B.Head, Slot.HeadTop, V(812,128, 836,98, 884,88, 936,106, 984,150, 1014,206, 992,216, 1000,248, 968,238, 958,262, 926,226, 902,196, 896,150, 858,122), Rope,
                Stroke(Rope.shade, 6, 846,104, 920,136, 1000,208), Stroke(Rope.shade, 6, 868,112, 922,168, 976,238), Stroke(Rope.shade, 6, 886,130, 912,180, 950,246));
            var d = a.rig;
            d.bladeTipLocal = d.bladeBaseLocal + KMath.Dir(d.bladeBindAngle) * OrderBreaker.Edge;
            Add(d, "Haft", B.Sword, 4, Black.mid, AlongSword(d, -.3f,-.03f, 1.3f,-.03f, 1.3f,.03f, -.3f,.03f), swordLayer: true);
            Add(d, "Grip rope", B.Sword, 4, Rope.mid, AlongSword(d, -.15f,-.036f, .55f,-.036f, .55f,.036f, -.15f,.036f), 1, PartRole.Trim, swordLayer: true);
            Add(d, "Cleaver_Blade", B.Sword, 4, Iron.mid, AlongSword(d, .9f,.05f, .84f,-.2f, .62f,-.4f, .84f,-.47f, 1.06f,-.5f, 1.3f,-.46f, 1.5f,-.38f, 1.22f,-.2f, 1.16f,.05f), 1, PartRole.Metal, swordLayer: true);
            Add(d, "Ground edge", B.Sword, 4, Bone, AlongSword(d, .62f,-.4f, .84f,-.47f, 1.06f,-.5f, 1.3f,-.46f, 1.5f,-.38f, 1.28f,-.41f, 1.06f,-.44f, .84f,-.41f), 2, PartRole.Metal, swordLayer: true);
            return d;
        }
    }
}
