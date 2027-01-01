using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kage's knockout finishers (<see cref="Finishers"/>). Two things start one on a mini-boss or a sub-boss:
    /// <list type="bullet">
    /// <item><b>The foe is nearly beaten.</b> With its health at <see cref="Finishers.LowHealth"/> or less and in his reach, any attack Kage starts on
    /// the ground becomes the finisher instead (<see cref="FinisherInstead"/>, from <see cref="StartMove"/>).</item>
    /// <item><b>A blow takes its last health</b> anyway (from the air, in a juggle, from range, a throw): it is not knocked out but held, and the
    /// finisher starts as soon as Kage can act (<see cref="TryBeginFinisher"/>).</item>
    /// </list>
    /// The foe is stood on its feet in front of him (<see cref="Pinned"/>), every other blow passes through it, and each blow of the finisher
    /// takes it again on its frame (<see cref="FinisherStep"/>): a stagger, or as the blow says (<see cref="FinisherBlow"/>) onto one knee, flat on
    /// its back, popped upright, shoved away or hauled in, and up again on a beat. Kage keeps the distance the finisher gives him from the foe,
    /// and through its flight (<see cref="FinisherDef.arc"/>: a pole vault, a leap, a vault over the foe) it carries him in the air, clear of
    /// gravity and the deck. The Vanguard Yari's stands his weapon in the deck and fights from it (<see cref="FinisherDef.pillar"/>,
    /// <see cref="PillarStep"/>). The knock-out frame takes what health is left and knocks it out, and a sprite foe falls with
    /// <see cref="SpriteClips.KnockOutLoser"/> (<see cref="FinisherKO"/>); the spear's leaves it slumped on the weapon driven through it into the deck
    /// (<see cref="Impaled"/>, <see cref="FinisherProp"/>). Should the finisher be cut short (a new round, Kage knocked out of it), the foe is
    /// knocked out at once, so a beaten foe always falls. A mini-boss gets a chained execution (<see cref="ChainExecutions"/>), which goes its own way from
    /// here on (Fighter.ChainExecution.cs): cut short before its lethal blow, it lets the foe go.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Seconds a held foe takes to get up again on a finisher's rise.</summary>
        public const float RiseSeconds = .55f;
        /// <summary>Seconds an impaled foe takes to slump onto its knee on the shaft.</summary>
        public const float ImpaleSlumpSeconds = .5f;
        /// <summary>Frames before the knock-out at which he begins to come down on the foe's head and not on its feet, and by which he does.</summary>
        const float AimsFrom = 34f, AimsBy = 12f;

        static readonly Color InkBlack = new(.03f, .025f, .035f, 1f), InkEdge = new(.95f, .93f, .9f, 1f), Crimson = KMath.Hex("#c8102e"),
            CrimsonHot = KMath.Hex("#ff8a8a"), DustColour = new(.62f, .57f, .5f, 1f), SparkHot = KMath.Hex("#fff1c4"), SparkGold = KMath.Hex("#ffb52e"),
            Steel = KMath.Hex("#dfe6f0");

        // On Kage: the finisher he plays, and the foe it holds.
        // Kept across rounds and changes of weapon. Only a finisher he actually starts counts.
        internal string LastMixedFinisher { get; private set; }
        FinisherDef _finisher;
        Fighter _finishing;
        MoveDef _finisherMove;          // its move, which plays on after the knock-out
        FinisherDef _finisherShown;     // its beats and flight, which play on after the knock-out too
        Fighter _finisherFoe;           // the foe it was played on, knocked out or not
        int _finisherBlow, _finisherBeat;
        float _finisherFrom, _finisherDeck, _finisherArcFrom, _landedX, _landedTravel;
        bool _finisherFlying, _finisherLanded;
        bool _yariStands;               // the yari of the Pillar Stance is in the deck, at _yariX
        float _yariX;
        FinisherProp _standing;         // and out of his hands: drawn on its own
        Fighter _weaponIn;              // the foe his weapon is left in: he is without it until it is taken out
        bool _emptyShown;               // and he is drawn so
        // On the foe: who holds it, how the last blow left it, and the shove it is in.
        Fighter _finishedBy;
        FinisherReaction _heldAs, _roseFrom;
        int _heldFrames, _shoveFrame = -1;
        float _heldBlend = 3f, _shoveFrom, _shoveTo;
        // On an impaled foe: the weapon in it, and its slump onto the shaft.
        FinisherProp _prop;
        bool _impaled;
        float _impaleT;
        Pose _impaleFrom, _impaleTo;
        Vector2? _impaleHead;           // metres forward of its feet and up: its head as the weapon goes through it

        /// <summary>The finisher this fighter is playing, or null.</summary>
        public FinisherDef Finisher => _finisher;
        /// <summary>The foe the finisher holds, or null.</summary>
        public Fighter Finishing => _finishing;
        /// <summary>True while Kage's finisher holds this beaten foe on its feet: blows pass through it and it cannot act.</summary>
        public bool Pinned => _finishedBy != null;
        /// <summary>True when the last knock-out was a finisher's: a sprite foe falls with <see cref="SpriteClips.KnockOutLoser"/>.</summary>
        public bool FinisherKO { get; private set; }
        /// <summary>
        /// It was felled where it stood: the finisher ended with next to no push (<see cref="FinisherDef.Fells"/>), so its drawing goes over stiff on its heels
        /// (SpriteFall.cs) instead of flying.
        /// </summary>
        public bool Topples { get; private set; }
        /// <summary>How the last blow of the finisher holding it left this foe.</summary>
        public FinisherReaction HeldAs => _heldAs;
        /// <summary>How it was left before it got up (<see cref="FinisherReaction.Rise"/>): off its knee or off its back.</summary>
        public FinisherReaction RoseFrom => _roseFrom;
        /// <summary>Seconds since it was left so (or since an impaled foe was knocked out), for its drawing.</summary>
        public float HeldSeconds => _impaled ? _impaleT : _heldFrames / 60f;
        /// <summary>True for a foe the spear finisher knocked out: no fall, slumped on the weapon left planted in it (<see cref="FinisherProp"/>).</summary>
        public bool Impaled => _impaled;
        /// <summary>The weapon planted in this impaled foe, or null.</summary>
        public FinisherProp PlantedWeapon => _prop is { Planted: true } ? _prop : null;
        /// <summary>The blood out of this impaled foe, or null.</summary>
        public FinisherBlood Blood => PlantedWeapon?.Blood;
        /// <summary>
        /// True while Kage's own weapon stands in the foe he drove it through (<see cref="PlantedWeapon"/>): his hands are empty, as after a sword
        /// break, until the foe is stood up again or gone.
        /// </summary>
        public bool WeaponLeft => _weaponIn != null && _weaponIn.PlantedWeapon != null || TridentAway;
        /// <summary>He is drawn with empty hands for it: from the end of the finisher, whose own drawing has already let go of it.</summary>
        internal bool WeaponLeftShown => TridentAway ? TridentGoneShown : WeaponLeft && !(state == FState.Attack && move != null && move == _finisherMove);
        /// <summary>The yari Kage has let go of standing in the deck, or null: in his Pillar Stance, while he is up on it.</summary>
        public FinisherProp StandingWeapon => _standing is { Planted: true } ? _standing : null;
        /// <summary>True while a finisher of Kage's carries him through the air (its <see cref="FinisherDef.arc"/>).</summary>
        public bool FinisherFlying => _finisherFlying && state == FState.Attack && move != null && move == _finisherMove;

        bool FinishersOn => Finishers.Enabled && (PresentsCombat || Finishers.InHeadless);

        /// <summary>True while this fighter can start a finisher: Kage, on his feet or about to be, not playing one already.</summary>
        bool CanFinish => isPlayer && _finisher == null && !Pinned && state is not (FState.KO or FState.Thrown or FState.Launched or FState.Down
            or FState.Victory or FState.Ultimate or FState.Intro);

        /// <summary>
        /// Kage starts <paramref name="m"/> (<see cref="StartMove"/>): the finisher's move in its place when a nearly beaten mini-boss or sub-boss is in
        /// his reach (<see cref="Finishers.Target"/>), else null. Only a blow on the ground is swapped, never a roll, a dash or the finisher itself.
        /// </summary>
        MoveDef FinisherInstead(MoveDef m)
        {
            if (m == null || !FinishersOn || !CanFinish || m == _finisherMove || Finishers.IsFinisher(m.id)) return null;
            if (m.airborne || !Grounded || (m.hits.Count == 0 && !m.isThrow)) return null;
            var foe = Finishers.Target(this);
            if (foe == null) return null;
            var def = Finishers.For(this, foe);
            if (def == null) return null;
            foe.HoldFor(this, def);
            TakeFinisher(def, foe);
            return def.move;
        }

        /// <summary>
        /// The blow <paramref name="info"/> has just taken the last health of this fighter (Fighter.Reaction.cs, Fighter.Throw.cs). True when a finisher
        /// now holds it in place of the knock-out; it starts on Kage's next frame that he can act.
        /// </summary>
        bool TryBeginFinisher(in HitInfo info)
        {
            FinisherKO = Topples = false;
            var kage = info.attacker;
            if (WaitsForTheChain(kage)) return true;
            if (kage == null || kage == this || isPlayer || yields || !kage.FinishersOn || !kage.CanFinish || Pinned) return false;
            if (state is FState.Thrown || Mathf.Abs(kage.Pos.x - Pos.x) > Finishers.MaxDistance || !SameFloor(kage)) return false;
            var def = Finishers.For(kage, this);
            if (def == null) return false;
            health = Mathf.Max(health, maxHealth * Finishers.Sliver);      // a sliver on the bar until the knock-out takes it
            HoldFor(kage, def);
            kage.TakeFinisher(def, this);
            kage.QueueForcedMove(def.move);
            return true;
        }

        /// <summary>This foe is held for <paramref name="kage"/>'s finisher: on its feet on the deck, out of any fall, throw or move of its own.</summary>
        void HoldFor(Fighter kage, FinisherDef def)
        {
            FinisherKO = Topples = false;
            if (_victim != null) ReleaseVictim(false);
            _finishedBy = kage;
            HoldForChain(def);
            controlEnabled = false;
            ClearForcedMove();
            float falling = Mathf.Min(0f, rb.linearVelocity.y);
            HoldAs(FinisherReaction.Stagger);   // out of a launch or a fall too: the body stands again
            // longer than the finisher, and the wait for Kage to land: PinnedStep lets it go should it never end
            _stun = def.move.total + 240;
            // it stops where it is; one caught in the air drops to the deck on its own
            rb.linearVelocity = new Vector2(0f, falling);
        }

        /// <summary>
        /// Kage takes on <paramref name="def"/> against <paramref name="foe"/>: he faces it, the fight slows for a breath and the call goes up. Nothing
        /// is moved here: he closes in on it through the wind-up (<see cref="FinisherStep"/>).
        /// </summary>
        void TakeFinisher(FinisherDef def, Fighter foe)
        {
            if (Finishers.IsMixed(def.id)) LastMixedFinisher = def.id;
            _finisher = def;
            _finishing = foe;
            _finisherMove = def.move;
            _finisherShown = def;
            _finisherFoe = foe;
            _finisherBlow = 0;
            _finisherBeat = 0;
            _finisherFlying = _finisherLanded = false;
            foe._impaleHead = null;
            LeaveYari();
            FaceFinished(foe);
            if (def.Chained) { TakeExecution(def, foe); return; }
            if (!PresentsCombat) return;
            if (!Finishers.IsMixed(def.id)) GameFeel.SlowMo(.4f, .35f);    // save it for the last blow of a mixed finish
            GameFeel.Punch(.12f);
            (ctx?.Hud ?? KageGame.I?.Hud)?.Float(foe.Pos + Vector2.up * 2.3f, "FINISH!", KMath.Hex("#FF4B4B"), 1.25f);
        }

        void FaceFinished(Fighter foe)
        {
            if (foe == null) return;
            if (Mathf.Abs(foe.Pos.x - Pos.x) > .01f) SetFacing(Mathf.Sign(foe.Pos.x - Pos.x), true);
            foe.SetFacing(-facing, true);
        }

        /// <summary>Where Kage's feet go for the first blow to land on <paramref name="foe"/>: the finisher's reach short of it, inside the stage.</summary>
        float FinisherSpot(Fighter foe) => foe == null ? Pos.x : FinisherClamp(foe.Pos.x - facing * _finisher.reach);

        float FinisherClamp(float x) => Mathf.Clamp(x, StandMin + .3f, StandMax - .3f);

        void Place(float x)
        {
            rb.position = new Vector2(x, rb.position.y);
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        /// <summary>
        /// Each frame of Kage's finisher move (Fighter.Attack.cs): the blows and beats whose frames have passed land and play, the knock-out last,
        /// and he is carried where the finisher puts him: the drawing's travel, at his distance from the foe, or along its flight. True while it
        /// carries him.
        /// </summary>
        bool FinisherStep(MoveDef m)
        {
            if (m == null || m != _finisherMove) return false;
            var shown = _finisherShown;
            var foe = _finisherFoe;
            if (_moveTicks <= 1)
            {
                // he dashes in through the wind-up, however far the foe was when it started
                FaceFinished(foe);
                _finisherFrom = _finisher != null && !shown.Chained ? FinisherSpot(foe) : Pos.x;
                _finisherBeat = 0;
                _finisherFlying = _finisherLanded = false;
                LeaveYari();
            }
            while (_finisher != null && _finisherBlow < _finisher.blows.Length && _finisher.blows[_finisherBlow] <= moveFrame)
            {
                int i = _finisherBlow++;
                if (_finisher.Chained) SwingExecution(_finisher, i);
                if (foe != null && foe._finishedBy == this && _finisher.blows[i] < _finisher.knockOut) foe.TakeFinisherBlow(this, _finisher, i, false, true);
            }
            while (shown != null && _finisherBeat < shown.beats.Length && shown.beats[_finisherBeat].frame <= moveFrame)
            {
                int n = _finisherBeat++;
                var beat = shown.beats[n];
                if (beat.rise && foe != null && foe._finishedBy == this) foe.HoldAs(FinisherReaction.Rise);
                Vector2 on = foe != null ? foe.Pos + Vector2.up * 1.1f : Pos;
                PlayFinisherCues(beat.cues, foe, on, Fx is { } fx && fx.TryFinisherBeat(shown.id, n, beat.cues, on));
            }
            if (_finisher != null && moveFrame >= _finisher.knockOut) EndFinisher(true);
            if (shown is { Chained: true }) { CarryThroughExecution(shown, foe); return true; }
            if (!PillarStep(m, shown)) CarryThroughFinisher(m, shown, foe);
            return true;
        }

        /// <summary>Frames he takes from the shaft in his fist onto his own flight, up to the end of it.</summary>
        const float LetGoFrames = 10f;

        /// <summary>
        /// The part of a finisher he fights from his weapon standing in the deck (<see cref="FinisherDef.pillar"/>). True while it does. It goes in
        /// where its point is as he drives it down, and stays there. With his hands on it his feet keep to it, so it does not slide; off it, it is
        /// drawn on its own (<see cref="FinisherProp.Stand"/>), and he flies: his fist on the shaft as he whirls round it, then up onto the end
        /// of it and down behind it.
        /// </summary>
        bool PillarStep(MoveDef m, FinisherDef shown)
        {
            var p = shown?.pillar;
            if (p == null || _moveTime < p.stand || _moveTime >= p.pull)
            {
                if (_yariStands) LeaveYari();
                return false;
            }
            if (!_yariStands)
            {
                _yariStands = true;
                _yariX = Pos.x + facing * AheadOf(m, 1f);
            }
            bool off = _moveTime >= p.letGo && _moveTime < p.grab;
            if (off && _standing == null) _standing = FinisherProp.Stand(WeaponId, transform.parent, new Vector2(_yariX, Floor), facing, Sprites != null, rig.baseOrder - 40);
            else if (!off && _standing != null) { _standing.Remove(); _standing = null; }

            float dt = Time.fixedDeltaTime;
            float x = _yariX - facing * AheadOf(m, off ? 0f : 1f);       // where his feet are with his fist, or the point, at the shaft
            if (!off)
            {
                _finisherFlying = false;
                rb.linearVelocity = new Vector2(Mathf.Clamp((FinisherClamp(x) - Pos.x) / dt, -Finishers.DashSpeed, Finishers.DashSpeed), rb.linearVelocity.y);
                return true;
            }
            var at = FinisherDef.At(p.flight, _moveTime);
            x = Mathf.Lerp(x, _yariX - facing * at.gap, KMath.Smooth01(Mathf.InverseLerp(p.hold, p.hold + LetGoFrames, _moveTime)));
            if (!_finisherFlying) _finisherDeck = Mathf.Clamp(Pos.y, Floor, Floor + .02f);
            _finisherFlying = true;
            FlyTo(new Vector2(FinisherClamp(x), _finisherDeck + at.up));
            if (PresentsCombat && ctx?.Camera != null) ctx.Camera.FrameAttack(this, 5f, 0f);
            return true;
        }

        /// <summary>The velocity that has him at <paramref name="want"/> by the end of this physics step, gravity and all.</summary>
        void FlyTo(Vector2 want)
        {
            float dt = Time.fixedDeltaTime;
            var v = (want - rb.position) / dt;
            v.y -= Physics2D.gravity.y * MotionT.gravity * dt;      // the step adds gravity before it moves the body
            rb.linearVelocity = v;
        }

        /// <summary>
        /// Metres his weapon is ahead of his feet, at the grip (0) or the point (1): in the drawing of the frame the finisher has reached, or as his
        /// skeleton holds it.
        /// </summary>
        float AheadOf(MoveDef m, float along)
        {
            if (Sprites is not { } view) return ((along > .5f ? rig.World(B.Sword, BladeTipLocal) : rig.World(B.HandF, Vector2.zero)).x - Pos.x) * facing;
            var (clip, exposure) = view.Shows(m);
            var image = clip.images[clip.At(exposure)];
            return SpriteFighterView.Anchor(clip, along > .5f ? image.Blade_Tip : image.Blade_Hilt, default, 1f, view.Scale).x;
        }

        /// <summary>The yari is no longer in the deck: out of it with him, or gone with the finisher.</summary>
        void LeaveYari()
        {
            _yariStands = false;
            _standing?.Remove();
            _standing = null;
            _finisherFlying = false;
        }

        /// <summary>
        /// Where the finisher has Kage this frame. In its flight he is given the velocity that reaches the arc's point by the end of the physics
        /// step, gravity and all, and comes onto it from where he took off. On the deck the source's hips carry the drawing forward and back and
        /// the game moves him with them, so his feet stay planted, at the finisher's distance from the foe (with gaps, only the drawing's quick
        /// moves: its slow drift is the gaps' to give); once he has landed from its flight he stays where he came down. A gap still to close is
        /// closed at a dash, never in one frame.
        /// </summary>
        void CarryThroughFinisher(MoveDef m, FinisherDef shown, Fighter foe)
        {
            float dt = Time.fixedDeltaTime;
            float travel = 0f;
            var view = Sprites;
            bool keyed = shown != null && shown.gaps.Length > 0;
            if (view?.Clip is SpriteClip clip && clip.id == m.id && clip.travel is { Length: > 0 })
            {
                float scale = view.Scale;
                float At(float frame) => clip.travel[clip.Slot(Mathf.Clamp(frame, 0f, m.total) * clip.frameCount / Mathf.Max(1, m.total))] * scale;
                travel = facing * clip.travel[clip.Slot(view.Exposure)] * scale;
                if (keyed)
                {
                    // A long clip cut from several sources adds up their steps: the finisher's gaps say where he stands, so only the drawing's
                    // quick moves (a lunge's planted feet) carry him, and its slow drift is taken out again
                    float mean = 0f;
                    for (int k = -4; k <= 4; k++) mean += At(_moveTime + k * 8f);
                    travel -= facing * mean / 9f;
                }
            }
            float foeX = foe != null ? foe.Pos.x : Pos.x + facing * (shown?.reach ?? 1f);
            if (shown != null && shown.Flying(_moveTime))
            {
                var at = FinisherDef.At(shown.arc, _moveTime);       // where he is by the end of this step, as the vaults have it (Fighter.MoveHooks.cs)
                float x = foeX - facing * (at.gap + (shown.impale && foe != null ? foe.HeadLead(shown) * KMath.Smooth01(
                    Mathf.InverseLerp(shown.knockOut - AimsFrom, shown.knockOut - AimsBy, _moveTime)) : 0f));
                if (!_finisherFlying)
                {
                    _finisherDeck = Mathf.Clamp(Pos.y, Floor, Floor + .02f);
                    _finisherArcFrom = Pos.x - x;        // he takes off from where he is, and comes onto the arc over its first stretch
                }
                _finisherFlying = true;
                float onto = shown.arc.Length > 1 ? Mathf.InverseLerp(shown.arc[0].frame, shown.arc[1].frame, _moveTime) : 1f;
                x += _finisherArcFrom * (1f - KMath.Smooth01(onto));
                FlyTo(new Vector2(FinisherClamp(x), _finisherDeck + at.up));
                if (PresentsCombat && ctx?.Camera != null) ctx.Camera.FrameAttack(this, shown.Apex + 2.8f, 0f);
                return;
            }
            if (_finisherFlying)
            {
                // down from the flight: he stays where he landed, and the drawing's travel carries on from there
                _finisherFlying = false;
                _finisherLanded = true;
                _landedX = Pos.x;
                _landedTravel = travel;
            }
            float target;
            if (_finisherLanded) target = _landedX + travel - _landedTravel;
            else if (shown != null && shown.gaps.Length > 0) target = FinisherClamp(foeX - facing * FinisherDef.At(shown.gaps, _moveTime).gap) + travel;
            else target = _finisherFrom + travel;
            float dash = shown?.dash ?? Finishers.DashSpeed;
            float speed = Mathf.Clamp((target - Pos.x) / dt, -dash, dash);
            rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
        }

        /// <summary>
        /// At the top of each of Kage's frames: a finisher that is no longer his move (a new round, a state that took him out of it) knocks its foe
        /// out at once. One still queued waits for its first frame.
        /// </summary>
        void FinisherWatch()
        {
            WeaponLeftWatch();
            if (_yariStands && !(state == FState.Attack && move == _finisherMove)) LeaveYari();
            if (_finisher == null) { ExecutionWatch(); return; }
            // on a stage with ledges one of the two may have come down on another floor: there is no finisher between them (Fighter.Floors.cs)
            if (ctx?.Floors != null && _finishing != null && Grounded && _finishing.Grounded && !SameFloor(_finishing))
            {
                if (ForcedMove == _finisher.move) ClearForcedMove();
                EndFinisher(false);
                return;
            }
            if (ForcedMove == _finisher.move) return;
            if (state == FState.Attack && move == _finisher.move) return;
            EndFinisher(false);
        }

        /// <summary>
        /// His weapon left in a foe is out of his hands on the rig at once, and out of his drawing from the end of the finisher; it is back with him as
        /// soon as it no longer stands there. Asked each frame, and again before he is drawn, so no picture shows it twice.
        /// </summary>
        void WeaponLeftWatch()
        {
            if (TridentAway || _tridentHidden) { WatchTridentHands(); return; }         // Ryūjin's trident, thrown (RyujinMoves.Trident.cs)
            if (_weaponIn is not null && !WeaponLeft) { TakeWeaponBack(); return; }      // a foe taken out of the scene has gone with it
            if (_emptyShown || !WeaponLeftShown) return;
            _emptyShown = true;
            RefreshSprites();
        }

        /// <summary>His weapon stays in <paramref name="foe"/>.</summary>
        void LeaveWeaponIn(Fighter foe)
        {
            _weaponIn = foe;
            _emptyShown = false;
            _strikeReach.Clear();
            rig?.SetSwordVisible(false);
        }

        /// <summary>The weapon he left in a foe is in his hands again; nothing when he left none.</summary>
        void TakeWeaponBack()
        {
            if (_weaponIn is null) return;
            _weaponIn = null;
            _emptyShown = false;
            _strikeReach.Clear();
            if (rig == null || SwordBroken) return;
            rig.SetSwordVisible(true);
            Family?.visual?.Attach(rig, WeaponId);
            RefreshSprites();
        }

        /// <summary>The finisher is over: its foe, still held, is knocked out by it, as it was meant to be when it <paramref name="completed"/>.</summary>
        void EndFinisher(bool completed)
        {
            var def = _finisher;
            var foe = _finishing;
            _finisher = null;
            _finishing = null;
            if (!completed && def is { Chained: true })
            {
                // struck out of an execution before its lethal blow: the victim is let go, and nobody is knocked out by a kill that was not made
                if (foe != null && foe._finishedBy == this) foe.LetGoOfExecution();
                EndChain(ChainEnd.Broken);
                return;
            }
            if (foe != null && foe._finishedBy == this) foe.TakeFinisherBlow(this, def, def != null ? def.blows.Length - 1 : -1, true, completed);
        }

        /// <summary>
        /// Blow <paramref name="blow"/> of <paramref name="by"/>'s finisher lands on this held foe: as the blow says, or the knock-out with
        /// <paramref name="last"/>. A knock-out the finisher did not reach (<paramref name="completed"/> false) is an ordinary one.
        /// </summary>
        void TakeFinisherBlow(Fighter by, FinisherDef def, int blow, bool last, bool completed)
        {
            def ??= new FinisherDef { id = "finisher", launch = new Vector2(2f, 3f) };
            Vector2 at = rig != null ? rig.World(B.Chest, Vector2.zero) : Pos + Vector2.up * 1.1f;
            // away from Kage where he stands now: past it, after the chain's vault, that is back toward where he came from
            float side = by != null && Mathf.Abs(Pos.x - by.Pos.x) > .05f ? Mathf.Sign(Pos.x - by.Pos.x) : by != null ? by.facing : -facing;
            Vector2 away = new(side, 0f);
            if (by?.Sprites is { } view && view.Clip?.id == def.id) at = new Vector2(at.x, Mathf.Max(Pos.y + .4f, view.Contact.y));
            if (def.Chained) at.y = Mathf.Min(at.y, Pos.y + 1.55f);        // a spear's point goes out over its head: the wound is in it
            // the knock-out plays the effects of the blow it lands on; one after a pause (the blade cut's, the chain's) only its own
            var fx = def.Blow(blow);
            bool onBlow = !last || (completed && def.blows != null && def.blows.Length > 0 && def.knockOut == def.blows[^1]);
            if (def.Chained) PresentExecution(by, def, blow, fx.cues, at, away, last);
            else Present(by, def, blow, onBlow ? fx.cues : FinisherCue.None, at, away, last);
            if (!last)
            {
                health = Mathf.Max(maxHealth * .001f, health * .55f);      // the bar ticks down with each blow and empties on the last
                HoldAs(fx.reaction);            // the recoil starts again on each blow
                if (fx.push != 0f) Shove(side * fx.push);
                rig?.Squash(.06f);
                return;
            }
            _finishedBy = null;
            _heldForChain = false;
            _shoveFrame = -1;
            FinisherKO = true;
            health = 0f;
            // with another mini-boss for Kage to go on to, this one falls where it stands: thrown, it would land in the next kill. Only the last of a chain flies
            bool goesOn = completed && def.Chained && ChainExecutions.Another(by, this);
            Vector2 launch = goesOn ? new Vector2(.5f, .4f) : def.launch.sqrMagnitude > .01f ? def.launch : new Vector2(2f, 3f);
            Topples = completed && (def.Fells || goesOn);
            var info = new HitInfo
            {
                attacker = by, moveId = def.id, window = -1, contact = at,
                kb = new Vector2(away.x * launch.x, launch.y), chained = goesOn,
            };
            if (def.impale && completed) Impale(by, info, side);
            else KnockOut(info);
            FinisherKO = true;
        }

        /// <summary>
        /// This foe's head as a weapon is driven down through it, metres forward of its feet and up: as its drawing has it (the clip Impaled), else as its
        /// skeleton hangs on the shaft.
        /// </summary>
        Vector2 ImpaleHead
        {
            get
            {
                if (_impaleHead is { } known) return known;
                Vector2 head;
                if (Sprites?.ImpaledHead is { } drawn) head = drawn;
                else if (rig != null && def != null)
                {
                    // where the pose it hangs in has its head: put on, measured and taken off again
                    InitPoses();
                    rig.Apply(ImpaledPoseOf());
                    Vector2 at = rig.World(B.Head, new Vector2(0f, .12f));
                    head = new Vector2((at.x - Pos.x) * facing, at.y - Pos.y);
                    rig.Apply(_display);
                }
                else head = new Vector2(.2f, 1.2f);
                _impaleHead = head;
                return head;
            }
        }

        /// <summary>
        /// Metres further off than its flight says Kage comes down for <paramref name="by"/> to go through this foe's head: a head hangs forward of the
        /// feet, toward him, and a shaft that leans comes down behind it.
        /// </summary>
        float HeadLead(FinisherDef by)
        {
            var head = ImpaleHead;
            return by.pillar != null ? head.x : head.x - LeansOver(head.y);
        }

        /// <summary>Metres the point of a leaning spear is behind where it goes through a head <paramref name="up"/> metres off the deck.</summary>
        static float LeansOver(float up) => up / Mathf.Tan(FinisherProp.Lean * Mathf.Deg2Rad);

        static Pose ImpaledPoseOf()
        {
            var pose = PoseLib.Stance();
            pose.Hip(.02f, -.46f, -8f).Chest(-40f).Neck(14f).Head(32f).FootN(.38f, .13f).FootF(-.3f, .15f, -60f).ArmN(-12f, -26f).ArmF(-18f, -22f);
            return pose;
        }

        /// <summary>
        /// The spear or yari driven down through this foe's head into the deck: in at the crown, out under the jaw. It is knocked out where it stands, no
        /// fall, and hangs on the shaft as its knees give.
        /// </summary>
        void Impale(Fighter by, HitInfo info, float side)
        {
            _prop?.Remove();
            int body = rig != null ? rig.baseOrder : FightBuilder.FoeSortOrder, order = body + FinisherProp.AboveFoe;
            var head = ImpaleHead;
            float over = Pos.x + facing * head.x;
            // the yari straight down, as the drawing drives it (his drawing has let go of it by now: his fists are still where the shaft is); a spear
            // leaning back to where he came from
            _prop = by != null && by._finisherShown?.pillar != null
                ? FinisherProp.Stand(by.WeaponId, transform.parent, new Vector2(over, Floor), by.facing, by.Sprites != null, order, FinisherProp.SlamDepth)
                : FinisherProp.Plant(by?.WeaponId, transform.parent, new Vector2(over + side * LeansOver(head.y), Floor), -side, order);
            // through it from the first picture on: the hit-stop holds that one
            Vector2 half = Sprites?.ImpaledSkull is { } skull ? (skull.crown - skull.skull) / 2f : new Vector2(0f, .12f);
            Vector2 middle = new(over, Pos.y + head.y);
            half.x *= facing;
            _prop.Through(middle - half, middle + half);
            _prop.Bleed(Pos.y + head.y - .12f, side, body, order, Floor);
            by?.LeaveWeaponIn(this);
            _impaled = true;
            _impaleT = 0f;
            InitPoses();
            _impaleFrom = _display.Clone();
            _impaleTo = ImpaledPoseOf();
            rb.linearVelocity = Vector2.zero;
            rb.position = new Vector2(rb.position.x, Mathf.Clamp(rb.position.y, Floor, Floor + .02f));
            KnockOutAs(info, pinned: true);
        }

        /// <summary>An impaled foe's pose (Fighter.Pose.cs): it sags from the blow onto its knee on the shaft and stays there. True while it holds.</summary>
        bool ImpaledPose(float dt)
        {
            if (!_impaled || rig == null || def == null || _impaleFrom == null) return false;
            _impaleT += Mathf.Max(0f, dt);
            Blood?.Tick(dt);
            float u = KMath.Apply(Ease.OutQuad, Mathf.Clamp01(_impaleT / ImpaleSlumpSeconds));
            Pose.Blend(def, _impaleFrom, _impaleTo, u, _display);
            ApplyGrip(_display);
            rig.Apply(_display);
            if (BareRig) rig.SecondaryHeadless(dt);
            else rig.Secondary(dt, Vector2.zero);
            // the shaft goes on through its head as it sinks. A drawn head is only there once it is drawn (ShaftThroughDrawnHead)
            if (Sprites == null) _prop?.Through(rig.World(B.Head, Vector2.zero), rig.World(B.Head, new Vector2(0f, .24f)));
            FadeTrails();
            return true;
        }

        /// <summary>After an impaled foe is drawn: the shaft is hidden in the head of the picture that is on show, not in the one before it.</summary>
        void ShaftThroughDrawnHead()
        {
            if (_impaled && Sprites?.Head is { } drawn) _prop?.Through(drawn.skull, drawn.crown);
        }

        /// <summary>The held foe is left <paramref name="how"/>: its rig blends there at the blow's pace, its drawing shows it (SpriteBridge).</summary>
        void HoldAs(FinisherReaction how)
        {
            // a foe on its knee or its back that is struck again stays there: its drawing does not start going down again
            if (how != _heldAs || how is not (FinisherReaction.Kneel or FinisherReaction.Down)) _heldFrames = 0;
            if (how == FinisherReaction.Rise && _heldAs != FinisherReaction.Rise) _roseFrom = _heldAs;
            _heldAs = how;
            SetState(FState.Hitstun);
            InitPoses();
            switch (how)
            {
                case FinisherReaction.Kneel: _hurt = StoryPoses.Kneel(this); _heldBlend = 7f; break;
                case FinisherReaction.Down: _hurt = _lie; _heldBlend = 12f; break;
                case FinisherReaction.Rise: _hurt = _hurtBody; _heldBlend = RiseSeconds * 60f; break;
                case FinisherReaction.PopUp: _hurt = _hurtHigh; _heldBlend = 3f; break;
                default: _hurt = _hurtBody; _heldBlend = 3f; break;
            }
            rb.linearVelocity = how == FinisherReaction.PopUp ? new Vector2(0f, 3.4f) : Vector2.zero;
        }

        /// <summary>Slides this held foe <paramref name="dx"/> metres along x over <see cref="Finishers.ShoveFrames"/>, inside the stage.</summary>
        void Shove(float dx)
        {
            _shoveFrom = Pos.x;
            _shoveTo = Mathf.Clamp(Pos.x + dx, StandMin + .3f, StandMax - .3f);
            _shoveFrame = 0;
        }

        void ShoveStep()
        {
            if (_shoveFrame < 0) return;
            _shoveFrame = Mathf.Min(_shoveFrame + 1, Finishers.ShoveFrames);
            float x = Mathf.Lerp(_shoveFrom, _shoveTo, KMath.Apply(Ease.OutCubic, _shoveFrame / (float)Finishers.ShoveFrames));
            rb.position = new Vector2(x, rb.position.y);
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (_shoveFrame >= Finishers.ShoveFrames) _shoveFrame = -1;
        }

        /// <summary>
        /// The flash, sparks, hit-stop, shake and sound of a finisher's blow, and its own effects or those of the weapon that deals it
        /// (<see cref="WeaponFx.Finisher"/>). Only the knock-out shakes the screen hard.
        /// </summary>
        void Present(Fighter by, FinisherDef def, int index, FinisherCue cues, Vector2 at, Vector2 away, bool last)
        {
            var blow = def.Blow(index);
            rig?.Flash(Color.white, .95f, 14f);
            JoltSoftParts(default, last ? 1.3f : 1f);
            if (!PresentsCombat || by == null) return;
            GameFeel.Hitstop(last ? def.knockOutHitstop : blow.hitstop);
            GameFeel.Shake(last ? .28f : .1f + .007f * blow.hitstop);
            bool kick = blow.kick || (def.kick && !def.blade), blade = def.blade && !kick && !blow.fist;
            bool own = by.Fx is { } fx && fx.TryFinisher(def.id, Mathf.Max(0, index), last, at, away);
            if (!own) Vfx.I?.HitBurst(at, away, last ? 1.4f : 1f, blade, by.fxMain, by.fxCore, by.fxDark, last);
            // the blow's sound is the weapon in Kage's hands, or his boot
            string key = blade ? by.BladeHitKey(last) : kick ? (last || blow.hitstop > 7 ? "unarmed_kick_heavy" : "unarmed_kick_hit") : last ? "unarmed_punch_heavy" : "unarmed_punch_hit";
            CombatAudio?.PlayAt(at, key, blade ? SfxKind.Slash : last ? SfxKind.HitHeavy : SfxKind.Hit);
            by.PlayFinisherCues(cues, this, at, own);
        }

        /// <summary>
        /// The effects of a finisher's blow or beat (<see cref="FinisherCue"/>), Kage's own: at his feet for a stomp, a plant, a leap or a landing,
        /// on the foe at <paramref name="at"/> for a slash, a yank or the knock-out, and on the deck under it for the quakes. With <paramref name="drawn"/>
        /// his weapon has drawn it all itself, and only the sounds and the screen's shake are left.
        /// </summary>
        void PlayFinisherCues(FinisherCue cues, Fighter foe, Vector2 at, bool drawn = false)
        {
            if (cues == FinisherCue.None || !PresentsCombat) return;
            var vfx = drawn ? null : Vfx.I;
            var audio = CombatAudio;
            Vector2 toward = new(facing, 0f);
            float deck = Floor + .03f, deckUnder = (foe != null ? foe.Floor : Floor) + .03f;
            Vector2 lead = new(Pos.x + facing * .42f, deck);
            Vector2 under = new(foe != null ? foe.Pos.x : at.x, deckUnder);
            bool has(FinisherCue c) => (cues & c) != 0;

            if (has(FinisherCue.Stomp))
            {
                vfx?.Dust(lead, 1.7f, 0f);
                vfx?.Shockwave(lead, 1.7f, DustColour);
                vfx?.GroundCracks(lead.x, 6, .3f, .95f, DustColour, SparkHot, .8f, Floor);
                vfx?.Ring(under, .1f, 1.25f, .07f, DustColour, .38f, true, .2f);
                GameFeel.Shake(.3f);
                audio?.PlayAt(lead, "ultimate_stomp", SfxKind.HitHeavy);
            }
            if (has(FinisherCue.GroundSparks))
                for (int i = 0; i < 12; i++)
                    vfx?.Spark(new Vector2(at.x + Random.Range(-.35f, .35f), Floor + .05f), new Vector2(facing * Random.Range(1.5f, 6f), Random.Range(.8f, 4.5f)),
                        i % 3 == 0 ? SparkHot : SparkGold, Random.Range(.03f, .06f), Random.Range(.25f, .5f));
            if (has(FinisherCue.InkSmear))
            {
                // a sprite set's drawn ink already paints the stroke on the weapon; the rig gets a dark crescent with a lit edge
                if (Ink == null) vfx?.ScytheCrescent(at, Random.Range(-25f, 25f), .85f, facing, InkBlack, InkEdge, InkBlack);
                vfx?.InkBurst(at, InkBlack, .55f);
            }
            if (has(FinisherCue.SlashLine))
                vfx?.SlashLine(at - toward * 1.15f + Vector2.down * .35f, at + toward * .85f + Vector2.up * .3f, Crimson, CrimsonHot, .34f, .095f);
            if (has(FinisherCue.ChainYank))
            {
                vfx?.HookMark(at);
                for (int i = 0; i < 10; i++)
                    vfx?.Spark(at, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(2f, 5f), i % 2 == 0 ? Steel : SparkHot, .04f, Random.Range(.2f, .4f));
                audio?.Play("art_requiem_chains", SfxKind.Clang);
            }
            if (has(FinisherCue.EarthShatter))
            {
                vfx?.QuakeStomp(under, 1.6f, deckUnder - .03f);
                GameFeel.Shake(.3f);
                if (!has(FinisherCue.Stomp)) audio?.PlayAt(under, "wpn_iwakudaki_ground_slam", SfxKind.HitHeavy);
            }
            if (has(FinisherCue.Crater))
            {
                vfx?.QuakeStomp(under, 2.8f, deckUnder - .03f);
                vfx?.Ring(under, .15f, 3.4f, .12f, DustColour, .55f, true, .18f);
                vfx?.GroundCracks(under.x, 10, .6f, 1.9f, SparkGold, SparkHot, 1.2f, deckUnder - .03f);
                vfx?.Dust(under, 2.2f, 0f);
                for (int i = 0; i < 14; i++)
                    vfx?.Puff(under + new Vector2(Random.Range(-.6f, .6f), .1f), new Vector2(Random.Range(-4f, 4f), Random.Range(2f, 7f)), DustColour, Random.Range(.06f, .12f), Random.Range(.5f, .9f));
                GameFeel.Shake(.55f);
                audio?.Play("wpn_iwakudaki_ground_slam", SfxKind.HitHeavy, 1f, .82f);
            }
            if (has(FinisherCue.Debris))
            {
                Vector2 hole = new(_yariStands ? _yariX : lead.x, deck);
                vfx?.GroundCracks(hole.x, 7, .35f, 1.1f, DustColour, SparkHot, .9f, Floor);
                vfx?.Ring(hole, .1f, 1.3f, .08f, DustColour, .38f, true, .2f);
                for (int i = 0; i < 12; i++)
                    vfx?.Puff(hole + new Vector2(Random.Range(-.2f, .2f), .08f), new Vector2(facing * Random.Range(-1f, 3.5f), Random.Range(2.5f, 7f)), DustColour,
                        Random.Range(.05f, .11f), Random.Range(.45f, .8f));
                GameFeel.Shake(.22f);
                audio?.Play("wpn_iwakudaki_ground_slam", SfxKind.HitHeavy, .7f, 1.25f);
            }
            if (has(FinisherCue.Severed))
            {
                // three lines through it, one after the other as it looks, and the two halves of the blow in the air
                for (int i = 0; i < 3; i++)
                {
                    Vector2 d = KMath.Dir(new[] { 14f, -9f, 38f }[i]) * 1.5f;
                    vfx?.SlashLine(at - d, at + d, Crimson, CrimsonHot, .3f + .06f * i, .11f - .02f * i);
                }
                for (int i = 0; i < 18; i++)
                    vfx?.Spark(at, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(2f, 6f), i % 2 == 0 ? Crimson : CrimsonHot, Random.Range(.03f, .055f), Random.Range(.25f, .5f));
                vfx?.InkBurst(at, InkBlack, .7f);
                GameFeel.Punch(.18f);
                GameFeel.ImpactFrame(new Color(1f, .95f, .93f, .5f), 2f / 60f);
                audio?.Play("kind_clang", SfxKind.Clang, .8f, 1.35f);
            }
            if (has(FinisherCue.WindTrail))
            {
                Vector2 c = Pos + Vector2.up * 1.15f + toward * .2f;
                vfx?.PressureArc(c, Vector2.up, .5f, 1.35f, .09f, DustColour, .5f, .7f, 260f);
                for (int i = 0; i < 9; i++)
                {
                    Vector2 d = KMath.Dir(-80f + i * 28f);
                    vfx?.Puff(c + new Vector2(d.x * facing, d.y) * 1.1f, new Vector2(d.y * facing, -d.x) * 1.8f, DustColour, Random.Range(.08f, .14f), .55f);
                }
            }
            if (has(FinisherCue.Dust)) vfx?.Dust(new Vector2(Pos.x, deck), 1.1f, -facing);
            if (has(FinisherCue.SlowMo)) GameFeel.SlowMo(.3f, .3f);
            if (has(FinisherCue.Whoosh)) audio?.Play("kind_swordwhoosh", SfxKind.SwordWhoosh);
            if (has(FinisherCue.Leap))
            {
                vfx?.Dust(new Vector2(Pos.x, deck), 1.3f, 0f);
                audio?.Play("move_jump", SfxKind.Whoosh);
            }
            if (has(FinisherCue.Land))
            {
                vfx?.Dust(new Vector2(Pos.x, deck), 1.5f, 0f);
                vfx?.Ring(new Vector2(Pos.x, deck), .1f, 1.15f, .06f, DustColour, .32f, true, .18f);
                GameFeel.Shake(.12f);
                audio?.Play("move_land_heavy", SfxKind.Land);
            }
            if (has(FinisherCue.Sparks))
                for (int i = 0; i < 16; i++)
                    vfx?.Spark(at, KMath.Dir((facing > 0f ? 0f : 180f) + Random.Range(-60f, 60f)) * Random.Range(2.5f, 7f), i % 3 == 0 ? SparkHot : Tint(i),
                        Random.Range(.03f, .055f), Random.Range(.25f, .5f));
            if (has(FinisherCue.ImpactBurst))
            {
                vfx?.Star(at, 1.15f, Color.white, SparkGold);
                vfx?.Ring(at, .1f, 1.7f, .1f, SparkGold, .36f, true);
                vfx?.Ring(under, .1f, 2.1f, .08f, DustColour, .45f, true, .18f);
                vfx?.Dust(under, 1.9f, 0f);
                GameFeel.Punch(.24f);
                GameFeel.Shake(.45f);
                GameFeel.ImpactFrame(new Color(1f, .97f, .9f, .55f), 2f / 60f);
            }

            Color Tint(int i) => i % 2 == 0 ? fxMain : SparkGold;
        }

        /// <summary>
        /// At the top of each of a held foe's frames: it stays held while its finisher runs, and a shove carries it. Should Kage be gone, or the
        /// finisher outlast the hold, it is knocked out.
        /// </summary>
        void PinnedStep()
        {
            if (_finishedBy == null) return;
            ClearForcedMove();       // a phase's entry move would stand it up again
            _heldFrames++;
            ShoveStep();
            var by = _finishedBy;
            bool lost = by == null || by._finishing != this || by.state == FState.KO;
            if (!lost && state == FState.Hitstun && _stun > 1) return;
            if (_heldForChain)
            {
                // Kage is down or gone, or the hold ran out: the execution is off, and the foe is its own master again
                if (by != null && by._finishing == this) { by._finisher = null; by._finishing = null; by.EndChain(ChainEnd.Broken); }
                LetGoOfExecution();
                return;
            }
            var def = !lost ? by._finisher : null;
            if (!lost) { by._finisher = null; by._finishing = null; }
            TakeFinisherBlow(by, def, -1, true, false);
        }

        /// <summary>Lets an impaled foe off its weapon (a story scene stands it elsewhere), and takes the weapon away.</summary>
        void ReleaseImpale()
        {
            _prop?.Remove();
            _prop = null;
            _impaled = false;
            _impaleHead = null;
            _impaleFrom = _impaleTo = null;
        }

        /// <summary>A new round: no finisher running, none holding this fighter, no weapon left planted in it.</summary>
        void ResetFinisher()
        {
            _finisher = null;
            _finishing = null;
            _finisherMove = null;
            _finisherShown = null;
            _finisherFoe = null;
            _finisherFlying = _finisherLanded = false;
            LeaveYari();
            TakeWeaponBack();
            ResetExecution();
            _finishedBy = null;
            _heldAs = _roseFrom = FinisherReaction.Stagger;
            _heldFrames = 0;
            _shoveFrame = -1;
            ReleaseImpale();
            FinisherKO = Topples = false;
        }
    }
}
