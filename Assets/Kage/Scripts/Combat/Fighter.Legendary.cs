using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        bool LegendaryArmed => Style?.legendary == true && !SwordBroken;
        bool ReaperBlade => WeaponId == "yamigama";
        bool _legendaryChainEnd;

        bool FinishingWindow(HitWindow w) =>
            _legendaryChainEnd && move != null && move.hits.Count > 0 && w == move.hits[move.hits.Count - 1];

        // Every hammer window carries the combat heavy flag, including its opening light attack.
        // Reserve the broadest pressure fronts for the charged maul and completed light string.
        bool LegendaryHeavy(HitWindow w) => moves is HammerMoves hammer
            ? move == hammer.meteorSunder || move == hammer.counterSmash || move == hammer.risingAnvil
            : w.heavy || w.launch || w.knockdown;

        int LegendaryHold(HitWindow w, bool crit)
        {
            if (!w.sword || !LegendaryArmed) return 0;
            if (FinishingWindow(w)) return ReaperBlade ? 3 : 4;
            if (crit || LegendaryHeavy(w)) return ReaperBlade ? 1 : 2;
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
            if (ReaperBlade)
            {
                var l = WeaponLook.Reaper;
                if (w.chainWhip)
                    Vfx.I.EclipseSeal(at, 0.42f * size, facing, 0.21f, 2);
                else
                    Vfx.I.ScytheCrescent(at - dir * size * 0.42f, Vector2.SignedAngle(Vector2.right, dir * facing),
                        size * 0.67f, facing, l.col, l.hot, l.deep);
                if (LegendaryHeavy(w) || final) Vfx.I.Ghost(rig, l.col.WithA(0.26f), 0.19f, -dir * 0.13f);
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
            if (ReaperBlade)
            {
                Vfx.I?.EclipseSeal(info.contact, size * 0.71f, facing, final ? 0.46f : 0.29f);
                if (final || info.crit)
                    Vfx.I?.ArtLine(info.contact - dir * size, info.contact + dir * size,
                        WeaponLook.Reaper.col, WeaponLook.Reaper.hot, 0.28f, 0.045f);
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
            if (ReaperBlade)
            {
                if (!drawn) Vfx.I?.EclipseSeal(at, LastParryPerfect ? 0.68f : 0.44f, -facing, 0.28f);
                CombatAudio?.Play("art_requiem_chains", 0.58f, 1.24f);
            }
            else
            {
                if (!drawn) Vfx.I?.AnvilWake(at, -dir, LastParryPerfect ? 1.18f : 0.78f);
                CombatAudio?.Play("wpn_iwakudaki_counter_anvil", 0.68f, 0.84f);
            }
        }
    }
}
