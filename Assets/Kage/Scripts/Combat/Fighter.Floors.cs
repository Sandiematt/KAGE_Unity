using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which floor is under this fighter, and the ways between the floors of an arena with ledges (SAN-315, ADR-0018).
    /// <para><b>The hard rule.</b> A fight without ledges has no <see cref="FightContext.Floors"/>. There <see cref="Floor"/> is the constant 0, every branch in this
    /// file and every one that asks for <see cref="Ledges"/> is passed by, and the fight is the one it was before there were ledges, to the bit.</para>
    /// <list type="bullet">
    /// <item><b>Standing on a ledge.</b> Once a frame, before anything else, he settles for each ledge whether it holds him (<see cref="FloorTick"/>): it does while his
    /// feet are over it and at its top or higher. So he jumps up through it, stands on it, and falls the moment his feet are past its end.</item>
    /// <item><b>Off the edge.</b> No state of the ground goes on in the air: he falls, with his second jump and his air dash still to use.</item>
    /// <item><b>Dropping through.</b> Crouched, a press of jump. Or Down twice, which a gamepad has instead (up on the stick is its jump).</item>
    /// <item><b>Climbing</b> (<see cref="FState.Climb"/>). Up at a climb takes hold of it, on the ground or in the air; held sideways on the ground it is a jump, as
    /// anywhere. Up and Down move him, and at the top he swings himself onto the ledge. Jump on its own key or the dash button lets go, with a side held he leaps
    /// that way. Only who <see cref="climbs"/> does any of it: a foe that took hold by a stray jump would hang there until SAN-340 teaches it.</item>
    /// <item><b>Struck on a climb</b> he is off his feet like anybody in the air, and is launched off it.</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Metres past the end of a ledge at which his feet no longer stand on it, at body scale 1: a little less than half his body.</summary>
        const float StandsPast = .14f;
        /// <summary>A ledge takes him up from this little under its top, and keeps him until he is <see cref="ArenaFloors.Slack"/> under it.</summary>
        const float TakenUpFrom = .02f;
        /// <summary>He is off a floor that is this far below his feet.</summary>
        const float OffFloor = .1f;
        /// <summary>How far under the lower end of a climb his feet may be as he reaches for it.</summary>
        internal const float TakesHoldAbove = .3f;
        /// <summary>With his feet less than this under a ledge he no longer takes hold of what leads up to it.</summary>
        internal const float LeavesTopBelow = .5f;
        /// <summary>Metres to either side of a climb he can take hold of it from: walking up to it, and flying by.</summary>
        const float ReachesClimb = .45f, CatchesClimb = .35f;
        /// <summary>With his feet this far under the ledge his hands are on it, and he swings himself up.</summary>
        const float SwingsUpFrom = 1f;
        const float ClimbUpSpeed = 2.1f, ClimbDownSpeed = 2.7f;
        const int ClimbTopFrames = 18, CatchAfter = 8;
        /// <summary>Frames after a crouch in which a press of jump still drops him through.</summary>
        const int CrouchedLately = 4;
        /// <summary>A foe on another floor counts this many times the height between them further off, when he picks whom to face.</summary>
        const float LevelPenalty = 1.5f;

        ArenaFloors.Ledge _ledge, _dropping;
        ArenaFloors.Climb _climb;
        bool[] _held, _bodyHeld;            // for each ledge: it holds him, it holds his ragdoll
        int _sinceDown = 99, _sinceDownPress = 99, _climbTop, _dropEntry = -1;
        bool _wasDown, _climbSpent;         // Up has been held since he left a climb: it takes no hold until it is let go
        bool _dropKey;                      // he drops with the key of a jump, still held perhaps: let go of Down first, it is no second jump
        bool _fromClimb;                    // and is no jump either, as he comes to stand on the ledge
        float _carriedDeck;                 // somebody's move carries him over this deck, for the next frame or two (CarriedOver)
        int _carried;
        Vector2 _topFrom;

        /// <summary>The ledges of this fight, or null on a flat stage.</summary>
        ArenaFloors Ledges => ctx?.Floors;

        /// <summary>The height of the floor under him, metres: the top of the ledge he stands on or is over, or 0. Always 0 on a stage without ledges.</summary>
        public float Floor => ctx?.Floors == null || _ledge == null ? 0f : _ledge.Top;

        /// <summary>The ledge he stands on or is over, or null for the stage's floor.</summary>
        public ArenaFloors.Ledge FloorLedge => ctx?.Floors == null ? null : _ledge;

        /// <summary>The left and right end of the floor he stands on: his ledge's, or the stage's. Whoever is carried without a will of his own stays between them.</summary>
        internal float StandMin => FloorLedge is { } l ? Mathf.Max(StageMin, l.Left) : StageMin;
        internal float StandMax => FloorLedge is { } l ? Mathf.Min(StageMax, l.Right) : StageMax;

        /// <summary>
        /// He and <paramref name="other"/> have the same floor under them and neither hangs on a climb. What takes hold of a foe without a blow (a throw, a finisher, an
        /// execution, a rage art) asks this first. Always true on a stage without ledges.
        /// </summary>
        public bool SameFloor(Fighter other) => ctx?.Floors == null || other == null ||
            (_ledge == other._ledge && state != FState.Climb && other.state != FState.Climb);

        /// <summary>The height of the floor at <paramref name="x"/> for something at the height <paramref name="y"/>: the ledge there under it, or 0.</summary>
        internal float FloorAt(float x, float y) => ctx?.Floors == null ? 0f : ctx.Floors.FloorUnder(new Vector2(x, y));

        /// <summary>
        /// The ground a hazard of his is laid on at <paramref name="x"/>: under him, or under his target when it is laid on it. On a stage without ledges the height
        /// of his own feet, as always.
        /// </summary>
        internal float HazardFloor(float x, bool onTarget) => ctx?.Floors == null ? Pos.y : FloorAt(x, onTarget && opponent != null ? opponent.Pos.y : Pos.y);

        // ---------------------------------------------------------------- once a frame

        /// <summary>
        /// First thing in his frame, knocked out or not, on a stage with ledges: which of them hold him from here on, and so which floor is under him. A ledge he
        /// drops through, one over the deck a finisher or a vault left from (he comes down there and not on the way), and all of them on a climb let him by.
        /// </summary>
        void FloorTick()
        {
            var floors = ctx.Floors;
            int n = floors.Ledges.Count;
            if (_held == null || _held.Length != n) (_held, _bodyHeld) = (new bool[n], new bool[n]);
            if (_climb != null && state != FState.Climb) (_climb, _climbSpent, _fromClimb) = (null, true, true);
            if (_carried > 0) _carried--;
            if (state == FState.KO) { TendBody(false); return; }

            Vector2 feet = rb.position;
            float past = StandsPast * Mathf.Abs(transform.localScale.x), ceiling = FlightDeck;
            ArenaFloors.Ledge under = null;
            foreach (var l in floors.Ledges)
            {
                bool over = l.Under(feet.x, past), held = _held[l.Index];
                if (_dropping == l && (!over || feet.y < l.Top - ArenaFloors.Slack)) _dropping = null;
                bool on = over && _dropping != l && state != FState.Climb && feet.y >= l.Top - (held ? ArenaFloors.Slack : TakenUpFrom) &&
                          (held || l.Top <= ceiling + ArenaFloors.Slack);
                _held[l.Index] = on;
                l.Hold(body, on);
                if (on && (under == null || l.Top > under.Top)) under = l;
            }
            _ledge = state == FState.Climb ? floors.LedgeUnder(feet) : under;
            if (rig != null) rig.groundY = Floor;
            TendBody(false);
        }

        /// <summary>A new round, or his first: on the stage's floor, out of every hold.</summary>
        void FloorReset()
        {
            _ledge = _dropping = null;
            _climb = null;
            _climbSpent = _fromClimb = _wasDown = false;
            _carried = 0;
            _sinceDown = _sinceDownPress = 99;
            _dropEntry = -1;
            if (Ledges == null) return;
            _held = _bodyHeld = null;
            FloorTick();
        }

        /// <summary>The height of the deck a flight with a path of its own comes down on, or no limit: a ledge above it is flown through both ways.</summary>
        float FlightDeck
        {
            get
            {
                if (state == FState.Ultimate) return 0f;                // an art begins and ends on the stage's floor (RageArtReady)
                if (FinisherFlying) return _finisherDeck;
                if (_carried > 0) return _carriedDeck;
                if (state != FState.Attack || move == null) return float.MaxValue;
                if (move.vaultTo > move.vaultFrom && moveFrame >= move.vaultFrom && moveFrame <= move.vaultTo) return Mathf.Min(_vaultY0, _vaultY1);
                return move.id is HammerMoves.MeteorVaultId or HammerMoves.PiledriverId ? _tookOff.y : float.MaxValue;
            }
        }

        /// <summary>A move of another's carries him through the air over the deck at <paramref name="deck"/> (the piledriver): the ledges above it let him by. Said again each frame of it.</summary>
        void CarriedOver(float deck) => (_carriedDeck, _carried) = (deck, 2);

        /// <summary>
        /// The same for his ragdoll. In a fall it goes with the body it is tied to. Knocked out it is its own: a ledge it was struck down on, or has come down on whole,
        /// holds it until its hips are past the end, and then lets go of all of it, so nobody hangs over an edge by an arm.
        /// </summary>
        /// <param name="fresh">It has just been made, where he stood: what held him holds it.</param>
        void TendBody(bool fresh)
        {
            if (_ragdoll == null || Ledges == null || _held == null) return;
            var parts = _ragdoll.Colliders;
            Vector2 hips = _ragdoll.Center;
            float low = float.MaxValue;
            if (!fresh) foreach (var part in parts) low = Mathf.Min(low, part.bounds.min.y);
            ArenaFloors.Ledge under = null;
            foreach (var l in Ledges.Ledges)
            {
                int i = l.Index;
                bool on = fresh ? _held[i]
                    : _ragdoll.Tethered ? _held[i] && hips.y > l.Top
                    : l.Under(hips.x, .2f) && (_bodyHeld[i] ? hips.y > l.Top - .1f : low >= l.Top);
                _bodyHeld[i] = on;
                foreach (var part in parts) l.Hold(part, on);
                if (on && (under == null || l.Top > under.Top)) under = l;
            }
            if (state != FState.KO) return;
            _ledge = under;
            if (rig != null) rig.groundY = Floor;
        }

        // ---------------------------------------------------------------- the ways between them

        /// <summary>Before his state's own frame, on a stage with ledges: takes hold of a climb, drops through his ledge, or is off its edge.</summary>
        void LedgeStep(ref FrameInput inp)
        {
            bool down = inp.dy < 0, pressed = down && !_wasDown;
            _wasDown = down;
            bool twice = pressed && _sinceDownPress <= MotionT.doubleTapFrames;
            _sinceDown = down ? 0 : _sinceDown + 1;
            _sinceDownPress = pressed ? 0 : _sinceDownPress + 1;
            if (inp.leap) _climbSpent = true;                   // Space is a jump, not a hand on the chain
            else if (inp.dy <= 0) _climbSpent = _fromClimb = false;
            if (_fromClimb && Grounded && inp.dy > 0) inp.dy = 0;       // he has climbed up with it: held on, it does not jump
            if (inp.Any) _sinceDownPress = 99;                  // two attacks low down are not a double tap

            bool stands = state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Skid || (state == FState.Land && stateFrame >= _landingLock);
            if (TryTakeHold(inp, stands)) return;
            bool drops = (inp.jump && _sinceDown <= CrouchedLately) || (twice && !_guardHeld);
            if (drops && stands && Grounded && _ledge != null) { DropThrough(inp.jump); return; }
            if (state != FState.Air) _dropKey = false;
            else if (_dropKey && !inp.jump) _jumpBuf = Mathf.Max(_jumpBuf, 99);
            if (Grounded || rb.bodyType != RigidbodyType2D.Dynamic || rb.position.y - Floor < OffFloor) return;
            if (stands || state is FState.Land) FallsOff();
            else if (state == FState.Down)
            {
                // slid off the edge on his back: he falls on, and lies where he comes down
                SetState(FState.Launched);
                _bounces = 1;
            }
        }

        /// <summary>Into the air without a jump: the second jump and the air dash are still his.</summary>
        void FallsOff()
        {
            _airFrame = MotionT.dashExitAirFrame;
            _airJumpFrame = 99;
            _jumpDir = 0;
            _jumpCut = true;
            _airAttackUsed = _airJumpUsed = _airDashUsed = false;
            _walkHeld = 0f;
            SetState(FState.Air);
        }

        void DropThrough(bool byKey)
        {
            _dropKey = byKey;
            _dropping = _ledge;
            _held[_ledge.Index] = false;
            _ledge.Hold(body, false);
            Grounded = false;
            _jumpBuf = 99;
            _sinceDown = _sinceDownPress = 99;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x * .5f, -1.5f);
            FallsOff();
            _dropEntry = _stateEntries;
            _ledge = ctx.Floors.LedgeUnder(new Vector2(rb.position.x, _dropping.Top - ArenaFloors.Slack * 2f));
            CombatAudio?.PlayAt(Pos, "move_jump", SfxKind.Whoosh, .5f);
        }

        /// <summary>He is falling through the ledge he stood on: his sprites' clip DropThrough, where a set has one.</summary>
        internal bool DroppingThrough => state == FState.Air && _dropEntry == _stateEntries;

        // ---------------------------------------------------------------- climbing

        /// <summary>
        /// He knows how to climb. Kage does. A foe does not until its mind can plan a way (SAN-340 sets this): with it a jump beside a climb takes hold.
        /// </summary>
        [System.NonSerialized] public bool? climbs;

        /// <summary>This fighter can climb here: he knows how, and the arena has something to climb.</summary>
        public bool CanClimb => (climbs ?? isPlayer) && ctx?.Floors is { } floors && floors.Climbs.Count > 0;
        /// <summary>The climb he is on, or null.</summary>
        public ArenaFloors.Climb Climbing => state == FState.Climb ? _climb : null;
        /// <summary>Metres his feet are up the climb he is on, for the hands and feet of its drawing.</summary>
        internal float Climbed => Climbing is { } c ? Pos.y - c.Foot : 0f;
        /// <summary>How far he has swung himself from the climb onto the ledge, 0 to 1. 0 while he is climbing.</summary>
        internal float ClimbTopPart => state == FState.Climb ? Mathf.Clamp01(_climbTop / (float)ClimbTopFrames) : 0f;

        /// <summary>The climb he would take hold of by pressing Up where he is now, or null.</summary>
        public ArenaFloors.Climb ClimbInReach => CanClimb && state != FState.Climb && Thing == null ? ctx.Floors.ClimbAt(Pos, Grounded ? ReachesClimb : CatchesClimb) : null;

        bool TryTakeHold(in FrameInput inp, bool stands)
        {
            if (inp.dy <= 0 || _climbSpent || _guardHeld || !CanClimb) return false;
            if (!(stands && Grounded ? inp.dx == 0 : state == FState.Air && _airFrame >= CatchAfter)) return false;
            if (ClimbInReach is not { } c) return false;
            _climb = c;
            _climbTop = 0;
            _dropping = null;
            _jumpBuf = _dashBuf = 99;
            Grounded = false;
            rb.linearVelocity = Vector2.zero;
            if (Mathf.Abs(c.LandsAt - c.X) > .01f) SetFacing(c.LandsAt - c.X);      // it hangs off the end of the ledge: he faces the ledge
            SetState(FState.Climb);
            foreach (var l in ctx.Floors.Ledges) { _held[l.Index] = false; l.Hold(body, false); }
            CombatAudio?.PlayAt(Pos, "throw_grab", SfxKind.Grab, .5f);
            return true;
        }

        void ClimbUpdate(in FrameInput inp)
        {
            var c = _climb;
            if (c == null || c.Onto.Out) { FallsOff(); return; }        // or the ledge it hangs from is out
            Grounded = false;
            if (_climbTop > 0) { SwingUp(c); return; }
            bool letsGo = inp.leap || inp.dash || (inp.jump && inp.dy <= 0 && input is not PlayerInputSource);
            if (letsGo) { LetGo(inp); return; }

            Vector2 at = rb.position;
            float dt = Time.fixedDeltaTime;
            if (inp.dy > 0 && at.y >= c.Top - SwingsUpFrom)
            {
                _topFrom = at;
                SwingUp(c);
                return;
            }
            if (inp.dy < 0 && at.y <= c.Foot + .03f) { StepOff(); return; }
            // on to its line, and never past its lower end
            float up = inp.dy > 0 ? ClimbUpSpeed : inp.dy < 0 ? -Mathf.Min(ClimbDownSpeed, (at.y - c.Foot) / dt) : 0f;
            if (at.y < c.Foot) up = Mathf.Max(up, ClimbUpSpeed);        // he reached up for a chain that hangs over his head
            rb.linearVelocity = new Vector2(Mathf.Clamp((c.X - at.x) / dt, -3f, 3f), up);
        }

        /// <summary>One frame of the way from the climb onto its ledge: up first, then over.</summary>
        void SwingUp(ArenaFloors.Climb c)
        {
            float dt = Time.fixedDeltaTime, u = ++_climbTop / (float)ClimbTopFrames;
            var end = new Vector2(c.LandsAt, c.Top + .02f);
            if (u < 1f)
            {
                var want = new Vector2(Mathf.Lerp(_topFrom.x, end.x, KMath.Smooth01(Mathf.InverseLerp(.35f, 1f, u))),
                    Mathf.Lerp(_topFrom.y, end.y, KMath.Apply(Ease.OutQuad, Mathf.Clamp01(u / .75f))));
                rb.linearVelocity = (want - rb.position) / dt;
                return;
            }
            rb.position = end;
            transform.position = new Vector3(end.x, end.y, transform.position.z);
            rb.linearVelocity = Vector2.zero;
            _jumpBuf = 99;
            SetState(FState.Idle);
            FloorTick();            // the ledge holds him from this very frame
            CombatAudio?.PlayAt(Pos, "move_land_light", SfxKind.Land, .6f);
        }

        /// <summary>At its lower end: onto the floor there, or off a chain that ends in the air.</summary>
        void StepOff()
        {
            rb.linearVelocity = Vector2.zero;
            if (Pos.y - ctx.Floors.FloorUnder(Pos) >= OffFloor) { FallsOff(); return; }
            _jumpBuf = 99;
            SetState(FState.Idle);
            FloorTick();
        }

        /// <summary>
        /// The skeleton on the climb, into <see cref="_target"/>: hand over hand by the metres he has climbed, and over the top in a crouch. What his sprites show is
        /// their clip Climb and ClimbTop, or a stand-in (SpriteBridge).
        /// </summary>
        void ClimbPose()
        {
            float s = Mathf.Sin(Climbed * 2f * Mathf.PI / ClimbCycle), u = ClimbTopPart;
            if (u > .6f) { _target.CopyFrom(Unarmed(_crouch)); return; }
            _target.CopyFrom(Unarmed(_stance));
            _target.grip = false;
            _target.Hip(.02f, -.06f).Chest(-6f).Head(-10f).HandN(.2f, 1.6f + .17f * s).HandF(.16f, 1.6f - .17f * s).FootN(.16f, .22f - .13f * s).FootF(.1f, .22f + .13f * s);
            _target.MarkDirty();
        }

        /// <summary>Metres he climbs in one turn of both hands, where the clip has no stride of its own.</summary>
        internal const float ClimbCycle = 1.1f;

        /// <summary>He lets go: he drops, or leaps to the side he holds. The dash button with a side dashes that way.</summary>
        void LetGo(in FrameInput inp)
        {
            var t = MotionT;
            rb.linearVelocity = inp.dx == 0 ? new Vector2(0f, -1f) : new Vector2(inp.dx * t.jumpX * 1.1f * SpeedMul, inp.dash ? 0f : t.jumpV * .75f);
            if (inp.dx != 0) SetFacing(inp.dx);
            FallsOff();
            _jumpBuf = 99;
            _dashBuf = inp.dash && inp.dx != 0 ? 0 : 99;
            _dashForward = inp.dash ? 1 : _dashForward;
            CombatAudio?.PlayAt(Pos, "move_jump");
        }
    }
}
