using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant's effect cues (ADR-0007): the three-colour telegraph, the lightning, the afterimages and the phase shifts. Each one is the
    /// brief in docs/raikon-ascendant-vfx.md drawn with <see cref="Vfx"/>'s lightning primitives (Vfx.Lightning.cs).
    /// </summary>
    public static partial class RaikonAscendant
    {
        // ---- the three-colour telegraph: steel = block / parry, red eye = dodge or parry tight (unguardable), crimson-white aura = unblockable ----
        public const string SteelCue = "VFX_Raikon_Tell_Steel", SteelHandCue = "VFX_Raikon_Tell_Steel_Hand", SteelFootCue = "VFX_Raikon_Tell_Steel_Foot";
        public const string EyeCue = "VFX_Raikon_Tell_Eye", AuraCue = "VFX_Raikon_Tell_Aura";
        // ---- afterimages (FighterRig.Snapshot ghosts; the frozen soft meshes are a MeshOwner's) ----
        public const string GhostCue = "VFX_Raikon_Blink_Ghost", DecoyCue = "VFX_Raikon_Decoy";
        public const string DecoyPopCue = "SFX_Raikon_Decoy_Pop";
        // ---- on the body ----
        public const string BootStaticCue = "VFX_Raikon_Boot_Static", GroundSparkCue = "VFX_Raikon_Ground_Spark", PalmChargeCue = "VFX_Raikon_Palm_Charge";
        public const string PalmReleaseCue = "VFX_Raikon_Palm_Release", WheelCue = "VFX_Raikon_Wheel", FootArcCue = "VFX_Raikon_Foot_Arc";
        public const string BladeIgniteCue = "VFX_Raikon_Blade_Ignite", BladeArcCue = "VFX_Raikon_Blade_Arc", BladeStaticCue = "VFX_Raikon_Blade_Static";
        public const string IaiSliceCue = "VFX_Raikon_Iai_Slice";
        /// <summary>The storm on his blade through every move (<see cref="ChargeBlades"/>): drawn by phase (<see cref="BladeCharge"/>).</summary>
        public const string BladeChargeCue = "VFX_Raikon_Blade_Charge";
        // ---- Final Overload ----
        public const string DimCue = "VFX_Raikon_Overload_Dim", InwardCue = "VFX_Raikon_Overload_Pull", ReleaseCue = "VFX_Raikon_Overload_Release";
        public const string FinisherCue = "VFX_Raikon_Overload_Finisher";
        // ---- hazards: telegraph and strike ----
        public const string SparkLineMarkCue = "VFX_Raikon_Floor_Spark_Line_Mark", SparkLineStrikeCue = "VFX_Raikon_Floor_Spark_Line";
        public const string TrailArcMarkCue = "VFX_Raikon_Trail_Arc_Mark", TrailArcStrikeCue = "VFX_Raikon_Trail_Arc";
        public const string VerticalBoltCue = "VFX_Raikon_Vertical_Bolt", BoltMarkCue = "VFX_Raikon_Sky_Bolt_Mark", SkyBoltCue = "VFX_Raikon_Sky_Bolt";
        public const string SlashMarkCue = "VFX_Raikon_Flurry_Slash_Mark", SlashDetonateCue = "VFX_Raikon_Flurry_Slash";
        public const string PlantShockCue = "VFX_Raikon_Plant_Shock", SpiralBurstCue = "VFX_Raikon_Spiral_Burst";
        // ---- the thunder pass: storm clouds gathering over him before the phase shifts' bolts, and a slam's thunder (scaled by phase) ----
        public const string GatherKindleCue = "VFX_Raikon_Cloud_Kindle", GatherAscendCue = "VFX_Raikon_Cloud_Ascend", GatherOverloadCue = "VFX_Raikon_Cloud_Overload";
        public const string SlamCue = "VFX_Raikon_Slam_Thunder";

        /// <summary>Seconds each phase shift's cloud takes to gather: to Storm Kindling's bolt (f6 → f30), Ascension's burst (f2 → f20), the Overload's release (f0 → f48).</summary>
        public const float KindleGather = 24 / 60f, AscendGather = 18 / 60f, OverloadGather = 48 / 60f;

        /// <summary>Every cue id this file and the expansion's (RaikonAscendant.ExpansionCues.cs) register.</summary>
        public static readonly string[] CueIds = Join(new[]
        {
            SteelCue, SteelHandCue, SteelFootCue, EyeCue, AuraCue, GhostCue, DecoyCue, DecoyPopCue, BootStaticCue, GroundSparkCue, PalmChargeCue, PalmReleaseCue, WheelCue,
            FootArcCue, BladeIgniteCue, BladeArcCue, BladeStaticCue, BladeChargeCue, IaiSliceCue, DimCue, InwardCue, ReleaseCue, FinisherCue, SparkLineMarkCue,
            SparkLineStrikeCue, TrailArcMarkCue, TrailArcStrikeCue, VerticalBoltCue, BoltMarkCue, SkyBoltCue, SlashMarkCue, SlashDetonateCue, PlantShockCue,
            SpiralBurstCue, GatherKindleCue, GatherAscendCue, GatherOverloadCue, SlamCue,
        }, Join(ExpansionCueIds, CloseCueIds));

        static string[] Join(string[] a, string[] b)
        {
            var all = new string[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        /// <summary>These blade windows already sound through the whistle, projectile, wheel or vacuum.</summary>
        internal static bool OwnsSwing(MoveDef move, HitWindow w)
        {
            if (move == null) return false;
            if (move.projectile == VacuumBlade && move.projectileFrame == w.from) return true;
            foreach (var c in move.cues)
                if (c.sound && c.cue is MeteorCue or WheelCue or ReleaseCue && w.from - c.frame is >= 0 and <= 3)
                    return true;
            return false;
        }

        /// <summary>Choose at playback, when the current phase and the blade's visibility are known.</summary>
        public static string PhaseSound(string cue, Fighter owner)
        {
            bool storm = RaikonStorm.PowerOf(owner) >= 1;
            return cue switch
            {
                BladeChargeCue or BladeArcCue => storm && !BladeHidden(owner) ? "boss_raikon_charge_blade" : null,
                BladeStaticCue => BladeHidden(owner) ? null : "boss_raikon_blade_static",
                SlamCue => storm ? "boss_raikon_slam_fissure" : "boss_raikon_slam_stone",
                GhostCue => storm ? "boss_raikon_blink" : null, // Crimson Flash already has the tachi pass
                IaiSliceCue or NeedleCue => storm ? "boss_raikon_arc_slice" : "boss_raikon_needle",
                _ => null,
            };
        }

        internal static void RegisterPhaseCue(string cue, CuePlayer player)
        {
            EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
            {
                if (!a.muteSound) RaikonAbilities.Sfx(pos, a, PhaseSound(cue, a.owner));
                player(pos, a);
            });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.Register(SteelCue, "boss_raikon_tell_steel", (Vector2 p, in CueArgs a) => V?.SteelGlint(Tip(a, p, a.owner?.Sprites != null ? 1f : .9f), on: OnBlade(a.owner)));
            EffectCues.Register(SteelHandCue, "boss_raikon_tell_steel", (Vector2 p, in CueArgs a) => V?.SteelGlint(Bone(a, B.HandF, p), 0.32f, OnBody(a.owner, B.HandF)));
            EffectCues.Register(SteelFootCue, "boss_raikon_tell_steel", (Vector2 p, in CueArgs a) => { var boot = RaikonAnchors.LeftKick(a.owner) ? B.FootF : B.FootN; V?.SteelGlint(Bone(a, boot, p), 0.32f, OnBody(a.owner, boot)); });
            EffectCues.Register(EyeCue, "boss_raikon_tell_eye", (Vector2 p, in CueArgs a) => V?.EyeFlash(EyePos(a.owner, p), on: OnEye(a.owner), stops: Vfx.WhatStops(a.owner)));
            EffectCues.Register(AuraCue, "boss_raikon_tell_aura", PlayAura);
            RegisterPhaseCue(GhostCue, (Vector2 p, in CueArgs a) => V?.BlinkGhost(RaikonAnchors.SnapshotSource(a.owner)));
            EffectCues.Register(DecoyCue, "boss_raikon_blink", (Vector2 p, in CueArgs a) => V?.FeintCopy(RaikonAnchors.SnapshotSource(a.owner), DecoyPop.telegraphFrames / 60f, Face(a)));
            EffectCues.RegisterSound(DecoyPopCue, "boss_raikon_decoy_pop");
            EffectCues.Register(BootStaticCue, "boss_raikon_boot_static", PlayBootStatic);
            EffectCues.Register(GroundSparkCue, "boss_raikon_spark", PlayGroundSpark);
            EffectCues.Register(PalmChargeCue, "boss_raikon_charge_palm", PlayPalmCharge);
            EffectCues.Register(PalmReleaseCue, "boss_raikon_palm_release", PlayPalmRelease);
            EffectCues.Register(WheelCue, "boss_raikon_arc_wheel", PlayWheel);
            EffectCues.Register(FootArcCue, "boss_raikon_kick_arc", PlayFootArc);
            EffectCues.Register(BladeIgniteCue, PlayBladeIgnite);
            RegisterPhaseCue(BladeArcCue, (Vector2 p, in CueArgs a) => BladeArc(a.owner, 1));
            RegisterPhaseCue(BladeStaticCue, (Vector2 p, in CueArgs a) => BladeStatic(a.owner));
            RegisterPhaseCue(BladeChargeCue, PlayBladeCharge);
            RegisterPhaseCue(IaiSliceCue, PlayIaiSlice);
            EffectCues.Register(DimCue, (Vector2 p, in CueArgs a) => Vfx.Dim(0.35f, 1.1f));
            EffectCues.Register(InwardCue, "boss_raikon_overload_pull", PlayPull);
            EffectCues.Register(ReleaseCue, PlayRelease);
            EffectCues.Register(FinisherCue, "boss_raikon_finisher", PlayFinisher);
            EffectCues.Register(SparkLineMarkCue, "boss_raikon_mark_static", (Vector2 p, in CueArgs a) => V?.SparkLineMark(p - Vector2.right * a.size.x * 0.5f, p + Vector2.right * a.size.x * 0.5f, a.seconds));
            EffectCues.Register(SparkLineStrikeCue, "boss_raikon_arc_detonate", (Vector2 p, in CueArgs a) => V?.SparkLineStrike(p - Vector2.right * a.size.x * 0.5f, p + Vector2.right * a.size.x * 0.5f));
            EffectCues.Register(TrailArcMarkCue, "boss_raikon_mark_static", (Vector2 p, in CueArgs a) => V?.SparkLineMark(p + new Vector2(-a.size.x * 0.5f, 0.9f), p + new Vector2(a.size.x * 0.5f, 0.9f), a.seconds));
            EffectCues.Register(TrailArcStrikeCue, "boss_raikon_arc_detonate", PlayTrailArc);
            EffectCues.Register(VerticalBoltCue, PlayVerticalBolt);
            EffectCues.Register(BoltMarkCue, "boss_raikon_cloud_gather", RaikonBoltMark.Play);
            EffectCues.Register(SkyBoltCue, PlaySkyBolt);
            EffectCues.Register(SlashMarkCue, "boss_raikon_mark_static", (Vector2 p, in CueArgs a) => V?.HeldCut(p + new Vector2(-0.6f, 0.35f), p + new Vector2(0.6f, 1.5f), a.seconds));
            EffectCues.Register(SlashDetonateCue, "boss_raikon_arc_detonate", PlaySlashDetonate);
            EffectCues.Register(PlantShockCue, "boss_raikon_plant", PlayPlantShock);
            EffectCues.Register(SpiralBurstCue, "boss_raikon_ascension", PlaySpiralBurst);
            EffectCues.Register(GatherKindleCue, "boss_raikon_cloud_gather", PlayGatherKindle);
            EffectCues.Register(GatherAscendCue, "boss_raikon_cloud_gather", (Vector2 p, in CueArgs a) => GatherOver(a, 3.6f, AscendGather, 0f));
            EffectCues.Register(GatherOverloadCue, "boss_raikon_cloud_gather", (Vector2 p, in CueArgs a) => GatherOver(a, 5f, OverloadGather, 0f, 3));
            RegisterPhaseCue(SlamCue, PlaySlam);
            RegisterExpansionCues();
            RegisterCloseQuartersCues();
        }

        /// <summary>One draw of the Overload's pull. It ends with the release (f48).</summary>
        static void PlayPull(Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            V?.StormPull(Chest(a, p), f != null ? f.Pos.y : 0f, Face(a), () => f == null || f.move == FinalOverload && f.moveFrame < 47);
        }

        /// <summary>One pulse of the unblockable warning. Ascension's danger is its burst at f20: after it the cue still plays and sounds, but he no longer wears the warning, for nothing unblockable is to come.</summary>
        static void PlayAura(Vector2 p, in CueArgs a)
        {
            if (a.owner != null && a.owner.move == Ascension && a.owner.moveFrame > 24) return;
            V?.AuraPulse(Chest(a, p));
            RaikonAura.Flare(a.owner);
        }

        /// <summary>Storm Kindling's cloud, over the place where the raised point meets the bolt (<see cref="BladeIgniteCue"/>, f30), and high enough to leave the point free.</summary>
        static void PlayGatherKindle(Vector2 p, in CueArgs a)
        {
            if (V == null || a.owner == null) return;
            if (!RaikonAnchors.BladeOn(a.owner, 30f, out _, out var tip)) { GatherOver(a, 2.6f, KindleGather, 0.45f); return; }
            ThunderCloud.Gather(tip.x, 2.6f, KindleGather, RaikonStorm.PowerOf(a.owner), null, a.owner, 1.2f, tip.y + 0.15f);
        }

        /// <summary>
        /// A storm cloud gathering over him for a phase shift's bolts, <paramref name="ahead"/> m in front of him (over Storm Kindling's planted blade),
        /// <paramref name="width"/> wide, at his phase's power unless <paramref name="power"/> says (an entry move plays after its phase has begun, so that
        /// is already the new phase's).
        /// </summary>
        static void GatherOver(in CueArgs a, float width, float seconds, float ahead, int power = -1)
        {
            if (V == null || a.owner == null) return;
            int pw = power >= 0 ? power : RaikonStorm.PowerOf(a.owner);
            float x = a.owner.Pos.x + a.owner.facing * ahead;
            if (a.owner.Sprites != null) x = ahead != 0 ? Tip(a, a.owner.Pos, 1f).x : Chest(a, a.owner.Pos).x;
            ThunderCloud.Gather(x, width, seconds, pw, null, a.owner, 1.2f);
        }

        /// <summary>Heavens' Verdict's and Final Overload's sky bolt: out of the cloud that gathered over its ring (a quick one if none), at his phase's power.</summary>
        static void PlaySkyBolt(Vector2 p, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            int power = RaikonStorm.PowerOf(a.owner);
            Vector2 top = ThunderCloud.StrikeOver(p.x, p.y, power, a.owner, playSfx: !a.muteSound);
            v.ThunderStrike(p, top, 1f, power);
        }

        /// <summary>A slam's thunder where the blade meets the floor: cracks, and from phase 2 bolts erupting out of them (<see cref="Vfx.SlamThunder"/>).</summary>
        static void PlaySlam(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null || a.owner == null) return;
            var ground = a.owner.Sprites != null ? RaikonAnchors.Floor(a.owner, true) : new Vector2(Tip(a, pos, 0.95f).x, a.owner.Pos.y);
            v.SlamThunder(ground, RaikonStorm.PowerOf(a.owner), a.owner.facing, bare: a.owner.move == FinalOverload);       // the great strike lands on the same spot
        }

        /// <summary>
        /// Ascension's burst, out of his chest, and only then the storm that gathered over him breaking: four bolts one after the other, the near ones first, all of them behind him, so his
        /// outline stands against them.
        /// </summary>
        static void PlaySpiralBurst(Vector2 p, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            v.StormBurst(RaikonAnchors.Point(a.owner, SpritePoint.Chest, p + Vector2.up * 1.1f), 1.85f);
            GameFeel.Shake(0.5f);
            GameFeel.Flash(new Color(1f, 0.5f, 0.5f, 0.2f), 0.18f);
            float x = a.owner != null ? a.owner.Pos.x : p.x, y = a.owner != null ? a.owner.Pos.y : p.y;
            var cloud = ThunderCloud.Near(x, 2.5f);
            StormFall(v, cloud, x, y, new[] { 1.25f, -1.35f, 2.35f, -2.4f }, 0.75f, 2, 0.3f, 0f, 0.04f, 8 / 60f, 4 / 60f);
            if (cloud != null) cloud.Strike(x);
            v.BackdropFlash(0.2f, 0.36f);
        }

        /// <summary>
        /// Final Overload's release in its order: the one great strike on the point he drives into the deck, ahead of him. When that has gone dark, five lesser bolts walk out to both sides, all behind
        /// the fighters.
        /// </summary>
        static void OverloadBolts(Vector2 c, Fighter owner, bool muteSound)
        {
            var v = V;
            if (v == null) return;
            float x = owner != null ? owner.Pos.x : c.x, y = owner != null ? owner.Pos.y : 0f;
            Vector2 point = owner != null && owner.Sprites != null ? RaikonAnchors.Floor(owner, true) : new Vector2(x + (owner != null ? owner.facing : 1f), y);
            var cloud = ThunderCloud.Near(x, 3f);
            if (!muteSound) ThunderCloud.PlayStrikeSfx(owner, 3, point, "boss_raikon_overload");
            v.ThunderStrike(point, cloud != null ? cloud.BoltTop(point.x) : point + Vector2.up * 7f, 1.5f, 3, 0f);
            v.BackdropFlash(0.24f, 0.36f);
            float face = owner != null ? owner.facing : 1f;
            StormFall(v, cloud, x, y, new[] { -1.5f * face, 2.5f * face, -2.6f * face, 3.5f * face, -3.6f * face }, 0.8f, 3, 0.25f, 0.03f, 0.05f, 11 / 60f, 4 / 60f);
            if (cloud != null) cloud.Strike(point.x);
        }

        /// <summary>
        /// A row of bolts out of <paramref name="cloud"/> round <paramref name="x"/>, behind the fighters, the first after <paramref name="start"/> seconds and one every <paramref name="beat"/>. Their
        /// shakes keep the times they always had (<paramref name="shakeStart"/>, <paramref name="shakeBeat"/>).
        /// </summary>
        static void StormFall(Vfx v, ThunderCloud cloud, float x, float y, float[] at, float scale, int power, float feedback, float shakeStart, float shakeBeat, float start, float beat)
        {
            for (int i = 0; i < at.Length; i++)
            {
                var g = new Vector2(x + at[i] + Random.Range(-0.2f, 0.2f), y + 0.05f);
                Vector2 top = cloud != null ? cloud.BoltTop(g.x) : g + Vector2.up * 7f;
                v.After(shakeStart + i * shakeBeat, () => { if (Vfx.I != null) Vfx.I.StrikeFeedback(scale, power, feedback); });
                v.After(start + i * beat, () => { if (Vfx.I != null) Vfx.I.ThunderStrike(g, top, scale, power, 0f, behind: true); });
            }
        }

        static Vfx V => Vfx.I;

        // ---------------------------------------------------------------------------------------------- anchors
        /// <summary>A point on the painted blade at <paramref name="k"/> of its length (1 = the tip).</summary>
        static Vector2 Tip(in CueArgs a, Vector2 fallback, float k) => RaikonAnchors.Blade(a.owner, k, fallback);

        static Vector2 Bone(in CueArgs a, B bone, Vector2 fallback)
        {
            RaikonAnchors.Now(a.owner);
            return RaikonAnchors.Body(a.owner, bone, fallback);
        }

        static Vector2 Chest(in CueArgs a, Vector2 fallback) => a.owner != null
            ? RaikonAnchors.Point(a.owner, SpritePoint.Chest, a.owner.Pos + Vector2.up * 1.05f) : fallback;

        public static Vector2 EyePos(Fighter f, Vector2 fallback) => RaikonAnchors.Eye(f, fallback);

        /// <summary>The height of his grip over the middle of him: where a level sweep goes round.</summary>
        static Vector2 Grip(in CueArgs a, Vector2 fallback)
        {
            var chest = Chest(a, fallback);
            return a.owner?.Sprites != null ? new Vector2(chest.x, Mathf.Min(chest.y, RaikonAnchors.Hilt(a.owner).y)) : chest;
        }

        /// <summary>
        /// The frame the blow lands that a warning given now announces: the first hit window at least 8 frames on, or a nearer one when that is all there is. A boot's
        /// glint (<paramref name="leg"/>) announces kicks only. <see cref="int.MaxValue"/> when the move has none to come.
        /// </summary>
        static int LandsAt(Fighter f, bool leg = false)
        {
            int near = int.MaxValue, due = int.MaxValue;
            if (f == null || f.move == null) return near;
            foreach (var w in f.move.hits)
            {
                if (w.from <= f.moveFrame || leg && CloseCueFor(w) != CloseKickCue) continue;
                near = Mathf.Min(near, w.from);
                if (w.from >= f.moveFrame + 8) due = Mathf.Min(due, w.from);
            }
            return due < int.MaxValue ? due : near;
        }

        // What a warning rides until the blow it announces lands, for as long as the move it was given in goes on.
        internal static Vfx.Rider OnBlade(Fighter f)
        {
            if (f == null) return null;
            var m = f.move;
            int lands = LandsAt(f);
            float along = f.Sprites != null ? 1f : .9f;
            return (out Vector2 at) =>
            {
                at = default;
                if (f == null || f.move != m || f.moveFrame >= lands || BladeHidden(f)) return false;
                at = RaikonAnchors.Blade(f, along);
                return true;
            };
        }

        static Vfx.Rider OnBody(Fighter f, B bone)
        {
            if (f == null) return null;
            var m = f.move;
            int lands = LandsAt(f, leg: bone is B.FootN or B.FootF);
            return (out Vector2 at) =>
            {
                at = default;
                if (f == null || f.move != m || f.moveFrame >= lands || f.Vanished) return false;
                RaikonAnchors.Now(f);
                at = RaikonAnchors.Body(f, bone);
                return true;
            };
        }

        static Vfx.Rider OnEye(Fighter f)
        {
            if (f == null) return null;
            return (out Vector2 at) =>
            {
                at = default;
                if (f == null || f.Vanished || f.Sprites != null && RaikonStorm.Between(f)) return false;
                at = EyePos(f, default);
                return true;
            };
        }

        // ---------------------------------------------------------------------------------------------- blade static
        /// <summary>One crawling arc between two points on the blade; <paramref name="n"/> of them.</summary>
        public static void BladeArc(Fighter f, int n)
        {
            var v = V;
            if (v == null || f == null || f.rig == null || BladeHidden(f)) return;
            for (int i = 0; i < n; i++)
            {
                float t0 = Random.Range(0.2f, 0.8f), t1 = Mathf.Clamp01(t0 + Random.Range(0.12f, 0.3f));
                Vector2 a = RaikonAnchors.Blade(f, t0), b = RaikonAnchors.Blade(f, t1);
                Vector2 n2 = (b - a).sqrMagnitude > 1e-6f ? new Vector2(-(b - a).y, (b - a).x).normalized : Vector2.up;
                v.Arc(a + n2 * Random.Range(-0.03f, 0.03f), b + n2 * Random.Range(-0.04f, 0.04f), Random.Range(0.07f, 0.12f), 0.013f);
            }
            v.Spark(RaikonAnchors.Blade(f, Random.Range(0.4f, 1f)), new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 1.6f)), Vfx.HotWhite, 0.022f, 0.22f);
        }

        /// <summary>Phase 1's blade: now and then one warm metal spark off the steel. No arc: his first form has no lightning. Never a tell shape.</summary>
        public static void BladeStatic(Fighter f)
        {
            var v = V;
            if (v == null || f == null || f.rig == null || BladeHidden(f)) return;
            if (Random.value < 0.4f)
                v.Spark(RaikonAnchors.Blade(f, Random.Range(0.5f, 1f)), new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 1f)), Vfx.Metal, 0.018f, 0.2f);
        }

        /// <summary>
        /// The <see cref="BladeChargeCue"/> player shared by both Raikon kits (the cue id is the same in <see cref="RaikonAbilities"/>): the phase look
        /// (<see cref="BladeCharge"/>) once his <see cref="RaikonStorm"/> is attached, the classic red sparks (<see cref="RaikonAbilities.PlayLegacyCharge"/>) otherwise.
        /// Nothing is drawn while the blade is out of his hand or out of sight (<see cref="BladeHidden"/>): the cue still plays (its observers hear it), but
        /// sparks on a sheathed, thrown or vanished blade crackled in his empty hand or in thin air.
        /// </summary>
        public static void PlayBladeCharge(Vector2 pos, in CueArgs a)
        {
            if (BladeHidden(a.owner)) return;
            if (a.owner != null && a.owner.GetComponent<RaikonStorm>() != null) BladeCharge(a.owner);
            else RaikonAbilities.PlayLegacyCharge(pos, a);
        }

        /// <summary>His move holds the blade sheathed or thrown (<see cref="MoveDef.Sheathed"/>) or him out of sight (<see cref="MoveDef.Vanished"/>) on this frame.</summary>
        public static bool BladeHidden(Fighter f) => f != null &&
            (f.Vanished || f.IsAttacking && (f.move.Sheathed(f.moveFrame) || f.move.Vanished(f.moveFrame)) ||
             RaikonAnchors.Now(f) is { } s && RaikonAnchors.InScabbard(s));

        /// <summary>
        /// The storm on his blade, by phase: Pure Samurai's bare steel (<see cref="BladeStatic"/>); Storm Blade's crimson arcs crawling the blade
        /// (<see cref="BladeArc"/>); from the Lightning Ascendant two arcs and a spark shed off the point. Plays through every move (<see cref="ChargeBlades"/>).
        /// </summary>
        public static void BladeCharge(Fighter f)
        {
            if (f == null || BladeHidden(f)) return;
            int phase = PhaseOf(f);
            if (phase <= 0) { BladeStatic(f); return; }
            BladeArc(f, phase >= 2 ? 2 : 1);
            if (phase >= 2 && V != null && f.rig != null)
            {
                Vector2 tip = RaikonAnchors.Blade(f, 1f);
                V.Spark(tip, new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.2f, 1.8f)), Random.value < 0.5f ? Color.white : Vfx.Crimson, 0.026f, 0.26f);
            }
        }

        // ---------------------------------------------------------------------------------------------- body cues
        static void PlayBootStatic(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null || a.owner == null || a.owner.rig == null) return;
            RaikonAnchors.Now(a.owner);
            for (int i = 0; i < 2; i++)
            {
                // the charge gathers where each boot stands: a short arc over it, one crawling off along the deck
                Vector2 boot = RaikonAnchors.Body(a.owner, i == 0 ? B.FootN : B.FootF, pos);
                float side = Random.value < 0.5f ? -1f : 1f;
                var deck = new Vector2(boot.x, a.owner.Pos.y + 0.03f);
                v.Arc(boot + new Vector2(-0.14f * side, 0.12f), boot + new Vector2(0.16f * side, 0.02f), 0.08f, 0.014f);
                v.Arc(deck, deck + new Vector2(side * Random.Range(0.25f, 0.45f), 0.01f), 0.1f, 0.013f);
                v.Spark(deck, new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.6f, 1.8f)), i == 0 ? Color.white : Vfx.Crimson, 0.022f, 0.2f);
            }
        }

        /// <summary>Low Sweep's sparks off the floor where the edge passes: warm metal sparks (phase 1 has no lightning).</summary>
        static void PlayGroundSpark(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null || a.owner == null) return;
            float face = a.owner.facing;
            Vector2 at = a.owner.Sprites != null ? RaikonAnchors.Floor(a.owner, true) + Vector2.up * .03f
                : new Vector2(Tip(a, pos, 0.9f).x, a.owner.Pos.y + 0.03f);
            for (int i = 0; i < 9; i++)
                v.Spark(at + Vector2.right * Random.Range(-0.2f, 0.2f), new Vector2(face * Random.Range(2f, 5.5f), Random.Range(0.3f, 1.8f)), i % 3 == 0 ? Color.white : Vfx.Metal, 0.024f, Random.Range(0.18f, 0.35f));
            v.CelDust(new Vector2(at.x, a.owner.Pos.y), face, 0.8f, 4);
        }

        static void PlayPalmCharge(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            Vector2 palm = Bone(a, B.HandN, pos);
            v.Crackle(palm, 0.16f, 0.16f, 1, Random.value < 0.5f ? Vfx.HotWhite : Vfx.Crimson);
            for (int i = 0; i < 2; i++)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(0.35f, 0.6f);
                v.Spark(palm + off, -off / 0.18f, i == 0 ? Color.white : Vfx.Crimson, 0.025f, 0.18f);
            }
        }

        static void PlayPalmRelease(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            Vector2 palm = RaikonAnchors.Now(a.owner)?.Contact ?? Bone(a, B.HandN, pos);
            float face = a.owner != null ? a.owner.facing : 1f;
            // a cone of force out of the palm and three forks through it. No level streak: that is the eye's
            // (all of it on fight time, so it holds together in the hit-stop and goes together)
            v.CutFlare(palm, new Vector2(face, 0f), 1.1f, blunt: true, unscaled: false);
            v.ForceBow(palm, new Vector2(face, 0f), 0.85f, 0.55f, Vfx.Crimson, 6 / 60f);
            for (int i = -1; i <= 1; i++)
                v.Bolt(palm, palm + KMath.Dir((face > 0f ? 0f : 180f) + i * 24f + Random.Range(-6f, 6f)) * (i == 0 ? 1.35f : 0.95f), i == 0 ? 0.034f : 0.024f, 9 / 60f, Vfx.Crimson, 9, 0.09f, i == 0 ? 2 : 1);
            for (int i = 0; i < 12; i++)
                v.Spark(palm, KMath.Dir(Random.Range(-35f, 35f) + (face > 0f ? 0f : 180f)) * Random.Range(3f, 8f), i % 3 == 0 ? Color.white : Vfx.Crimson, 0.035f, Random.Range(0.25f, 0.45f));
        }

        /// <summary>
        /// One turn of the Tempest Wheel, gone in 5 frames, before the next begins. The drawn sweep goes forward and then backhand, so the second turn runs the other way. By the third the blade is
        /// on its way back to his guard: it only sheds sparks.
        /// </summary>
        static void PlayWheel(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            bool wheel = a.owner != null && a.owner.move == TempestWheel;
            if (wheel && a.owner.moveFrame >= 56)
            {
                for (int i = 0; i < 6; i++)
                    v.Spark(Tip(a, pos, Random.Range(0.6f, 1f)), Random.insideUnitCircle * 2.5f + Vector2.up, i % 3 == 0 ? Color.white : Vfx.Crimson, 0.024f, Random.Range(0.16f, 0.28f));
                return;
            }
            v.WheelArcs(Grip(a, pos), 1.15f, 5 / 60f, wheel && a.owner.moveFrame >= 50 ? -Face(a) : Face(a), next: true);
        }

        static void PlayFootArc(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null || a.owner == null || a.owner.rig == null) return;
            Vector2 knee = Bone(a, B.LegNL, pos), foot = a.owner.Sprites?.Contact ?? Bone(a, B.FootN, pos);
            v.Arc(knee, foot, 0.14f, 0.02f);
            v.Arc(foot, foot + Random.insideUnitCircle * 0.35f, 0.1f, 0.014f);
        }

        /// <summary>Storm Kindling's bolt: from the sky into the raised blade's point, along the blade to the guard, and shards off the point.</summary>
        static void PlayBladeIgnite(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            Vector2 tip = Tip(a, pos, 1f), hilt = Tip(a, pos, 0f);
            Vector2 top = ThunderCloud.StrikeOver(tip.x, tip.y, 1, a.owner, 2.6f, playSfx: !a.muteSound);            // out of the cloud that gathered over the planted blade
            RaikonAbilities.Sfx(tip, a, "boss_raikon_ignite");
            // The raised point is nearly as high as the cloud's base. A bolt squeezed in between was a scribble: it comes from well above him, down onto the point.
            top = new Vector2(Mathf.Lerp(tip.x, top.x, 0.4f), Mathf.Max(top.y, tip.y) + 2.2f);
            v.Bolt(top, tip, 0.06f, 0.42f, Vfx.Crimson, 9, 0.13f, 2);
            v.BackdropFlash(0.16f, 0.45f);
            // it runs on down the blade to the guard, twice, and jumps off the point
            v.Bolt(tip, hilt, 0.034f, 0.34f, Vfx.Crimson, 8, 0.045f, 0);
            v.After(0.1f, () => { if (Vfx.I != null) Vfx.I.Bolt(tip, hilt, 0.026f, 0.3f, Vfx.Crimson, 9, 0.06f, 1); });
            v.CutFlare(tip, tip - hilt, 0.8f, unscaled: false);
            GameFeel.Shake(0.4f);
            GameFeel.Flash(new Color(1f, 0.55f, 0.55f, 0.18f), 0.15f);
        }

        /// <summary>The iaijutsu's long thin slice line across the path he just ran, its dark residue under it.</summary>
        static void PlayIaiSlice(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null || a.owner == null) return;
            float face = a.owner.facing;
            Vector2 end = RaikonAnchors.Point(a.owner, SpritePoint.Chest, a.owner.Pos + new Vector2(face * 0.5f, 1.0f));
            Vector2 start = end - new Vector2(face * (FlashDistance + 0.6f), 0.05f);
            if (a.owner.Sprites != null)
            {
                end = a.owner.Sprites.Weapon(0f);           // to the guard: over his chest it looked like a blade through him
                start.y = end.y - 0.05f;
            }
            if (a.owner.move == FinalOverload)
            {
                start.x = end.x - face * Mathf.Min(12.6f, face > 0f ? end.x - a.owner.StageLeft : a.owner.StageRight - end.x);          // his run is longer than the flash's
                v.OverloadSlice(start, end);
                return;
            }
            v.AirCut(start, end, 0.05f * face, 0.045f, 0.18f, 0.6f);
        }

        static void PlayRelease(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            Vector2 c = Chest(a, pos);
            OverloadBolts(c, a.owner, a.muteSound);
            GameFeel.Flash(new Color(1f, 0.6f, 0.6f, 0.25f), 0.2f);
            GameFeel.Shake(0.55f);
        }

        /// <summary>The finisher's screen feedback: the only white flash frame of the fight, a punch and a shake.</summary>
        static void PlayFinisher(Vector2 pos, in CueArgs a)
        {
            GameFeel.Flash(new Color(1f, 0.95f, 0.95f, 0.45f), 0.12f);
            GameFeel.Punch(0.2f);
            GameFeel.Shake(0.65f);
        }

        // ---------------------------------------------------------------------------------------------- hazard cues
        static void PlayTrailArc(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            float half = a.size.x * 0.5f;
            Vector2 l = pos + new Vector2(-half, 0.9f), r = pos + new Vector2(half, 0.9f);
            v.Bolt(l, r, 0.05f, 0.32f, Vfx.Crimson, Mathf.Clamp(Mathf.RoundToInt(a.size.x / 0.3f), 8, 40), 0.22f, 4);
            for (int i = 0; i < 10; i++)
                v.Spark(Vector2.Lerp(l, r, Random.value), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 2.5f)), i % 2 == 0 ? Color.white : Vfx.Crimson, 0.03f, 0.35f);
            GameFeel.Shake(0.25f);
        }

        static void PlayVerticalBolt(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            float h = a.size.y > 0f ? a.size.y : 4f;
            Vector2 top = ThunderCloud.StrikeOver(pos.x, pos.y, RaikonStorm.PowerOf(a.owner), a.owner, 1.6f, playSfx: !a.muteSound);     // it rises into a cloud that flashes
            v.Bolt(pos, top, 0.045f, 0.3f, Vfx.Crimson, 14, 0.16f, 2);
            v.FloorBurst(pos, a.owner != null ? a.owner.facing : 1f, 0.9f, Vfx.Crimson);
            for (int i = 0; i < 8; i++)
                v.Spark(pos + Vector2.up * Random.Range(0.2f, h * 0.6f), new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(0f, 2f)), i % 2 == 0 ? Color.white : Vfx.Crimson, 0.03f, 0.3f);
            v.Scorch(pos, 0.4f, 0.6f);
        }

        static void PlaySlashDetonate(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            v.OpenCut(pos + new Vector2(-0.6f, 0.35f), pos + new Vector2(0.6f, 1.5f));
            GameFeel.Shake(0.2f);
        }

        /// <summary>Storm Kindling's shockwave: no lightning yet (the bolt is the next beat): the deck splits at the blade's foot, pieces of a wide ring run out along it, stone and dust with them.</summary>
        static void PlayPlantShock(Vector2 pos, in CueArgs a)
        {
            var v = V;
            if (v == null) return;
            if (a.owner?.Sprites != null) pos = RaikonAnchors.Floor(a.owner, true);
            float face = a.owner != null ? a.owner.facing : 1f;
            v.DeckSplit(pos, face, 1.4f, 0.8f);
            v.FloorBurst(pos, face, 1.2f, Vfx.Ash);
            v.BrokenRing(pos, 2.7f, Vfx.Crimson, 0.4f);
            v.BrokenRing(pos, 1.5f, Vfx.Ash, 0.3f);
            v.CelDust(pos, face, 2f, 8);
            v.CelDust(pos, -face, 2f, 8);
            GameFeel.Shake(0.5f);
        }
    }

    /// <summary>
    /// A sky bolt's mark on the floor (Heavens' Verdict, Thunder Procession, Final Overload): it rides the hazard, which follows Kage and then locks, and is gone with it. It only keeps the time: the
    /// drawing is <see cref="Vfx.BoltMark"/>, one draw call for however many there are.
    /// </summary>
    public sealed class RaikonBoltMark : MonoBehaviour
    {
        float _t, _life, _half;
        bool _over;

        public static void Play(Vector2 pos, in CueArgs a)
        {
            if (Vfx.I == null) return;
            // the storm cloud the bolt will fall out of gathers over the mark for the whole telegraph, riding it while it tracks Kage
            ThunderCloud.Gather(pos.x, a.size.x > 0f && a.size.x <= 1f ? 1.7f : 2.4f, Mathf.Max(0.1f, a.seconds), RaikonStorm.PowerOf(a.owner), a.follow, a.owner);
            var go = new GameObject("RaikonBoltMark");
            go.transform.SetParent(a.follow != null ? a.follow : Vfx.I.transform, false);
            if (a.follow == null) go.transform.position = pos;
            var m = go.AddComponent<RaikonBoltMark>();
            m._life = Mathf.Max(0.1f, a.seconds);
            m._half = a.size.x > 0f ? a.size.x * 0.5f : 0.6f;
            Vfx.I.BoltMark(m.Where);
        }

        bool Where(out Vector2 at, out float half, out float u)
        {
            (at, half, u) = (default, _half, Mathf.Clamp01(_t / _life));
            if (_over || this == null) return false;
            at = transform.position;
            return true;
        }

        void Update() => Draw(Time.deltaTime);

        void Draw(float dt)
        {
            _t += dt;
            if (_t < _life && Vfx.I != null) return;
            _over = true;
            MeshKit.DestroySafe(gameObject);
        }
    }
}
