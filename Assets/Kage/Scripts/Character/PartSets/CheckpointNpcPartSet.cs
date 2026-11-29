using System.Collections.Generic;
using UnityEngine;
using static Kage.OpponentKit;

namespace Kage
{
    /// <summary>
    /// Procedural vector part set for an optional checkpoint NPC (<see cref="CheckpointNpcSpec"/>), drawn on Kage's 20-bone skeleton with
    /// distinct headgear (straw kasa, shawl, bandage-bandana, hood, topknot, bare) and weathered civilian clothing, cut and bloodied by the
    /// Order's footmen (<see cref="BuildWounds"/>).
    /// </summary>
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
            d.scarf = false;
            d.softCoat = false;

            Color coatFar = Shade(_s.Coat, 0.72f);
            Color skinShade = Shade(_s.Skin, 0.78f);
            Color trousersFar = Shade(_s.Trousers, 0.72f);
            Color wrap = Color.Lerp(_s.Under, _s.CoatDeep, 0.28f);

            // far arm
            Add(d, "ArmF_Sleeve", B.ArmFU, Slot.FarArm, coatFar, Tube(862, 272, 826, 380, 68, 60));
            Add(d, "ArmF_Fore", B.ArmFL, Slot.FarArm + 1, skinShade, Tube(824, 382, 798, 450, 32, 28));
            Add(d, "HandF", B.HandF, Slot.FarArm + 2, skinShade, V(780, 448, 810, 450, 814, 474, 802, 490, 782, 486, 774, 468));

            // far leg & pelvis
            Add(d, "LegF_Trouser", B.LegFU, Slot.FarLeg, trousersFar, V(860, 536, 952, 536, 994, 612, 1006, 690, 930, 696, 902, 642, 870, 592));
            Add(d, "LegF_Wrap", B.LegFL, Slot.FarLeg + 1, Shade(wrap, 0.75f), Tube(955, 672, 957, 760, 58, 48));
            Add(d, "FootF", B.FootF, Slot.FarFoot, skinShade, V(934, 752, 978, 752, 986, 788, 990, 808, 906, 808, 902, 798, 916, 788, 934, 780));
            Add(d, "FootF_Sandal", B.FootF, Slot.FarFoot, Shade(_s.Trim, 0.55f), V(900, 804, 994, 804, 994, 818, 904, 818), 1, PartRole.Detail, false);
            Add(d, "Pelvis", B.Hips, Slot.Pelvis, _s.Trousers, V(812, 392, 952, 392, 946, 566, 816, 566), 0, PartRole.Body, false);

            // torso
            var coat = V(832, 226, 872, 214, 910, 220, 934, 240, 948, 268, 952, 310, 954, 355, 956, 428, 880, 432, 806, 428, 806, 360, 810, 322, 818, 290, 824, 260);
            var torsoPolys = new List<(Vector2[], Color)>
            {
                Poly(coat, _s.Coat),
                Poly(V(826, 236, 852, 230, 876, 300, 860, 330, 842, 300), _s.Under),
                Poly(Band(9f, 850, 232, 880, 310, 872, 420), _s.CoatDeep),
                Poly(V(904, 286, 942, 282, 946, 322, 908, 326), Shade(_s.Coat, 1.18f)),
            };
            if (_s.Headgear == NpcHeadgear.Shawl)
                torsoPolys.Add(Poly(V(816, 224, 874, 210, 944, 238, 954, 296, 898, 318, 836, 300, 808, 268), _s.Trim));
            AddMulti(d, "Coat", B.Chest, Slot.Torso, torsoPolys, 0, coat);
            Add(d, "Belt", B.Chest, Slot.Belt, _s.Trim, Band(10f, 802, 398, 958, 404), 0, PartRole.Trim, false);
            Add(d, "Neck", B.Neck, Slot.Neck, skinShade, V(838, 196, 868, 196, 872, 240, 842, 240), 0, PartRole.Body, false);

