using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Draws a <see cref="Fighter"/> from a sprite set in place of his rig's parts (ADR-0015). It only reads: his state picks the clip and
    /// his move's own frames pick the drawing. Hits, hurt circles, the push body, parry contact and clashes stay on the hidden skeleton.
    /// </summary>
    public sealed class SpriteBridge
    {
        /// <summary>Clips a set may have for the states an ordinary clip has to stand in for.</summary>
        public const string Launched = "Launched", GetUp = "GetUp", Kneel = "Kneel";
        /// <summary>The furthest a strike's drawing may slide towards its hit point, metres. A bigger gap is for the move or the art.</summary>
        public const float MaxSlide = .45f;

        // Kage is 1.9 m on the rig and 2.98 units on his sheets.
        const float Metres = 1.9f / 2.98f;
        const float SlideBack = 1.6f;               // m/s, once the strike is over
        // The part of Death that shows a body in the air: tipping over backwards, short of the floor.
        const float TipFrom = .58f, TipSeconds = .3f, DropSeconds = .3f;
        /// <summary>The part of Death at which the body is about to land. Launched ends on this drawing, and the rest of Death is the landing.</summary>
        internal const float TipTo = .72f;
        const float KneelAt = .42f;                 // Death's deepest crouch
        const float GuardDrop = 2.5f;               // a foe's guard comes down this much faster than it goes up
        const float GuardCatch = 3f;                // and is brought up this much faster by a blow that meets it half raised
        const float RunIn = .13f;                   // seconds a foe has to run before he is drawn running, and is then drawn so at least
        const float LiftedAt = .25f;                // metres off the floor: a thrown fighter is off his feet
        // Kage has won: the part of Noto from the flick that cleans the blade to the last drawing with it in the scabbard (the ones after take
        // it out again), or with empty hands the whole of IronGuard, his fists up once and down. Slower than in a fight.
        const float NotoFrom = 5f, NotoTo = 11f, WinExposures = 8f;     // exposures, and exposures a second

        readonly Fighter _f;
        readonly SpriteFighterView _view;
        readonly MaterialPropertyBlock _block = new();
        int _entry = -1;
        int _parries;
        float _clock, _step, _lastX, _fall, _slide, _slideFacing, _struckAt, _sinceParry = float.MaxValue;
        float _guard;                               // seconds of the raise a foe's guard is at
        float _ran, _runs;                          // seconds this run has lasted, and that its drawings stay on show
        bool _fellFromAir, _tossed;
        float _launchPart, _highest;
        bool Kage => _f.CharacterId == KageCharacter.Id;
        readonly KageFall _kageFall;        // Kage's own falls; null for everyone else
        FState _was;
        SpriteClip _clip;
        Vector2 _feet;

        public SpriteFighterSet Set => _view.set;
        public SpriteRenderer Body => _view.body;
        /// <summary>The clip on show, and the time in it counted in exposures.</summary>
        public SpriteClip Clip => _clip;
        public float Exposure { get; private set; }
        /// <summary>Metres the drawing now stands ahead of the fighter, so his weapon ends where his blow lands.</summary>
        public float Slide => _slide;
        /// <summary>World x of the drawn body.</summary>
        public float X => _feet.x;
        /// <summary>World metres of a sheet unit.</summary>
        public float Scale => Body.transform.lossyScale.y;
        /// <summary>The way the drawing faces: the fighter's own, but for Kage falling from a blow from behind.</summary>
        float Facing => _f.rig.facing * (_kageFall?.Turn ?? 1f);

        internal SpriteBridge(Fighter f, SpriteFighterSet set)
        {
            _f = f;
            var root = new GameObject("Sprites", typeof(SpriteFighterView)) { layer = f.gameObject.layer };
            root.transform.SetParent(f.transform, false);
            var picture = new GameObject("Body", typeof(SpriteRenderer)) { layer = root.layer };
            picture.transform.SetParent(root.transform, false);
            _view = root.GetComponent<SpriteFighterView>();
            _view.set = set;
            _view.body = picture.GetComponent<SpriteRenderer>();
            _view.body.sharedMaterial = MeshKit.Alpha;
            if (Kage) _kageFall = new KageFall(f);
            _lastX = f.transform.position.x;
            Draw(0f);
        }

        internal void Remove() => MeshKit.DestroySafe(_view.gameObject);

        /// <summary>
        /// Draws him from another set of his from this moment on, where he is in it: Kage as his sword breaks, or as he takes one up.
        /// </summary>
        internal void Use(SpriteFighterSet set)
        {
            if (_view.set == set) return;
            _view.set = set;
            _clip = null;
            Draw(0f);
        }

        /// <summary>Shows the fighter as he is now, <paramref name="dt"/> seconds of his own time after the last call.</summary>
        internal void Draw(float dt)
        {
            var rig = _f.rig;
            if (_clip == null || !rig.PaintingHeld)
            {
                // The spawner sets the body scale after the fighter is set up, and a stage may change it.
                float size = Metres * (_f.Character?.bodyScale ?? 1f) * SpriteClips.KageSize / Set.Size;
                float parent = Mathf.Abs(Body.transform.parent.lossyScale.y);
                if (parent > 0f) Body.transform.localScale = new Vector3(size / parent, size / parent, 1f);

                bool entered = _entry != _f.StateEntries;
                if (entered)
                {
                    _entry = _f.StateEntries;
                    _clock = 0f;
                    if (_f.state != FState.Air && _f.state != FState.Dash) _highest = 0;
                    if (_f.state == FState.Launched) _launchPart = 0;
                    _fellFromAir = _f.state == FState.KO && _fall > 0f;
                    // Let go by a thrower who had him off his feet: he is tipped over already.
                    _tossed = _f.state == FState.Launched && _was == FState.Thrown && _fall > 0f;
                    _was = _f.state;
                    _struckAt = _f.transform.position.x;
                }
                _clock += dt;
                _sinceParry = _f.ParriesMade > _parries ? 0f : _sinceParry + dt;
                _parries = _f.ParriesMade;
                if (_kageFall != null) _kageFall.Step(entered, dt);
                else Fall(dt);
                RaiseGuard(dt);
                RunOn(dt);
                Vector2 at = Feet();
                float moved = (at.x - _lastX) * Facing;
                _lastX = at.x;
                if (_kageFall is { On: true } && !_f.Kneeling) (_clip, Exposure, at) = _kageFall.Picture(Set, size);
                else (_clip, Exposure) = Pick(moved);
                if (Kage && _clip.id == "Jump" && _f.state != FState.Land)
                {
                    // Each drawing is cropped to put its lowest boot on the deck. In the air that would
                    // drop his hips as his knees tuck and lift them as he reaches for the ground.
                    var idle = Set.Clips[SpriteClips.Idle];
                    float hips = SpriteFighterView.Anchor(idle, idle.images[idle.At(0)].pivot, default, 1, size).y;
                    float tuck = SpriteFighterView.Anchor(_clip, _clip.images[_clip.At(Exposure)].pivot, default, 1, size).y;
                    at.y += (hips - tuck) * KMath.Smooth01(Mathf.Clamp01(at.y / .35f));
                }
                Slip(dt);
                _feet = at + new Vector2(_slide * rig.facing, 0f);
                _kageFall?.Drawn(_feet + Vector2.up * KageFall.Hips(_clip, Exposure, size), _feet.y);
            }
            _view.Show(_clip, Exposure, _feet + rig.PaintOffset, Facing);

            var (colour, flash, alpha) = rig.Tint;
            Body.enabled = alpha > 0f;
            Body.sortingOrder = rig.baseOrder;
            _block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
            _block.SetColor(MeshKit.PropFlashColor, colour);
            _block.SetFloat(MeshKit.PropFlash, flash);
            Body.SetPropertyBlock(_block);
        }

        /// <summary>World position on the drawn weapon, 0 at the grip to 1 at the tip.</summary>
        public Vector2 Weapon(float along)
        {
            var image = _clip.images[_clip.At(Exposure)];
            return Vector2.LerpUnclamped(World(image.Blade_Hilt), World(image.Blade_Tip), along);
        }

        /// <summary>World position of the part that strikes in the drawing on show: the weapon's head, a boot, a fist.</summary>
        public Vector2 Contact => World(_clip.images[_clip.At(Exposure)].contact);

        /// <summary>Where the drawing stands: the feet of the picture on show, shaken and slid as it is.</summary>
        internal Vector2 Stands => _view.transform.position;

        /// <summary>The clip and exposure that show the move he is playing at the frame the fight has reached, which may not be drawn yet.</summary>
        internal (SpriteClip, float) Shows(MoveDef move) => Move(move, 0f);

        Vector2 World(float[] uv) => SpriteFighterView.Anchor(_clip, uv, _view.transform.position, Facing, Scale);

        /// <summary>
        /// Metres a window's hit point lies beyond the drawn weapon while <paramref name="clip"/> strikes at <paramref name="exposure"/>;
        /// negative when the drawing reaches further. No slide in it.
        /// </summary>
        public float Gap(MoveDef move, HitWindow window, SpriteClip clip, int exposure)
        {
            float drawn = float.MinValue;
            foreach (int strike in clip.strikes)
                if (exposure == strike || exposure == strike + 1)
                    for (int e = strike; e <= strike + 1 && e < clip.frameCount; e++)
                        drawn = Mathf.Max(drawn, SpriteFighterView.Anchor(clip, clip.images[clip.At(e)].contact, default, 1f, Scale).x);
            return drawn == float.MinValue ? 0f : _f.StrikeExtent(move, window) - drawn;
        }

        // While a blow is live the picture steps out until the drawn weapon ends where the skeleton's does.
        void Slip(float dt)
        {
            if (_slideFacing != _f.rig.facing) { _slideFacing = _f.rig.facing; _slide = 0f; }
            var move = _f.state == FState.Attack ? _f.move : null;
            if (move != null && _clip.Live((int)Exposure))
                foreach (var window in move.hits)
                    if (_f.moveFrame >= window.from && _f.moveFrame <= window.to)
                    {
                        float gap = Gap(move, window, _clip, (int)Exposure);
                        // blows that share one strike of the clip share its slide
                        if (_clip.strikes.Length < move.hits.Count)
                            foreach (var other in move.hits) gap = Mathf.Max(gap, Gap(move, other, _clip, (int)Exposure));
                        _slide = Mathf.Clamp(gap, 0f, MaxSlide);
                        return;
                    }
            _slide = Mathf.MoveTowards(_slide, 0f, SlideBack * dt);
        }

        // One fall from the launch, or a thrower's lift, to the floor, as a part of the Death clip, however many states it passes through.
        void Fall(float dt)
        {
            switch (_f.state)
            {
                case FState.Thrown: if (_f.Pos.y > LiftedAt) _fall = TipTo; break;
                case FState.Launched: _fall = Mathf.Min(TipTo, Mathf.Max(_fall, TipFrom) + dt * (TipTo - TipFrom) / TipSeconds); break;
                case FState.Down: _fall = Mathf.Min(1f, Mathf.Max(_fall, TipTo) + dt * (1f - TipTo) / DropSeconds); break;
                case FState.KO: var fall = Falls; _fall = Mathf.Min(1f, _fall + dt * fall.fps / fall.frameCount); break;
                default: _fall = 0f; break;
            }
        }

        /// <summary>
        /// A foe's guard goes on from where it is: a blow it stops leaves it up, and it comes down the way it went up. It used to begin again from the bottom
        /// after every blow and to be gone in one frame, and Kuroe, who raises hers for a third of a second at a time, flickered with it.
        /// </summary>
        void RaiseGuard(float dt)
        {
            if (Kage || !Has(SpriteClips.Block, out var block) || block.loop) { _guard = 0f; return; }
            float whole = block.frameCount / (float)block.fps;
            _guard = _f.state switch
            {
                FState.Blockstun => Mathf.Min(whole, _guard + dt * GuardCatch),
                FState.Idle or FState.Crouch when _f.InGuardStance => Mathf.Min(whole, _guard + dt),
                FState.Idle or FState.Crouch or FState.Walk => Mathf.Max(0f, _guard - dt * GuardDrop),
                _ => 0f,
            };
        }

        /// <summary>
        /// A foe closing in breaks into a run for two to six frames and is there. His running carry holds the weapon somewhere else, so it flashed up and was
        /// gone: he goes on in his walking drawings until he has run for <see cref="RunIn"/>.
        /// </summary>
        void RunOn(float dt)
        {
            if (_f.state is FState.Run or FState.Dash)
            {
                _ran = _f.state == FState.Dash ? RunIn : _ran + dt;
                if (_ran >= RunIn) _runs = RunIn;
            }
            else
            {
                _runs = _f.state is FState.Walk or FState.Skid ? Mathf.Max(0f, _runs - (_f.state == FState.Walk ? dt : 0f)) : 0f;
                if (_f.state != FState.Skid) _ran = 0f;
            }
        }

        /// <summary>A new round finds him with his guard down.</summary>
        internal void DropGuard() => _guard = 0f;

        SpriteClip Death => Set.Clips[SpriteClips.Death];

        /// <summary>The fall of a knock-out: Death, or the collapse onto his back that Kage's finishers end in (<see cref="Fighter.FinisherKO"/>).</summary>
        SpriteClip Falls => _f.FinisherKO && !_fellFromAir && Has(SpriteClips.KnockOutLoser, out var ko) ? ko : Death;

        Vector2 Feet()
        {
            Vector2 at = _f.transform.position;
            // A knocked-out body is loose and lies where its hips end. One knocked out of the air is drawn at its hips all the way. One
            // struck on his feet buckles there first, and is thrown to them as he tips over.
            if (_f.state == FState.KO && _kageFall == null && !_f.Kneeling && _f.FallBody(B.Hips) is Rigidbody2D hips)
            {
                float standing = _f.def.pivot[(int)B.Hips].y * Mathf.Abs(_f.transform.lossyScale.y);
                at = _fellFromAir
                    ? new Vector2(hips.position.x, Mathf.Max(0f, hips.position.y - standing))
                    : new Vector2(Mathf.Lerp(_struckAt, hips.position.x, KMath.Smooth01((_fall - .3f) / .7f)), 0f);
            }
            return at;
        }

        (SpriteClip, float) Pick(float moved)
        {
            if (_f.Kneeling) return Has(Kneel, out var kneel) ? Once(kneel, _f.StorySeconds) : Part(Death, KneelAt);
            if ((_f.Pinned || _f.Impaled) && Held() is { Item1: not null } held) return held;
            switch (_f.state)
            {
                case FState.Attack when _f.move != null: return Move(_f.move, moved);
                case FState.Idle or FState.Crouch or FState.Walk when _guard > 0f && !_f.InGuardStance: return Guard(_guard);     // coming down
                case FState.Walk or FState.Run or FState.Skid when !Kage: return Steps(Set.Clips[_runs > 0f ? SpriteClips.Run : SpriteClips.Walk], moved);
                case FState.Walk: return Steps(Set.Clips[SpriteClips.Walk], moved);
                case FState.Dash when !_f.Grounded: return Airborne();
                case FState.Dash when !_f.IsForwardDash: return Guard(_clock);
                case FState.Run or FState.Dash or FState.Skid: return Steps(Set.Clips[SpriteClips.Run], moved);
                case FState.Air: return Airborne();
                // the jump's last two drawings are the landing
                case FState.Land when Has("Jump", out var jump):
                    float landing = Mathf.Clamp01(_clock * 60f / _f.LandingFrames);
                    return (jump, jump.frameCount - 2 + landing * (Kage ? 1.99f : 1f));
                case FState.Blockstun: return Guard(Kage ? float.MaxValue : _guard);
                case FState.Hitstun: return Stagger();
                case FState.Thrown: return _fall > 0f ? Part(Death, _fall) : Once(Set.Clips[SpriteClips.HitRecoil], _clock);
                // A throw's release goes on with its fall: the launch drawing would stand him upright again first.
                case FState.Launched:
                    if (_tossed || !Has(Launched, out var launched)) return Part(Death, _fall);
                    // Launched ends on the drawing that begins the last part of Death. A low launch
                    // needs to reach that pose sooner. Let a longer one play at its own speed and hold.
                    float g = Mathf.Max(.01f, -Physics2D.gravity.y * _f.rb.gravityScale);
                    float vy = _f.rb.linearVelocity.y;
                    float left = (vy + Mathf.Sqrt(vy * vy + 2 * g * Mathf.Max(0, _f.Pos.y))) / g;
                    float duration = Mathf.Min(launched.frameCount / (float)launched.fps, _clock + Mathf.Max(0, left - Time.fixedDeltaTime));
                    _launchPart = Mathf.Max(_launchPart, _clock / Mathf.Max(.001f, duration));
                    return Part(launched, _launchPart);
                case FState.KO: return Part(Falls, _fall);
                case FState.Down: return Part(Death, _fall);
                case FState.Idle or FState.Crouch when Has("Parry", out var parry) && _sinceParry * parry.fps < parry.frameCount: return Once(parry, _sinceParry);
                case FState.Idle or FState.Crouch when _f.InGuardStance: return Guard(Kage ? _clock : _guard);
                case FState.Crouch when Has("Crouch", out var crouch): return Once(crouch, _clock);
                case FState.Victory when Has("Noto", out var noto): return (noto, Mathf.Min(NotoFrom + _clock * WinExposures, NotoTo - .01f));
                case FState.Victory when Has("IronGuard", out var salute): return (salute, Mathf.Min(_clock * WinExposures, salute.frameCount - .01f));
                default: return Once(Set.Clips[SpriteClips.Idle], _clock);
            }
        }

        /// <summary>
        /// A foe held by one of Kage's finishers (Fighter.Finisher.cs) as its last blow left it: driven onto one knee, flat on its back,
        /// struggling up again, or knocked out slumped on the spear that pins it. Null for a stagger, which is HitRecoil's.
        /// </summary>
        (SpriteClip, float) Held()
        {
            float t = _f.HeldSeconds;
            if (_f.Impaled) return Has(Kneel, out var slump) ? Once(slump, t) : Part(Death, Mathf.Min(KneelAt, t));
            switch (_f.HeldAs)
            {
                case FinisherReaction.Kneel: return Has(Kneel, out var kneel) ? Once(kneel, t * 2f) : Part(Death, Mathf.Min(KneelAt, t * 2f));
                case FinisherReaction.Down: return Part(Death, Mathf.Lerp(.4f, 1f, t / .45f));
                case FinisherReaction.Rise:
                    float risen = t / Fighter.RiseSeconds;
                    // off its knee it comes back up the way it went down; off its back it gets up as from a fall
                    if (_f.RoseFrom == FinisherReaction.Kneel) return Has(Kneel, out var up) ? Part(up, 1f - risen) : Part(Death, KneelAt * (1f - risen));
                    return Has(GetUp, out var rise) ? Part(rise, risen) : Part(Death, 1f - risen);
                default: return (null, 0f);
            }
        }

        (SpriteClip, float) Move(MoveDef move, float moved)
        {
            var moves = _f.moves;
            float part = Mathf.Clamp01(_f.MoveTime / Mathf.Max(1, move.total));
            if (move == moves.getUp || move == moves.getUpFront)
                return Has(GetUp, out var rise) ? Part(rise, part) : Part(Death, 1f - part);
            var clip = Set.ForMove(move.id);
            if (clip == null && move == moves.roll && !Has("Roll", out clip)) return Steps(Set.Clips[SpriteClips.Run], moved);
            if (clip == null && move == moves.backflip) return Guard(_clock);       // straight back, as a dash back: his guard up, not a run in reverse
            clip ??= Closest(move);
            if (clip == null || clip.id == SpriteClips.Block) return Guard(_clock);
            // moveFrame rounds a time a hair short of a frame up to it, and the hit windows go by moveFrame.
            float frame = Mathf.Max(_f.MoveTime, _f.moveFrame);
            // A heavier throw shown by the shoulder throw's drawing takes hold and lets go on the same pictures as it does. A throw with a
            // drawing of its own is timed by itself, though that drawing may stand in for the shoulder throw too (Garan's clinch).
            if (move.isThrow && clip.id != move.id && moves.throwGrab is MoveDef drawn && drawn != move && Set.ForMove(drawn.id) == clip)
                return (clip, clip.Exposure(drawn, Retime(frame, move, drawn)));
            return (clip, clip.Exposure(move, frame));
        }

        /// <summary>The frame of <paramref name="to"/> at the same point of the grab, the carry or the recovery as <paramref name="frame"/> of <paramref name="from"/>.</summary>
        static float Retime(float frame, MoveDef from, MoveDef to)
        {
            if (frame <= from.grabFrame) return frame * to.grabFrame / Mathf.Max(1, from.grabFrame);
            if (frame <= from.releaseFrame) return Mathf.Lerp(to.grabFrame, to.releaseFrame, Mathf.InverseLerp(from.grabFrame, from.releaseFrame, frame));
            return Mathf.Lerp(to.releaseFrame, to.total, Mathf.InverseLerp(from.releaseFrame, from.total, frame));
        }

        /// <summary>For a blow no clip names: a kick for a leg, a slash for one from above, else a swing. Null for a move with no blow.</summary>
        SpriteClip Closest(MoveDef move)
        {
            if (move.hits.Count == 0) return null;
            var hit = move.hits[0];
            bool leg = hit.points.Length > 0 && hit.points[0] is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN;
            string want = leg ? "kick" : hit.level == HitLevel.Overhead || hit.strikeVector == StrikeVector.HighOverhead ? "slash" : "spin";
            SpriteClip any = null;
            foreach (var clip in Set.Clips.Values)
            {
                if (clip.strikes.Length == 0) continue;
                if (clip.attackType == want) return clip;
                if (any == null || any.attackType == "kick") any = clip;
            }
            return any;
        }

        // The jump's first drawing takes off and its last two land. The ones between follow him from rising to falling.
        (SpriteClip, float) Airborne()
        {
            if (!Has("Jump", out var jump)) return (Set.Clips[SpriteClips.Run], 0f);
            float speed = _f.rb.linearVelocity.y;
            float falling = Mathf.Clamp01(.5f - speed / (2f * Tuning.Get<LocomotionTuning>().jumpV));
            if (Kage)
            {
                // A tap, a full jump and a second jump all open into the same pre-landing pose.
                // Velocity alone misses the last poses on a short jump and can spring back on ground contact.
                float y = Mathf.Max(0, _f.Pos.y);
                _highest = speed > 0 ? y : Mathf.Max(y, _highest);
                if (speed <= 0 && _highest > 0)
                {
                    // The last airborne sample can be a whole physics step above the deck.
                    float remaining = Mathf.Max(0f, y + speed * Time.fixedDeltaTime - .025f);
                    falling = .5f + .5f * Mathf.Sqrt(1f - remaining / _highest);
                }
                float last = jump.frameCount - 2 - jump.frameCount / (float)jump.drawings.Length;
                return (jump, Mathf.Lerp(1f, last, falling));
            }
            return (jump, 1f + falling * (jump.frameCount - 4));
        }

        bool Has(string id, out SpriteClip clip) => Set.Clips.TryGetValue(id, out clip);

        static (SpriteClip, float) Part(SpriteClip clip, float part) => (clip, Mathf.Clamp01(part) * (clip.frameCount - .01f));

        static (SpriteClip, float) Once(SpriteClip clip, float seconds) => clip.loop
            ? (clip, Mathf.Repeat(seconds * clip.fps, clip.frameCount))
            : (clip, Mathf.Min(seconds * clip.fps, clip.frameCount - .01f));

        // A blocked blow lands on a guard that is already up. A looping guard has no last drawing to hold.
        (SpriteClip, float) Guard(float seconds)
        {
            var block = Set.Clips[SpriteClips.Block];
            return Once(block, block.loop ? _clock : Mathf.Min(seconds, 60f));
        }

        // Steps follow the ground he covers, forwards or back, so a planted foot stays put.
        (SpriteClip, float) Steps(SpriteClip clip, float moved)
        {
            _step = Mathf.Repeat(_step + moved / Mathf.Max(.1f, clip.stride * Scale), 1f);
            return (clip, _step * clip.frameCount);
        }

        /// <summary>
        /// Kage's recoil <paramref name="seconds"/> into a stun with <paramref name="left"/> more to go, in exposures. It fills the stun as a foe's does, but
        /// a long one never stands still: he is struck back at once, sinks on through the reel for as long as it lasts, and comes out of it into
        /// his stance.
        /// </summary>
        public static float Reel(SpriteClip clip, float seconds, float left)
        {
            const float Struck = 3f, Out = 1.5f;        // exposures at the clip's own speed, at each end
            float end = clip.frameCount - .01f, all = seconds + left, whole = clip.frameCount / (float)clip.fps;
            if (all <= whole) return Mathf.Clamp(seconds / Mathf.Max(.01f, all), 0f, 1f) * end;
            float at = seconds * clip.fps, rest = left * clip.fps;
            if (at < Struck) return at;
            if (rest < Out) return Mathf.Clamp(clip.frameCount - rest, 0f, end);
            return Mathf.Lerp(Struck, clip.frameCount - Out, (at - Struck) / Mathf.Max(.01f, at + rest - Struck - Out));
        }

        // The recoil fills the stun, so he is back in his stance when he can act. A long one waits at the clip's cancel frame.
        (SpriteClip, float) Stagger()
        {
            var clip = Set.Clips[SpriteClips.HitRecoil];
            if (Kage) return (clip, Reel(clip, _clock, _f.StunLeft / 60f));
            float left = _f.StunLeft / 60f, whole = clip.frameCount / (float)clip.fps, all = _clock + left;
            if (all <= whole) return Part(clip, _clock / Mathf.Max(.01f, all));
            float wait = clip.cancelFrame > 0 ? clip.cancelFrame : clip.frameCount * .5f;
            float at = Mathf.Min(_clock * clip.fps, Mathf.Max(wait, clip.frameCount - left * clip.fps));
            return (clip, Mathf.Clamp(at, 0f, clip.frameCount - .01f));
        }
    }
}
