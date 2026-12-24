using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// A weapon family's full move set (ADR-0006): every button on the ground, crouching, forward, back and in the
    /// air, with chains. Families share moves by reference (never by copying a <see cref="MoveDef"/>); Special + Down
    /// is not here (it throws a kunai, Fighter.Kunai.cs).
    /// </summary>
    public abstract class MoveSet
    {
        // body moves: built once and shared by every family of a fight (references, not copies)
        public MoveDef roll, backflip, getUp, getUpFront, throwGrab, throwWhiff;
        /// <summary>The Mirror Guard answer: katana family only; null elsewhere.</summary>
        public MoveDef counterSlash;
        /// <summary>What Kage adds to the family (<see cref="KageArts"/>): in his own set only, null in the one its foes fight with.</summary>
        internal KageArts arts;

        /// <summary>Punch, Kick, Weapon and plain Special, by direction (relative to facing) and context. Null = the press does nothing.</summary>
        public abstract MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self);

        // Families without a standalone Special use their forward weapon technique
        // as the on-hit finisher. This leaves their neutral button maps untouched.
        public MoveDef CancelSpecial(Fighter self) =>
            Select(Btn.X, 0, 0, false, self) ?? Select(Btn.S, 1, 0, false, self);

        /// <summary>A named ability move for foes and bosses (ADR-0008); null when the family has none.</summary>
        public virtual MoveDef Ability(string abilityId) => null;

        /// <summary>Every move of the set, for "each move lands on the training bag" tests.</summary>
        public abstract IEnumerable<MoveDef> All { get; }

        /// <summary>
        /// The move to play instead of <paramref name="m"/> when the fighter has no blade (a broken sword or the fists
        /// family); null = no stand-in (the fighter then drops blade moves and keeps the rest).
        /// </summary>
        public virtual MoveDef BareHanded(MoveDef m) => null;

        /// <summary>
        /// The fighter is driven by a legacy AI (no profile, <see cref="AIInputSource.IsProfiled"/>): a Select keeps to the moves that AI always
        /// had (no reference kata, <see cref="MoveDef.profiledOnly"/>), so its fights replay as before.
        /// </summary>
        internal static bool LegacyAi(Fighter self) => self != null && self.input is AIInputSource ai && !ai.IsProfiled;

        /// <summary>Kage's own technique for a press (<see cref="KageArts.Select"/>): each family asks for it before it looks at its own. Null for everybody else.</summary>
        protected MoveDef Taught(Btn b, int fwd, int dy, bool air, Fighter self) => arts?.Select(b, fwd, dy, air, self);

        /// <summary>The family's moves, and after them what Kage adds to it.</summary>
        protected IEnumerable<MoveDef> WithArts(IEnumerable<MoveDef> family) => arts == null ? family : System.Linq.Enumerable.Concat(family, arts.All);

        /// <summary>Copies the shared body moves of <paramref name="from"/> (references).</summary>
        protected void ShareBodyMoves(MoveSet from)
        {
            roll = from.roll; backflip = from.backflip; getUp = from.getUp; getUpFront = from.getUpFront;
            throwGrab = from.throwGrab; throwWhiff = from.throwWhiff;
        }
    }

    /// <summary>
    /// The move sets of one fight (on <see cref="FightContext.MoveSets"/>): each family's set is built the first time a
    /// fighter of that family needs it, then shared by every fighter of the family. A foe's own set is kept apart (<see cref="Own"/>).
    /// </summary>
    public sealed class MoveSets
    {
        readonly Dictionary<string, MoveSet> _sets = new();
        readonly Dictionary<(string family, System.Func<MoveSet, MoveSet> build), MoveSet> _own = new();

        /// <summary>The set of a registered family; null for an unknown or unregistered one.</summary>
        public MoveSet Get(string familyId)
        {
            if (familyId == null) return null;
            if (_sets.TryGetValue(familyId, out var s)) return s;
            var fam = WeaponFamilies.Get(familyId);
            if (fam == null) return null;
            s = fam.build(this);
            if (_taught) KageArts.Teach(s);
            _sets[familyId] = s;
            return s;
        }

        /// <summary>
        /// The set a fighter with <paramref name="style"/> fights with: the style's own set over its family's (Shizuka's iai string),
        /// built once per fight and shared; the family's set when the style plays no button differently (docs/weapon-styles.md).
        /// </summary>
        public MoveSet Get(string familyId, WeaponStyle style)
        {
            var family = Get(familyId);
            if (family == null || style == null || style.buildMoves == null) return family;
            string key = familyId + "+" + style.weaponId;
            if (_sets.TryGetValue(key, out var s)) return s;
            s = style.buildMoves(family);
            _sets[key] = s;
            return s;
        }

        /// <summary>
        /// A character's own set (<see cref="CharacterDef.moveSet"/>), built over his family's once per fight. It is kept by its builder, so
        /// two characters who name the same builder share it, and nobody else of the family ever gets it.
        /// </summary>
        public MoveSet Own(string familyId, System.Func<MoveSet, MoveSet> build)
        {
            var family = Get(familyId);
            if (family == null || build == null) return family;
            if (!_own.TryGetValue((familyId, build), out var s)) _own[(familyId, build)] = s = build(family);
            return s;
        }

        MoveSets _kage;
        bool _taught;

        /// <summary>
        /// Kage's sets: every family's built again for him alone, with his own techniques and their links in it (<see cref="KageArts"/>). The moves he
        /// shares with the family are copies of his own here, so nothing he is taught reaches a foe of the family.
        /// </summary>
        public MoveSets Kage => _taught ? this : _kage ??= new MoveSets { _taught = true };

        /// <summary>The set a character fights with when he holds his own weapon: his own (<see cref="CharacterDef.moveSet"/>), else his family's.</summary>
        public MoveSet For(CharacterDef character) => character.id == KageCharacter.Id && character.moveSet == null ? Kage.Get(character.family) : Own(character.family, character.moveSet);
    }
}