            // near leg & coat tails
            Add(d, "LegN_Trouser", B.LegNU, Slot.NearLeg, _s.Trousers, V(798, 536, 892, 536, 896, 600, 890, 664, 880, 700, 794, 700, 778, 640, 786, 580));
            Add(d, "LegN_Wrap", B.LegNL, Slot.NearLeg + 1, wrap, Tube(835, 670, 836, 762, 62, 50));
            Add(d, "FootN", B.FootN, Slot.NearFoot, _s.Skin, V(814, 752, 858, 752, 862, 788, 866, 808, 776, 808, 770, 798, 788, 788, 812, 780));
            Add(d, "FootN_Sandal", B.FootN, Slot.NearFoot, _s.Trim, V(766, 804, 868, 804, 868, 818, 770, 818), 1, PartRole.Detail, false);
            AddSwinging(d, "Coat_Front", B.LegNU, Slot.FrontPlates, _s.Coat, V(800, 404, 884, 404, 886, 515, 878, 606, 848, 616, 822, 604, 796, 612, 790, 515), 842, 404, 0.3f, 0);
            AddSwinging(d, "Coat_Back", B.Hips, Slot.BackPlates, _s.CoatDeep, V(886, 404, 960, 404, 984, 495, 994, 582, 956, 592, 916, 584, 892, 495), 924, 404, 0.45f, 0);

            // head & distinct headgear
            Add(d, "Head", B.Head, Slot.Head, _s.Skin, V(804, 150, 818, 122, 850, 110, 884, 118, 904, 142, 908, 176, 898, 206, 874, 222, 840, 222, 816, 208, 802, 186, 796, 176), 0);
            Add(d, "Nose", B.Head, Slot.Face, _s.Skin, V(806, 158, 794, 176, 802, 184, 812, 180), 0, PartRole.Detail, false);
            Add(d, "Brow", B.Head, Slot.Face, _s.Hair, Band(4.5f, 810, 160, 826, 156, 840, 160), 1, PartRole.Hair, false);
            Add(d, "Eye", B.Head, Slot.Face, KMath.Hex("#1A1716"), V(814, 168, 832, 165, 836, 170, 818, 172), 1, PartRole.Eye, false);
            BuildHeadgear(d);

            // near arm
            Add(d, "ArmN_Sleeve", B.ArmNU, Slot.NearArm, _s.Coat, Tube(905, 268, 928, 378, 74, 66));
            Add(d, "ArmN_Fore", B.ArmNL, Slot.NearArm + 1, _s.Headgear == NpcHeadgear.Bandana ? _s.Under : _s.Skin, Tube(928, 380, 914, 446, 34, 30));
            Add(d, "HandN", B.HandN, Slot.NearHand, _s.Skin, V(888, 442, 926, 440, 932, 462, 924, 486, 898, 490, 880, 480, 877, 458));

