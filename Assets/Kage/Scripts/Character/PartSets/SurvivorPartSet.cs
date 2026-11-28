using System.Collections.Generic;
using UnityEngine;
using static Kage.OpponentKit;
using S = Kage.SurvivorPalette;

namespace Kage
{
    /// <summary>
    /// The Survivor's look (SAN-136), drawn in code on Kage's skeleton with <see cref="OpponentKit"/>: an old man of the Outer Districts in a
    /// long patched slate coat to the knee, a rope belt, a bone-coloured cloth wrap round his head with a tail down the back, a grey beard,
    /// bare forearms, shins bound in cloth and straw sandals. No weapon and no armour: his outline is soft and low where the Order's is
    /// blocky. His stoop is in his poses (<see cref="SurvivorPoses"/>), not his drawing. A speaker, not a fighter (<see cref="Survivor"/>).
    /// </summary>
    public sealed class SurvivorPartSet : IPartSet
    {
        public string Id => Survivor.Id;

        public RigDef Build(CharacterDef c)
        {
            var d = Skeleton("SURVIVOR");
            d.rimColor = S.Rim;
            d.bodyColor = S.Coat;
            d.scarf = false;
            d.softCoat = false;

            FarArm(d);
            FarLeg(d);
            Pelvis(d);
            Torso(d);
            NearLeg(d);
            CoatTails(d);
            Head(d);
            NearArm(d);
            return d;
        }

        // ---------------------------------------------------------------------------------------------- far arm
        static void FarArm(RigDef d)
        {
            Add(d, "ArmF_Sleeve", B.ArmFU, Slot.FarArm, S.CoatFar, Tube(862, 272, 826, 380, 72, 66));
            AddSwinging(d, "ArmF_Cuff", B.ArmFU, Slot.FarArm, Shade(S.CoatFar, 0.9f), V(804, 352, 852, 360, 846, 412, 806, 404), 828, 356, 0.35f, 1);
            Add(d, "ArmF_Fore", B.ArmFL, Slot.FarArm + 1, S.SkinShade, Tube(824, 382, 798, 450, 34, 30));
            Add(d, "HandF", B.HandF, Slot.FarArm + 2, S.SkinShade, V(780, 448, 810, 450, 814, 474, 802, 492, 782, 488, 774, 468));
        }

        // ---------------------------------------------------------------------------------------------- far leg and pelvis
        static void FarLeg(RigDef d)
        {
            Add(d, "LegF_Trouser", B.LegFU, Slot.FarLeg, S.TrousersFar, V(860, 536, 954, 536, 998, 612, 1012, 690, 930, 698, 902, 642, 870, 592));
            Add(d, "LegF_Wrap", B.LegFL, Slot.FarLeg + 1, Shade(S.WrapShade, 0.7f), Tube(955, 672, 957, 760, 62, 50));
            Add(d, "LegF_WrapBand", B.LegFL, Slot.FarLeg + 1, Shade(S.WrapShade, 0.55f), Band(3.5f, 930, 712, 984, 704), 1, PartRole.Trim, false);
            Add(d, "FootF", B.FootF, Slot.FarFoot, S.SkinShade, V(934, 752, 978, 752, 986, 788, 990, 808, 906, 808, 902, 798, 916, 788, 934, 780));
            Add(d, "FootF_Sandal", B.FootF, Slot.FarFoot, S.StrawDark, V(900, 804, 994, 804, 994, 818, 904, 818), 1, PartRole.Detail, false);
        }

        static void Pelvis(RigDef d)
        {
            Add(d, "Pelvis", B.Hips, Slot.Pelvis, S.Trousers, V(812, 392, 952, 392, 946, 566, 816, 566), 0, PartRole.Body, false);
        }

