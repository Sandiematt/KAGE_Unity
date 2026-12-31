using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Gonryu, the Gate Warden (id "gonryu", SAN-342), first sub-boss of Act III: the keeper of the Fortress's outer gate, shut in behind its boards with its own bar in his hands. JS stats come
    /// from the generated tables (420 health, defence 0.12, damage 1.20, heavy, no throw). His fight is <see cref="GonryuMoves"/>, <see cref="GonryuAbilities"/> and <see cref="GonryuStyle"/>, and its
    /// sheet docs/act3-sprite-moves/gonryu.md.
    /// </summary>
    public static class Gonryu
    {
        public const string Id = "gonryu";
        public const float BodyScale = 1.42f;
        /// <summary>Dust that the broken gate no longer keeps out.</summary>
        public static Wind OpenRoad => Wind.Blowing(new Vector2(-2.0f, 0.2f), 2.0f, 29, 0.6f);
        public const int WindRampFrames = 60;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = GonryuMoves.BladeLength;
            d.moveSet = GonryuMoves.Build;
            d.armStrikes = true;            // the bar comes down past a Kage who touches him: the arm behind it meets him there
            d.mass = 2.1f;                  // the heaviest there is
            d.postureMax = 96f;
            d.fightRange = 2.15f;           // where his bar works and Kage's blade doesn't
            d.evadeLimit = 1;
            d.oneButtonGuard = 1f;
            d.hurt = Drawn();
            d.colors = new FighterColors(GonryuPartSet.Gold, GonryuPartSet.Pale, GonryuPartSet.Umber);
            GonryuAbilities.Register();
            foreach (var id in GonryuAbilities.ShutKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in GonryuAbilities.BrokenKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            ActThreeSubBossLadder.Gonryu.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            GonryuAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])GonryuAbilities.ShutKit.Clone();
            b.phases[1].abilities = (string[])GonryuAbilities.BrokenKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = OpenRoad;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = GonryuAbilities.Entry;
            b.phases[1].stance = GonryuAbilities.Broken;
            ActThreeSubBossLadder.Gonryu.Apply(b);
            return b;
        }

        /// <summary>He never jumps in, and what fell off him goes when he has it on again. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            if (phase == 0) GonryuBoards.Clear(f);
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }

        /// <summary>
        /// The skeleton's hurt circles, moved out to the man who is drawn over it: he is half a head taller than the skeleton at his scale, twice as deep in the chest, and as broad in the thigh as Kage in
        /// the body. A blow that touches the picture touches him.
        /// </summary>
        static List<HurtDef> Drawn()
        {
            var circles = new List<HurtDef>();
            foreach (var h in KageModel.Skeleton(Id).hurt)
                circles.Add(h.bone switch
                {
                    B.Head => new HurtDef(h.bone, h.local + new Vector2(0.01f, 0.11f), 0.15f, h.zone),
                    B.Chest => new HurtDef(h.bone, h.local + new Vector2(0f, 0.07f), 0.235f, h.zone),
                    B.Hips => new HurtDef(h.bone, h.local + new Vector2(0f, 0.05f), 0.215f, h.zone),
                    B.LegNU or B.LegFU => new HurtDef(h.bone, h.local, 0.135f, h.zone),
                    _ => new HurtDef(h.bone, h.local, 0.11f, h.zone),
                });
            return circles;
        }
    }
}
