using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Severed Horizon</b> (天開断), Tenkai's rage art: 6.2 seconds, beat by beat in docs/weapon-moves/tenkai.md.
    /// <list type="number">
    /// <item><b>The breach.</b> Both swords come down before the foe, and behind it the air tears from the deck to the sky.</item>
    /// <item><b>The seam.</b> He lunges through the foe into the tear and is gone. Three times he stands in the air for five frames, each time where nobody could, and each time
    /// a cut of two rails goes through the whole picture. The tear opens into a black hole with mirror shards round it.</item>
    /// <item><b>The silence.</b> Twenty-four frames in which nothing moves and nothing sounds.</item>
    /// <item><b>The closing.</b> He steps out past the foe, turns, and shuts both swords on the horizon. The tear is shorn in two, its ends run into one white point, and that
    /// bursts. TENKAI. A knock-out cuts the screen itself in three (Hud.ScreenCleave.cs).</item>
    /// </list>
    /// The frames are constants, so the effects, the scene and the sheet keep to one set of numbers.
    /// </summary>
    public sealed class SeveredHorizonArt : RageArt
    {
        // ---- the beats ----
        public const int Catch = 8, Rear = 12, Breach = 34, Coil = 73, Lunge = 82, Pierce = 86, Gone = 96, Hush = 221, Return = 245, Turn = 256, Close = 268, Point = 282, Rest = 318, Whole = 372;
        /// <summary>The three cuts out of nowhere. He is seen from two frames before each until two after it.</summary>
        public static readonly int[] Cuts = { 126, 158, 186 };
        const int Before = 2, After = 3, DoorOpens = 8;

        // ---- the places, in metres from the foe ----
        /// <summary>The tear stands this far behind the foe, and he this far before it.</summary>
        public const float Behind = .55f, Reach = 1.25f;
        /// <summary>How near an end of the stage the tear may stand: on his side there is room for the foe and him before it, on the far side for the cut from behind.</summary>
        const float NearRoom = Behind + Reach + 1.1f, FarRoom = 1.75f;
        /// <summary>How high the foe hangs before the black hole.</summary>
        public const float Hang = .55f;
        const float WaveReach = 3.2f;
        // where he stands for each cut (x towards the tear, y over the deck), which way he looks, and the angle of the cut as seen from his first side
        static readonly (float x, float y, float look, float angle)[] Angles = { (-1.2f, .35f, 1f, 36f), (1.15f, 1f, -1f, 107f), (-1.05f, 1.1f, 1f, -31f) };

        // ---- the blows: 6 + 4 + 5 + 5 + 6 + 18 = 44 ----
        public const int BreachDamage = 6, PierceDamage = 4, CloseDamage = 18, WaveDamage = 12;
        public static readonly int[] CutDamage = { 5, 5, 6 };

        public override string WeaponId => "tenkai";
        public override string Name => "Severed Horizon";
        public override string Kanji => "天開断";
        public override string Word => "TENKAI";
        public override string Clip => "SeveredHorizon";
        public override int Total => Whole;
        public override float BandSeconds => 1.08f;
        /// <summary>Two rails and nothing between them: no star over it.</summary>
        public override bool QuietKnockOut => true;
        /// <summary>Only <see cref="RageArt.Move"/> and <see cref="RageArt.Place"/> carry him.</summary>
        protected override bool Strides => false;

        /// <summary>The silence: what drifts in the scene stands still as well.</summary>
        internal bool Still => F >= Hush && F < Return;

        Vfx.TenkaiCast _cast;
        Vfx.RiftFx _door;
        float _side = 1f, _x, _foe, _near, _clock;      // from Kage to the foe; the tear; where the foe and he stand before it

        protected override void Begin()
        {
            _side = Side;
            Face(_side);
            float lo = StageLeft + (_side > 0f ? NearRoom : FarRoom), hi = StageRight - (_side > 0f ? FarRoom : NearRoom);
            _x = lo <= hi ? Mathf.Clamp(FoeAt.x + _side * Behind, lo, hi) : (lo + hi) * .5f;
            _foe = _x - _side * Behind;
            _near = _foe - _side * Reach;
            StandIns();
            _cast = V?.TenkaiArtBegin(Kage, _side, _x);
            Camera(1.7f, Kage.Pos.x + _side * .35f, pace: 1.6f);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Coil) TheBreach(f);
                else if (f < Hush) TheSeam(f);
                else TheClosing(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE BREACH
        // =====================================================================================
        void TheBreach(int f)
        {
            switch (f)
            {
                case Catch:
                    // the air already leans to where it will tear: a foe too near an end of the stage is drawn in with it
                    Bind();
                    Lift(0f, Breach - Catch - 6, _foe, Ease.InOutQuad);
                    Sound("art_tenkai_raise", SfxKind.SwordWhoosh, .7f);
                    break;
                case Rear:
                    Move(_near, 0f, Breach - Rear - 2, .32f, Ease.InOutQuad);
                    Camera(2.1f, _foe - _side * .3f, pace: 1.8f);
                    break;
                case Breach:
                    Blow(BreachDamage, hitstop: 7, shake: .46f);
                    V?.TenkaiArtTear(_cast);
                    GameFeel.Kick(Vector2.down, .14f);
                    GameFeel.Punch(.09f);
                    Camera(3.05f, _x - _side * .55f, pace: 3.4f);
                    Sound("art_tenkai_breach", SfxKind.HitHeavy, .84f);
                    Sound("art_tenkai_tear", SfxKind.Crescent, .74f);
                    break;
            }
        }

        // =====================================================================================
        //  THE SEAM
        // =====================================================================================
        void TheSeam(int f)
        {
            switch (f)
            {
                case Coil:
                    Camera(2.45f, _x - _side * .7f, pace: 2f);
                    break;
                case Lunge:
                    Move(_x, 0f, 12, ease: Ease.InOutQuad);
                    Sound("art_tenkai_lunge", SfxKind.SwordWhoosh, .74f);
                    break;
                case Pierce:
                    Blow(PierceDamage, hitstop: 5, shake: .26f);
                    V?.TenkaiArtWiden(_cast, .42f, .16f);
                    V?.TenkaiArtSpray(_cast, Chest, _side > 0f ? 0f : 180f, 34f, 8, 2.1f, .09f, 20f);
                    GameFeel.Kick(new Vector2(_side, 0f), .09f);
                    Camera(2.9f, _x - _side * .35f, pace: 2.2f);
                    Sound("art_tenkai_pierce", SfxKind.HitHeavy, .75f);
                    break;
                case Gone:
                    V?.Ghost(Kage.rig, Color.black, .16f);
                    Hide(true);
                    Lift(Hang, 22, _foe, Ease.OutQuad);
                    Camera(3.15f, _x - _side * .25f, pace: 1.6f);
                    Sound("art_tenkai_swallow", SfxKind.Whoosh, .76f);
                    break;
                case Gone + 9:
                    Sound("art_tenkai_orbit", SfxKind.PerfectChime, .5f);
                    break;
            }
            for (int i = 0; i < Cuts.Length; i++)
            {
                int at = Cuts[i];
                var (x, y, look, _) = Angles[i];
                if (f == at - DoorOpens) Place(_foe + _side * x, y, _side * look);
                if (f == at - Before) Hide(false);
                if (f == at) TheCut(i);
                if (f == at + After) Hide(true);
            }
        }

        void TheCut(int i)
        {
            float angle = Angles[i].angle;
            Vector2 way = KMath.Dir(_side > 0f ? angle : 180f - angle);
            Blow(CutDamage[i], hitstop: i == 2 ? 6 : 4, shake: .24f + .07f * i);
            V?.TenkaiArtRails(_cast, Chest, KMath.Ang(way), .085f + .012f * i, .3f, 13f);
            V?.TenkaiArtSpray(_cast, Chest, KMath.Ang(way), 46f, 9 + 2 * i, 2.6f, .1f, 24f);
            V?.TenkaiArtWiden(_cast, .5f + .1f * i, .58f + .38f * i);
            GameFeel.Kick(way, .08f + .02f * i);
            GameFeel.Punch(.05f + .02f * i);
            Camera(3.2f + .07f * i, _x - _side * .25f, pace: 2f);
            Sound("art_tenkai_rails", SfxKind.TimeSlice, .7f + .07f * i, 1.06f - .07f * i);
            Sound("art_tenkai_widen", SfxKind.Crescent, .5f + .08f * i, 1.1f - .1f * i);
        }

        // =====================================================================================
        //  THE SILENCE, AND THE CLOSING
        // =====================================================================================
        void TheClosing(int f)
        {
            switch (f)
            {
                case Return:
                    Place(_x, 0f, -_side);
                    Hide(false);
                    Move(_near, 0f, Turn - Return, ease: Ease.OutCubic);
                    Lift(0f, 13, _foe, Ease.InOutQuad);
                    V?.TenkaiArtGather(_cast);
                    Camera(2.5f, _x - _side * .7f, pace: 1.7f);
                    Sound("art_tenkai_return", SfxKind.Whoosh, .62f);
                    break;
                case Turn:
                    Face(_side);
                    Sound("art_tenkai_shears", SfxKind.SwordWhoosh, .7f);
                    break;
                case Close:
                    TheSevering();
                    break;
                case Close + 24:
                    Camera(Killed ? 2.9f : 2.7f, _x - _side * .6f, pace: 1.2f);
                    break;
                case Point:
                    // both ends of the tear are in one place
                    GameFeel.Shake(.34f);
                    GameFeel.Punch(.06f);
                    Sound("art_tenkai_point", SfxKind.Shatter, .8f);
                    break;
                case Rest:
                    Camera(2.2f, Kage.Pos.x + _side * .4f, pace: 1f);
                    break;
            }
        }

        void TheSevering()
        {
            Vector2 at = Chest;
            GameFeel.ImpactFrame(Look.deep.WithA(.74f), 2f / 60f);
            GameFeel.Kick(new Vector2(_side, 0f), .17f);
            V?.TenkaiArtSever(_cast, at);
            Camera(3.3f, _x - _side * .55f, pace: 6f);
            Sound("art_tenkai_sever", SfxKind.Ultimate);
            bool killed = Finish(CloseDamage, new Vector2(4f, 2.2f), at, hitstop: 12, slow: .3f, slowSeconds: .5f, shake: .85f, punch: .16f);
            BlowAround(at.x, WaveReach, WaveDamage, new Vector2(2.6f, 3.6f), launch: true, stun: 70);
            if (!killed) return;
            float way = _side;
            Kage.Guarded(() => { if (Screen is { } hud) hud.CleaveScreen(at, way, .2f); });
            Sound("art_tenkai_cleft", SfxKind.Shatter, .78f);
        }

        // =====================================================================================
        //  WHAT THE EFFECTS ARE TOLD
        // =====================================================================================
        protected override void Draw(float dt, float real)
        {
            _clock += real;
            if (_cast != null)
            {
                _cast.frame = Mathf.Clamp(_cast.frame + dt * 60f, F, F + .999f);
                _cast.Go(Still ? 0f : dt);
            }
            Doors(real);
        }

        /// <summary>He comes out of a rift and goes back into it: the one his Breach leaves in a fight, for as long as he is there.</summary>
        void Doors(float real)
        {
            if (V == null) return;
            for (int i = 0; i < Cuts.Length; i++)
            {
                if (F < Cuts[i] - DoorOpens || F > Cuts[i] + After) continue;
                _door ??= new Vfx.RiftFx();
                var (x, y, look, _) = Angles[i];
                _door.Tick(Kage, i + 1, new Vector2(_foe + _side * (x - look * .42f), Mathf.Max(1.1f, y + 1f)), 1f, _clock, real);
                return;
            }
            if (_door is { Busy: true }) _door.Tick(Kage, 0, default, 0f, _clock, real);
        }

        protected override void End(bool cut)
        {
            _door?.Drop();
            _door = null;
            V?.TenkaiArtEnd(_cast, cut);
            _cast = null;
            if (cut) V?.LetGo(this, 8f / 60f);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The art in the clips he has. Every clip's striking exposure begins on the frame of its blow.</summary>
        void StandIns()
        {
            const string breach = TenkaiMoves.BreachId, step = "tenkai.step", close = "tenkai.close";
            StandIn(0, 26, breach, 0f, 3.95f);
            StandIn(26, Breach - 26, breach, 4f, 4.95f);
            StandIn(Breach, 5, breach, 5.05f, 6f);
            StandIn(Breach + 5, Coil - Breach - 5, breach, 6f, 8.95f);
            StandIn(Coil, Pierce - Coil, step, 0f, 2.95f);
            StandIn(Pierce, 4, step, 3.05f, 4f);
            StandIn(Pierce + 4, 10, step, 4f, 5.5f);
            Flashed(Cuts[0], "tenkai.split", 4f);
            Flashed(Cuts[1], TenkaiMoves.RiseId, 4f);
            Flashed(Cuts[2], "tenkai.cleave", 3f);
            StandIn(Return, Turn - Return, step, 3f, 5.95f);
            StandIn(Turn, Close - Turn, close, .8f, 3.95f);
            StandIn(Close, 5, close, 4.05f, 5f);
            StandIn(Close + 5, 20, close, 5f, 6.95f);
            StandIn(Close + 25, Rest - Close - 25, close, 7f, 9.9f);
            StandIn(Rest, Whole - Rest, "Idle", 0f, 5.5f);

            void Flashed(int at, string clip, float strike)
            {
                StandIn(at - Before - 1, Before + 1, clip, strike - 1f, strike - .05f);
                StandIn(at, After + 1, clip, strike + .05f, strike + 1.6f);
            }
        }
    }
}