        // ---------------------------------------------------------------------------------------------- torso: the coat over an under-kimono
        static void Torso(RigDef d)
        {
            var coat = V(834, 226, 870, 214, 908, 220, 932, 240, 946, 268, 952, 310, 954, 355, 956, 428, 880, 432, 806, 428, 806, 360, 810, 322, 818, 290, 824, 260);
            var polys = new List<(Vector2[], Color)>
            {
                Poly(coat, S.Coat),
                // the under-kimono showing at the open collar
                Poly(V(826, 236, 850, 230, 876, 300, 860, 330, 842, 300), S.Under),
                // the coat's lapel, a darker fold down the front
                Poly(Band(9f, 850, 232, 880, 310, 872, 420), S.CoatDeep),
                // a warm patch high on the back and a cold one low on the front, each ringed with coarse thread
                Poly(V(906, 284, 942, 280, 946, 322, 910, 326), S.PatchWarm),
                Poly(Band(1.8f, 906, 284, 942, 280, 946, 322, 910, 326, 906, 284), S.Stitch),
                Poly(V(818, 352, 850, 350, 852, 384, 816, 386), S.PatchCold),
                Poly(Band(1.8f, 818, 352, 850, 350, 852, 384, 816, 386, 818, 352), S.Stitch),
                // a frayed seam over the shoulder
                Poly(Band(2f, 880, 222, 912, 238, 936, 266), Shade(S.Coat, 1.3f)),
            };
            AddMulti(d, "Coat", B.Chest, Slot.Torso, polys, 0, coat);

            // the rope belt, knotted at the front with two loose ends
            Add(d, "Belt", B.Chest, Slot.Belt, S.Straw, Band(8f, 802, 400, 958, 404), 0, PartRole.Trim, false);
            Add(d, "Belt_Twist", B.Chest, Slot.Belt, S.StrawDark, Band(2f, 806, 398, 830, 404, 854, 398, 878, 404, 902, 398, 926, 404, 952, 400), 1, PartRole.Trim, false);
            Add(d, "Belt_Knot", B.Chest, Slot.BeltTrim, S.Straw, Ellipse(820, 404, 11, 9), 0, PartRole.Trim);
            AddSwinging(d, "Belt_End", B.Chest, Slot.BeltTrim, S.StrawDark, Band(4f, 820, 408, 814, 444, 818, 462), 820, 408, 0.9f, 1, PartRole.Trim, false);

            Add(d, "Neck", B.Neck, Slot.Neck, S.SkinShade, V(838, 196, 868, 196, 872, 240, 842, 240), 0, PartRole.Body, false);
        }

        // ---------------------------------------------------------------------------------------------- near leg
        static void NearLeg(RigDef d)
        {
            Add(d, "LegN_Trouser", B.LegNU, Slot.NearLeg, S.Trousers, V(798, 536, 892, 536, 896, 600, 890, 664, 880, 700, 794, 700, 778, 640, 786, 580));
            Add(d, "LegN_Wrap", B.LegNL, Slot.NearLeg + 1, S.WrapShade, Tube(835, 670, 836, 762, 66, 54));
            Add(d, "LegN_WrapBand1", B.LegNL, Slot.NearLeg + 1, S.Wrap, Band(3.5f, 806, 700, 864, 690), 1, PartRole.Trim, false);
            Add(d, "LegN_WrapBand2", B.LegNL, Slot.NearLeg + 1, S.Wrap, Band(3.5f, 808, 730, 864, 720), 1, PartRole.Trim, false);
            Add(d, "FootN", B.FootN, Slot.NearFoot, S.Skin, V(814, 752, 858, 752, 862, 788, 866, 808, 776, 808, 770, 798, 788, 788, 812, 780));
            Add(d, "FootN_Sandal", B.FootN, Slot.NearFoot, S.Straw, V(766, 804, 868, 804, 868, 818, 770, 818), 1, PartRole.Detail, false);
            Add(d, "FootN_Strap", B.FootN, Slot.NearFoot, S.StrawDark, Band(3f, 790, 806, 812, 786, 840, 806), 2, PartRole.Trim, false);
        }

        // ---------------------------------------------------------------------------------------------- the coat's skirts, to the knee
        static void CoatTails(RigDef d)
        {
            // front: one long panel with a patched, uneven hem, hung from the near thigh so it folds over his lap when he sits
            AddSwinging(d, "Coat_Front", B.LegNU, Slot.FrontPlates, S.Coat, V(800, 404, 884, 404, 888, 520, 880, 628, 852, 636, 826, 624, 796, 632, 790, 520), 842, 404, 0.3f, 0);
            AddSwinging(d, "Coat_FrontPatch", B.LegNU, Slot.FrontPlates, S.PatchWarm, V(812, 560, 846, 556, 848, 600, 814, 604), 842, 404, 0.3f, 1);
            AddSwinging(d, "Coat_FrontStitch", B.LegNU, Slot.FrontPlates, S.Stitch, Band(1.8f, 812, 560, 846, 556, 848, 600, 814, 604, 812, 560), 842, 404, 0.3f, 2, PartRole.Trim, false);
            AddSwinging(d, "Coat_FrontHem", B.LegNU, Slot.FrontPlates, S.CoatDeep, Band(5f, 798, 628, 826, 620, 852, 632, 880, 624), 842, 404, 0.3f, 2, PartRole.Trim, false);
            // back: the coat's tail behind the legs, on the hips (it hangs behind him on the log when he sits, so it stops short of the ground)
            AddSwinging(d, "Coat_Back", B.Hips, Slot.BackPlates, S.CoatDeep, V(886, 404, 962, 404, 986, 500, 998, 596, 958, 606, 918, 598, 892, 500), 924, 404, 0.45f, 0);
            AddSwinging(d, "Coat_BackHem", B.Hips, Slot.BackPlates, Shade(S.CoatDeep, 0.75f), Band(5f, 918, 596, 958, 604, 996, 594), 924, 404, 0.45f, 1, PartRole.Trim, false);
        }

