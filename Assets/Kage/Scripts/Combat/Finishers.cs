using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>Which knockout a beaten foe gets (<see cref="Finishers.TierOf"/>).</summary>
    public enum FinisherTier { None, MiniBoss, SubBoss }

    /// <summary>What Kage holds for a sub-boss's finisher (<see cref="Finishers.WeaponOf"/>): Bare includes weapons without a finisher of their own.</summary>
    public enum FinisherWeapon { Bare, Katana, Spear, Yari, Hammer, Chain }

    /// <summary>
    /// How a foe held by a finisher takes one of its blows (Fighter.Finisher.cs). It stays held through every one of them: only the knock-out
    /// lets it go.
    /// </summary>
    public enum FinisherReaction
    {
        /// <summary>It reels on its feet (HitRecoil).</summary>
        Stagger,
        /// <summary>Popped upright, its heels off the deck for a moment.</summary>
        PopUp,
        /// <summary>Driven down onto one knee (Kneel).</summary>
        Kneel,
        /// <summary>Knocked flat onto its back (the end of Death).</summary>
        Down,
        /// <summary>It struggles back up onto its feet (GetUp): a beat, not a blow.</summary>
        Rise,
    }

    /// <summary>The effects and sounds a blow or a beat of a finisher sets off, on top of every blow's flash, sparks and hit-stop.</summary>
    [System.Flags]
    public enum FinisherCue
    {
        None = 0,
        /// <summary>A foot slammed into the deck: a dust burst, cracks and a shock ring at his lead foot.</summary>
        Stomp = 1 << 0,
        /// <summary>Sparks scraped off the deck where the weapon's head passes.</summary>
        GroundSparks = 1 << 1,
        /// <summary>A heavy stroke of black ink with a white edge along the blow (his drawn ink paints it on a sprite set).</summary>
        InkSmear = 1 << 2,
        /// <summary>A crimson slash line across the foe.</summary>
        SlashLine = 1 << 3,
        /// <summary>The chain snaps taut on the foe: a metallic clink and a spark burst.</summary>
        ChainYank = 1 << 4,
        /// <summary>The hammer meets the deck: Iwakudaki's quake (cracks, rock, a gold shock ring).</summary>
        EarthShatter = 1 << 5,
        /// <summary>A crater: the biggest quake, a wide shock ring and thrown rock.</summary>
        Crater = 1 << 6,
        /// <summary>A curling trail of wind and dust behind a flourish.</summary>
        WindTrail = 1 << 7,
        /// <summary>Dust at his feet: a plant, a push off, a step.</summary>
        Dust = 1 << 8,
        /// <summary>A breath of slow motion.</summary>
        SlowMo = 1 << 9,
        /// <summary>A swing's whoosh.</summary>
        Whoosh = 1 << 10,
        /// <summary>He leaves the deck: dust and the jump's sound.</summary>
        Leap = 1 << 11,
        /// <summary>He comes down hard: a dust ring and a heavy landing.</summary>
        Land = 1 << 12,
        /// <summary>A white and gold burst, a dust ring and the camera punching in: the knock-out's.</summary>
        ImpactBurst = 1 << 13,
        /// <summary>Sparks and spray off a wide stroke.</summary>
        Sparks = 1 << 14,
        /// <summary>The deck torn open as his weapon comes out of it: earth and stones thrown up.</summary>
        Debris = 1 << 15,
        /// <summary>A cut made a breath ago opens as the blade clicks home: crimson lines across the foe, and the ring of the guard on the scabbard.</summary>
        Severed = 1 << 16,
    }

    /// <summary>One blow of a finisher beyond its frame: how the held foe takes it, what it sets off, and how far it shoves the foe.</summary>
    public struct FinisherBlow
    {
        public FinisherReaction reaction;
        public FinisherCue cues;
        /// <summary>Metres the foe slides away from Kage, over <see cref="Finishers.ShoveFrames"/>; negative pulls it in.</summary>
        public float push;
        /// <summary>It lands with a boot or a knee: that sound and those sparks, in a weapon's finisher too.</summary>
        public bool kick;
        /// <summary>It lands with a fist: the same, for a fist.</summary>
        public bool fist;
        /// <summary>Frames of hit-stop; the knock-out has its own (<see cref="FinisherDef.knockOutHitstop"/>).</summary>
        public int hitstop;

        public FinisherBlow(FinisherReaction reaction, FinisherCue cues = FinisherCue.None, float push = 0f, bool kick = false, int hitstop = 6, bool fist = false)
        {
            this.fist = fist;
            this.reaction = reaction;
            this.cues = cues;
            this.push = push;
            this.kick = kick;
            this.hitstop = hitstop;
        }
    }

    /// <summary>A frame of a finisher that is no blow: effects (a plant's dust, a leap, the apex's slow motion) and, for a Rise, the foe getting up.</summary>
    public struct FinisherBeat
    {
        public int frame;
        public FinisherCue cues;
        public bool rise;

        public FinisherBeat(int frame, FinisherCue cues, bool rise = false)
        {
            this.frame = frame;
            this.cues = cues;
            this.rise = rise;
        }
    }

    /// <summary>
    /// A key of where Kage stands in a finisher. On the deck, <see cref="gap"/> is all it gives: metres from the foe's feet to his. In the air (a
    /// key of <see cref="FinisherDef.arc"/>) <see cref="up"/> is how far his feet are off the deck, and the gap may go below 0: past the foe.
    /// </summary>
    public struct FinisherSpot
    {
        public int frame;
        public float gap, up;
        public Ease ease;

        public FinisherSpot(int frame, float gap, float up = 0f, Ease ease = Ease.InOutQuad)
        {
            this.frame = frame;
            this.gap = gap;
            this.up = up;
            this.ease = ease;
        }
    }

    /// <summary>
    /// A finisher that stands his weapon upright in the deck and fights from it (<see cref="SpriteClips.FinisherYariPillar"/>). He keeps to the
    /// place where it went in, whatever becomes of the foe: his fist stays on the shaft while he whirls round it, and he comes down where he can
    /// take hold of it again. While his hands are off it the game draws it, standing (<see cref="FinisherProp.Stand"/>).
    /// </summary>
    public sealed class FinisherPillar
    {
        /// <summary>
        /// Move frames, in order: the point goes into the deck, his hands leave it (the weapon is out of them in his drawing), the last his fist
        /// holds the shaft in the air, his hands are on it again, and it comes out.
        /// </summary>
        public int stand, letGo, hold, grab, pull;
        /// <summary>His flight from <see cref="letGo"/> on, held past its ends. A gap here is metres from the shaft back to his feet, away from the foe.</summary>
        public FinisherSpot[] flight;
        /// <summary>The same on his skeleton, whose feet hang below a level body where a drawing stands on its lowest part.</summary>
        public FinisherSpot[] rigFlight;
    }

    /// <summary>
    /// One of Kage's knockout finishers, built for the set he is drawn from (<see cref="Finishers.For"/>). Its move has no hit windows: the
    /// foe is pinned (<see cref="Fighter.Pinned"/>) and Kage's frames land each blow on it (<see cref="Fighter.FinisherStep"/>), so nothing can whiff.
    /// </summary>
    public sealed class FinisherDef
    {
        public string id;
        public FinisherTier tier;
        /// <summary>The move Kage plays. Its id is the clip's, so his set draws it.</summary>
        public MoveDef move;
        /// <summary>Move frames each blow lands on, in order. The last of them, or <see cref="knockOut"/>, ends it.</summary>
        public int[] blows;
        /// <summary>The move frame the foe is knocked out on: the last blow, or after a pause (the blade cut's follow-through).</summary>
        public int knockOut;
        /// <summary>The knock-out's push, metres a second: x away from Kage, y up.</summary>
        public Vector2 launch;
        /// <summary>It is let go of with next to no push: the foe does not fly but goes over where it stands (<see cref="SpriteClips.KnockOutLoser"/>).</summary>
        public bool Fells => !impale && launch.sqrMagnitude is > .01f and < 4f;
        /// <summary>Metres from Kage's feet to the foe's where the first blow lands.</summary>
        public float reach;
        /// <summary>How fast he closes a gap to the foe in it, metres a second.</summary>
        public float dash = Finishers.DashSpeed;
        /// <summary>A cut of the blade rather than a fist or a boot: the sparks and sounds of a sword.</summary>
        public bool blade;
        /// <summary>A kick, for the sound of the blows.</summary>
        public bool kick;

        /// <summary>Each blow's reaction, effects and shove, one per <see cref="blows"/>; null: every blow staggers.</summary>
        public FinisherBlow[] blowFx;
        /// <summary>Frames that are no blow but set something off, in order.</summary>
        public FinisherBeat[] beats = System.Array.Empty<FinisherBeat>();
        /// <summary>Where he stands on the deck through it, in order; empty: the first blow's <see cref="reach"/> all the way.</summary>
        public FinisherSpot[] gaps = System.Array.Empty<FinisherSpot>();
        /// <summary>
        /// His flight, in order: from its first key to its last the finisher carries him along it (a pole vault, a leap, a vault over the foe),
        /// and no gravity, ground or travel of the drawing moves him. Empty: he stays on the deck.
        /// </summary>
        public FinisherSpot[] arc = System.Array.Empty<FinisherSpot>();
        /// <summary>He stands his weapon in the deck and fights from it; null: he never does.</summary>
        public FinisherPillar pillar;
        /// <summary>The knock-out drives his weapon through the foe into the deck: no launch, the weapon left planted in it (<see cref="FinisherProp"/>).</summary>
        public bool impale;
        /// <summary>Frames of hit-stop on the knock-out (a blow's are 6).</summary>
        public int knockOutHitstop = 9;
        /// <summary>From this move frame to the end his weapon is out of his hands (left in the foe); -1: never.</summary>
        public int emptyFrom = -1;
        /// <summary>The weapon's sound and look: its own blows' keys and sparks.</summary>
        public FinisherWeapon weapon;

        // ---- a chained execution (ChainExecutions, Fighter.ChainExecution.cs): its marks, in move frames at 60 a second. -1 in every other finisher
        /// <summary>He is carried to the victim from the first to the last of these, and is at <see cref="syncGap"/> on the last.</summary>
        public int warpStart = -1, warpEnd = -1;
        /// <summary>The frame that commits the kill: the last blow, and the knock-out.</summary>
        public int lethalFrame = -1;
        /// <summary>An attack button from the first to the last of these asks for the next link.</summary>
        public int chainInputFrom = -1, chainInputTo = -1;
        /// <summary>The first frame the next link may start on: what is left after it is recovery, and skipped.</summary>
        public int chainTransitionFrame = -1;
        /// <summary>Before the kill he may break off from the first to the last of these, and after the lethal frame until the end (<see cref="CanCancelAt"/>).</summary>
        public int cancelFrom = -1, cancelTo = -1;
        /// <summary>Metres from his feet to the victim's at the end of the warp.</summary>
        public float syncGap;
        /// <summary>He goes through the victim, along <see cref="gaps"/>: below 0 he is past it. Otherwise he keeps his feet where the drawing plants them.</summary>
        public bool crosses;
        /// <summary>The weapon family it is a kill of (<see cref="WeaponFamilies"/>), and its place in the chain, from 1.</summary>
        public string family;
        public int link;
        /// <summary>Frames the warp was given beyond the drawing's own, for a victim further off.</summary>
        public int warpExtra;
        /// <summary>The drawing it plays, and the world size of a unit of it; null on the skeleton.</summary>
        public SpriteClip drawing;
        internal float scale = 1f;
        /// <summary>The furthest it lets a lunge carry him from the end of the warp, so that he never stands in the victim.</summary>
        internal float furthestStep;
        /// <summary>Each blow as a stroke of the weapon, for its sounds and effects only: nothing is hit with them.</summary>
        public HitWindow[] strokes;

        /// <summary>It is a chained execution.</summary>
        public bool Chained => lethalFrame >= 0;
        /// <summary>He may guard or dodge out of it on this frame, whatever threatens him: on the way in, and once the kill is made.</summary>
        public bool CanCancelAt(int frame) => Chained && (frame > lethalFrame || frame >= cancelFrom && frame <= cancelTo);

        /// <summary>
        /// Metres his feet have gone forward since the warp ended, by the steps of the drawing itself: carried by them his planted foot stays where it is.
        /// </summary>
        public float StepAt(float frame) => drawing == null || frame <= warpEnd ? 0f
            : Mathf.Min((TravelAt(drawing, drawing.Exposure(move, frame)) - TravelAt(drawing, drawing.Exposure(move, warpEnd))) * scale, Mathf.Max(0f, furthestStep));

        /// <summary>The travel of a drawing at a time counted in exposures, from one of its pictures to the next.</summary>
        internal static float TravelAt(SpriteClip clip, float exposure)
        {
            if (clip.travel is not { Length: > 0 } way) return 0f;
            int slot = clip.Slot(exposure), k = Mathf.Clamp((int)exposure, 0, clip.frameCount - 1);
            if (clip.starts == null || clip.starts.Length <= clip.frameCount) return way[slot];
            float into = clip.starts[k] + (exposure - k) * (clip.starts[k + 1] - clip.starts[k]) - slot;
            return Mathf.Lerp(way[slot], way[Mathf.Min(slot + 1, way.Length - 1)], Mathf.Clamp01(into));
        }

        /// <summary>The reaction and effects of blow <paramref name="i"/>.</summary>
        public FinisherBlow Blow(int i) => blowFx != null && i >= 0 && i < blowFx.Length ? blowFx[i] : new FinisherBlow(FinisherReaction.Stagger);

        /// <summary>True from the first key of the arc to its last.</summary>
        public bool Flying(float frame) => arc.Length > 1 && frame >= arc[0].frame && frame <= arc[^1].frame;

        /// <summary>The highest his feet go, metres (0 with no arc).</summary>
        public float Apex
        {
            get
            {
                float most = 0f;
                foreach (var k in arc) most = Mathf.Max(most, k.up);
                return most;
            }
        }

        /// <summary>The gap and height at a (fractional) move frame along <paramref name="keys"/>, eased from one key to the next; held past the ends.</summary>
        public static FinisherSpot At(FinisherSpot[] keys, float frame)
        {
            if (keys == null || keys.Length == 0) return default;
            if (frame <= keys[0].frame) return keys[0];
            for (int i = 1; i < keys.Length; i++)
            {
                if (frame > keys[i].frame) continue;
                var a = keys[i - 1];
                var b = keys[i];
                float u = KMath.Apply(b.ease, Mathf.InverseLerp(a.frame, b.frame, frame));
                return new FinisherSpot((int)frame, Mathf.LerpUnclamped(a.gap, b.gap, u), Mathf.LerpUnclamped(a.up, b.up, u), b.ease);
            }
            return keys[^1];
        }
    }

    /// <summary>
    /// Kage's knockout finishers (Tools/kage_combat/README.md, "Kage's knockout finishers"). Once a mini-boss (<see cref="TierOf"/>) or a sub-boss is
    /// down to <see cref="LowHealth"/> of its health, the next attack Kage starts on it in his reach is one of the drawn finishers instead; a blow
    /// that takes its last health some other way starts one too. The foe is held on its feet, he dashes in through the wind-up, each blow takes a
    /// share of what is left, the last knocks it out, and a sprite foe falls with <see cref="SpriteClips.KnockOutLoser"/>.
    /// The owner wants a mix of fists and kicks at the checkpoints, whatever he holds. A sub-boss gets his
    /// weapon's own finisher if he has one. Otherwise it gets one of the <see cref="Quick"/> ones: until 2026-12-29 it was a mini-boss's, three seconds of it, and the owner said
    /// "very slow, does not feel like a finisher".
    /// </summary>
    public static partial class Finishers
    {
        /// <summary>Off: every foe is knocked out at once, as before the finishers.</summary>
        public static bool Enabled = true;
        /// <summary>
        /// A headless fight (EditMode tests, simulations: <see cref="FightClock.Manual"/>) knocks out at once unless this is set, so the fights those
        /// tests replay end on the blow that ends them.
        /// </summary>
        public static bool InHeadless;
        /// <summary>
        /// A mini-boss or a sub-boss with this share of its health or less is nearly beaten: the next attack Kage starts on it within
        /// <see cref="Reach"/> is the finisher.
        /// </summary>
        public static float LowHealth = .03f;
        /// <summary>Metres from Kage to a nearly beaten foe for his attack to become the finisher.</summary>
        public const float Reach = 3.2f;
        /// <summary>A foe further than this from Kage when a blow takes its last health (a kunai from across the stage) is knocked out at once.</summary>
        public const float MaxDistance = 6f;
        /// <summary>The share of health left on the bar of a foe held after a blow took the last of it, until the knock-out.</summary>
        public const float Sliver = .005f;
        /// <summary>How fast Kage closes in on the foe through the wind-up, metres a second.</summary>
        public const float DashSpeed = 12f;
        /// <summary>The same in a sub-boss's quick finishers: 3.2 m (<see cref="Reach"/>) are gone in the 12 frames before the first blow.</summary>
        public const float QuickDash = 20f;
        /// <summary>Frames a shove (<see cref="FinisherBlow.push"/>) takes to carry the foe its distance.</summary>
        public const int ShoveFrames = 10;
        /// <summary>How far past the striking fist, boot or blade tip the foe's feet stand.</summary>
        const float Body = .22f;

        /// <summary>
        /// A sub-boss by the JS enemy type; a mini-boss: an elite foe (armour or a shield) or one of the Hollow mini-bosses (the Shade, the Flicker, the
        /// Husk, the Mimic, the Ward), not the tutorial's Hollow. The Chainthrower is one too, though he wears no armour: he is the mini-boss of Checkpoint Row, and until 2026-12-29
        /// he counted as a footman here, so nobody on that road was ever finished. Every other foe, the bosses and Kage get none.
        /// </summary>
        public static FinisherTier TierOf(Fighter foe)
        {
            if (foe == null || foe.isPlayer) return FinisherTier.None;
            switch (foe.Tier)
            {
                case CombatTier.Sub: return FinisherTier.SubBoss;
                case CombatTier.Elite: return FinisherTier.MiniBoss;
                case CombatTier.Regular:
                    string id = foe.CharacterId ?? "";
                    return id == OrderChainthrower.Id || (id.StartsWith("hollow_") && id != "hollow_tutorial") ? FinisherTier.MiniBoss : FinisherTier.None;
                default: return FinisherTier.None;
            }
        }

        /// <summary>
        /// The nearly beaten foe Kage's next attack finishes: a mini-boss or a sub-boss with <see cref="LowHealth"/> or less, within
        /// <see cref="Reach"/>, on its feet or in the air but not down, thrown or already knocked out. His current opponent first, then the nearest.
        /// </summary>
        public static Fighter Target(Fighter kage)
        {
            Fighter best = null;
            float nearest = float.MaxValue;
            foreach (var foe in kage.Targets)
            {
                if (!NearlyBeaten(foe) || !kage.SameFloor(foe)) continue;
                float d = Mathf.Abs(foe.Pos.x - kage.Pos.x);
                if (d > Reach) continue;
                if (foe == kage.opponent) return foe;
                if (d < nearest) { nearest = d; best = foe; }
            }
            return best;
        }

        /// <summary>True for a mini-boss, a sub-boss or a foe a chain takes with a little health left, that a finisher could hold now. Never a brother in the spar (<see cref="Fighter.yields"/>).</summary>
        public static bool NearlyBeaten(Fighter foe) =>
            foe != null && (TierOf(foe) != FinisherTier.None || ChainExecutions.Takes(foe)) && !foe.yields && !foe.Pinned && foe.health > 0f && foe.maxHealth > 0f &&
            foe.health <= foe.maxHealth * LowHealth &&
            foe.state is not (FState.KO or FState.Thrown or FState.Down or FState.Intro or FState.Victory or FState.Ultimate);

        /// <summary>His finisher on a sub-boss with this weapon ends with it driven through the foe and left there (<see cref="FinisherDef.impale"/>).</summary>
        public static bool LeavesWeapon(string weaponId) => weaponId != null && WeaponOf(weaponId, WeaponFamilies.FamilyIdOf(weaponId)) is var held &&
            held is FinisherWeapon.Spear or FinisherWeapon.Yari;

        /// <summary>A finisher id.</summary>
        public static bool IsFinisher(string id) => id != null && Specs.ContainsKey(id);

        public const string BreakingWave = "FinisherBreakingWave", RisingReed = "FinisherRisingReed",
            IronGate = "FinisherIronGate", TurningSky = "FinisherTurningSky";

        /// <summary>A sub-boss's, when his weapon has none of its own: four or five blows, each closer on the last, and he is down inside a second and a half.</summary>
        public const string Thunderclap = "FinisherThunderclap", Hailfall = "FinisherHailfall", BrokenGate = "FinisherBrokenGate";

        static readonly string[] Mixed = { BreakingWave, RisingReed, IronGate, TurningSky };
        static readonly string[] Quick = { Thunderclap, Hailfall, BrokenGate };
        /// <summary>Hands and feet, cut together from the unarmed drawings with his weapon put away: a mini-boss's or a sub-boss's.</summary>
        public static bool IsMixed(string id) => System.Array.IndexOf(Mixed, id) >= 0 || IsQuick(id);
        public static bool IsQuick(string id) => System.Array.IndexOf(Quick, id) >= 0;

        /// <summary>
        /// Try the weapon's own drawing first. With none, draw once from the available finishers of hand and foot for this
        /// tier, taking the previous one out of the draw. A partial set with just that one can still play it. A sub-boss's set
        /// without a quick one falls back on the mini-bosses'.
        /// </summary>
        public static FinisherDef For(Fighter kage, Fighter foe)
        {
            var tier = TierOf(foe);
            if (kage == null || (tier == FinisherTier.None && !ChainExecutions.Takes(foe))) return null;
            // with another foe about, a mini-boss or a footman dies by the weapon in his hands and the next with it (ChainExecutions.cs)
            if (tier != FinisherTier.SubBoss && ChainExecutions.Opens(kage, foe) && ChainExecutions.For(kage, foe, 1) is { } execution) return execution;
            if (tier == FinisherTier.None) return null;         // a footman with nobody beside him falls at once
            foreach (string id in Order(tier, WeaponOf(kage)))
                if (!IsMixed(id) && Drawn(kage, id)) return Build(id, tier, kage);

            var choices = new List<string>(Mixed.Length);
            if (tier == FinisherTier.SubBoss) foreach (string id in Quick) if (Drawn(kage, id)) choices.Add(id);
            if (choices.Count == 0) foreach (string id in Mixed) if (Drawn(kage, id)) choices.Add(id);
            if (choices.Count == 0) return null;
            if (choices.Count > 1) choices.Remove(kage.LastMixedFinisher);
            int pick = kage.ctx?.Random.Stream("finisher/" + kage.FighterId).Range(0, choices.Count) ?? 0;
            return Build(choices[pick], tier, kage);
        }

        /// <summary>Weapon choices in order, followed by the pool. The blow that triggered the finish no longer chooses it.</summary>
        public static string[] Order(FinisherTier tier, FinisherWeapon weapon)
        {
            if (tier == FinisherTier.None) return System.Array.Empty<string>();
            var ids = new List<string>();
            if (tier == FinisherTier.SubBoss)
            {
                switch (weapon)
                {
                    case FinisherWeapon.Katana: ids.Add(SpriteClips.FinisherBladeCut); break;
                    case FinisherWeapon.Yari: ids.Add(SpriteClips.FinisherYariPillar); goto case FinisherWeapon.Spear;
                    case FinisherWeapon.Spear: ids.Add(SpriteClips.FinisherSpearImpale); break;
                    case FinisherWeapon.Hammer: ids.Add(SpriteClips.FinisherHammerShatter); break;
                    case FinisherWeapon.Chain: ids.Add(SpriteClips.FinisherChainExecution); break;
                }
            }
            ids.AddRange(tier == FinisherTier.SubBoss ? Quick : Mixed);
            return ids.ToArray();
        }

        /// <summary>The weapon whole in Kage's hands, as his finishers see it. A broken one, or one left in a foe, leaves him his fists.</summary>
        public static FinisherWeapon WeaponOf(Fighter kage) =>
            kage == null || kage.SwordBroken || kage.WeaponLeft ? FinisherWeapon.Bare : WeaponOf(kage.WeaponId, kage.Family?.id);

        /// <summary>
        /// The weapon <paramref name="weaponId"/> of the family <paramref name="familyId"/>: a katana; a yari (the golden one the game names Yari, and Shiden's); any other spear
        /// (the spear family: Mizuchi, every weapon whose JS base is Mizuchi); a hammer (Iwakudaki or a weapon based on it, though it fights in the cleaver family, as Onikiri
        /// does, which is no hammer); the chain sickle's family; else the fists.
        /// </summary>
        public static FinisherWeapon WeaponOf(string weaponId, string familyId)
        {
            if (GameRules.PhaseOf(weaponId) == WeaponPhase.Second) return FinisherWeapon.Bare;       // none has a finisher of its own: hands and feet, as with the twin blades
            string root = weaponId != null ? JsTables.Weapon(weaponId)?.Base : null;
            if (weaponId == "iwakudaki" || root == "iwakudaki") return FinisherWeapon.Hammer;
            if (weaponId is "nichirin" or "vanguard_yari") return FinisherWeapon.Yari;
            return familyId switch
            {
                WeaponFamilies.Katana => FinisherWeapon.Katana,
                WeaponFamilies.Spear => FinisherWeapon.Spear,
                WeaponFamilies.Chain => FinisherWeapon.Chain,
                _ => weaponId == "mizuchi" || root == "mizuchi" ? FinisherWeapon.Spear
                    : weaponId == "yamigama" || root == "yamigama" ? FinisherWeapon.Chain : FinisherWeapon.Bare,
            };
        }

        /// <summary>True for a window that lands with a foot, a shin or a knee.</summary>
        public static bool Kicks(HitWindow w)
        {
            if (w?.points == null) return false;
            foreach (var p in w.points)
                if (p is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN) return true;
            return false;
        }

        /// <summary>True for a move whose first blow is a kick.</summary>
        public static bool Kicks(MoveDef m) => m != null && m.hits.Count > 0 && Kicks(m.hits[0]);

        /// <summary>Kage drawn from the skeleton shows any of them; a sprite set only those it has.</summary>
        internal static bool Drawn(Fighter kage, string id) => kage.Sprites == null || kage.Sprites.Set.Clips.ContainsKey(id);

        // ---------------------------------------------------------------- the finishers

        /// <summary>What each finisher is when no drawing times it (Kage on his skeleton): the same exposures at 15 a second.</summary>
        sealed class Spec
        {
            public int total, knockOut;
            public int[] blows;
            public int pause;                           // exposures between the last blow and the knock-out
            public Vector2 launch;
            public float reach, dash = DashSpeed;
            public bool blade, kick, impale;
            public int knockOutHitstop = 9, emptyFrom = -1;
            public FinisherWeapon weapon;
            public FinisherBlow[] blowFx;
            public FinisherBeat[] beats = System.Array.Empty<FinisherBeat>();
            public FinisherSpot[] gaps = System.Array.Empty<FinisherSpot>(), arc = System.Array.Empty<FinisherSpot>();
            public FinisherPillar pillar;
            /// <summary>A chained execution's weapon family, its strokes, and whether he goes through the victim (Finishers.Chain.cs). Null for every other finisher.</summary>
            public string family;
            public HitWindow[] strokes;
            public bool crosses;
            /// <summary>The skeleton's keys, from the weapon family's own moves and poses of its own (<see cref="FinisherRigs"/>).</summary>
            public System.Func<FinisherRigs.Parts> rig;
            public string display;
        }

        internal enum Technique { Jab, Cross, Palm, Uppercut, Sweep, Knee, Roundhouse, Heel }

        /// <summary>
        /// One row per strike in SpriteSplices.Kage.cs. The gap follows the leading hand, knee or boot in that
        /// drawing. In particular the knee passes close to his chest and the next kick needs room to unfold.
        /// </summary>
        static Spec Sequence(string name, int total, Vector2 launch, (int frame, Technique kind, float gap, float push)[] hits,
            FinisherBeat[] beats, FinisherSpot[] arc = null, int lastStop = 14, float dash = DashSpeed)
        {
            int[] frames = System.Array.ConvertAll(hits, h => h.frame);
            var techniques = System.Array.ConvertAll(hits, h => h.kind);
            var blows = new FinisherBlow[hits.Length];
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                bool leg = h.kind is Technique.Sweep or Technique.Knee or Technique.Roundhouse or Technique.Heel;
                var reaction = h.kind switch
                {
                    Technique.Sweep or Technique.Palm => FinisherReaction.Kneel,
                    Technique.Knee => FinisherReaction.PopUp,
                    _ => FinisherReaction.Stagger,
                };
                var cue = h.kind switch
                {
                    Technique.Sweep => FinisherCue.Dust,
                    Technique.Knee or Technique.Roundhouse or Technique.Palm => FinisherCue.Sparks,
                    _ => FinisherCue.None,
                };
                bool last = i == hits.Length - 1;
                if (last) cue |= FinisherCue.Sparks | FinisherCue.ImpactBurst | FinisherCue.InkSmear;
                blows[i] = new FinisherBlow(reaction, cue, h.push, kick: leg, hitstop: last ? lastStop : 3 + i, fist: !leg);
            }
            return new Spec
            {
                display = name, total = total, blows = frames, knockOut = frames[^1], knockOutHitstop = blows[^1].hitstop,
                launch = launch, reach = hits[0].gap, dash = dash, blowFx = blows, beats = beats, arc = arc ?? System.Array.Empty<FinisherSpot>(),
                gaps = System.Array.ConvertAll(hits, h => new FinisherSpot(h.frame, h.gap)),
                rig = () => FinisherRigs.Mixed(frames, techniques),
            };
        }

        static readonly Dictionary<string, Spec> Specs = new()
        {
            // The cross makes room for the sweep. Off the planted leg, over the top and down through the guard.
            [BreakingWave] = Sequence("Breaking Wave", 172, new Vector2(6.8f, 4.2f), new[]
            {
                (16, Technique.Jab, .82f, .06f), (36, Technique.Cross, .76f, .28f),
                (56, Technique.Sweep, 1.02f, 0f), (80, Technique.Knee, .52f, .16f),
                (104, Technique.Roundhouse, 1.05f, .2f), (140, Technique.Heel, .86f, 0f),
            }, new[]
            {
                new FinisherBeat(48, FinisherCue.Whoosh), new FinisherBeat(96, FinisherCue.Whoosh | FinisherCue.Dust),
                new FinisherBeat(122, FinisherCue.Leap), new FinisherBeat(130, FinisherCue.SlowMo | FinisherCue.Whoosh),
                new FinisherBeat(155, FinisherCue.Land),
            }, new[]
            {
                new FinisherSpot(120, 1.22f), new FinisherSpot(124, 1.15f, .12f, Ease.InQuad),
                new FinisherSpot(132, .98f, .55f, Ease.OutQuad), new FinisherSpot(140, .86f, .3f, Ease.InQuad),
                new FinisherSpot(155, .98f),
            }),
            // Sweep first, stand him up on the knee, then four short punches before the rising fist.
            [RisingReed] = Sequence("Rising Reed", 200, new Vector2(2.4f, 6f), new[]
            {
                (16, Technique.Sweep, 1.02f, 0f), (40, Technique.Knee, .52f, .22f),
                (68, Technique.Jab, .82f, .05f), (88, Technique.Cross, .76f, .06f),
                (108, Technique.Jab, .78f, .06f), (128, Technique.Cross, .76f, .08f),
                (156, Technique.Uppercut, .59f, 0f),
            }, new[]
            {
                new FinisherBeat(8, FinisherCue.Whoosh), new FinisherBeat(34, FinisherCue.Whoosh),
                new FinisherBeat(55, FinisherCue.Dust), new FinisherBeat(146, FinisherCue.SlowMo | FinisherCue.Whoosh),
            }),
            // Trap the guard, three punches, then sweep and drive the knee up. Step into the rear cross as he comes down.
            [IronGate] = Sequence("Iron Gate", 192, new Vector2(5.8f, 2.6f), new[]
            {
                (40, Technique.Jab, .82f, .05f), (60, Technique.Cross, .76f, .06f),
                (80, Technique.Jab, .78f, .25f), (100, Technique.Sweep, 1.02f, 0f),
                (124, Technique.Knee, .52f, .24f), (160, Technique.Cross, .81f, 0f),
            }, new[]
            {
                new FinisherBeat(8, FinisherCue.Dust), new FinisherBeat(92, FinisherCue.Whoosh),
                new FinisherBeat(118, FinisherCue.Whoosh), new FinisherBeat(150, FinisherCue.SlowMo | FinisherCue.Whoosh),
            }),
            // The double palm turns into a pull down onto the knee. Switch feet as he pops up.
            [TurningSky] = Sequence("Turning Sky", 188, new Vector2(5.2f, 4.8f), new[]
            {
                (24, Technique.Cross, .81f, .1f), (60, Technique.Jab, .78f, .05f),
                (80, Technique.Cross, .76f, 0f), (92, Technique.Palm, .77f, -.12f),
                (136, Technique.Knee, .52f, .32f), (160, Technique.Roundhouse, 1.05f, 0f),
            }, new[]
            {
                new FinisherBeat(16, FinisherCue.Whoosh), new FinisherBeat(115, FinisherCue.Dust),
                new FinisherBeat(130, FinisherCue.Whoosh), new FinisherBeat(151, FinisherCue.SlowMo | FinisherCue.Whoosh),
            }),
            // A sub-boss's three (the owner, 2026-12-29: "should be changed to fast paced, it is very slow, does not feel like a finisher"). He is on the foe with a dash and the first
            // blow after 12 frames, every one of the next comes sooner or lands harder, then one breath and the last throws it across the deck. The knock-out is on frame 64, 60
            // and 56: with the hit-stops and the breath about a second and a half after the press. The speed is in the cuts (SpriteSplices.Finishers.cs), not in fewer drawings.
            // Straight left, the knee off it, the same leg on up into the roundhouse, round with it and the heel out of the air.
            [Thunderclap] = Sequence("Thunderclap", 96, new Vector2(9f, 4.4f), new[]
            {
                (12, Technique.Jab, .82f, 0f), (28, Technique.Knee, .54f, .2f),
                (40, Technique.Roundhouse, 1.02f, .12f), (64, Technique.Heel, .86f, 0f),
            }, new[]
            {
                new FinisherBeat(2, FinisherCue.Dust), new FinisherBeat(24, FinisherCue.Whoosh), new FinisherBeat(36, FinisherCue.Whoosh),
                new FinisherBeat(48, FinisherCue.Leap), new FinisherBeat(55, FinisherCue.SlowMo | FinisherCue.Whoosh), new FinisherBeat(76, FinisherCue.Land),
            }, new[]
            {
                new FinisherSpot(46, 1.18f), new FinisherSpot(49, 1.12f, .12f, Ease.InQuad), new FinisherSpot(56, .98f, .5f, Ease.OutQuad),
                new FinisherSpot(64, .86f, .28f, Ease.InQuad), new FinisherSpot(76, .98f),
            }, lastStop: 10, dash: QuickDash),
            // Four straight punches, the last three eight frames apart, down into his heels and the fist up through the chin.
            [Hailfall] = Sequence("Hailfall", 92, new Vector2(5.6f, 6f), new[]
            {
                (12, Technique.Jab, .82f, .04f), (24, Technique.Cross, .76f, .04f), (32, Technique.Jab, .78f, .04f),
                (40, Technique.Cross, .76f, .1f), (60, Technique.Uppercut, .59f, 0f),
            }, new[]
            {
                new FinisherBeat(2, FinisherCue.Dust), new FinisherBeat(20, FinisherCue.Whoosh), new FinisherBeat(46, FinisherCue.Dust),
                new FinisherBeat(51, FinisherCue.SlowMo | FinisherCue.Whoosh),
            }, lastStop: 10, dash: QuickDash),
            // His legs from under it, the knee that stands it up again, a straight left to hold it there and the whole of him behind the right.
            [BrokenGate] = Sequence("Broken Gate", 88, new Vector2(9.5f, 3.4f), new[]
            {
                (12, Technique.Sweep, 1.02f, 0f), (28, Technique.Knee, .52f, .22f),
                (40, Technique.Jab, .8f, .04f), (56, Technique.Cross, .81f, 0f),
            }, new[]
            {
                new FinisherBeat(4, FinisherCue.Dust | FinisherCue.Whoosh), new FinisherBeat(24, FinisherCue.Whoosh),
                new FinisherBeat(47, FinisherCue.SlowMo | FinisherCue.Whoosh),
            }, lastStop: 10, dash: QuickDash),
            // The leg combo: his heel takes the foe's legs from under it, the knee stands it up again, the roundhouse turns its head, and the heel
            // comes over the top out of the air. Each lands harder and stops the fight longer than the last. 2.2 seconds.
            [SpriteClips.FinisherLegCombo] = new Spec
            {
                display = "Four Winds Heel", total = FinisherRigs.LegTotal, blows = new[] { 16, 40, 64, 100 }, knockOut = 100,
                launch = new Vector2(6.8f, 4.2f), reach = .95f, kick = true, knockOutHitstop = 14,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.Dust, kick: true, hitstop: 4),
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.Sparks, kick: true, hitstop: 7),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Sparks | FinisherCue.Dust, push: .2f, kick: true, hitstop: 9),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.ImpactBurst | FinisherCue.Sparks | FinisherCue.InkSmear, kick: true),
                },
                beats = new[]
                {
                    new FinisherBeat(8, FinisherCue.Whoosh), new FinisherBeat(34, FinisherCue.Whoosh), new FinisherBeat(56, FinisherCue.Whoosh | FinisherCue.Dust),
                    new FinisherBeat(82, FinisherCue.Leap), new FinisherBeat(90, FinisherCue.SlowMo | FinisherCue.Whoosh), new FinisherBeat(115, FinisherCue.Land),
                },
                gaps = new[]
                {
                    new FinisherSpot(16, .95f), new FinisherSpot(24, .9f), new FinisherSpot(38, .5f, ease: Ease.OutQuad), new FinisherSpot(46, .55f),
                    new FinisherSpot(60, .88f), new FinisherSpot(64, .88f), new FinisherSpot(80, 1.2f, ease: Ease.OutQuad),
                },
                arc = new[]
                {
                    // up quickly, and already coming down behind the heel as it lands: it goes through a foe that stands low, too
                    new FinisherSpot(80, 1.2f), new FinisherSpot(84, 1.15f, .12f, Ease.InQuad), new FinisherSpot(92, .95f, .55f, Ease.OutQuad),
                    new FinisherSpot(100, .82f, .3f, Ease.InQuad), new FinisherSpot(115, .95f, 0f, Ease.InOutQuad),
                },
                rig = () => FinisherRigs.Legs(),
            },
            [SpriteClips.FinisherSpinKick] = new Spec
            {
                display = "Whirlwind Kick", total = 64, blows = new[] { 36 }, knockOut = 36, launch = new Vector2(6.5f, 3.6f), reach = 1.15f, kick = true,
                rig = () => FinisherRigs.Katana(k => new[] { (k.kick2, 36) }),
            },
            [SpriteClips.FinisherKnockoutBlow] = new Spec
            {
                display = "Knockout Cross", total = 56, blows = new[] { 24 }, knockOut = 24, launch = new Vector2(3.6f, 3.2f), reach = .95f,
                rig = () => FinisherRigs.Katana(k => new[] { (k.crossFist, 24) }),
            },
            [SpriteClips.FinisherPunchBarrage] = new Spec
            {
                display = "Hundred Fists", total = 148, blows = new[] { 16, 36, 56, 76, 104 }, knockOut = 104, launch = new Vector2(2.4f, 6f), reach = .8f,
                rig = () => FinisherRigs.Katana(k => new[] { (k.jab, 16), (k.crossFist, 36), (k.jab, 56), (k.crossFist, 76), (k.uppercut, 104) }),
            },
            // The katana's: four fists, the heel of the Meia Lua de Compasso round through its head, a turn into the side kick that shoves it off, the
            // other heel as it staggers back into it, and he comes up out of that one low, his hand on the hilt. One breath, one draw, straight
            // through the foe: he slides out behind it, flicks the blade clean and puts it away. As it clicks home the foe goes over. 5.1 seconds.
            [SpriteClips.FinisherBladeCut] = new Spec
            {
                display = "Still Water, Drawn Moon", total = 308, blows = new[] { 12, 24, 36, 48, 88, 132, 176, 216 }, knockOut = 276, pause = 15,
                launch = new Vector2(.5f, .4f), reach = .72f, blade = true, knockOutHitstop = 8, weapon = FinisherWeapon.Katana,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.Stagger, hitstop: 3, fist: true),
                    new FinisherBlow(FinisherReaction.Stagger, hitstop: 3, fist: true),
                    new FinisherBlow(FinisherReaction.Stagger, hitstop: 4, fist: true),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Sparks | FinisherCue.Dust, push: .3f, hitstop: 8, fist: true),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Sparks, push: .15f, kick: true, hitstop: 9),
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.Sparks | FinisherCue.Dust, push: .75f, kick: true, hitstop: 10),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Sparks | FinisherCue.ImpactBurst, push: .35f, kick: true, hitstop: 12),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.SlashLine | FinisherCue.InkSmear | FinisherCue.Sparks, hitstop: 10),
                },
                beats = new[]
                {
                    new FinisherBeat(74, FinisherCue.Whoosh),                                   // his hand to the deck, the heel coming round
                    new FinisherBeat(116, FinisherCue.WindTrail | FinisherCue.Whoosh),            // the turn into the side kick
                    new FinisherBeat(160, FinisherCue.Whoosh | FinisherCue.Dust),
                    new FinisherBeat(202, FinisherCue.SlowMo),                                   // low, his thumb on the guard
                    new FinisherBeat(213, FinisherCue.Whoosh | FinisherCue.Dust),                 // the draw
                    new FinisherBeat(250, FinisherCue.Whoosh),                                   // the blade flicked clean
                    new FinisherBeat(276, FinisherCue.Severed),                                  // it clicks home, and the cut opens
                },
                gaps = new[]
                {
                    new FinisherSpot(12, .72f), new FinisherSpot(48, .7f), new FinisherSpot(60, 1f, ease: Ease.OutCubic), new FinisherSpot(80, 1.12f),
                    new FinisherSpot(88, 1.12f), new FinisherSpot(120, 1.05f), new FinisherSpot(132, 1.02f), new FinisherSpot(142, 1.75f, ease: Ease.OutCubic),
                    new FinisherSpot(168, 1.15f), new FinisherSpot(176, 1.12f), new FinisherSpot(188, 1.5f, ease: Ease.OutCubic), new FinisherSpot(204, 1.6f),
                },
                // on the deck all the way: through the foe on his knees, and past it
                arc = new[]
                {
                    new FinisherSpot(208, 1.6f), new FinisherSpot(213, 1.45f, ease: Ease.InQuad), new FinisherSpot(216, .55f, ease: Ease.Linear),
                    new FinisherSpot(221, -1.0f, ease: Ease.Linear), new FinisherSpot(244, -2.0f, ease: Ease.OutCubic),
                },
                rig = () => FinisherRigs.Katana(k => new[]
                {
                    (k.jab, 12), (k.crossFist, 24), (k.jab, 36), (k.crossFist, 48), (k.kick2, 88), (k.kick1, 132), (k.kick2, 176), (k.iai, 216),
                }),
            },
            // The reference spear combo, at 60 frames a second: the stomp, the low-to-high flourish, four blows, the pole vault, and the spear
            // driven through the foe from above. He kicks off the shaft and lands without it. 5.6 seconds.
            [SpriteClips.FinisherSpearImpale] = new Spec
            {
                display = "Serpent's Grave", total = FinisherRigs.SpearTotal, blows = new[] { 24, 88, 112, 140, 168, 260 }, knockOut = 260,
                launch = Vector2.zero, reach = 1.3f, blade = true, impale = true, knockOutHitstop = 11, emptyFrom = 260, weapon = FinisherWeapon.Spear,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.Stomp, push: .8f),
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.GroundSparks | FinisherCue.InkSmear | FinisherCue.SlashLine),
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.InkSmear | FinisherCue.SlashLine | FinisherCue.Dust),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.Sparks, push: .3f),
                    new FinisherBlow(FinisherReaction.Down, FinisherCue.GroundSparks | FinisherCue.SlashLine, push: .35f),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.ImpactBurst | FinisherCue.GroundSparks),
                },
                beats = new[]
                {
                    new FinisherBeat(16, FinisherCue.Whoosh),                                   // the knee comes up
                    new FinisherBeat(56, FinisherCue.WindTrail | FinisherCue.Whoosh),           // the spear whipped up overhead
                    new FinisherBeat(196, FinisherCue.Dust | FinisherCue.GroundSparks),          // its point planted in the deck
                    new FinisherBeat(204, FinisherCue.Leap),
                    new FinisherBeat(228, FinisherCue.None, rise: true),                       // the foe struggles up below him
                    new FinisherBeat(244, FinisherCue.SlowMo | FinisherCue.Whoosh),             // the breath before the dive
                    new FinisherBeat(272, FinisherCue.Whoosh),                                  // off the shaft
                    new FinisherBeat(300, FinisherCue.Land),
                },
                gaps = new[]
                {
                    new FinisherSpot(24, 1.3f), new FinisherSpot(36, 2.1f, ease: Ease.OutCubic), new FinisherSpot(60, 2.1f),
                    new FinisherSpot(84, 1.55f), new FinisherSpot(140, 1.55f), new FinisherSpot(150, 1.85f, ease: Ease.OutCubic),
                    new FinisherSpot(160, 1.6f), new FinisherSpot(168, 1.6f), new FinisherSpot(178, 1.95f, ease: Ease.OutCubic),
                },
                // up the planted shaft (214), pulled free to the top (240), the breath, the dive onto the foe (260), onto the butt of the shaft
                // standing in it, the backflip off it and the landing (300)
                arc = new[]
                {
                    new FinisherSpot(196, 1.95f), new FinisherSpot(204, 1.75f, .08f, Ease.InQuad),
                    new FinisherSpot(214, 1.2f, .85f, Ease.OutQuad), new FinisherSpot(228, .85f, 2.25f, Ease.OutQuad),
                    new FinisherSpot(240, .6f, 2.75f, Ease.OutQuad), new FinisherSpot(248, .5f, 2.7f, Ease.InOutQuad),
                    new FinisherSpot(260, .45f, 1.7f, Ease.InCubic), new FinisherSpot(272, .45f, 1.85f, Ease.OutQuad),
                    new FinisherSpot(284, 1.25f, 2.2f, Ease.OutQuad), new FinisherSpot(300, 2.05f, 0f, Ease.InQuad),
                },
                rig = () => FinisherRigs.Spear(),
            },
            // The Pillar Stance, for the golden Yari and Shiden's: driven upright into the deck before the foe, it is his pole. Round it twice, his heels through the
            // foe's head each time; up onto the end of it for one breath, and down behind it; torn up out of the deck through the foe, the shaft
            // round flat, the cleave back, the point through; then over it, and down with all of him behind the yari, through the foe into the deck. He
            // lets go of it there and gets up without it. 5.2 seconds.
            [SpriteClips.FinisherYariPillar] = new Spec
            {
                display = "Pillar Stance", total = FinisherRigs.PillarTotal, blows = new[] { 20, 68, 88, 160, 176, 192, 216, 276 }, knockOut = 276,
                launch = Vector2.zero, reach = 1.35f, blade = true, impale = true, knockOutHitstop = 14, emptyFrom = 276, weapon = FinisherWeapon.Yari,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.EarthShatter | FinisherCue.Stomp, push: .08f, hitstop: 8),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Sparks, kick: true, hitstop: 5),
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.Sparks | FinisherCue.Dust, push: .35f, kick: true, hitstop: 8),
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.Debris | FinisherCue.GroundSparks | FinisherCue.SlashLine, hitstop: 7),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.Sparks, hitstop: 4),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.SlashLine, hitstop: 4),
                    new FinisherBlow(FinisherReaction.Down, FinisherCue.GroundSparks | FinisherCue.SlashLine, push: .4f, hitstop: 7),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Crater | FinisherCue.ImpactBurst | FinisherCue.InkSmear),
                },
                beats = new[]
                {
                    new FinisherBeat(10, FinisherCue.Whoosh),                                  // the yari turned over his head
                    new FinisherBeat(38, FinisherCue.Leap),
                    new FinisherBeat(54, FinisherCue.WindTrail | FinisherCue.Whoosh),           // round the shaft
                    new FinisherBeat(76, FinisherCue.WindTrail | FinisherCue.Whoosh),
                    new FinisherBeat(108, FinisherCue.SlowMo),                                 // crouched on the end of it
                    new FinisherBeat(136, FinisherCue.Land),
                    new FinisherBeat(150, FinisherCue.Dust | FinisherCue.GroundSparks),          // his back into it
                    new FinisherBeat(170, FinisherCue.Whoosh),
                    new FinisherBeat(236, FinisherCue.Leap),
                    new FinisherBeat(240, FinisherCue.None, rise: true),                       // the foe struggles up below him
                    new FinisherBeat(256, FinisherCue.SlowMo | FinisherCue.Whoosh),             // the yari cocked at the top
                },
                gaps = new[]
                {
                    new FinisherSpot(20, 1.35f), new FinisherSpot(160, 1.7f), new FinisherSpot(174, 1.42f, ease: Ease.OutQuad),
                    new FinisherSpot(204, 1.4f), new FinisherSpot(216, 1.5f), new FinisherSpot(226, 1.9f, ease: Ease.OutCubic),
                },
                pillar = new FinisherPillar
                {
                    stand = 20, letGo = 36, hold = 90, grab = 140, pull = 156,
                    flight = new[]
                    {
                        new FinisherSpot(36, .58f), new FinisherSpot(40, .5f, .1f, Ease.InQuad), new FinisherSpot(50, .3f, 1f, Ease.OutQuad),
                        new FinisherSpot(90, .1f, 1.05f), new FinisherSpot(100, 0f, 2.12f, Ease.OutQuad), new FinisherSpot(120, 0f, 2.12f),
                        new FinisherSpot(126, .28f, 2.05f, Ease.OutQuad), new FinisherSpot(136, .58f, 0f, Ease.InQuad),
                    },
                    rigFlight = new[]
                    {
                        new FinisherSpot(36, .45f), new FinisherSpot(40, .4f, .08f, Ease.InQuad), new FinisherSpot(50, .3f, .5f, Ease.OutQuad),
                        new FinisherSpot(90, .2f, .6f), new FinisherSpot(100, 0f, 2.12f, Ease.OutQuad), new FinisherSpot(120, 0f, 2.12f),
                        new FinisherSpot(126, .25f, 2.05f, Ease.OutQuad), new FinisherSpot(136, .45f, 0f, Ease.InQuad),
                    },
                },
                // up over the foe and down on it, the point in the deck a stride ahead of his feet: under its own
                arc = new[]
                {
                    new FinisherSpot(236, 1.9f), new FinisherSpot(242, 1.7f, .3f, Ease.InQuad), new FinisherSpot(256, 1.15f, 2.3f, Ease.OutQuad),
                    new FinisherSpot(264, 1f, 2.3f), new FinisherSpot(276, .62f, 0f, Ease.InCubic),
                },
                rig = () => FinisherRigs.Pillar(),
            },
            // Iwakudaki's: the haft driven into the deck, the golf swing, the home run, the skull-crusher, then up into the sky and down as a
            // meteor. He leans on the hammer in the crater. 5 seconds.
            [SpriteClips.FinisherHammerShatter] = new Spec
            {
                display = "Mountain-Splitter Meteor", total = FinisherRigs.HammerTotal, blows = new[] { 20, 64, 108, 152, 248 }, knockOut = 248,
                launch = new Vector2(1.2f, 5.2f), reach = 1.15f, blade = true, knockOutHitstop = 12, weapon = FinisherWeapon.Hammer,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.EarthShatter | FinisherCue.Stomp, push: .2f),
                    new FinisherBlow(FinisherReaction.PopUp, FinisherCue.GroundSparks | FinisherCue.InkSmear | FinisherCue.Dust),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.Sparks, push: .25f),
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.EarthShatter | FinisherCue.InkSmear),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.Crater | FinisherCue.ImpactBurst),
                },
                beats = new[]
                {
                    new FinisherBeat(12, FinisherCue.Whoosh),
                    new FinisherBeat(96, FinisherCue.Whoosh),                                  // round behind him for the home run
                    new FinisherBeat(188, FinisherCue.Dust),
                    new FinisherBeat(196, FinisherCue.Leap),
                    new FinisherBeat(210, FinisherCue.None, rise: true),                       // the foe up off its knees below him, for the crash
                    new FinisherBeat(228, FinisherCue.SlowMo | FinisherCue.Whoosh),             // the hammer wound behind his back at the top
                },
                gaps = new[]
                {
                    new FinisherSpot(20, 1.15f), new FinisherSpot(30, 1.35f, ease: Ease.OutCubic), new FinisherSpot(56, 1.2f),
                    new FinisherSpot(100, 1.25f), new FinisherSpot(108, 1.25f), new FinisherSpot(118, 1.5f, ease: Ease.OutCubic),
                    new FinisherSpot(144, 1.3f),
                },
                arc = new[]
                {
                    new FinisherSpot(188, 1.3f), new FinisherSpot(196, 1.25f, .08f, Ease.InQuad), new FinisherSpot(212, 1.1f, 1.6f, Ease.OutQuad),
                    new FinisherSpot(228, .98f, 2.2f, Ease.OutQuad), new FinisherSpot(236, .95f, 2.15f, Ease.InOutQuad),
                    new FinisherSpot(248, .9f, 0f, Ease.InCubic),
                },
                rig = () => FinisherRigs.Hammer(),
            },
            // The chain sickle's: the weight snares the foe and hauls it in, the hook, the turn, the weight at the temple, then over the top on the
            // taut chain and down behind it with the cut that ends it. It stands for six exposures, as for the blade cut. 5 seconds.
            [SpriteClips.FinisherChainExecution] = new Spec
            {
                display = "Hanging Moon", total = FinisherRigs.ChainTotal, blows = new[] { 20, 56, 88, 124, 204 }, knockOut = 228, pause = 6,
                launch = new Vector2(.6f, .4f), reach = 2f, blade = true, knockOutHitstop = 10, weapon = FinisherWeapon.Chain,
                blowFx = new[]
                {
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.ChainYank, push: -1f),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.SlashLine),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.InkSmear | FinisherCue.Sparks, push: .2f),
                    new FinisherBlow(FinisherReaction.Kneel, FinisherCue.ChainYank | FinisherCue.Sparks, push: .3f),
                    new FinisherBlow(FinisherReaction.Stagger, FinisherCue.SlashLine | FinisherCue.InkSmear | FinisherCue.ImpactBurst),
                },
                beats = new[]
                {
                    new FinisherBeat(10, FinisherCue.Whoosh),                                  // the weight spun up
                    new FinisherBeat(156, FinisherCue.ChainYank),                              // the hook set in the foe, the chain hauled taut
                    new FinisherBeat(164, FinisherCue.Leap),
                    new FinisherBeat(172, FinisherCue.None, rise: true),                       // it staggers up off its knee as he goes over
                    new FinisherBeat(196, FinisherCue.SlowMo),                                 // over the top of it
                    new FinisherBeat(220, FinisherCue.Land),
                    new FinisherBeat(244, FinisherCue.Whoosh),                                 // the chain whipped clean
                },
                gaps = new[]
                {
                    new FinisherSpot(20, 2f), new FinisherSpot(32, 1f, ease: Ease.OutCubic), new FinisherSpot(50, .95f),
                    new FinisherSpot(88, .95f), new FinisherSpot(98, 1.15f, ease: Ease.OutCubic), new FinisherSpot(116, 1.2f),
                    new FinisherSpot(124, 1.2f), new FinisherSpot(134, 1.5f, ease: Ease.OutCubic), new FinisherSpot(156, 1.1f),
                },
                arc = new[]
                {
                    new FinisherSpot(164, 1.1f), new FinisherSpot(172, .9f, .3f, Ease.InQuad), new FinisherSpot(188, .25f, 1.75f, Ease.OutQuad),
                    new FinisherSpot(196, 0f, 2.05f, Ease.OutQuad), new FinisherSpot(204, -.45f, 1.55f, Ease.InQuad),
                    new FinisherSpot(220, -1.15f, 0f, Ease.InQuad),
                },
                rig = () => FinisherRigs.Chain(),
            },
        };

        /// <summary>
        /// Builds the finisher <paramref name="id"/> for Kage as he is drawn now. With a drawing, the drawing times it: one exposure is 60 / fps
        /// frames, each strike exposure lands a blow, and the foe stands where the first strike's fist, boot or tip reaches. The beats, gaps and
        /// flight follow the drawing's blows wherever it moves them.
        /// </summary>
        public static FinisherDef Build(string id, FinisherTier tier, Fighter kage) => Build(id, tier, kage, Pace.Drawn);

        static FinisherDef Build(string id, FinisherTier tier, Fighter kage, Pace pace)
        {
            var spec = Specs[id];
            var def = new FinisherDef
            {
                id = id, tier = tier, launch = spec.launch, reach = spec.reach, dash = spec.dash, blade = spec.blade, kick = spec.kick, impale = spec.impale,
                blows = (int[])spec.blows.Clone(), knockOut = spec.knockOut, knockOutHitstop = spec.knockOutHitstop, weapon = spec.weapon,
                blowFx = spec.blowFx,
            };
            int total = spec.total;
            SpriteClip clip = null;
            if (kage?.Sprites != null) kage.Sprites.Set.Clips.TryGetValue(id, out clip);
            bool drawn = clip != null && clip.strikes is { Length: > 0 } && clip.fps > 0;
            if (drawn)
            {
                float each = 60f / clip.fps;
                total = Mathf.RoundToInt(clip.frameCount * each);
                def.blows = new int[clip.strikes.Length];
                for (int i = 0; i < def.blows.Length; i++) def.blows[i] = Mathf.RoundToInt(clip.strikes[i] * each);
                def.knockOut = Mathf.Min(total - 1, Mathf.RoundToInt((clip.strikes[^1] + spec.pause) * each));
                // an authored first reach is the first blow's design (a stomp's shock lands on a foe further off than the boot); the others measure it
                if (spec.gaps.Length == 0) def.reach = ReachOf(clip, kage.Sprites.Scale, spec.blade);
            }
            if (spec.family != null) total = Mark(def, spec, total, drawn ? clip : null, kage, pace);
            var time = new Retime(spec.blows, spec.total, def.blows, total);
            def.beats = System.Array.ConvertAll(spec.beats, b => new FinisherBeat(time.Frame(b.frame), b.cues, b.rise));
            def.gaps = System.Array.ConvertAll(spec.gaps, k => new FinisherSpot(time.Frame(k.frame), k.gap, k.up, k.ease));
            def.arc = System.Array.ConvertAll(spec.arc, k => new FinisherSpot(time.Frame(k.frame), k.gap, k.up, k.ease));
            def.emptyFrom = spec.emptyFrom < 0 ? -1 : time.Frame(spec.emptyFrom);
            if (spec.pillar is { } p)
            {
                var flight = System.Array.ConvertAll(drawn ? p.flight : p.rigFlight, k => new FinisherSpot(time.Frame(k.frame), k.gap, k.up, k.ease));
                def.pillar = new FinisherPillar
                {
                    stand = time.Frame(p.stand), letGo = time.Frame(p.letGo), hold = time.Frame(p.hold), grab = time.Frame(p.grab), pull = time.Frame(p.pull),
                    flight = flight, rigFlight = flight,
                };
            }
            if (spec.impale && drawn) def.knockOut = def.blows[^1];
            def.move = Move(id, spec, total, def.blows, time, def.emptyFrom);
            if (spec.family != null) Time(def);
            if (def.pillar != null) def.move.Sheath(def.pillar.letGo, def.pillar.grab - 1);      // the yari is in the deck, not in his hands
            return def;
        }

        /// <summary>
        /// Moves a frame of a finisher as authored (<see cref="Spec"/>) to the drawing's timing: piecewise straight between the blows, so a beat
        /// keeps its place between the two it falls between.
        /// </summary>
        public readonly struct Retime
        {
            readonly int[] _from, _to;

            public Retime(int[] authored, int authoredTotal, int[] drawn, int drawnTotal)
            {
                int n = Mathf.Min(authored.Length, drawn.Length);
                _from = new int[n + 2];
                _to = new int[n + 2];
                for (int i = 0; i < n; i++) { _from[i + 1] = authored[i]; _to[i + 1] = drawn[i]; }
                _from[n + 1] = authoredTotal;
                _to[n + 1] = drawnTotal;
            }

            public int Frame(int authored)
            {
                if (_from == null) return authored;
                for (int i = 1; i < _from.Length; i++)
                    if (authored <= _from[i] || i == _from.Length - 1)
                        return Mathf.RoundToInt(Mathf.LerpUnclamped(_to[i - 1], _to[i], Mathf.InverseLerp(_from[i - 1], _from[i], authored)));
                return authored;
            }
        }

        /// <summary>Metres ahead of his feet the first strike's contact lands, with the travel of that drawing, and the foe's body past it.</summary>
        static float ReachOf(SpriteClip clip, float scale, bool blade)
        {
            int at = clip.At(clip.strikes[0]);
            float contact = SpriteFighterView.Anchor(clip, clip.images[at].contact, default, 1f, scale).x;
            float travel = clip.travel is { Length: > 0 } ? clip.travel[clip.Slot(clip.strikes[0])] * scale : 0f;
            // a blade's tip goes through him; a fist or a boot lands on his front
            float reach = contact + travel + (blade ? -Body : Body);
            return Mathf.Clamp(reach, .7f, 2.2f);
        }

        /// <summary>
        /// The move: no hit windows, Kage untouchable and unpushed for all of it, nothing cancels it. The skeleton's keys are the weapon family's
        /// own blows, set so that each first blow lands on its frame, and poses of the finisher's own between them (<see cref="FinisherRigs"/>), for
        /// Kage on his rig. His weapon is put away (<see cref="MoveDef.Sheath"/>) once it is left in the foe.
        /// </summary>
        static MoveDef Move(string id, Spec spec, int total, int[] blows, Retime time, int emptyFrom)
        {
            var m = new MoveDef(id, spec.display, total).Invuln(0, total).NoPush(0, total).Cancel(999);
            if (IsMixed(id) || spec.family == WeaponFamilies.Fists) m.Sheath(0, total + 1);
            else if (emptyFrom >= 0) m.Sheath(emptyFrom, total + 1);
            var parts = spec.rig();
            var keys = new List<PoseKey>();
            foreach (var part in parts.blows)
            {
                var src = part.move;
                if (src == null || src.hits.Count == 0) continue;
                // each piece lands where the drawing's blow does; the last piece is the knock-out
                int at = part.blow >= 0 && part.blow < blows.Length ? blows[part.blow] : time.Frame(part.at);
                int shift = at - src.hits[0].from;
                int from = part.from == int.MinValue ? int.MinValue : time.Frame(part.from);
                int until = part.to != int.MaxValue ? time.Frame(part.to)
                    : part.blow >= 0 && part.blow + 1 < blows.Length ? blows[part.blow + 1] - 2 : total - 1;
                foreach (var k in src.keys)
                {
                    int f = k.frame + shift;
                    if (f <= 0 || f <= from || f > until) continue;
                    keys.Add(new PoseKey { frame = f, pose = Turned(k.pose, part.turn), ease = k.ease });
                }
                foreach (var e in src.fx)
                    if (e.kind is FxKind.TrailBlade or FxKind.TrailBladeN or FxKind.TrailFist or FxKind.TrailFootN or FxKind.TrailFootF)
                    {
                        int a = Mathf.Max(e.from + shift, from == int.MinValue ? 0 : from + 1), b = Mathf.Min(e.to + shift, until);
                        if (b >= a) m.Fx(a, b, e.kind);
                    }
                foreach (var k in src.extension)
                {
                    int f = k.frame + shift;
                    if (f > 0 && f > from && f <= until) m.Extend(f, k.metres, k.ease);
                }
                foreach (var k in src.chainArc)
                {
                    int f = k.frame + shift;
                    if (f > 0 && f > from && f <= until) m.Chain(f, k.metres, k.angleDeg, k.bow, k.spinDeg, k.ease);
                }
            }
            foreach (var (frame, pose, ease) in parts.keys)
                keys.Add(new PoseKey { frame = time.Frame(frame), pose = pose, ease = ease });
            foreach (var (from, to, kind) in parts.trails)
                m.Fx(time.Frame(from), time.Frame(to), kind);
            foreach (var (frame, metres, angle, bow, ease) in parts.chain)
                m.Chain(time.Frame(frame), metres, angle, bow, 0f, ease);
            keys.Sort((a, b) => a.frame.CompareTo(b.frame));
            int last = 0;
            foreach (var k in keys)
                if (k.frame > last && k.frame < total) { m.Key(k.frame, k.pose, k.ease); last = k.frame; }
            m.Key(total, parts.end ?? Stance(), Ease.InOutQuad);
            if (m.extension.Count > 1) m.extension.Sort((a, b) => a.frame.CompareTo(b.frame));
            if (m.chainArc.Count > 1) m.chainArc.Sort((a, b) => a.frame.CompareTo(b.frame));
            return m;
        }

        /// <summary>A key pose with its weapon turned on by whole turns, as a copy: the move it came from keeps its own.</summary>
        static Pose Turned(Pose p, float turn)
        {
            if (turn == 0f || p == null || !p.hasSwAbs) return p;
            var q = p.Clone();
            q.swAbs += turn;
            q.MarkDirty();
            return q;
        }
    }
}
