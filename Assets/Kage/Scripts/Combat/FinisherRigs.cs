using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Kage's finishers look like on his skeleton (<see cref="Finishers"/>), before a drawing of them exists or where his set has none: the
    /// weapon family's own blows, shifted so that each lands on its finisher's frame, and poses of the finisher's own between them, for the
    /// stomp, the flourish, the vault, the dive, the leap and the landing. Frames are the finisher's at 60 a second; a drawing retimes them.
    /// </summary>
    public static class FinisherRigs
    {
        /// <summary>Move frames of the spear's, the hammer's, the chain's, the yari's and the leg combo's (5.6, 5, 5, 5.2 and 2.2 seconds).</summary>
        public const int SpearTotal = 336, HammerTotal = 300, ChainTotal = 300, PillarTotal = 312, LegTotal = 132;

        /// <summary>One blow taken from a move: the move's first hit lands on <see cref="blow"/>, and only its keys inside (from, to] are kept.</summary>
        public struct Blow
        {
            public MoveDef move;
            /// <summary>The finisher's blow it is, or -1 for a frame of its own (<see cref="at"/>).</summary>
            public int blow, at;
            public int from, to;
            /// <summary>Degrees added to the weapon's angle in every key of it: whole turns, so it carries on round the way the last piece left it.</summary>
            public float turn;
        }

        /// <summary>The skeleton's keys of one finisher.</summary>
        public sealed class Parts
        {
            public readonly List<Blow> blows = new();
            public readonly List<(int frame, Pose pose, Ease ease)> keys = new();
            public readonly List<(int from, int to, FxKind kind)> trails = new();
            public readonly List<(int frame, float metres, float angle, float bow, Ease ease)> chain = new();
            /// <summary>The pose it ends on; null: the stance.</summary>
            public Pose end;

            /// <summary>
            /// <paramref name="move"/>'s first hit on blow <paramref name="blow"/>. With no window, its keys run until two frames before the next
            /// blow, as the katana's pieces always have.
            /// </summary>
            public Parts Strike(MoveDef move, int blow, int from = int.MinValue, int to = int.MaxValue, float turn = 0f)
            {
                blows.Add(new Blow { move = move, blow = blow, at = -1, from = from, to = to, turn = turn });
                return this;
            }

            public Parts Key(int frame, Pose pose, Ease ease = Ease.OutQuad)
            {
                keys.Add((frame, pose, ease));
                return this;
            }

            public Parts Trail(int from, int to, FxKind kind = FxKind.TrailBlade)
            {
                trails.Add((from, to, kind));
                return this;
            }

            public Parts Chain(int frame, float metres, float angle, float bow = 0f, Ease ease = Ease.OutQuad)
            {
                chain.Add((frame, metres, angle, bow, ease));
                return this;
            }

            public Parts End(Pose pose)
            {
                end = pose;
                return this;
            }
        }

        static KatanaMoves _katana;
        static SpearMoves _spear;
        static HammerMoves _hammer;
        static ChainMoves _chain;
        static TwinMoves _twin;
        static CleaverMoves _cleaver;
        static TachiMoves _tachi;

        static KatanaMoves KatanaSet => _katana ??= KatanaMoves.Build();
        static SpearMoves SpearSet => _spear ??= SpearMoves.Build(KatanaSet);
        static HammerMoves HammerSet => _hammer ??= new HammerMoves(CleaverMoves.Build(KatanaSet));
        static ChainMoves ChainSet => _chain ??= ChainMoves.Build(KatanaSet);

        /// <summary>The move sets a chained execution takes its blows from, each built when it is first asked for.</summary>
        internal readonly struct Sets
        {
            public KatanaMoves katana => KatanaSet;
            public TwinMoves twin => _twin ??= TwinMoves.Build(KatanaSet);
            public SpearMoves spear => SpearSet;
            public ChainMoves chain => ChainSet;
            public CleaverMoves cleaver => _cleaver ??= CleaverMoves.Build(KatanaSet);
            public TachiMoves tachi => _tachi ??= TachiMoves.Build(KatanaSet);
        }

        /// <summary>
        /// A chained execution on his skeleton: a move of the weapon's own for each blow, from just after the blow before it, so that a heavy windup does not
        /// reach back into it.
        /// </summary>
        internal static Parts Kill(int[] frames, System.Func<Sets, MoveDef[]> moves)
        {
            var parts = new Parts();
            var list = moves(default);
            for (int i = 0; i < list.Length; i++)
                parts.Strike(list[i], i, i > 0 ? frames[i - 1] + 3 : int.MinValue, i + 1 < list.Length ? frames[i] + 5 : int.MaxValue);
            return parts;
        }

        /// <summary>The first four: one katana move a blow, each running to just before the next, as they always have.</summary>
        public static Parts Katana(System.Func<KatanaMoves, (MoveDef move, int at)[]> pieces)
        {
            var parts = new Parts();
            var list = pieces(KatanaSet);
            for (int i = 0; i < list.Length; i++) parts.Strike(list[i].move, i);
            return parts;
        }

        static Pose P() => new Pose();

        /// <summary>Both hands on the haft: the far hand at (x, y), the weapon at <paramref name="blade"/> degrees, run through the hand by <paramref name="slide"/>.</summary>
        static Pose Held(Pose p, float x, float y, float blade, float slide = 0f)
        {
            p.HandF(x, y).Blade(blade).Grip();
            if (slide != 0f) p.ShaftSlide(slide);
            return p;
        }

        // ------------------------------------------------------------------------------------------------ the spear

        /// <summary>
        /// The spear's (FinisherSpearImpale): the knee up and the stomp (24); down low, then the spear whipped up overhead and dropped low again;
        /// the rising slash off the deck (88), Mizuchi's Crescent Whip-Cleave (112), a wide level sweep (140) and the Dragon Piercer low through
        /// him (168); the point planted, up the shaft and off it, turning over at the top, down head first with it (260); onto the butt, a
        /// backflip off it with empty hands, the three-point landing (300) and up onto one knee.
        /// </summary>
        public static Parts Spear()
        {
            var s = SpearSet;
            return new Parts()
                // the knee comes up, the spear steep in both hands
                .Key(8, Held(P().Hip(0.02f, -0.14f, -4f).Chest(-12f).Head(8f).Feet(0.34f, -0.32f), 0.32f, 1.0f, 22f))
                .Key(18, Held(P().Hip(-0.02f, -0.03f, 6f).Chest(4f).Head(-4f).LegN(98f, -108f, 8f).FootF(-0.16f, 0.13f), 0.24f, 1.26f, 72f), Ease.OutCubic)
                // the stomp: the whole of him behind the heel
                .Key(24, Held(P().Hip(0.08f, -0.3f, -8f).Chest(-22f).Head(14f).FootN(0.44f, 0.13f).FootF(-0.34f, 0.15f, -22f), 0.32f, 0.92f, -6f), Ease.InCubic)
                .Key(30, Held(P().Hip(0.08f, -0.34f, -8f).Chest(-26f).Head(16f).FootN(0.44f, 0.13f).FootF(-0.34f, 0.15f, -22f), 0.34f, 0.84f, -10f))
                // down low, the point by the deck
                .Key(44, Held(P().Hip(0.02f, -0.44f, -4f).Chest(-32f).Head(20f).FootN(0.42f, 0.13f).FootF(-0.44f, 0.15f, -34f), 0.38f, 0.52f, -16f), Ease.InOutQuad)
                // up out of it, the spear whipped from low to high and over his head
                .Key(56, Held(P().Hip(0.04f, -0.2f, -2f).Chest(-8f).Head(4f).Feet(0.34f, -0.32f), 0.3f, 1.5f, 80f), Ease.OutCubic)
                .Key(66, Held(P().Hip(0.02f, -0.06f, 2f).Chest(6f).Head(-6f).Feet(0.3f, -0.3f), 0.06f, 1.76f, 128f), Ease.OutQuad)
                // and dropped low ahead for the rising slash
                .Key(80, Held(P().Hip(0.06f, -0.34f, -6f).Chest(-26f).Head(16f).FootN(0.4f, 0.13f).FootF(-0.32f, 0.15f, -26f), 0.4f, 0.62f, -28f), Ease.InOutQuad)
                .Key(88, Held(P().Hip(0.12f, -0.12f, -4f).Chest(-6f).Head(4f).Feet(0.42f, -0.28f), 0.42f, 1.32f, 58f, 0.12f), Ease.OutExpo)
                .Key(96, Held(P().Hip(0.12f, -0.1f, -2f).Chest(-2f).Head(2f).Feet(0.42f, -0.28f), 0.3f, 1.52f, 78f), Ease.OutQuad)
                .Trail(82, 92)
                .Strike(s.crescentCleave, 2, from: 100, to: 126)
                // the level sweep: wound round behind him, and out flat across the foe
                .Key(132, Held(P().Hip(-0.06f, -0.16f, 8f).Chest(10f).Head(-6f).Feet(0.3f, -0.36f), -0.02f, 1.12f, 172f, -0.55f), Ease.OutQuad)
                .Key(140, Held(P().Hip(0.16f, -0.2f, -12f).Chest(-20f).Head(10f).Feet(0.46f, -0.3f), 0.55f, 1.02f, 2f, 0.3f), Ease.OutExpo)
                .Key(146, Held(P().Hip(0.16f, -0.2f, -12f).Chest(-22f).Head(10f).Feet(0.46f, -0.3f), 0.5f, 1.0f, -6f, 0.24f))
                .Trail(134, 144)
                .Strike(s.lunge, 4, from: 152, to: 186)
                // the point planted in the deck ahead of him, and down on his heels to spring
                .Key(194, Held(P().Hip(0.08f, -0.2f, -8f).Chest(-16f).Head(10f).Feet(0.38f, -0.3f), 0.45f, 1.05f, -64f), Ease.InOutQuad)
                .Key(202, Held(P().Hip(0.04f, -0.36f, -6f).Chest(-24f).Head(14f).FootN(0.36f, 0.13f).FootF(-0.3f, 0.15f, -26f), 0.48f, 1.2f, -72f))
                // up the planted shaft, his knees tucked to it
                .Key(214, Held(P().Hip(-0.02f, 0.02f, -18f).Chest(-16f).Head(10f).LegN(78f, -104f).LegF(46f, -96f), 0.3f, 1.25f, -88f, 0.5f), Ease.OutQuad)
                // pulled free and swung up with him
                .Key(228, Held(P().Hip(0f, 0.04f, -36f).Chest(-12f).Head(6f).LegN(70f, -110f).LegF(40f, -100f), 0.36f, 1.2f, -40f), Ease.OutQuad)
                // over at the top, the point cocked down at the foe
                .Key(240, Held(P().Hip(0.04f, 0.04f, -78f).Chest(-14f).Head(8f).LegN(52f, -96f).LegF(24f, -80f), 0.34f, 1.2f, -58f, -0.3f), Ease.OutQuad)
                .Key(248, Held(P().Hip(0.06f, 0.04f, -92f).Chest(-18f).Head(10f).LegN(46f, -90f).LegF(20f, -70f), 0.3f, 1.16f, -66f, -0.36f), Ease.InOutQuad)
                // head first after the point, his arms down past his head, then driven through him into the deck
                .Key(256, Held(P().Hip(0.08f, 0.06f, -150f).Chest(-10f).Head(6f).LegN(20f, -30f).LegF(4f, -20f), 0.3f, 0.16f, -88f, 0.2f), Ease.InQuad)
                .Key(260, Held(P().Hip(0.08f, 0.06f, -178f).Chest(-6f).Head(4f).LegN(16f, -24f).LegF(0f, -16f), 0.28f, 0.04f, -90f, 0.5f), Ease.InCubic)
                .Trail(244, 260)
                // over onto the butt of it, crouched, his hands on the shaft (it is the foe's now)
                .Key(266, P().Hip(0f, -0.28f, -330f).Chest(-34f).Head(20f).LegN(106f, -134f).LegF(84f, -124f).HandF(0.3f, 0.7f, -20f).HandN(0.24f, 0.66f, -20f), Ease.OutQuad)
                // kicked off it, flung back and over
                .Key(272, P().Hip(0f, 0f, -350f).Chest(4f).Head(-6f).LegN(-8f, -12f).LegF(20f, -30f).ArmF(150f, -10f).ArmN(140f, -10f), Ease.OutQuad)
                .Key(280, P().Hip(0f, 0.08f, -240f).Chest(-30f).Head(10f).LegN(110f, -140f).LegF(100f, -130f).ArmF(60f, -90f).ArmN(50f, -90f), Ease.Linear)
                .Key(288, P().Hip(0f, 0.08f, -110f).Chest(-30f).Head(10f).LegN(108f, -138f).LegF(98f, -128f).ArmF(60f, -90f).ArmN(50f, -90f), Ease.Linear)
                .Key(295, P().Hip(0f, 0f, -18f).Chest(-14f).Head(8f).LegN(40f, -60f).LegF(20f, -50f).ArmF(40f, -30f).ArmN(30f, -30f), Ease.OutQuad)
                // the three-point landing: one hand on the deck, the other flung back
                .Key(300, P().Hip(0.04f, -0.55f, -4f).Chest(-46f).Head(30f).FootN(0.38f, 0.13f).FootF(-0.38f, 0.15f, -40f).HandN(0.44f, 0.14f, 0f).ArmF(-40f, -10f), Ease.OutCubic)
                .Key(316, P().Hip(0.04f, -0.55f, -4f).Chest(-44f).Head(28f).FootN(0.38f, 0.13f).FootF(-0.38f, 0.15f, -40f).HandN(0.44f, 0.14f, 0f).ArmF(-36f, -12f))
                // and up onto one knee
                .End(P().Hip(0.05f, -0.48f, -6f).Chest(-26f).Neck(6f).Head(16f).FootN(0.4f, 0.13f).FootF(-0.3f, 0.15f, -60f).HandF(0.44f, 0.56f).HandN(0.32f, 0.5f));
        }

        // ------------------------------------------------------------------------------------------------ the yari in the deck

        /// <summary>
        /// The Pillar Stance (FinisherYariPillar): the yari turned over and driven upright into the deck (20); up the shaft and laid out level
        /// round it, his heels through the foe (68, 88); crouched on the end of it, and down behind it (136); torn up out of the deck (160), a level
        /// sweep (176), the Crescent Whip-Cleave (192), the Dragon Piercer (216); up over the foe and down on it behind the point (276).
        /// </summary>
        public static Parts Pillar()
        {
            var s = SpearSet;
            // laid out level, leaning back from the shaft in his fists: the kick, and tucked between two of them
            Pose Level(float leg, float knee) => P().Hip(0f, .02f, 72f).Chest(-8f).Head(-34f).LegN(leg, knee).LegF(38f, -84f).HandF(.36f, 1.08f).HandN(.34f, .92f);
            Pose Stood(float hip, float chest) => Held(P().Hip(.02f, hip, -6f).Chest(chest).Head(14f).FootN(.42f, .13f).FootF(-.3f, .15f, -22f), .45f, .86f, -90f, -.62f);
            return new Parts()
                .Key(8, Held(P().Hip(0f, -.05f, 2f).Chest(4f).Head(-4f).Feet(.32f, -.3f), .3f, 1.5f, -20f), Ease.OutCubic)
                .Key(15, Held(P().Hip(.02f, .02f, 2f).Chest(8f).Head(-6f).Feet(.3f, -.28f), .42f, 1.72f, -90f, -.5f), Ease.OutQuad)
                .Key(20, Stood(-.36f, -26f), Ease.InCubic)
                .Key(32, Stood(-.38f, -28f))
                // up the shaft, his legs swinging out ahead of him
                .Key(40, P().Hip(0f, -.06f, 8f).Chest(-6f).Head(2f).LegN(40f, -80f).LegF(20f, -70f).HandF(.4f, 1.3f).HandN(.38f, 1.14f), Ease.OutQuad)
                .Key(52, Level(24f, -60f), Ease.InOutQuad)
                .Key(60, Level(70f, -110f), Ease.InOutQuad)
                .Key(68, Level(4f, -4f), Ease.OutExpo)
                .Key(72, Level(2f, -2f))
                .Key(80, Level(74f, -112f), Ease.InOutQuad)
                .Key(88, Level(2f, -2f), Ease.OutExpo)
                .Trail(62, 72, FxKind.TrailFootN)
                .Trail(82, 92, FxKind.TrailFootN)
                // onto the end of the shaft, both heels under him, one arm out ahead and one behind
                .Key(100, P().Hip(0f, -.5f, -6f).Chest(-24f).Head(16f).FootN(.05f, .13f).FootF(-.05f, .13f).ArmF(-60f, -30f).ArmN(70f, -30f), Ease.OutCubic)
                .Key(118, P().Hip(0f, -.52f, -8f).Chest(-26f).Head(18f).FootN(.05f, .13f).FootF(-.05f, .13f).ArmF(-64f, -34f).ArmN(74f, -34f))
                .Key(126, P().Hip(0f, 0f, 4f).Chest(-4f).Head(2f).LegN(40f, -60f).LegF(10f, -40f).ArmF(50f, -30f).ArmN(60f, -30f), Ease.OutQuad)
                .Key(136, P().Hip(.02f, -.4f, -6f).Chest(-26f).Head(16f).FootN(.4f, .13f).FootF(-.32f, .15f, -26f).HandF(.45f, .9f).HandN(.42f, .7f), Ease.OutCubic)
                // both fists on it again, and out of the deck with it
                .Key(140, Stood(-.36f, -24f))
                .Key(152, Stood(-.42f, -34f), Ease.InOutQuad)
                .Key(160, Held(P().Hip(.1f, -.1f, -2f).Chest(2f).Head(0f).Feet(.42f, -.28f), .4f, 1.4f, 64f, .1f), Ease.OutExpo)
                .Trail(153, 164)
                // the level sweep: wound round behind him, and out flat across the foe
                .Key(168, Held(P().Hip(-.06f, -.16f, 8f).Chest(10f).Head(-6f).Feet(.3f, -.36f), -.02f, 1.12f, 172f, -.55f), Ease.OutQuad)
                .Key(176, Held(P().Hip(.16f, -.2f, -12f).Chest(-20f).Head(10f).Feet(.46f, -.3f), .55f, 1.02f, 2f, .3f), Ease.OutExpo)
                .Trail(170, 180)
                .Strike(s.crescentCleave, 5, from: 180, to: 203)
                .Strike(s.lunge, 6, from: 204, to: 228)
                // down on his heels, and up over the foe with the yari cocked behind his head
                .Key(233, Held(P().Hip(0f, -.38f, -4f).Chest(-22f).Head(14f).FootN(.34f, .13f).FootF(-.3f, .15f, -26f), .2f, .9f, 34f), Ease.InOutQuad)
                .Key(244, Held(P().Hip(0f, .02f, 4f).Chest(10f).Head(-6f).LegN(50f, -90f).LegF(26f, -80f), .1f, 1.6f, 110f), Ease.OutQuad)
                .Key(256, Held(P().Hip(0f, .02f, 10f).Chest(18f).Head(-10f).LegN(74f, -112f).LegF(50f, -100f), -.02f, 1.76f, 128f), Ease.OutQuad)
                .Key(265, Held(P().Hip(0f, .02f, 8f).Chest(14f).Head(-8f).LegN(74f, -112f).LegF(50f, -100f), .06f, 1.76f, 112f))
                .Key(276, Stood(-.42f, -34f), Ease.InCubic)
                .Trail(262, 278)
                .Key(294, Stood(-.4f, -30f))
                .End(Held(P().Hip(0f, -.1f, 0f).Chest(-4f).Head(2f).Feet(.32f, -.32f), .26f, 1.1f, 40f));
        }

        /// <summary>
        /// Borrow only the contact and recoil of each move, so a long recovery cannot overwrite the next
        /// wind-up. A knee and the double palm stay on the deck. Breaking Wave's heel rides its own arc.
        /// </summary>
        internal static Parts Mixed(int[] frames, Finishers.Technique[] kinds)
        {
            var k = KatanaSet;
            var p = new Parts();
            for (int i = 0; i < frames.Length; i++)
            {
                int at = frames[i];
                switch (kinds[i])
                {
                    case Finishers.Technique.Knee:
                        p.Key(at - 6, P().Hip(.02f, -.26f, -4f).Chest(-18f).Head(12f).LegN(30f, -90f).FootF(-.1f, .13f).ArmF(-30f, -40f).ArmN(40f, -60f))
                            .Key(at, P().Hip(.12f, .04f, 8f).Chest(12f).Head(-6f).LegN(118f, -126f, 10f).FootF(-.06f, .15f, -18f).ArmF(-50f, -30f).ArmN(30f, -90f), Ease.OutExpo)
                            .Key(at + 8, P().Hip(.12f, .02f, 8f).Chest(12f).Head(-6f).LegN(112f, -122f, 10f).FootF(-.06f, .15f, -18f).ArmF(-50f, -30f).ArmN(30f, -90f))
                            .Trail(at - 4, at + 4, FxKind.TrailFootN);
                        break;
                    case Finishers.Technique.Palm:
                        p.Key(at, P().Hip(.1f, -.2f, -8f).Chest(-18f).Feet(.36f, -.28f).HandN(.55f, 1.23f).HandF(.52f, 1.32f), Ease.OutExpo)
                            .Key(at + 10, P().Hip(.08f, -.1f, -6f).Chest(-8f).Feet(.36f, -.28f).HandN(.34f, 1.55f).HandF(.36f, 1.62f))
                            .Key(at + 26, P().Hip(.1f, -.32f, -8f).Chest(-28f).Feet(.36f, -.28f).HandN(.13f, .72f).HandF(.16f, .76f), Ease.InCubic);
                        break;
                    case Finishers.Technique.Heel:
                        // The airborne part of Four Winds Heel, from the crouch before take-off.
                        var legs = Legs();
                        foreach (var (frame, pose, ease) in legs.keys)
                            if (frame >= 80) p.Key(at + frame - 100, pose, ease);
                        p.Trail(at - 8, at + 6, FxKind.TrailFootN);
                        break;
                    default:
                        var move = kinds[i] switch
                        {
                            Finishers.Technique.Jab => k.jab,
                            Finishers.Technique.Cross => k.crossFist,
                            Finishers.Technique.Uppercut => k.uppercut,
                            Finishers.Technique.Sweep => k.sweep,
                            _ => k.kick2,
                        };
                        // the heel's own keys begin 20 frames before it lands, and in the quick finishers the next punch winds up as this one ends
                        int next = i + 1 < frames.Length ? frames[i + 1] - (kinds[i + 1] == Finishers.Technique.Heel ? 21 : frames[i + 1] - at < 12 ? 7 : 5) : int.MaxValue;
                        p.Strike(move, i, to: i + 1 < frames.Length ? Mathf.Min(at + 12, next) : int.MaxValue);
                        break;
                }
            }
            return p;
        }

        // ------------------------------------------------------------------------------------------------ the legs

        /// <summary>
        /// The leg combo (FinisherLegCombo): the sweep (16), the knee up under the chin (40), the switch kick for the roundhouse (64), then off the deck,
        /// round, and the heel over the top and down through the foe (100).
        /// </summary>
        public static Parts Legs()
        {
            var k = KatanaSet;
            return new Parts()
                .Strike(k.sweep, 0, to: 28)
                .Trail(12, 22, FxKind.TrailFootN)
                .Key(34, P().Hip(.02f, -.26f, -4f).Chest(-18f).Head(12f).LegN(30f, -90f).FootF(-.1f, .13f).ArmF(-30f, -40f).ArmN(40f, -60f), Ease.InOutQuad)
                .Key(40, P().Hip(.12f, .04f, 8f).Chest(12f).Head(-6f).LegN(118f, -126f, 10f).FootF(-.06f, .15f, -18f).ArmF(-50f, -30f).ArmN(30f, -90f), Ease.OutExpo)
                .Key(48, P().Hip(.12f, .02f, 8f).Chest(12f).Head(-6f).LegN(112f, -122f, 10f).FootF(-.06f, .15f, -18f).ArmF(-50f, -30f).ArmN(30f, -90f))
                .Trail(36, 44, FxKind.TrailFootN)
                .Strike(k.kick2, 2, from: 48, to: 76)
                .Key(80, P().Hip(0f, -.34f, -4f).Chest(-22f).Head(14f).FootN(.3f, .13f).FootF(-.28f, .15f, -20f).ArmF(-40f, -30f).ArmN(40f, -60f), Ease.InOutQuad)
                .Key(90, P().Hip(0f, .02f, 14f).Chest(14f).Head(-8f).LegN(96f, -120f).LegF(40f, -96f).ArmF(60f, -40f).ArmN(70f, -50f), Ease.OutQuad)
                .Key(95, P().Hip(0f, .04f, 30f).Chest(18f).Head(-14f).LegN(128f, -10f).LegF(36f, -100f).ArmF(-40f, -20f).ArmN(-30f, -30f), Ease.OutQuad)
                .Key(100, P().Hip(.04f, 0f, 34f).Chest(8f).Head(-14f).LegN(62f, -4f).LegF(34f, -100f).ArmF(-50f, -20f).ArmN(-40f, -30f), Ease.InCubic)
                .Trail(92, 106, FxKind.TrailFootN)
                .Key(110, P().Hip(.02f, -.06f, 10f).Chest(0f).Head(-2f).LegN(40f, -40f).LegF(14f, -60f).ArmF(-20f, -30f).ArmN(20f, -40f), Ease.OutQuad)
                .Key(118, P().Hip(.04f, -.36f, -6f).Chest(-26f).Head(16f).FootN(.38f, .13f).FootF(-.32f, .15f, -26f).ArmF(-50f, -20f).ArmN(30f, -50f), Ease.OutCubic);
        }

        // ------------------------------------------------------------------------------------------------ the hammer

        /// <summary>
        /// The hammer's (FinisherHammerShatter): the knee up and the haft's butt driven into the deck with the stomp (20); Iwakudaki's Earth-Scoop
        /// Uppercut (64), Battering Haymaker (108) and Crushing Overhead Smash (152); down on his heels with the hammer wound low, up into the sky,
        /// wound behind his back at the top, and the Meteor Sunder's crash (248); then the head rested on the cracked deck.
        /// </summary>
        public static Parts Hammer()
        {
            var h = HammerSet;
            return new Parts()
                .Key(10, Held(P().Hip(-0.02f, -0.04f, 6f).Chest(6f).Head(-4f).LegN(92f, -104f, 6f).FootF(-0.18f, 0.13f), 0.12f, 1.3f, 104f), Ease.OutCubic)
                // the stomp, the haft upright and its butt in the deck
                .Key(20, Held(P().Hip(0.06f, -0.32f, -8f).Chest(-26f).Head(16f).FootN(0.42f, 0.13f).FootF(-0.34f, 0.15f, -24f), 0.36f, 0.62f, 92f), Ease.InCubic)
                .Key(28, Held(P().Hip(0.06f, -0.34f, -8f).Chest(-28f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.34f, 0.15f, -24f), 0.36f, 0.6f, 90f))
                // out of the deck and dropped back behind him for the golf swing, which carries on round over his head, and round again
                .Strike(h.rise, 1, from: 36, to: 86, turn: 360f)
                .Strike(h.haymaker, 2, from: 86, to: 130, turn: 720f)
                .Strike(h.smash, 3, from: 130, to: 172, turn: 720f)
                // down on his heels, the head dragged back along the deck behind him
                .Key(184, Held(P().Hip(-0.06f, -0.36f, 4f).Chest(-14f).Head(10f).FootN(0.3f, 0.13f).FootF(-0.32f, 0.15f, -26f), -0.2f, 0.84f, 570f), Ease.InOutQuad)
                // off the deck, swinging it up behind his back
                .Key(198, Held(P().Hip(0.02f, 0f, 4f).Chest(12f).Head(-8f).LegN(40f, -60f).LegF(10f, -40f), -0.06f, 1.6f, 510f), Ease.OutQuad)
                .Key(212, Held(P().Hip(0.02f, 0.02f, 8f).Chest(20f).Head(-10f).LegN(70f, -104f).LegF(48f, -92f), -0.06f, 1.76f, 560f), Ease.OutQuad)
                // at the top: his fists over his head, the head hanging down his back
                .Key(228, Held(P().Hip(0.02f, 0.02f, 14f).Chest(28f).Head(-14f).LegN(76f, -110f).LegF(52f, -98f), -0.04f, 1.84f, 600f), Ease.OutQuad)
                .Key(236, Held(P().Hip(0.02f, 0.02f, 14f).Chest(28f).Head(-14f).LegN(76f, -110f).LegF(52f, -98f), -0.04f, 1.86f, 596f))
                .Strike(h.meteorSunder, 4, from: 238, to: 272, turn: 360f)
                // the head left resting in the cracked deck
                .Key(282, Held(P().Hip(0.06f, -0.2f, -6f).Chest(-16f).Head(8f).Feet(0.36f, -0.32f), 0.3f, 0.72f, 300f), Ease.InOutQuad)
                .End(Held(P().Hip(-0.02f, -0.12f, 4f).Chest(6f).Head(-4f).Feet(0.32f, -0.32f), 0.14f, 1.18f, 484f));
        }

        // ------------------------------------------------------------------------------------------------ the chain

        /// <summary>
        /// The chain sickle's (FinisherChainExecution): Reaper's Pull, the weight snaring the foe and hauling it in (20); the Rising Reap (56); a
        /// turn and the Reaping Hook back across (88); the Iron Whip Lash at its temple (124); the hook set and the chain hauled taut, a flip over
        /// the top of it on the chain, the cut through it on the way down (204) and the landing behind it, his back to it, as it falls (228);
        /// the chain whipped clean.
        /// </summary>
        public static Parts Chain()
        {
            var c = ChainSet;
            return new Parts()
                .Strike(c.pull, 0, to: 42)
                // the hook dropped behind him and torn up through the foe, and on round: every angle after it a turn on
                .Strike(c.reapUp, 1, from: 42, to: 72, turn: 360f)
                // round on his heel for the reverse cut
                .Key(80, P().Hip(-0.06f, -0.14f, 14f).Chest(16f).Head(-6f).Feet(0.26f, -0.3f).HandF(-0.08f, 1.22f).Blade(550f).HandN(0.18f, 0.96f, 8f), Ease.OutQuad)
                .Strike(c.reap, 2, from: 82, to: 112, turn: 360f)
                .Strike(c.lash, 3, from: 112, to: 146, turn: 360f)
                // the hook in the foe, the chain hauled tight in both fists
                .Key(152, P().Hip(-0.04f, -0.2f, 6f).Chest(6f).Head(-4f).Feet(0.3f, -0.34f).HandF(0.52f, 1.06f).Blade(332f).HandN(0.2f, 1.0f, 0f), Ease.OutQuad)
                .Chain(152, 1.0f, 6f, 0f, Ease.OutExpo)
                .Key(162, P().Hip(0f, -0.36f, -4f).Chest(-22f).Head(14f).FootN(0.34f, 0.13f).FootF(-0.3f, 0.15f, -26f).HandF(0.46f, 0.9f).Blade(340f).HandN(0.18f, 0.86f, 0f))
                .Chain(162, 0.9f, 10f)
                // up and over on the taut chain, head down above the foe
                .Key(174, P().Hip(0f, 0f, -24f).Chest(-20f).Head(10f).LegN(90f, -120f).LegF(70f, -110f).HandF(0.3f, 1.3f).Blade(480f).HandN(0.12f, 1.2f, 10f), Ease.OutQuad)
                .Chain(174, 0.7f, -30f, 0.1f)
                .Key(188, P().Hip(0f, 0.05f, -110f).Chest(-24f).Head(12f).LegN(96f, -130f).LegF(80f, -120f).ArmF(150f, -40f).ArmN(120f, -30f).Blade(420f), Ease.Linear)
                .Key(196, P().Hip(0f, 0.05f, -182f).Chest(-14f).Head(8f).LegN(60f, -90f).LegF(40f, -80f).ArmF(170f, -10f).ArmN(150f, -20f).Blade(270f), Ease.Linear)
                .Chain(196, 0.6f, -90f, 0.05f)
                // the cut through it on the way down
                .Key(204, P().Hip(0f, 0.02f, -268f).Chest(-24f).Head(10f).LegN(80f, -110f).LegF(60f, -100f).ArmF(100f, -10f).ArmN(60f, -40f).Blade(160f), Ease.OutExpo)
                .Trail(198, 208)
                .Key(212, P().Hip(0f, 0f, -340f).Chest(-14f).Head(8f).LegN(40f, -60f).LegF(20f, -50f).ArmF(60f, -20f).ArmN(30f, -30f).Blade(60f), Ease.OutQuad)
                // down low behind it, his back to it, the sickle low ahead and the chain hand back
                .Key(220, P().Hip(0.04f, -0.46f, -364f).Chest(-40f).Head(24f).FootN(0.4f, 0.13f).FootF(-0.4f, 0.15f, -36f).HandF(0.5f, 0.4f).Blade(-30f).HandN(-0.3f, 0.6f, -10f), Ease.OutCubic)
                .Chain(220, 0.3f, -170f, 0.1f)
                .Key(236, P().Hip(0.04f, -0.44f, -364f).Chest(-38f).Head(22f).FootN(0.4f, 0.13f).FootF(-0.4f, 0.15f, -36f).HandF(0.46f, 0.44f).Blade(-28f).HandN(-0.2f, 0.9f, -10f))
                // the chain whipped clean
                .Chain(236, 0.5f, 150f, 0.3f)
                .Chain(244, 1.4f, -10f, 0.05f, Ease.OutExpo)
                .Chain(258, 0f, 0f)
                .Key(258, P().Hip(0.03f, -0.3f, -364f).Chest(-24f).Head(14f).Feet(0.34f, -0.32f).HandF(0.4f, 0.7f).Blade(10f).HandN(0.06f, 0.94f, -10f), Ease.InOutQuad)
                .End(P().Hip(0.03f, -0.12f, -365f).Chest(-14f).Head(10f).Feet(0.33f, -0.3f).HandF(0.34f, 0.98f).Blade(32f).HandN(0.02f, 0.94f, -10f));
        }
    }
}
