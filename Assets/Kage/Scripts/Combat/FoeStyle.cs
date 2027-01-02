using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What a foe style's defensive read does about a blow of Kage's it sees coming (<see cref="FoeStyle.ReadBlow"/>).</summary>
    public enum BlowRead
    {
        /// <summary>The style has no answer: the shared AI answers the blow as it always has (its profile's parry, guard and dodge rolls).</summary>
        Pass,
        /// <summary>The timed guard: Guard pressed so the blow lands inside the parry window, as a parry attempt.</summary>
        Parry,
        /// <summary>A plain guard raised before the blow (no parry attempt).</summary>
        Guard,
        /// <summary>The back step (the slide forward out of a corner) timed so its invulnerable frames meet the blow.</summary>
        Dodge,
    }

    /// <summary>
    /// A foe's fighting style (ADR-0012): one character's way of fighting, laid over the shared utility AI (<see cref="AIInputSource"/>).
    /// It is an ordered list of situation → response <see cref="StyleRule"/>s and, optionally, a defensive read of the blows it sees
    /// coming (<see cref="ReadBlow"/>). The AI asks the rules before its own decision; the first rule whose situation holds and whose
    /// chance rolls plays its response. When none fires, the shared AI decides exactly as it does for a foe with no style. Styles are
    /// looked up by character id (<see cref="FoeStyles"/>) and made once per fighter, so a rule's cooldown is that fighter's own.
    /// <code>
    /// public sealed class SayoStyle : FoeStyle
    /// {
    ///     public SayoStyle()
    ///     {
    ///         Rule("a held guard: the overhead onto it", StyleResponse.Move(Btn.S, dy: 1)).Within(0f, 1.6f).KageGuarding();
    ///         Rule("her posture failing: step out", StyleResponse.StepOut(24)).Within(0f, 1.55f).OwnPostureAtLeast(0.65f).Chance(0.5f);
    ///     }
    ///     public override BlowRead ReadBlow(StyleView v, MoveDef blow) =>
    ///         v.Chance(v.Reader.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0 ? 0.92f : 0.5f) ? BlowRead.Parry : BlowRead.Pass;
    /// }
    /// </code>
    /// </summary>
    public abstract class FoeStyle
    {
        readonly List<StyleRule> _rules = new();

        /// <summary>The rules in the order they are asked.</summary>
        public IReadOnlyList<StyleRule> Rules => _rules;

        /// <summary>Adds a rule at the end of the list (asked after every rule added before it) and returns it for its situation.</summary>
        protected StyleRule Rule(string name, StyleResponse response)
        {
            var r = new StyleRule(name, response);
            _rules.Add(r);
            return r;
        }

        /// <summary>The input sequence after a successful parry. Null keeps the shared AI's answer.</summary>
        public virtual StyleResponse AfterParry(StyleView v) => null;

        /// <summary>
        /// Asked once per incoming window, after any style delay. A deliberate <see cref="BlowRead.Pass"/>
        /// hands the blow back to the profile. Rolls go through <see cref="StyleView.Chance"/>.
        /// </summary>
        public virtual BlowRead ReadBlow(StyleView v, MoveDef blow) => BlowRead.Pass;

        // Act II styles use one imperfect defensive read per threat.
        public virtual bool UsesDelayedReads => false;
        public virtual bool Familiar(StyleView view, MoveDef blow) => true;

        /// <summary>
        /// Its answer to a player who repeats himself is not to be there: no guard is raised for him while it is free to move (<see cref="AIInputSource.SpamStage"/>).
        /// It still gets up behind its guard, holds one that has stopped a blow until that string is spent, and shoves him off when he crowds it.
        /// </summary>
        public virtual bool StepsAside => false;

        /// <summary>For one that <see cref="StepsAside"/>: how it slips a player it knows as he comes into reach, what it likes best first. None that he wouldn't cut into: a step back.</summary>
        public virtual IReadOnlyList<StyleResponse> Slips(StyleView v) => System.Array.Empty<StyleResponse>();

        /// <summary>
        /// Against a player it has read, it doesn't begin a blow he would cut into (<see cref="AIInputSource.WouldBeCut(Fighter, Fighter, float, MoveDef, int)"/>):
        /// it lets him come, or does something quicker.
        /// </summary>
        public virtual bool PicksItsMoment => false;

        /// <summary>
        /// Its weapon is long and hurts nobody who stands inside it. Against a player it has read, who comes in and swings, it begins no blow that would pass over him where he will stand by then
        /// (<see cref="AIInputSource.GoesOver(Fighter, Fighter, float, MoveDef, int)"/>), and answers his spent string with what it has chest to chest. Act III's sub-bosses.
        /// </summary>
        public virtual bool MindsItsReach => false;

        /// <summary>Whether an every-frame rule can interrupt a standalone walk or wait in this style.</summary>
        public virtual bool ReactDuringFootwork => false;

        /// <summary>
        /// Whether the shared AI's own follow-ups after a hit run for this style: the jump after a launcher into an air attack, and the next link of
        /// a chain pressed on a confirmed hit. False keeps a style's strings to exactly the presses its rules make.
        /// </summary>
        public virtual bool SharedFollowUps => true;

        /// <summary>
        /// Whether the shared AI's quick presses run for this style: the punish of an opening (the moment Kage's blow is spent, before the style is
        /// asked), the punish out of blockstun, the trade punch against a blow up close, the button answer to its own parry when
        /// <see cref="AfterParry"/> gives none, and the mashed kip-up while knocked down (the input queue would play it as a jab after the get-up).
        /// False leaves all of them to the style's own rules, so a foe whose every blow is an ability never presses its family's buttons. The check
        /// comes before each of those rolls (after it for the kip-up), so a style that keeps them rolls exactly as before.
        /// </summary>
        public virtual bool SharedPunish => true;
    }

    /// <summary>
    /// One situation → response rule of a <see cref="FoeStyle"/>. Every situation left unset holds; the rule fires when all set ones hold,
    /// its response can start (<see cref="StyleResponse.CanStart"/>), it is off its cooldown and its <see cref="chance"/> rolls.
    /// The builder methods set the situation and return the rule.
    /// </summary>
    public sealed class StyleRule
    {
        public readonly string name;
        public readonly StyleResponse response;

        /// <summary>Distance band to Kage in metres: x nearest, y furthest.</summary>
        public Vector2 range = new(0f, 99f);
        /// <summary>Kage holds his guard / is in the air / has his back to a wall; the foe has its back to a wall. Null: either.</summary>
        public bool? kageGuarding, kageAirborne, kageCornered, ownCornered;
        /// <summary>Kage's posture bar at least this full (0..1; "his posture is failing"); 0: any.</summary>
        public float kagePostureAtLeast;
        /// <summary>The foe's own posture bar at least this full (0..1); 0: any.</summary>
        public float ownPostureAtLeast;
        /// <summary>Kage started at least this many attacks in the reader's window (<see cref="ActTwoReader.Mash"/>); 0: any.</summary>
        public int kageMashAtLeast;
        /// <summary>Anything else the rule waits for (a boss phase, a move Kage keeps using). Null: nothing.</summary>
        public System.Func<StyleView, bool> when;
        /// <summary>The chance it fires when its situation holds (on the style's own random stream).</summary>
        public float chance = 1f;
        /// <summary>Frames after firing before it can fire again (fight clock).</summary>
        public int cooldownFrames;
        /// <summary>
        /// Asked on every frame the foe is free to act, not only at its decision points (a reaction: a jump punished the moment it is seen).
        /// A style can let it interrupt a standalone walk or wait with <see cref="FoeStyle.ReactDuringFootwork"/>.
        /// </summary>
        public bool everyFrame;
        internal bool alsoAntiAir;
        public StyleRule AlsoAntiAir() { alsoAntiAir = true; return this; }

        /// <summary>The rule has weighed for itself whether Kage would cut into the response (<see cref="FoeStyle.PicksItsMoment"/>).</summary>
        internal bool ownRisk;
        public StyleRule AtOwnRisk() { ownRisk = true; return this; }

        internal int readyAt;

        public StyleRule(string name, StyleResponse response)
        {
            this.name = name;
            this.response = response ?? throw new System.ArgumentNullException(nameof(response));
        }

        public StyleRule Within(float near, float far) { range = new Vector2(near, far); return this; }
        public StyleRule KageGuarding(bool yes = true) { kageGuarding = yes; return this; }
        public StyleRule KageAirborne(bool yes = true) { kageAirborne = yes; return this; }
        public StyleRule KageCornered(bool yes = true) { kageCornered = yes; return this; }
        public StyleRule OwnCornered(bool yes = true) { ownCornered = yes; return this; }
        public StyleRule KagePostureAtLeast(float fill) { kagePostureAtLeast = fill; return this; }
        public StyleRule OwnPostureAtLeast(float fill) { ownPostureAtLeast = fill; return this; }
        public StyleRule KageMashing() => KageMashing(ActTwoReader.NormalPlay);
        public StyleRule KageMashing(int atLeast) { kageMashAtLeast = atLeast; return this; }
        public StyleRule When(System.Func<StyleView, bool> test) { when = test; return this; }
        public StyleRule Chance(float p) { chance = p; return this; }
        public StyleRule Cooldown(int frames) { cooldownFrames = frames; return this; }
        public StyleRule EveryFrame() { everyFrame = true; return this; }

        /// <summary>True when every situation the rule sets holds in <paramref name="v"/> (not the chance, the cooldown or whether the response can start).</summary>
        public bool Holds(StyleView v)
        {
            if (v.Distance < range.x || v.Distance > range.y) return false;
            if (kageGuarding.HasValue && kageGuarding.Value != v.KageGuarding) return false;
            if (kageAirborne.HasValue && kageAirborne.Value != v.KageAirborne) return false;
            if (kageCornered.HasValue && kageCornered.Value != v.KageCornered) return false;
            if (ownCornered.HasValue && ownCornered.Value != v.OwnCornered) return false;
            if (kagePostureAtLeast > 0f && v.KagePosture < kagePostureAtLeast) return false;
            if (ownPostureAtLeast > 0f && v.OwnPosture < ownPostureAtLeast) return false;
            if (kageMashAtLeast > 0 && v.Mash < kageMashAtLeast) return false;
            return when == null || when(v);
        }
    }

    /// <summary>
    /// What a foe's style sees this frame: the situations its rules ask about, the Act II reader, and the style's own dice. One per AI,
    /// refreshed each frame the style is asked.
    /// </summary>
    public sealed class StyleView
    {
        FightRandom _rng;

        /// <summary>The foe the style drives, and Kage (its current target).</summary>
        public Fighter Self { get; private set; }
        public Fighter Kage { get; private set; }
        /// <summary>Horizontal distance between them, metres.</summary>
        public float Distance { get; private set; }
        /// <summary>Kage is walking or running towards this foe.</summary>
        public bool KageApproaching => Kage.state is FState.Walk or FState.Run &&
            Kage.LogicVelocity.x * (Self.Pos.x - Kage.Pos.x) > 0f;
        public bool KageGuarding { get; private set; }
        public bool KageAirborne { get; private set; }
        /// <summary>Kage's back is to a wall, the foe in front of him (<see cref="AIInputSource.WallBehind"/>).</summary>
        public bool KageCornered { get; private set; }
        /// <summary>The foe's back is to a wall, Kage in front of it.</summary>
        public bool OwnCornered { get; private set; }
        /// <summary>How full Kage's posture bar is, 0..1 (full = his guard breaks).</summary>
        public float KagePosture { get; private set; }
        /// <summary>How full the foe's own posture bar is, 0..1.</summary>
        public float OwnPosture { get; private set; }
        /// <summary>The attacks Kage started in the reader's window (<see cref="ActTwoReader.Mash"/>).</summary>
        public int Mash => Reader.Mash;
        /// <summary>The foe's boss phase index (0 without phases).</summary>
        public int Phase { get; private set; }
        /// <summary>The shared Act II reader watching Kage for this foe.</summary>
        public ActTwoReader Reader { get; private set; }

        /// <summary>A roll on the style's own random stream ("style/&lt;FighterId&gt;", ADR-0002): never the AI's, so a style that doesn't act changes nothing.</summary>
        public bool Chance(float p) => p > 0f && _rng.Value() < p;

        internal void Refresh(Fighter self, Fighter kage, float dist, ActTwoReader reader, FightRandom rng)
        {
            Self = self; Kage = kage; Distance = dist; Reader = reader; _rng = rng;
            KageGuarding = kage.IsGuarding;
            KageAirborne = !kage.Grounded;
            KageCornered = AIInputSource.WallBehind(kage, self);
            OwnCornered = AIInputSource.WallBehind(self, kage);
            KagePosture = kage.PostureFill;
            OwnPosture = self.PostureFill;
            Phase = self.Phases != null ? self.Phases.Index : 0;
        }
    }

    /// <summary>
    /// The foe styles, by character id (ADR-0012). Each Act II sub-boss and Young Rem adds one line here for its style class; a character
    /// with no entry fights with the shared AI alone. Tests register a test style and remove it again.
    /// </summary>
    public static class FoeStyles
    {
        static readonly Dictionary<string, System.Func<FoeStyle>> Makers = new()
        {
            [YoungRem.Id] = () => new YoungRemStyle(),
            [Utsushi.Id] = () => BossTuning.Current.borrowedFace ? new UtsushiStyle() : null,
            [Sayo.Id] = () => new SayoStyle(),
            [Tsugumi.Id] = () => new TsugumiStyle(),
            [Kasane.Id] = () => new KasaneStyle(),
            [Akari.Id] = () => new AkariStyle(),
            [Gonryu.Id] = () => new GonryuStyle(),
            [Shizune.Id] = () => new ShizuneStyle(),
            [Moro.Id] = () => new MoroStyle(),
            [Nagi.Id] = () => new NagiStyle(),
            [Soma.Id] = () => new SomaStyle(),
            [Takashi.Id] = () => new TakashiStyle(),
            [CorruptedRem.Id] = () => new CorruptedRemStyle(),
        };

        public static void Register(string characterId, System.Func<FoeStyle> make) => Makers[characterId] = make;
        public static bool Unregister(string characterId) => Makers.Remove(characterId);
        public static bool Has(string characterId) => characterId != null && Makers.ContainsKey(characterId) && (characterId != Utsushi.Id || BossTuning.Current.borrowedFace);

        /// <summary>A new instance of the character's style, or null when it has none.</summary>
        public static FoeStyle For(string characterId) =>
            characterId != null && Makers.TryGetValue(characterId, out var make) ? make() : null;

        /// <summary>
        /// The character's style in campaign chapter <paramref name="chapterId"/>: on an Act II or IV road a returning foe fights in its Act II style
        /// (<see cref="ActTwoRoadStyles"/>); anywhere else, or for a character with no chapter style, its own (<see cref="For(string)"/>).
        /// </summary>
        public static FoeStyle For(string characterId, string chapterId)
        {
            if (characterId != null && (chapterId is ActTwoRoadStyles.Chapter or "act4") && ActTwoRoadStyles.Makers.TryGetValue(characterId, out var make))
                return make();
            return For(characterId);
        }
    }
}
