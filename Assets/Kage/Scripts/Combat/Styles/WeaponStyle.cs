using System;

namespace Kage
{
    /// <summary>The trail a weapon's footwork leaves on a dash (the JS <c>WeaponFootwork</c>): its element, never a recolour.</summary>
    public enum Footwork { None, Crimson, Lightning, Violet, Flame, Water, Shadow, Earth, Sun }

    /// <summary>
    /// A weapon's attack pattern (docs/weapon-styles.md): the small set of rules that make one weapon fight unlike another on
    /// top of its family's move set (ADR-0006). The family owns the moves, the grip and the drawing; the style owns the feel:
    /// how fast the feet are, how the tempo changes through a string, which traits its blows carry, which buttons it plays
    /// differently, and the colours its cuts leave. One <see cref="WeaponStyle"/> per player weapon, registered in <see cref="WeaponStyles"/>;
    /// a weapon without one (every foe weapon) fights exactly as its family does.
    /// <para>
    /// Every field is neutral at its default (a style that sets nothing changes nothing), so a trait is read only where a
    /// weapon asks for it. The traits are the "pattern" part: each weapon gets one or two, chosen so that no two weapons win
    /// the same way.
    /// </para>
    /// </summary>
    public sealed class WeaponStyle
    {
        /// <summary>The JS weapon id this style is for.</summary>
        public string weaponId;
        /// <summary>The style's name, shown in the training move list and the docs ("Iaijutsu", "Twin Storm", ...).</summary>
        public string name;
        /// <summary>One line on how the weapon wins.</summary>
        public string summary;

        // ---------------- footwork ----------------
        /// <summary>Walk and run speed (× the character's speed). Heavy weapons walk slower, light ones faster.</summary>
        public float moveMul = 1f;
        /// <summary>Dash, back-dash and air-dash speed (× the character's speed and <see cref="moveMul"/>).</summary>
        public float dashMul = 1f;
        /// <summary>The trail a dash leaves.</summary>
        public Footwork footwork = Footwork.None;
        /// <summary>Every running footfall and landing thuds: dust and a small tremor (the heavy weapons).</summary>
        public bool heavyStep;

        // ---------------- tempo ----------------
        /// <summary>
        /// Momentum (the twin blades): each landed blow adds this much playback rate to the next attacks (0.06 = +6 %), up to
        /// <see cref="tempoMax"/>; it drains away after <see cref="tempoHoldFrames"/> without a landed blow. 0 = no momentum.
        /// </summary>
        public float tempoPerHit;
        public float tempoMax;
        public int tempoHoldFrames = 50;
        /// <summary>A landed blade blow lets a dash cancel the rest of the move from the frame after the hit (the twin blades' flow).</summary>
        public bool dashCancelOnHit;

        // ---------------- traits on the blows ----------------
        /// <summary>Damage × this on every blow (the style's weight).</summary>
        public float damageMul = 1f;
        /// <summary>Posture × this on every blow, guarded or not (on top of the window's own posture multiplier).</summary>
        public float postureMul = 1f;
        /// <summary>
        /// Armoured swings (the cleaver): every Weapon-button swing holds through light blows from its first frame to the end of its
        /// last hit window. The cleaver's own armour frames still apply as data.
        /// </summary>
        public bool armouredSwings;
        /// <summary>
        /// Guard crush (the cleaver): a guarded blade blow chips this fraction of its damage through the guard (on top of the
        /// guard's own chip) and pushes the guard back harder.
        /// </summary>
        public float guardCrushChip;
        public float guardCrushPush = 1f;
        /// <summary>
        /// The sweet spot (the spear): a blade blow that lands in the outer <see cref="tipZone"/> of the weapon's reach deals
        /// <see cref="tipDamage"/> × and pushes <see cref="tipKnockback"/> × harder; one that lands in the inner
        /// <see cref="innerZone"/> (too close for a polearm) deals <see cref="innerDamage"/> ×. 0 = no sweet spot.
        /// </summary>
        public float tipZone, tipDamage = 1f, tipKnockback = 1f, innerZone, innerDamage = 1f;
        /// <summary>
        /// The hook mark (the chain sickle): a landed blade blow marks the foe for <see cref="hookFrames"/>; the next blade blow on a
        /// marked foe spends the mark for <see cref="hookDamage"/> × damage and drags it <see cref="hookPull"/> m/s towards the
        /// wielder. 0 = no marks.
        /// </summary>
        public int hookFrames;
        public float hookDamage = 1f, hookPull;
        /// <summary>
        /// What a parry earns with this weapon (docs/combat-nine-sols.md): posture taken off the attacker and its push-back (times the tier's), extra
        /// frames it reels, momentum steps for the twin blades, and a shorter lockout before the next parry (0 = the common one).
        /// </summary>
        public float parryPosture = 1f, parryPush = 1f;
        public int parryStagger, parryTempo, parryRelock;
        /// <summary>
        /// The riposte (Kagetsu): for <see cref="riposteFrames"/> after this fighter blocks or parries, a Weapon press plays
        /// <see cref="riposte"/> instead of the move it would pick. 0 = no riposte.
        /// </summary>
        public int riposteFrames;
        public MoveDef riposte;
        /// <summary>
        /// The silent cut (Shizuka, the JS <c>echo</c>): a move listed here that lands leaves a cut that opens on the foe
        /// <see cref="echoDelay"/> frames after the move's sheath frame (<see cref="EchoMove.sheathFrame"/>), for
        /// <see cref="EchoMove.damage"/>, unblockable.
        /// </summary>
        public EchoMove[] echoes;
        public int echoDelay = 18;
        /// <summary>
        /// The tremor (the hammer; the JS Earthshatter rule): on each listed move's impact frame the floor shakes, and every grounded foe
        /// within <see cref="quakeRadius"/> metres of the impact is stunned for <see cref="quakeStun"/> frames, guarding or not. A jump
        /// clears it. Null = no tremor.
        /// </summary>
        public QuakeMove[] quakes;
        public float quakeRadius = 2.4f;
        public int quakeStun = 22;

