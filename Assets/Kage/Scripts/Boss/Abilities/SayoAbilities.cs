using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>Kodachijutsu. Each tell holds a recognisable silhouette before the short edge turns towards Kage.</summary>
    public static class SayoAbilities
    {
        public const string Slow = "sayoSlowHand", Overhead = "sayo.overhead", Dash = "sayo.dashCut";
        public const string Pocket = "sayo.pocketCuts", Rising = "sayo.risingCut", Answer = "sayo.kaeshi";
        /// <summary>The two JS signature slots: Half Fang (her reduced Twin Fang) and Second Hand's Counter Stance.</summary>
        public const string Fang = "halfFang", Counter = "counterStance";
        public static readonly string[] ExtraIds = { Slow, Overhead, Dash, Pocket, Rising, Answer };

        static Pose Low() => new Pose().Hip(-0.05f, -0.14f, 2f).Chest(-4f).Feet(0.28f, -0.28f)
            .HandF(0.20f, 0.81f).Blade(-148f).Grip();
        static Pose High() => new Pose().Hip(-0.04f, -0.08f, 4f).Chest(9f).Feet(0.30f, -0.26f)
            .HandF(0.12f, 1.78f).Blade(116f).Grip();
        static Pose Across(float height, float angle) => new Pose().Hip(0.09f, -0.14f, -7f).Chest(-15f)
            .Feet(0.41f, -0.28f).HandF(0.64f, height).Blade(angle).Grip();

        static MoveDef Move(string id, string name, int total)
        {
            string cue = "VFX_Kage_" + id.Replace(".", "_");
            string captured = id;
            EffectCues.Register(cue, null, (Vector2 pos, in CueArgs args) => Vfx.I?.SayoMoveCue(captured, pos, args));
            return new MoveDef(id, name, total).Cue(0, cue, sound: false).Sword();
        }

        static MoveDef Cut(string id, string name, int beat, int recovery, Pose tell, Pose finish,
            HitLevel level, int damage)
        {
            return Move(id, name, beat + recovery)
                .Key(4, tell).Key(beat - 4, tell).Key(beat, finish, Ease.InCubic)
                .Key(beat + recovery, Low())
                .Hit(beat, beat + 3, new[] { HitPoint.Blade }, damage, level, new Vector2(0.8f, 0f), radius: 0.13f);
        }

        public static void Register()
        {
            var overhead = Cut(Overhead, "Overhead", 23, 21, High(), Across(1.38f, -34f), HitLevel.Overhead, 12).Unguardable();
            Reg(overhead.id, overhead, 4f, 0f, 1.55f, 0.4f).when = (_, target) => target.IsGuarding;

            var slow = Cut(Slow, "Slow Hand", 38, 18, Low(), Across(1.14f, 5f), HitLevel.Mid, 8);
            slow.onContact = overhead;
            Reg(slow.id, slow, 5f, 0.34f, 1.65f, 0.5f);

            var fang = JsTables.BossAbility("halfFang");
            int first = Frames(fang.Windup);
            var pair = Move(fang.Id, "Half Fang", first + 39)
                .Key(6, Low()).Key(first - 5, Low()).Key(first, Across(1.01f, 10f), Ease.InCubic)
                .Key(first + 6, High()).Key(first + 12, Across(1.36f, -18f), Ease.InCubic).Key(first + 39, Low())
                .Move(first - 5, first, (float)JsUnits.PxToMetres(fang.Dash))
                .Hit(first, first + 3, new[] { HitPoint.Blade }, Dmg(fang.DmgRange[0]),
                    HitLevel.Mid, new Vector2(0.45f, 0f))
                .Hit(first + 12, first + 15, new[] { HitPoint.Blade }, Dmg(fang.DmgRange[1]),
                    HitLevel.High, new Vector2(1.6f, 0f));
            AbilityCatalog.Register(Def(pair.id, pair));

            var dash = Cut(Dash, "Dash Cut", 24, 21, Low(), Across(1.13f, 4f), HitLevel.Mid, 9)
                .Move(12, 24, 6.8f);
            Reg(dash.id, dash, 4.8f, 1.7f, 2.9f, 0.45f);
            var rising = Cut(Rising, "Rising Cut", 13, 21, Low(), Across(1.60f, 54f), HitLevel.High, 8);
            rising.hits[0].launch = true;
            rising.hits[0].kb = new Vector2(1.3f, 4.2f);
            Reg(rising.id, rising, 3.5f, 0f, 1.7f, 0.6f).when = (_, target) => !target.Grounded;

            var low = Cut("sayo.lowReturn", "Low Return", 12, 19, Low(), Across(0.70f, -23f), HitLevel.Low, 7);
            var pocket = Move(Pocket, "Pocket Cuts", 43)
                .Key(5, Low()).Key(11, Across(1.06f, 4f)).Key(17, High())
                .Key(23, Across(1.38f, -12f)).Key(43, Low())
                .Hit(11, 14, new[] { HitPoint.Blade }, 5, HitLevel.Mid, Vector2.zero)
                .Hit(23, 26, new[] { HitPoint.Blade }, 6, HitLevel.High, Vector2.zero)
                .Step(30, f => { if (f.opponent != null && !f.opponent.GuardHeld) f.StartMove(low); });
            Reg(pocket.id, pocket, 3.4f, 0f, 1.35f, 0.4f);

            var answer = Cut(Answer, "Kaeshi", 14, 21, Low(), Across(1.17f, 8f), HitLevel.Mid, 10).Crit();
            Reg(answer.id, answer, 0f, 0f, 1.6f, 0f).when = (_, __) => false; // reserved for a deflection
            var counter = Move(Counter, "Counter Stance", 49)
                .Key(4, High()).Key(30, High()).Key(49, Low());
            counter.counterFrom = 5;
            counter.counterTo = 30;
            counter.counterFrontOnly = true;
            counter.counterAnswer = answer;
            AbilityCatalog.Register(Def(counter.id, counter));
            ActTwoSubBossLadder.Sayo.Chain(Dash, Pocket, Slow);
            ActTwoSubBossLadder.Sayo.Chain(Pocket, Slow, "halfFang");
        }
    }
}
