using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// One fall of a sprite fighter as his drawings show it, Kage's and every foe's, from the blow or a thrower's lift to the deck, however many
    /// states it passes through (<see cref="SpriteBridge"/>). It goes the way the game's body goes: straight over backwards and flat onto his back,
    /// never back again. Kage's drawings are in moves_body.py, the foes' in falls.py, on the same exposures.
    /// <list type="bullet">
    /// <item><b>In the air</b> the clip Launched is his lean, from upright to level. It is spread over the flight he has left, so it neither
    /// freezes in a long one nor is cut short in a low one, and a juggle takes it up again from where it is. His drawn hips follow the arc of
    /// the body, from their height as he was struck to their height as he lies: each drawing alone stands on its lowest part, so the hips of a
    /// folding body would drop under him.</item>
    /// <item><b>The deck</b> starts the landing, the part of Death from <see cref="Lands"/> on: his shoulders slam down, then his hips, and his
    /// legs fall after them until calves and heels lie on the deck. A bounce plays it on, so he does not wait for the last time he touches it.</item>
    /// <item><b>Knocked out</b>, his body is a loose ragdoll. He is drawn at its hips all the way, in the air and as it slides.</item>
    /// <item><b>Felled</b> by a finisher that does not throw him (<see cref="Fighter.Topples"/>), he goes over stiff on his heels where he stands:
    /// the clip <see cref="SpriteClips.KnockOutLoser"/>, turned about his heels and not about his hips. Without that clip he drops as a ragdoll.</item>
    /// <item><b>From behind</b> he falls the way he is thrown too: the drawing whips round to the blow, and stays turned until he is up.</item>
    /// </list>
    /// </summary>
    sealed class SpriteFall
    {
        /// <summary>The part of Death at which his shoulders are about to land (LANDS in moves_body.py, for the foes too). Launched ends on this drawing.</summary>
        internal const float Lands = .648f;
        const float Juggled = .83f;             // a body struck again in the air folds round the new blow: no further over than this
        const float LiftedAt = .25f;            // metres off the deck: a thrown fighter is off his feet
        const float OnDeck = .12f;              // a thrower lets go of him this low: slammed down, not thrown up
        const float Settle = .16f;              // seconds in which the drawing comes over to the ragdoll's place
        const float TurnedFor = .25f;           // seconds he may stand turned once he is up, until he turns to his foe himself

        readonly Fighter _f;
        float _tip, _tipFrom, _along, _landing, _clock, _hipsFrom, _up, _facingThen;
        Vector2 _gap, _hips;            // from the ragdoll's hips to where they were drawn as it took over; where they were drawn last
        float _feet;                    // height of the drawing's deck line when it was drawn last
        bool _landed, _turned, _dropping, _felled;
        float _stoodAt, _deck;          // world x of his feet as he was felled, and the floor he stood on
        float _floorWas;                // the height of the floor under him at the last picture (always 0 on a stage without ledges)
        bool _slid;                     // he lies, and the floor has gone from under him: he slid off the edge of a ledge, and falls as he lies
        FState _was;

        internal SpriteFall(Fighter f) => _f = f;

        /// <summary>True while he falls or lies: this decides the picture and its place.</summary>
        internal bool On { get; private set; }
        /// <summary>-1 while his drawing faces the other way than the fighter: struck from behind.</summary>
        internal float Turn => _turned ? -1f : 1f;
        /// <summary>How far over he is, 0 on his feet to 1 level on his back.</summary>
        internal float Tip => _tip;
        /// <summary>His back has met the deck.</summary>
        internal bool Landed => On && _landed;

        /// <summary>Before each picture. <paramref name="entered"/>: he has come into his state since the last one.</summary>
        internal void Step(bool entered, float dt)
        {
            if (entered) Enter();
            _clock += dt;
            var state = _f.state;
            float floor = _f.Floor;
            switch (state)
            {
                case FState.Thrown:
                    if (!On && _f.Pos.y - floor > LiftedAt) { On = true; _hipsFrom = _hips.y - _f.Pos.y; _tipFrom = _f.ThrownTip; }
                    if (!On) break;
                    _tip = Mathf.Max(_tip, _f.ThrownTip);
                    _along = Mathf.InverseLerp(_tipFrom, 1f, _tip);
                    break;
                case FState.Launched:
                    // his back meets the deck with the first touch of it, though the body may skid a few frames before it counts as down
                    if (_f.Bounced || (_clock > .05f && _f.Pos.y - floor < .03f && _f.rb.linearVelocity.y < .1f)) _landed = true;
                    if (!_landed) Fly(Left(_f.Pos.y - floor, _f.rb.linearVelocity.y, _f.rb.gravityScale) - Time.fixedDeltaTime);
                    break;
                case FState.KO when _felled: break;
                case FState.KO when Body is { } hips:
                    float high = hips.position.y - floor - Lying, rise = hips.linearVelocity.y;
                    if (rise < -1.5f) _dropping = true;
                    // down is where its fall stops: on the deck, or crumpled against the end of the stage with its hips off it
                    if (!_landed && _clock > 0f && ((high < .1f && rise < .5f) || (_dropping && rise > -.3f)))
                    {
                        _landed = true;
                        _gap = new Vector2(_hips.x - hips.position.x, _feet - floor);
                        _clock = 0f;
                    }
                    if (_slid && high < .1f && rise < .5f)
                    {
                        _slid = false;
                        _gap = new Vector2(_hips.x - hips.position.x, _feet - floor);
                        _clock = 0f;
                    }
                    if (!_landed) Fly(Left(high, hips.linearVelocity.y, hips.gravityScale));
                    break;
            }
            if (On && _landed && floor < _floorWas - .1f)
            {
                _slid = true;
                if (state == FState.KO && Body is { } falls) (_gap, _clock) = (Vector2.ClampMagnitude(_hips - falls.position, .7f), 0f);
            }
            else if (_slid && state != FState.KO && _f.Pos.y - floor < .03f) _slid = false;
            _floorWas = floor;
            if (On && _landed) _landing = Mathf.Min(1f, _landing + dt * 60f / Tuning.Get<CombatTuning>().quickWakeFrames);
            if (!_turned) return;
            bool rising = _f.move != null && (_f.move == _f.moves.getUp || _f.move == _f.moves.getUpFront);
            _up = On || rising ? 0f : _up + dt;
            // he turns to his foe himself once he is up, and the drawing with him
            if (_f.rig.facing != _facingThen || _up > TurnedFor || !(On || rising || state == FState.Idle)) _turned = false;
        }

        void Enter()
        {
            bool falling = On;
            _clock = _along = 0f;
            _gap = Vector2.zero;
            _dropping = _felled = _slid = false;
            switch (_f.state)
            {
                case FState.Launched:
                    bool tossed = falling && _was == FState.Thrown;
                    if (!falling) Begin(_f.FallsForward);
                    _tipFrom = _tip = tossed ? _tip : Mathf.Min(_tip, Juggled);
                    _landed = tossed && _f.Pos.y - _f.Floor < OnDeck;
                    _landing = 0f;
                    _hipsFrom = _hips.y - _f.Pos.y;
                    break;
                case FState.Down:
                    if (!falling) Begin(false);
                    _landed = true;
                    break;
                case FState.KO when !falling && _f.Topples && HasTopple:
                    Begin(false);
                    _felled = true;
                    (_stoodAt, _deck) = (_f.transform.position.x, _f.Floor);
                    break;
                case FState.KO:
                    var hips = Body;
                    if (!falling) Begin(hips != null && hips.linearVelocity.x * _f.rig.facing > .5f);
                    _tipFrom = _tip;
                    // no further off than the drawing can have been: a body put elsewhere and struck down there is not drawn where it was before
                    if (hips != null) _gap = Vector2.ClampMagnitude(_landed ? new Vector2(_hips.x - hips.position.x, _feet - _f.Floor) : _hips - hips.position, .7f);
                    else _landed = true;
                    break;
                default:
                    On = false;
                    _tip = _along = _landing = 0f;
                    _landed = false;
                    break;
            }
            _was = _f.state;
        }

        /// <summary>His set has the drawing of it. Some foes of the road have none, and drop as after any other knock-out.</summary>
        bool HasTopple => _f.Sprites?.Set is { } set && set.Clips.ContainsKey(SpriteClips.KnockOutLoser);

        void Begin(bool turned)
        {
            On = true;
            _tip = _along = _landing = 0f;
            _landed = false;
            _turned = turned;
            _facingThen = _f.rig.facing;
        }

        /// <summary>The body in the air for <paramref name="left"/> seconds more: the hips are as far along as the flight, the lean a little ahead of it.</summary>
        void Fly(float left)
        {
            _along = Mathf.Max(_along, _clock / Mathf.Max(.001f, _clock + Mathf.Max(0f, left)));
            _tip = Mathf.Max(_tip, Mathf.Lerp(_tipFrom, 1f, Lean(_along)));
        }

        /// <summary>His lean at a share of the flight. The blow is what tips him: most of it comes early, so he does not hang upright in a long one.</summary>
        static float Lean(float along) => Mathf.Lerp(Mathf.Pow(along, .7f), along, along);

        /// <summary>Seconds until a body <paramref name="high"/> metres up is down again.</summary>
        static float Left(float high, float speed, float gravityScale)
        {
            float g = Mathf.Max(.01f, -Physics2D.gravity.y * gravityScale);
            return (speed + Mathf.Sqrt(speed * speed + 2f * g * Mathf.Max(0f, high))) / g;
        }

        Rigidbody2D Body => _f.FallBody(B.Hips);

        /// <summary>Metres from the deck to his hips as his back is about to meet it (<see cref="Picture"/> measures them on his drawing).</summary>
        float Lying { get; set; } = .15f;

        /// <summary>The picture of the fall as it is now, and where its deck line goes. <paramref name="size"/> is world metres of a sheet unit.</summary>
        internal (SpriteClip clip, float exposure, Vector2 feet) Picture(SpriteFighterSet set, float size)
        {
            if (_felled && set.Clips.TryGetValue(SpriteClips.KnockOutLoser, out var topple)) return Topple(topple, size);
            var death = set.Clips[SpriteClips.Death];
            SpriteClip clip = death;
            float part = _landed ? Mathf.Lerp(Lands, 1f, _landing) : _tip * Lands;
            if (!_landed && set.Clips.TryGetValue(SpriteBridge.Launched, out var launched)) { clip = launched; part = _tip; }
            // the last exposure of a clip is one picture: Launched only comes to it as he comes down, or he would lie still in the air
            float last = clip.frameCount - (clip == death ? .01f : .8f);
            float exposure = Mathf.Clamp01(part) * last;
            float hips = Hips(clip, exposure, size);
            Lying = Hips(death, Lands * (death.frameCount - .01f), size);

            Vector2 at = _f.transform.position;
            float floor = _f.Floor;
            if (!_landed && clip != death && _f.state != FState.KO)
            {
                // Low over the deck his hips come down before he is over, and a leg still under him would hold them up: he is further over by then.
                float want = at.y + Mathf.Lerp(_hipsFrom, Lying, _along);
                while (hips > want + .02f && exposure < clip.frameCount - 1.2f)
                {
                    exposure += .1f;
                    hips = Hips(clip, exposure, size);
                }
                float over = exposure / last, done = Lean(_along);
                if (over > _tip)
                {
                    // and goes on from there at once, over what is left of the flight, instead of waiting for it to catch up
                    _tip = over;
                    if (done < 1f) _tipFrom = Mathf.Max(_tipFrom, (over - done) / (1f - done));
                }
            }
            if (_f.state == FState.KO && Body is { } loose)
            {
                // the drawing comes over to the ragdoll in a moment, not at once; on the deck it lies on it, whatever the ragdoll's hips rest on
                Vector2 gap = _gap * (1f - KMath.Smooth01(Mathf.Clamp01(_clock / Settle)));
                at = new Vector2(loose.position.x + gap.x, _landed && !_slid ? floor + gap.y : loose.position.y + gap.y - hips);
            }
            else if (!_landed) at.y += Mathf.Lerp(_hipsFrom, Lying, _along) - hips;
            // his body may spring off the deck once more, but by the time his legs lie still he lies on it
            else if (!_slid) at.y = floor + (at.y - floor) * (1f - _landing);
            at.y = Mathf.Max(floor, at.y);
            return (clip, exposure, at);
        }

        /// <summary>
        /// Felled where he stands. A drawing is centred on his hips, but a stiff body goes over on its heels: his hips go back as far as he leans, short of
        /// the end of the stage.
        /// </summary>
        (SpriteClip, float, Vector2) Topple(SpriteClip clip, float size)
        {
            float exposure = Mathf.Min(_clock * clip.fps, clip.frameCount - .01f);
            float over = Mathf.Sin(Mathf.Clamp(Leans(clip, exposure) - Leans(clip, 0f), 0f, 90f) * Mathf.Deg2Rad);
            float x = _stoodAt - _f.rig.facing * Hips(clip, 0f, size) * over;
            if (_f.ctx?.Bounds is { } stage) x = Mathf.Clamp(x, Mathf.Min(_stoodAt, stage.Left + .5f), Mathf.Max(_stoodAt, stage.Right - .5f));
            if (_f.FloorLedge is { } ledge) x = Mathf.Clamp(x, Mathf.Min(_stoodAt, ledge.Left + .3f), Mathf.Max(_stoodAt, ledge.Right - .3f));
            _landed = exposure >= clip.frameCount - 7;       // the last seven exposures are the landing, as in Death
            return (clip, exposure, new Vector2(x, _deck));
        }

        /// <summary>Degrees he leans over backwards in a picture, from his hips to his neck; 0 for a clip whose manifest has no neck.</summary>
        static float Leans(SpriteClip clip, float exposure)
        {
            var image = clip.images[clip.At(exposure)];
            return image.neck is { Length: 2 } neck ? Mathf.Atan2(image.pivot[0] - neck[0], neck[1] - image.pivot[1]) * Mathf.Rad2Deg : 0f;
        }

        /// <summary>Metres from the deck line of a picture up to his hips in it. 0 for a set whose sheets are not there.</summary>
        internal static float Hips(SpriteClip clip, float exposure, float size) =>
            clip.images[clip.At(exposure)].pivot is not { Length: 2 } ? 0f : SpriteFighterView.Anchor(clip, clip.images[clip.At(exposure)].pivot, default, 1f, size).y;

        /// <summary>Where his hips and the deck line of his drawing have just been drawn, whatever he does: the next fall starts from there.</summary>
        internal void Drawn(Vector2 hips, float feet) => (_hips, _feet) = (hips, feet);
    }
}
