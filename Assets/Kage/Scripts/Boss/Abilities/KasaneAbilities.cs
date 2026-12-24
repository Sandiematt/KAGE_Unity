using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>Kasane spins the weight in his near hand and keeps the far-hand sickle free to reap a caught fighter.</summary>
    public static class KasaneAbilities
    {
        public const string Chain = "kasaneChain", Fang = "ledgerFang", Step = "ledgerStep";
        public const string Flick = "kasane.weightFlick", Hook = "kasane.overheadHook", Reap = "kasane.criticalReap";
        public const string Sweep = "kasane.ledgerSweep", Slam = "kasane.auditSlam";
        /// <summary>His shove (<see cref="PushAway"/>): a heel that puts him back at the end of the chain.</summary>
        public const string Dun = "kasane.finalNotice";
        public const string SlamShock = "kasane.auditSlam.shock", SlamShockCue = "kasane.auditSlam.shock";
        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose Ready() => new Pose().Hip(-0.04f, -0.11f, 4f).Chest(6f).Head(-4f).Feet(0.33f, -0.32f)
            .HandN(0.12f, 1.14f).HandF(0.28f, 0.9f).Blade(46f);

        static Pose Reach() => new Pose().Hip(0.12f, -0.13f, -9f).Chest(-18f).Head(9f).Feet(0.4f, -0.29f)
            .HandN(0.5f, 1.07f).HandF(0.22f, 0.9f).Blade(-38f);

        static Pose Cut(float angle) => Reach().HandF(0.56f, 1.12f).HandN(-0.05f, 1.06f).Blade(angle);

        // Contact is the combat look's (KasaneLook); the named contact cues stay registered and draw nothing.
        static void Quiet(Vector2 pos, in CueArgs args) { }

        /// <summary>
        /// The sickle's effects (docs/act2-subbosses-vfx.md, "Kasane" and "Signature pass"): Ledger Fang's two glints, arcs and ledger rules, the hook's
        /// arc, Ledger Step's smoke and ledger page.
        /// </summary>
        public const string FangCue = "ledgerFang.sickle", HookCue = "kasane.overheadHook.sickle";
        public const string StepLeaveCue = "ledgerStep.leave", StepReturnCue = "ledgerStep.return";

        static void RegisterCues()
        {
            EffectCues.Register(FangCue, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneLedgerFang(args.owner));
            EffectCues.Register(HookCue, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneSickleCuts(args.owner));
            EffectCues.Register(StepLeaveCue, (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.KasaneStepSmoke(args.owner, pos);
                Vfx.I?.KasaneLedgerPage(args.owner, false);
                Vfx.I?.KasaneSickleCuts(args.owner);
            });
            EffectCues.Register(StepReturnCue, (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.KasaneStepSmoke(args.owner, pos);
                Vfx.I?.KasaneLedgerPage(args.owner, true);
            });
            EffectCues.Register(SlamShockCue, (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.KasaneIronHit(pos, Vector2.right, true);
            });
        }

        static void RegisterMove(MoveDef move, int contact, double cd, double near, double far, double chance)
        {
            string cue = move.id + ".contact";
            EffectCues.Register(cue, Quiet);
            move.Cue(contact, cue, sound: false);
            Reg(move.id, move, cd, Metres(near), Metres(far), (float)chance);
        }

        /// <summary>The two throws use the same weight trajectory at release. Only the full ledger cast buys a critical.</summary>
        static MoveDef Cast(bool full)
        {
            int release = full ? 30 : 16;
            float turn = full ? 360f : 0f;
            var m = new MoveDef(full ? Chain : Flick, full ? "Ledger Chain" : "Weight Flick", release + 28)
                .Key(6, Ready().HandN(-0.08f, full ? 1.6f : 1.28f), Ease.OutQuad)
                .Key(release - 3, Ready().HandN(0.08f, full ? 1.64f : 1.30f))
                .Key(release, Reach(), Ease.OutExpo)
                .Key(release + 5, Reach())
                .Key(release + 28, Ready(), Ease.InOutQuad)
                .Chain(5, 0.56f, 100f, bow: 0.15f)
                .Chain(release - 3, 0.62f, 100f, bow: 0.18f, spinDeg: turn, e: Ease.Linear)
                .Chain(release, 2.8f, 0f, spinDeg: turn, e: Ease.OutExpo)
                .Chain(release + 4, 2.8f, -4f, spinDeg: turn)
                .Chain(release + 14, 0f, -30f, spinDeg: turn)
                .Hit(release, release + 4, Blade, full ? Dmg(8) : 4, HitLevel.Mid, Vector2.zero,
                    stun: full ? 42 : 30, radius: 0.13f, postureMul: full ? 1.9f : 1f)
                .ChainWhip(0.36f).Vector(StrikeVector.Thrust).Sword();
            var reap = new MoveDef(full ? Reap : "kasane.flickReap", "Sickle Reap", 42)
                .Key(4, Reach().HandF(0.1f, 0.84f).Blade(-120f))
                .Key(17, Ready().HandF(0.18f, 0.82f).Blade(-112f))
                .Key(21, Cut(-20f), Ease.OutExpo)
                .Key(26, Cut(0f))
                .Key(42, Ready(), Ease.InOutQuad)
                .Chain(0, 2.8f, -2f)
                .Chain(17, 0f, -18f, bow: -0.10f, e: Ease.Linear)
                .Pull(0, 18, 14f)
                .Move(15, 21, 4f)                // the pull stops at 0.9 m: he steps into the reap so the sickle reaches the caught fighter
                .Hit(20, 25, Blade, full ? 8 : 5, HitLevel.Mid, new Vector2(1.5f, 0.3f), radius: 0.13f)
                .Vector(StrikeVector.Upward).Sword();
            if (full)
            {
                reap.Crit();
                m.hits[0].parriedStun = 44;
                m.Cue(5, RaikonAscendant.EyeCue, sound: false);
            }
            // the Ledger Chain motif (docs/act2-subbosses-vfx.md): the weight's accent from the windup, the stamp and the sickle from the catch
            string windup = m.id + ".windup";
            EffectCues.Register(windup, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneWeightAccent(args.owner));
            m.Cue(1, windup, sound: false);
            string caught = reap.id + ".catch";
            EffectCues.Register(caught, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneCatch(args.owner, pos));
            reap.Cue(0, caught, sound: false);
            string cue = reap.id + ".contact";
            EffectCues.Register(cue, Quiet);
            reap.Cue(20, cue, sound: false);
            m.onContact = reap;
            m.contactRequiresHit = true;
            return m;
        }

        static MoveDef LedgerFang(JsBossAbility js)
        {
            int cut = Frames(js.Windup);
            return new MoveDef(Fang, "Ledger Fang", cut + 32)
                .Key(8, Ready().HandF(-0.06f, 1.29f).Blade(150f))
                .Key(cut - 6, Ready().HandF(-0.08f, 1.32f).Blade(156f))
                .Key(cut, Cut(-22f), Ease.OutExpo)
                .Key(cut + 6, Reach().HandF(0.18f, 0.76f).Blade(-106f))
                .Key(cut + 12, Cut(54f), Ease.OutExpo)
                .Key(cut + 32, Ready(), Ease.InOutQuad)
                .Move(cut - 10, cut + 2, Metres(js.Dash))
                .Move(cut + 6, cut + 12, Metres(js.Dash))
                .Hit(cut, cut + 4, Blade, Dmg(js.DmgRange[0]), HitLevel.Mid, Vector2.zero, stun: 18)
                .Hit(cut + 12, cut + 16, Blade, Dmg(js.DmgRange[1]), HitLevel.Mid, new Vector2(2f, 0.4f))
                .Cue(6, RaikonAscendant.EyeCue, false).Cue(cut - 10, RaikonAscendant.EyeCue, false)
                .Cue(1, FangCue, sound: false).Sword();
        }

        static MoveDef LedgerStep(JsBossAbility js)
        {
            int step = Frames(js.Windup);
            return new MoveDef(Step, "Ledger Step", step + 39)
                .Key(8, Ready().Hip(-0.06f, -0.24f, 8f).HandF(0.03f, 0.82f).Blade(-106f))
                .Key(step, Ready().Hip(-0.05f, -0.28f, 8f).HandF(0.06f, 0.78f).Blade(-120f))
                .Key(step + 9, Ready().HandF(0.08f, 1.22f).Blade(144f))
                .Key(step + 17, Cut(-16f), Ease.OutExpo)
                .Key(step + 39, Ready(), Ease.InOutQuad)
                .Vault(step, step + 8, Metres(js.Dist), 0.06f, 0.5f, 0.25f)
                .NoPush(step, step + 8).Invuln(step, step + 8)
                .Move(step + 10, step + 16, 3.5f)
                .Hit(step + 16, step + 21, Blade, Dmg(js.Dmg), HitLevel.Mid, new Vector2(2f, 0.2f))
                .Cue(7, RaikonAscendant.EyeCue, false)
                .Cue(step, StepLeaveCue, sound: false).Cue(step + 8, StepReturnCue, sound: false).Sword();
        }

        static MoveDef LedgerSweep()
        {
            var crouch = Ready().Hip(-0.08f, -0.26f, 10f).Chest(14f).HandN(-0.14f, 0.72f).HandF(0.18f, 0.84f).Blade(58f);
            var lowWhip = Reach().Hip(0.10f, -0.22f, -8f).Chest(-16f).HandN(0.54f, 0.62f).HandF(0.14f, 0.86f).Blade(-30f);
            var m = new MoveDef(Sweep, "Ledger Sweep", 48)
                .Key(5, crouch, Ease.OutQuad)
                .Key(17, crouch)
                .Key(20, lowWhip, Ease.OutExpo)
                .Key(25, lowWhip)
                .Key(48, Ready(), Ease.InOutQuad)
                .Chain(4, 0.52f, -135f, bow: 0.14f)
                .Chain(17, 0.58f, -145f, bow: 0.16f, e: Ease.Linear)
                .Chain(20, 2.35f, -14f, bow: -0.08f, e: Ease.OutExpo)
                .Chain(25, 2.35f, -18f)
                .Chain(36, 0f, -35f)
                .Hit(20, 25, Blade, 6, HitLevel.Low, new Vector2(1.3f, 0.2f), stun: 22, radius: 0.13f, postureMul: 1.25f)
                .ChainWhip(0.32f).Sword();
            string windup = m.id + ".windup";
            EffectCues.Register(windup, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneWeightAccent(args.owner));
            m.Cue(1, windup, sound: false);
            return m;
        }

        static MoveDef AuditSlam()
        {
            var high = Ready().Hip(-0.06f, -0.10f, 6f).Chest(14f).HandN(0.06f, 1.72f).HandF(0.16f, 0.94f).Blade(64f);
            var slamPose = Reach().Hip(0.14f, -0.24f, -12f).Chest(-22f).HandN(0.56f, 0.68f).HandF(0.12f, 0.90f).Blade(-48f);
            var shock = new HazardDef
            {
                id = SlamShock,
                telegraphFrames = 33, withMove = true,
                strikeFrames = 10,
                size = new Vector2(1.8f, 0.5f),
                hit = new HitWindow
                {
                    dmg = 5, level = HitLevel.Mid, kb = new Vector2(1.8f, 2.6f),
                    stun = 22, hitstop = 6, shake = 0.25f, knockdown = true, heavy = true, postureMul = 1.2f,
                },
                strikeCue = SlamShockCue,
            };
            var m = new MoveDef(Slam, "Audit Slam", 64)
                .Key(6, high, Ease.OutQuad)
                .Key(30, high.HandN(0.12f, 1.76f))
                .Key(34, slamPose, Ease.OutExpo)
                .Key(40, slamPose)
                .Key(64, Ready(), Ease.InOutQuad)
                .Armour(6, 33)
                .Chain(5, 0.56f, 105f, bow: 0.16f)
                .Chain(30, 0.68f, 110f, bow: 0.20f, spinDeg: 360f, e: Ease.Linear)
                .Chain(34, 2.2f, -22f, spinDeg: 360f, e: Ease.OutExpo)
                .Chain(39, 2.2f, -24f, spinDeg: 360f)
                .Chain(50, 0f, -32f, spinDeg: 360f)
                .Hit(34, 39, Blade, 8, HitLevel.Overhead, new Vector2(1.6f, 0.6f), heavy: true, knockdown: true, radius: 0.16f, postureMul: 2.2f)
                .Hazard(1, shock, 1.85f)
                .ChainWhip(0.36f).Vector(StrikeVector.HighOverhead).Sword();
            m.Cue(5, RaikonAscendant.EyeCue, sound: false);
            string windup = m.id + ".windup";
            EffectCues.Register(windup, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneWeightAccent(args.owner));
            m.Cue(1, windup, sound: false);
            return m;
        }

        /// <summary>Registers both JS variants, the weight casts, sweep, slam and overhead guard test, with rung-four strings.</summary>
        public static void Register()
        {
            RegisterCues();
            RegisterMove(Cast(true), 30, 5.5, 150, 350, 0.7);
            RegisterMove(Cast(false), 16, 3, 140, 340, 0.45);
            var hook = new MoveDef(Hook, "Overhead Hook", 49)
                .Key(8, Ready().HandF(0.02f, 1.62f).Blade(118f))
                .Key(18, Ready().HandF(0.12f, 1.68f).Blade(104f))
                .Key(23, Cut(-52f), Ease.InCubic)
                .Key(28, Cut(-60f))
                .Key(49, Ready(), Ease.InOutQuad)
                .Move(14, 22, 3.8f)
                .Hit(22, 27, Blade, 7, HitLevel.Overhead, new Vector2(0.8f, 0f), postureMul: 1.45f)
                .Vector(StrikeVector.HighOverhead)
                .Cue(1, HookCue, sound: false).Sword();
            RegisterMove(hook, 22, 3.5, 0, 175, 0.4);
            RegisterMove(LedgerSweep(), 20, 4.0, 80, 295, 0.5);
            RegisterMove(AuditSlam(), 34, 5.8, 105, 300, 0.55);
            string notice = Dun + ".windup";
            EffectCues.Register(notice, (Vector2 pos, in CueArgs args) => Vfx.I?.KasaneWeightAccent(args.owner));
            PushAway.Reg(Dun, PushAway.Kick(Dun, "Final Notice", Ready, 6).Cue(1, notice, sound: false), 1.4f);
            var fang = JsTables.BossAbility(Fang);
            var step = JsTables.BossAbility(Step);
            RegisterMove(LedgerFang(fang), Frames(fang.Windup), fang.Cd, fang.Range[0], fang.Range[1], fang.Chance);
            RegisterMove(LedgerStep(step), Frames(step.Windup) + 16, step.Cd, step.Range[0], step.Range[1], step.Chance);
            var rung = ActTwoSubBossLadder.Kasane;
            rung.Chain(Hook, Chain, Sweep, Flick, Fang);
            rung.Chain(Chain, Step, Slam, Fang);
            rung.Chain(Flick, Fang, Sweep, Hook);
            rung.Chain(Sweep, Fang, Hook);
            rung.Chain(Fang, Step, Slam, Chain, Hook);
            rung.Chain(Step, Slam, Hook, Flick);
            rung.Chain(Slam, Fang, Flick);
        }
    }
}
