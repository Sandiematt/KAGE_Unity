using System.Collections.Generic;
using UnityEngine;
using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>
    /// The prelude toll soldier (SAN-316): reuses the Order Footman's drawings (<see cref="OrderFootmanPartSet"/>) unchanged,
    /// adding an officer's sash across the chest and waist plus one mark of rank on the near shoulder guard in Act III light yellow (#E8C766).
    /// </summary>
    public sealed class TollSoldierPartSet : IPartSet
    {
        public string Id => TollSoldier.Id;

        static readonly Color Yellow = KMath.Hex("#E8C766");
        static readonly Color YellowLit = KMath.Hex("#FFF1C2");
        static readonly Color YellowShade = KMath.Hex("#9E7D28");
        static readonly Tone SashTone = new(YellowShade, Yellow, YellowLit);

        public RigDef Build(CharacterDef c)
        {
            var d = new OrderFootmanPartSet().Build(c);
            d.name = "TOLL SOLDIER";

            OfficerSash(d);
            RankMark(d);
            return d;
        }

        static void OfficerSash(RigDef d)
        {
            // Diagonal officer's sash running from the near shoulder across the do chestplate to the front hip.
            // Sub 2 in Slot.TorsoTrim sits in front of Do and Cowl, and behind the near arm and sode.
            var chestSash = Path(912, 224)
                .QuadTo(926, 228, 936, 244)
                .CubicTo(910, 294, 874, 348, 838, 404)
                .QuadTo(824, 402, 814, 388)
                .CubicTo(848, 334, 882, 280, 912, 224)
                .Bind();
            AddCel(d, "OfficerSash", B.Chest, Slot.TorsoTrim, chestSash, SashTone, 7f, 3f, sub: 2,
                detail: new (Vector2[], Color)[]
                {
                    Stroke(YellowLit, 3.5f, 914, 232, 878, 296, 824, 388),
                    Stroke(YellowShade, 3f, 928, 246, 892, 314, 838, 396),
                },
                role: PartRole.Trim);

            // Officer's waist wrap and knot over the crimson obi.
            var beltWrap = Path(815, 386)
                .QuadTo(869, 407, 926, 382)
                .LineTo(926, 401)
                .QuadTo(869, 426, 814, 405)
                .Bind();
            AddCel(d, "OfficerSash_Belt", B.Hips, Slot.BeltTrim, beltWrap, SashTone, 6f, 2.5f, sub: 0,
                detail: new (Vector2[], Color)[]
                {
                    Stroke(YellowLit, 3f, 822, 394, 868, 410, 918, 389),
                    Mark(YellowShade, Oval(836, 402, 13, 10, -10)),
                    Mark(Yellow, Oval(835, 400, 10, 8, -10)),
                },
                role: PartRole.Trim);

            // Hanging sash tail beside the hip with soft cloth flow.
            var tail = Path(826, 402)
                .LineTo(846, 404)
                .CubicTo(852, 456, 860, 502, 866, 548)
                .LineTo(844, 558)
                .LineTo(824, 544)
                .CubicTo(828, 496, 822, 452, 826, 402)
                .Bind();
            var tailPart = AddCel(d, "OfficerSash_Tail", B.Hips, Slot.BeltTrim, tail, SashTone, 8f, 3f, sub: 1, rim: false,
                detail: new (Vector2[], Color)[]
                {
                    Stroke(YellowLit, 3f, 832, 414, 836, 476, 834, 538),
                    Mark(YellowLit, Path(826, 532).LineTo(863, 536).LineTo(865, 545).LineTo(825, 541).Bind()),
                },
                role: PartRole.Trim);
            tailPart.soft = SoftKind.Flow;
            tailPart.flowRoot = P(836, 404);
            tailPart.chainFeel = SoftPresets.Strip;
        }

        static void RankMark(RigDef d)
        {
            // One crisp mark of rank in light yellow (#E8C766) on the near shoulder guard (over the Footman's plain ring at 912, 270).
            var badge = new List<(Vector2[], Color)>
            {
                // Dark lacquer backing plate so the light-yellow emblem pops clearly on the slate sode.
                Mark(OrderPalette.Lacquer, V(912, 248, 932, 268, 914, 288, 892, 268)),
                // Light-yellow diamond emblem.
                Mark(Yellow, V(912, 252, 928, 268, 914, 284, 896, 268)),
                // Bright facet at the upper edge of the diamond.
                Mark(YellowLit, V(912, 255, 921, 264, 912, 268, 903, 264)),
                // Dark centre pip to read as an official Order officer's crest.
                Mark(OrderPalette.Lacquer, V(912, 263, 917, 268, 913, 273, 907, 268)),
                // Single officer's rank bar below the crest.
                Mark(Yellow, Band(5f, 896, 290, 914, 295, 932, 292)),
            };
            AddMulti(d, "OfficerRank", B.ArmNU, Slot.NearArm + 1, badge, sub: 2, role: PartRole.Trim);
        }
    }
}
