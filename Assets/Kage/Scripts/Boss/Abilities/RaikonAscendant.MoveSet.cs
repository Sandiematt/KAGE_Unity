using System.Collections.Generic;
using UnityEngine;
using static Kage.BossAbility;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The combat swarm's move set (2026-12-21): four more moves, each one an answer to a habit the old kit let a player keep, true to its phase's
    /// identity and told by the three-colour telegraph:
    /// <list type="bullet">
    /// <item><b>Kabuto-Wari</b> (phase 1, pure steel): the answer to a turtling Kage. Two steel glints and an armoured jodan, a stepping overhead that
    /// breaks a full guard; on contact he rips the blade up out of the floor in a rising cut (the guard-broken Kage eats it as a critical). Whiffed, the
    /// blade bites the floor and he stands open almost a second.</item>
    /// <item><b>Thunderlight Thrust</b> (phase 2, crackling tachi): the answer to a Kage on the run: running the gap down at him, or dashing in or away
    /// (Kage runs only forward; his retreat is the back-dash). A low thrust chamber with crimson arcs on the blade and two steel glints, then the thrust
    /// throws a spear of lightning along it: blockable and parryable, chest high (jump it), far faster than a run. Walk in under guard instead.</item>
    /// <item><b>Raijin Coil</b> (phase 2, ground lightning, close quarters): an elbow (steel), then the tachi driven point-down into the floor under the aura:
    /// a discharge ring round him. Parry the elbow and the coil never comes; block it and leave the ring while the aura burns; whiffed or waited out,
    /// the blade is stuck in the floor.</item>
    /// <item><b>Thunder Procession</b> (phase 3, the storm called down): the tachi raised to the sky under the aura, then pointed along the floor: a line
    /// of sky bolts walks out from him, each mark laid 4 frames after the last and struck 24 after it was laid, far faster than a run. Running away down
    /// the lane is caught; closing in past the first mark, or crossing behind him, is safe and he is open while the bolts walk. One bolt that lands
    /// ends the procession, so it never juggles.</item>
    /// </list>
    /// Each one is an ordinary ability slot enabled by its phase (and every later one), so the whole-kit phases (<see cref="PhaseDef.showWholeKit"/>)
    /// play them and their cues show every fight; the two reactions (<see cref="AbilityDef.reactive"/>) are thrown by the whole-kit rule once its grace
    /// has run even when Kage never turtles or runs.
    /// </summary>
    public static partial class RaikonAscendant
    {
        // ---- ability ids ----
        public const string KabutoWariId = "kabutoWari", RaikoThrustId = "raikoThrust", RaijinCoilId = "raijinCoil", ThunderProcessionId = "thunderProcession";

        /// <summary>The move set's four ability ids, in slot order (each is also in its phase's list).</summary>
        public static readonly string[] MoveSetIds = { KabutoWariId, RaikoThrustId, RaijinCoilId, ThunderProcessionId };

        // ---- moves (built by BuildMoveSet; public for tests and for the blade charge, ChargeBlades) ----
        public static MoveDef KabutoWari, KabutoRise, RaikoThrust, RaijinCoil, ThunderProcession;

        // ---- their hazards and projectile ----
        public static HazardDef CoilRing, ProcessionBolt;
        public static ProjectileDef LightningSpear;

        // ---- numbers the tests share ----
        /// <summary>Kabuto-Wari: how long Kage must have held his guard (frames, since the press) before the helm splitter answers it.</summary>
        public const int TurtleFrames = 30;
        /// <summary>Kabuto-Wari's posture cost on a guard, in JS guard-break units: over the guard's 100, so a full guard breaks (Storm Break's is 110).</summary>
        public const double KabutoGuardBreakGb = 130;
        /// <summary>Thunderlight Thrust answers a run or a dash at least this fast (m/s; Kage runs at 4.6, walks at 1.65 forward and 1.3 back).</summary>
        public const float RunSpeedMin = 2.5f;
        /// <summary>The lightning spear: speed (m/s) and flight (frames): about 10.4 m.</summary>
        public const float SpearSpeed = 24f;
        public const int SpearFlightFrames = 26;
        /// <summary>Thunder Procession: where the first bolt stands ahead of his feet, the step between bolts, how many, and the frames between two marks.</summary>
        public const float ProcessionStart = 1.3f, ProcessionStep = 1.2f;
        public const int ProcessionBolts = 6, ProcessionFirstFrame = 24, ProcessionBeat = 4, ProcessionTelegraph = 24;
        /// <summary>Raijin Coil: the discharge ring's width (centred on him) and the frame its strike lands (the blade meets the floor).</summary>
        public const float CoilRingWidth = 3.4f;
        public const int CoilLayFrame = 14, CoilStrikeFrame = 42;

        static void RegisterMoveSet()
        {
            var kabuto = Reg(KabutoWariId, KabutoWari, 6.0f, 0.6f, 2.4f, 0.6f);
            kabuto.reactive = true;
            kabuto.when = (self, opp) => Turtling(self, opp);

            var thrust = Reg(RaikoThrustId, RaikoThrust, 6.0f, 2.2f, 9.0f, 0.7f);
            thrust.reactive = true;
            thrust.when = (self, opp) => OnTheRun(self, opp);

            Reg(RaijinCoilId, RaijinCoil, 5.5f, 0f, 1.5f, 0.55f);
            Reg(ThunderProcessionId, ThunderProcession, 8.0f, 1.8f, 8.5f, 0.45f);
        }

        /// <summary>The move set's strings (<see cref="AbilityDef.chain"/>), registered with the kit's own (<see cref="Strings"/>).</summary>
        public static readonly (string from, string[] next)[] MoveSetStrings =
        {
            (KabutoWariId, new[] { KesaGiriId, PommelKickId }),            // the guard is broken or he whiffed: the steel string presses on
            (RaikoThrustId, new[] { CrimsonFlashId, ThunderStepId }),       // the spear stopped the run: the iaijutsu or the blink closes the gap
            (RaijinCoilId, new[] { RaijinArcId, StaticPalmId }),            // Kage left the ring: the wave takes the landing, the palm a step back in
            (ThunderProcessionId, new[] { CrimsonFlashId, BlinkFlurryId }), // Kage stopped short of the lane: the dash runs it down
        };

        /// <summary>Kage holds his guard in front of Raikon, unbroken, for at least <see cref="TurtleFrames"/> since he pressed it.</summary>
        public static bool Turtling(Fighter self, Fighter opp) =>
            self != null && opp != null && opp.IsGuarding && !opp.GuardBroken && opp.FramesSinceGuardPress >= TurtleFrames && Facing(self, opp);

        /// <summary>Kage is on the run in front of Raikon, on the ground: running, or dashing in or away, faster than <see cref="RunSpeedMin"/>.</summary>
        public static bool OnTheRun(Fighter self, Fighter opp)
        {
            if (self == null || opp == null || !opp.Grounded || !Facing(self, opp)) return false;
            return (opp.state is FState.Run or FState.Dash) && Mathf.Abs(opp.LogicVelocity.x) > RunSpeedMin;
        }

        // ---------------------------------------------------------------------------------------------- building
        static void BuildMoveSet(float scale)
        {
            BuildMoveSetHazards();

            // ==================================================================== PHASE 1: Kabuto-Wari (helm splitter)
            // The rise: the blade ripped up out of the floor (warm metal sparks, no lightning), a rising cut that launches; the steel shows on its frame 0.
            KabutoRise = new MoveDef("raikon.kabutoWari.rise", "Kabuto-Wari", 46)
                .Key(3, Stuck())
                .Key(9, Hold(P().Hip(0.08f, -0.06f, -2f).Chest(4f).Head(-6f).Feet(0.36f, -0.24f), 0.48f, 1.55f, 78f), Ease.OutExpo)
                .Key(15, Hold(P().Hip(0.08f, -0.06f, -2f).Chest(4f).Head(-6f).Feet(0.36f, -0.24f), 0.46f, 1.6f, 84f))
                .Key(46, Ready(), Ease.InOutQuad)
                .Hit(7, 11, Blade, Dmg(7), HitLevel.Mid, new Vector2(1.6f, 5.6f), stun: 30, hitstop: 9, shake: 0.3f, launch: true, radius: BladeRadius)
                .Cue(0, SteelCue).Cue(6, GroundSparkCue)
                .Fx(5, 12, FxKind.TrailBlade)
                .Impulse(7, new Vector2(-1f, -3.5f))
                .Sword().Fixed();
            // The splitter: two steel glints (f2, f18) over an armoured jodan, a step in, the overhead at f31; a full guard breaks. Whiffed, the blade bites
            // the floor until f80 and he is open (0.93 s at 1x).
            int kabutoDmg = Dmg(12);
            KabutoWari = new MoveDef("raikon.kabutoWari", "Kabuto-Wari", 92)
                .Key(6, Raised(), Ease.OutQuad)
                .Key(16, OverheadHigh(), Ease.InOutQuad)
                .Key(28, Jodan(P().Hip(-0.04f, -0.02f, 8f).Chest(18f).Head(-14f).Feet(0.32f, -0.32f)).HandF(0f, 1.84f).Blade(100f))
                .Key(32, Slam(), Ease.InCubic)
                .Key(38, Stuck(), Ease.OutQuad)
                .Key(80, Stuck())
                .Key(92, Ready(), Ease.InOutQuad)
                .Move(18, 30, 4.5f)
                .Armour(0, 30)
                .Hit(31, 35, Blade, kabutoDmg, HitLevel.Overhead, new Vector2(3.5f, 1.5f), stun: 30, hitstop: 13, shake: 0.55f, heavy: true, radius: BladeRadius,
                    postureMul: HisameAbilities.PostureMul(KabutoGuardBreakGb, kabutoDmg))
                .Cue(2, SteelCue).Cue(18, SteelCue).Cue(29, WindSplitCue).Cue(32, SlamCue)
                .Fx(29, 36, FxKind.TrailBlade).Fx(32, 32, FxKind.Dust).Fx(32, 32, FxKind.Shockwave)
                .Impulse(6, new Vector2(-1f, 3f)).Impulse(32, new Vector2(3f, -3f))
                .Sword().Fixed();
            KabutoWari.onContact = KabutoRise;

            // ==================================================================== PHASE 2: Thunderlight Thrust (raikō-tsuki)
            var chamber = Hold(P().Hip(-0.08f, -0.22f, 8f).Chest(6f).Head(-4f).Feet(0.34f, -0.36f), -0.3f, 1.12f, 2f);
            var chamberDeep = Hold(P().Hip(-0.1f, -0.24f, 9f).Chest(8f).Head(-5f).Feet(0.34f, -0.38f), -0.36f, 1.1f, 2f);
            var thrust = Hold(Lunge(0.16f, -0.18f, 0.5f, -0.34f).Chest(-24f), 0.78f, 1.14f, 0f);
            RaikoThrust = new MoveDef("raikon.raikoThrust", "Thunderlight Thrust", 80)
                .Key(8, chamber, Ease.OutQuad)
                .Key(20, chamberDeep)
                .Key(24, thrust, Ease.OutExpo)
                .Key(32, Hold(Lunge(0.16f, -0.18f, 0.5f, -0.34f).Chest(-22f), 0.74f, 1.14f, 0f))
                .Key(80, Ready(), Ease.InOutQuad)
                .Move(21, 25, 7f)
                .Hit(23, 27, Blade, Dmg(9), HitLevel.Mid, new Vector2(3.5f, 1f), stun: 26, hitstop: 9, shake: 0.3f, radius: 0.26f)
                .Throw(24, LightningSpear, new Vector2(1.0f, 1.12f))
                .Cue(2, SteelCue).Every(BladeArcCue, 4, 20, 4).Cue(17, SteelCue).Cue(24, NeedleCue)
                .Fx(22, 28, FxKind.TrailBlade)
                .Impulse(24, new Vector2(-4f, 1f))
                .Sword().Fixed();

            // ==================================================================== PHASE 2: Raijin Coil (close quarters)
            var elbow = Carry(Lunge(0.12f, -0.1f, 0.38f, -0.2f).Chest(-26f)).HandN(0.4f, 1.25f, -90f);
            var plant = Hold(P().Hip(0.04f, -0.4f, -4f).Chest(-26f).Head(14f).Feet(0.38f, -0.34f), 0.3f, 0.5f, -90f);
            RaijinCoil = new MoveDef("raikon.raijinCoil", "Raijin Coil", 92)
                .Key(6, Carry(P().Hip(-0.04f, -0.14f, 8f).Chest(10f).Head(-4f).Feet(0.3f, -0.32f)), Ease.OutQuad)
                .Key(12, elbow, Ease.OutExpo)
                .Key(16, elbow)
                .Key(24, Hold(Base(-0.02f, -0.1f, 4f), 0.1f, 1.7f, -90f), Ease.InOutQuad)
                .Key(38, Hold(Base(-0.03f, -0.08f, 5f), 0.08f, 1.8f, -90f))
                .Key(CoilStrikeFrame, plant, Ease.InCubic)
                .Key(78, plant)
                .Key(92, Ready(), Ease.InOutQuad)
                .Move(8, 12, 3f)
                .Hit(11, 14, Palm, Dmg(5), HitLevel.Mid, new Vector2(1.2f, 0.2f), stun: 22, hitstop: 6, shake: 0.15f, radius: 0.2f)
                .Hazard(CoilLayFrame, CoilRing, 0f)
                .Cue(3, SteelHandCue).Every(AuraCue, CoilLayFrame, CoilStrikeFrame - 4, 4).Every(BladeArcCue, 18, 38, 5).Cue(CoilStrikeFrame, SlamCue)
                .Fx(CoilStrikeFrame, CoilStrikeFrame, FxKind.Dust).Fx(CoilStrikeFrame, CoilStrikeFrame, FxKind.Shockwave)
                .Impulse(12, new Vector2(2f, 0.5f)).Impulse(CoilStrikeFrame, new Vector2(2f, -3f))
                .Sword().Fixed();

            // ==================================================================== PHASE 3: Thunder Procession
            var pointing = Hold(Lunge(0.1f, -0.16f, 0.44f, -0.3f), 0.6f, 1.0f, -12f);
            ThunderProcession = new MoveDef("raikon.thunderProcession", "Thunder Procession", 100)
                .Key(10, CallSky(), Ease.OutQuad)
                .Key(ProcessionFirstFrame - 2, CallSky())
                .Key(ProcessionFirstFrame + 2, pointing, Ease.OutExpo)
                .Key(70, pointing)
                .Key(100, Ready(), Ease.InOutQuad)
                .Armour(0, ProcessionFirstFrame - 2)
                .Cue(2, GatherAscendCue).Every(AuraCue, 2, ProcessionFirstFrame - 2, 4)
                .Fx(ProcessionFirstFrame, ProcessionFirstFrame + 4, FxKind.TrailBlade)
                .Impulse(ProcessionFirstFrame, new Vector2(2f, -2f))
                .Sword().Fixed();
            for (int i = 0; i < ProcessionBolts; i++)
                ThunderProcession.HazardAlso(ProcessionFirstFrame + i * ProcessionBeat, ProcessionBolt, ProcessionStart + i * ProcessionStep);
        }

        static void BuildMoveSetHazards()
        {
            // Raijin Coil: the discharge round him where the blade meets the floor (laid with the aura, struck with the plant)
            CoilRing = new HazardDef
            {
                id = "raikon.raijinCoil.ring", withMove = true, telegraphFrames = CoilStrikeFrame - CoilLayFrame, strikeFrames = 5, size = new Vector2(CoilRingWidth, 1.3f),
                hit = new HitWindow { dmg = Dmg(10), level = HitLevel.Unblockable, kb = new Vector2(4.5f, 3.5f), stun = 30, hitstop = 10, shake = 0.45f, knockdown = true, heavy = true },
                telegraphCue = SparkLineMarkCue, strikeCue = SparkLineStrikeCue,
            };
            // Thunder Procession: one bolt of the line; the first that lands ends the rest (no juggle down the lane)
            ProcessionBolt = new HazardDef
            {
                id = "raikon.thunderProcession.bolt", withMove = true, telegraphFrames = ProcessionTelegraph, strikeFrames = 4, size = new Vector2(1.0f, 8f),
                hit = new HitWindow { dmg = Dmg(8), level = HitLevel.Unblockable, kb = new Vector2(2.5f, 4.5f), stun = 26, hitstop = 10, shake = 0.45f, knockdown = true, heavy = true },
                telegraphCue = BoltMarkCue, strikeCue = SkyBoltCue,
                onHit = (h, t, r) => EndProcession(h),
            };
            // Thunderlight Thrust: the spear of lightning along the thrust (blockable and parryable; chest high, so a jump clears it)
            LightningSpear = new ProjectileDef
            {
                id = "raikon.raikoThrust.spear", speed = SpearSpeed, lifeFrames = SpearFlightFrames, radius = 0.24f, maxHits = 1,
                samples = new[] { new Vector2(-0.4f, 0f), Vector2.zero, new Vector2(0.4f, 0f) },
                hit = new HitWindow { dmg = Dmg(8), level = HitLevel.Mid, kb = new Vector2(3f, 2f), stun = 28, hitstop = 8, shake = 0.3f, knockdown = true, heavy = true, fixedDamage = true },
                flightCue = RaikonAbilities.ThunderWaveCue, endCue = CrescentEndCue,
            };
        }

        /// <summary>A procession bolt landed: the bolts of the same procession still to strike are cleared, so one lane never hits twice.</summary>
        static void EndProcession(Hazard landed)
        {
            var owner = landed != null ? landed.Owner : null;
            if (owner == null || owner.ctx == null) return;
            var rest = new List<Hazard>(owner.ctx.Hazards);
            foreach (var h in rest)
                if (h != null && h != landed && h.Owner == owner && h.Def == ProcessionBolt && !h.Struck) h.Kill();
        }
    }
}
