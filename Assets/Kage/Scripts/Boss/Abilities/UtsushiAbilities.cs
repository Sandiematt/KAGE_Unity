using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    public static class UtsushiAbilities
    {
        public const string Blink = "stolenBlink", Fang = "stolenFang";
        /// <summary>
        /// Its effects (docs/act2-subbosses-vfx.md, "Utsushi" and "Signature pass"): the blink's floor mark, the ghost and the mask it leaves, its arrival,
        /// Stolen Fang's glint and spotlight, and the stolen threads while Borrowed Cut copies.
        /// </summary>
        public const string BlinkMarkCue = "VFX_Kage_StolenBlinkMark", BlinkVanishCue = "VFX_Kage_StolenBlinkVanish";
        public const string BlinkArriveCue = "VFX_Kage_StolenBlinkArrive", FangTellCue = "VFX_Kage_StolenFangTell";
        public const string Copy = "utsushi.borrowedCut", Echo = "utsushi.echoStep";
        public static readonly string[] Copies = { Copy, Echo };
        static bool _registered;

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
            if (_registered) return;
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
            ActTwoSubBossLadder.Utsushi.Chain(Blink, Fang);
            var t = BossTuning.Current;
            if (t.borrowedFace)
            {
                var copy = new MoveDef(Copy, "Borrowed Cut", t.copyWait)
                    .Key(0, Ready()).Key(t.copyWait, Cross()).Cue(0, FangTellCue, sound: false);
                var echo = new MoveDef(Echo, "Echo Step", t.echoWait)
                    .Key(0, Cross()).Key(t.echoWait, Ready()).Move(0, t.echoWait, t.echoSpeed)
                    .Cue(0, BlinkVanishCue, sound: false).Cue(t.echoWait, BlinkArriveCue, sound: false);
                CopySlot(copy, t.copyCooldown, t.copyRange);
                CopySlot(echo, t.echoCooldown, t.echoRange);
            }
            _registered = true;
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
            float x = Mathf.Abs(gap) > Metres(260)
                ? f.Pos.x + dir * Mathf.Min(distance, Mathf.Abs(gap) - Metres(110))
                : f.opponent.Pos.x + dir * Metres(120);
            float margin = Metres(30);
            f.MarkedBlinkX = Mathf.Clamp(x, f.StageLeft + margin, f.StageRight - margin);
        }
    }
}
