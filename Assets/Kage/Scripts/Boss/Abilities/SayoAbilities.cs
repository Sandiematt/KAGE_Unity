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
        public const string MistSweep = "sayo.mistSweep", QuietPierce = "sayo.quietPierce";
        /// <summary>The two JS signature slots: Half Fang (her reduced Twin Fang) and Second Hand's Counter Stance.</summary>
        public const string Fang = "halfFang", Counter = "counterStance";
        /// <summary>Non-JS abilities enabled in both phases (Quiet Hand and Second Hand).</summary>
        public static readonly string[] ExtraIds = { Slow, Overhead, Dash, Pocket, Rising, Answer, MistSweep, HiltCheck };
        /// <summary>Her shove (<see cref="PushAway"/>): the hilt of the kodachi.</summary>
        public const string HiltCheck = "sayo.hiltCheck";
        /// <summary>Non-JS abilities unlocked in Phase 2 (Second Hand) alongside <see cref="Counter"/>.</summary>
        public static readonly string[] PhaseTwoExtraIds = { QuietPierce };
        /// <summary>All non-JS ability ids registered on Sayo's character definition.</summary>
        public static readonly string[] AllExtraIds = { Slow, Overhead, Dash, Pocket, Rising, Answer, MistSweep, HiltCheck, QuietPierce };

        static readonly string[] CueMoveIds =
        {
            Slow, Overhead, Dash, Pocket, Rising, Answer, Fang, Counter, "sayo.lowReturn", MistSweep, QuietPierce, HiltCheck,
        };

        static bool _registered;

        static Pose Low() => new Pose().Hip(-0.05f, -0.14f, 2f).Chest(-4f).Feet(0.28f, -0.28f)
            .HandF(0.20f, 0.81f).Blade(-148f).Grip();
        static Pose CrouchLow() => new Pose().Hip(-0.08f, -0.28f, 4f).Chest(-10f).Feet(0.32f, -0.32f)
            .HandF(0.10f, 0.56f).Blade(-158f).Grip();
        static Pose High() => new Pose().Hip(-0.04f, -0.08f, 4f).Chest(9f).Feet(0.30f, -0.26f)
            .HandF(0.12f, 1.78f).Blade(116f).Grip();
        static Pose CoilThrust() => new Pose().Hip(-0.12f, -0.22f, 7f).Chest(-8f).Feet(0.34f, -0.34f)
            .HandF(0.06f, 0.96f).Blade(6f).Grip();
        static Pose Across(float height, float angle) => new Pose().Hip(0.09f, -0.14f, -7f).Chest(-15f)
            .Feet(0.41f, -0.28f).HandF(0.64f, height).Blade(angle).Grip();

        static string CueFor(string id) => "VFX_Kage_" + id.Replace(".", "_");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            foreach (var id in CueMoveIds)
            {
                string captured = id;
                EffectCues.Register(CueFor(id), null, (Vector2 pos, in CueArgs args) => Vfx.I?.SayoMoveCue(captured, pos, args));
            }
        }

        static MoveDef Move(string id, string name, int total)
        {
            string cue = CueFor(id);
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
            RegisterCues();
            if (_registered) return;

            var overhead = Cut(Overhead, "Overhead", 23, 21, High(), Across(1.38f, -34f), HitLevel.Overhead, 12).Unguardable();
            Reg(overhead.id, overhead, 4f, 0f, 1.55f, 0.4f).when = (_, target) => target.IsGuarding;

            var slow = Cut(Slow, "Slow Hand", 38, 18, Low(), Across(1.14f, 5f), HitLevel.Mid, 8);
            slow.onContact = overhead;
            Reg(slow.id, slow, 5f, 0.34f, 1.65f, 0.5f);

            var fang = JsTables.BossAbility("halfFang");
            int first = Frames(fang.Windup);
            var pair = Move(fang.Id, "Half Fang", first + 39)
                .Key(6, Low()).Key(first - 6, Low()).Key(first + 1, Across(1.01f, 10f), Ease.InCubic)
                .Key(first + 7, High()).Key(first + 13, Across(1.36f, -18f), Ease.InCubic).Key(first + 39, Low())
                .Move(first - 6, first + 2, 7.8f)
                .Hit(first, first + 4, new[] { HitPoint.Blade }, Dmg(fang.DmgRange[0]),
                    HitLevel.Mid, new Vector2(0.45f, 0f), radius: 0.14f)
                .Hit(first + 12, first + 16, new[] { HitPoint.Blade }, Dmg(fang.DmgRange[1]),
                    HitLevel.High, new Vector2(1.6f, 0f), radius: 0.14f);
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

            // Mist Sweep (Phase 1 & 2): crouched low kodachi draw into a stepping sweep that knocks down standing guard.
            // 19-frame readable tell, blockable low / jumpable / parryable, 20-frame recovery punish window.
            var sweep = Move(MistSweep, "Mist Sweep", 43)
                .Key(4, CrouchLow()).Key(15, CrouchLow())
                .Key(19, Across(0.58f, -28f).Hip(0.10f, -0.26f, -10f), Ease.InCubic)
                .Key(25, Across(0.64f, -20f).Hip(0.06f, -0.22f, -6f))
                .Key(43, Low())
                .Move(12, 20, 6.2f)
                .Hit(19, 23, new[] { HitPoint.Blade }, 8, HitLevel.Low, new Vector2(1.4f, 0.6f), stun: 18, knockdown: true, radius: 0.14f)
                .Vector(StrikeVector.Low);
            Reg(sweep.id, sweep, 3.5f, 0.4f, 2.0f, 0.5f);

            string hiltCue = CueFor(HiltCheck);
            EffectCues.Register(hiltCue, null, (Vector2 pos, in CueArgs args) => Vfx.I?.SayoMoveCue(HiltCheck, pos, args));
            PushAway.Reg(HiltCheck, PushAway.Pommel(HiltCheck, "Hilt Check", Low, 6).Cue(0, hiltCue, sound: false), 1.25f);

            // Quiet Pierce (Phase 2 — Second Hand): coiled horizontal thrust that closes mid-range with heavy posture pressure.
            // 23-frame readable tell, blockable (high posture) / parryable / dodgeable, 26-frame recovery punish window.
            var pierce = Move(QuietPierce, "Quiet Pierce", 54)
                .Key(4, CoilThrust()).Key(19, CoilThrust())
                .Key(23, Across(1.08f, 0f).Hip(0.14f, -0.18f, -12f).HandF(0.76f, 1.08f).Blade(0f), Ease.OutExpo)
                .Key(31, Across(1.04f, -6f).Hip(0.10f, -0.16f, -8f))
                .Key(54, Low())
                .Move(19, 28, 10.5f)
                .Hit(23, 28, new[] { HitPoint.Blade }, 11, HitLevel.Mid, new Vector2(3.0f, 0.5f), stun: 20, heavy: true, radius: 0.14f, postureMul: 1.8f)
                .Vector(StrikeVector.Thrust);
            Reg(pierce.id, pierce, 4.0f, 1.3f, 3.0f, 0.6f);

            var answer = Cut(Answer, "Kaeshi", 14, 21, Low(), Across(1.17f, 8f), HitLevel.Mid, 10).Crit();
            Reg(answer.id, answer, 0f, 0f, 1.6f, 0f).when = (_, __) => false; // reserved for a deflection
            var counter = Move(Counter, "Counter Stance", 49)
                .Key(4, High()).Key(30, High()).Key(49, Low());
            counter.counterFrom = 5;
            counter.counterTo = 30;
            counter.counterFrontOnly = true;
            counter.counterAnswer = answer;
            AbilityCatalog.Register(Def(counter.id, counter));
            ActTwoSubBossLadder.Sayo.Chain(Dash, Pocket, Slow, MistSweep);
            ActTwoSubBossLadder.Sayo.Chain(Pocket, Slow, "halfFang");
            ActTwoSubBossLadder.Sayo.Chain(QuietPierce, Slow, Fang);
            _registered = true;
        }
    }
}
