using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Takashi's buttons, and the poses and the lines of his blows that all his abilities share (<see cref="TakashiAbilities"/>). The move sheet is docs/act3-sprite-moves/takashi.md.
    /// </summary>
    public sealed partial class TakashiMoves : FoeMoves
    {
        /// <summary>The ring-guard sword from his fist to its point, in metres of the skeleton (83.5 mm of his files over 49.24 to the metre): with his body scale 2.1 m.</summary>
        public const float BladeLength = 1.70f;

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>The blade in its scabbard at his left hip: back and a little down.</summary>
        internal const float AtHisHip = 205f;
        internal static Pose Wide() => P().Hip(0f, -.16f, 1f).Chest(3f).Head(-2f).Feet(.48f, -.50f);
        internal static Pose Coiled() => P().Hip(-.08f, -.24f, 7f).Chest(11f).Head(-7f).Feet(.46f, -.48f);
        internal static Pose Driven() => P().Hip(.16f, -.24f, -10f).Chest(-20f).Head(11f).Feet(.58f, -.48f);
        internal static Pose Deep() => P().Hip(.12f, -.40f, -10f).Chest(-28f).Head(16f).Feet(.60f, -.52f);
        internal static Pose Tall() => P().Hip(0f, -.08f, 4f).Chest(9f).Head(-7f).Feet(.40f, -.38f);
        internal static Pose Leaning() => P().Hip(-.06f, -.06f, 12f).Chest(20f).Head(-8f).FootF(-.06f, .13f);
        /// <summary>Both hands free, the sword at his hip: his hands at (<paramref name="fx"/>, <paramref name="fy"/>) and (<paramref name="nx"/>, <paramref name="ny"/>).</summary>
        internal static Pose Hands(Pose p, float fx, float fy, float nx, float ny) => p.HandF(fx, fy).Blade(AtHisHip).HandN(nx, ny);
        /// <summary>The sword in his right hand, the other wherever it is.</summary>
        internal static Pose One(Pose p, float x, float y, float blade, float nx = .16f, float ny = .98f) => p.HandF(x, y).Blade(blade).HandN(nx, ny);
        /// <summary>The sword so that its point is <paramref name="reach"/> ahead and <paramref name="height"/> up in metres of the game, as the contract's table has it, the blade at <paramref name="angle"/>.</summary>
        internal static Pose Point(Pose p, float reach, float height, float angle, float nx = -.20f, float ny = 1.00f)
        {
            var hand = new Vector2(reach, height) / Takashi.BodyScale - KMath.Dir(angle) * BladeLength;
            return One(p, hand.x, hand.y, angle, nx, ny);
        }

        /// <summary>His stance with the sword asleep, which is also the one he has inside the Susanoo (Fighter.ActTwoStance).</summary>
        internal static Pose Sheathed() => Hands(Wide(), .10f, .98f, .30f, .92f);
        /// <summary>His stance with the sword out, in the last phase too: the point up before him.</summary>
        internal static Pose Drawn() => One(Wide(), .18f, 1.00f, 15f, .24f, .86f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new TakashiMoves(family);

        TakashiMoves(MoveSet family) : base(family) => TakashiAbilities.Register();

        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;
        static MoveDef First(params string[] ids) { foreach (string id in ids) if (Art(id) is { } m) return m; return null; }

        /// <summary>
        /// Every move of his is an ability that his style presses (<see cref="TakashiStyle"/>). The buttons give the same moves by phase, so that whoever presses one gets a drawing of his and never a blow of the
        /// katana's: P what he begins with, P + forward or down what opens a guard, K the near one, S the long one, S + up against a jump.
        /// </summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air || b is not (Btn.P or Btn.K or Btn.S)) return null;
            int phase = self?.Phases?.Worn ?? 0;
            MoveDef Of(string hero, string flow, string giant, string silence) => phase switch { 0 => Art(hero), 1 => Art(flow), 2 => First(giant, hero), _ => First(silence, flow) };
            return b switch
            {
                _ when dy > 0 => Of(TakashiAbilities.Crescent, TakashiAbilities.RisingCut, TakashiAbilities.GateKicker, TakashiAbilities.RisingSun),
                Btn.P when dy < 0 || fwd > 0 => Of(TakashiAbilities.Reaping, TakashiAbilities.LowCut, TakashiAbilities.Reaping, TakashiAbilities.FracturedHorizon),
                Btn.P => Of(TakashiAbilities.Flurry, TakashiAbilities.MasterCut, TakashiAbilities.Flurry, TakashiAbilities.SolarCuts),
                Btn.K => Of(TakashiAbilities.Collarbone, TakashiAbilities.ElbowTurn, TakashiAbilities.Collarbone, TakashiAbilities.VoidHeel),
                _ => Of(TakashiAbilities.FlyingKnee, TakashiAbilities.LungeThrust, TakashiAbilities.Tsunami, TakashiAbilities.FlashStep),
            };
        }

        public override IEnumerable<MoveDef> Own
        {
            get
            {
                foreach (string id in new[] { TakashiAbilities.Crescent, TakashiAbilities.RisingCut, TakashiAbilities.RisingSun, TakashiAbilities.Reaping, TakashiAbilities.LowCut, TakashiAbilities.Flurry,
                    TakashiAbilities.MasterCut, TakashiAbilities.SolarCuts, TakashiAbilities.Collarbone, TakashiAbilities.ElbowTurn, TakashiAbilities.VoidHeel, TakashiAbilities.FlyingKnee,
                    TakashiAbilities.LungeThrust, TakashiAbilities.FlashStep })
                    if (Art(id) is { } m) yield return m;
            }
        }

        /// <summary>One blow for each occasion, for an AI without his style. With it none of these comes up: every decision ends in a rule of his.</summary>
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("the hands, or the cuts", Touch, new PatternStep(Btn.P)),
            new AttackPattern("open the guard", Guards, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
            new AttackPattern("the long one", Long, new PatternStep(Btn.S)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.P, vertical: -1, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Touch = new(3f, 1.5f, 40), Guards = new(3f, 1.5f, 70), Long = new(2f, 3.4f, 90);
    }

    /// <summary>
    /// How a blow of Takashi's is written: where it lands comes from the table the drawings are made by (Tools/kage_combat/characters/takashi_contract.py), reach ahead of his feet and height over the deck,
    /// in metres of the game. The line of the blow goes exactly there whatever the hidden skeleton does.
    /// </summary>
    static class TakashiLines
    {
        static readonly HitPoint[] Body = { HitPoint.Ring }, Edge = { HitPoint.Blade, HitPoint.Ring };

        static HitWindow Last(MoveDef m) => m.hits[m.hits.Count - 1];

        /// <summary>
        /// A blow with his body, from his trunk out to (<paramref name="reach"/>, <paramref name="height"/>). One that goes on into another holds Kage where he is; the <paramref name="last"/> has his weight
        /// behind it. <paramref name="push"/>: metres a second Kage is thrown back with, when it is not what its weight says.
        /// </summary>
        internal static MoveDef Blow(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, StrikeVector way, bool last = true, bool launch = false, bool down = false,
            float posture = 1f, float push = -1f, float radius = .13f)
        {
            float back = push >= 0f ? push : last ? 2.8f : .5f;
            m.Hit(from, to, Body, dmg, level, new Vector2(back, launch ? 5.6f : down ? 1.4f : last ? .3f : 0f), stun: last ? 25 : 21, hitstop: last ? 9 : 5, shake: last ? .24f : .12f, knockdown: down,
                launch: launch, heavy: last, radius: radius, postureMul: posture).Vector(way);
            Vector2 end = new(reach, height);
            // a fist or a knee that goes up strikes all the way: from the belly of whoever stands against him, and not only where it ends, which for an uppercut is over Kage's head
            Vector2 root = way == StrikeVector.Upward ? new(reach * .8f, Mathf.Clamp(height - 1f, .55f, 1f)) : new(.08f, Mathf.Lerp(1.15f, height, .7f));
            Last(m).line = _ => (root, end);
            return m;
        }

        /// <summary>
        /// A cut of the ring-guard sword whose point ends at (<paramref name="reach"/>, <paramref name="height"/>). <paramref name="sweep"/>: the degrees the edge comes through to get there over the window, from
        /// above with a plus, from below with a minus; 0 for a level cut or a thrust. Nearer to him than <paramref name="inside"/> metres a level one passes by.
        /// </summary>
        internal static MoveDef Cut(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, StrikeVector way, float sweep = 0f, bool last = true, bool launch = false,
            bool down = false, float posture = 1.2f, float push = -1f, float inside = .45f, float radius = .10f)
        {
            float back = push >= 0f ? push : last ? 2.8f : .6f;
            m.Hit(from, to, Edge, dmg, level, new Vector2(back, launch ? 5.6f : down ? 1.5f : last ? .4f : 0f), stun: last ? 27 : 22, hitstop: last ? 10 : 6, shake: last ? .28f : .14f, knockdown: down,
                launch: launch, heavy: last, radius: radius, postureMul: posture).Vector(way).Segment(.12f, 1f);
            Vector2 shoulder = new(.12f, 1.45f), end = new(reach, height), arm = end - shoulder;
            float length = arm.magnitude, angle = Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg;
            Last(m).line = f =>
            {
                float u = Mathf.Clamp01((f - from) / Mathf.Max(1f, to - from));
                var dir = KMath.Dir(angle + sweep * (1f - u));
                return (shoulder + dir * inside, shoulder + dir * length);
            };
            return m;
        }

        /// <summary>Kage's Ring line is counted with the sword's: it clashes, chips and sounds as one. For a blow of the blade made with <see cref="Blow"/>.</summary>
        internal static MoveDef Steel(this MoveDef m) { Last(m).sword = true; return m; }
        /// <summary>The blow just added stands out of every guard but not out of a parry: the crimson and gold glint goes before it.</summary>
        internal static MoveDef NoGuard(this MoveDef m) { Last(m).unguardable = true; return m; }
    }
}
