using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's buttons, and the poses and the lines of his blows that all his abilities share (<see cref="RemAbilities"/>). The move sheet is docs/act4-sprite-moves/corrupted_rem.md.
    /// </summary>
    public sealed partial class CorruptedRemMoves : FoeMoves
    {
        /// <summary>Zankyō from his fist to its point, metres.</summary>
        public const float BladeLength = 1.05f;

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        internal static Pose Wide() => P().Hip(0f, -.14f, -2f).Chest(-4f).Head(3f).Feet(.40f, -.42f);
        internal static Pose Coiled() => P().Hip(-.08f, -.20f, 8f).Chest(12f).Head(-7f).Feet(.38f, -.42f);
        internal static Pose Driven() => P().Hip(.16f, -.20f, -11f).Chest(-21f).Head(12f).Feet(.52f, -.44f);
        internal static Pose Deep() => P().Hip(.10f, -.36f, -10f).Chest(-26f).Head(15f).Feet(.52f, -.48f);
        internal static Pose Tall() => P().Hip(0f, -.06f, 4f).Chest(9f).Head(-7f).Feet(.34f, -.34f);
        internal static Pose Leaning() => P().Hip(-.05f, -.06f, 11f).Chest(18f).Head(-8f).FootF(-.06f, .13f);
        /// <summary>He hangs over the deck, his feet under him.</summary>
        internal static Pose Afloat() => P().Hip(0f, .12f, -4f).Chest(-8f).Head(4f).LegN(18f, -34f, -20f).LegF(-6f, -28f, -24f);
        /// <summary>The sword in his right hand at (<paramref name="x"/>, <paramref name="y"/>), the blade at <paramref name="blade"/> degrees, and the left hand, which is the claw's, wherever it is.</summary>
        internal static Pose One(Pose p, float x, float y, float blade, float nx = -.18f, float ny = .92f) => p.HandF(x, y).Blade(blade).HandN(nx, ny);
        /// <summary>The sword so that its point is <paramref name="reach"/> ahead and <paramref name="height"/> up in metres of the game, as the contract's table has it, the blade at <paramref name="angle"/>.</summary>
        internal static Pose Point(Pose p, float reach, float height, float angle, float nx = -.20f, float ny = .96f)
        {
            var hand = new Vector2(reach, height) / CorruptedRem.BodyScale - KMath.Dir(angle) * BladeLength;
            return One(p, hand.x, hand.y, angle, nx, ny);
        }
        /// <summary>The left hand out at (<paramref name="reach"/>, <paramref name="height"/>), as far as an arm goes: the claw on it does the rest. The sword is held back.</summary>
        internal static Pose Hand(Pose p, float reach, float height) => One(p, -.20f, 1.02f, 196f, Mathf.Min(.66f, reach), Mathf.Clamp(height, .45f, 1.6f));

        /// <summary>His stances: the family's in the first phase, lower and with the left hand out in the second, and over the deck in the last.</summary>
        internal static Pose Family() => One(Wide(), .24f, .94f, 34f);
        internal static Pose Scarred() => One(Wide().Hip(0f, -.18f, 2f), .14f, .90f, -18f, .26f, 1.02f);
        internal static Pose Hovering() => One(Afloat(), -.10f, .92f, -38f, .30f, 1.06f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new CorruptedRemMoves(family);

        CorruptedRemMoves(MoveSet family) : base(family) => RemAbilities.Register();

        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;
        static MoveDef First(params string[] ids) { foreach (string id in ids) if (Art(id) is { } m) return m; return null; }

        /// <summary>
        /// Every move of his is an ability that his style presses (<see cref="CorruptedRemStyle"/>). The buttons give the same moves by phase, so that whoever presses one gets a drawing of his and never a blow of
        /// the katana's: P what he begins with, P + forward or down what opens a guard, K the near one, S the long one, S + up against a jump.
        /// </summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air || b is not (Btn.P or Btn.K or Btn.S)) return null;
            int phase = self?.Phases?.Worn ?? 0;
            MoveDef Of(string half, string scars, string hollow) => phase switch { 0 => Art(half), 1 => First(scars, half), _ => First(hollow, scars, half) };
            return b switch
            {
                _ when dy > 0 => Of(RemAbilities.ArmadaSweep, RemAbilities.HollowEchoCut, RemAbilities.RiftRend),
                Btn.P when dy < 0 || fwd > 0 => Of(RemAbilities.SplitDiscipline, RemAbilities.MemoryRewind, RemAbilities.ZeroPointFlurry),
                Btn.P => Of(RemAbilities.SwallowRush, RemAbilities.ThunderStep, RemAbilities.ZeroPointFlurry),
                Btn.K => Of(RemAbilities.HiltCheck, RemAbilities.HiltCheck, RemAbilities.HiltCheck),
                _ => Of(RemAbilities.CrescentVault, RemAbilities.VioletSkyfall, RemAbilities.PhantomPredation),
            };
        }

        public override IEnumerable<MoveDef> Own
        {
            get
            {
                foreach (string id in new[] { RemAbilities.ArmadaSweep, RemAbilities.HollowEchoCut, RemAbilities.RiftRend, RemAbilities.SplitDiscipline, RemAbilities.MemoryRewind, RemAbilities.ZeroPointFlurry,
                    RemAbilities.SwallowRush, RemAbilities.ThunderStep, RemAbilities.HiltCheck, RemAbilities.CrescentVault, RemAbilities.VioletSkyfall, RemAbilities.PhantomPredation })
                    if (Art(id) is { } m) yield return m;
            }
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
    /// the deck, in metres of the game. The line of the blow goes exactly there whatever the hidden skeleton does. <see cref="Cut"/> and <see cref="Blow"/> are steel and can be guarded and parried,
    /// <see cref="Claw"/> can be neither. Each of them plays its own warning cue and the cue of its blow (<see cref="RemCues"/>), so that the colour can never say something else than the blow does.
    /// </summary>
    static class RemLines
    {
        static readonly HitPoint[] Body = { HitPoint.Ring }, Edge = { HitPoint.Blade, HitPoint.Ring };
        /// <summary>Frames before a blow that its glint shows, and the same for the claw.</summary>
        internal const int SteelWarns = 10, ClawWarns = 16;

        static HitWindow Last(MoveDef m) => m.hits[m.hits.Count - 1];

        static StrikeVector Of(RemWay? way, HitLevel level) => (way ?? (level == HitLevel.Overhead ? RemWay.Down : level == HitLevel.Low ? RemWay.Low : RemWay.Level)) switch
        {
            RemWay.Thrust => StrikeVector.Thrust, RemWay.Down => StrikeVector.HighOverhead, RemWay.Up => StrikeVector.Upward, RemWay.Low => StrikeVector.Low, _ => StrikeVector.Mid,
        };

        /// <summary>
        /// A blow with his body (hilt, foot, knee, palm), from his trunk out to (<paramref name="reach"/>, <paramref name="height"/>). One that goes on into another holds Kage where he is; the
        /// <paramref name="last"/> has his weight behind it. <paramref name="push"/>: metres a second Kage is thrown back with, when it is not what its weight says. <paramref name="stun"/>: the frames he reels,
        /// where the next blow of the string is held back and he must be free again before it.
        /// </summary>
        internal static MoveDef Blow(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, bool last = true, bool launch = false, bool down = false,
            float posture = 1f, float push = -1f, float radius = .13f, int stun = 0)
        {
            float back = push >= 0f ? push : last ? 2.6f : .5f;
            m.Hit(from, to, Body, dmg, level, new Vector2(back, launch ? 5.4f : down ? 1.4f : last ? .3f : 0f), stun: stun > 0 ? stun : last ? 25 : 21, hitstop: last ? 9 : 5, shake: last ? .24f : .12f, knockdown: down,
                launch: launch, heavy: last, radius: radius, postureMul: posture).Vector(Of(way, level));
            Vector2 root = way == RemWay.Up ? new(reach * .8f, Mathf.Clamp(height - 1f, .55f, 1f)) : new(.08f, Mathf.Lerp(1.15f, height, .7f)), end = new(reach, height);
            Last(m).line = _ => (root, end);
            return m.Mark(Mathf.Max(2, from - SteelWarns), RemCues.SteelGlint);
        }

        /// <summary>
        /// A cut of his sword whose point ends at (<paramref name="reach"/>, <paramref name="height"/>). <paramref name="sweep"/>: the degrees the edge comes through to get there over the window, from above
        /// with a plus, from below with a minus; 0 for a level cut or a thrust. Nearer to him than <paramref name="inside"/> metres a level one passes by.
        /// </summary>
        internal static MoveDef Cut(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, float sweep = 0f, bool last = true, bool launch = false,
            bool down = false, float posture = 1.2f, float push = -1f, float inside = .30f, float radius = .10f, int stun = 0)
        {
            float back = push >= 0f ? push : last ? 2.6f : .6f;
            m.Hit(from, to, Edge, dmg, level, new Vector2(back, launch ? 5.4f : down ? 1.5f : last ? .4f : 0f), stun: stun > 0 ? stun : last ? 26 : 22, hitstop: last ? 10 : 6, shake: last ? .28f : .14f, knockdown: down,
                launch: launch, heavy: last, radius: radius, postureMul: posture).Vector(Of(way, level)).Segment(.12f, 1f);
            Vector2 shoulder = new(.10f, 1.35f), end = new(reach, height), arm = end - shoulder;
            float length = arm.magnitude, angle = Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg;
            Last(m).line = f =>
            {
                float u = Mathf.Clamp01((f - from) / Mathf.Max(1f, to - from));
                var dir = KMath.Dir(angle + sweep * (1f - u));
                return (shoulder + dir * inside, shoulder + dir * length);
            };
            return m.Mark(Mathf.Max(2, from - SteelWarns), RemCues.SteelGlint).Mark(from, RemCues.SteelArc);
        }

        /// <summary>
        /// A tear of the claw on his left hand, out to (<paramref name="reach"/>, <paramref name="height"/>). Neither a guard nor a parry stops it, nor does a counter stance of Kage's: it is jumped, rolled
        /// through or left. <paramref name="level"/> is where it goes, for whoever reads the move; what it is, is <see cref="HitLevel.Unblockable"/>.
        /// </summary>
        internal static MoveDef Claw(this MoveDef m, int from, int to, HitLevel level, int dmg, float reach, float height, RemWay? way = null, bool last = true, bool launch = false,
            bool down = false, float push = -1f, float radius = .13f, int warns = ClawWarns, int stun = 0)
        {
            float back = push >= 0f ? push : last ? 2.8f : .6f;
            m.Hit(from, to, Body, dmg, level, new Vector2(back, launch ? 5.4f : down ? 1.5f : last ? .4f : 0f), stun: stun > 0 ? stun : last ? 26 : 22, hitstop: last ? 10 : 6, shake: last ? .30f : .16f, knockdown: down,
                launch: launch, heavy: last, radius: radius).Vector(Of(way, level));
            // along the deck it is low from his feet on; any other goes out from his shoulder
            Vector2 root = level == HitLevel.Low ? new(.15f, height + .08f) : new(.08f, Mathf.Lerp(1.25f, height, .5f)), end = new(reach, height);
            Last(m).line = _ => (root, end);
            return m.NoStopping().Mark(Mathf.Max(2, from - warns), RemCues.ClawWarns).Mark(from, RemCues.ClawTear);
        }

        /// <summary>The blow just added is stopped by nothing, whatever it is made with: no guard, no parry. Its colour is the claw's, so the glint of steel before it is taken away and the claw's comes in its place, unless the move gives its own warning.</summary>
        internal static MoveDef NoStopping(this MoveDef m, bool warns = true)
        {
            var w = Last(m);
            w.level = HitLevel.Unblockable;
            int glint = Mathf.Max(2, w.from - SteelWarns);
            if (m.cues.RemoveAll(c => c.cue == RemCues.SteelGlint && c.frame == glint) > 0 && warns) m.Mark(Mathf.Max(2, w.from - ClawWarns), RemCues.ClawWarns);
            return m;
        }

        /// <summary>The trail of the sword over the frames of a cut.</summary>
        internal static MoveDef Shines(this MoveDef m, int from, int to) => m.Fx(from - 2, to + 1, FxKind.TrailBlade);
    }
}
