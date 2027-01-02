using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's buttons, and the poses and the lines of his blows that all his abilities share (<see cref="RemAbilities"/>). He has no sword. The move sheet is docs/act4-sprite-moves/corrupted_rem.md.
    /// </summary>
    public sealed partial class CorruptedRemMoves : FoeMoves
    {
        // ---------------------------------------------------------------- the body, hidden under his drawings. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        internal static Pose Wide() => P().Hip(0f, -.18f, -4f).Chest(-9f).Head(6f).Feet(.42f, -.44f);
        internal static Pose Coiled() => P().Hip(-.08f, -.24f, 8f).Chest(12f).Head(-7f).Feet(.38f, -.42f);
        internal static Pose Driven() => P().Hip(.16f, -.20f, -11f).Chest(-21f).Head(12f).Feet(.52f, -.44f);
        internal static Pose Deep() => P().Hip(.10f, -.40f, -10f).Chest(-28f).Head(16f).Feet(.52f, -.48f);
        internal static Pose Tall() => P().Hip(0f, -.06f, 4f).Chest(9f).Head(-7f).Feet(.34f, -.34f);
        internal static Pose Leaning() => P().Hip(-.05f, -.06f, 11f).Chest(18f).Head(-8f).FootF(-.06f, .13f);
        /// <summary>On all fours.</summary>
        internal static Pose Fours() => P().Hip(-.06f, -.52f, -30f).Chest(-44f).Head(36f).Feet(.30f, -.56f);
        /// <summary>He hangs over the deck, his feet under him.</summary>
        internal static Pose Afloat() => P().Hip(0f, .12f, -4f).Chest(-8f).Head(4f).LegN(18f, -34f, -20f).LegF(-6f, -28f, -24f);
        /// <summary>His left hand, the claw's, and his right one, metres ahead of him and up.</summary>
        internal static Pose Hands(Pose p, float leftX, float leftY, float rightX, float rightY) => p.HandN(leftX, leftY).HandF(rightX, rightY);
        /// <summary>The left hand out at (<paramref name="reach"/>, <paramref name="height"/>), as far as an arm goes: the claw on it does the rest. The right one is held back.</summary>
        internal static Pose Claw(Pose p, float reach, float height) => Hands(p, Mathf.Min(.66f, reach), Mathf.Clamp(height, .30f, 1.9f), -.24f, 1.02f);
        /// <summary>The right fist out there, the left hand back.</summary>
        internal static Pose Fist(Pose p, float reach, float height) => Hands(p, -.20f, 1.12f, Mathf.Min(.72f, reach), Mathf.Clamp(height, .30f, 1.9f));

        /// <summary>His three stances.</summary>
        internal static Pose Prowls() => Hands(Wide(), .42f, 1.02f, -.20f, .82f);
        internal static Pose Looms() => Hands(Wide().Hip(0f, -.26f, -6f).Chest(-16f).Head(12f), .46f, .56f, -.24f, .78f);
        internal static Pose Hangs() => Hands(Afloat(), .52f, 1.10f, -.30f, .90f);
        /// <summary>The one of a phase, for the last key of a move that more than one of them has: the sprites take care of themselves, this is for the hidden body.</summary>
        internal static Pose Stands(int phase = 0) => phase switch { 0 => Prowls(), 1 => Looms(), _ => Hangs() };

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new CorruptedRemMoves(family);

        CorruptedRemMoves(MoveSet family) : base(family) => RemAbilities.Register();

        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;
        static MoveDef First(params string[] ids) { foreach (string id in ids) if (Art(id) is { } m) return m; return null; }

        static readonly string[] Buttons =
        {
            RemAbilities.ClawRend, RemAbilities.QuadFlurry, RemAbilities.ElbowRush, RemAbilities.FlyingKnee, RemAbilities.SpiderSweep, RemAbilities.FlipCrush, RemAbilities.MutantPunch, RemAbilities.TwinImpale,
            RemAbilities.ShadowLeap, RemAbilities.VoidBlinkFlurry, RemAbilities.VoidNodeBlitz,
        };

        /// <summary>
        /// Every move of his is an ability that his style presses (<see cref="CorruptedRemStyle"/>). The buttons give the same moves by phase, so that whoever presses one gets a drawing of his and never a blow of
        /// the family's: P what he begins with, P + forward or down what opens a guard, K the near one, S the long one, S + up against a jump.
        /// </summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air || b is not (Btn.P or Btn.K or Btn.S)) return null;
            int phase = self?.Phases?.Worn ?? 0;
            MoveDef Of(string predator, string arise, string eclipse) => phase switch { 0 => Art(predator), 1 => First(arise, predator), _ => First(eclipse, arise, predator) };
            return b switch
            {
                _ when dy > 0 => Of(RemAbilities.FlipCrush, RemAbilities.ShadowLeap, RemAbilities.TwinImpale),
                Btn.P when dy < 0 || fwd > 0 => Of(RemAbilities.ElbowRush, RemAbilities.TwinImpale, RemAbilities.TwinImpale),
                Btn.P => Of(RemAbilities.ClawRend, RemAbilities.ClawRend, RemAbilities.ClawRend),
                Btn.K => Of(RemAbilities.SpiderSweep, RemAbilities.SpiderSweep, RemAbilities.TwinImpale),
                _ => Of(RemAbilities.FlyingKnee, RemAbilities.MutantPunch, RemAbilities.VoidBlinkFlurry),
            };
        }

        public override IEnumerable<MoveDef> Own
        {
            get { foreach (string id in Buttons) if (Art(id) is { } m) yield return m; }
        }

        /// <summary>One blow for each occasion, for an AI without his style. With it none of these comes up: every decision ends in a rule of his.</summary>
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("the string", Touch, new PatternStep(Btn.P)),
            new AttackPattern("open the guard", Guards, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
            new AttackPattern("the long one", Long, new PatternStep(Btn.S)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
            new AttackPattern("close", t.wake, new PatternStep(Btn.K)),
        };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Touch = new(3f, 1.7f, 40), Guards = new(3f, 1.7f, 70), Long = new(2f, 3.4f, 90);
    }

    /// <summary>
    /// Which way a blow of his goes. A type of its own, so that <see cref="RemLines"/> and <see cref="TakashiLines"/>, whose methods have the same names, are never taken for one another. Left out, it follows from
    /// the blow's <see cref="HitLevel"/>: an overhead comes down, a low one goes along the deck, any other is level.
    /// </summary>
    enum RemWay { Level, Thrust, Down, Up, Low }

    /// <summary>
    /// How a blow of Corrupted Rem's is written: where it lands comes from the table the drawings are made by (Tools/kage_combat/characters/corrupted_rem_contract.py), reach ahead of his feet and height over
    /// the deck, in metres of the game. The line of the blow goes exactly there whatever the hidden skeleton does.
    /// <list type="bullet">
    /// <item><see cref="Blow"/>: his body, a fist to a heel. Pale: guarded and parried.</item>
    /// <item><see cref="Rend"/>: the claw of light that runs out from his hand. Pale as well.</item>
    /// <item><see cref="Doom"/>: nothing stops it, whatever it is made with. Magenta: jumped, rolled through or left.</item>
    /// </list>
    /// Each of them plays its own warning and the cue of its blow (<see cref="RemCues"/>), so that the colour can never say something else than the blow does.
    /// </summary>
    static class RemLines
    {
        static readonly HitPoint[] Body = { HitPoint.Ring };
        /// <summary>Frames before a blow that its star shows, and the same for what nothing stops.</summary>
        internal const int PaleWarns = 10, DoomWarns = 20;

        static HitWindow Last(MoveDef m) => m.hits[m.hits.Count - 1];

        static StrikeVector Of(RemWay? way, HitLevel level) => (way ?? (level == HitLevel.Overhead ? RemWay.Down : level == HitLevel.Low ? RemWay.Low : RemWay.Level)) switch
        {
            RemWay.Thrust => StrikeVector.Thrust, RemWay.Down => StrikeVector.HighOverhead, RemWay.Up => StrikeVector.Upward, RemWay.Low => StrikeVector.Low, _ => StrikeVector.Mid,
        };

        /// <summary>
        /// A blow with his body, from his trunk out to (<paramref name="reach"/>, <paramref name="height"/>). One that goes on into another holds Kage where he is; the <paramref name="last"/> has his weight
        /// behind it. <paramref name="push"/>: metres a second Kage is thrown back with, when it is not what its weight says. <paramref name="stun"/>: the frames he reels, where the next blow of the string is
        /// held back and he must be free again before it.
        /// </summary>
        internal static MoveDef Blow(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, bool last = true, bool launch = false, bool down = false,
            float posture = 1f, float push = -1f, float radius = .13f, int stun = 0) =>
            Lands(m, from, to, level, dmg, reach, height, way, last, launch, down, posture, push, radius, stun, .10f).Mark(Mathf.Max(2, from - PaleWarns), RemCues.PaleTell).Mark(from, RemCues.BodyBlow);

        /// <summary>A tear of the claw, out to (<paramref name="reach"/>, <paramref name="height"/>). It can be guarded and parried.</summary>
        internal static MoveDef Rend(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, bool last = true, bool launch = false, bool down = false,
            float posture = 1.2f, float push = -1f, float radius = .14f, int stun = 0) =>
            Lands(m, from, to, level, dmg, reach, height, way, last, launch, down, posture, push, radius, stun, .22f).Mark(Mathf.Max(2, from - PaleWarns), RemCues.PaleTell).Mark(from, RemCues.ClawTear);

        /// <summary>A blow that neither a guard nor a parry stops, nor a counter stance of Kage's. <paramref name="level"/> is where it goes, for whoever reads the move; what it is, is <see cref="HitLevel.Unblockable"/>.</summary>
        internal static MoveDef Doom(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, bool last = true, bool launch = false, bool down = false,
            float push = -1f, float radius = .14f, int warns = DoomWarns, int stun = 0)
        {
            Lands(m, from, to, level, dmg, reach, height, way, last, launch, down, 1f, push, radius, stun, .30f).Mark(Mathf.Max(2, from - warns), RemCues.DoomTell).Mark(from, RemCues.DoomTear);
            Last(m).level = HitLevel.Unblockable;
            return m;
        }

        static MoveDef Lands(MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way, bool last, bool launch, bool down, float posture, float push, float radius, int stun, float shake)
        {
            float back = push >= 0f ? push : last ? 2.7f : .5f;
            m.Hit(from, to, Body, dmg, level, new Vector2(back, launch ? 5.4f : down ? 1.5f : last ? .3f : 0f), stun: stun > 0 ? stun : last ? 26 : 21, hitstop: last ? 10 : 5, shake: last ? .16f + shake * .5f : .08f + shake * .25f,
                knockdown: down, launch: launch, heavy: last, radius: radius, postureMul: posture).Vector(Of(way, level));
            // along the deck it is low from his feet on; one from below comes up before him; any other goes out from his trunk
            Vector2 root = level == HitLevel.Low ? new(.15f, height + .06f) : way == RemWay.Up ? new(reach * .8f, Mathf.Clamp(height - 1f, .55f, 1f)) : new(.08f, Mathf.Lerp(1.2f, height, .6f)), end = new(reach, height);
            Last(m).line = _ => (root, end);
            return m;
        }
    }
}
