using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The kills of a chained execution (<see cref="ChainExecutions"/>, docs/chain-executions.md): three or four for each weapon family, 40 to 48 frames
    /// long, in the weapon he holds. Most have one blow that opens the foe and one that ends it; the single ones are a blow he puts all of himself into.
    /// They are cut together from drawings the weapon already has (SpriteSplices.Finishers.cs), and those time them; the frames here are for his skeleton.
    /// </summary>
    public static partial class Finishers
    {
        public const string PassingMoon = "TakedownPassingMoon", StillHeart = "TakedownStillHeart", CrossedRain = "TakedownCrossedRain", ReedCutter = "TakedownReedCutter";
        public const string SwallowsWake = "TakedownSwallowsWake", FallingScissors = "TakedownFallingScissors", TwoHearts = "TakedownTwoHearts";
        public const string RiverStake = "TakedownRiverStake", RunThrough = "TakedownRunThrough", CrescentFall = "TakedownCrescentFall";
        public const string ReeledMoon = "TakedownReeledMoon", HookAndHarvest = "TakedownHookAndHarvest", TurningSickle = "TakedownTurningSickle";
        public const string SkyAndEarth = "TakedownSkyAndEarth", HalvingStroke = "TakedownHalvingStroke", OniRising = "TakedownOniRising";
        public const string Moonfall = "TakedownMoonfall", ThunderNeedle = "TakedownThunderNeedle", ThunderPass = "TakedownThunderPass";
        public const string BrokenReed = "TakedownBrokenReed", KneeGate = "TakedownKneeGate", HeelGate = "TakedownHeelGate", IronCross = "TakedownIronCross";

        static readonly Dictionary<string, string[]> Takedowns = new()
        {
            [WeaponFamilies.Katana] = new[] { PassingMoon, StillHeart, CrossedRain, ReedCutter },
            [WeaponFamilies.Twin] = new[] { SwallowsWake, FallingScissors, TwoHearts },
            [WeaponFamilies.Spear] = new[] { RiverStake, RunThrough, CrescentFall },
            [WeaponFamilies.Chain] = new[] { ReeledMoon, HookAndHarvest, TurningSickle },
            [WeaponFamilies.Cleaver] = new[] { SkyAndEarth, HalvingStroke, OniRising },
            [WeaponFamilies.Tachi] = new[] { Moonfall, ThunderNeedle, ThunderPass },
            [WeaponFamilies.Fists] = new[] { BrokenReed, KneeGate, HeelGate, IronCross },
        };

        /// <summary>The executions of a weapon family, in the order they are drawn from; none for a family without.</summary>
        public static IReadOnlyList<string> TakedownsOf(string family) => family != null && Takedowns.TryGetValue(family, out var ids) ? ids : System.Array.Empty<string>();

        /// <summary>A kill of a chained execution, by its id.</summary>
        public static bool IsTakedown(string id) => id != null && Specs.TryGetValue(id, out var spec) && spec.family != null;

        enum With { Blade, OffBlade, Weight, Fist, Boot }

        /// <summary>One blow of an execution: the exposure it lands on, how the foe takes it, and what it is as a stroke.</summary>
        readonly struct Cut
        {
            public readonly int exposure;
            public readonly FinisherReaction how;
            public readonly StrikeVector way;
            public readonly float push;
            public readonly With with;
            public readonly FinisherCue cues;

            public Cut(int exposure, FinisherReaction how, StrikeVector way, With with = With.Blade, float push = 0f, FinisherCue cues = FinisherCue.None)
            {
                this.exposure = exposure;
                this.how = how;
                this.way = way;
                this.with = with;
                this.push = push;
                this.cues = cues;
            }
        }

        /// <summary>Game frames an exposure of his drawings lasts (15 a second).</summary>
        const int Exposure = 4;

        /// <summary>
        /// One execution of <paramref name="exposures"/> exposures. <paramref name="launch"/> under 2 m/s leaves the foe to go over where it stands
        /// (<see cref="FinisherDef.Fells"/>). With <paramref name="through"/> he passes the victim, by those distances from it.
        /// </summary>
        static Spec Kill(string family, string name, int exposures, Vector2 launch, float reach, Cut[] cuts, System.Func<int[], FinisherRigs.Parts> rig, FinisherSpot[] through = null)
        {
            var frames = System.Array.ConvertAll(cuts, c => c.exposure * Exposure);
            var blows = new FinisherBlow[cuts.Length];
            var strokes = new HitWindow[cuts.Length];
            for (int i = 0; i < cuts.Length; i++)
            {
                var c = cuts[i];
                bool last = i == cuts.Length - 1, body = c.with is With.Fist or With.Boot;
                var cues = c.cues | FinisherCue.Sparks | (last && !body ? FinisherCue.InkSmear | FinisherCue.SlashLine : FinisherCue.None);
                blows[i] = new FinisherBlow(c.how, cues, c.push, kick: c.with == With.Boot, fist: c.with == With.Fist);
                strokes[i] = new HitWindow
                {
                    from = frames[i], to = frames[i] + 6, level = HitLevel.Mid, kb = new Vector2(2f, 0f), sword = !body, heavy = last, strikeVector = c.way,
                    chainWhip = c.with == With.Weight,
                    points = new[] { c.with switch { With.OffBlade => HitPoint.BladeN, With.Fist => HitPoint.Fist, With.Boot => HitPoint.FootN, _ => HitPoint.Blade } },
                };
            }
            return new Spec
            {
                display = name, family = family, total = exposures * Exposure, blows = frames, knockOut = frames[^1], launch = launch, reach = reach,
                blade = family != WeaponFamilies.Fists, blowFx = blows, strokes = strokes, crosses = through != null,
                gaps = through ?? System.Array.Empty<FinisherSpot>(), rig = () => rig(frames),
                weapon = family switch
                {
                    WeaponFamilies.Katana => FinisherWeapon.Katana, WeaponFamilies.Spear => FinisherWeapon.Spear, WeaponFamilies.Chain => FinisherWeapon.Chain,
                    _ => FinisherWeapon.Bare,
                },
            };
        }

        static FinisherSpot[] Through(params (int frame, float gap)[] keys) =>
            System.Array.ConvertAll(keys, k => new FinisherSpot(k.frame, k.gap, ease: Ease.Linear));

        // after every field of the class is there, whichever file it is in
        static Finishers()
        {
            const FinisherReaction reels = FinisherReaction.Stagger, kneels = FinisherReaction.Kneel, lifted = FinisherReaction.PopUp;
            const StrikeVector mid = StrikeVector.Mid, low = StrikeVector.Low, up = StrikeVector.Upward, down = StrikeVector.HighOverhead, point = StrikeVector.Thrust;

            // ---- the katana ----
            // Down on one knee under its guard and out behind it, the blade flicked clean and home. It stands a moment longer than he does.
            Specs[PassingMoon] = Kill(WeaponFamilies.Katana, "Passing Moon", 11, new Vector2(.5f, .4f), 1.15f, new[] { new Cut(4, reels, mid) },
                f => FinisherRigs.Kill(f, s => new[] { s.katana.shadowStep }), Through((12, 1.15f), (16, .5f), (22, -.95f), (30, -1.3f)));
            // The rising cut opens the chest, and the point goes in where it opened.
            Specs[StillHeart] = Kill(WeaponFamilies.Katana, "Still Heart", 11, new Vector2(1.2f, 1f), 1.1f, new[] { new Cut(3, reels, up), new Cut(6, reels, point) },
                f => FinisherRigs.Kill(f, s => new[] { s.katana.risingMoon, s.katana.counterSlash }));
            // Across, and down over the first cut.
            Specs[CrossedRain] = Kill(WeaponFamilies.Katana, "Crossed Rain", 11, new Vector2(3.4f, 2.8f), 1.1f, new[] { new Cut(3, reels, mid), new Cut(6, reels, down) },
                f => FinisherRigs.Kill(f, s => new[] { s.katana.iai, s.katana.cleave }));
            // Its legs from a low turn, and the turn goes on at the height its neck has come down to.
            Specs[ReedCutter] = Kill(WeaponFamilies.Katana, "Reed Cutter", 10, new Vector2(.6f, .4f), 1.05f, new[] { new Cut(3, kneels, low), new Cut(6, reels, mid) },
                f => FinisherRigs.Kill(f, s => new[] { s.katana.lowReap, s.katana.iai }));

            // ---- the twin blades ----
            Specs[SwallowsWake] = Kill(WeaponFamilies.Twin, "Swallow's Wake", 11, new Vector2(.5f, .4f), 1f, new[] { new Cut(3, kneels, low), new Cut(6, reels, point) },
                f => FinisherRigs.Kill(f, s => new[] { s.twin.lowSlice, s.twin.dashThrough }), Through((12, .95f), (20, .9f), (24, .45f), (30, -.95f), (38, -1.25f)));
            Specs[FallingScissors] = Kill(WeaponFamilies.Twin, "Falling Scissors", 12, new Vector2(1f, .8f), .8f, new[] { new Cut(3, lifted, up), new Cut(7, reels, down) },
                f => FinisherRigs.Kill(f, s => new[] { s.twin.fang3, s.twin.fang4 }));
            Specs[TwoHearts] = Kill(WeaponFamilies.Twin, "Two Hearts", 12, new Vector2(3f, 2.6f), .9f, new[] { new Cut(4, reels, down), new Cut(7, reels, point) },
                f => FinisherRigs.Kill(f, s => new[] { s.twin.fang4, s.twin.lunge }));

            // ---- the spears ----
            // Its legs swept away, and the point put down through it into the deck and drawn out again in one breath.
            Specs[RiverStake] = Kill(WeaponFamilies.Spear, "River Stake", 11, new Vector2(.4f, .4f), 1.5f,
                new[] { new Cut(3, kneels, low), new Cut(6, reels, down, cues: FinisherCue.GroundSparks) }, f => FinisherRigs.Kill(f, s => new[] { s.spear.sweep, s.spear.skewer }));
            Specs[RunThrough] = Kill(WeaponFamilies.Spear, "Run Through", 10, new Vector2(2.6f, 1.6f), 1.6f, new[] { new Cut(4, reels, point) },
                f => FinisherRigs.Kill(f, s => new[] { s.spear.lunge }));
            Specs[CrescentFall] = Kill(WeaponFamilies.Spear, "Crescent Fall", 11, new Vector2(.8f, .6f), 1.1f, new[] { new Cut(3, lifted, up), new Cut(6, reels, down) },
                f => FinisherRigs.Kill(f, s => new[] { s.spear.vault, s.spear.crescentCleave }));

            // ---- the chain sickle ----
            // The weight round it, hauled in off its feet onto the hook that comes up to meet it.
            Specs[ReeledMoon] = Kill(WeaponFamilies.Chain, "Reeled Moon", 11, new Vector2(1.2f, 3.6f), 1.6f,
                new[] { new Cut(3, reels, mid, With.Weight, -.7f, FinisherCue.ChainYank), new Cut(7, reels, up) }, f => FinisherRigs.Kill(f, s => new[] { s.chain.lash, s.chain.reapUp }));
            Specs[HookAndHarvest] = Kill(WeaponFamilies.Chain, "Hook and Harvest", 11, new Vector2(.6f, .6f), .95f, new[] { new Cut(3, kneels, down), new Cut(6, reels, up) },
                f => FinisherRigs.Kill(f, s => new[] { s.chain.dashHook, s.chain.reapUp }));
            Specs[TurningSickle] = Kill(WeaponFamilies.Chain, "Turning Sickle", 11, new Vector2(3f, 2.4f), 1f, new[] { new Cut(3, lifted, up), new Cut(5, reels, mid) },
                f => FinisherRigs.Kill(f, s => new[] { s.chain.crescentLift, s.chain.reap }));

            // ---- the cleaver and the hammer ----
            Specs[SkyAndEarth] = Kill(WeaponFamilies.Cleaver, "Sky and Earth", 11, new Vector2(.4f, .4f), 1.25f,
                new[] { new Cut(3, kneels, up), new Cut(6, reels, down, cues: FinisherCue.GroundSparks) }, f => FinisherRigs.Kill(f, s => new[] { s.cleaver.sweep, s.cleaver.overhead }));
            Specs[HalvingStroke] = Kill(WeaponFamilies.Cleaver, "Halving Stroke", 11, new Vector2(2.8f, 2.6f), 1.3f, new[] { new Cut(3, reels, mid), new Cut(6, reels, down) },
                f => FinisherRigs.Kill(f, s => new[] { s.cleaver.charge, s.cleaver.hack }));
            // Dragged up out of the deck through it, all in one.
            Specs[OniRising] = Kill(WeaponFamilies.Cleaver, "Oni Rising", 11, new Vector2(3.4f, 5.2f), 1.2f,
                new[] { new Cut(4, reels, up, cues: FinisherCue.GroundSparks) }, f => FinisherRigs.Kill(f, s => new[] { s.cleaver.slam }));

            // ---- the heavy tachi ----
            Specs[Moonfall] = Kill(WeaponFamilies.Tachi, "Moonfall", 11, new Vector2(.5f, .4f), 1.4f, new[] { new Cut(3, kneels, low), new Cut(6, reels, down) },
                f => FinisherRigs.Kill(f, s => new[] { s.tachi.sweep, s.tachi.overhead }));
            Specs[ThunderNeedle] = Kill(WeaponFamilies.Tachi, "Thunder Needle", 11, new Vector2(1.2f, .9f), 1.5f, new[] { new Cut(3, reels, mid), new Cut(6, reels, point) },
                f => FinisherRigs.Kill(f, s => new[] { s.tachi.cut1, s.tachi.thrust }));
            Specs[ThunderPass] = Kill(WeaponFamilies.Tachi, "Thunder Pass", 10, new Vector2(.5f, .4f), 1.5f, new[] { new Cut(5, reels, low) },
                f => FinisherRigs.Kill(f, s => new[] { s.tachi.sweep }), Through((12, 1.5f), (16, 1.1f), (20, .5f), (26, -1.05f), (34, -1.45f)));

            // ---- empty hands: the fists, a broken weapon, one left in a foe ----
            Specs[BrokenReed] = Kill(WeaponFamilies.Fists, "Broken Reed", 11, new Vector2(3.4f, 2.6f), .7f, new[] { new Cut(3, lifted, up, With.Fist), new Cut(6, reels, mid, With.Fist) },
                f => FinisherRigs.Mixed(f, new[] { Technique.Uppercut, Technique.Cross }));
            Specs[KneeGate] = Kill(WeaponFamilies.Fists, "Knee Gate", 11, new Vector2(.8f, 3.6f), .6f, new[] { new Cut(3, reels, mid, With.Fist), new Cut(6, reels, up, With.Boot) },
                f => FinisherRigs.Mixed(f, new[] { Technique.Jab, Technique.Knee }));
            Specs[HeelGate] = Kill(WeaponFamilies.Fists, "Heel Gate", 12, new Vector2(4.4f, 2.8f), .95f, new[] { new Cut(3, kneels, low, With.Boot), new Cut(7, reels, mid, With.Boot) },
                f => FinisherRigs.Mixed(f, new[] { Technique.Sweep, Technique.Roundhouse }));
            Specs[IronCross] = Kill(WeaponFamilies.Fists, "Iron Cross", 11, new Vector2(1f, .7f), .7f, new[] { new Cut(3, reels, mid, With.Fist), new Cut(5, reels, mid, With.Fist) },
                f => FinisherRigs.Mixed(f, new[] { Technique.Jab, Technique.Cross }));
        }

        // ---------------------------------------------------------------- how fast, and from how far

        /// <summary>How an execution is played: its speed against the drawing's own, the frames its warp is given on top, and its place in the chain.</summary>
        readonly struct Pace
        {
            public readonly float tempo;
            public readonly int extra, link;
            public Pace(float tempo, int extra, int link) => (this.tempo, this.extra, this.link) = (tempo, extra, link);
            public static readonly Pace Drawn = new(1f, 0, 1);
        }

        /// <summary>No execution is played faster than this many frames.</summary>
        const int Shortest = 36;
        /// <summary>A warp eases in and out: at its middle he goes this much faster than on the whole.</summary>
        const float WarpPeak = 1.5f;

        /// <summary>The execution <paramref name="id"/> as link <paramref name="link"/> of a chain, from where the two stand now.</summary>
        public static FinisherDef Execution(string id, Fighter kage, Fighter foe, int link)
        {
            var t = Tuning.Get<ChainExecutionTuning>();
            float tempo = Mathf.Min(Mathf.Max(1f, t.tempoMax), 1f + t.tempoStep * Mathf.Max(0, link - 1));
            var def = Build(id, FinisherTier.MiniBoss, kage, new Pace(tempo, 0, link));
            int extra = WarpExtra(def, kage, foe);
            return extra > 0 ? Build(id, FinisherTier.MiniBoss, kage, new Pace(tempo, extra, link)) : def;
        }

        /// <summary>The frames a warp from where Kage stands now needs beyond the drawing's own, not to go faster than <see cref="ChainExecutionTuning.maxWarpSpeed"/>.</summary>
        internal static int WarpExtra(FinisherDef def, Fighter kage, Fighter foe)
        {
            if (def == null || !def.Chained || kage == null || foe == null) return 0;
            float off = foe.Pos.x - kage.Pos.x, side = Mathf.Abs(off) > .01f ? Mathf.Sign(off) : kage.facing;
            float far = Mathf.Abs(off - side * def.syncGap);
            int needs = Mathf.CeilToInt(WarpPeak * far * 60f / Mathf.Max(1f, Tuning.Get<ChainExecutionTuning>().maxWarpSpeed));
            return Mathf.Max(0, needs - (def.warpEnd - def.warpStart - def.warpExtra));
        }

        /// <summary>
        /// Sets an execution's blows to its pace and marks its windows from them (<see cref="ChainExecutionTuning"/>). Returns its length. A blow never comes
        /// before its picture: it is rounded up.
        /// </summary>
        static int Mark(FinisherDef def, Spec spec, int total, SpriteClip clip, Fighter kage, Pace pace)
        {
            var t = Tuning.Get<ChainExecutionTuning>();
            int played = Mathf.Max(Mathf.Min(total, Shortest), Mathf.RoundToInt(total / Mathf.Max(1f, pace.tempo)));
            for (int i = 0; i < def.blows.Length; i++) def.blows[i] = Mathf.CeilToInt(def.blows[i] * played / (float)total - .001f) + pace.extra;
            def.warpStart = Mathf.Max(0, t.warpStart);
            int lead = Mathf.Clamp(def.warpStart + t.warpFrames, def.warpStart + 1, def.blows[0] - pace.extra - 1);
            def.warpEnd = lead + pace.extra;
            def.warpExtra = pace.extra;
            total = played + pace.extra;
            def.knockOut = def.lethalFrame = def.blows[^1];
            def.chainInputFrom = Mathf.Max(1, def.lethalFrame - t.inputLead);
            def.chainInputTo = Mathf.Min(total - 1, def.lethalFrame + t.inputTail);
            def.chainTransitionFrame = Mathf.Clamp(def.lethalFrame + t.transitionDelay + (spec.crosses ? t.crossingDelay : 0), def.lethalFrame + 1, def.chainInputTo);
            def.cancelFrom = 0;
            def.cancelTo = def.warpEnd;
            def.family = spec.family;
            def.link = pace.link;
            def.strokes = spec.strokes;
            def.crosses = spec.crosses;
            def.drawing = clip;
            def.scale = clip != null ? kage.Sprites.Scale : 1f;
            def.syncGap = spec.crosses ? spec.gaps[0].gap
                : Mathf.Clamp(clip != null ? Meets(def, clip, lead * clip.frameCount / (float)played) : spec.reach, t.syncGapMin, t.syncGapMax);
            float pushed = 0f;
            for (int i = 0; i < def.blows.Length - 1; i++) pushed += def.Blow(i).push;
            def.furthestStep = def.syncGap + pushed - t.closeGap;
            return total;
        }

        /// <summary>
        /// The distance at the end of the warp from which every blow reaches: what each one's drawing has ahead of his feet, with the step he has taken by
        /// then and the shoves of the blows before it. The shortest of them holds.
        /// </summary>
        static float Meets(FinisherDef def, SpriteClip clip, float leadExposure)
        {
            float gap = float.MaxValue, pushed = 0f, from = FinisherDef.TravelAt(clip, leadExposure);
            for (int i = 0; i < clip.strikes.Length; i++)
            {
                var blow = def.Blow(i);
                float reach = SpriteFighterView.Anchor(clip, clip.images[clip.At(clip.strikes[i])].contact, default, 1f, def.scale).x + (blow.kick || blow.fist ? Body : -Body);
                gap = Mathf.Min(gap, reach + (FinisherDef.TravelAt(clip, clip.strikes[i]) - from) * def.scale - pushed);
                pushed += blow.push;
            }
            return gap;
        }

        /// <summary>
        /// What only an execution's move has: it goes frame by frame whatever the weapon's speed, nothing touches him from the end of the warp to the kill, and
        /// a long warp slows its own drawings and no others.
        /// </summary>
        static void Time(FinisherDef def)
        {
            def.move.TrueTime().Invuln(def.warpEnd + 1, def.lethalFrame);
            def.move.leadTo = def.warpEnd - def.warpExtra;
            def.move.leadExtra = def.warpExtra;
        }
    }
}
