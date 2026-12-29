using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Heavenly Wheel</b> (天輪), the Yari's rage art: six seconds, beat by beat in docs/legendary-arts.md.
    /// <list type="number">
    /// <item><b>The planting.</b> The glaive goes into the deck and the disc on it takes fire, spoke by spoke, while golden cords climb round him.</item>
    /// <item><b>The turns.</b> He tears it out and up through the foe, which hangs; four turns of the glaive pass through it, each quicker than the last. Every one lights
    /// two spokes of a wheel that grows behind it and winds the braid once more round it.</item>
    /// <item><b>The zenith.</b> All twelve spokes burn, the great wheel turns once and stops dead. Nothing moves.</item>
    /// <item><b>Daybreak.</b> He vaults over the wheel and drives the glaive straight down through its hub. The wheel meets the deck and stands on it as half a sun, a pillar
    /// of it comes up, and flames run out along the ground. TENRIN. A knock-out puts out the sun of the scene itself, and it bursts.</item>
    /// </list>
    /// The frames are constants, so the effects, the scene and the sheet keep to one set of numbers. An exposure of the clip lasts four of them.
    /// </summary>
    public sealed class HeavenlyWheelArt : RageArt
    {
        // ---- the beats ----
        public const int Plant = 16, Ignite = 20, RipOut = 48, Launch = 68, Zenith = 168, Still = 196, Crouch = 210, Leap = 216, Top = 242, Plunge = 255, Through = 263, Slam = 267,
            Rise = 316, Whole = 360;
        /// <summary>The passes of the glaive through the foe: each turn is quicker than the one before.</summary>
        public static readonly int[] Passes = { 96, 116, 132, 146 };
        /// <summary>Frames the half sun stands on the deck before it burns away.</summary>
        public const int SunStands = 26;

        // ---- the places ----
        /// <summary>Metres from the hub's place to his feet while he turns, and when he comes down with the point in the hub.</summary>
        public const float Gap = 1.45f, Straddle = .6f;
        /// <summary>How high the foe hangs, how high he leaps, and the wheel's rim: at the launch, after each pass, and at the zenith.</summary>
        public const float Hang = 1.3f, LeapHeight = 4.8f, LaunchRim = 1.15f, ZenithRim = 2.05f;
        static readonly float[] Rims = { 1.35f, 1.53f, 1.7f, 1.85f };
        /// <summary>How near an end of the stage the wheel's middle may stand. A foe nearer than that is carried in. More than <see cref="Gap"/>, so he has room on his side of it.</summary>
        const float WallRoom = 1.7f;
        const float WaveReach = 3.4f;
        /// <summary>The black sun of a knock-out: its height and size, and the real frames after the slam it bursts on.</summary>
        public const float EclipseHeight = 3.7f, EclipseSize = 1.7f;
        public const int EclipseOpens = 58;

        // ---- the blows: 6 + 4 x 4 + 3 + 16 = 41 ----
        public const int LaunchDamage = 6, PassDamage = 4, ZenithDamage = 3, SlamDamage = 16, WaveDamage = 12;

        public override string WeaponId => "nichirin";
        public override string Name => "Heavenly Wheel";
        public override string Kanji => "天輪";
        public override string Word => "TENRIN";
        public override string Clip => "HeavenlyWheel";
        public override int Total => Whole;
        /// <summary>The strip stays on its spot: only <see cref="RageArt.Move"/> carries him.</summary>
        protected override bool Strides => false;

        Vfx.HeavenlyCast _wheel;
        float _side = 1f, _x;               // from Kage to the foe, and where the wheel's middle stands
        float _rim, _turnFrom, _turnTo;     // the rim it grows to; the turn it is in
        int _turnAt, _turnFrames = 1;

        protected override void Begin()
        {
            _side = Side;
            Face(_side);
            _x = Mathf.Clamp(FoeAt.x, StageLeft + WallRoom, StageRight - WallRoom);
            StandIns();
            _wheel = V?.HeavenlyBegin(Kage, _side);
            Camera(1.75f, Kage.Pos.x + _side * .35f, pace: 1.6f);
        }

        protected override void Frame(int f)
        {
            if (f < RipOut) ThePlanting(f);
            else if (f < Zenith) TheTurns(f);
            else if (f < Crouch) TheZenith(f);
            else TheDaybreak(f);
        }

        // =====================================================================================
        //  THE PLANTING
        // =====================================================================================
        void ThePlanting(int f)
        {
            if (f == Plant)
            {
                V?.HeavenlyFoot(_wheel, OnDeck(Kage.Pos.x + _side * Straddle), .9f);
                GameFeel.Shake(.22f);
                GameFeel.Kick(Vector2.down, .06f);
                Sound("art_nichirin_plant", SfxKind.Thud, .78f);
                Camera(1.45f, Kage.Pos.x + _side * .3f, pace: .8f);
            }
            // Twelve partials in one wind-up, exactly two frames apart.
            if (f == Ignite) Sound("art_nichirin_spokes", SfxKind.PerfectChime, .72f);
        }

        // =====================================================================================
        //  THE TURNS
        // =====================================================================================
        void TheTurns(int f)
        {
            if (f == RipOut)
            {
                Move(_x - _side * Gap, 0f, Launch - RipOut - 2, ease: Ease.InOutQuad);
                Camera(2.1f, _x - _side * .5f, pace: 2.2f);
                GameFeel.Shake(.14f);
                Sound("art_nichirin_rip", SfxKind.SwordWhoosh, .75f);
            }
            if (f == Launch) TheLaunch();
            for (int i = 0; i < Passes.Length; i++)
            {
                if (f == Passes[i] - 6) Sound("art_nichirin_braid", SfxKind.SwordWhoosh, .53f + .07f * i, 1f + .07f * i);
                if (f == Passes[i]) ThePass(i);
            }
        }

        void TheLaunch()
        {
            if (!Blow(LaunchDamage, hitstop: 7, shake: .34f)) return;
            V?.HeavenlyBlow(_wheel, Chest, new Vector2(_side * .5f, 1f), 1f);
            Lift(Hang, 18, _x, Ease.OutQuad);
            Light(3, LaunchRim);
            Bound();
            GameFeel.Kick(Vector2.up, .11f);
            GameFeel.Punch(.06f);
            Camera(2.55f, _x - _side * .25f, pace: 2.4f);
            Sound("art_nichirin_launch", SfxKind.HitHeavy, .83f);
        }

        void ThePass(int i)
        {
            if (!Blow(PassDamage, hitstop: 3 + i, shake: .16f + .05f * i)) return;
            V?.HeavenlyBlow(_wheel, Chest, new Vector2(_side, i % 2 == 0 ? -.45f : .3f), .85f + .06f * i);
            Lift(Hang + .05f * (i + 1), 6, _x, Ease.OutQuad);
            Light(5 + 2 * i, Rims[i]);
            if (i < Vfx.HeavenlyCast.Rings - 1) Bound();
            Turn(-60f, 14);
            GameFeel.Kick(new Vector2(_side, -.3f), .06f + .015f * i);
            Camera(2.6f + .06f * i, _x - _side * (.22f - .04f * i), pace: 2.2f);
            Sound("art_nichirin_pass", SfxKind.HitHeavy, .66f + .07f * i, .94f + .09f * i);
            Sound("art_nichirin_turn", SfxKind.Whoosh, .32f + .09f * i, 1.2f - .11f * i);
        }

        /// <summary>So many spokes burn from here on, and the rim grows to where the last of them ends.</summary>
        void Light(int spokes, float rim)
        {
            _rim = rim;
            if (_wheel == null) return;
            for (int k = _wheel.lit; k < spokes; k++) _wheel.litAt[k] = F + 1.5f * (k - _wheel.lit);
            _wheel.lit = Mathf.Max(_wheel.lit, spokes);
            _wheel.heat = 1f;
        }

        void Bound()
        {
            if (_wheel != null && _wheel.bound < Vfx.HeavenlyCast.Rings) _wheel.boundAt[_wheel.bound++] = F;
        }

        void Turn(float degrees, int frames) => (_turnFrom, _turnTo, _turnAt, _turnFrames) = (_turnTo, _turnTo + degrees, F, frames);

        // =====================================================================================
        //  THE ZENITH
        // =====================================================================================
        void TheZenith(int f)
        {
            if (f == Zenith)
            {
                Light(12, ZenithRim);
                Turn(-360f, Still - Zenith);
                Blow(ZenithDamage, hitstop: 9, shake: .4f);
                GameFeel.Flash(Look.hot.WithA(.2f), .14f);
                GameFeel.Punch(.12f);
                Camera(3.35f, _x - _side * .1f, pace: 1.7f);
                Sound("art_nichirin_zenith", SfxKind.Gong, .79f);
            }
            // it stops dead, and so does everything else
            if (f == Still) GameFeel.Shake(.12f);
        }

        // =====================================================================================
        //  DAYBREAK
        // =====================================================================================
        void TheDaybreak(int f)
        {
            switch (f)
            {
                case Leap:
                    V?.HeavenlyFoot(_wheel, OnDeck(Kage.Pos.x), 1.1f);
                    Move(_x - _side * (Straddle + .15f), LeapHeight, Top - Leap, ease: Ease.OutCubic);
                    Camera(4.35f, _x, 3.45f, 2.4f);
                    GameFeel.Shake(.16f);
                    Sound("art_nichirin_vault", SfxKind.Whoosh, .8f);
                    break;
                case Top:
                    Sound("art_nichirin_breath", SfxKind.Whoosh, .66f);
                    Move(_x - _side * Straddle, LeapHeight + .12f, Plunge - Top, ease: Ease.OutQuad);     // a breath over the sun
                    break;
                case Plunge:
                    Move(_x - _side * Straddle, 0f, Slam - Plunge, ease: Ease.InQuad);
                    Sound("art_nichirin_dive", SfxKind.SwordWhoosh, .72f);
                    break;
                case Through:
                    // the point is in the hub: the foe and the wheel go down with it
                    if (Live) Lift(0f, Slam - Through - 1, _x, Ease.InQuad);
                    GameFeel.Hitstop(4);
                    Camera(3.6f, _x, pace: 4f);
                    GameFeel.Kick(Vector2.down, .12f);
                    Sound("art_nichirin_hub", SfxKind.HitHeavy, .77f);
                    break;
                case Slam:
                    TheSlam();
                    break;
                case Slam + 22:
                    Camera(Killed ? 3.35f : 3f, _x, pace: 1.2f);
                    break;
                case Slam + SunStands:
                    Sound("art_nichirin_sunset", SfxKind.Whoosh, .65f);
                    break;
                case Rise:
                    Camera(Killed ? 2.9f : 2.35f, Killed ? _x : Kage.Pos.x + _side * .4f, pace: 1f);
                    break;
            }
        }

        void TheSlam()
        {
            Vector2 deck = OnDeck(_x), at = Chest;
            if (_wheel != null) _wheel.slammed = F;
            GameFeel.ImpactFrame(Look.deep.WithA(.74f), 2f / 60f);
            GameFeel.Kick(Vector2.down, .17f);
            Camera(3.45f, _x, pace: 6f);
            Sound("art_nichirin_slam", SfxKind.Gong);
            Sound("art_nichirin_pillar", SfxKind.Ultimate, .82f);
            bool killed = Finish(SlamDamage, new Vector2(2.4f, 6.6f), at, hitstop: 12, slow: .3f, slowSeconds: .5f, shake: .9f, punch: .17f);
            V?.HeavenlySlam(_wheel, deck, killed);
            if (killed) Sound("art_nichirin_eclipse", SfxKind.Shatter, .72f);
            // the wave along the deck throws whoever else stands near
            BlowAround(_x, WaveReach, WaveDamage, new Vector2(2.2f, 4.2f), launch: true, stun: 70);
        }

        // =====================================================================================
        //  WHAT THE EFFECTS ARE TOLD
        // =====================================================================================
        protected override void Draw(float dt, float real)
        {
            if (_wheel == null) return;
            var w = _wheel;
            float f = w.frame = Mathf.Clamp(w.frame + dt * 60f, F, F + .999f), was = w.radius;
            w.feet = NichirinPen.In(Kage.Sprites != null ? new Vector2(Kage.Sprites.X, Kage.Pos.y) : Kage.Pos, _side);
            Vector2 grip = NichirinPen.In(Weapon(0f), _side), tip = NichirinPen.In(Weapon(1f), _side);
            w.disc = Vector2.Lerp(grip, tip, .64f);
            if (f > Launch + 9 && f < Zenith) w.Blade(grip, tip);
            w.heat = Mathf.Max(0f, w.heat - dt * 60f / (w.lit >= 12 ? 9f : 5f));
            float u = Mathf.Clamp01((f - _turnAt) / _turnFrames);
            w.turn = Mathf.Lerp(_turnFrom, _turnTo, w.lit >= 12 ? 1f - Mathf.Pow(1f - u, 2.2f) : KMath.Apply(Ease.OutExpo, u));
            if (w.slammed >= 0f)
            {
                // half a sun on the deck: it swells with the blow and settles
                float t = f - w.slammed;
                w.hub = new Vector2(_x * _side, w.deck);
                w.radius = ZenithRim * (1f + .34f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 12f)));
                return;
            }
            float high = Live && F < Through ? Chest.y : w.hub.y;
            if (f >= Through) high = Mathf.Lerp(_through, w.deck, KMath.Apply(Ease.InQuad, Mathf.Clamp01((f - Through) / (Slam - Through))));
            else _through = high;
            w.hub = new Vector2(Mathf.Lerp(FoeAt.x, _x, F < Launch + 18 ? KMath.Smooth01((f - Launch) / 18f) : 1f) * _side, high);
            w.radius = Mathf.Lerp(was, _rim, 1f - Mathf.Exp(-dt * 13f));
        }

        float _through;

        protected override void End(bool cut)
        {
            V?.HeavenlyEnd(_wheel, cut);
            _wheel = null;
        }

        static Vector2 OnDeck(float x) => new(x, 0f);

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>
        /// The art in the clips he has: the plant of the Pillar Stance, Sunrise for the launch, Sun Wheel's whole turn again and again, Returning Light held up to the wheel, the
        /// jump, and the Pillar Stance's own fall with the point straight down.
        /// </summary>
        void StandIns()
        {
            const string pillar = "FinisherYariPillar", wheel = "nichirin.wheel", rise = "nichirin.rise", up = "nichirin.reverse";
            // where in Sun Wheel's turn the blade goes up through the foe; a turn runs from its first blow (3) to its second (9)
            const float First = 3f, Meets = 8.2f, Second = 9f, Round = Second - First;
            StandIn(0, Plant, pillar, 0f, 5f);
            StandIn(Plant, RipOut - Plant, pillar, 5f, 8f);
            StandIn(RipOut, 8, pillar, 38f, 40f);
            StandIn(RipOut + 8, 8, rise, 1f, 3f);
            StandIn(RipOut + 16, 12, rise, 3f, 6f);
            int from = Launch + 8;
            float at = 2f;
            foreach (int pass in Passes)
            {
                StandIn(from, pass - from, wheel, at, Meets);
                float pace = Round / (pass - from + 2f);
                int home = Mathf.Max(1, Mathf.RoundToInt((Second - Meets) / pace));
                StandIn(pass, home, wheel, Meets, Second);
                (from, at) = (pass + home, First);
            }
            StandIn(from, Zenith - 10 - from, wheel, First, 5f);
            StandIn(Zenith - 10, 10, up, 3f, 5f);
            StandIn(Zenith, Crouch - Zenith, up, 5f, 6.4f);
            StandIn(Crouch, Leap - Crouch, "Crouch", 0f, 1.5f);
            StandIn(Leap, 12, "nichirin.fall", 1f, 3f);
            StandIn(Leap + 12, Top - Leap - 12, "nichirin.fall", 3f, 5.4f);
            StandIn(Top, 8, pillar, 62f, 65f);
            StandIn(Top + 8, Plunge - Top - 8, pillar, 65f, 67f);
            StandIn(Plunge, Slam - Plunge, pillar, 67f, 68f);
            StandIn(Slam, 8, pillar, 5f, 6f);
            StandIn(Slam + 8, Rise - Slam - 8, pillar, 6f, 8.4f);
            StandIn(Rise, 12, pillar, 37f, 39.4f);
            StandIn(Rise + 12, Whole - Rise - 12, "Idle", 0f, 3f);
        }
    }
}