        // ---------------------------------------------------------------------------------------------- head: the wrap, the beard, a tired eye
        static void Head(RigDef d)
        {
            // the wrap's tail down the back of the neck
            AddSwinging(d, "Wrap_Tail", B.Head, Slot.Neck, S.WrapShade, V(898, 150, 922, 160, 936, 206, 934, 248, 918, 232, 908, 196), 906, 154, 0.8f, 2);

            Add(d, "Head", B.Head, Slot.Head, S.Skin, V(804, 150, 818, 122, 850, 110, 884, 118, 904, 142, 908, 176, 898, 206, 874, 222, 840, 222, 816, 208, 802, 186, 796, 176), 0);
            Add(d, "Ear", B.Head, Slot.Head, S.SkinShade, Ellipse(874, 172, 8, 12), 1, PartRole.Detail, false);
            Add(d, "Nose", B.Head, Slot.Face, S.Skin, V(806, 158, 792, 178, 800, 186, 812, 182), 0, PartRole.Detail, false);
            Add(d, "Cheek", B.Head, Slot.Face, Shade(S.Skin, 0.88f), V(826, 184, 850, 190, 846, 206, 826, 204), 0, PartRole.Detail, false);

            // the wrap: round the crown and the back of the head, its folds in a lighter and a darker band
            var wrap = V(800, 152, 808, 124, 840, 102, 884, 104, 910, 124, 916, 160, 908, 196, 894, 180, 880, 150, 846, 140, 814, 152);
            AddMulti(d, "Wrap", B.Head, Slot.HeadTop, new List<(Vector2[], Color)>
            {
                Poly(wrap, S.Wrap),
                Poly(Band(4f, 806, 140, 840, 126, 884, 126, 908, 144), S.WrapShade),
                Poly(Band(3f, 816, 118, 852, 108, 892, 112), Shade(S.Wrap, 1.12f)),
                Poly(Band(3.5f, 884, 150, 902, 174, 906, 192), S.WrapShade),
            }, 0, wrap);

            // a heavy grey brow over a tired eye
            Add(d, "Brow", B.Head, Slot.Face, S.Beard, Band(5f, 810, 160, 826, 156, 840, 160), 1, PartRole.Hair, false);
            Add(d, "Eye", B.Head, Slot.Face, S.Eye, V(814, 168, 832, 165, 836, 170, 818, 172), 1, PartRole.Eye, false);

            // the beard, hanging from the jaw, and a moustache over it
            AddSwinging(d, "Beard", B.Head, Slot.Face, S.Beard, V(798, 188, 824, 196, 850, 204, 862, 222, 848, 254, 826, 276, 810, 258, 800, 226), 826, 198, 0.4f, 2, PartRole.Hair);
            AddSwinging(d, "Beard_Shade", B.Head, Slot.Face, S.BeardShade, Band(3f, 846, 214, 838, 246, 826, 266), 826, 198, 0.4f, 3, PartRole.Hair, false);
            Add(d, "Moustache", B.Head, Slot.Face, Shade(S.Beard, 0.92f), Band(5f, 796, 188, 812, 192, 828, 196), 3, PartRole.Hair, false);
        }

        // ---------------------------------------------------------------------------------------------- near arm
        static void NearArm(RigDef d)
        {
            Add(d, "ArmN_Sleeve", B.ArmNU, Slot.NearArm, S.Coat, Tube(905, 268, 928, 378, 78, 72));
            Add(d, "ArmN_Patch", B.ArmNU, Slot.NearArm, S.PatchCold, V(902, 300, 932, 298, 934, 330, 904, 332), 1, PartRole.Detail, false);
            Add(d, "ArmN_PatchStitch", B.ArmNU, Slot.NearArm, S.Stitch, Band(1.6f, 902, 300, 932, 298, 934, 330, 904, 332, 902, 300), 2, PartRole.Trim, false);
            AddSwinging(d, "ArmN_Cuff", B.ArmNU, Slot.NearArm, Shade(S.Coat, 0.88f), V(896, 352, 956, 352, 950, 414, 900, 408), 926, 356, 0.35f, 3);
            Add(d, "ArmN_Fore", B.ArmNL, Slot.NearArm + 1, S.Skin, Tube(928, 380, 914, 446, 36, 32));
            Add(d, "HandN", B.HandN, Slot.NearHand, S.Skin, V(888, 442, 926, 440, 932, 462, 924, 486, 898, 490, 880, 480, 877, 458));
            Add(d, "HandN_Knuckles", B.HandN, Slot.NearHand, S.SkinShade, Band(2.4f, 884, 462, 900, 470, 918, 466), 1, PartRole.Detail, false);
        }
    }
}
