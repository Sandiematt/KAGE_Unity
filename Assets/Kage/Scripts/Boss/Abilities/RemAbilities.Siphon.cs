using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Phase II, Borrowed Scars: a blow of each of the three his brother has beaten. Raikon's lunge with the bolt after it and his thunder step, Akari's rings as shards and her reversal, Takashi's cut that hangs
    /// in the air. The time that stutters is in RemAbilities.Rewind.cs. What is laid on the deck or hangs in the air belongs to the move that made it and is gone when he is stopped before it strikes; a shard that
    /// flies goes on. All of it goes when a phase or a round begins, or somebody has won (<see cref="RemMemory"/>).
    /// </summary>
    public static partial class RemAbilities
    {
        static Pose Scars => Scarred();

        // ================================================================ the change
        /// <summary>He folds over the hand, and three wisps go into it. Nothing touches him until he stands.</summary>
        static MoveDef TakesThemIn() => new MoveDef(SiphonEntry, "Borrowed Scars", 76)
            .Key(8, One(Deep().Chest(-38f).Head(-12f), .20f, .70f, -50f, .16f, .84f), Ease.OutQuad).Key(56, One(Deep().Hip(.06f, -.42f, -12f).Chest(-42f).Head(-14f), .18f, .66f, -52f, .14f, .80f), Ease.InOutQuad)
            .Key(62, One(Tall().Chest(20f).Head(12f), -.40f, 1.30f, 150f, .50f, 1.36f), Ease.OutExpo).Key(70, One(Tall().Chest(17f).Head(9f), -.38f, 1.26f, 152f, .48f, 1.32f)).Key(76, Scars, Ease.InOutQuad)
            .Invuln(0, 76).NoPush(0, 70)
            .Mark(8, RemCues.SiphonFold).Mark(28, RemCues.SiphonWisp).Mark(38, RemCues.SiphonWisp).Mark(48, RemCues.SiphonWisp).Mark(62, RemCues.SiphonOpens).Mark(72, RemCues.SiphonOrbs)
            .Gust(62, new Vector2(0f, 9f), .3f).Sword();

        // ================================================================ Raikon's
        const int BoltMarked = 30, BoltFalls = 64;
        /// <summary>Where Kage stood when it was marked, and nowhere else. No guard and no parry helps, and it can be walked out of.</summary>
        static readonly HazardDef Bolt = new()
        {
            id = VioletSkyfall + ".bolt", telegraphFrames = BoltFalls - BoltMarked, withMove = true, endsWithMove = true, strikeFrames = 7, size = new Vector2(1.30f, 8f),
            telegraphCue = RemCues.SkyfallMark, strikeCue = RemCues.SkyfallBolt,
            hit = new HitWindow { dmg = 11, level = HitLevel.Unblockable, kb = new Vector2(1.6f, 4.2f), stun = 26, hitstop = 10, shake = .42f, knockdown = true, heavy = true },
        };

        /// <summary>Violet Skyfall: the point first, over two metres, and the sky after it. Parry the point and there is no bolt.</summary>
        static MoveDef LungeAndBolt() => new MoveDef(VioletSkyfall, "Violet Skyfall", 100)
            .Key(8, One(Coiled(), -.28f, 1.20f, 6f, .30f, 1.16f), Ease.OutQuad).Key(14, One(Coiled(), -.34f, 1.20f, 4f, .32f, 1.16f))
            .Key(18, Point(Driven(), 2.05f, 1.20f, 0f), Ease.OutExpo).Key(24, Point(Driven(), 2.00f, 1.20f, 0f)).Key(30, One(Tall(), .08f, 1.40f, 88f, .34f, 1.60f), Ease.InOutQuad).Key(58, One(Tall().Chest(13f), .06f, 1.44f, 90f, .36f, 1.68f))
            .Key(64, One(Deep(), .30f, .84f, -24f, .34f, .70f), Ease.OutExpo).Key(80, One(Deep(), .28f, .84f, -24f, .32f, .72f)).Key(100, Scars, Ease.InOutQuad)
            .Travel(10, 18, 2.20f).NoPush(10, 20)
            .Cut(18, 22, HitLevel.Mid, 10, 2.05f, 1.20f, RemWay.Thrust, posture: 1.5f, push: 1.8f, inside: -.70f)
            .HazardOnTarget(BoltMarked, Bolt).Shines(18, 22).Fx(10, 18, FxKind.AfterImage).Gust(10, new Vector2(13f, 1f), .24f).Sword();

        /// <summary>Violet Thunder Step: he is there with his foot, and the cut has the whole of his arm in it.</summary>
        static MoveDef KickAndArc() => new MoveDef(ThunderStep, "Violet Thunder Step", 66)
            .Key(6, One(Coiled(), -.16f, 1.14f, 176f), Ease.OutQuad).Key(12, One(Tall().LegN(96f, -112f, 10f), -.20f, 1.16f, 176f, .20f, 1.20f))
            .Key(16, One(Leaning().LegN(94f, -5f, 20f), -.22f, 1.20f, 176f, .22f, 1.24f), Ease.OutExpo).Key(21, One(Leaning().LegN(92f, -7f, 20f), -.22f, 1.20f, 176f, .22f, 1.24f)).Key(31, One(Coiled().Chest(-24f), .02f, 1.14f, 200f), Ease.InOutQuad)
            .Key(34, Point(Driven(), 1.95f, 1.15f, 2f), Ease.OutExpo).Key(40, Point(Driven().Chest(-4f), 1.80f, 1.24f, 12f)).Key(52, Point(Driven().Chest(-4f), 1.76f, 1.24f, 13f)).Key(66, Scars, Ease.InOutQuad)
            .Travel(6, 16, 1.80f).Travel(24, 34, .60f)
            .Blow(16, 19, HitLevel.Mid, 7, 1.00f, 1.15f, RemWay.Thrust, last: false, posture: 1.3f, push: 1.0f, radius: .14f, stun: 15).Cut(34, 39, HitLevel.Mid, 11, 1.95f, 1.15f, sweep: 25f, down: true, posture: 1.6f, push: 3.0f)
            .Mark(5, RemCues.ThunderStepFx).Fx(6, 16, FxKind.AfterImage).Fx(15, 20, FxKind.TrailFootN).Shines(34, 39).Gust(34, new Vector2(10f, 1f), .2f).Sword();

        // ================================================================ Akari's
        /// <summary>What all three parried cost him of his guard.</summary>
        public const float ShardsGuard = 35f;
        /// <summary>The frames they leave him on: each a little sooner after the last.</summary>
        static readonly int[] ShardsLeave = { 26, 38, 48 };

        /// <summary>One volley: what of it Kage has turned aside.</summary>
        sealed class Volley { public int parried, sent; }

        /// <summary>The pitch of the shard that leaves now: three notes that climb, the same three every time.</summary>
        internal static float ShardNote(Fighter f) => RemMemory.Peek(f)?.Volley is Volley v ? v.sent switch { 1 => 1.2f, 2 => 1.5f, _ => 1f } : 1f;
        /// <summary>The shard that has met Kage now is the third he turned aside: what is heard is all three breaking.</summary>
        internal static bool ThirdTurned(Fighter f) => RemMemory.Peek(f)?.Volley is Volley v && v.parried == ShardsLeave.Length - 1 && f.opponent is { state: not (FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.KO) };

        /// <summary>A shard of a ring of hers: guarded, parried, ducked under or jumped.</summary>
        static readonly ProjectileDef Shard = new()
        {
            id = MemoryShards + ".shard", speed = 11f, radius = .17f, lifeFrames = 80, maxHits = 1, parryable = true, flightCue = RemCues.ShardFlies, hitCue = RemCues.ShardMeets, endCue = RemCues.ShardGone,
            hit = new HitWindow { dmg = 5, level = HitLevel.Mid, kb = new Vector2(.9f, 0f), stun = 7, hitstop = 4, shake = .10f, strikeVector = StrikeVector.Thrust, postureMul = 1.2f },
            onHit = ShardMet,
        };

        static void ShardMet(Projectile p, IHittable t, HitResult result)
        {
            var f = p.Owner;
            if (result is not (HitResult.Parried or HitResult.Countered) || f == null || p.Tag is not Volley volley || ++volley.parried != ShardsLeave.Length) return;
            EffectCues.Play(RemCues.ShardsBroken, f.Pos + Vector2.up * 1.1f, new CueArgs { owner = f, dir = new Vector2(f.facing, 0f), scale = 1f });
            f.AddPosture(ShardsGuard, t as Fighter, MemoryShards);
            f.FlushGuardBreak();
        }

        /// <summary>The <paramref name="number"/>th of the three leaves from where it hung, straight for Kage's breast.</summary>
        static void SendsShard(Fighter f, int number)
        {
            if (f.ctx == null || f.opponent is { state: FState.KO } || RemMemory.Of(f) is not { } mind) return;
            if (number == 0 || mind.Volley is not Volley) mind.Volley = new Volley();
            ((Volley)mind.Volley).sent = number;
            Vector2 from = f.Pos + new Vector2(f.facing * (number == 1 ? .55f : .35f), number == 0 ? 1.55f : number == 1 ? 1.20f : .95f);
            Vector2 to = f.opponent != null ? f.opponent.Pos + Vector2.up * 1.05f : from + Vector2.right * f.facing;
            var way = to - from;
            // never behind him, and never steeper than an arm can throw
            if (way.x * f.facing < .4f) way.x = .4f * f.facing;
            float angle = Mathf.Clamp(Mathf.Atan2(way.y, Mathf.Abs(way.x)) * Mathf.Rad2Deg, -40f, 50f) * Mathf.Deg2Rad;
            var shard = Projectile.SpawnAimed(f.ctx, f, Shard, from, new Vector2(Mathf.Cos(angle) * f.facing, Mathf.Sin(angle)) * Shard.speed);
            shard.Tag = mind.Volley;
        }

        /// <summary>Memory Shards: three rise round him and go one after the other, sooner each time. All three turned aside break on him.</summary>
        static MoveDef ThreeShards()
        {
            var m = new MoveDef(MemoryShards, "Memory Shards", 76)
                .Key(10, One(Tall(), -.16f, 1.00f, -60f, .24f, 1.50f), Ease.OutQuad).Key(22, One(Tall().Chest(13f), -.18f, 1.00f, -60f, -.10f, 1.40f)).Key(26, One(Driven(), -.22f, 1.00f, -58f, .62f, 1.30f), Ease.OutExpo)
                .Key(34, One(Coiled(), -.20f, 1.00f, -58f, -.06f, 1.20f), Ease.InOutQuad).Key(38, One(Driven(), -.22f, 1.00f, -58f, .64f, 1.16f), Ease.OutExpo).Key(45, One(Coiled(), -.20f, 1.00f, -58f, .02f, 1.10f), Ease.InOutQuad)
                .Key(48, One(Driven(), -.26f, 1.02f, -58f, .66f, 1.04f), Ease.OutExpo).Key(60, One(Driven(), -.24f, 1.02f, -58f, .60f, 1.02f)).Key(76, Scars, Ease.InOutQuad)
                .Mark(10, RemCues.ShardsRise).Mark(ShardsLeave[0] - 10, RemCues.SteelGlint).Gust(48, new Vector2(5f, 1f), .16f).Sword();
            for (int i = 0; i < ShardsLeave.Length; i++)
            {
                int number = i;
                m.Step(ShardsLeave[i], f => SendsShard(f, number));
            }
            return m;
        }

        /// <summary>Hollow Reversal: two rings turn before him. They have whatever is struck into them from the front; whoever waits has him open.</summary>
        static MoveDef TwoRings()
        {
            var m = new MoveDef(SakuraGlitch, "Hollow Reversal", 50)
                .Key(4, One(Coiled(), -.20f, .98f, -70f, .52f, 1.24f), Ease.OutQuad).Key(20, One(Coiled(), -.20f, .98f, -70f, .54f, 1.22f)).Key(28, One(Wide(), .02f, .92f, -40f, .30f, 1.00f), Ease.InOutQuad).Key(42, One(Wide(), .04f, .90f, -40f, .28f, .98f))
                .Key(50, Scars, Ease.InOutQuad).Mark(2, RemCues.ReversalRings).Step(1, f => RemMemory.Of(f)).Sword();
            (m.counterFrom, m.counterTo, m.counterFrontOnly, m.counterAnswer) = (4, 20, true, Heel());
            return m;
        }

        /// <summary>
        /// The reel of whoever struck the rings, from the first frame of the heel. What a parry leaves Kage in is 28 frames, with a way out of it from the twelfth; the heel is there on the fourteenth, and nothing
        /// stops it. So he is let go early: from frame 7 he can go where he likes.
        /// </summary>
        const int CaughtFor = 5;

        /// <summary>
        /// The rings have the blow, and he goes over Kage backwards. The heel comes from behind, and no guard and no parry stops it. Its warning is not among its marks: it is there on the very frame the rings
        /// shut, before the fight holds its breath for the catch (<see cref="RemMemory"/>).
        /// </summary>
        static MoveDef Heel() => GonryuCues.Beats(new MoveDef(ReversalHeel, "Hollow Reversal", 48)
            .Key(5, One(P().Hip(0f, .34f, 60f).Chest(20f).Head(8f), -.20f, 1.30f, 150f).LegN(60f, -90f).LegF(80f, -96f), Ease.OutQuad).Key(9, One(Deep(), -.22f, 1.02f, 166f), Ease.InQuad).Key(11, One(Tall().LegN(98f, -110f, 10f), -.24f, 1.10f, 170f))
            .Key(14, One(Leaning().LegN(112f, -5f, 30f), -.26f, 1.16f, 172f), Ease.OutExpo).Key(20, One(Leaning().LegN(110f, -6f, 30f), -.26f, 1.16f, 172f)).Key(48, Scars, Ease.InOutQuad)
            .Vault(1, 9, .95f, 1.50f, .70f, .45f).Invuln(0, 9).NoPush(0, 10)
            .Blow(14, 18, HitLevel.High, 12, .95f, 1.45f, down: true, posture: 1.6f, push: 3.0f, radius: .15f).NoStopping(warns: false)
            .Step(1, LetsGo).Mark(1, RemCues.ReversalCatches).Fx(13, 19, FxKind.TrailFootN).Gust(14, new Vector2(8f, 2f), .18f).Sword(), 12);

        /// <summary>Kage reels no longer than is fair. A guard that the catch has broken is another matter.</summary>
        static void LetsGo(Fighter f)
        {
            var kage = f.opponent;
            if (kage != null && kage.state == FState.Hitstun && kage.Grounded && !kage.GuardBroken) kage.Stagger(CaughtFor);
        }

        // ================================================================ Takashi's
        const int EchoLaid = 20, EchoOpensOn = 46;
        /// <summary>
        /// The cut that hangs where the blade went. It opens on the frame his foot comes, one answer for both: a low guard, a parry, or not being there. So where the foot has met Kage already, it lets him be.
        /// What it does is his own (<see cref="Tears"/>): a hazard can't be parried, and a cut of his can.
        /// </summary>
        static readonly HazardDef Hanging = new()
        {
            id = HollowEchoCut + ".echo", telegraphFrames = EchoOpensOn - EchoLaid, withMove = true, endsWithMove = true, strikeFrames = 3, size = new Vector2(1.9f, 1.9f), telegraphCue = RemCues.EchoHangs,
            strikeCue = RemCues.EchoOpens, noHit = true, touch = Tears,
            hit = new HitWindow { dmg = 7, level = HitLevel.Mid, kb = new Vector2(1.4f, .3f), stun = 22, hitstop = 7, shake = .18f, heavy = true, sword = true, postureMul = 1.3f, strikeVector = StrikeVector.Mid },
        };

        /// <summary>The cut opens on Kage, once, as something thrown that can be parried. It is his still: it costs him nothing but the cut.</summary>
        static void Tears(Hazard h, Fighter foe)
        {
            var f = h.Owner;
            if (h.Tag != null || f == null || RemMemory.Of(f) is { } mind && mind.JustMet(HollowEchoCut, 1)) return;
            var w = h.Def.hit;
            float side = Mathf.Abs(foe.Pos.x - h.Centre.x) > .05f ? Mathf.Sign(foe.Pos.x - h.Centre.x) : f.facing;
            var at = new Vector2(foe.Pos.x - side * .1f, foe.Pos.y + 1.05f);
            var way = new Vector2(side, .2f).normalized;
            var info = new HitInfo
            {
                attacker = f, w = w, dmg = DamageCalc.For(f, foe, w.dmg, false, true), kb = new Vector2(w.kb.x * side, w.kb.y), zone = HitZone.Body, contact = at, moveId = h.Def.id, window = -1,
                origin = HitOrigin.Projectile, parryable = true, strikeVector = w.strikeVector, hasStrikeGeometry = true, strikePoint = HitPoint.Blade, strikeBase = at - way * .8f, strikeTip = at + way * .8f,
                swingDir = way, strikeTime = -1f,
            };
            if (ExternalHit.Deliver(f, foe, info, out var result) != ExternalHit.Outcome.Missed) h.Tag = result;
        }

        /// <summary>Hollow Echo Cut: out of the scabbard and back. The blade clicks home, and then the foot comes along the deck and the cut opens over it.</summary>
        static MoveDef DrawAndEcho() => new MoveDef(HollowEchoCut, "Hollow Echo Cut", 80)
            .Key(8, One(Deep(), -.10f, .92f, 190f, .00f, .92f), Ease.OutQuad).Key(12, One(Deep(), -.13f, .92f, 192f, -.02f, .92f))
            .Key(16, Point(Driven(), 1.90f, 1.50f, 12f), Ease.OutExpo).Key(23, Point(Driven().Chest(-4f), 1.74f, 1.66f, 24f)).Key(34, One(Wide(), .16f, 1.06f, 176f, .12f, .94f), Ease.InOutQuad).Key(40, One(Deep(), -.06f, .92f, 188f, -.02f, .92f))
            .Key(46, One(Deep().Hip(.02f, -.46f, 6f).FootN(.72f, .14f), -.10f, .92f, 186f, -.04f, .94f), Ease.OutExpo).Key(54, One(Deep().Hip(.02f, -.46f, 6f).FootN(.68f, .14f), -.10f, .92f, 186f, -.04f, .94f)).Key(80, Scars, Ease.InOutQuad)
            .Travel(8, 16, .45f).Travel(38, 46, .30f)
            .Cut(16, 20, HitLevel.High, 9, 1.90f, 1.50f, sweep: -35f, last: false, posture: 1.4f, stun: 18).Blow(46, 50, HitLevel.Low, 8, 1.05f, .20f, down: true, push: 1.4f, radius: .12f)
            .Hazard(EchoLaid, Hanging, 1.15f).Mark(36, RemCues.EchoClick).Shines(16, 20).Fx(45, 51, FxKind.TrailFootN).Fx(46, 46, FxKind.Dust).Gust(16, new Vector2(10f, 2f), .18f).Sword();

        // ================================================================ where they touch
        /// <summary>Static Burst: the palm, and everything that crackles in him behind it.</summary>
        static MoveDef PalmAndStatic() => new MoveDef(GlitchPush, "Static Burst", 40)
            .Key(5, One(Coiled(), -.18f, 1.00f, -60f, -.14f, 1.16f), Ease.OutQuad).Key(10, One(Coiled(), -.20f, 1.00f, -60f, -.20f, 1.18f))
            .Key(13, One(Driven(), -.22f, 1.00f, -58f, .66f, 1.25f), Ease.OutExpo).Key(20, One(Driven(), -.22f, 1.00f, -58f, .62f, 1.20f)).Key(40, Scars, Ease.InOutQuad)
            .Travel(6, 13, .12f).Armour(3, 12)
            .Blow(13, 17, HitLevel.Mid, 4, .85f, 1.25f, RemWay.Thrust, posture: 1.4f, push: PushAway.Shove + 1.4f, radius: .16f, stun: PushAway.Stun)
            .Mark(13, RemCues.StaticBurst).Mark(13, RemCues.StaticTorn).Gust(13, new Vector2(8f, 0f), .18f).Sword();

        // ================================================================ two scars in a row
        /// <summary>Frames he is open after the second of two scars.</summary>
        const int OpenAfterTwo = 38;
        /// <summary>From here on the cut that hangs, and from further off the shards.</summary>
        const float EchoWithin = 2.3f;
        static MoveDef _shardsFirst, _echoFirst;

        /// <summary>The second of the two: the same move as ever, and the frames after its last blow are <see cref="OpenAfterTwo"/>, made even.</summary>
        static MoveDef Spent(MoveDef m, int lastBlow)
        {
            m.total = (lastBlow + OpenAfterTwo + 1) / 2 * 2;
            return m;
        }

        static MoveDef First(MoveDef m, int release, MoveDef second)
        {
            GonryuCues.Beats(m, release).Mark(1, RemCues.ChainBegins);
            return m.ThenAgainst(second);
        }

        /// <summary>His health is below half, whatever phase he is in.</summary>
        static bool BelowHalf(Fighter f) => f != null && f.health <= f.maxHealth * ChainBelow;

        static AbilityDef Chained()
        {
            _shardsFirst = First(ThreeShards(), ShardsLeave[0], Spent(GonryuCues.Beats(LungeAndBolt(), 16), BoltFalls + Bolt.strikeFrames - 1));
            _echoFirst = First(DrawAndEcho(), 14, Spent(GonryuCues.Beats(FreezeAndBlink(), 12), 41));
            _shardsFirst.variantFor = f => f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) <= EchoWithin ? _echoFirst : _shardsFirst;
            var a = BossAbility.Reg(SiphonChain, _shardsFirst, 16.0, .5f, 5.0f, .8f);
            a.mayStart = BelowHalf;
            Also(Siphon, a.id);
            return a;
        }

        // ================================================================ his kit
        static partial void RegisterSiphon()
        {
            SiphonMove = GonryuCues.Beats(TakesThemIn(), 62);
            Art(Siphon, LungeAndBolt(), 16, 6.5, 1.5f, 4.3f, .6f);
            Art(Siphon, KickAndArc(), 14, 2.8, .7f, 2.9f, .7f).weight = 1.4f;
            Art(Siphon, ThreeShards(), ShardsLeave[0], 7.0, 1.7f, 6.5f, .6f).landsLater = true;
            Art(Siphon, TwoRings(), 4, 8.0, 0f, 2.2f, .3f).weight = .6f;
            Art(Siphon, DrawAndEcho(), 14, 5.0, .4f, 2.3f, .6f);
            Shove(Siphon, PalmAndStatic(), 11, 1.3f);
            // the hilt and the knee are his in this phase too: he is not helpless where they touch
            Also(Siphon, HiltCheck);
            Chained();
        }
    }
}
