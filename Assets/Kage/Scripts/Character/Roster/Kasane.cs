using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>The Ledger Warden keeps Akari's last street in the City of Echoes.</summary>
    public static class Kasane
    {
        public const string Id = "kasane";
        public const float BodyScale = 1.36f;
        public const string WeaponId = "ledger_kusari";
        public static Wind ShrineDraft => Wind.Blowing(new Vector2(-2.2f, 0.25f), 2.3f, 43, 0.7f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Chain;
            d.moveSet = KasaneMoves.Build;
            d.armStrikes = true;            // the sickle comes down past a Kage who touches him: the arm behind it meets him there
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(KasanePartSet.Accent, KasanePartSet.Eye, KasanePartSet.InkCloth);
            KasaneAbilities.Register();
            // the slots: what the first game's table lists for him, then the rest of both phases
            foreach (var id in KasaneAbilities.LedgerKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in KasaneAbilities.AccountsKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            d.oneButtonGuard = 1f;
            ActTwoSubBossLadder.Kasane.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            KasaneAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])KasaneAbilities.LedgerKit.Clone();
            b.phases[1].abilities = (string[])KasaneAbilities.AccountsKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = ShrineDraft;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = KasaneAbilities.Entry;
            b.phases[1].stance = KasaneAbilities.Balanced;
            ActTwoSubBossLadder.Kasane.Apply(b);
            return b;
        }

        /// <summary>The look of a phase, and no jumping in: he has nothing to strike with in the air. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            SubBossAura.EnterKasane(f, phase);
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }
    }
}