            BuildWounds(d);
            return d;
        }

        /// <summary>Blood (#8E1B1B) and its dried edge (#4E0C0C).</summary>
        static readonly Color Blood = KMath.Hex("#8E1B1B"), BloodDry = KMath.Hex("#4E0C0C"), Cut = KMath.Hex("#C23A2E");

        /// <summary>
        /// The Order's footmen got to every one of them before Kage did: a blade cut across the chest with the coat soaked round it, a gash at
        /// the brow running down the cheek, blood on the near hand that held the wound and a stain on the thigh. Where each sits varies a
        /// little from one survivor to the next (by headgear), so a road of them doesn't read as copies.
        /// </summary>
        void BuildWounds(RigDef d)
        {
            int v = (int)_s.Headgear;
            float dx = (v % 3 - 1) * 10f, dy = (v % 2) * 14f;

            // chest: the soaked patch round a diagonal slash, with drips running down to the belt
            AddMulti(d, "Wound_Chest", B.Chest, Slot.Torso, new List<(Vector2[], Color)>
            {
                Poly(V(862 + dx, 300 + dy, 900 + dx, 290 + dy, 936 + dx, 312 + dy, 944 + dx, 356 + dy, 930 + dx, 394 + dy, 916 + dx, 378 + dy,
                       906 + dx, 410 + dy, 892 + dx, 382 + dy, 874 + dx, 396 + dy, 868 + dx, 360 + dy, 852 + dx, 334 + dy), BloodDry),
                Poly(V(870 + dx, 306 + dy, 902 + dx, 298 + dy, 930 + dx, 318 + dy, 936 + dx, 352 + dy, 922 + dx, 372 + dy, 900 + dx, 366 + dy,
                       880 + dx, 376 + dy, 874 + dx, 350 + dy, 862 + dx, 332 + dy), Blood),
                Poly(Band(5f, 848 + dx, 352 + dy, 900 + dx, 328 + dy, 950 + dx, 300 + dy), Cut),
                Poly(Band(4f, 912 + dx, 372 + dy, 914 + dx, 404 + dy, 910 + dx, 424), Blood),
            }, 2, null, PartRole.Detail);

            // the brow: a gash under the hair line, blood down the cheek to the jaw
            AddMulti(d, "Wound_Head", B.Head, Slot.Face, new List<(Vector2[], Color)>
            {
                Poly(Band(5f, 818, 150, 840, 142, 864, 150), Cut),
                Poly(V(842, 150, 852, 152, 850, 180, 846, 204, 840, 214, 836, 196, 840, 172), Blood),
            }, 3, null, PartRole.Detail);

            // the near hand pressed to the wound, and a stain on the near thigh
            Add(d, "Wound_Hand", B.HandN, Slot.NearHand, Blood, V(884, 452, 922, 448, 928, 470, 914, 486, 892, 482, 882, 468), 1, PartRole.Detail, false);
            Add(d, "Wound_Thigh", B.LegNU, Slot.NearLeg, BloodDry, V(812 - dx, 566, 852 - dx, 560, 872 - dx, 590, 866 - dx, 632, 846 - dx, 622,
                836 - dx, 650, 822 - dx, 620, 806 - dx, 600), 2, PartRole.Detail, false);
        }

        void BuildHeadgear(RigDef d)
        {
            var hair = V(804, 148, 814, 118, 846, 104, 886, 108, 910, 134, 914, 176, 898, 198, 886, 172, 874, 146, 842, 138, 814, 150);
            switch (_s.Headgear)
            {
                case NpcHeadgear.Kasa:
                    Add(d, "Hair", B.Head, Slot.HeadTop, _s.Hair, hair, 0, PartRole.Hair);
                    Add(d, "Kasa_Brim", B.Head, Slot.HeadTop, _s.Trim, V(730, 150, 856, 78, 982, 148, 962, 160, 856, 130, 750, 160), 2, PartRole.Trim);
                    Add(d, "Kasa_Band", B.Head, Slot.HeadTop, _s.CoatDeep, Band(5f, 770, 142, 856, 118, 942, 142), 3, PartRole.Trim, false);
                    break;
                case NpcHeadgear.Shawl:
                    Add(d, "Hair", B.Head, Slot.HeadTop, _s.Hair, hair, 0, PartRole.Hair);
                    Add(d, "HeadScarf", B.Head, Slot.HeadTop, _s.Trim, V(798, 146, 812, 112, 854, 98, 902, 112, 922, 154, 916, 212, 896, 192, 884, 148, 844, 136, 812, 148), 1, PartRole.Trim);
                    break;
                case NpcHeadgear.Bandana:
                    Add(d, "Hair", B.Head, Slot.HeadTop, _s.Hair, hair, 0, PartRole.Hair);
                    Add(d, "Bandana", B.Head, Slot.HeadTop, _s.Under, Band(12f, 800, 142, 848, 132, 906, 146), 2, PartRole.Trim, false);
                    AddSwinging(d, "Bandana_Tail", B.Head, Slot.Neck, _s.Under, V(900, 144, 926, 158, 942, 206, 926, 210, 908, 174), 904, 146, 0.7f, 2);
                    break;
                case NpcHeadgear.Hood:
                    Add(d, "Hood", B.Head, Slot.HeadTop, _s.Coat, V(792, 148, 808, 102, 858, 88, 914, 106, 934, 158, 926, 224, 890, 218, 882, 156, 842, 140, 806, 154), 1);
                    Add(d, "Hood_Rim", B.Head, Slot.HeadTop, _s.CoatDeep, Band(5f, 796, 150, 814, 112, 858, 96), 2, PartRole.Trim, false);
                    Add(d, "DustMask", B.Head, Slot.Face, _s.Trim, V(794, 180, 836, 178, 846, 218, 812, 222, 796, 204), 2, PartRole.Trim, false);
                    break;
                case NpcHeadgear.Topknot:
                    Add(d, "Hair", B.Head, Slot.HeadTop, _s.Hair, hair, 0, PartRole.Hair);
                    Add(d, "Bun", B.Head, Slot.HeadTop, _s.Hair, Ellipse(906, 120, 22, 18), 1, PartRole.Hair);
                    Add(d, "Pin", B.Head, Slot.HeadTop, _s.Trim, Band(3.5f, 888, 114, 926, 128), 2, PartRole.Trim, false);
                    break;
                default:
                    Add(d, "Hair", B.Head, Slot.HeadTop, _s.Hair, hair, 0, PartRole.Hair);
                    Add(d, "Stubble", B.Head, Slot.Face, Shade(_s.Hair, 0.9f), V(798, 194, 836, 200, 844, 218, 816, 222, 800, 208), 2, PartRole.Hair, false);
                    break;
            }
        }
    }
}
