using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Young Rem (id "young_rem", SAN-158), Kage's younger brother in the Interlude spar: his JS stats from the generated tables (300 health,
    /// damage 0.9, speed 1.12, the agile archetype, the bokken, build scale 0.84). He fights with Kage's own katana moves (the katana family,
    /// as the JS "family form" runs them) at his faster move rate: the JS form's <c>rem</c> tempo, 0.72 of each cut's start-up and recovery,
    /// so a playback rate of 1 / 0.72. His posture is a regular foe's 60 filled 1.5 times as fast (JS poise 1.5: "a boy: his posture goes
    /// quickly"). Look: <see cref="YoungPartSet"/> with his violet sash and band over lower, swept hair. His fighting style is <see cref="YoungRemStyle"/> (SAN-160).
    /// </summary>
    public static class YoungRem
    {
        public const string Id = "young_rem";

        /// <summary>JS <c>FAMILY_FORM.styles.rem.tempo</c> (10-data.js): his cuts' start-up and recovery as a share of Kage's.</summary>
        public const float FormTempo = 0.72f;

        /// <summary>JS <c>FIGHT_STYLES.young_rem.poise</c> (41-styles/young_rem.js).</summary>
        const float Poise = 1.5f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.moveRate = 1f / FormTempo;
            d.postureMax = 60f / Poise;
            d.mass = 0.85f;                  // a boy: knockback carries him a little further than Kage
            d.hairstyle = "messy_layers";
            d.armor = "training";
            d.colors = new FighterColors(KMath.Hex("#A970FF"), Color.white, KMath.Hex("#5E36A0"));
            return d;
        }
    }
}