        /// <summary>A legendary weapon (the rainbow tier): its landed blows and dashes shed prismatic sparks, its strikes have their own effects (Fighter.Legendary.cs).</summary>
        public bool legendary;

        // ---------------- buttons and colours ----------------
        /// <summary>
        /// Builds a move set that plays some buttons differently (Shizuka's iai string over the katana set); null = the family's
        /// set. Called once per fight, like a family's build, with the family's own set to wrap.
        /// </summary>
        public Func<MoveSet, MoveSet> buildMoves;
        /// <summary>The palette of the weapon's trail and strikes (<see cref="WeaponLook"/>); null = the fighter's own effect colours.</summary>
        public WeaponLook look;

        // =====================================================================================
        //  HOOKS OF THE SECOND PHASE (docs/weapon-styles.md). Read in Fighter.Style.Hooks.cs. Off by default.
        // =====================================================================================
        /// <summary>How the weapon is held, where it is not as its family's (a jitte in one hand over the katana's moves); null = the family's grip.</summary>
        public GripPose? grip;
        /// <summary>Metres from the guard to the tip, before the upgrades' reach; 0 = the family's.</summary>
        public float bladeLength;
        /// <summary>
        /// The second edge at the far end of a shaft: <see cref="HitPoint.BladeN"/> strikes from <see cref="rearFrom"/> to <see cref="rearTo"/> metres behind the guard. With
        /// <see cref="rearTo"/> 0 it is the edge in the near hand, as with the twin blades, in any family.
        /// </summary>
        public float rearFrom, rearTo;
        /// <summary>The weapon whose recorded swings, hits and guards it sounds like ("iwakudaki"); null = its family's.</summary>
        public string soundsLike;
        /// <summary>Presses that cut one of the weapon's moves short once it has landed.</summary>
        public StyleCancel[] cancels;
        /// <summary>
        /// For so many frames after a last-moment block (a parry, or a guard pressed just too early for one) the <see cref="CancelWhen.LastMomentBlock"/> cancels are open,
        /// for one use. 0 = never.
        /// </summary>
        public int lastMomentFrames;
        /// <summary>Frames of a move in which the weapon is braced: a foe that rushes onto it is shoved away at once.</summary>
        public RushBrace[] braces;
        /// <summary>Metres a second at which a foe on its feet or in an attack counts as rushing. A dash always does.</summary>
        public float rushSpeed = 2.4f;
        /// <summary>
        /// The charge: a blow of <see cref="chargeMoves"/> that lands stores one, up to <see cref="chargeMax"/>; a blow of <see cref="chargeSpends"/> that lands
        /// spends one. A clean hit taken, a throw or a new round clears them.
        /// </summary>
        public string[] chargeMoves;
        public int chargeMax = 1;
        public ChargeSpend[] chargeSpends;
        /// <summary>
        /// The place: where a blow of <see cref="placeMarks"/> lands stays open for <see cref="placeFrames"/>, one at a time. A Weapon press in the direction of one of
        /// <see cref="placeAnswers"/> plays that answer and uses the place up. <see cref="placeReach"/>: how near he must be, metres along the floor; 0 = anywhere.
        /// </summary>
        public PlaceMark[] placeMarks;
        public int placeFrames = 60;
        public float placeReach;
        public PlaceAnswer[] placeAnswers;
        /// <summary>
        /// The catch: a blow of these moves that lands on a falling foe (<see cref="Fighter.IsFalling"/>) opens the <see cref="CancelWhen.CaughtFalling"/> cancels of the move, and
        /// knocks the foe by <see cref="catchKb"/> (x away from him) in place of the window's own; zero = the window's own.
        /// </summary>
        public string[] catchMoves;
        public UnityEngine.Vector2 catchKb;
        /// <summary>Blows that pull the foe a short step in.</summary>
        public HookPull[] pulls;
        /// <summary>Launchers that, landed clean, allow one more strike in the air before he comes down.</summary>
        public string[] airStrikeAfter;

