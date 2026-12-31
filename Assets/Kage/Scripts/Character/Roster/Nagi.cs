using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nagi, the Stilled Bell (id "nagi", SAN-345), fourth sub-boss of Act III: a blind monk of the Fortress who strikes a bell without a tongue by hand. JS stats come from the generated tables (480 health,
    /// defence 0.10, damage 1.35). The fight is <see cref="NagiMoves"/>, <see cref="NagiAbilities"/>, <see cref="NagiRings"/>, <see cref="NagiHush"/> and <see cref="NagiStyle"/>, and its sheet
    /// docs/act3-sprite-moves/nagi.md.
    /// </summary>
    public static class Nagi
    {
        public const string Id = "nagi";
        public const float BodyScale = 1.30f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = NagiMoves.BladeLength;
            d.moveSet = NagiMoves.Build;
            d.mass = 1.35f;
            d.postureMax = 86f;
            d.fightRange = 3.0f;            // where a ring can still be seen coming
            d.evadeLimit = 1;
            d.oneButtonGuard = 1f;
            d.hurt = Drawn();
            d.colors = new FighterColors(NagiPartSet.Bronze, NagiPartSet.Pale, NagiPartSet.Soot);
            NagiAbilities.Register();
            foreach (var id in NagiAbilities.TollKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in NagiAbilities.HushKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            ActThreeSubBossLadder.Nagi.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            NagiAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])NagiAbilities.TollKit.Clone();
            b.phases[1].abilities = (string[])NagiAbilities.HushKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Blowing(new Vector2(-0.8f, 0f), 0.7f, 41, 0.35f);
            // when the bell is bound, the wind drops: that is the name
            b.phases[1].wind = Wind.Calm;
            b.phases[1].windRampFrames = 70;
            b.phases[1].enterMove = NagiAbilities.Entry;
            b.phases[1].stance = NagiAbilities.Hush;
            b.phases[1].lastStand = NagiAbilities.Last;
            b.phases[1].lastStandAt = NagiAbilities.NoteBelow;
            ActThreeSubBossLadder.Nagi.Apply(b);
            return b;
        }

        /// <summary>No ring is in the air as a phase opens, and Nagi never jumps in. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            NagiRings.Of(f)?.Clear();
            NagiHush.Of(f)?.Clear();
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }

        /// <summary>The skeleton's hurt circles, moved out to the robe that is drawn over it. Sleeves, cord and bell can't be hurt.</summary>
        static List<HurtDef> Drawn()
        {
            var circles = new List<HurtDef>();
            foreach (var h in KageModel.Skeleton(Id).hurt)
                circles.Add(h.bone switch
                {
                    B.Head => new HurtDef(h.bone, h.local, 0.135f, h.zone),
                    B.Chest => new HurtDef(h.bone, h.local, 0.195f, h.zone),
                    B.Hips => new HurtDef(h.bone, h.local, 0.18f, h.zone),
                    B.LegNU or B.LegFU => new HurtDef(h.bone, h.local, 0.125f, h.zone),
                    _ => new HurtDef(h.bone, h.local, 0.105f, h.zone),
                });
            return circles;
        }
    }
}
