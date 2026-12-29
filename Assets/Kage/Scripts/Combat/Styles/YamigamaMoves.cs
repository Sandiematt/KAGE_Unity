using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamigama's own set (docs/yamigama-moves.md): the chain sickle's family with three techniques no other wielder of it has.
    /// <list type="bullet">
    /// <item><b>Reaper's Lasso</b> (<c>chain.lasso</c>, Up + S in the air): the weight whirled overhead in two turns and thrown down over the foe,
    /// which is hauled to his feet as he lands.</item>
    /// <item><b>Tether Wheel</b> (<c>chain.tether</c>, P after the Iron Whip Lash): the weight bites into the deck, he is pulled along the chain off his
    /// feet, turns over once round the crescent and comes down on the cut.</item>
    /// <item><b>Shadow Reap</b> (<c>chain.shadowReap</c>, X while the foe carries his hook mark): he sinks into his shadow, stands behind the foe and
    /// closes both arms through it.</item>
    /// </list>
    /// The family supplies the starting poses. The windows, footwork and links belong to Kage alone. The frames here are the ones the clips are drawn to and the effects are timed by.
    /// </summary>
    public sealed class YamigamaMoves : ChainMoves
    {
        public const string LassoId = "chain.lasso", TetherId = "chain.tether", ShadowReapId = "chain.shadowReap";

        // ---- Reaper's Lasso ----
        /// <summary>The second turn, a blow of its own: its first and last frame.</summary>
        public const int LassoRing = 14, LassoRingEnd = 20;
        /// <summary>The cast, down and ahead.</summary>
        public const int LassoCast = 24, LassoCastEnd = 29;
        /// <summary>Metres from the left fist to the weight while it is whirled, and with the chain thrown.</summary>
        public const float LassoRadius = 0.97f, LassoReach = 1.36f;

        // ---- Tether Wheel ----
        /// <summary>The weight goes into the deck, <see cref="TetherAhead"/> metres ahead of where he stands; it is torn out again on <see cref="TetherTorn"/>.</summary>
        public const int TetherBite = 12, TetherBiteEnd = 17, TetherTorn = 30;
        public const float TetherAhead = 2.1f, TetherReach = 1.66f;
        /// <summary>He is carried ahead from the first of these frames to the last, evenly, <see cref="TetherFlight"/> metres.</summary>
        public const int TetherPull = 22, TetherStop = 45;
        public const float TetherFlight = 2f;
        /// <summary>Over the top, down through the foe, and the frame his feet are on the deck again.</summary>
        public const int TetherWheel = 32, TetherWheelEnd = 38, TetherCut = 39, TetherCutEnd = 45, TetherLand = 42;

        // ---- Shadow Reap ----
        /// <summary>The pool under him, the one behind the foe, the frames he is gone, the frame he is put there, and the first he rises on.</summary>
        public const int StepSink = 6, StepTell = 9, StepGone = 12, StepGoneEnd = 17, StepThere = 15, StepRise = 18;
        /// <summary>The arms close through the foe, and are torn open again.</summary>
        public const int StepCross = 27, StepCrossEnd = 32, StepTear = 36, StepTearEnd = 41;
        /// <summary>Metres from the foe's feet to his as he comes up.</summary>
        public const float StepGap = 0.95f;
        public const int ShadowReapCost = 15;

        public readonly MoveDef lasso, tether, shadowReap;

        public YamigamaMoves(ChainMoves family) : base(family)
        {
            // He whirls the weight in a level circle over his head, which from the side is a line that runs out ahead, in, and out behind: so the chain
            // keeps its angle, is drawn in, and turns round where it is short. The second turn is a blow. He doesn't fall until the weight is thrown.
            lasso = new MoveDef(LassoId, "Reaper's Lasso", 50)
                .Key(4, Aloft(0f, 0f, 4f, 6f).HandN(0.08f, 1.66f, 24f).HandF(-0.10f, 1.20f).Blade(118f), Ease.OutQuad)
                .Key(13, Aloft(0f, 0.02f, 0f, 0f).HandN(0.02f, 1.78f, 30f).HandF(0.42f, 1.08f).Blade(28f), Ease.InOutQuad)
                .Key(20, Aloft(0f, 0.02f, 2f, 4f).HandN(-0.02f, 1.78f, 30f).HandF(-0.10f, 1.06f).Blade(140f), Ease.InOutQuad)
                .Key(23, Aloft(-0.04f, 0.02f, -8f, -4f).HandN(-0.34f, 1.46f, 40f).HandF(0.30f, 0.86f).Blade(-60f), Ease.OutQuad)
                .Key(24, Aloft(0.08f, -0.06f, -14f, -32f).HandN(0.62f, 0.92f, -30f).HandF(-0.40f, 1.00f).Blade(-170f), Ease.OutExpo)
                .Key(30, Aloft(0.08f, -0.06f, -14f, -34f).HandN(0.64f, 0.88f, -32f).HandF(-0.38f, 1.02f).Blade(-172f))
                .Key(38, P().Hip(0.02f, 0f, -4f).Chest(-18f).Head(8f).LegN(46f, -60f).LegF(16f, -56f).HandN(0.44f, 1.02f, -20f).HandF(-0.30f, 1.30f).Blade(-222f), Ease.InOutQuad)
                .Key(50, P().Hip(0f, 0f, -2f).Chest(-14f).Head(8f).LegN(34f, -40f).LegF(8f, -44f).HandN(0.30f, 0.94f, -14f).HandF(-0.14f, 1.26f).Blade(-250f), Ease.InOutQuad)
                .Chain(4, 0.60f, 176f, bow: 0.06f, e: Ease.OutQuad)
                .Chain(7, 0.95f, 4f, bow: 0.04f, e: Ease.Linear)
                .Chain(9, 0.16f, 4f, bow: 0f, e: Ease.Linear)
                .Chain(10, 0.90f, 180f, bow: 0.04f, e: Ease.Linear)
                .Chain(12, 0.16f, 180f, bow: 0f, e: Ease.Linear)
                .Chain(LassoRing, LassoRadius, 5f, bow: 0.03f, e: Ease.Linear)
                .Chain(16, 0.18f, 5f, bow: 0f, e: Ease.InQuad)
                .Chain(17, 0.18f, 184f, bow: 0f, e: Ease.Linear)
                .Chain(19, 1.12f, 184f, bow: 0.03f, e: Ease.OutQuad)
                .Chain(LassoRingEnd, 1.12f, 180f, bow: 0.06f)
                .Chain(23, 1.05f, 132f, bow: 0.22f, e: Ease.Linear)
                .Chain(LassoCast, LassoReach, -37f, bow: 0.02f, e: Ease.OutExpo)
                .Chain(30, LassoReach, -39f, bow: 0f)
                .Chain(38, 0.80f, -66f, bow: -0.22f, e: Ease.InQuad)
                .Chain(46, 0.42f, -90f, bow: 0f, e: Ease.OutQuad)
                .Hang(4, LassoCastEnd)
                .Hit(LassoRing, LassoRingEnd, Blade, 3, HitLevel.Overhead, new Vector2(0.2f, 0.6f), stun: 20, hitstop: 3, shake: 0.06f, radius: 0.16f)
                .ChainWhip(0.40f).Vector(StrikeVector.Mid)
                .Hit(LassoCast, LassoCastEnd, Blade, 7, HitLevel.Overhead, new Vector2(PullKnockback, 0.4f), stun: 34, hitstop: 7, shake: 0.16f, radius: 0.11f, postureMul: 1.2f)
                .ChainWhip(0.30f).Vector(StrikeVector.HighOverhead)
                .Gust(LassoRing, new Vector2(-5.5f, 3.0f), 0.14f)
                .Gust(LassoCast, new Vector2(9.5f, -6.0f), 0.16f)
                .Gust(33, new Vector2(-7.0f, 2.0f), 0.12f)
                .Fx(6, 30, FxKind.TrailBlade).Sword().Air().Normalize().ProfiledOnly();

            // The clip draws the flight's height; here his hips and legs go up with it and his feet keep to the deck line, so a low blow finds
            // nothing there while he is over it. He goes over forwards, once right round, and the crescent with him: ahead, under him and behind, over the
            // top and down. His angles run on through the turn (Normalize).
            tether = new MoveDef(TetherId, "Tether Wheel", 76)
                .Key(6, P().Hip(-0.04f, -0.16f, 4f).Chest(6f).Head(-4f).Feet(0.34f, -0.34f).HandN(-0.02f, 1.62f, 20f).HandF(-0.22f, 1.26f).Blade(110f), Ease.OutQuad)
                .Key(10, P().Hip(0f, -0.18f, 2f).Chest(4f).Head(-2f).Feet(0.36f, -0.34f).HandN(0.10f, 1.70f, 10f).HandF(-0.26f, 1.20f).Blade(118f), Ease.InOutQuad)
                .Key(TetherBite, Low(0.10f, -0.36f).Chest(-24f).HandN(0.55f, 0.60f, -16f).HandF(-0.42f, 0.82f).Blade(162f), Ease.InQuad)
                .Key(TetherBiteEnd, Low(0.10f, -0.37f).Chest(-26f).HandN(0.55f, 0.58f, -16f).HandF(-0.42f, 0.80f).Blade(164f))
                .Key(TetherPull + 1, Low(0f, -0.36f).Chest(-12f).HandN(0.50f, 0.58f, -14f).HandF(-0.46f, 0.80f).Blade(160f), Ease.InOutQuad)
                .Key(28, P().Hip(0.08f, 0.14f, -22f).Chest(-22f).Head(12f).LegN(30f, -72f).LegF(-8f, -64f).HandN(0.55f, 1.02f, -30f).HandF(-0.44f, 1.42f).Blade(156f), Ease.OutQuad)
                .Key(31, P().Hip(0.08f, 0.22f, -64f).Chest(-28f).Head(12f).LegN(70f, -102f).LegF(50f, -96f).HandN(0.42f, 0.94f).HandF(-0.22f, 1.68f).Blade(118f), Ease.InQuad)
                .Key(TetherWheel, P().Hip(0.06f, 0.20f, -158f).Chest(-12f).LegN(80f, -96f).LegF(60f, -90f).HandN(-0.32f, 0.86f).HandF(0.66f, 1.00f).Blade(-10f), Ease.Linear)
                .Key(34, P().Hip(0.05f, 0.20f, -178f).Chest(-12f).LegN(80f, -96f).LegF(60f, -90f).HandN(-0.30f, 0.90f).HandF(0.62f, 0.86f).Blade(-34f), Ease.Linear)
                .Key(TetherWheelEnd, P().Hip(0f, 0.20f, -226f).Chest(-10f).LegN(74f, -90f).LegF(54f, -84f).HandN(0f, 1.30f).HandF(-0.54f, 0.92f).Blade(-184f), Ease.Linear)
                .Key(TetherCut, P().Hip(-0.08f, 0.10f, -338f).Chest(4f).Head(-4f).LegN(44f, -52f).LegF(18f, -58f).HandN(0.24f, 1.46f).HandF(0.12f, 1.52f).Blade(-304f), Ease.Linear)
                .Key(TetherLand, P().Hip(0.14f, -0.34f, -372f).Chest(-30f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f).HandN(-0.12f, 0.70f, -14f).HandF(0.62f, 0.50f).Blade(-402f), Ease.InQuad)
                .Key(TetherCutEnd, P().Hip(0.15f, -0.38f, -372f).Chest(-32f).Head(18f).FootN(0.43f, 0.13f).FootF(-0.28f, 0.15f, -28f).HandN(-0.14f, 0.68f, -16f).HandF(0.62f, 0.46f).Blade(-404f), Ease.OutQuad)
                .Key(54, P().Hip(0.15f, -0.40f, -372f).Chest(-32f).Head(18f).FootN(0.43f, 0.13f).FootF(-0.28f, 0.15f, -28f).HandN(-0.18f, 0.72f, -16f).HandF(0.60f, 0.42f).Blade(-404f))
                .Key(64, P().Hip(0.06f, -0.30f, -366f).Chest(-14f).Head(10f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f).HandN(0.02f, 0.86f, -12f).HandF(0.46f, 0.94f).Blade(-342f), Ease.InOutQuad)
                .Key(76, Guard().HipRot(-365f).Blade(-328f), Ease.InOutQuad)
                .Chain(6, 0.80f, 118f, bow: 0.20f, e: Ease.OutQuad)
                .Chain(10, 1.05f, 58f, bow: 0.22f, e: Ease.InOutQuad)
                .Chain(TetherBite, TetherReach, -19f, bow: 0f, e: Ease.OutExpo)
                .Chain(TetherPull, TetherReach + 0.03f, -18f, bow: 0f)
                .Chain(28, 1.48f, -42f, bow: 0f, e: Ease.Linear)
                .Chain(TetherTorn, 1.20f, -46f, bow: 0f, e: Ease.Linear)
                .Chain(TetherWheel, 0f, -70f, bow: 0f, e: Ease.InQuad)
                .Travel(TetherPull, TetherStop, TetherFlight)
                .Armour(TetherPull, TetherCutEnd)
                .Hit(TetherBite, TetherBiteEnd, Blade, 4, HitLevel.Low, new Vector2(0f, 0f), stun: 30, hitstop: 5, shake: 0.14f, radius: 0.10f)
                .ChainWhip(0.62f).Vector(StrikeVector.Low)
                .Hit(TetherWheel, TetherWheelEnd, Blade, 6, HitLevel.Mid, new Vector2(0.4f, 1.6f), stun: 24, hitstop: 4, shake: 0.14f, radius: 0.11f)
                .Vector(StrikeVector.HighOverhead)
                .Hit(TetherCut, TetherCutEnd, Blade, 9, HitLevel.Overhead, new Vector2(1.8f, -2.8f), stun: 30, hitstop: 10, shake: 0.36f, knockdown: true, otg: true, heavy: true, radius: 0.12f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead)
                .Gust(TetherBite, new Vector2(8.0f, -5.0f), 0.14f)
                .Gust(26, new Vector2(-9.0f, 3.0f), 0.18f)
                .Gust(TetherCut, new Vector2(6.0f, -11.0f), 0.18f)
                .Fx(4, 14, FxKind.TrailBlade).Fx(26, 46, FxKind.TrailBlade)
                .Fx(TetherBite, TetherBite, FxKind.Dust).Fx(TetherPull + 3, TetherPull + 3, FxKind.Dust).Fx(TetherLand, TetherLand, FxKind.Dust)
                .Sword().Normalize().ProfiledOnly();

            // Down into the pool, up behind the foe with both arms open, and shut
            shadowReap = new MoveDef(ShadowReapId, "Shadow Reap", 70)
                .Key(5, Low(0f, -0.34f).HandF(0.08f, 0.70f).Blade(-156f).HandN(0.20f, 0.64f), Ease.OutQuad)
                .Key(11, Low(0.02f, -0.48f).HandF(0.02f, 0.50f).Blade(-168f).HandN(0.24f, 0.44f), Ease.InQuad)
                .Key(StepGoneEnd, Low(0.02f, -0.48f).HandF(0f, 0.52f).Blade(-190f).HandN(0.16f, 0.46f))
                .Key(26, P().Hip(-0.02f, -0.10f, 4f).Chest(10f).Head(-6f).Feet(0.32f, -0.34f).HandF(-0.24f, 1.58f).Blade(-212f).HandN(-0.30f, 1.06f, 20f), Ease.OutQuad)
                .Key(28, Lunge(0.12f, -0.14f, -10f, -20f).HandF(0.62f, 1.10f).Blade(-368f).HandN(0.50f, 1.06f, 10f), Ease.InQuad)
                .Key(32, Lunge(0.14f, -0.18f, -12f, -28f).HandF(0.60f, 0.76f).Blade(-402f).HandN(0.40f, 1.18f, 30f), Ease.OutQuad)
                .Key(35, Lunge(0.13f, -0.20f, -12f, -30f).HandF(0.58f, 0.70f).Blade(-406f).HandN(0.36f, 1.24f, 40f))
                .Key(StepTear, P().Hip(0.12f, -0.12f, 0f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f).HandF(0.56f, 1.36f).Blade(-328f).EdgeUp().HandN(0.16f, 1.12f, 0f), Ease.Linear)
                .Key(38, P().Hip(0.10f, -0.09f, 3f).Chest(4f).Head(-2f).Feet(0.39f, -0.28f).HandF(0.46f, 1.56f).Blade(-306f).EdgeUp().HandN(-0.06f, 1.12f, -4f), Ease.Linear)
                .Key(41, P().Hip(0.08f, -0.06f, 6f).Chest(14f).Head(-8f).Feet(0.38f, -0.28f).HandF(0.24f, 1.78f).Blade(-278f).EdgeUp().HandN(-0.30f, 1.10f, -10f), Ease.OutQuad)
                .Key(48, P().Hip(0.06f, -0.06f, 7f).Chest(16f).Head(-8f).Feet(0.38f, -0.28f).HandF(0.14f, 1.80f).Blade(-264f).EdgeUp().HandN(-0.34f, 1.06f, -14f))
                .Key(59, P().Hip(0.03f, -0.09f, 0f).Chest(-4f).Head(2f).Feet(0.34f, -0.30f).HandF(0.28f, 1.24f).Blade(-300f).HandN(-0.10f, 0.98f, -12f), Ease.InOutQuad)
                .Key(70, Guard().Blade(-328f), Ease.InOutQuad)
                .Step(StepThere, StepBehind)
                .Vanish(StepGone, StepGoneEnd).Invuln(4, 20).NoPush(8, 26)
                .Hit(StepCross, StepCrossEnd, Blade, 6, HitLevel.Mid, new Vector2(0.2f, 0.2f), stun: 26, hitstop: 7, shake: 0.18f, radius: 0.12f)
                .Vector(StrikeVector.Mid)
                .Hit(StepTear, StepTearEnd, Blade, 10, HitLevel.Mid, new Vector2(2.6f, 3.2f), stun: 30, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.35f)
                .Vector(StrikeVector.Upward)
                .Gust(StepRise, new Vector2(0f, 7.0f), 0.16f)
                .Gust(StepCross, new Vector2(8.0f, -2.0f), 0.14f)
                .Gust(StepTear, new Vector2(-6.0f, 7.5f), 0.16f)
                .Fx(24, 42, FxKind.TrailBlade).Sword().Normalize().ProfiledOnly();
            shadowReap.meterCost = ShadowReapCost;

            Flow();
            FitWeapons();

            // Offer Punch only when this fighter has the wheel drawing.
            if (family.arts != null)
            {
                (lash.taught ??= new HashSet<Btn>()).Add(Btn.P);
                lash.Step(1, self =>
                {
                    if (Drawn(self, TetherId)) lash.chain[Btn.P] = tether;
                    else lash.chain.Remove(Btn.P);
                });
            }
        }

        /// <summary>The owner found that the opening hook barely connected, then the lash went over the foe it had just hit.
        /// Take a short step on the hook, catch with the whole cast, and travel with the returning weight only on a clean hit.</summary>
        void Flow()
        {
            // TryLink runs before the active window, so leave even the last drawing a chance to hit.
            jab.Travel(2, 5, .21f).Cancel(9);
            crouchJab.Travel(2, 5, .16f).Cancel(9);
            hilt.Travel(3, 7, .20f).Cancel(11);
            kick1.Cancel(10);
            kick2.Cancel(10);
            foreach (var m in new[] { jab, hilt, crouchJab, kick1, kick2, backKick, sweep, airJab })
                m.hits[0].radius = .12f;
            kick1.Travel(2, 5, .14f);
            kick2.Travel(2, 5, .16f);
            backKick.Travel(3, 6, .14f);
            sweep.Travel(3, 6, .12f);
            reap.motions.Clear();
            reap.Travel(2, 6, .32f).Cancel(11);
            reap.hits[0].kb.x = .6f;
            reap.hits[0].hitstop = 4;
            reapUp.motions.Clear();
            reapUp.Travel(3, 7, .27f).JumpCancel(12);
            // Plant the foot before casting. A dash hook used to keep sliding through its recovery.
            dashHook.motions.Clear();
            dashHook.Travel(1, 8, .94f);
            lash.motions.Clear();
            lash.Travel(3, 6, .12f);
            lash.hits[0].kb.x = -2.9f;
            lash.hits[0].stun = 24;
            lash.hits[0].hitstop = 6;
            graveHook.Travel(3, 8, .26f);
            crescentLift.motions.Clear();
            crescentLift.Travel(2, 6, .37f);
            // The early hand launches. The rising chain must meet the jump before it passes above it.
            crescentLift.hits[1].from = 7;
            cyclone.motions.Clear();
            cyclone.Travel(9, 21, .61f);
            cyclone.hits[0].hitstop = 11;
            cyclone.hits[0].shake = .34f;
            cyclone.Fx(22, 22, FxKind.Dust);
            airReap.Travel(2, 11, .65f);
            airReap.hits[0].hitstop = 6;

            // A missed cast cannot pull a foe, and the mark's lighter drag must still leave time to get in.
            // Stop short of the push bodies, without ever changing the victim's position or velocity.
            pull.motions.Clear();
            pull.Travel(4, 8, .14f).Move(13, 20, 0f);
            for (int f = 13; f < 20; f++) pull.Step(f, FollowWeight);
            pull.hits[1].hitstop = 8;
            pull.hits[1].heavy = true;
            pull.hits[1].shake = .21f;
            pull.chain[Btn.S] = reapUp;
            pull.chain[Btn.P] = cyclone;
            reap.chain[Btn.K] = graveHook;
            lash.chain[Btn.K] = graveHook;
            dashHook.chain[Btn.P] = pull;
            crouchJab.chain[Btn.S] = graveHook;
            hilt.chain[Btn.P] = cyclone;

            // Keep the part-set fallback in time with the descending weight too. The twirl unwinds
            // before the blow, then crosses chest height on 20 and shin height on 22.
            lash.chainArc.Clear();
            lash.Chain(4, .44f, 146f, bow: .26f).Chain(7, 1.73f, 9f, e: Ease.OutExpo)
                .Chain(10, 1.80f, 4f, e: Ease.Linear).Chain(13, 1.89f, -6f, e: Ease.Linear)
                .Chain(20, .34f, -20f, bow: -.18f, e: Ease.InQuad).Chain(26, 0f, -65f);
            cyclone.chainArc.RemoveAll(k => k.frame > 15);
            cyclone.Chain(18, 1.70f, 21f, bow: .04f, e: Ease.OutExpo).Chain(19, 1.69f, 24f)
                .Chain(20, 1.75f, 9f).Chain(22, 1.95f, -31f, e: Ease.Linear).Chain(25, 1.77f, -39f)
                .Chain(33, .34f, -45f, bow: -.20f, e: Ease.InQuad).Chain(38, 0f, -80f);
        }

        static void FollowWeight(Fighter self)
        {
            var foe = self.opponent;
            if (self.moveFrame >= 20 || !self.moveHit || foe == null || foe.state != FState.Hitstun) return;
            float room = (foe.Pos.x - self.Pos.x) * self.facing - .90f;
            float speed = Mathf.Clamp(room * 60f, 0f, 10.2f * self.PlaybackRate);
            self.rb.linearVelocity = new Vector2(speed * self.facing, self.rb.linearVelocity.y);
        }


        // The sprite names one of the two weapons in Blade_Hilt / Blade_Tip. The rig used to
        // add the length of the cast to the sickle as well, and to lose the first half of a cast.
        // These are hit keys in rig space, baked from the two strike exposures (docs/yamigama-moves.md).
        // They play identically with or without the sheets loaded, including in a headless fight.
        readonly Dictionary<HitWindow, Stroke> _strokes = new();
        enum Edge { Chain, Down, Up }

        sealed class Stroke
        {
            public Edge edge;
            public int from, length, split;
            public Vector4[] keys;
            public Stroke other;

            public Vector4 Key(float time)
            {
                // The exposures have equal time but not always equal numbers of drawings (SpriteClip.Slot).
                float e = Mathf.Clamp((time - from) * 2f / length, 0f, 1.999f);
                int slot = e < 1f ? (int)(e * split + .001f) : split + (int)((e - 1f) * (keys.Length - split) + .001f);
                return keys[Mathf.Min(keys.Length - 1, slot)];
            }
        }

        /// <summary>One stable row of samples per striking part, one hit log per blow. The two hands can never score the same blow twice.</summary>
        internal bool Strike(HitPoint kind, HitWindow w, float time, float reach, RootFrame frame, List<Vector2> points, out Vector2 grip, out Vector2 end)
        {
            grip = end = default;
            if (w == null || !_strokes.TryGetValue(w, out var stroke)) return false;
            var part = kind == HitPoint.BladeN ? stroke.other : stroke;
            if (part == null) return false;
            var key = part.Key(time);
            var a = new Vector2(key.x, key.y);
            var d = new Vector2(key.z, key.w) - a;
            var b = a + d * reach;
            grip = frame.ToWorld(a);
            end = frame.ToWorld(b);
            if (points == null) return true;  // parry and reach only need the ends
            if (part.edge == Edge.Chain)
            {
                // The taut run back into his other hand still catches someone inside his fist.
                Vector2 inner = new Vector2(Mathf.Min(a.x, .38f), a.y);
                Line(points, frame, inner, a, 3);
                Line(points, frame, a, b, 15);
            }
            else
            {
                // In the model the hilt is 8 mm up the shaft, the beak at (29.5,-19.5) mm.
                // Turn back from the diagonal to find the haft, then follow the crescent round its shoulder.
                Vector2 normal = new Vector2(-d.y, d.x) * (part.edge == Edge.Down ? 1f : -1f);
                Vector2 shaft = d * .74f + normal * .67f;
                Vector2 shoulder = a + shaft * (.69f * reach);
                Line(points, frame, a - shaft * .40f, shoulder, 6);
                Line(points, frame, shoulder, b, 4);
            }
            points.Add(end);
            return true;
        }

        static void Line(List<Vector2> points, RootFrame frame, Vector2 a, Vector2 b, int steps)
        {
            for (int i = 0; i < steps; i++) points.Add(frame.ToWorld(Vector2.Lerp(a, b, i / (float)steps)));
        }

        void FitWeapons()
        {
            // Centimetres ahead and up from the feet, grip then point, in drawing order.
            void Fit(HitWindow w, Edge edge, int split, params (int x, int y, int tx, int ty)[] keys)
            {
                var s = new Stroke { edge = edge, from = w.from, length = w.to - w.from + 1, split = split, keys = new Vector4[keys.Length] };
                for (int i = 0; i < keys.Length; i++)
                {
                    var k = keys[i];
                    s.keys[i] = new Vector4(k.x, k.y, k.tx, k.ty) * .01f;
                }
                if (_strokes.TryGetValue(w, out var main))
                {
                    // ClashGeometry joins consecutive samples of one kind. Separate the two hands
                    // so it cannot clash along an invisible line between the weight and the sickle.
                    main.other = s;
                    w.points = new[] { HitPoint.Blade, HitPoint.BladeN };
                }
                else _strokes.Add(w, s);
                w.bladeFrom = 0f;
                w.radius = Mathf.Max(w.radius, .13f);
            }

            Fit(reap.hits[0], Edge.Down, 3, (67,102,115,67), (70,94,108,49), (71,88,102,37), (72,83,99,31), (71,82,99,30), (69,84,100,33));
            Fit(reapUp.hits[0], Edge.Up, 3, (74,102,105,152), (63,134,69,193), (48,155,34,212), (32,171,8,225), (30,178,3,230), (28,182,-1,234));
            Fit(counterReap.hits[0], Edge.Down, 3, (67,120,119,92), (68,112,116,78), (69,105,114,67), (70,98,111,56), (71,89,108,43), (73,82,105,32));
            Fit(dashHook.hits[0], Edge.Down, 3, (77,91,128,64), (76,76,115,32), (73,64,97,10), (69,56,90,1), (69,57,90,2), (69,60,96,8));
            Fit(groundHook.hits[0], Edge.Down, 3, (55,97,105,65), (55,67,94,23), (52,47,89,1), (47,37,94,2), (47,33,97,2), (47,31,98,2));
            Fit(lash.hits[0], Edge.Chain, 3, (73,118,216,146), (77,115,222,141), (80,113,226,136), (82,110,228,131), (83,106,233,115), (84,102,235,98));
            Fit(pull.hits[0], Edge.Chain, 3, (56,151,218,171), (60,148,223,157), (64,143,227,141), (67,138,230,127), (70,119,217,96), (68,100,202,71));
            Fit(pull.hits[1], Edge.Up, 3, (74,104,106,154), (65,132,72,191), (51,153,39,211), (36,170,14,224), (34,175,9,229), (31,180,5,233));
            Fit(graveHook.hits[0], Edge.Chain, 3, (72,77,207,62), (73,76,207,60), (73,76,207,59), (73,76,207,57), (73,78,201,55), (73,79,196,53));
            Fit(cyclone.hits[0], Edge.Chain, 3, (52,130,207,184), (59,113,225,137), (63,95,234,86), (64,77,233,35), (63,69,223,21), (57,62,209,8), (50,56,193,8));

            // Both blows use one strike of the strip. Its points name the chain, so the sickle is measured
            // from the right hand and the handle angles of kage_yamigama.py, as on the two dives below.
            Fit(crescentLift.hits[0], Edge.Up, 4, (42,114,75,163), (38,137,53,194), (28,156,22,215), (13,174,-15,226), (-15,188,-50,236), (-16,190,-52,237), (-16,192,-54,237));
            Fit(crescentLift.hits[1], Edge.Chain, 4, (29,164,153,254), (30,165,146,267), (32,166,138,277), (32,167,130,285), (31,168,122,292), (33,168,118,283), (33,168,113,276));
            foreach (var w in crescentLift.hits)
            {
                _strokes[w].from = crescentLift.hits[0].from;
                _strokes[w].length = crescentLift.hits[1].to - crescentLift.hits[0].from + 1;
            }
            Fit(airReap.hits[0], Edge.Chain, 3, (81,133,159,95), (83,135,160,92), (83,135,160,87), (80,134,156,82), (74,133,148,80), (68,132,140,77));
            Fit(airReap.hits[0], Edge.Down, 3, (69,118,113,78), (67,106,102,58), (63,92,88,39), (60,81,74,24), (62,79,75,22), (65,77,78,20));
            // The dive holds the same vertical pose for 20 drawings, drifting nine centimetres in all.
            Fit(shadowFall.hits[0], Edge.Chain, 2, (50,52,61,-54), (51,51,59,-56), (50,51,56,-55), (48,54,52,-53));
            Fit(shadowFall.hits[0], Edge.Down, 1, (-3,36,-33,-15), (1,33,-33,-15));

            Fit(lasso.hits[0], Edge.Chain, 3, (-6,183,97,190), (-10,181,68,162), (-10,177,-40,152), (-8,172,-115,166), (-23,164,-134,170), (-39,151,-143,186));
            Fit(lasso.hits[1], Edge.Chain, 3, (73,89,175,9), (74,89,175,6), (75,88,174,3), (75,88,173,0), (75,87,172,-4), (73,85,169,-9));
            // At the end of the bite the manifest swaps back to the blade. The weight stays pinned.
            Fit(tether.hits[0], Edge.Chain, 3, (51,55,224,7), (51,51,224,7), (50,48,224,7), (49,44,224,7), (51,46,224,7), (52,48,224,7));
            Fit(tether.hits[1], Edge.Down, 3, (81,121,125,81), (44,57,64,1), (-49,41,-108,45), (-105,85,-157,111), (-106,151,-114,210), (-57,191,-14,231));
            Fit(tether.hits[2], Edge.Down, 3, (0,180,59,179), (30,139,79,105), (52,99,79,47), (66,42,108,1), (65,36,113,1), (63,30,115,2));
            Fit(shadowReap.hits[0], Edge.Down, 3, (68,112,121,86), (74,100,119,62), (76,89,115,44), (77,79,110,30), (77,73,104,20), (77,67,97,12));
            Fit(shadowReap.hits[0], Edge.Chain, 3, (68,104,131,108), (73,110,137,125), (76,115,135,138), (76,120,134,151), (77,122,132,159), (76,125,129,164));
            Fit(shadowReap.hits[1], Edge.Up, 3, (54,149,87,198), (49,160,70,215), (42,169,52,227), (35,175,37,234), (33,176,30,234), (31,176,24,235));
            Fit(shadowReap.hits[1], Edge.Chain, 3, (42,89,102,31), (26,81,60,5), (9,79,5,7), (-7,82,-47,9), (-10,82,-55,10), (-14,83,-61,12));
        }


        /// <summary>His drawings show this technique. A set that lacks its clip keeps to what the weapon did without it; with no drawings at all the rig plays it.</summary>
        static bool Drawn(Fighter self, string id) => self.Sprites == null || self.Sprites.Set == null || self.Sprites.Set.ForMove(id) != null;

        /// <summary>Off the deck with the legs drawn up.</summary>
        static Pose Aloft(float x, float y, float hip, float chest) =>
            P().Hip(x, y, hip).Chest(chest).Head(chest * -0.4f).LegN(68f, -98f).LegF(38f, -92f);

        /// <summary>
        /// Where the shadow-step comes up, on the deck: <see cref="StepGap"/> behind the foe. With no room there, a wall at the foe's back, it is as close on
        /// the side he stands on. Without a foe he comes up where he sank.
        /// </summary>
        public static Vector2 StepTo(Fighter self)
        {
            var foe = self.opponent;
            if (foe == null || foe.state is FState.KO) return self.Pos;
            const float Wall = 0.3f;
            float past = Mathf.Sign(foe.Pos.x - self.Pos.x), x = foe.Pos.x + past * StepGap;
            if (x < self.StageLeft + Wall || x > self.StageRight - Wall) x = foe.Pos.x - past * StepGap;
            return new Vector2(x, self.Pos.y);
        }

        static void StepBehind(Fighter self)
        {
            var foe = self.opponent;
            if (foe == null || foe.state is FState.KO) return;
            self.Warp(StepTo(self), foe.Pos.x);
        }

        /// <summary>The foe carries his mark and stands to be cut.</summary>
        static bool Marked(Fighter self)
        {
            var foe = self.opponent;
            return foe != null && foe.Hooked && foe.state is not (FState.Down or FState.Thrown or FState.KO);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            // Keep the legacy button map when directional chains and Kage's own techniques are off.
            if (self != null && !self.OldRules && !LegacyAi(self))
            {
                if (air)
                {
                    if (b == Btn.S && dy > 0 && Drawn(self, LassoId)) return lasso;
                }
                else if (b == Btn.P && !self.IsForwardDash && dy > 0) return reapUp;
                else if (b == Btn.P && !self.IsForwardDash && dy == 0 && fwd < 0) return cyclone;
                // Holding forward used to repeat the same cast, which directional chains reject.
                // Follow the weight all the way through the return and the launch.
                else if (b == Btn.S && dy == 0 && fwd > 0 && self.state == FState.Attack)
                {
                    if (self.move == lash) return pull;
                    if (self.move == pull) return reapUp;
                }
                else if (b == Btn.P && dy == 0 && self.state == FState.Attack && self.move == lash && Drawn(self, TetherId)) return tether;      // Forward is often still held from the lash
                else if (b == Btn.X && dy >= 0)
                {
                    if (Marked(self) && Drawn(self, ShadowReapId) && (self.state != FState.Attack || self.meter >= ShadowReapCost))
                        return shadowReap;
                    // Preserve Special's ordinary on-hit lash even when Forward + Weapon would be a link to Pull.
                    if (self.state == FState.Attack && self.moveHit) return lash;
                }
            }
            return base.Select(b, fwd, dy, air, self);
        }

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in base.All) yield return m;
                yield return lasso;
                yield return tether;
                yield return shadowReap;
            }
        }
    }
}
