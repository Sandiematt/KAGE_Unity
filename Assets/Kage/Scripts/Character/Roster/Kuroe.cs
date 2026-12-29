using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kuroe, the Ink Censor (id "kuroe", SAN-103), the first Act I sub-boss: fights with a giant calligraphy ink brush-pen
    /// (<c>temple_staff</c> in <see cref="SpearVisual"/>), combining Bōjutsu &amp; Bleach/Ichimonji sumi-e ink slashes with an apprentice
    /// lightning technique taught by Raikon (<see cref="KuroeAbilities"/>). Her normal moves are her own (<see cref="KuroeMoves"/>, SAN-183).
    /// </summary>
    public static class Kuroe
    {
        public const float BodyScale = 1.21f;
        public const string Id = "kuroe";
        /// <summary>Metres: she stands where the brush reaches Kage (its point is drawn 2.0 to 2.7 m ahead of her) and most of his blows don't reach her.</summary>
        public const float FightRange = 1.75f;

        public static Wind InkBreeze => Wind.Blowing(new Vector2(-1.6f, 0.18f), 1.9f, 53, 0.65f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Spear;
            d.moveSet = KuroeMoves.Build;
            d.fightRange = FightRange;
            d.oneButtonGuard = 0.8f;    // the gentlest of the sub-bosses reads him too, only not every time
            d.mass = 1.1f;              // tall and slight (JS build w 9.6) but a sub-boss: a little harder to shove than Kage
            d.postureMax = 80f;         // between a regular foe (60) and Raikon (100)
            d.colors = new FighterColors(KuroePalette.Gold, KuroePalette.Paper, KuroePalette.InkDeep);
            foreach (var id in KuroeAbilities.ExtraIds)
                if (!d.abilities.Contains(id)) d.abilities.Add(id);
            KuroeAbilities.Register();
            SubBossTier.Kuroe.Apply(d);         // sub-boss rank on the Act I ladder: walk speed, run-in, AI skill
            return d;
        }

        /// <summary>
        /// Kuroe's two phases. "The Black Line": single measured strokes, each followed by a pause, and Margin Stroke for a Kage who keeps away.
        /// At 50 % "Redacted": she is aggressive, her strokes run into each other and change height, her heavy ones leave ink on the floor that
        /// bursts a moment later, and Margin Stroke gives way to three casts that take the ground from under him (Thunder Redaction, Crossed
        /// Seal, Ink Undertow).
        /// </summary>
        public static BossDef Boss()
        {
            KuroeAbilities.Register();
            var b = BossDef.FromJs(Id);
            b.phases[0].abilities = new[]
            {
                KuroeAbilities.CensureId, KuroeAbilities.SumiNidanId, KuroeAbilities.SumiBaraiId, KuroeAbilities.BokusekiWaveId,
                KuroeAbilities.QuillReversalId, KuroeAbilities.MarginStrokeId, KuroeAbilities.HaftShoveId,
                CloseQuarters.StampSeal, CloseQuarters.ShortStrokes, CloseQuarters.HookAndShove, CloseQuarters.StrikeOut, CloseQuarters.FinalNotice, CloseQuarters.TurnedPage,
            };
            b.phases[0].wind = Wind.Calm;
            b.phases[0].onEnter = SubBossAura.EnterKuroe;

            b.phases[1].abilities = new[]
            {
                KuroeAbilities.CensureId, KuroeAbilities.SumiNidanId, KuroeAbilities.SumiBaraiId, KuroeAbilities.BokusekiWaveId,
                KuroeAbilities.ThunderRedactionId,
                KuroeAbilities.QuillReversalId, KuroeAbilities.CrossedSealId, KuroeAbilities.InkUndertowId, KuroeAbilities.HaftShoveId,
                CloseQuarters.StampSeal, CloseQuarters.ShortStrokes, CloseQuarters.HookAndShove, CloseQuarters.StrikeOut, CloseQuarters.FinalNotice, CloseQuarters.TurnedPage, CloseQuarters.RedLine,
            };
            b.phases[1].wind = InkBreeze;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].onEnter = SubBossAura.EnterKuroe;
            SubBossTier.Kuroe.Apply(b);         // attack speed, damage, cooldowns per phase, Phase 2 speed-up
            b.Validate();
            return b;
        }
    }
}
