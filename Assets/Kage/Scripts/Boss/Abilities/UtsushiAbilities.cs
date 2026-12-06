using Kage.Rules;
using UnityEngine;

namespace Kage
{
    public static class UtsushiAbilities
    {
        public const string Blink = "stolenBlink", Fang = "stolenFang";
        static bool _registered;

        static int Frames(double seconds) => Mathf.RoundToInt((float)seconds * 60f);
        static float Metres(double px) => (float)JsUnits.PxToMetres(px);
        static int Damage(double js) => Mathf.RoundToInt((float)js * GaranAbilities.UnityPerJsDamage);

        static Pose Ready() => new Pose().Hip(-0.04f, -0.13f, 4f).Chest(5f).Feet(0.31f, -0.28f)
            .HandF(0.24f, 1.17f).Blade(85f).HandN(0.28f, 0.93f).BladeN(30f);

        static Pose Cross() => Ready().Chest(-13f).HandF(0.65f, 1.24f).Blade(-12f)
            .HandN(-0.03f, 1.02f).BladeN(120f);

        public static void Register()
        {
            if (_registered) return;
            var blink = JsTables.BossAbility(Blink);
            int hop = Frames(blink.Windup), cut = hop + 19;
            var step = new MoveDef(Blink, "Stolen Blink", cut + 18)
                .Key(5, Ready().Hip(-0.09f, -0.22f, 6f)).Key(hop, Ready())
                .Key(cut - 3, Ready()).Key(cut, Cross(), Ease.OutExpo).Key(cut + 18, Ready())
                .Step(1, f => MarkLanding(f, Metres(blink.Dist), (float)blink.Windup))
                .Vanish(hop - 2, hop - 1).Step(hop, f => f.Warp(new Vector2(f.MarkedBlinkX, f.Pos.y), f.opponent?.Pos.x ?? float.NaN))
                .Invuln(hop, hop + 6).Move(cut - 3, cut, 3f)
                .Hit(cut, cut + 3, new[] { HitPoint.Blade }, Damage(5), HitLevel.Mid, Vector2.right)
                .Fx(cut, cut + 4, FxKind.TrailBlade).Sword();
            RegisterSlot(blink, step);

            var fang = JsTables.BossAbility(Fang);
            int first = Frames(fang.Windup), second = first + 12;
            var pair = new MoveDef(Fang, "Stolen Fang", second + 24)
                .Key(5, Ready().HandN(0.15f, 1.46f).BladeN(118f)).Key(first - 3, Ready())
                .Key(first, Cross(), Ease.OutExpo).Key(second - 3, Cross())
                .Key(second, Ready().HandN(0.66f, 1.33f).BladeN(-15f), Ease.OutExpo).Key(second + 24, Ready())
                .Move(first - 5, first, Metres(fang.Dash))
                .Hit(first, first + 3, new[] { HitPoint.Blade }, Damage(fang.DmgRange[0]), HitLevel.Mid, new Vector2(.5f, 0))
                .Hit(second, second + 3, new[] { HitPoint.BladeN }, Damage(fang.DmgRange[1]), HitLevel.High, new Vector2(1.4f, 0))
                .Fx(first, first + 4, FxKind.TrailBlade).Fx(second, second + 4, FxKind.TrailBladeN).Sword();
            RegisterSlot(fang, pair);
            ActTwoSubBossLadder.Utsushi.Chain(Blink, Fang);
            _registered = true;
        }

        static void RegisterSlot(JsBossAbility row, MoveDef move)
        {
            AbilityCatalog.Register(new AbilityDef { id = row.Id, move = move, cooldownFrames = Frames(row.Cd),
                range = new Vector2(Metres(row.Range[0]), Metres(row.Range[1])), chance = (float)row.Chance });
        }

        static void MarkLanding(Fighter f, float distance, float seconds)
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
            Vfx.I?.MotifGlint(new Vector2(f.MarkedBlinkX, f.Pos.y + 0.05f), 0.32f, Utsushi.Echo, Color.white, seconds);
        }
    }
}
