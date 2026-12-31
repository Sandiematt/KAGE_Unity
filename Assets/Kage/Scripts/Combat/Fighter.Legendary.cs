using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        bool LegendaryArmed => Style?.legendary == true && !SwordBroken;
        /// <summary>The Yari: quick and even, so its holds are shorter than the hammer's. Its shapes are its own (NichirinFx); what is here stands in where they are not.</summary>
        bool SunBlade => WeaponId == "nichirin";
        bool _legendaryChainEnd;

        /// <summary>
        /// The three of Act III. They hold their heavy blows as long as the legendary weapons of the first two acts and draw their own sparks (<see cref="LegendaryWeaponFx"/>), but take nothing else of
        /// theirs: their style is not marked <see cref="WeaponStyle.legendary"/>, which would bring the hammer's shapes and sounds with it.
        /// </summary>
        bool NewLegend => Style != null && !SwordBroken && WeaponId is "nisshoku" or "ryujin" or "tenkai";
        bool LegendArmed => LegendaryArmed || NewLegend;
        /// <summary>The blow each of them is built round, when it follows from the one before it: the eclipse, the claim and the breach.</summary>
        bool LegendCloses(MoveDef next) => NewLegend && next.id is "nisshoku.eclipse" or "ryujin.claim" or TenkaiMoves.BreachId;

        bool FinishingWindow(HitWindow w) =>
            _legendaryChainEnd && move != null && move.hits.Count > 0 && w == move.hits[move.hits.Count - 1];

        // Every hammer window carries the combat heavy flag, including its opening light attack.
        // Reserve the broadest pressure fronts for the charged maul and completed light string.
        bool LegendaryHeavy(HitWindow w) => moves is HammerMoves hammer
            ? move == hammer.meteorSunder || move == hammer.counterSmash || move == hammer.risingAnvil
            : w.heavy || w.launch || w.knockdown;

        int LegendaryHold(HitWindow w, bool crit)
        {
            if (!w.sword || !LegendArmed) return 0;
            bool quick = SunBlade || WeaponId == "nisshoku";
            if (FinishingWindow(w)) return quick ? 3 : 4;
            if (crit || LegendaryHeavy(w)) return quick ? 1 : 2;
            return 0;
        }

        void LegendarySwing(HitWindow w)
        {
            if (!LegendaryArmed || !w.sword || !PresentsCombat || Vfx.I == null) return;
            bool final = FinishingWindow(w);
            float size = final ? 1.16f : LegendaryHeavy(w) ? 1.12f : 0.62f;
            Vector2 at = ActiveWeaponTipWorld(w);
            Vector2 dir = new Vector2(facing, w.strikeVector switch {
                StrikeVector.Upward => 1f, StrikeVector.HighOverhead => -1f, _ => 0.08f }).normalized;
            if (SunBlade)
            {
                Vfx.I.Star(at, 0.3f * size, WeaponLook.Sun.hot, WeaponLook.Sun.col);
                if (LegendaryHeavy(w) || final) Vfx.I.Ghost(rig, WeaponLook.Sun.col.WithA(0.24f), 0.17f, -dir * 0.1f);
            }
            else
            {
                Vfx.I.AnvilWake(at, dir, size);
                if (final || LegendaryHeavy(w)) Vfx.I.Ghost(rig, WeaponLook.Earth.col.WithA(0.2f), 0.15f, -dir * 0.08f);
            }
        }

        void LegendaryImpact(in HitInfo info, Vector2 dir)
        {
            bool final = FinishingWindow(info.w);
            float size = final ? 1.18f : info.crit ? 1f : LegendaryHeavy(info.w) ? 0.92f : 0.48f;
            if (SunBlade)
            {
                var sun = WeaponLook.Sun;
                Vfx.I?.HitBurst(info.contact, dir, final || info.crit || LegendaryHeavy(info.w) ? 1.35f : 0.92f, true, sun.col, sun.hot, sun.deep, final || LegendaryHeavy(info.w));
            }
            else
            {
                Vfx.I?.BasaltFracture(info.contact, dir, size, final ? 9 : 5, final ? 0.48f : 0.32f);
                Vfx.I?.Star(info.contact, size * 0.46f, WeaponLook.Earth.hot, WeaponLook.Earth.col);
            }
            Vfx.I?.PrismSparks(info.contact, final || info.crit ? 5 : 2, size * 0.65f);
        }

        /// <param name="drawn">His weapon has drawn the clash itself (<see cref="WeaponFx.Parry"/>): only the sound is left.</param>
        void LegendaryParry(Vector2 at, Vector2 dir, bool drawn)
        {
            if (SunBlade)
            {
                if (!drawn) Vfx.I?.Star(at, LastParryPerfect ? 0.62f : 0.42f, WeaponLook.Sun.hot, WeaponLook.Sun.col);
                CombatAudio?.Play("wpn_nichirin_hit_light", 0.5f, 1.3f);
            }
            else
            {
                if (!drawn) Vfx.I?.AnvilWake(at, -dir, LastParryPerfect ? 1.18f : 0.78f);
                CombatAudio?.Play("wpn_iwakudaki_counter_anvil", 0.68f, 0.84f);
            }
        }
    }
}
