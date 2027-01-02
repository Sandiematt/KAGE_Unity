using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Full Hollow Singularity, his last phase: the mask closes, he hangs over the deck, and what the other two phases had apart comes together. <see cref="RiftRend"/> sends the cut on along the deck,
    /// <see cref="PhantomPredation"/> is three blinks with a blow out of each, <see cref="ZeroPointFlurry"/> steel four times and then the claw, <see cref="CorruptionCrush"/> leaves the deck burning, and a
    /// rift or a crush that Kage got out of may turn out not to have been (<see cref="HollowRewind"/>). What he keeps about himself meanwhile is a <see cref="RemSingularity"/>.
    /// </summary>
    public static partial class RemAbilities
    {
        static Pose Hangs => Hovering();

        // ================================================================ off the deck
        /// <summary>His feet follow these heights over the deck, in metres at these frames of the move, and gravity waits. Whatever ends the move lets him fall.</summary>
        static MoveDef Floats(this MoveDef m, params (int frame, float up)[] way)
        {
            int from = way[0].frame, to = way[^1].frame;
            m.Hang(from, to);
            for (int k = from; k <= to; k++) m.Step(k, f => TakashiAbilities.FliesAt(f, HeightAt(way, f.MoveTime)));
            return m;
        }

        /// <summary>Fastest off the deck, slowest at the top, and faster and faster down.</summary>
        static float HeightAt((int frame, float up)[] way, float t)
        {
            for (int i = 1; i < way.Length; i++)
            {
                if (t > way[i].frame) continue;
                float u = Mathf.InverseLerp(way[i - 1].frame, way[i].frame, t), a = way[i - 1].up, b = way[i].up;
                return Mathf.Lerp(a, b, b > a ? 1f - (1f - u) * (1f - u) : u * u);
            }
            return way[^1].up;
        }

        /// <summary>A step that does not run past Kage: he stops this far before him.</summary>
        static MoveDef NoNearer(this MoveDef m, int from, int to, float metres)
        {
            for (int k = from; k <= to; k++)
                m.Step(k, f =>
                {
                    if (f.opponent == null || f.rb == null) return;
                    float ahead = (f.opponent.Pos.x - f.Pos.x) * f.facing;
                    if (ahead > 0f && ahead < metres) f.rb.linearVelocity = new Vector2(0f, f.rb.linearVelocity.y);
                });
            return m;
        }

        internal static void TurnsToHim(Fighter f)
        {
            if (f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) > .05f) f.SetFacing(f.opponent.Pos.x - f.Pos.x, true);
        }

        // ================================================================ the change
        /// <summary>The wisps break, both his hands go to his face, and when they come away the mask is on it. Nothing hurts him in it and nothing hurts Kage.</summary>
        static MoveDef Closes() => new MoveDef(HollowEntry, "Full Hollow Singularity", 90).TrueTime()
            .Key(8, One(Deep().Chest(-20f), .16f, .84f, -50f, .20f, .92f), Ease.OutQuad).Key(14, One(Tall().Chest(18f).Head(12f), -.36f, 1.24f, 150f, .44f, 1.30f), Ease.OutExpo).Key(24, One(Tall().Chest(14f).Head(8f), -.32f, 1.18f, 150f, .40f, 1.24f))
            .Key(36, One(Coiled().Chest(-16f).Head(-14f), .12f, 1.52f, 112f, .16f, 1.58f), Ease.InOutQuad).Key(52, One(Deep().Chest(-24f).Head(-18f), .14f, 1.36f, 112f, .18f, 1.42f), Ease.InOutQuad)
            .Key(58, One(Tall().Chest(22f).Head(16f), -.44f, 1.20f, 196f, .54f, 1.34f), Ease.OutExpo).Key(78, One(Tall().Chest(24f).Head(18f), -.46f, 1.22f, 198f, .56f, 1.36f)).Key(90, Hangs, Ease.InOutQuad)
            .Invuln(0, 90).NoPush(0, 84)
            .Step(0, TurnsToHim).Mark(14, RemCues.WispsBreak).Mark(36, RemCues.MaskCloses).Mark(58, RemCues.HollowRoars).Mark(84, RemCues.HollowHangs)
            .Gust(14, new Vector2(0f, 6f), .3f).Gust(58, new Vector2(7f, 4f), .5f).Sword();

        // ================================================================ the sword goes on along the deck
        /// <summary>
        /// The crescent: low, so it is jumped, guarded low or parried. It goes by whoever still reels from the cut it came out of, or holds his guard against it: one answer is asked for at a time.
        /// </summary>
        static readonly ProjectileDef Crescent = new()
        {
            id = RiftRend + ".wave", speed = 9.5f, radius = .16f, lifeFrames = 84, maxHits = 1, groundWave = true, parryable = true, flightCue = RemCues.RiftRuns, hitCue = RemCues.RiftMeets, endCue = RemCues.RiftSpent,
            samples = new[] { new Vector2(0f, .16f), new Vector2(0f, .34f), new Vector2(.05f, .50f) },
            hit = new HitWindow { dmg = 8, level = HitLevel.Low, kb = new Vector2(1.8f, 2.4f), stun = 24, hitstop = 7, shake = .22f, sword = true, heavy = true, knockdown = true, postureMul = 1.3f, strikeVector = StrikeVector.Low },
            canHit = (_, t) => t is not Fighter { state: FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down },
        };

        /// <summary>Rift Rend: wide and high, and what it has cut goes on along the deck. Whoever ducks the blade jumps the wave. Parried, there is no wave.</summary>
        static MoveDef CutsTheDeck() => new MoveDef(RiftRend, "Rift Rend", 52)
            .Key(8, One(Afloat().Chest(-18f), .06f, 1.20f, 196f), Ease.OutQuad).Key(16, One(Afloat().Chest(-24f), .02f, 1.22f, 204f))
            .Key(20, Point(Driven().Hip(.16f, -.06f, -10f), 1.90f, 1.40f, 10f), Ease.OutExpo).Key(25, Point(Driven().Hip(.16f, -.10f, -12f), 1.72f, .86f, -18f), Ease.Linear).Key(38, Point(Driven().Hip(.14f, -.10f, -10f), 1.66f, .82f, -19f)).Key(52, Hangs, Ease.InOutQuad)
            .Travel(10, 20, .40f)
            .Cut(20, 25, HitLevel.High, 11, 1.90f, 1.40f, sweep: 30f, posture: 1.5f, push: 2.0f)
            .Step(1, Remembers).Throw(24, Crescent, new Vector2(1.15f, 0f)).Step(34, UndoesIt).Mark(24, RemCues.RiftLeaves).Shines(20, 25).Gust(20, new Vector2(10f, 2f), .2f).Sword();

        // ================================================================ gone three times
        /// <summary>The blows of it that Kage has to turn aside for all of it to fall down on him.</summary>
        internal const int PredationBlows = 3;
        /// <summary>Frames he lies open then.</summary>
        public const int PredationOpen = 60;
        const float OverHead = 2.2f;

        /// <summary>
        /// Phantom Predation: gone, and a cut from Kage's other side; gone, and a heel from this one; gone, and down on him from over his head. He comes out where Kage is at that moment, and a guard held against
        /// the first blow turns by itself.
        /// </summary>
        static MoveDef HuntsHim() => new MoveDef(PhantomPredation, "Phantom Predation", 106)
            .Key(6, One(Afloat(), -.14f, 1.10f, 170f), Ease.OutQuad).Key(9, One(Afloat(), -.18f, 1.12f, 174f)).Key(14, One(Coiled(), -.18f, 1.30f, 158f))
            .Key(18, Point(Driven(), 1.80f, 1.20f, 2f), Ease.OutExpo).Key(24, Point(Driven().Chest(-4f), 1.66f, 1.10f, -6f)).Key(32, One(Tall().LegN(92f, -112f, 10f), -.20f, 1.16f, 176f, .20f, 1.20f), Ease.InOutQuad)
            .Key(36, One(Leaning().LegN(104f, -5f, 24f), -.24f, 1.20f, 176f, .22f, 1.24f), Ease.OutExpo).Key(42, One(Leaning().LegN(100f, -7f, 24f), -.24f, 1.20f, 176f, .22f, 1.24f)).Key(50, One(Afloat().Chest(15f), -.04f, 1.78f, 118f, -.08f, 1.68f))
            .Key(57, One(Afloat().Chest(17f), -.06f, 1.80f, 122f, -.10f, 1.70f)).Key(60, Point(Driven(), 1.50f, 1.40f, 16f, .30f, 1.16f), Ease.InCubic).Key(65, Point(Deep(), 1.60f, .60f, -18f, .32f, .78f), Ease.Linear).Key(88, Point(Deep(), 1.56f, .58f, -19f, .32f, .76f))
            .Key(106, Hangs, Ease.InOutQuad)
            .VanishAgain(9, 12).VanishAgain(27, 30).VanishAgain(46, 49).NoPush(9, 62).Floats((49, OverHead), (52, OverHead), (59, 0f))
            .Cut(18, 21, HitLevel.Mid, 8, 1.80f, 1.20f, sweep: 30f, last: false, push: .4f, inside: .10f, stun: 14).Blow(36, 39, HitLevel.Mid, 8, 1.20f, 1.30f, RemWay.Thrust, last: false, push: .4f, radius: .15f, stun: 15)
            .Cut(60, 65, HitLevel.Overhead, 12, 1.60f, .60f, sweep: 80f, down: true, posture: 1.5f, push: 2.6f, inside: .05f, radius: .13f)
            .Step(0, f => RemSingularity.Of(f)?.Hunts()).Step(12, f => Beside(f, 1.40f)).Step(30, f => Beside(f, .95f)).Step(49, ComesOver)
            .Mark(9, RemCues.BlinkOut).Mark(12, RemCues.BlinkIn).Mark(27, RemCues.BlinkOut).Mark(30, RemCues.BlinkIn).Mark(46, RemCues.BlinkOut).Mark(49, RemCues.BlinkIn)
            .Shines(18, 21).Fx(35, 40, FxKind.TrailFootN).Shines(60, 65).Fx(61, 61, FxKind.Dust).Gust(60, new Vector2(3f, -12f), .22f).Sword();

        /// <summary>Over him, a step to the side he is not looking to, so that the edge and not the man comes down on him.</summary>
        static void ComesOver(Fighter f)
        {
            Beside(f, 1.20f);
            f.Warp(new Vector2(f.Pos.x, f.Floor + OverHead), f.opponent != null ? f.opponent.Pos.x : float.NaN);
        }

        // ================================================================ five blows
        /// <summary>Zero-Point Flurry: in, at his head, at his feet, from behind him, and while all of that is steel, the fifth is the claw: it goes back first, for fourteen frames.</summary>
        static MoveDef FiveBlows() => new MoveDef(ZeroPointFlurry, "Zero-Point Flurry", 126)
            .Key(7, One(Coiled(), -.12f, 1.30f, 152f), Ease.OutQuad).Key(11, One(Coiled(), -.16f, 1.32f, 156f))
            .Key(14, Point(Driven(), 1.80f, 1.20f, 4f), Ease.OutExpo).Key(19, One(Wide(), .02f, 1.06f, 186f)).Key(25, One(Tall().LegN(88f, -106f, 10f), -.20f, 1.10f, 180f, .18f, 1.18f), Ease.InOutQuad)
            .Key(28, One(Leaning().LegN(118f, -5f, 30f), -.26f, 1.16f, 178f), Ease.OutExpo).Key(33, One(Leaning().LegN(112f, -8f, 30f), -.26f, 1.16f, 178f)).Key(41, One(Deep(), -.12f, .90f, 192f), Ease.InOutQuad)
            .Key(44, Point(Deep().Hip(.06f, -.46f, -8f), 1.80f, .30f, -3f), Ease.OutExpo).Key(49, Point(Deep().Hip(.06f, -.46f, -8f), 1.70f, .32f, -4f)).Key(56, One(Coiled(), -.14f, 1.28f, 154f))
            .Key(62, Point(Driven(), 1.85f, 1.20f, 2f), Ease.OutExpo).Key(67, One(Wide(), -.10f, 1.08f, 192f, -.20f, 1.08f)).Key(74, One(Deep().Chest(12f), -.22f, 1.04f, 196f, -.46f, 1.16f), Ease.InOutQuad).Key(80, One(Deep().Chest(15f), -.24f, 1.04f, 197f, -.50f, 1.18f))
            .Key(82, Hand(Driven(), .66f, 1.15f), Ease.OutExpo).Key(90, Hand(Driven(), .62f, 1.10f)).Key(108, Hand(Deep(), .48f, .80f), Ease.InOutQuad).Key(126, Hangs, Ease.InOutQuad)
            .Travel(6, 14, .35f).Travel(20, 28, .55f).Travel(36, 44, .30f).Travel(72, 82, .40f)
            .Cut(14, 17, HitLevel.Mid, 5, 1.80f, 1.20f, sweep: 30f, last: false, posture: .9f, stun: 13).Blow(28, 31, HitLevel.High, 6, 1.00f, 1.50f, last: false, posture: .9f, radius: .15f, stun: 15)
            .Cut(44, 47, HitLevel.Low, 6, 1.80f, .30f, last: false, posture: .9f, push: .3f, stun: 15).Cut(62, 65, HitLevel.Mid, 8, 1.85f, 1.20f, sweep: -30f, last: false, posture: 1.1f, stun: 14)
            .Claw(82, 87, HitLevel.Mid, 13, 1.60f, 1.15f, down: true, push: 3.2f, radius: .15f, warns: 14)
            .Vanish(50, 53).Invuln(50, 53).NoPush(50, 55).Step(53, BehindHim).Mark(50, RemCues.BlinkOut).Mark(53, RemCues.BlinkIn)
            .Shines(14, 17).Fx(27, 32, FxKind.TrailFootN).Shines(44, 47).Shines(62, 65).Gust(82, new Vector2(10f, 1f), .2f).Sword();

        // ================================================================ the deck
        /// <summary>The rift lies open for so many frames, and burns whoever stands in it once in so many.</summary>
        internal const int RiftLasts = 180, RiftEvery = 42;
        /// <summary>Its last frames, in which it draws shut and is harmless.</summary>
        internal const int RiftShuts = 20;

        /// <summary>The rift: 2.2 m of the deck for 3 s. It is jumped over, rolled through or waited for.</summary>
        static readonly HazardDef Rift = new()
        {
            id = CorruptionCrush + ".rift", telegraphFrames = 0, strikeFrames = RiftLasts, size = new Vector2(2.2f, .32f), noHit = true, touch = Burns, telegraphCue = RemCues.RiftFloor, strikeCue = RemCues.CrushLands,
            hit = new HitWindow { dmg = 3, level = HitLevel.Unblockable, kb = new Vector2(.5f, 0f), stun = 11, hitstop = 3, shake = .10f, keepsFeet = true, trueStun = true, postureMul = 0f },
        };

        static void Burns(Hazard h, Fighter foe)
        {
            var f = h.Owner;
            if (f == null || h.Age > RiftLasts - RiftShuts || h.Tag is int next && h.Age < next) return;
            // not out of the blow that has opened it, and nobody who can't leave it
            if (h.Age < 12 || foe.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down) return;
            float side = foe.Pos.x >= h.Centre.x ? 1f : -1f;
            var w = h.Def.hit;
            var info = new HitInfo
            {
                attacker = f, w = w, dmg = DamageCalc.For(f, foe, w.dmg, false, false), kb = new Vector2(w.kb.x * side, 0f), zone = HitZone.Legs, contact = foe.Pos + Vector2.up * .25f, moveId = h.Def.id, window = -1,
                origin = HitOrigin.Hazard,
            };
            if (ExternalHit.Deliver(f, foe, info, out _) == ExternalHit.Outcome.Missed) return;
            h.Tag = h.Age + RiftEvery;
            if (f.PresentsCombat) EffectCues.Play(RemCues.RiftBurns, new Vector2(foe.Pos.x, h.transform.position.y), new CueArgs { owner = f, dir = new Vector2(side, 0f), scale = 1f });
        }

        /// <summary>One rift at a time: the last one is gone when his hand is in the deck again.</summary>
        internal static void OneRift(Fighter f)
        {
            if (f.ctx == null) return;
            for (int i = f.ctx.Hazards.Count - 1; i >= 0; i--) if (f.ctx.Hazards[i] is { } h && h.Owner == f && h.Def == Rift) h.Kill();
        }

        /// <summary>The rift opens under his hand, on the deck he comes down on and never at the height he is at himself.</summary>
        static void TearsTheDeck(Fighter f)
        {
            OneRift(f);
            if (f.ctx != null) Hazard.Spawn(f.ctx, f, Rift, new Vector2(Mathf.Clamp(f.Pos.x + f.facing * .90f, f.StageLeft, f.StageRight), f.Floor));
        }

        /// <summary>Corruption Crush: up, with the claw over his head, and the hand in the deck. Under it there is room to run through, and then he has his hand in the deck.</summary>
        static MoveDef HandInTheDeck() => new MoveDef(CorruptionCrush, "Corruption Crush", 74)
            .Key(8, One(Deep(), -.20f, .94f, 190f, .00f, .70f), Ease.OutQuad).Key(10, One(Deep(), -.20f, .94f, 190f, -.02f, .68f)).Key(20, One(Afloat().Chest(14f), -.26f, 1.06f, 200f, .10f, 1.84f), Ease.OutQuad).Key(30, One(Afloat().Chest(18f), -.28f, 1.06f, 202f, .02f, 1.92f))
            .Key(36, One(Deep().Hip(.10f, -.48f, -14f), -.26f, 1.02f, 200f, .58f, .36f), Ease.InCubic).Key(56, One(Deep().Hip(.10f, -.48f, -14f), -.26f, 1.00f, 200f, .56f, .36f)).Key(74, Hangs, Ease.InOutQuad)
            .Travel(10, 34, 1.80f).NoNearer(14, 34, .80f).NoPush(12, 40).Floats((10, 0f), (28, 2.4f), (35, 0f))
            .Claw(36, 40, HitLevel.Overhead, 15, .90f, .35f, down: true, push: 2.4f, radius: .22f, warns: 24)
            .Step(1, Remembers).Step(36, TearsTheDeck).Step(52, UndoesIt).Mark(10, RemCues.CrushLeaps).Gust(10, new Vector2(3f, 10f), .2f).Gust(36, new Vector2(2f, -14f), .26f).Sword();

        // ================================================================ it has not been
        static MoveDef _undone;
        static void UndoesIt(Fighter f) => GoesBack(f, _undone, HollowRewindEvery);

        /// <summary>Singularity Rewind: what he began is taken back, and the point comes instead, over two metres and at once.</summary>
        static MoveDef PointInstead() => new MoveDef(HollowRewind, "Singularity Rewind", 66)
            .Key(4, Point(Driven(), 1.66f, .84f, -19f)).Key(9, Point(Driven(), 1.80f, 1.40f, 10f), Ease.Linear).Key(16, One(Afloat().Chest(-24f), .02f, 1.22f, 204f), Ease.Linear)
            .Key(22, One(Coiled(), -.30f, 1.20f, 5f, .30f, 1.16f), Ease.InOutQuad).Key(27, One(Coiled(), -.36f, 1.20f, 3f, .32f, 1.16f))
            .Key(30, Point(Driven(), 2.05f, 1.20f, 0f), Ease.OutExpo).Key(48, Point(Driven(), 2.00f, 1.20f, 0f)).Key(66, Hangs, Ease.InOutQuad)
            .Travel(22, 30, 2.20f).NoNearer(22, 30, .95f)
            .Cut(30, 34, HitLevel.Mid, 11, 2.05f, 1.20f, RemWay.Thrust, down: true, posture: 1.6f, push: 3.0f, inside: -.40f)
            .RunsBackTo(16).Shines(30, 34).Fx(22, 30, FxKind.AfterImage).Gust(22, new Vector2(13f, 1f), .22f).Sword();

        // ================================================================ where they touch
        /// <summary>Void Implosion: everything draws in to his knee and goes out again, and Kage with it.</summary>
        static MoveDef KneeAndVoid() => new MoveDef(VoidShove, "Void Implosion", 38)
            .Key(5, One(Coiled(), -.18f, 1.04f, -50f, .18f, 1.20f), Ease.OutQuad).Key(9, One(Coiled(), -.20f, 1.06f, -50f, .20f, 1.22f).LegN(44f, -84f))
            .Key(12, One(Tall().Hip(.14f, .04f, 8f), -.30f, 1.10f, -48f, -.16f, 1.16f).LegN(106f, -118f, 12f), Ease.OutExpo).Key(18, One(Tall().Hip(.14f, .04f, 8f), -.30f, 1.10f, -48f, -.16f, 1.16f).LegN(102f, -116f, 12f)).Key(38, Hangs, Ease.InOutQuad)
            .Travel(5, 12, .15f).Armour(3, 11)
            .Blow(12, 16, HitLevel.Mid, 4, .65f, 1.05f, RemWay.Thrust, posture: 1.4f, push: PushAway.Shove + 2.0f, radius: .18f, stun: PushAway.Stun)
            .Mark(12, RemCues.VoidPush).Gust(12, new Vector2(9f, 1f), .2f).Sword();

        // ================================================================ his kit
        static partial void RegisterHollow()
        {
            const int k = Singularity;
            HollowMove = GonryuCues.Beats(Closes(), 56);
            _undone = GonryuCues.Beats(PointInstead(), 28);
            Art(k, CutsTheDeck(), 18, 3.6, .6f, 5.6f, .75f).weight = 1.3f;
            Art(k, HuntsHim(), 16, 8.0, .8f, 6.5f, .65f, (_, kage) => kage != null && kage.Grounded && !kage.IsDown);
            Art(k, FiveBlows(), 12, 4.0, .3f, 2.3f, .75f).weight = 1.4f;
            Art(k, HandInTheDeck(), 33, 7.5, 1.1f, 3.9f, .6f, (_, kage) => kage != null && !kage.IsDown);
            // nothing throws Kage off the man who kneels before him
            Shove(k, KneeAndVoid(), 10, 1.25f).mayStart = f => !InMaskFalls(f);
            Also(k, HiltCheck);
        }

        static partial void HollowStrings(System.Action<string, string[]> from)
        {
            from(RiftRend, new[] { PhantomPredation, ZeroPointFlurry });
            from(ZeroPointFlurry, new[] { RiftRend, CorruptionCrush });
            from(PhantomPredation, new[] { RiftRend, ZeroPointFlurry });
            from(CorruptionCrush, new[] { ZeroPointFlurry, RiftRend });
            from(VoidShove, new[] { RiftRend, CorruptionCrush, PhantomPredation });
        }

        static partial void HollowEnters(Fighter f, int phase)
        {
            if (f == null || f.ctx == null) return;
            OneRift(f);                     // RemMemory leaves what strikes as somebody falls to end by itself, and this one would go on into the next round
            var s = RemSingularity.Of(f);
            if (phase == Half) s.Begins();
        }
    }

    /// <summary>
    /// What goes on in him beside the move he is in, one for each Rem and fight, in the fight's late tick: how long nobody has hurt him (the Corruption Shell), which of Phantom Predation's blows Kage has turned
    /// aside, and the Chorus with what it leaves behind (RemAbilities.Finale.cs). What lies on the deck and flies is put away by <see cref="RemMemory"/>, which hears the same fight.
    /// </summary>
    public sealed partial class RemSingularity : ILateTick
    {
        /// <summary>The Corruption Shell: after so many frames without a hurt or a parry his guard bar empties itself by so much a second.</summary>
        internal const int ShellAfter = 210;
        internal const float ShellEases = 8f;

        readonly Fighter _f;
        readonly FightContext _ctx;
        int _unhurt, _turned;
        bool _falls, _over;

        /// <summary>The shell is shut: his guard bar empties itself.</summary>
        public bool ShellShut { get; private set; }

        RemSingularity(Fighter f)
        {
            (_f, _ctx) = (f, f.ctx);
            _ctx.LateTicks.Add(this);
            _ctx.Events.Published += Hears;
        }

        public static RemSingularity Peek(Fighter f)
        {
            if (f?.ctx == null) return null;
            var ticks = f.ctx.LateTicks;
            for (int i = 0; i < ticks.Count; i++) if (ticks[i] is RemSingularity s && s._f == f) return s;
            return null;
        }
        /// <summary>His, made when it is first asked for; null outside a fight.</summary>
        internal static RemSingularity Of(Fighter f) => f?.ctx == null ? null : Peek(f) ?? new RemSingularity(f);

        bool Plays(MoveDef m) => m != null && _f.IsAttacking && _f.move == m;

        /// <summary>A new round: nothing of the last one.</summary>
        internal void Begins()
        {
            (_unhurt, _turned, _falls, _over, ShellShut) = (0, 0, false, false, false);
            (_finale, _answered, MaskBroken) = (Finale.Waits, false, false);
            LetsGo();
        }

        /// <summary>He begins to hunt: none of the three has been turned aside.</summary>
        internal void Hunts() => _turned = 0;

        void Hears(CombatEvent e)
        {
            if (_f == null) return;
            switch (e.Type)
            {
                case CombatEventType.KnockedOut when e.Target == _f || e.Target == _f.opponent:
                    _over = true;
                    (_falls, _answered, ShellShut) = (false, false, false);
                    LetsGo();
                    break;
                case CombatEventType.Hit when e.Target == _f && e.Damage > 0f:
                    _unhurt = 0;
                    break;
                // a counter stance of Kage's that catches the blow is as good an answer as a parry (CombatEventType.Countered)
                case CombatEventType.Parried or CombatEventType.Countered when e.Source == _f:
                    _unhurt = 0;
                    bool clash = e.MoveId == RemAbilities.Clash;
                    if (clash) _answered = _finale != Finale.Over;
                    if (e.MoveId == RemAbilities.PhantomPredation && e.Window is >= 0 and < RemAbilities.PredationBlows)
                    {
                        _turned |= 1 << e.Window;
                        _falls = _turned == (1 << RemAbilities.PredationBlows) - 1;
                    }
                    if (e.Type == CombatEventType.Parried && _f.PresentsCombat && Vfx.I != null) Vfx.I.RemParried(e.Target != null && e.Target.HasParryContact ? e.Target.LastParryContact : e.Contact, _f.facing, clash || _falls);
                    break;
            }
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            if (_over)
            {
                RemAbilities.OneRift(_f);
                // both stand again: another round, whoever began it
                if (_f.state is FState.KO or FState.Victory || _f.health <= 0f || _f.opponent == null || _f.opponent.state is FState.KO or FState.Victory || _f.opponent.health <= 0f) return;
                Begins();
            }
            if (_f.state == FState.KO || _f.health <= 0f) return;
            TickFinale();
            if (_falls) Falls();
            if (_ctx.Clock.Advances(_f)) TickShell();
        }

        /// <summary>All three turned aside: he falls out of the air and lies open, longer than one parry leaves him.</summary>
        void Falls()
        {
            (_falls, _turned) = (false, 0);
            if (_f.state is FState.Thrown or FState.Launched or FState.Down) return;
            if (!_f.GuardBroken) _f.Stagger(RemAbilities.PredationOpen);
            if (_f.PresentsCombat) EffectCues.Play(RemCues.PredationFalls, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
        }

        void TickShell()
        {
            var kage = _f.opponent;
            bool may = RemAbilities.In(_f, RemAbilities.Singularity) && !Plays(RemAbilities.HollowMove) && _finale is Finale.Waits or Finale.Over && !RemAbilities.InMaskFalls(_f) && !_f.GuardBroken
                && kage != null && kage.controlEnabled && kage.state != FState.KO;
            if (!may) { (_unhurt, ShellShut) = (0, false); return; }
            bool shut = ++_unhurt > ShellAfter;
            if (shut && !ShellShut && _f.PresentsCombat) EffectCues.Play(RemCues.ShellCloses, _f.Pos + Vector2.up * 1.1f, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
            ShellShut = shut;
            if (shut) _f.EasePosture(ShellEases / 60f);
        }
    }
}
