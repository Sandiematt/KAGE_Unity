using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Moro, the Conduit Warden (id "moro", SAN-344), third sub-boss of Act III: the keeper of the pipes that feed the Echo System, and half pipe himself. JS stats come from the generated tables (450 health,
    /// defence 0.08, damage 1.55, heavy, no throw). His fight is <see cref="MoroMoves"/>, <see cref="MoroAbilities"/>, <see cref="MoroFloor"/> and <see cref="MoroStyle"/>, and its sheet
    /// docs/act3-sprite-moves/moro.md.
    /// </summary>
    public static class Moro
    {
        public const string Id = "moro";
        public const float BodyScale = 1.44f;
        /// <summary>The draught out of the opened pipes.</summary>
        public static Wind Draught => Wind.Blowing(new Vector2(-1.6f, 0.5f), 1.8f, 37, 0.5f);
        public const int WindRampFrames = 60;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = MoroMoves.BladeLength;
            d.moveSet = MoroMoves.Build;
            d.mass = 1.8f;
            d.postureMax = 88f;
            d.fightRange = 2.2f;            // where the line works and Kage's blade doesn't
            d.evadeLimit = 1;
            d.oneButtonGuard = 1f;
            d.hurt = Drawn();
            d.colors = new FighterColors(MoroPartSet.Glaze, MoroPartSet.Pale, MoroPartSet.Lacquer);
            MoroAbilities.Register();
            foreach (var id in MoroAbilities.LineKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in MoroAbilities.CircuitKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            ActThreeSubBossLadder.Moro.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            MoroAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])MoroAbilities.LineKit.Clone();
            b.phases[1].abilities = (string[])MoroAbilities.CircuitKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = Draught;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = MoroAbilities.Entry;
            b.phases[1].stance = MoroAbilities.Circuit;
            ActThreeSubBossLadder.Moro.Apply(b);
            return b;
        }

        /// <summary>The deck is cold as a phase opens, and he never jumps in. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            MoroFloor.Of(f)?.Clear();
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }

        /// <summary>
        /// The skeleton's hurt circles, moved out to the man who is drawn over it: broad in the shoulder and the back, his head low before them. What stands out of his back can't be hurt. A blow that touches
        /// the picture of him touches him.
        /// </summary>
        static List<HurtDef> Drawn()
        {
            var circles = new List<HurtDef>();
            foreach (var h in KageModel.Skeleton(Id).hurt)
                circles.Add(h.bone switch
                {
                    B.Head => new HurtDef(h.bone, h.local, 0.145f, h.zone),
                    B.Chest => new HurtDef(h.bone, h.local + new Vector2(-0.06f, 0.04f), 0.235f, h.zone),
                    B.Hips => new HurtDef(h.bone, h.local, 0.19f, h.zone),
                    B.LegNU or B.LegFU => new HurtDef(h.bone, h.local, 0.125f, h.zone),
                    _ => new HurtDef(h.bone, h.local, 0.105f, h.zone),
                });
            return circles;
        }
    }
}
