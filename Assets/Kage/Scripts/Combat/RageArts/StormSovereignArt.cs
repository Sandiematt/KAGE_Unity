using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Storm Sovereign</b> (龍神降臨), Ryūjin's rage art: six seconds (docs/weapon-moves/ryujin.md). Everything is dark and dry until the horns have the foe; the storm is what the catch sets free.
    /// <list type="number">
    /// <item><b>The sweep.</b> He goes in low and the Prong Sweep takes the foe up, high over the dark coast.</item>
    /// <item><b>The catch.</b> He stays on the deck, steps in under it, and the fork takes it out of the air between the horns. The sky goes off and the rain begins.</item>
    /// <item><b>The sovereign.</b> The head of a dragon as high as the gate behind it comes out of the storm, straight on, and shuts its jaws on the foe. Three times they bite, and each time
    /// lightning goes across both gaps of the fork.</item>
    /// <item><b>The claim.</b> He levers the foe down onto the deck, slides back, and waits while the clouds part over it. Dragon's Claim goes through, and three pillars come down: an ivory lance
    /// and a violet horn on either side of it. RYUJIN. A knock-out parts the screen in three along the two gaps (Hud.StormSplit.cs).</item>
    /// </list>
    /// The frames are constants, so the effects, the scene and the sheet keep to one set of numbers.
    /// </summary>
    public sealed class StormSovereignArt : RageArt
    {
        // ---- the beats ----
        public const int Slide = 3, Spin = 14, Sweep = 32, Falls = 56, Under = 62, Catch = 88, Awakes = 107, Release = 213, Down = 226, Back = 228, Part = 240, Drive = 252, Claim = 258, Rise = 306, Whole = 360;
        /// <summary>The jaws shut on these, and the gaps of the fork light up.</summary>
        public static readonly int[] Shocks = { 124, 150, 176 };

        // ---- the places ----
        /// <summary>Metres from his feet to the foe as he sweeps, while the horns hold it, as he waits, and as the claim goes through.</summary>
        public const float SweepReach = 1.55f, HoldReach = .86f, WaitReach = 1.75f, ClaimReach = 1.45f;
        /// <summary>How high the sweep throws the foe, and how high it hangs on the horns: its feet.</summary>
        public const float Thrown = 2.25f, Held = 1.25f;
        /// <summary>It sinks by so much on the shaft before each shock, and is thrown back up by it.</summary>
        const float Sags = .1f;
        /// <summary>How near an end of the stage he may stand, and the foe when the pillars come down on it.</summary>
        const float KageRoom = 1.1f, FoeRoom = 1.6f;

        // ---- the blows: 5 + 5 + 3 x 4 + 20 = 42 ----
        public const int SweepDamage = 5, CatchDamage = 5, ShockDamage = 4, ClaimDamage = 20, AroundDamage = 12;
        public const float AroundReach = 3.2f;
        /// <summary>Real seconds from the last blow to the parting of the screen: the word and all three pillars stand by then.</summary>
        const float SplitDelay = .2f;

        public override string WeaponId => "ryujin";
        public override string Name => "Storm Sovereign";
        public override string Kanji => "龍神降臨";
        public override string Word => "RYUJIN";
        public override string Clip => "StormSovereign";
        public override int Total => Whole;
        public override float BandSeconds => 1.08f;
        /// <summary>The clips stay on their spot: only <see cref="RageArt.Move"/> carries him.</summary>
        protected override bool Strides => false;

        // ---- what the scene reads (StormSovereignScene) ----
        /// <summary>The horns have the foe: it rains.</summary>
        internal bool Storm { get; private set; }
        /// <summary>The clouds have parted over <see cref="Where"/>.</summary>
        internal bool Parted { get; private set; }
        /// <summary>How often the sky has gone off, and how bright it was the last time, 0 to 1.</summary>
        internal int Strikes { get; private set; }
        internal float Force { get; private set; }
        /// <summary>World x of the place it all comes down on.</summary>
        internal float Where => _x;

        Vfx.StormCast _storm;
        float _side = 1f, _x, _from;    // from him to the foe as he strikes; where the foe is held; where he sweeps from
        bool _turns;                    // a wall behind him leaves the sweep no room: he goes through under the foe and strikes from its other side

        protected override void Begin()
        {
            _side = Side;
            Face(_side);
            float back = FoeAt.x - _side * SweepReach;
            _turns = back < StageLeft + KageRoom || back > StageRight - KageRoom;
            if (_turns) _side = -_side;
            _from = FoeAt.x - _side * SweepReach;
            // the wait is the furthest he goes back from the foe, so this leaves him room for all of it
            float low = StageLeft + (_side > 0f ? KageRoom + WaitReach : FoeRoom), high = StageRight - (_side > 0f ? FoeRoom : KageRoom + WaitReach);
            _x = low < high ? Mathf.Clamp(FoeAt.x, low, high) : (StageLeft + StageRight) * .5f;
            StandIns();
            V?.Making(this);
            try { _storm = V?.RyujinStormBegin(Kage, _side); }
            finally { V?.Making(null); }
            Camera(1.85f, Kage.Pos.x + Facing * .4f, pace: 1.4f);
        }

        /// <summary>He goes forward to where he sweeps from, and far enough for the slide.</summary>
        bool Slides => _turns || (_from - Kage.Pos.x) * _side > .55f;

        protected override void Frame(int f)
        {
            // what it fires is the art's own, so that a cut takes all of it along
            V?.Making(this);
            try
            {
                if (f < Under) TheSweep(f);
                else if (f < Awakes) TheCatch(f);
                else if (f < Release) TheSovereign(f);
                else TheClaim(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE SWEEP. Dark and dry
        // =====================================================================================
        void TheSweep(int f)
        {
            if (_turns && Facing != _side && (Kage.Pos.x - FoeAt.x) * _side < 0f) Face(_side);      // he is through under it
            if (f == Slide)
            {
                if (Slides) V?.Ghost(Kage.rig, Look.deep, .22f);
                Move(_from, 0f, Spin + 10 - Slide, ease: Ease.InOutQuad);
                Camera(2.15f, (_from + FoeAt.x) * .5f, pace: 1.6f);
                Sound("art_ryujin_slide", SfxKind.Whoosh, .7f);
            }
            if (f == Spin + 4 && Live && FoeAt.y > .05f) Bind();            // a foe caught in the air is drawn down first
            if (f == Sweep - 6)
            {
                Face(_side);
                Sound("art_ryujin_haul", SfxKind.SwordWhoosh, .78f);
            }
            if (f == Sweep)
            {
                Blow(SweepDamage, hitstop: 7, shake: .32f);
                V?.RyujinPierced(_storm, Chest, new Vector2(_side * .45f, 1f), 1.35f, false);
                Lift(Thrown, 21, _x, Ease.OutQuad);
                GameFeel.Kick(Vector2.up, .1f);
                GameFeel.Punch(.05f);
                Camera(2.7f, _x - _side * .45f, 2.02f, 2.6f);
                Sound("art_ryujin_prongs", SfxKind.HitHeavy, .82f);
            }
            if (f == Falls) Lift(Held, Catch - Falls, _x, Ease.InQuad);
        }

        // =====================================================================================
        //  THE CATCH
        // =====================================================================================
        void TheCatch(int f)
        {
            if (f == Under)
            {
                float far = Mathf.Abs(_x - _side * HoldReach - Kage.Pos.x);
                Move(_x - _side * HoldReach, 0f, 19, .04f + .05f * far, Ease.InOutQuad);        // in under it, just off the deck
                Camera(2.45f, _x - _side * .4f, 1.8f, 1.5f);
                Sound("art_ryujin_under", SfxKind.Whoosh, .6f);
            }
            if (f == Catch - 4) Sound("art_ryujin_fork", SfxKind.SwordWhoosh, .74f);
            if (f == Catch)
            {
                Blow(CatchDamage, hitstop: 9, shake: .4f);
                Storm = true;
                Strike(.85f, .2f);
                if (_storm != null) (_storm.caught, _storm.mouth, _storm.size) = (F, new Vector2(_x, Held + Chest.y - FoeAt.y), Mathf.Clamp((Chest.y - FoeAt.y) / 1.05f, 1f, 1.35f));
                V?.RyujinCaught(_storm, Chest);
                GameFeel.Kick(Vector2.down, .09f);
                GameFeel.Punch(.08f);
                Sound("art_ryujin_catch", SfxKind.HitHeavy, .86f);
                Sound("art_ryujin_rain", SfxKind.Whoosh, .62f);
            }
        }

        /// <summary>The sky goes off: in the scene, on the dragon and in the gaps of the fork.</summary>
        void Strike(float force, float flash)
        {
            Strikes++;
            Force = force;
            if (_storm != null) _storm.Struck(force);
            if (flash > 0f) GameFeel.Flash(Look.hot.WithA(flash * .7f), .12f);
        }

        // =====================================================================================
        //  THE SOVEREIGN
        // =====================================================================================
        void TheSovereign(int f)
        {
            if (f == Awakes)
            {
                Camera(3.15f, _x - _side * .15f, 2.4f, 1.9f);
                Sound("art_ryujin_awake", SfxKind.Thud, .8f);
            }
            if (f > Awakes && f < Shocks[0] && f % 4 == 0) GameFeel.Shake(.05f);
            for (int i = 0; i < Shocks.Length; i++)
            {
                if (f == Shocks[i] - 9) Lift(Held - Sags, 8);
                if (f == Shocks[i]) TheShock(i);
            }
        }

        void TheShock(int i)
        {
            Blow(ShockDamage, hitstop: 5 + i, shake: .3f + .07f * i);
            Lift(Held, 3, ease: Ease.OutQuad);
            Strike(.8f + .1f * i, 0f);
            V?.RyujinShock(_storm, Chest, i);
            GameFeel.Kick(i % 2 == 0 ? Vector2.down : Vector2.up, .09f + .02f * i);
            GameFeel.Punch(.06f + .02f * i);
            Camera(3.15f - .09f * i, _x - _side * .1f, 2.4f - .03f * i, 2.4f);
            if (i == 0) Sound("art_ryujin_jaws", SfxKind.HitHeavy, .84f);
            Sound("art_ryujin_rungs", SfxKind.HitHeavy, .72f + .08f * i, 1.05f - .07f * i);
        }

        // =====================================================================================
        //  THE CLAIM
        // =====================================================================================
        void TheClaim(int f)
        {
            switch (f)
            {
                case Release + 1:
                    Lift(0f, Down - f, _x, Ease.InQuad);
                    Camera(2.5f, _x - _side * .4f, pace: 2.4f);
                    Sound("art_ryujin_lever", SfxKind.SwordWhoosh, .7f);
                    break;
                case Down:
                    V?.RyujinFloored(_storm, OnDeck(_x));
                    GameFeel.Shake(.34f);
                    GameFeel.Kick(Vector2.down, .1f);
                    Sound("art_ryujin_floor", SfxKind.Thud, .8f);
                    break;
                case Back:
                    Move(_x - _side * WaitReach, 0f, Part - Back - 1, ease: Ease.OutQuad);
                    Camera(3.5f, _x - _side * .45f, 2.75f, 1.7f);       // up, to where the clouds will part
                    Sound("art_ryujin_back", SfxKind.Whoosh, .58f);
                    break;
                case Part:
                    Parted = true;
                    if (_storm != null) _storm.parted = F;
                    Sound("art_ryujin_part", SfxKind.Whoosh, .72f);
                    break;
                case Drive:
                    Move(_x - _side * ClaimReach, 0f, Claim - Drive, ease: Ease.InQuad);
                    Camera(3.1f, _x - _side * .25f, pace: 3f);
                    Sound("art_ryujin_drive", SfxKind.SwordWhoosh, .8f);
                    break;
                case Claim:
                    ThePillars();
                    break;
                case Claim + 20:
                    Camera(Killed ? 3.2f : 2.8f, _x - _side * .3f, pace: 1.1f);
                    break;
                case Rise:
                    Camera(2.3f, Kage.Pos.x + _side * .5f, pace: 1f);
                    break;
            }
        }

        void ThePillars()
        {
            Vector2 at = Chest;
            Strike(1f, 0f);
            GameFeel.ImpactFrame(Look.deep.WithA(.76f), 2f / 60f);
            GameFeel.Kick(Vector2.down, .17f);
            Camera(3.3f, _x, pace: 6f);
            Sound("art_ryujin_claim", SfxKind.HitHeavy);
            Sound("art_ryujin_pillars", SfxKind.Ultimate, .88f);
            bool killed = Finish(ClaimDamage, new Vector2(8f, 3.8f), at, hitstop: 12, slow: .3f, slowSeconds: .5f, shake: .9f, punch: .17f);
            V?.RyujinPillars(_storm, new Vector2(at.x, 0f), at.y);
            BlowAround(at.x, AroundReach, AroundDamage, new Vector2(2.6f, 4.2f), launch: true, stun: 70);
            if (!killed) return;
            Kage.Guarded(() => { if (Screen is { } hud) hud.SplitStorm(at, Look, SplitDelay); });
            Sound("art_ryujin_split", SfxKind.Shatter, .8f);
        }

        // =====================================================================================
        //  WHAT THE EFFECTS ARE TOLD
        // =====================================================================================
        protected override void Draw(float dt, float real)
        {
            if (_storm == null) return;
            _storm.clock += real;
            _storm.frame = Mathf.Clamp(_storm.frame + dt * 60f, F, F + .999f);
            _storm.heat = Mathf.Max(0f, _storm.heat - dt * 5.5f);
            _storm.Fork(Weapon(0f), Weapon(1f));
            if (!Finished) _storm.foe = Chest;
        }

        protected override void End(bool cut)
        {
            V?.RyujinStormEnd(_storm, cut);
            _storm = null;
            if (cut) V?.LetGo(this, 7f / 60f);
        }

        static Vector2 OnDeck(float x) => new(x, 0f);

        // =====================================================================================
        //  HIS PICTURES
        // =====================================================================================
        /// <summary>
        /// The Tidal Surge's slide in, the Prong Sweep with its strike (5) on the frame of the blow, Fork Intercept with its own (4) on the catch and the drawing after it held, where the horns stand
        /// round the chest of a foe that hangs there; before each shock the fork sinks to the first drawing of Dragon's Claim and is thrown up again. The Claim's own windup levers the foe down, the
        /// slide of the Surge takes him back on his knees, and the Claim's strike (4) is the last blow.
        /// </summary>
        void StandIns()
        {
            const string surge = "ryujin.impale", prongs = RyujinMoves.ProngsId, fork = RyujinMoves.ForkId, claim = RyujinMoves.ClaimId;
            const float Horns = 4.35f, Sunk = .7f;
            if (Slides)
            {
                StandIn(0, Spin, surge, 0f, 3.9f);
                StandIn(Spin, Sweep - 4 - Spin, prongs, 1.2f, 3.9f);
            }
            else StandIn(0, Sweep - 4, prongs, 0f, 3.9f);
            StandIn(Sweep - 4, 4, prongs, 4f, 4.9f);
            StandIn(Sweep, 6, prongs, 5f, 6.9f);
            StandIn(Sweep + 6, 8, prongs, 7f, 7.9f);
            StandIn(Sweep + 14, Under - Sweep - 14, prongs, 8f, 10.9f);
            StandIn(Under, 14, fork, 0f, 2.4f);
            StandIn(Under + 14, Catch - Under - 14, fork, 2.5f, 3.9f);
            StandIn(Catch, 2, fork, 4f, 4.3f);
            StandIn(Catch + 2, 8, fork, Horns, Horns);
            foreach (int shock in Shocks)
            {
                StandIn(shock - 7, 7, claim, Sunk, Sunk);
                StandIn(shock, 8, fork, Horns, Horns);
            }
            StandIn(Release + 1, Down - Release - 1, claim, Sunk, 1.9f);
            StandIn(Down, Back - Down, claim, 2f, 2f);
            StandIn(Back, Part - Back, surge, 3.9f, 2.8f);
            StandIn(Part, Drive - Part, surge, 2.7f, 2.5f);
            StandIn(Drive, 2, claim, 2.4f, 2.9f);
            StandIn(Drive + 2, Claim - Drive - 2, claim, 3f, 3.9f);
            StandIn(Claim, 8, claim, 4f, 4.9f);
            StandIn(Claim + 8, Rise - Claim - 8, claim, 5f, 6.9f);
            StandIn(Rise, 26, claim, 7f, 9.9f);
            StandIn(Rise + 26, Whole - Rise - 26, "Idle", 0f, 2.2f);
        }
    }
}
