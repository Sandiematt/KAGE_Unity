using System.Collections.Generic;
using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;
using M = Kage.MerchantPalette;

namespace Kage
{
    /// <summary>
    /// The Act III prelude weapon merchant (SAN-316), built on Kage's skeleton in the style of <see cref="SurvivorPartSet"/> and
    /// <see cref="CheckpointNpcPartSet"/>: wide conical straw hat, heavy wooden-frame pack with rolled cloth and wrapped blades
    /// standing out behind his shoulders, short travelling apron, straw sandals, a light-yellow scarf (#FFF1C2 and #E8C766), and a
    /// black silhouette face with white eyes. Outline reads wide-hatted and heavy-packed, unmistakable beside the Survivor.
    /// </summary>
    public sealed class MerchantPartSet : IPartSet
    {
        public string Id => Merchant.Id;

        static readonly Tone CoatTone = new(M.CoatDeep, M.Coat, M.CoatLit);
        static readonly Tone FarCoatTone = new(M.CoatFar, M.CoatDeep, M.Coat);
        static readonly Tone ScarfTone = new(M.ScarfShade, M.Scarf, M.ScarfLight);
        static readonly Tone StrawTone = new(M.StrawShade, M.Straw, M.StrawLit);
        static readonly Tone WoodTone = new(M.WoodDeep, M.Wood, M.WoodLit);
        static readonly Tone WrapTone = new(M.WrapClothShade, M.WrapCloth, M.ScarfLight);
        static readonly Tone DarkRollTone = new(M.CoatDeep, M.ClothRollDark, M.ClothRollDarkLit);

        public RigDef Build(CharacterDef c)
        {
            var a = new SubBossDrawing("MERCHANT", 1.0f, M.Rim, M.Scarf, CoatTone, WoodTone);
            var d = a.rig;
            d.rimColor = M.Rim;
            d.bodyColor = M.Coat;
            d.scarf = d.softCoat = d.coatTail = false;

            FarArm(d);
            FarLeg(d);
            Pack(a);
            PelvisAndApron(a);
            TorsoAndScarf(a);
            NearLeg(d);
            HeadAndHat(a);
            NearArm(d);
            return d;
        }

        // ---------------------------------------------------------------------------------------------- far arm
        static void FarArm(RigDef d)
        {
            AddCel(d, "ArmF_Sleeve", B.ArmFU, Slot.FarArm, Capsule(862, 272, 824, 382, 34, 30, 5), FarCoatTone, 7f, 2f);
            Add(d, "ArmF_Fore", B.ArmFL, Slot.FarArm + 1, M.LegWrapShade, Capsule(822, 384, 797, 452, 18, 14, 2), rim: false);
            Add(d, "HandF", B.HandF, Slot.FarArm + 2, M.Silhouette,
                V(780, 448, 810, 450, 814, 474, 802, 492, 782, 488, 774, 468), rim: false);
        }

        // ---------------------------------------------------------------------------------------------- far leg & straw sandal
        static void FarLeg(RigDef d)
        {
            Add(d, "LegF_Trouser", B.LegFU, Slot.FarLeg, M.TrousersFar,
                V(860, 536, 954, 536, 994, 610, 1006, 686, 930, 694, 902, 640, 870, 592));
            Add(d, "LegF_Wrap", B.LegFL, Slot.FarLeg + 1, M.LegWrapShade, Tube(955, 672, 956, 760, 56, 44));
            Add(d, "LegF_WrapBand", B.LegFL, Slot.FarLeg + 1, M.StrawDark, Band(3.5f, 932, 710, 982, 702), 1, PartRole.Trim, false);
            Add(d, "FootF", B.FootF, Slot.FarFoot, M.Silhouette,
                V(934, 752, 978, 752, 986, 788, 990, 806, 906, 806, 902, 796, 916, 786, 934, 778), rim: false);
            Add(d, "FootF_Sandal", B.FootF, Slot.FarFoot, M.StrawShade,
                V(898, 802, 996, 802, 996, 819, 902, 819), 1, PartRole.Detail, false);
            Add(d, "FootF_Strap", B.FootF, Slot.FarFoot, M.StrawDark,
                Band(3.5f, 916, 804, 944, 784, 974, 804), 2, PartRole.Trim, false);
        }

