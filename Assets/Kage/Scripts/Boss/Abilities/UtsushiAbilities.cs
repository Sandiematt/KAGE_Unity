using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    public static class UtsushiAbilities
    {
        public const string Blink = "stolenBlink", Fang = "stolenFang";
        public const string Crescent = "utsushi.mirrorCrescent", Counter = "utsushi.borrowedCounter";
        public const string CounterAnswer = "utsushi.reflectedCut";
        /// <summary>
        /// Its effects (docs/act2-subbosses-vfx.md, "Utsushi" and "Signature pass"): the blink's floor mark, the ghost and the mask it leaves, its arrival,
        /// Stolen Fang's glint and spotlight, and the stolen threads while Borrowed Cut copies.
        /// </summary>
        public const string BlinkMarkCue = "VFX_Kage_StolenBlinkMark", BlinkVanishCue = "VFX_Kage_StolenBlinkVanish";
        public const string BlinkArriveCue = "VFX_Kage_StolenBlinkArrive", FangTellCue = "VFX_Kage_StolenFangTell";
        public const string Copy = "utsushi.borrowedCut", Echo = "utsushi.echoStep";
        public static readonly string[] Copies = { Copy, Echo };
        public static readonly string[] ExtraIds = { Crescent, Counter, Palm };
        /// <summary>Its shove (<see cref="PushAway"/>): an open palm behind the mask's stare.</summary>
        public const string Palm = "utsushi.emptyPalm";
        static readonly HitPoint[] BothBlades = { HitPoint.Blade, HitPoint.BladeN };

        internal static MoveDef LastStrike(Fighter self)
        {
            var m = (self.input as AIInputSource)?.Reader?.LastAttack;
            // The mimic is on foot and cannot spend Kage's meter or run his scripted actions.
            return !self.SwordBroken && m != null && !m.airborne && m.meterCost == 0 && !m.isThrow && m.steps.Count == 0 &&
                m.counterFrom < 0 && (m.hits.Count > 0 || m.HasProjectile) ? m : null;
        }

        static Pose Ready() => new Pose().Hip(-0.04f, -0.13f, 4f).Chest(5f).Feet(0.31f, -0.28f)
            .HandF(0.24f, 1.17f).Blade(85f).HandN(0.28f, 0.93f).BladeN(30f);

        static Pose Cross() => Ready().Chest(-13f).HandF(0.65f, 1.24f).Blade(-12f)
            .HandN(-0.03f, 1.02f).BladeN(120f);

        static void RegisterCues()
        {
            EffectCues.Register(BlinkMarkCue, (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiBlinkMark(a.owner));
            EffectCues.Register(BlinkVanishCue, (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiBlinkVanish(a.owner));
            EffectCues.Register(BlinkArriveCue, (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiBlinkArrive(a.owner, p));
            EffectCues.Register(FangTellCue, (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiFangTell(a.owner));
        }

        public static void Register()
        {
            RegisterCues();
            var blink = JsTables.BossAbility(Blink);
            int hop = Frames(blink.Windup), cut = hop + 19;
            var step = new MoveDef(Blink, "Stolen Blink", cut + 18)
                .Key(5, Ready().Hip(-0.09f, -0.22f, 6f)).Key(hop, Ready())
                .Key(cut - 3, Ready()).Key(cut, Cross(), Ease.OutExpo).Key(cut + 18, Ready())
                .Step(1, f => MarkLanding(f, Metres(blink.Dist)))
                .Vanish(hop - 2, hop - 1).Step(hop, f => f.Warp(new Vector2(f.MarkedBlinkX, f.Pos.y), f.opponent?.Pos.x ?? float.NaN))
                .Invuln(hop, hop + 6).Move(cut - 3, cut, 3f)
                .Hit(cut, cut + 3, new[] { HitPoint.Blade }, Dmg(5), HitLevel.Mid, Vector2.right)
                .Fx(cut - 3, cut + 4, FxKind.TrailBlade)          // from the swing's start: the cut lands at the end of a 3-frame turn
                .Cue(2, BlinkMarkCue, sound: false).Cue(hop - 3, BlinkVanishCue, sound: false).Cue(hop, BlinkArriveCue, sound: false).Sword();
            AbilityCatalog.Register(Def(blink.Id, step));

            var fang = JsTables.BossAbility(Fang);
            int first = Frames(fang.Windup), second = first + 12;
            var pair = new MoveDef(Fang, "Stolen Fang", second + 24)
                .Key(5, Ready().HandN(0.15f, 1.46f).BladeN(118f)).Key(first - 3, Ready())
                .Key(first, Cross(), Ease.OutExpo).Key(second - 3, Cross())
                .Key(second, Ready().HandN(0.66f, 1.33f).BladeN(-15f), Ease.OutExpo).Key(second + 24, Ready())
                .Move(first - 5, first, Metres(fang.Dash))
                .Hit(first, first + 3, new[] { HitPoint.Blade }, Dmg(fang.DmgRange[0]), HitLevel.Mid, new Vector2(.5f, 0))
                .Hit(second, second + 3, new[] { HitPoint.BladeN }, Dmg(fang.DmgRange[1]), HitLevel.High, new Vector2(1.4f, 0))
                .Fx(first - 3, first + 4, FxKind.TrailBlade).Fx(second - 3, second + 4, FxKind.TrailBladeN)
                .Cue(1, FangTellCue, sound: false).Sword();
            AbilityCatalog.Register(Def(fang.Id, pair));

            // Mirror Crescent (Phase 1 & 2): a crossing rising-and-falling twin arc that catches jumps and splits a held guard.
            var crouchTell = Ready().Hip(-0.08f, -0.22f, 8f).Chest(10f)
                .HandF(0.10f, 0.86f).Blade(-132f).HandN(0.14f, 0.96f).BladeN(-118f);
            var risingArc = Ready().Chest(-10f).HandF(0.62f, 1.54f).Blade(52f)
                .HandN(0.18f, 1.50f).BladeN(118f);
            var fallingArc = Cross().HandF(0.14f, 0.92f).Blade(-110f)
                .HandN(0.66f, 1.18f).BladeN(-36f);
            var crescent = new MoveDef(Crescent, "Mirror Crescent", 53)
                .Key(5, crouchTell, Ease.OutQuad).Key(15, crouchTell)
                .Key(18, risingArc, Ease.OutExpo).Key(25, risingArc)
                .Key(28, fallingArc, Ease.OutExpo).Key(32, fallingArc)
                .Key(53, Ready(), Ease.InOutQuad)
                .Move(13, 18, 3.6f).Move(24, 28, 2.8f)
                .Hit(18, 21, new[] { HitPoint.Blade }, 4, HitLevel.Mid, new Vector2(0.6f, 2.2f), stun: 18)
                .Hit(28, 31, new[] { HitPoint.BladeN }, 6, HitLevel.Overhead, new Vector2(1.3f, 0.4f), heavy: true, postureMul: 1.35f)
                .Fx(15, 22, FxKind.TrailBlade).Fx(25, 32, FxKind.TrailBladeN)
                .Cue(1, FangTellCue, sound: false).Sword();
            Reg(Crescent, crescent, 4.2, 0f, 1.95f, 0.55f);

            // Borrowed Counter (Phase 2): blades crossed before the mask; striking into it triggers Reflected Cut, waiting or throwing beats it.
            var guardMask = Ready().Hip(-0.05f, -0.15f, 4f).Chest(8f)
                .HandF(0.28f, 1.38f).Blade(132f).HandN(0.24f, 1.32f).BladeN(48f);
            var dropOpen = Ready().Hip(-0.02f, -0.10f, 2f).Chest(2f)
                .HandF(0.14f, 0.94f).Blade(-40f).HandN(0.10f, 0.90f).BladeN(-25f);
            var reflected = new MoveDef(CounterAnswer, "Reflected Cut", 36)
                .Key(4, crouchTell).Key(8, crouchTell)
                .Key(13, Cross().HandN(0.68f, 1.28f).BladeN(-18f), Ease.OutExpo)
                .Key(17, Cross()).Key(36, Ready(), Ease.InOutQuad)
                .Move(6, 10, 2.0f)
                .Hit(9, 15, BothBlades, 8, HitLevel.Mid, new Vector2(2.1f, 0.5f), heavy: true, knockdown: true, radius: 0.14f)
                .Crit()
                .Fx(7, 16, FxKind.TrailBlade).Fx(7, 16, FxKind.TrailBladeN)
                .Cue(0, BlinkArriveCue, sound: false).Sword();
            var counter = new MoveDef(Counter, "Borrowed Counter", 54)
                .Key(5, guardMask, Ease.OutQuad).Key(32, guardMask)
                .Key(40, dropOpen, Ease.OutQuad).Key(54, Ready(), Ease.InOutQuad)
                .Cue(1, FangTellCue, sound: false).Sword();
            counter.counterFrom = 6;
            counter.counterTo = 32;
            counter.counterFrontOnly = true;
            counter.counterAnswer = reflected;
            Reg(Counter, counter, 5.8, 0f, 1.85f, 0.45f);

            PushAway.Reg(Palm, PushAway.Palm(Palm, "Empty Palm", Ready, 9).Cue(1, FangTellCue, sound: false), 1.25f);

            ActTwoSubBossLadder.Utsushi.Chain(Blink, Crescent, Fang);
            ActTwoSubBossLadder.Utsushi.Chain(Crescent, Fang, Blink);
            ActTwoSubBossLadder.Utsushi.Chain(Fang, Blink, Crescent);

            var t = BossTuning.Current;
            var copy = new MoveDef(Copy, "Borrowed Cut", t.copyWait)
                .Key(0, Ready()).Key(t.copyWait, Cross()).Cue(0, FangTellCue, sound: false);
            var echo = new MoveDef(Echo, "Echo Step", t.echoWait)
                .Key(0, Cross()).Key(t.echoWait, Ready()).Move(0, t.echoWait, t.echoSpeed)
                .Cue(0, BlinkVanishCue, sound: false).Cue(t.echoWait, BlinkArriveCue, sound: false);
            CopySlot(copy, t.copyCooldown, t.copyRange);
            CopySlot(echo, t.echoCooldown, t.echoRange);
        }

        static void CopySlot(MoveDef tell, int cooldown, float range)
        {
            AbilityCatalog.Register(new AbilityDef { id = tell.id, move = tell, cooldownFrames = cooldown,
                range = new Vector2(0f, range), followUp = LastStrike, when = (_, _) => false }); // style only
        }

        /// <summary>Picks where Stolen Blink lands (<see cref="Fighter.MarkedBlinkX"/>); its floor mark is the blink's mark cue, a frame later.</summary>
        static void MarkLanding(Fighter f, float distance)
        {
            if (f.opponent == null)
            {
                f.MarkedBlinkX = f.Pos.x;
                return;
            }
            float gap = f.opponent.Pos.x - f.Pos.x, dir = Mathf.Sign(gap);
            float maxClose = Mathf.Max(distance, Metres(360));
            float x = Mathf.Abs(gap) > Metres(260)
                ? f.Pos.x + dir * Mathf.Min(maxClose, Mathf.Abs(gap) - Metres(155))
                : f.opponent.Pos.x + dir * Metres(120);
            float margin = Metres(30);
            f.MarkedBlinkX = Mathf.Clamp(x, f.StageLeft + margin, f.StageRight - margin);
        }
    }
}