        /// <summary>True when the style changes anything a fight can see: a style that sets nothing is the family exactly.</summary>
        public bool HasMomentum => tempoPerHit > 0f && tempoMax > 0f;
        public bool HasSweetSpot => tipZone > 0f || innerZone > 0f;
        public bool HasHook => hookFrames > 0;
        public bool HasRiposte => riposteFrames > 0 && riposte != null;
        public bool HasQuake => quakes != null && quakes.Length > 0;
    }

    /// <summary>What opens a <see cref="StyleCancel"/>, beside a blow of the move having landed.</summary>
    public enum CancelWhen
    {
        Landed,
        /// <summary>He blocked at the last moment a little while ago (<see cref="WeaponStyle.lastMomentFrames"/>). One use.</summary>
        LastMomentBlock,
        /// <summary>The move caught a falling foe (<see cref="WeaponStyle.catchMoves"/>).</summary>
        CaughtFalling,
        /// <summary>He is in the air with one more strike allowed (<see cref="WeaponStyle.airStrikeAfter"/>). One use.</summary>
        AirStrike,
    }

    /// <summary>
    /// From frame <see cref="from"/> of a move that has landed, <see cref="button"/> starts <see cref="into"/>; null = what the button plays with the direction held.
    /// It goes before the move's own link (<see cref="MoveDef.chain"/>) on the same button.
    /// </summary>
    public struct StyleCancel
    {
        public string moveId;
        public Btn button;
        public int from;
        public CancelWhen when;
        public MoveDef into;
    }

    /// <summary>The frames of a move in which a foe rushing in, up to <see cref="reach"/> metres ahead, sets off <see cref="shove"/>.</summary>
    public struct RushBrace
    {
        public string moveId;
        public int from, to;
        public float reach;
        public MoveDef shove;
    }

    /// <summary>
    /// A move whose landed blow spends a charge: its damage (0 = as it is), the speed it throws the foe up at (x away from him; zero = the window's own push), and whether the
    /// foe is sure to bounce off the floor when it comes down, once in a combo.
    /// </summary>
    public struct ChargeSpend
    {
        public string moveId;
        public float damage;
        public UnityEngine.Vector2 launch;
        public bool bounce;
    }

    /// <summary>A move whose landed blow leaves a place. From <see cref="cancelFrom"/> on, an answer may cut the rest of it short; 0 = only once it is over.</summary>
    public struct PlaceMark
    {
        public string moveId;
        public int cancelFrom;
    }

    /// <summary>
    /// What answers a place: <see cref="move"/>, on <see cref="button"/> (None = Weapon) held forward (1), back (-1) or neither (0). He may step into the place from frame
    /// <see cref="stepFrom"/> to <see cref="stepTo"/>, up to <see cref="stepStop"/> metres short of it, never past a foe or off the stage; and <see cref="cut"/> may open there on
    /// <see cref="cutFrame"/>, as wide as its radius.
    /// </summary>
    public struct PlaceAnswer
    {
        public int forward;
        public Btn button;
        public MoveDef move;
        public int stepFrom, stepTo;
        public float stepStop;
        public int cutFrame;
        public HitWindow cut;
    }

    /// <summary>
    /// A blow that pulls: hit window <see cref="window"/> of the move (-1 = any) draws the foe it lands on up to <see cref="metres"/> closer in <see cref="frames"/>, no nearer
    /// than <see cref="stopAt"/> (at least the width of a body) and never past the edge of the stage. It has no push of its own then.
    /// </summary>
    public struct HookPull
    {
        public string moveId;
        public int window;
        public float metres;
        public int frames;
        public float stopAt;
        /// <summary>Only a foe on its way back is hooked; any other takes the blow as it is written.</summary>
        public bool retreatingOnly;
    }

    /// <summary>A move that shakes the floor (the hammer's tremor), the frame its head meets the floor and how far ahead of the feet.</summary>
    public struct QuakeMove
    {
        public string moveId;
        public int frame;
        public float ahead;
    }

    /// <summary>A move whose landed blows leave Shizuka's silent cut, and the frame its blade clicks home (the cut opens after it).</summary>
    public struct EchoMove
    {
        public string moveId;
        public int sheathFrame;
        public int damage;
    }
}