        // ---------------------------------------------------------------------------------------------- heavy pack: wrapped blades + frame + rolled cloth
        static void Pack(SubBossDrawing a)
        {
            var d = a.rig;

            // Wrapped blades standing out of the top of the pack (Slot.Pelvis - 1 sits behind the pack frame).
            // 1. Tall wrapped polearm / twinblade rising steeply behind the shoulder.
            var tallBlade = Path(966, 268).LineTo(990, 260)
                .LineTo(1062, 102).QuadTo(1065, 86, 1052, 84)
                .QuadTo(1038, 88, 1030, 106).LineTo(966, 268).Bind();
            AddCel(d, "Pack_BladeTall", B.Chest, Slot.Pelvis - 1, tallBlade, WrapTone, 7f, 2.5f, sub: 0,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.Steel, Path(1042, 94).LineTo(1058, 74).LineTo(1064, 88).LineTo(1054, 102).Bind()),
                    Mark(M.WrapCord, Band(4f, 1024, 120, 1049, 130)),
                    Mark(M.WrapCord, Band(4f, 1006, 160, 1032, 170)),
                    Mark(M.WrapCord, Band(4f, 988, 200, 1014, 210)),
                    Mark(M.Scarf, Band(3f, 1015, 140, 1040, 150)),
                });

