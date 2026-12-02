using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Roadside civilians in wrapped work coats. The lap, sleeve and leggings overlap their
    /// neighbouring bones so the cloth reads continuously in both wounded poses and in dialogue portraits.</summary>
    public sealed class CheckpointNpcPartSet : IPartSet
    {
        readonly CheckpointNpcSpec _s;
        public string Id => _s.Id;
        public CheckpointNpcPartSet(CheckpointNpcSpec spec) => _s = spec;

        public RigDef Build(CharacterDef c)
        {
            var d = Skeleton(_s.Id.ToUpperInvariant());
            d.rimColor = _s.Rim;
            d.bodyColor = _s.Coat;
            d.scarf = d.softCoat = false;

            Limbs(d, false);
            Limbs(d, true);
            Coat(d);
            Face(d);
            Headgear(d);
            return d;
        }

        void Limbs(RigDef d, bool near)
        {
            string side = near ? "N" : "F";
            int arm = near ? Slot.NearArm : Slot.FarArm, leg = near ? Slot.NearLeg : Slot.FarLeg;
            float hip = near ? 848 : 905, knee = near ? 835 : 955;
            float shoulder = near ? 905 : 862, elbow = near ? 926 : 822, wrist = near ? 914 : 797;
            float shoulderY = near ? 268 : 272, elbowY = near ? 375 : 385, wristY = near ? 442 : 455;
            Color cloth = near ? _s.Coat : Color.Lerp(_s.Coat, _s.CoatDeep, .62f);
            Color skin = near ? _s.Skin : Shade(_s.Skin, .80f);
            Color trousers = near ? _s.Trousers : Shade(_s.Trousers, .80f);

            Add(d, "Trouser" + side, near ? B.LegNU : B.LegFU, leg, trousers,
                Capsule(hip, 544, knee, 680, 35, 23, 9), rim: false);
            Add(d, "Legging" + side, near ? B.LegNL : B.LegFL, leg + 1, trousers,
                Capsule(knee, 678, knee, 765, 23, 14, 3), rim: false);
            var foot = new Frame(new Vector2(knee, 763), Vector2.right, Vector2.up);
            AddMulti(d, "Sandal" + side, near ? B.FootN : B.FootF, near ? Slot.NearFoot : Slot.FarFoot, new()
            {
                Mark(trousers, new Outline(foot).MoveTo(-14, -8).QuadTo(0, -17, 14, -6)
                    .QuadTo(22, 18, 15, 45).QuadTo(-7, 52, -55, 48).QuadTo(-66, 43, -57, 36)
                    .CubicTo(-40, 28, -20, 27, -14, -8).Bind()),
                Mark(Shade(_s.Trim, .70f), new Outline(foot).MoveTo(-55, 41).QuadTo(-20, 45, 16, 38)
                    .QuadTo(20, 45, 13, 48).QuadTo(-26, 54, -57, 47).Bind())
            });

            var sleeve = Frame.Along(shoulder, shoulderY, elbow, elbowY, 1);
            AddMulti(d, "Sleeve" + side, near ? B.ArmNU : B.ArmFU, arm, new()
            {
                Mark(cloth, new Outline(sleeve).MoveTo(-.20f, 8).QuadTo(-.26f, 32, .12f, 33)
                    .CubicTo(.52f, 28, .77f, 32, 1.08f, 27).QuadTo(1.21f, 6, 1.08f, -20)
                    .QuadTo(.75f, -34, .26f, -33).QuadTo(-.20f, -36, -.20f, 8).Bind()),
                Mark(Color.Lerp(cloth, _s.CoatDeep, .58f), new Outline(sleeve).MoveTo(.27f, -25)
                    .QuadTo(.77f, -25, 1.05f, -13).QuadTo(.66f, -15, .27f, -25).Bind())
            });
            Add(d, "Forearm" + side, near ? B.ArmNL : B.ArmFL, arm + 1, skin,
                Capsule(elbow, elbowY, wrist, wristY, 17, 11, 2), rim: false);
            var hand = new Frame(new Vector2(wrist, wristY), Vector2.right, Vector2.up);
            Add(d, "Hand" + side, near ? B.HandN : B.HandF, near ? Slot.NearHand : Slot.FarArm + 2, skin,
                new Outline(hand).MoveTo(-10, -5).QuadTo(-20, 5, -25, 20).QuadTo(-28, 28, -21, 28)
                    .LineTo(-13, 17).QuadTo(-15, 34, -24, 42).QuadTo(-18, 48, -6, 37)
                    .QuadTo(6, 27, 11, 10).QuadTo(15, -9, -10, -5).Bind(), rim: false);
        }

        void Coat(RigDef d)
        {
            AddMulti(d, "Coat", B.Chest, Slot.Torso, new()
            {
                Mark(_s.Coat, Path(832, 231).QuadTo(864, 208, 896, 222)
                    .CubicTo(948, 239, 954, 277, 938, 323).QuadTo(924, 362, 938, 423)
                    .QuadTo(873, 459, 814, 424).QuadTo(826, 368, 811, 320)
                    .QuadTo(795, 265, 832, 231).Bind()),
                Mark(_s.Under, Path(833, 230).QuadTo(852, 240, 872, 230).LineTo(848, 282).Bind()),
                Mark(_s.CoatDeep, Path(893, 227).QuadTo(866, 266, 821, 310)
                    .QuadTo(854, 266, 874, 231).Bind())
            });
            // A single wrap from the waist down over both thighs; the fold turns towards the hem.
            AddMulti(d, "Coat_Lap", B.Hips, Slot.FrontPlates, new()
            {
                Mark(_s.Coat, Path(819, 385).QuadTo(867, 401, 931, 382)
                    .CubicTo(930, 460, 956, 545, 970, 609).QuadTo(938, 610, 915, 594)
                    .CubicTo(884, 618, 841, 646, 801, 650).QuadTo(818, 578, 810, 508)
                    .QuadTo(803, 447, 819, 385).Bind()),
                Mark(_s.CoatDeep, Path(918, 440).CubicTo(915, 515, 868, 596, 814, 633)
                    .QuadTo(856, 616, 903, 573).QuadTo(932, 523, 918, 440).Bind()),
                Mark(Color.Lerp(_s.Coat, _s.Trim, .35f), Path(827, 470).QuadTo(833, 547, 814, 610)
                    .QuadTo(844, 538, 827, 470).Bind()),
                Mark(Color.Lerp(_s.CoatDeep, _s.Trim, .40f), Path(817, 389).QuadTo(876, 405, 930, 383)
                    .LineTo(931, 398).QuadTo(874, 420, 815, 403).Bind())
            });
            if (_s.Headgear == NpcHeadgear.Shawl)
            {
                bool archivist = _s.Id == CheckpointNpc.Archivist;
                Add(d, "ShoulderShawl", B.Chest, Slot.TorsoTrim, _s.Trim,
                    Path(837, 225).QuadTo(871, 214, 899, 223).QuadTo(931, 237, 944, 280)
                        .QuadTo(911, 278, 871, archivist ? 336 : 303)
                        .QuadTo(843, 289, 808, 272).QuadTo(816, 242, 837, 225).Bind(), rim: false);
            }
            // A single muted stain and a tapering cut keep the wound legible below the folded arm.
            AddMulti(d, "Wound_Chest", B.Chest, Slot.TorsoTrim, new()
            {
                Mark(Color.Lerp(_s.CoatDeep, Ink("742F38"), .72f), Path(862, 332).QuadTo(877, 311, 913, 296)
                    .QuadTo(902, 316, 906, 334).QuadTo(885, 337, 868, 357)
                    .QuadTo(872, 341, 855, 346).Bind()),
                Mark(Ink("903D40"), Path(854, 341).QuadTo(883, 315, 917, 299)
                    .QuadTo(890, 320, 854, 341).Bind())
            }, 2, role: PartRole.Detail);
        }

        void Face(RigDef d)
        {
            var shade = Shade(_s.Skin, .78f);
            Add(d, "Neck", B.Neck, Slot.Neck, shade, Capsule(850, 202, 856, 235, 16, 22), rim: false);
            AddMulti(d, "Head", B.Head, Slot.Head, new()
            {
                Mark(_s.Skin, Path(809, 156).CubicTo(809, 120, 855, 107, 882, 131)
                    .QuadTo(910, 161, 885, 194).QuadTo(874, 203, 855, 212)
                    .QuadTo(839, 225, 825, 220).QuadTo(819, 216, 819, 207)
                    .QuadTo(807, 204, 812, 194).QuadTo(795, 192, 798, 187)
                    .QuadTo(811, 173, 809, 156).Bind()),
                Mark(shade, Path(883, 156).QuadTo(890, 196, 849, 211)
                    .QuadTo(866, 193, 866, 167).Bind()),
                Mark(_s.Hair, Path(809, 161).QuadTo(817, 156, 834, 158)
                    .QuadTo(824, 159, 810, 165).Bind()),
                Mark(_s.CoatDeep, Path(811, 169).QuadTo(824, 174, 833, 165)
                    .QuadTo(825, 178, 811, 172).Bind())
            });
            Add(d, "Wound_Head", B.Head, Slot.Face, Ink("88423E"),
                Path(837, 151).QuadTo(842, 165, 835, 181).QuadTo(837, 168, 832, 156).Bind(),
                role: PartRole.Detail, rim: false);
        }

        void Headgear(RigDef d)
        {
            void Wear(string name, Color color, Outline shape, int sub = 1) =>
                Add(d, name, B.Head, Slot.HeadTop, color, shape.Bind(), sub, PartRole.Trim, false);

            Wear("Hair", _s.Hair, Path(801, 156).QuadTo(806, 112, 850, 107)
                .CubicTo(894, 103, 919, 139, 905, 178).QuadTo(901, 196, 878, 208)
                .QuadTo(886, 193, 874, 180).QuadTo(867, 164, 861, 151)
                .QuadTo(845, 138, 821, 152).LineTo(827, 143).QuadTo(814, 146, 801, 156), 0);
            switch (_s.Headgear)
            {
                case NpcHeadgear.Kasa:
                    Wear("Kasa", _s.Trim, Path(738, 155).QuadTo(790, 126, 846, 85)
                        .QuadTo(854, 79, 864, 87).QuadTo(920, 128, 974, 150)
                        .QuadTo(923, 157, 858, 141).QuadTo(794, 141, 738, 155));
                    Wear("Kasa_Shadow", _s.CoatDeep, Path(745, 153).QuadTo(853, 122, 967, 150)
                        .QuadTo(906, 149, 855, 140).QuadTo(796, 143, 745, 153), 2);
                    break;
                case NpcHeadgear.Shawl:
                    Wear("HeadScarf", _s.Trim, Path(797, 157).QuadTo(807, 108, 852, 100)
                        .CubicTo(903, 98, 919, 144, 910, 189).QuadTo(906, 214, 923, 233)
                        .QuadTo(882, 220, 873, 181).QuadTo(858, 126, 820, 146)
                        .QuadTo(809, 150, 797, 157));
                    break;
                case NpcHeadgear.Bandana:
                    Wear("Bandana_Tail", _s.Trim, Path(888, 140).QuadTo(920, 145, 925, 181)
                        .QuadTo(930, 204, 948, 212).QuadTo(918, 213, 908, 181).QuadTo(899, 157, 888, 155));
                    Wear("Bandana", _s.Under, Path(802, 144).QuadTo(846, 116, 901, 139)
                        .LineTo(899, 154).QuadTo(846, 134, 801, 157), 2);
                    break;
                case NpcHeadgear.Hood:
                    Wear("Hood", _s.Coat, Path(789, 153).QuadTo(805, 99, 853, 92)
                        .QuadTo(929, 94, 920, 172).QuadTo(913, 212, 934, 240)
                        .QuadTo(887, 231, 875, 185).QuadTo(865, 124, 821, 143).LineTo(789, 153));
                    Wear("DustMask", _s.Trim, Path(795, 185).QuadTo(823, 190, 855, 170)
                        .LineTo(868, 198).QuadTo(849, 226, 825, 227).QuadTo(799, 216, 795, 185), 2);
                    break;
                case NpcHeadgear.Topknot:
                    Add(d, "Bun", B.Head, Slot.HeadTop, _s.Hair, Oval(892, 120, 23, 18, -25), rim: false);
                    Wear("Pin", _s.Trim, Path(872, 122).QuadTo(891, 113, 916, 106)
                        .QuadTo(923, 104, 918, 111).LineTo(874, 127), 2);
                    break;
                default:
                    Wear("Stubble", _s.Hair, Path(813, 200).QuadTo(833, 215, 858, 198)
                        .QuadTo(844, 222, 829, 224).QuadTo(816, 220, 813, 200));
                    break;
            }
        }
    }
}
