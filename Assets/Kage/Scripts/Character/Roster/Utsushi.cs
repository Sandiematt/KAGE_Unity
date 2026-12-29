using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi, the Borrowed Face (id "utsushi"), the third sub-boss of Act II: a Hollow that wears an operative out of a stored memory and plays Kage from
    /// memory. Its moves are its own (<see cref="UtsushiMoves"/>, <see cref="UtsushiAbilities"/>), and docs/act2-sprite-moves/utsushi.md has all of them.
    /// </summary>
    public static class Utsushi
    {
        public const string Id = "utsushi";
        /// <summary>The stance of its second phase: the head turned round, the body worn back to front ("Idle@borrowed").</summary>
        public const string BorrowedStance = "borrowed";
        public static readonly Color Echo = KMath.Hex("#C9BDFF");

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.moveSet = UtsushiMoves.Build;
            d.bodyScale = 1.32f;
            d.armStrikes = true;            // its hands go past a Kage who touches it: the arm behind the blade meets him there
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.flags |= CharacterFlags.AshDissolve;
            d.colors = new FighterColors(Echo, Color.white, KMath.Hex("#161222"));
            d.oneButtonGuard = 0.9f;
            ActTwoSubBossLadder.Utsushi.Apply(d);
            UtsushiAbilities.Register();
            d.abilities.AddRange(UtsushiAbilities.ExtraIds);
            if (BossTuning.Current.borrowedFace) d.abilities.AddRange(UtsushiAbilities.Copies);
            return d;
        }

        /// <summary>
        /// Two ways to fight. "Borrowed Face": Kage's own six techniques, one stroke at a time, and whatever he did last given back to him
        /// (<see cref="BossTuning.borrowedFace"/>). At half health its head turns round (<see cref="UtsushiAbilities.FaceTurnedMove"/>) and it copies nobody any
        /// more: "Borrowed Blade" turns its back to strike, runs its strings backwards, lets its cuts echo, waits behind crossed blades, and near the end
        /// gives its play (<see cref="UtsushiAbilities.Masquerade"/>).
        /// </summary>
        public static BossDef Boss()
        {
            UtsushiAbilities.Register();
            var boss = BossDef.FromJs(Id);
            foreach (var phase in boss.phases) phase.onEnter = Enter;

            var face = new List<string>(boss.phases[0].abilities) { UtsushiAbilities.Crescent, UtsushiAbilities.Palm };
            face.AddRange(UtsushiAbilities.InsideFace);
            if (BossTuning.Current.borrowedFace) face.AddRange(UtsushiAbilities.Copies);
            boss.phases[0].abilities = face.ToArray();

            var blade = boss.phases[1];
            blade.abilities = new List<string>(blade.abilities)
            {
                UtsushiAbilities.Crescent, UtsushiAbilities.Counter, UtsushiAbilities.BackHeel, UtsushiAbilities.Masquerade,
            }.Concat(UtsushiAbilities.InsideBlade).ToArray();
            blade.stance = BorrowedStance;
            blade.enterMove = UtsushiAbilities.FaceTurnedMove;
            ActTwoSubBossLadder.Utsushi.Apply(boss);
            return boss;
        }

        /// <summary>
        /// Its echoes (docs/act2-subbosses-vfx.md), and its feet on the floor: it has nothing to do in the air, but its profile jumps in one time in five. The AI's
        /// profile is a copy of its own.
        /// </summary>
        static void Enter(Fighter f, int phase)
        {
            SubBossAura.EnterUtsushi(f, phase);
            if (AIInputSource.Of(f)?.profile is { } own) own.jumpRate = 0f;
        }
    }
}