            // 2. Broad wrapped heavy blade (cleaver / kanabo bundle) rising upright behind the neck.
            var broadBlade = Path(942, 262).LineTo(976, 256)
                .LineTo(1018, 126).QuadTo(1016, 110, 996, 108)
                .QuadTo(976, 112, 968, 132).LineTo(942, 262).Bind();
            AddCel(d, "Pack_BladeBroad", B.Chest, Slot.Pelvis - 1, broadBlade, WrapTone, 7f, 2.5f, sub: 1,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.SteelDark, Path(992, 108).LineTo(998, 92).LineTo(1008, 94).LineTo(1004, 110).Bind()),
                    Mark(M.WrapCord, Band(4f, 964, 148, 1006, 160)),
                    Mark(M.WrapCord, Band(4f, 954, 192, 994, 204)),
                    Mark(M.WrapCord, Band(3.5f, 976, 132, 986, 224)),
                });

            // 3. Angled wrapped short blade jutting further back.
            var shortBlade = Path(982, 286).LineTo(1004, 294)
                .LineTo(1094, 174).QuadTo(1098, 160, 1084, 156)
                .QuadTo(1070, 158, 1060, 174).LineTo(982, 286).Bind();
            AddCel(d, "Pack_BladeShort", B.Chest, Slot.Pelvis - 1, shortBlade, WrapTone, 6f, 2f, sub: 2,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.WrapCord, Band(3.5f, 1046, 186, 1072, 200)),
                    Mark(M.WrapCord, Band(3.5f, 1020, 220, 1046, 234)),
                    Mark(M.Scarf, V(1068, 176, 1086, 186, 1080, 196, 1062, 186)),
                });

            // Heavy wooden/wicker merchant pack (seoi-bako) strapped to his back.
            var packBox = Path(924, 246)
                .QuadTo(986, 234, 1044, 248)
                .QuadTo(1056, 344, 1042, 444)
                .QuadTo(984, 456, 926, 442)
                .QuadTo(918, 344, 924, 246)
                .Bind();
            AddCel(d, "Pack_Body", B.Chest, Slot.BackPlates, packBox, WoodTone, 10f, 3.5f, sub: 0,
                detail: new (Vector2[], Color)[]
                {
                    // Vertical timber uprights and horizontal woven wicker slats.
                    Mark(M.WoodDeep, Band(7f, 932, 248, 932, 440)),
                    Mark(M.WoodDeep, Band(7f, 1036, 250, 1034, 442)),
                    Mark(M.WoodDeep, Band(4.5f, 926, 294, 1044, 296)),
                    Mark(M.WoodDeep, Band(4.5f, 924, 344, 1046, 346)),
                    Mark(M.WoodDeep, Band(4.5f, 926, 394, 1042, 396)),
                    // Diagonal leather lashing straps across the pack.
                    Mark(M.CoatDeep, Band(6f, 932, 260, 1036, 430)),
                    Mark(M.CoatDeep, Band(6f, 1036, 262, 932, 428)),
                    Mark(M.Scarf, Oval(984, 345, 7, 7)),
                });

            // Upper rolled cloth bolt (pale yellow/cream silk) strapped across the pack top.
            var topRoll = Path(936, 224)
                .QuadTo(996, 206, 1054, 218)
                .QuadTo(1066, 242, 1052, 264)
                .QuadTo(992, 268, 934, 254)
                .QuadTo(926, 238, 936, 224)
                .Bind();
            AddCel(d, "Pack_ClothRollTop", B.Chest, Slot.BackPlates, topRoll, ScarfTone, 7f, 3f, sub: 1,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.ScarfLight, Oval(1048, 241, 10, 20, -6)),
                    Mark(M.ScarfShade, Oval(1048, 241, 5.5f, 11, -6)),
                    Mark(M.WrapCord, Band(4.5f, 962, 216, 960, 260)),
                    Mark(M.WrapCord, Band(4.5f, 1018, 214, 1016, 264)),
                });

            // Lower rolled cloth bolt (dark charcoal/indigo cloth) slung under the pack.
            var botRoll = Path(932, 430)
                .QuadTo(986, 424, 1038, 432)
                .QuadTo(1048, 454, 1036, 472)
                .QuadTo(984, 478, 932, 466)
                .QuadTo(924, 448, 932, 430)
                .Bind();
            AddCel(d, "Pack_ClothRollBottom", B.Chest, Slot.BackPlates, botRoll, DarkRollTone, 6f, 2.5f, sub: 2,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.ClothRollDarkLit, Oval(1032, 452, 9, 17, -4)),
                    Mark(M.CoatDeep, Oval(1032, 452, 4.5f, 9, -4)),
                    Mark(M.WrapCord, Band(4f, 956, 428, 954, 470)),
                    Mark(M.WrapCord, Band(4f, 1004, 428, 1002, 472)),
                });

            // Trailing back end of the light-yellow scarf streaming out past the pack.
            a.DrapeSub("Scarf_BackTail", B.Chest, Slot.BackPlates, 3, 916, 234, SoftPresets.Strip,
                Path(908, 224).CubicTo(954, 216, 990, 250, 1038, 244)
                    .QuadTo(1062, 242, 1078, 228)
                    .CubicTo(1058, 272, 1004, 282, 956, 262)
                    .QuadTo(930, 250, 906, 248).Bind(), ScarfTone,
                Stroke(M.ScarfLight, 3.5f, 922, 232, 994, 262, 1066, 240));
        }

        // ---------------------------------------------------------------------------------------------- pelvis, short shop apron, belt & coin pouch
        static void PelvisAndApron(SubBossDrawing a)
        {
            var d = a.rig;
            Add(d, "Pelvis", B.Hips, Slot.Pelvis, M.Trousers,
                V(814, 392, 948, 392, 942, 560, 818, 560), 0, PartRole.Body, false);

            // Short merchant's maekake apron (stops high on the thighs, cleanly distinct from the Survivor's long tattered coat).
            a.Drape("MerchantApron", B.Hips, Slot.FrontPlates, 858, 404, SoftPresets.Tails,
                Path(814, 396).QuadTo(868, 412, 922, 396)
                    .QuadTo(926, 466, 920, 526)
                    .QuadTo(866, 538, 808, 528)
                    .QuadTo(806, 464, 814, 396).Bind(), CoatTone,
                Mark(M.Scarf, Path(809, 514).QuadTo(866, 524, 920, 512).LineTo(920, 522).QuadTo(866, 534, 808, 524).Bind()),
                Stroke(M.ScarfLight, 2.5f, 816, 516, 866, 524, 914, 515));

            // Broad sash belt and swinging coin pouch at the hip.
            AddCel(d, "Obi", B.Hips, Slot.Belt,
                Path(812, 384).QuadTo(868, 402, 930, 382).LineTo(932, 408).QuadTo(868, 428, 810, 408).Bind(),
                WoodTone, 6f, 2.5f,
                detail: new (Vector2[], Color)[]
                {
                    Stroke(M.Scarf, 3.5f, 818, 396, 868, 412, 924, 394),
                },
                role: PartRole.Trim);

            var pouch = AddCel(d, "CoinPouch", B.Hips, Slot.BeltTrim,
                Path(826, 406).LineTo(848, 406).QuadTo(862, 434, 856, 456)
                    .QuadTo(836, 468, 816, 454).QuadTo(812, 432, 826, 406).Bind(),
                ScarfTone, 5f, 2f,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.WrapCord, Band(3.5f, 824, 414, 838, 418, 850, 414)),
                },
                role: PartRole.Detail);
            Swing(pouch, 838, 406, 0.55f);
        }

        // ---------------------------------------------------------------------------------------------- torso: travelling jacket, pack straps, light-yellow scarf
        static void TorsoAndScarf(SubBossDrawing a)
        {
            var d = a.rig;
            var coat = Path(830, 224).QuadTo(870, 212, 912, 224)
                .CubicTo(946, 248, 950, 300, 944, 356).LineTo(942, 404)
                .QuadTo(874, 422, 808, 402).QuadTo(812, 344, 810, 294)
                .QuadTo(808, 250, 830, 224).Bind();
            AddCel(d, "Jacket", B.Chest, Slot.Torso, coat, CoatTone, 9f, 3f,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.Under, Path(832, 228).QuadTo(852, 236, 872, 228).LineTo(852, 290).Bind()),
                    Mark(M.CoatDeep, Band(7f, 850, 232, 876, 308, 868, 404)),
                    // Heavy leather shoulder straps carrying the backpack.
                    Mark(M.WoodDeep, Band(11f, 896, 226, 910, 310, 918, 396)),
                    Mark(M.WoodLit, Band(3.5f, 894, 228, 908, 310, 916, 394)),
                    Mark(M.WoodDeep, Band(9f, 836, 230, 826, 314, 822, 394)),
                });

            // Light-yellow scarf (#FFF1C2 and #E8C766) wrapped warmly round the neck and shoulders.
            var scarfWrap = Path(812, 222).QuadTo(862, 206, 918, 222)
                .QuadTo(938, 246, 922, 272)
                .QuadTo(866, 286, 806, 266)
                .QuadTo(798, 244, 812, 222).Bind();
            AddCel(d, "Scarf_Wrap", B.Chest, Slot.TorsoTrim, scarfWrap, ScarfTone, 7f, 3.5f, sub: 1,
                detail: new (Vector2[], Color)[]
                {
                    Stroke(M.ScarfLight, 4.5f, 816, 236, 864, 250, 918, 234),
                    Stroke(M.ScarfShade, 3.5f, 812, 258, 866, 272, 916, 256),
                    Stroke(M.ScarfLight, 3f, 822, 224, 864, 232, 908, 224),
                },
                role: PartRole.Trim);

            // Flowing front scarf tail draped over the chest in #E8C766 and #FFF1C2.
            a.DrapeSub("Scarf_FrontTail", B.Chest, Slot.TorsoTrim, 2, 838, 258, SoftPresets.Strip,
                Path(822, 256).LineTo(856, 258)
                    .CubicTo(860, 304, 854, 344, 862, 386)
                    .LineTo(844, 396).LineTo(822, 388)
                    .CubicTo(824, 344, 818, 302, 822, 256).Bind(), ScarfTone,
                Mark(M.ScarfLight, Path(826, 262).LineTo(838, 262).LineTo(840, 386).LineTo(826, 384).Bind()),
                Stroke(M.ScarfShade, 3f, 846, 266, 848, 326, 852, 384));
        }

        // ---------------------------------------------------------------------------------------------- near leg & straw sandal
        static void NearLeg(RigDef d)
        {
            Add(d, "LegN_Trouser", B.LegNU, Slot.NearLeg, M.Trousers,
                V(800, 536, 892, 536, 896, 600, 890, 662, 880, 696, 794, 696, 780, 638, 788, 580));
            Add(d, "LegN_Wrap", B.LegNL, Slot.NearLeg + 1, M.LegWrap, Tube(835, 670, 836, 762, 60, 48));
            Add(d, "LegN_WrapBand1", B.LegNL, Slot.NearLeg + 1, M.ScarfShade, Band(3.5f, 808, 700, 862, 690), 1, PartRole.Trim, false);
            Add(d, "LegN_WrapBand2", B.LegNL, Slot.NearLeg + 1, M.ScarfShade, Band(3.5f, 810, 730, 862, 720), 1, PartRole.Trim, false);
            Add(d, "FootN", B.FootN, Slot.NearFoot, M.Silhouette,
                V(814, 752, 858, 752, 862, 788, 866, 806, 776, 806, 770, 796, 788, 786, 812, 778), rim: false);
            // Woven straw sandal (waraji) with thick straw sole and crossed toe/ankle cords.
            Add(d, "FootN_Sandal", B.FootN, Slot.NearFoot, M.Straw,
                V(764, 802, 870, 802, 870, 819, 768, 819), 1, PartRole.Detail, false);
            Add(d, "FootN_SandalRim", B.FootN, Slot.NearFoot, M.StrawLit,
                Band(3f, 768, 805, 868, 805), 2, PartRole.Detail, false);
            Add(d, "FootN_Strap", B.FootN, Slot.NearFoot, M.StrawDark,
                Band(3.5f, 788, 805, 814, 782, 846, 805), 3, PartRole.Trim, false);
        }

        // ---------------------------------------------------------------------------------------------- head: black face with white eyes + wide straw hat
        static void HeadAndHat(SubBossDrawing a)
        {
            var d = a.rig;
            Add(d, "Neck", B.Neck, Slot.Neck, M.Silhouette, Capsule(850, 198, 856, 236, 17, 22), rim: false);

            // Black shadow face with subtle charcoal relief and glowing white eyes, like everyone in the game.
            a.ShadowFace("Face", Slot.Head,
                Path(804, 152).CubicTo(814, 122, 862, 114, 888, 138)
                    .CubicTo(906, 162, 896, 198, 872, 214)
                    .QuadTo(848, 228, 822, 224)
                    .QuadTo(810, 218, 810, 206)
                    .QuadTo(800, 200, 802, 190)
                    .QuadTo(792, 184, 798, 174)
                    .QuadTo(802, 164, 804, 152).Bind(),
                Path(826, 194).QuadTo(850, 190, 868, 176).QuadTo(858, 202, 826, 204).Bind());

            // Expressive white eyes peering out from under the shadow of the wide straw hat.
            a.WhiteEyes(
                Path(807, 174).QuadTo(819, 168, 833, 172).QuadTo(822, 180, 807, 174).Bind());

            // Light-yellow chin cord securing the wide straw hat.
            Add(d, "Hat_Cord", B.Head, Slot.Face, M.Scarf,
                Band(3.5f, 832, 154, 836, 206, 826, 226, 846, 214, 862, 158), 1, PartRole.Trim, false);

            // Wide conical straw hat (sugegasa): ~280 px wide, sweeping far past the head and shoulders,
            // sized so both brim tips stay clean inside the dialogue portrait frame.
            var hatBrim = Path(714, 156)
                .QuadTo(780, 124, 844, 78)
                .QuadTo(852, 72, 860, 78)
                .QuadTo(926, 124, 994, 154)
                .QuadTo(998, 161, 986, 164)
                .QuadTo(916, 156, 854, 150)
                .QuadTo(788, 156, 722, 164)
                .QuadTo(710, 162, 714, 156)
                .Bind();
            AddCel(d, "StrawHat", B.Head, Slot.HeadTop, hatBrim, StrawTone, 9f, 3.5f, sub: 1,
                detail: new (Vector2[], Color)[]
                {
                    // Deep shaded underside of the brim casting shadow over the eyes.
                    Mark(M.StrawDark, Path(722, 160).QuadTo(854, 140, 986, 160).QuadTo(914, 158, 854, 151).QuadTo(790, 158, 722, 160).Bind()),
                    // Radial woven straw ribs from the peak to the brim edge.
                    Stroke(M.StrawShade, 2.6f, 852, 80, 814, 124, 756, 152),
                    Stroke(M.StrawShade, 2.6f, 852, 80, 834, 124, 806, 148),
                    Stroke(M.StrawShade, 2.6f, 852, 80, 874, 124, 900, 148),
                    Stroke(M.StrawShade, 2.6f, 852, 80, 896, 126, 952, 152),
                    // Concentric weave rings and crown cap.
                    Stroke(M.StrawLit, 3f, 752, 140, 852, 124, 954, 140),
                    Mark(M.StrawDark, Oval(852, 81, 12, 6)),
                    // Light-yellow hatband tying into his scarf palette.
                    Stroke(M.Scarf, 4f, 816, 114, 852, 108, 890, 114),
                },
                role: PartRole.Trim);
        }

        // ---------------------------------------------------------------------------------------------- near arm
        static void NearArm(RigDef d)
        {
            AddCel(d, "ArmN_Sleeve", B.ArmNU, Slot.NearArm, Capsule(905, 268, 926, 376, 36, 32, 6), CoatTone, 8f, 3f,
                detail: new (Vector2[], Color)[]
                {
                    Mark(M.Scarf, Band(5f, 896, 358, 926, 366, 954, 360)),
                });
            Add(d, "ArmN_Fore", B.ArmNL, Slot.NearArm + 1, M.LegWrap, Capsule(926, 378, 914, 444, 18, 15, 2), rim: false);
            Add(d, "HandN", B.HandN, Slot.NearHand, M.Silhouette,
                V(888, 442, 926, 440, 932, 462, 924, 486, 898, 490, 880, 480, 877, 458), rim: false);
            Add(d, "HandN_Knuckles", B.HandN, Slot.NearHand, M.SilhouetteShade,
                Band(2.4f, 884, 462, 900, 470, 918, 466), 1, PartRole.Detail, false);
        }
    }
}
