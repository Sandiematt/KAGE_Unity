using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The equipped weapon (ADR-0006): its family (move set, grip, blade, drawing), its level's combat
    /// multipliers, and the attack playback rate they give with the character's move rate. Below them, Kage's own: the effects of the weapon in
    /// his hands (<see cref="WeaponFx"/>).
    /// </summary>
    public partial class Fighter
    {
        /// <summary>The family the equipped weapon fights with.</summary>
        public WeaponFamilyDef Family { get; private set; }
        /// <summary>JS id of the equipped weapon.</summary>
        public string WeaponId { get; private set; }
        public int WeaponLevel { get; private set; } = 1;
        /// <summary>The weapon's damage, speed and reach multipliers at its level, against its family's reference weapon.</summary>
        public WeaponCombat Weapon { get; private set; } = WeaponCombat.One;

        /// <summary>Attack playback rate: the character's move rate × the weapon's speed. 1 = authored frames.</summary>
        public float PlaybackRate => DroppingSword || state == FState.Attack && move != null && move.trueTime ? 1f : MoveRate * Weapon.speed;       // the brothers lose their swords on the same frame, though Rem is the quicker

        /// <summary>True when the family has a blade (every family but the fists).</summary>
        public bool HasBlade => Family == null || Family.HasBlade;

        /// <summary>No blade to fight with: the fists family, a broken sword (SAN-113), or a bokken that lies on the floor of the yard (Fighter.SparHands.cs).</summary>
        bool BareHanded => SwordBroken || !HasBlade || WeaponLeft || HandsOnly;

        /// <summary>The stance's two-handed grip is held: a whole blade held with both hands (katana, heavy tachi, polearm).</summary>
        bool GripHeld => !BareHanded && HeldGrip is GripPose.TwoHand or GripPose.HeavyTwoHand or GripPose.Polearm;

        /// <summary>The family holds a second blade in the near hand (twin blades) and has a blade to hold.</summary>
        public bool Dual => !BareHanded && HeldGrip == GripPose.Dual;

        /// <summary>Where the near hand sits from the far hand when a held-grip pose is split for dual wield (root space, facing right).</summary>
        static readonly Vector2 DualHandOffset = new(0.14f, 0.16f);

        /// <summary>Where the near hand sits from the far hand in a one-handed family's held stance (root space, facing right).</summary>
        static readonly Vector2 OneHandOffset = new(-0.08f, -0.2f);

        Vector2 _bladeTip, _bladeBase;
        bool _bladeSet;
        /// <summary>The blade extension (metres) a parried blow was locked at (Fighter.Parry.cs); 0 when none.</summary>
        float _parryLockExtension;
        bool _parryLockChainArc;
        float _parryLockChainAngle, _parryLockChainBow, _parryLockChainSpin;

        /// <summary>Start of the second edge, on <see cref="NearBladeBone"/>: just past the near fist, or behind the guard of a shaft with an edge at each end.</summary>
        public Vector2 NearBladeBaseLocal => RearEdge ? BehindGuard(Style.rearFrom) : def.fistLocal + Vector2.right * 0.05f;
        /// <summary>Tip of the second edge, on <see cref="NearBladeBone"/>: the same length as the first along the near hand's own axis, or the far end of the shaft.</summary>
        public Vector2 NearBladeTipLocal => RearEdge ? BehindGuard(Style.rearTo) : NearBladeBaseLocal + Vector2.right * BladeReach;

        Vector2 StaticBladeTip => _bladeSet ? _bladeTip : def.bladeTipLocal;

        /// <summary>
        /// Sword-bone local tip of the Blade hit points: the family's blade length x the weapon's reach, plus the move's
        /// current extension along the blade (<see cref="BladeExtension"/>, the chain sickle's lash; less than none for a weapon that swings away from the
        /// camera and is drawn short, the end of Iwakudaki's haymaker).
        /// </summary>
        public Vector2 BladeTipLocal
        {
            get
            {
                Vector2 t = StaticBladeTip;
                float e = BladeExtension;
                return e != 0f ? t + BladeDirLocal * Mathf.Max(e, .05f - BladeReach) : t;
            }
        }

        /// <summary>Sword-bone local direction of the blade line (unit).</summary>
        public Vector2 BladeDirLocal => (StaticBladeTip - BladeBaseLocal).normalized;

        /// <summary>Metres the move has run the Blade line past the blade at the current move time (x the weapon's reach); 0 outside moves that extend.</summary>
        public float BladeExtension => BladeExtensionAt(0f);

        /// <summary>The extension <paramref name="alpha"/> of a logic frame past the current move time (a rendered frame between two logic frames).</summary>
        public float BladeExtensionAt(float alpha)
        {
            // a parried lash (the chain sickle) stays out on the parrier's blade through the hit-stop, then snaps back as it recoils
            if (_parryLockExtension > 0f && _parryCtrl.Mode == DynamicParryController.Role.Attacker) return _parryLockExtension * _parryCtrl.AttackerHold;
            if (state != FState.Attack || move == null || (move.extension.Count == 0 && move.chainArc.Count == 0)) return 0f;
            return move.ExtensionAt(_moveTime + alpha * PlaybackRate) * Weapon.reach;
        }

        /// <summary>
        /// Samples Yamigama's dynamic weighted-chain whip (off-hand to iron weight <c>fundo</c>) in world space for
        /// the current move frame (or locked parry recoil). Returns false when no chain whip arc is active.
        /// </summary>
        public bool TryChainWhipWorld(float alpha, out Vector2 handWorld, out Vector2 weightWorld, out Vector2 ctrlWorld, out float ext)
        {
            handWorld = weightWorld = ctrlWorld = default;
            ext = 0f;
            if (rig == null || def == null) return false;
            var frame = RootFrame.Of(rig.transform);
            if (!frame.Valid) return false;
            float angleDeg, bow, spinDeg;
            if (_parryLockChainArc && _parryLockExtension > 0f && _parryCtrl.Mode == DynamicParryController.Role.Attacker)
            {
                float hold = _parryCtrl.AttackerHold;
                ext = _parryLockExtension * hold;
                angleDeg = _parryLockChainAngle;
                bow = _parryLockChainBow * hold;
                spinDeg = _parryLockChainSpin;
            }
            else if (state == FState.Attack && move != null && move.HasChainArc)
            {
                float t = _moveTime + alpha * PlaybackRate;
                if (!move.ChainAt(t, out float m, out angleDeg, out bow, out spinDeg)) return false;
                ext = m * Weapon.reach;
            }
            else return false;

            handWorld = rig.World(B.HandN, def.fistLocal);
            ComputeChainCurve(frame, frame.ToRoot(handWorld), ext, angleDeg, bow, spinDeg, rig.groundY, out weightWorld, out ctrlWorld);
            return true;
        }

        /// <summary>Evaluates a move's chain whip curve at an exact fractional move time using <see cref="PoseFK"/>.</summary>
        internal bool TryChainWhipPosed(PoseFK fk, RootFrame frame, float at, out Vector2 handWorld, out Vector2 weightWorld, out Vector2 ctrlWorld, out float ext)
        {
            handWorld = weightWorld = ctrlWorld = default;
            ext = 0f;
            if (move == null || !move.HasChainArc || !frame.Valid) return false;
            if (!move.ChainAt(at, out float m, out float angleDeg, out float bow, out float spinDeg)) return false;
            ext = m * Weapon.reach;
            Vector2 handRoot = fk.Point(B.HandN, def.fistLocal);
            handWorld = frame.ToWorld(handRoot);
            ComputeChainCurve(frame, handRoot, ext, angleDeg, bow, spinDeg, rig != null ? rig.groundY : 0f, out weightWorld, out ctrlWorld);
            return true;
        }

        static void ComputeChainCurve(RootFrame frame, Vector2 handRoot, float ext, float angleDeg, float bow, float spinDeg, float groundY, out Vector2 weightWorld, out Vector2 ctrlWorld)
        {
            float effAng = angleDeg + spinDeg;
            Vector2 dir = KMath.Dir(effAng);
            Vector2 perp = new(-dir.y, dir.x);
            Vector2 weightRoot = handRoot + dir * ext;
            Vector2 ctrlRoot = handRoot + dir * (ext * 0.52f) + perp * bow;
            weightWorld = frame.ToWorld(weightRoot);
            ctrlWorld = frame.ToWorld(ctrlRoot);
            float floor = groundY + 0.05f;
            if (weightWorld.y < floor) weightWorld.y = floor;
            if (ctrlWorld.y < floor) ctrlWorld.y = floor;
        }

        /// <summary>Quadratic Bezier point along a chain curve.</summary>
        public static Vector2 ChainBezier(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * c + t * t * b;
        }

        /// <summary>World tip of the currently active weapon strike (follows Yamigama's weighted chain on whip windows, else the blade tip).</summary>
        public Vector2 ActiveWeaponTipWorld(HitWindow w = null)
        {
            bool whip = w != null ? w.chainWhip : (state == FState.Attack && move != null && move.HasChainArc && BladeExtension > 0.05f);
            if (whip && TryChainWhipWorld(0f, out _, out var weight, out _, out float ext) && ext > 0.02f) return weight;
            return rig.World(B.Sword, BladeTipLocal);
        }

        /// <summary>
        /// Sword-bone local start of the Blade hit points: the guard. A polearm's line starts a little behind its lead
        /// hand, so a foe closer than the hand is met by the shaft instead of being passed by the point.
        /// </summary>
        public Vector2 BladeBaseLocal => _bladeSet ? _bladeBase : def.bladeBaseLocal;

        /// <summary>Metres from guard to the last Blade hit point of the blade itself (the extension isn't counted).</summary>
        public float BladeReach => (StaticBladeTip - def.bladeBaseLocal).magnitude;

        MoveSets _ownSets;

        /// <summary>
        /// Equips a weapon: its family (by its JS base, ADR-0006) gives the move set, grip, blade and drawing, its
        /// level the multipliers. Null = the reference weapon of the character's family. A weapon whose family isn't
        /// registered yet falls back to the character's family, then to the katana. A move in progress is dropped.
        /// </summary>
        public void EquipWeapon(string weaponId, int level = 1)
        {
            var fam = WeaponFamilies.Get(WeaponFamilies.FamilyIdOf(weaponId));
            if (fam == null)
            {
                fam = WeaponFamilies.Get(Character?.family) ?? WeaponFamilies.Get(WeaponFamilies.Katana);
                if (weaponId != null && WeaponFamilies.FamilyIdOf(weaponId) != fam.id)
                    Debug.LogWarning($"{FighterId ?? fighterName}: weapon '{weaponId}' has no registered family yet; fighting with the {fam.id} set");
            }
            bool chosen = weaponId != null;              // a weapon picked for this fighter, not its family's reference by default
            weaponId ??= fam.referenceWeapon;

            DropFx();                                    // what the old weapon has in the air goes with it
            if (state == FState.Attack) SetState(FState.Idle);
            TakeWeaponBack();                            // the one he left in a foe is no longer the one he fights with
            bool offTheFloor = HandsOnly;                // the bokken he lost at the middle of the spar
            TakeBokkenBack();
            if (Family != null && Family != fam) Family.visual?.Detach(rig);
            Family = fam;
            WeaponId = weaponId;
            WeaponLevel = Mathf.Max(1, level);
            Weapon = WeaponStats.Combat(weaponId, WeaponLevel);
            // the weapon's attack pattern (docs/weapon-styles.md): the player's own equipped weapon only. A foe with no weapon of its own is
            // handed its family's reference weapon (a Footman's "kagetsu") and must keep fighting exactly as its family does.
            Style = chosen && isPlayer ? WeaponStyles.Of(weaponId) : null;
            WeighLevels();                               // a slow weapon's levels go into its weight, not its speed (Fighter.HeldBlows.cs)
            ResetStyleState();
            var buttons = (weaponId == "iwakudaki" || weaponId == "nichirin") && input is AIInputSource ai && ai.UsesPatterns ? WeaponStyles.Of(weaponId) : Style;
            if (weaponId == "bokken") buttons = BokkenMoves.Buttons;
            var sets = ctx != null ? ctx.MoveSets : _ownSets ??= new MoveSets();
            // Kage fights with a copy of the family's set that has his own techniques in it (KageArts.cs); the practice sword is the brothers' form alone
            if (CharacterId == KageCharacter.Id && weaponId != "bokken" && !MoveSet.LegacyAi(this)) sets = sets.Kage;
            moves = Character?.moveSet != null && fam.id == Character.family ? sets.For(Character) : sets.Get(fam.id, buttons);
            SetBlade();
            _strikeReach.Clear();
            _strikeExtent.Clear();
            AttachVisual();
            if (CharacterId == KageCharacter.Id) Ink?.Clear();
            var palette = CharacterId == KageCharacter.Id ? WeaponLook.For(weaponId) : Style?.look;
            if (_trailBlade is MotionTrail bladeTrail) bladeTrail.SetWeaponLook(palette, fxMain, fxCore);
            if (_trailBladeN is MotionTrail nearTrail) nearTrail.SetWeaponLook(palette, fxMain, fxCore);
            if (CharacterId == KageCharacter.Id)
            {
                if (_trailFist is MotionTrail hand) hand.SetWeaponLook(palette, fxMain, fxCore);
                if (_trailFootN is MotionTrail nearFoot) nearFoot.SetWeaponLook(palette, fxMain, fxCore);
                if (_trailFootF is MotionTrail farFoot) farFoot.SetWeaponLook(palette, fxMain, fxCore);
            }
            if (SwordBroken) rig.SetSwordVisible(false);
            else if (offTheFloor) rig.SetSwordVisible(true);
            RefreshSprites();
            _ = Fx;                                      // takes up the new one's effects, where a fight is shown
        }

        /// <summary>
        /// The Blade hit points run from the guard to bladeLength × reach along the drawn blade. Within a millimetre
        /// of the drawn blade they use it exactly (Kagetsu at level 1 hits from the same points as always).
        /// </summary>
        void SetBlade()
        {
            Vector2 b = def.bladeBaseLocal, t = def.bladeTipLocal;
            float drawn = (t - b).magnitude;
            float want = Character != null && Character.bladeLength > 0f ? Character.bladeLength : (Style is { bladeLength: > 0f } ? Style.bladeLength : Family.bladeLength) * Weapon.reach;     // a character's own blade, Raikon's painted tachi (SAN-107)
            bool polearm = HeldGrip == GripPose.Polearm;
            bool ledgerSickle = WeaponId == Kasane.WeaponId;
            _bladeSet = Family.HasBlade && drawn > 0f && (polearm || ledgerSickle || Mathf.Abs(want - drawn) > 1e-3f);
            // a polearm's line is its straight shaft (the katana's blade is drawn with a slight curve)
            Vector2 dir = polearm ? KMath.Dir(def.bladeBindAngle) : (t - b) / drawn;
            _bladeTip = _bladeSet ? b + dir * want : t;
            _bladeBase = polearm ? b - dir * 0.38f : b;
            // Kasane's close cut can cross the defender with the grip after a vault.
            if (ledgerSickle) _bladeBase = dir * ChainVisual.PommelEnd;
        }

        /// <summary>
        /// Final touches on a posed hand grip: no handle to hold or a family that holds the weapon one-handed lets go;
        /// a polearm holds its hands wide apart (<see cref="Pose.PolearmSpacing"/>), the heavy cleaver grip a hand apart
        /// (<see cref="Pose.HeavySpacing"/>), and a polearm's point never dips below the
        /// floor (a low guard or a sweep tilts the shaft up instead of driving it into the ground).
        /// </summary>
        void ApplyGrip(Pose p) => ApplyGrip(p, state == FState.Attack && move is { airborne: true });

        /// <param name="air">In the air there is no floor to keep the point off: a dive may point below his feet.</param>
        void ApplyGrip(Pose p, bool air)
        {
            if (!GripHeld)
            {
                // no handle to hold, or a family that holds its weapon(s) one-handed; a dual wielder's hands split and
                // each holds a blade (the near blade is posed with the pose)
                bool dual = Dual;
                if (dual) p.SplitHands(DualHandOffset);
                else if (HeldGrip == GripPose.OneHand && !BareHanded) p.SplitHands(OneHandOffset);     // the near hand holds the chain's loose end
                p.grip = false;
                p.dual = dual;
                return;
            }
            bool polearm = HeldGrip == GripPose.Polearm;
            bool heavy = HeldGrip == GripPose.HeavyTwoHand;
            if (!p.hasCustomGrip)
            {
                float spacing = polearm ? Pose.PolearmSpacing : heavy ? Pose.HeavySpacing : Pose.GripSpacing;
                float pommel = polearm ? Pose.PolearmPommel : heavy ? Pose.HeavyPommel : Pose.GripPommel;
                if (p.gripSpacing != spacing || p.gripPommel != pommel) { p.gripSpacing = spacing; p.gripPommel = pommel; p.MarkDirty(); }
            }
            if (!air && (polearm || (Family != null && Family.keepPointOffFloor)) && p.ik[(int)Limb.ArmF])
            {
                const float floor = 0.05f;
                p.Resolve(def);       // bakes the arm angles; the shaft's drawn direction is their sum
                float len = Mathf.Max(0.25f, BladeReach + 0.08f + p.shaftSlide);
                float y0 = p.target[(int)Limb.ArmF].y;
                float deg = p.a[(int)B.Hips] + p.a[(int)B.Chest] + p.a[(int)B.ArmFU] + p.a[(int)B.ArmFL] + p.a[(int)B.HandF] + p.a[(int)B.Sword] + def.bladeBindAngle;
                float ang = deg * Mathf.Deg2Rad;
                if (y0 + len * Mathf.Sin(ang) < floor)
                {
                    float asin = Mathf.Asin(Mathf.Clamp((floor - y0) / len, -1f, 1f));
                    p.hasSwAbs = true;
                    p.swAbs = KMath.Wrap((Mathf.Cos(ang) >= 0f ? asin : Mathf.PI - asin) * Mathf.Rad2Deg);
                    p.MarkDirty();
                }
            }
        }

        // =====================================================================================
        //  THE WEAPON'S OWN EFFECTS (WeaponFx): Kage's, while a fight is presented. Nothing here changes the fight
        // =====================================================================================
        const string EmptyHandsFx = "fists";

        WeaponFx _fx;
        string _fxOf;                       // the weapon they were asked for; null: not yet
        MoveDef _fxMove;                    // the move they have been told of, and the state entry it began in
        int _fxEntry, _fxLast;              // and the last frame of its last hit window, -1 without one
        ulong _fxOpen;                      // its hit windows that are live, a bit each
        SwingFx[] _fxSwings;                // each as it was on its last live frame
        bool _fxDone;                       // it ended as it was meant to, short of its last frame: on landing
        MoveDef _fxStrokeOf;                // the move OwnsStroke was last asked for, and the answer
        bool _fxStroke;
        Vfx.ThrownFx _thrownFx;             // his trident or his moon, while it is out there
        bool _fxShown, _fxParried;          // the weapon has drawn the contact being resolved; the last parry
        int _fxQuakeEntry, _fxQuakeTick = -1;
        bool _fxQuake;

        /// <summary>
        /// The effects of the weapon in Kage's hands: "fists" while they are empty, the weapon is broken, or it stands in the foe he finished with it (from
        /// when he is drawn without it). Null for everyone else, for a weapon that has none of its own, and while nobody is shown the fight.
        /// </summary>
        public WeaponFx Fx
        {
            get
            {
                if (CharacterId != KageCharacter.Id || Vfx.I == null || !PresentsCombat) return null;
                string of = !HasBlade || SwordBroken || WeaponLeftShown ? EmptyHandsFx : WeaponId;
                if (of != _fxOf)
                {
                    DropFx();
                    _fxOf = of;
                    _fx = WeaponFx.For(this, of);
                    _fx?.TryEquip();
                }
                return _fx;
            }
        }

        /// <summary>He lets go of the weapon's effects: another weapon, a new round, or he is gone. Asked for again (<see cref="Fx"/>), they start afresh.</summary>
        internal void DropFx()
        {
            _thrownFx?.Drop();
            if (_fx != null && Vfx.I != null)       // with the stage gone, what they made goes with it
            {
                EndFxMove(null);
                _fx.TryUnequip();
            }
            _fx = null;
            _fxOf = null;
            _fxMove = null;
            _fxStrokeOf = null;
            _fxOpen = 0;
        }

        /// <summary>After his picture is drawn: <paramref name="dt"/> is his own time since the last one, <paramref name="real"/> the real time.</summary>
        internal void DrawFx(float dt, float real)
        {
            if (PresentsCombat && Vfx.I != null && moves is RyujinMoves or NisshokuMoves) (_thrownFx ??= new Vfx.ThrownFx()).Tick(this, real);      // what is out of his hands, whatever is in them
            if (Fx is not { } fx) return;
            WatchFxMove();                          // a knock-out ends his frames before StyleTick sees it
            fx.TryTick(dt, real, _fxMove != null);
        }

        /// <summary>Each of his frames, after his state has moved on (<see cref="StyleTick"/>).</summary>
        void FxStep()
        {
            if (Fx != null) WatchFxMove();
        }

        /// <summary>A foot comes down in his run, with its thud (<see cref="UpdateGait"/>).</summary>
        void FxFootfall()
        {
            if (state == FState.Run && Fx is { } fx) fx.TryStep(DrawnFoot(), Style?.heavyStep == true ? 0.45f : 0.3f);
        }

        /// <summary>The drawn foot that is down, on the deck; ahead of his hips where the drawing does not say.</summary>
        Vector2 DrawnFoot()
        {
            if (Sprites == null) return new Vector2(Pos.x + facing * 0.2f, Pos.y);
            bool right = Sprites.Point(SpritePoint.FootR, out var r, out _), left = Sprites.Point(SpritePoint.FootL, out var l, out _);
            if (!right && !left) return new Vector2(Sprites.X + facing * 0.2f, Pos.y);
            return new Vector2(!left || (right && r.y <= l.y) ? r.x : l.x, Pos.y);
        }

        // ---- a move of his ----
        void BeginFxMove(MoveDef m)
        {
            if (Fx is not { } fx) return;
            _fxMove = m;
            _fxEntry = _stateEntries;
            _fxOpen = 0;
            _fxDone = false;
            _fxLast = -1;
            foreach (var w in m.hits) _fxLast = Mathf.Max(_fxLast, w.to);
            if (_fxSwings == null || _fxSwings.Length < m.hits.Count) _fxSwings = new SwingFx[Mathf.Max(8, m.hits.Count)];
            fx.TryMoveStart(m);
        }

        /// <summary>He is no longer in the move they were told of: struck, turned aside, thrown, or away in a dash.</summary>
        void WatchFxMove()
        {
            if (_fxMove != null && !(state == FState.Attack && move == _fxMove && _stateEntries == _fxEntry)) EndFxMove(null);
        }

        /// <summary>
        /// The move is over for his weapon's effects. It was cut when he was struck or turned aside out of it, or left it, for <paramref name="next"/> or a
        /// dash, with blows of it still to come.
        /// </summary>
        void EndFxMove(MoveDef next)
        {
            var m = _fxMove;
            _fxMove = null;
            _fxStrokeOf = null;
            if (m == null || _fx == null || Vfx.I == null) return;
            for (int i = 0; _fxOpen != 0 && i < m.hits.Count; i++) CloseSwing(m, i);
            bool struck = state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO;
            bool played = moveFrame > _fxLast || (next != null && (next == m.onContact || next == m.then));
            _fx.TryMoveEnd(m, !(_fxDone || moveFrame >= m.total - 1 || (played && !struck)));
        }

        /// <summary>
        /// Each frame of a move, with the rig posed on it: the hit windows just over end their swing, those just live begin one, and each live one goes on.
        /// </summary>
        void FxSwings(MoveDef m)
        {
            if (_fxMove != m || Fx is not { } fx || _fxMove == null) return;
            int count = Mathf.Min(m.hits.Count, 64);
            for (int i = 0; _fxOpen != 0 && i < count; i++)
                if (!Touches(m.hits[i].from, m.hits[i].to)) CloseSwing(m, i);
            for (int i = 0; i < count; i++)
            {
                var w = m.hits[i];
                // a quick move may pass over the window's first frame, and a short window whole: Touches counts every frame passed
                if (!Touches(w.from, w.to)) continue;
                bool begins = (_fxOpen & 1UL << i) == 0;
                _fxSwings[i] = DrawnSwing(m, w, i, begins ? Vector2.zero : _fxSwings[i].dir);
                if (begins)
                {
                    _fxOpen |= 1UL << i;
                    fx.TrySwing(_fxSwings[i]);
                }
                fx.TrySwingFrame(_fxSwings[i]);
            }
        }

        void CloseSwing(MoveDef m, int i)
        {
            if ((_fxOpen & 1UL << i) == 0) return;
            _fxOpen &= ~(1UL << i);
            bool landed = false;
            foreach (var (w, _) in _hitLog) if (w == m.hits[i]) { landed = true; break; }
            _fx.TrySwingEnd(_fxSwings[i], landed);
        }

        // ---- where the drawing has the blow ----
        /// <summary>The picture that shows a move at the frame the fight has reached, where it will stand. It may not be drawn yet.</summary>
        readonly struct Drawing
        {
            readonly SpriteClip _clip;
            readonly int _slot;
            readonly Vector2 _feet;
            readonly float _facing, _scale;
            public readonly SpriteDrawing image;

            public Drawing(SpriteClip clip, float exposure, Vector2 feet, float facing, float scale)
            {
                (_clip, _slot, _feet, _facing, _scale) = (clip, clip.Slot(exposure), feet, facing, scale);
                image = clip.images[clip.drawings[_slot]];
            }

            public Vector2 At(float[] uv) => SpriteFighterView.Anchor(_clip, uv, _feet, _facing, _scale);
            public Vector2 At(Vector2 uv) => At(image.pivot) + new Vector2(_facing * (uv.x - image.pivot[0]) * _clip.cellWidth, (uv.y - image.pivot[1]) * _clip.cellHeight)
                * (_scale / _clip.sprites[0].pixelsPerUnit);

            // Of the cell's height, 3.26 m: what counts as a movement of the blade and not its settling.
            const float Moves = .06f, Turns = .04f;

            /// <summary>
            /// The way the striking part came into this picture: a blade its last step, a fist or a boot its whole way out, as it is there a picture or two
            /// before it lands. Zero when it hardly moved.
            /// </summary>
            public Vector2 Into(bool off, bool limb)
            {
                Vector2 way = default;
                for (int back = 1; back <= 9 && way.sqrMagnitude < (limb ? .2f * .2f : Moves * Moves); back++)
                {
                    var d = Step(back, off, limb);
                    if (d.sqrMagnitude > way.sqrMagnitude) way = d;
                }
                return way.sqrMagnitude > Moves * Moves ? way.normalized : Vector2.zero;
            }

            /// <summary>A blade's way turns with its arc. Once the cut is out the arm only settles, often backwards: then it stays as it <paramref name="was"/>.</summary>
            public Vector2 Onward(bool off, Vector2 was)
            {
                var d = Step(1, off, false);
                return d.sqrMagnitude > Turns * Turns && Vector2.Dot(d.normalized, was) > -.2f ? d.normalized : was;
            }

            Vector2 Step(int back, bool off, bool limb)
            {
                float[] a = Part(_slot - back, off, limb), b = Part(_slot, off, limb);
                return a is { Length: >= 2 } && b is { Length: >= 2 }
                    ? new Vector2((b[0] - a[0]) * _facing * _clip.cellWidth / _clip.cellHeight, b[1] - a[1]) : Vector2.zero;
            }

            float[] Part(int slot, bool off, bool limb)
            {
                var at = _clip.images[_clip.drawings[Mathf.Clamp(slot, 0, _clip.drawings.Length - 1)]];
                return limb ? at.contact : off ? at.Off_Tip : at.Blade_Tip;
            }
        }

        Drawing DrawnBlow(MoveDef m, HitWindow w)
        {
            var (clip, exposure) = Sprites.Shows(m);
            float slide = Sprites.Slide;
            if (w != null && clip.Live((int)exposure))
            {
                // the step the picture is about to take towards the hit point (SpriteBridge.Slip)
                float gap = Sprites.Gap(m, w, clip, (int)exposure);
                if (clip.strikes.Length < m.hits.Count) foreach (var other in m.hits) gap = Mathf.Max(gap, Sprites.Gap(m, other, clip, (int)exposure));
                slide = Mathf.Clamp(gap, 0f, SpriteBridge.MaxSlide);
            }
            // the picture is drawn somewhere between here and where this step takes him
            Vector2 stands = Pos + rb.linearVelocity * (Time.fixedDeltaTime * .5f);
            return new Drawing(clip, exposure, stands + new Vector2(slide * rig.facing, 0f), rig.facing, Sprites.Scale);
        }

        static bool SamePlace(float[] a, float[] b) =>
            a is { Length: >= 2 } && b is { Length: >= 2 } && Mathf.Abs(a[0] - b[0]) + Mathf.Abs(a[1] - b[1]) < 1e-4f;

        /// <summary>A swing as this frame's picture has it. <paramref name="was"/> is the way it went a frame ago, zero as it begins.</summary>
        /// <param name="slides">The picture steps out to the window's hit point. Not one that hits nothing (<see cref="FinisherDef.strokes"/>).</param>
        SwingFx DrawnSwing(MoveDef m, HitWindow w, int index, Vector2 was, bool slides = true)
        {
            Vector2 grip, tip, dir;
            var part = w.points is { Length: > 0 } ? w.points[0] : HitPoint.Blade;
            if (Sprites == null)
            {
                StrikeSegment(part, w, out grip, out tip);
                dir = StrikeTravelFromPose(part, w, tip);
            }
            else
            {
                var shown = DrawnBlow(m, slides ? w : null);
                var image = shown.image;
                bool off = SamePlace(image.contact, image.Off_Tip), limb = !off && !w.sword && !SamePlace(image.contact, image.Blade_Tip);
                if (limb)
                {
                    tip = shown.At(image.contact);
                    if (JointAbove(image, out var joint)) grip = shown.At(joint);
                    else
                    {
                        // a set without his joints: as long as his limb is, the way it points on the skeleton
                        StrikeSegment(part, w, out var a, out var b);
                        grip = tip - (b - a);
                    }
                }
                else
                {
                    grip = shown.At(off ? image.Off_Hilt : image.Blade_Hilt);
                    tip = shown.At(off ? image.Off_Tip : image.Blade_Tip);
                }
                dir = was == Vector2.zero ? shown.Into(off, limb) : limb ? was : shown.Onward(off, was);
            }
            if (dir.sqrMagnitude < 1e-8f) dir = ImpactDirection(new HitInfo { w = w, strikeVector = w.strikeVector }, facing);
            return new SwingFx(m, w, index, grip, tip, dir.normalized, facing);
        }

        static readonly (SpritePoint end, SpritePoint joint)[] Limbs =
        {
            (SpritePoint.HandR, SpritePoint.ElbowR), (SpritePoint.HandL, SpritePoint.ElbowL), (SpritePoint.FootR, SpritePoint.KneeR), (SpritePoint.FootL, SpritePoint.KneeL),
            (SpritePoint.KneeR, SpritePoint.Hips), (SpritePoint.KneeL, SpritePoint.Hips),
        };

        /// <summary>The joint above the hand, boot or knee that is at the picture's contact, in cell coordinates. False for a set without those points.</summary>
        static bool JointAbove(SpriteDrawing image, out Vector2 joint)
        {
            joint = default;
            float near = float.MaxValue;
            Vector2 contact = new(image.contact[0], image.contact[1]);
            foreach (var (end, above) in Limbs)
            {
                if (!image.Point(end, out var at, out _) || !image.Point(above, out var root, out _)) continue;
                float d = (at - contact).sqrMagnitude;
                if (d < near) (near, joint) = (d, root);
            }
            return near < float.MaxValue;
        }

        // ---- the shared effects his weapon may draw in its own way. True: it has ----
        /// <summary>His weapon draws this move's strokes itself (<see cref="WeaponFx.OwnStroke"/>).</summary>
        internal bool OwnsStroke(MoveDef m)
        {
            if (m == null || Fx is not { } fx) return false;
            if (_fxStrokeOf != m) (_fxStrokeOf, _fxStroke) = (m, fx.TryOwnStroke(m));
            return _fxStroke;
        }

        /// <summary>His weapon draws his footfalls and landings itself (<see cref="WeaponFx.OwnSteps"/>).</summary>
        internal bool OwnsSteps => Fx is { } fx && fx.TryOwnSteps();

        /// <summary>His weapon draws this frame of the dash itself (<see cref="WeaponFx.Dash"/>).</summary>
        bool OwnsDash(int frame) => Fx is { } fx && fx.TryDash(frame, facing * _dashDir, Grounded);

        bool OwnsTrait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait is "opening" or "brace" or "pull" or "charge" or "spend" or "chargeLost" or "catch" or "place" or "placeCut") PlayRareTrait(trait, at);
            return Fx is { } fx && fx.TryTrait(trait, at, dir, amount);
        }

        bool OwnsMoveFx(FxKind kind, MoveDef m, int frame, Vector2 at) => Fx is { } fx && fx.TryMoveFx(kind, m, frame, at);

        /// <summary>His own weapon struck it, out of his hands: Ryūjin's trident and the lightning round it, the moon of Nisshoku.</summary>
        static bool FromOutThere(in HitInfo info) => info.origin == HitOrigin.Projectile && (ReferenceEquals(info.w, RyujinMoves.Skewer) || ReferenceEquals(info.w, RyujinMoves.Spark) ||
            ReferenceEquals(info.w, RyujinMoves.Drag) || ReferenceEquals(info.w, NisshokuMoves.OrbitCut) || ReferenceEquals(info.w, NisshokuMoves.Implosion));

        /// <summary>A blow of the move he is in landed or met a guard: not a kunai, a wave or a throw.</summary>
        bool OwnsContact(in HitInfo info, bool guarded, Vector2 at, bool counter)
        {
            if (ReferenceEquals(info.w, EclipseWave)) return Fx != null;          // the wave of a Total Eclipse is its own picture (Fighter.Nisshoku.cs)
            bool thrown = FromOutThere(info);
            if (Fx is not { } fx || !thrown && (state != FState.Attack || move == null || move.isThrow || info.origin != HitOrigin.Melee || !move.hits.Contains(info.w))) return false;
            Vector2 dir = ImpactDirection(info, thrown && info.kb.x != 0f ? Mathf.Sign(info.kb.x) : facing);
            return guarded ? fx.TryGuarded(info, at, dir) : fx.TryHit(info, at, dir, info.w.heavy || info.w.launch || info.crit || counter);
        }

        /// <summary>
        /// His weapon or his fist meets the deck at <paramref name="at"/>. One landing may bring a shock ring, the hammer's own cue and the tremor on one
        /// frame: the weapon is asked once, with the tremor's radius where there is one, and the answer holds for all of them.
        /// </summary>
        internal bool OwnsQuake(Vector2 at, float radius)
        {
            if (Fx is not { } fx) return false;
            if (_fxQuakeEntry == _stateEntries && _fxQuakeTick == _moveTicks) return _fxQuake;
            (_fxQuakeEntry, _fxQuakeTick) = (_stateEntries, _moveTicks);
            if (state == FState.Attack && move != null)
            {
                if (Style is { HasQuake: true })
                    foreach (var q in Style.quakes)
                        if (q.moveId == move.id && Passed(q.frame)) { radius = Style.quakeRadius; at.x = Pos.x + facing * q.ahead; }
                if (Sprites != null && move.hits.Count > 0)
                {
                    var shown = DrawnBlow(move, null);
                    var blow = shown.At(shown.image.contact);
                    if (blow.y < Pos.y + .7f) at.x = blow.x;        // it is down there in the picture
                }
            }
            return _fxQuake = fx.TryTrait("quake", new Vector2(at.x, Floor), Vector2.up, radius);
        }
    }
}
