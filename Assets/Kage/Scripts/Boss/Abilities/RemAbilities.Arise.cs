using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>Phase II, Arise: how it opens, and what he does himself while the goblins come (RemAbilities.Goblins.cs): three wisps, an arm that grows, and a leap that breaks the deck open.</summary>
    public static partial class RemAbilities
    {
        static partial void RegisterArise()
        {
            AriseMove = GonryuCues.Beats(TheWord(), 54);

            // what of the first phase he keeps
            Also(Arise, ClawRend, QuadFlurry, ElbowRush, ChokeSlam, FlyingKnee, SpiderSweep, MmaChain, BackflipUpper, PhantomStep);

            var wisps = Art(Arise, ThreeFires(), 26, 8, 2.4f, 8f, 1f);
            (wisps.landsLater, wisps.mayStart) = (true, f => RemMind.Of(f).Open(Arrives(f, 26, WispSpeed), Arrives(f, 40, WispSpeed), Arrives(f, 54, WispSpeed)));
            var maw = Art(Arise, ThreeAsOne(), 46, 11, 2f, 7.5f, 1f);
            (maw.landsLater, maw.mayStart) = (true, f => RemMind.Of(f).Open(Arrives(f, 46, MawSpeed)));
            Art(Arise, LongArm(), 20, 5, 1.1f, 2.9f, 1f).weight = 1.2f;
            Art(Arise, VoidLeap(), 14, 7, 1.9f, 3.7f, 1f).mayStart = f => RemMind.Of(f).Open(SpikesAt, SpikesAt + SpikeBeat, SpikesAt + 2 * SpikeBeat);
            Art(Arise, FourStabs(), 5, 6, 0f, 2.0f, 1f).weight = 1.2f;
            Shove(Arise, Pressure(), 22, 1.30f);

            // and what of this one goes on into the last
            Also(Eclipse, ClawRend, VoidRoar, TwinImpale);
        }

        // ================================================================ the change
        /// <summary>
        /// Arise. The claw goes into the deck, and for a third of a second there is no sound at all. Then the word. Two of the pools that tear open are goblins', and they come out of them while he still roars, so
        /// that they are on their way as he is free; the other two are only the deck giving way.
        /// </summary>
        static MoveDef TheWord() => new MoveDef(AriseEntry, "Arise", 124)
            .Key(10, Hands(Deep().Head(22f), .18f, .66f, .14f, .74f), Ease.OutQuad).Key(20, Hands(Deep().Chest(-20f), .30f, 1.30f, -.10f, .90f), Ease.OutQuad).Key(26, Hands(Fours(), .48f, .08f, -.18f, .50f), Ease.OutExpo)
            .Key(52, Hands(Fours(), .48f, .06f, -.18f, .48f)).Key(56, Hands(Fours().Head(50f), .48f, .06f, -.24f, .60f), Ease.OutExpo).Key(84, Hands(Deep(), .46f, .30f, -.24f, .70f), Ease.InOutQuad)
            .Key(92, Hands(Tall().Chest(15f).Head(-20f), .46f, 1.06f, -.50f, 1.04f), Ease.OutExpo).Key(108, Hands(Tall().Chest(16f).Head(-22f), .48f, 1.10f, -.52f, 1.08f)).Key(114, Stands(Arise), Ease.InOutQuad).Key(124, Stands(Arise))
            .Invuln(0, 112).NoPush(0, 112).Silence(34, 52)
            .Step(0, TurnsToHim)
            .Step(66, f => RemMind.Of(f)?.Calls(f.Pos.x + Side(f) * 1.5f, 32)).Step(76, f => RemMind.Of(f)?.Calls(BehindKage(f, 2.1f), 30))
            .Step(86, f => Shows(f, RemCues.AriseWell, new Vector2(Standing(f, f.Pos.x - Side(f) * 1.1f), f.Floor), 44 / 60f)).Step(96, f => Shows(f, RemCues.AriseWell, new Vector2(BeforeKage(f, 1.3f), f.Floor), 40 / 60f))
            .Mark(26, RemCues.AriseClaw).Mark(34, RemCues.AriseSilence).Mark(54, RemCues.AriseWord).Mark(92, RemCues.AriseRoars).Mark(114, RemCues.AriseWisps)
            .Fx(26, 26, FxKind.Dust).Gust(54, new Vector2(10f, 1f), .4f).Gust(92, new Vector2(12f, 3f), .5f);

        // ================================================================ the three wisps
        internal const float WispSpeed = 9f, MawSpeed = 7.5f;
        /// <summary>The frames of <see cref="WispVolley"/> on which each of them goes, and of <see cref="WispMaw"/> on which the one they make does.</summary>
        internal const int FirstWisp = 26, WispBeat = 14, MawGoes = 46;
        /// <summary>Where each waits as he holds his hand up, metres ahead of his feet and up: the lowest goes first.</summary>
        internal static Vector2 WispStands(int i) => new(.62f - .10f * i, 1.20f + .36f * i);

        /// <summary>The frame of a move on which something it sends off at this speed on <paramref name="frame"/> will be with Kage.</summary>
        static int Arrives(Fighter f, int frame, float speed) => frame + Mathf.RoundToInt((f.opponent != null ? Mathf.Max(0f, Mathf.Abs(f.opponent.Pos.x - f.Pos.x) - .8f) : 0f) / speed * 60f * f.PlaybackRate);

        /// <summary>A small fire. It can be parried, each of them by itself, and bends a little after him.</summary>
        static readonly ProjectileDef Wisp = new()
        {
            id = "rem.wispVolley.wisp", speed = WispSpeed, radius = .17f, lifeFrames = 80, parryable = true,
            hit = new HitWindow { level = HitLevel.Mid, dmg = 6, kb = new Vector2(1.0f, .2f), stun = 16, hitstop = 5, shake = .10f, strikeVector = StrikeVector.Thrust },
            flightCue = RemCues.WispFlies, hitCue = RemCues.WispMeets, endCue = RemCues.WispSpent,
            steer = p =>
            {
                if (p.Age > 22 || p.Owner == null || p.Owner.opponent == null) return;
                Vector2 to = p.Owner.opponent.Pos + new Vector2(0f, 1.15f) - p.Position;
                if (to.x * p.Dir < .5f) return;
                p.Velocity = KMath.Dir(Mathf.MoveTowardsAngle(KMath.Ang(p.Velocity), KMath.Ang(to), 1.2f)) * WispSpeed;
            },
            onEnd = (p, _) => RemMind.Peek(p.Owner)?.Unbooks(p),
        };

        /// <summary>What the three make: along the deck, as high as his knee. Nothing stops it, and it is jumped.</summary>
        static readonly ProjectileDef Maw = new()
        {
            id = "rem.wispMaw.maw", speed = MawSpeed, radius = .36f, lifeFrames = 100, groundWave = true,
            hit = new HitWindow { level = HitLevel.Unblockable, dmg = 13, kb = new Vector2(3.0f, 2.4f), stun = 26, hitstop = 9, shake = .26f, heavy = true, knockdown = true, strikeVector = StrikeVector.Low },
            flightCue = RemCues.MawRuns, hitCue = RemCues.MawMeets, endCue = RemCues.MawSpent,
            onEnd = (p, _) => RemMind.Peek(p.Owner)?.Unbooks(p),
        };

        static void Sends(Fighter f, ProjectileDef def, Vector2 from, Vector2 at)
        {
            if (f.ctx == null) return;
            Vector2 way = at - from;
            if (def.groundWave || way.x * f.facing < .3f) way = new Vector2(f.facing, 0f);
            var p = Projectile.SpawnAimed(f.ctx, f, def, from, way.normalized * def.speed);
            if (f.opponent != null) RemMind.Of(f).Books(RemMind.Of(f).Frame + Mathf.RoundToInt(Mathf.Max(0f, Mathf.Abs(f.opponent.Pos.x - from.x) - .2f) / def.speed * 60f), p);
        }

        /// <summary>Three Small Fires: one after another, each with its own pale star while it still hangs before his hand.</summary>
        static MoveDef ThreeFires()
        {
            var m = new MoveDef(WispVolley, "Three Small Fires", 84)
                .Key(10, Hands(Tall(), .40f, 1.66f, -.20f, .96f), Ease.OutQuad).Key(22, Hands(Tall(), .30f, 1.72f, -.20f, .96f)).Key(26, Hands(Driven(), .66f, 1.22f, -.24f, 1.00f), Ease.OutExpo).Key(34, Hands(Coiled(), .20f, 1.50f, -.24f, 1.00f), Ease.InOutQuad)
                .Key(40, Hands(Driven(), .66f, 1.40f, -.24f, 1.00f), Ease.OutExpo).Key(48, Hands(Coiled(), .10f, 1.60f, -.24f, 1.00f), Ease.InOutQuad).Key(54, Hands(Driven(), .68f, 1.50f, -.24f, 1.00f), Ease.OutExpo)
                .Key(64, Hands(Driven(), .64f, 1.44f, -.24f, 1.00f)).Key(84, Stands(Arise), Ease.InOutQuad)
                .Step(1, TurnsToHim).Step(1, f => RemMind.Of(f)?.Plans(Arrives(f, 26, WispSpeed), Arrives(f, 40, WispSpeed), Arrives(f, 54, WispSpeed)));
            for (int i = 0; i < 3; i++)
            {
                int k = i, at = FirstWisp + i * WispBeat;
                m.Mark(at - 10, RemCues.WispTell).Step(at, f =>
                {
                    Vector2 stands = WispStands(k);
                    Sends(f, Wisp, f.Pos + new Vector2(stands.x * f.facing, stands.y), f.opponent != null ? f.opponent.Pos + new Vector2(0f, 1.15f) : f.Pos);
                });
            }
            return m;
        }

        /// <summary>Three Become One: they run together between his hands, for so long that one can walk up and strike him. Then it goes along the deck.</summary>
        static MoveDef ThreeAsOne() => new MoveDef(WispMaw, "Three Become One", 86)
            .Key(12, Hands(Deep(), .36f, 1.00f, .30f, .74f), Ease.OutQuad).Key(36, Hands(Deep().Chest(-14f), .14f, .96f, .08f, .70f), Ease.InOutQuad).Key(43, Hands(Coiled(), -.02f, .94f, -.06f, .70f), Ease.OutQuad)
            .Key(46, Hands(Driven(), .64f, .72f, .58f, .54f), Ease.OutExpo).Key(58, Hands(Driven(), .62f, .72f, .56f, .54f)).Key(86, Stands(Arise), Ease.InOutQuad)
            .Step(1, TurnsToHim).Step(1, f => RemMind.Of(f)?.Plans(Arrives(f, MawGoes, MawSpeed)))
            .Mark(12, RemCues.MawGathers).Mark(26, RemCues.DoomTell)
            .Step(MawGoes, f => Sends(f, Maw, new Vector2(f.Pos.x + f.facing * .85f, f.Floor + .36f), f.Pos))
            .Gust(46, new Vector2(9f, 0f), .2f);

        // ================================================================ the arm that grows, and both of them
        /// <summary>The Long Arm: it is far behind him and longer than it was, and it comes from there over two metres.</summary>
        static MoveDef LongArm() => new MoveDef(MutantPunch, "The Long Arm", 70)
            .Key(8, Hands(Coiled(), -.30f, 1.10f, .20f, 1.10f), Ease.OutQuad).Key(16, Hands(Coiled().Chest(20f), -.64f, 1.00f, .30f, 1.16f), Ease.OutQuad).Key(25, Hands(Coiled().Chest(23f), -.66f, .96f, .32f, 1.18f))
            .Key(30, Claw(Driven().Chest(-30f), .66f, 1.20f), Ease.OutExpo).Key(38, Claw(Driven().Chest(-32f), .66f, 1.16f)).Key(50, Claw(Deep(), .50f, .60f), Ease.InOutQuad).Key(70, Stands(Arise), Ease.InOutQuad)
            .Travel(20, 30, .60f).NoNearer(20, 30, .80f)
            .Rend(30, 35, HitLevel.Mid, 14, 1.95f, 1.20f, RemWay.Thrust, posture: 1.8f, push: 3.6f, radius: .17f)
            .Mark(12, RemCues.ArmGrows).Gust(30, new Vector2(13f, 1f), .24f);

        /// <summary>Twin Claw Impale: three stabs, and then both hands are behind him and he does not move. Whoever has parried three in time with them parries the fourth too early.</summary>
        static MoveDef FourStabs() => new MoveDef(TwinImpale, "Twin Claw Impale", 90)
            .Key(5, Hands(Coiled(), -.10f, 1.20f, -.14f, 1.10f), Ease.OutQuad).Key(13, Claw(Driven(), .66f, 1.25f), Ease.OutExpo).Key(18, Hands(Coiled(), .10f, 1.18f, -.20f, 1.06f)).Key(23, Hands(Driven().Chest(-30f), .02f, 1.14f, .68f, 1.05f), Ease.OutExpo)
            .Key(28, Hands(Coiled(), -.16f, 1.26f, .16f, 1.10f)).Key(33, Claw(Driven().Chest(-14f), .66f, 1.45f), Ease.OutExpo).Key(42, Hands(Coiled().Chest(18f), -.54f, 1.16f, -.58f, 1.04f), Ease.OutQuad).Key(52, Hands(Coiled().Chest(20f), -.58f, 1.16f, -.62f, 1.04f))
            .Key(56, Hands(Driven().Chest(-26f), .68f, 1.28f, .66f, 1.10f), Ease.OutExpo).Key(68, Hands(Driven().Chest(-28f), .62f, 1.14f, .60f, .98f)).Key(90, Stands(Arise), Ease.InOutQuad)
            .Travel(5, 13, .35f).Travel(17, 23, .20f).Travel(27, 33, .20f).Travel(46, 56, .45f).NoNearer(5, 56, .55f)
            .Rend(13, 15, HitLevel.Mid, 5, 1.35f, 1.25f, RemWay.Thrust, last: false, push: .2f).Rend(23, 25, HitLevel.Mid, 5, 1.40f, 1.05f, RemWay.Thrust, last: false, push: .2f).Rend(33, 35, HitLevel.High, 5, 1.40f, 1.45f, RemWay.Thrust, last: false, push: .4f, stun: 14)
            .Rend(56, 60, HitLevel.Mid, 11, 1.85f, 1.20f, RemWay.Thrust, posture: 1.6f, push: 3.2f, radius: .17f)
            .Gust(56, new Vector2(10f, 1f), .2f);

        // ================================================================ the leap, and what breaks out of the deck
        /// <summary>Frames of <see cref="ShadowLeap"/>: the spikes are seen from, the first two strike, and the next pair so many later.</summary>
        const int SpikesLaid = 22, SpikesAt = 46, SpikeBeat = 6;
        /// <summary>Metres from where he lands to the first pair, past the claw that comes down with him, and from each to the next.</summary>
        const float SpikeFirst = 1.70f, SpikeNext = .66f, LeapStops = .90f;

        static readonly HazardDef Spike = new()
        {
            id = "rem.shadowLeap.spike", telegraphFrames = SpikesAt - SpikesLaid, endsWithMove = true, strikeFrames = 4, size = new Vector2(.60f, .62f), telegraphCue = RemCues.SpikeMark, strikeCue = RemCues.SpikeStands,
            hit = new HitWindow { level = HitLevel.Unblockable, dmg = 7, kb = new Vector2(1.6f, 3.2f), stun = 24, hitstop = 6, shake = .18f, launch = true, strikeVector = StrikeVector.Upward },
            // one leap strikes him once, with the claw or with one of the spikes
            canHit = (h, t) => t is Fighter && !h.Owner.HasMet(t) && RemMind.Peek(h.Owner)?.Spiked != h.Owner.StateEntries,
            onHit = (h, _, _) => { if (RemMind.Peek(h.Owner) is { } mind) mind.Spiked = h.Owner.StateEntries; },
        };

        /// <summary>Six of them, three to each side of where he will come down, marked while he is still on his way up.</summary>
        static void LaysSpikes(Fighter f)
        {
            if (f.ctx == null) return;
            float left = 2.40f * (42 - SpikesLaid) / 29f, ahead = f.opponent != null ? (f.opponent.Pos.x - f.Pos.x) * f.facing : 9f;
            if (ahead > 0f) left = Mathf.Min(left, Mathf.Max(0f, ahead - LeapStops));
            float lands = Standing(f, f.Pos.x + f.facing * left);
            for (int pair = 0; pair < 3; pair++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = lands + side * (SpikeFirst + SpikeNext * pair);
                    if (x < f.StandMin || x > f.StandMax) continue;
                    Hazard.Spawn(f.ctx, f, Spike, new Vector2(x, f.Floor), Mathf.Max(1, f.TicksUntil(SpikesAt + SpikeBeat * pair)));
                }
        }

        static MoveDef VoidLeap() => new MoveDef(ShadowLeap, "Void Leap", 88)
            .Key(8, Hands(Fours(), .26f, .26f, .10f, .28f), Ease.OutQuad).Key(13, Hands(Fours(), .26f, .22f, .10f, .24f)).Key(22, Hands(Afloat().Chest(12f), -.10f, 1.80f, -.20f, 1.76f), Ease.OutQuad).Key(30, Hands(Afloat().Chest(18f).Head(-12f), -.16f, 2.04f, -.22f, 2.00f))
            .Key(42, Hands(Deep().Hip(.12f, -.46f, -16f), .62f, .50f, .48f, .44f), Ease.InCubic).Key(60, Hands(Deep().Hip(.12f, -.46f, -16f), .60f, .34f, .46f, .30f)).Key(88, Stands(Arise), Ease.InOutQuad)
            .Floats((14, 0f), (30, 2.20f), (42, 0f)).Travel(14, 42, 2.40f).NoNearer(14, 42, LeapStops).NoPush(16, 44)
            .Rend(42, 47, HitLevel.Overhead, 14, 1.05f, .45f, RemWay.Down, down: true, posture: 1.8f, push: 2.0f, radius: .19f)
            .Step(1, TurnsToHim).Step(1, f => RemMind.Of(f)?.Plans(SpikesAt, SpikesAt + SpikeBeat, SpikesAt + 2 * SpikeBeat)).Step(SpikesLaid, LaysSpikes)
            .Mark(14, RemCues.LeapLeaves).Mark(42, RemCues.LeapLands).Fx(14, 14, FxKind.Dust).Gust(42, new Vector2(0f, -12f), .24f);

        // ================================================================ room
        /// <summary>Void Pressure: everything that is near him goes. Nothing stops it, so it is magenta; it hurts little.</summary>
        static MoveDef Pressure() => new MoveDef(VoidRoar, "Void Pressure", 60)
            .Key(8, Hands(Deep(), .20f, .90f, .16f, .94f), Ease.OutQuad).Key(14, Hands(Deep().Hip(0f, -.46f, -6f).Chest(-36f).Head(26f), .14f, .86f, .10f, .90f), Ease.OutQuad).Key(20, Hands(Deep().Hip(0f, -.48f, -6f).Chest(-38f).Head(28f), .12f, .86f, .08f, .90f))
            .Key(22, Hands(Tall().Chest(15f).Head(-20f), .62f, 1.26f, -.56f, 1.22f), Ease.OutExpo).Key(34, Hands(Tall().Chest(16f).Head(-22f), .60f, 1.32f, -.58f, 1.28f)).Key(60, Stands(Arise), Ease.InOutQuad)
            .Armour(4, 21)
            .Doom(22, 28, HitLevel.Mid, 5, 1.30f, 1.15f, RemWay.Thrust, push: PushAway.Shove + 1f, radius: .30f, warns: 18, stun: PushAway.Stun)
            .Mark(4, RemCues.RoarGathers).Mark(22, RemCues.RoarBursts).Gust(22, new Vector2(12f, 3f), .3f);
    }

    public sealed partial class RemMind
    {
        /// <summary>The move of his (<see cref="Fighter.StateEntries"/>) whose spikes have struck already.</summary>
        internal int Spiked = -1;
    }
}
