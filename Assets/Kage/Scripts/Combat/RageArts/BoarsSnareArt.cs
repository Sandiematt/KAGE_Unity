using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Boar's Snare</b> (黒牙罠), Kurokiba's rage art: 4.4 seconds, <i>a trap shuts, and the beard brings it in</i>. An Epic weapon's art: no scene behind it, only a stage that goes dark.
    /// <list type="number">
    /// <item><b>The snare</b>: two tusks grow out of the deck on either side of the foe, and shut behind it as the hook lands.</item>
    /// <item><b>The drag</b>: the axe comes home and the foe with it, across the deck to his boots. One tusk pushes, another ploughs under its heels.</item>
    /// <item><b>At arm's length</b>: the haft into its chest, then the edge from the deck up, and it is thrown over his head.</item>
    /// <item><b>The wedge</b>: he leaps after it and brings it down with him.</item>
    /// <item><b>The tusk</b>: both hands, both feet on the deck, and one horn as tall as two men goes through it. BLACK FANG.</item>
    /// </list>
    /// </summary>
    public sealed class BoarsSnareArt : RageArt
    {
        // ---- the beats ----
        public const int Near = 6, Rouse = 13, Lash = 22, Snap = 28, Drag = 50, Home = 66, Haul = 74, Scoop = 86, Rising = 98, Leap = 117, Wedge = 142, Ground = 148,
            Raise = 160, Hew = 180, Cool = 212, Last = 264;

        // ---- the places ----
        /// <summary>How far before the foe he stands as the hook lands, how near it is dragged to where he stood, and how high the edge throws it, metres.</summary>
        public const float Cast = 1.75f, Close = .95f, Height = 1.75f;
        /// <summary>How far he leans back as he hauls, and how far short of the foe he comes down and strikes.</summary>
        const float Lean = .25f, Short = 1.25f, Strikes = 1.05f;
        /// <summary>The least room from the end of the stage to him, and to the foe in the snare.</summary>
        const float Wall = 1.35f, Trap = 1.5f;

        // ---- the blows: 4 + 5 + 5 + 6 + 17; 8 on everybody else near the last ----
        public const int SnapDamage = 4, HaulDamage = 5, RiseDamage = 5, WedgeDamage = 6, HewDamage = 17, HewAround = 8;
        public const float HewCatches = 2.2f;

        const float Gone = 8f / 60f, Deck = .02f;

        public override string WeaponId => "kurokiba";
        public override string Name => "Boar's Snare";
        public override string Kanji => "黒牙罠";
        public override string Word => "BLACK FANG";
        public override int Total => Last;
        public override string Clip => "BoarsSnare";
        public override float BandSeconds => .95f;
        /// <summary>One horn to the last: no ball of light and no rings over the fall.</summary>
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;

        KurokibaBlade _blade;
        KurokibaSnare _snare;
        KurokibaFang _fang;
        float _side = 1f, _x, _stand, _tall = 1f;       // from Kage to the foe; where it is snared, and struck last; where he throws the hook; its size, 1 is a man
        bool _turns;                                    // no room on this side: he goes past it first

        protected override void Begin()
        {
            _side = Side;
            _x = Held(_side);
            if (Mathf.Abs(_x - FoeAt.x) > .9f && Mathf.Abs(Held(-_side) - FoeAt.x) < Mathf.Abs(_x - FoeAt.x))
            {
                _turns = true;
                _side = -_side;
                _x = Held(_side);
            }
            _stand = _x - _side * Cast;
            _tall = Mathf.Clamp((Chest.y - FoeAt.y) / 1.05f, .85f, 1.4f);
            StandIns();
            _blade = V?.KurokibaBladeWakes(Kage);
            Camera(1.75f, Kage.Pos.x + Side * .4f, pace: 1.4f);
        }

        /// <summary>Where the foe is held when he throws from this side of it: where it is, unless either of them would stand in the end of the stage.</summary>
        float Held(float side)
        {
            float left = StageLeft + (side > 0f ? Wall + Cast : Trap), right = StageRight - (side > 0f ? Trap : Wall + Cast);
            return left < right ? Mathf.Clamp(FoeAt.x, left, right) : (left + right) * .5f;
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Drag) TheSnare(f);
                else if (f < Haul) TheDrag(f);
                else if (f < Leap) ArmsLength(f);
                else if (f < Raise) TheWedge(f);
                else TheTusk(f);
                if (_snare != null) (_snare.frame, _snare.x) = (f, FoeAt.x);
            }
            finally { V?.Making(null); }
        }

        /// <summary>A place <paramref name="ahead"/> metres on from x, the way he faces.</summary>
        Vector2 On(float x, float ahead, float y) => new(x + _side * ahead, y);
        void Heat(float heat) { if (_blade != null) _blade.heat = heat; }
        void After(float opacity) => V?.Ghost(Kage.rig, Look.col, Gone, default, opacity, GameFeel.reduceFlash ? .12f : .35f);

        // =====================================================================================
        //  THE SNARE
        // =====================================================================================
        void TheSnare(int f)
        {
            if (f is Near + 2 or Near + 5 or Near + 8 && Mathf.Abs(Kage.Pos.x - _stand) > 1f) After(.4f);      // he had a long way to come
            if (f > Rouse && f < Snap) Heat((f - Rouse) / (float)(Snap - Rouse));
            switch (f)
            {
                case Near:
                    // a foe in the air is drawn down, and one at the end of the stage is drawn off it
                    if (Mathf.Abs(_x - FoeAt.x) > .04f || FoeAt.y > .05f) Lift(0f, 15, _x);
                    Move(_stand - _side * Lean, 0f, 12, ease: Ease.InOutQuad);
                    if (!_turns) Face(_side);
                    Camera(2.1f, On(_x, -Cast * .45f, 0f).x, pace: 2f);
                    break;
                case Near + 6 when _turns:
                    Face(_side);
                    break;
                case Rouse:
                    Scene(true);                                // BoarsSnareTint
                    _snare = V?.KurokibaSnares(Kage, _x, _side, _tall);
                    GameFeel.Shake(.1f);
                    Sound("art_kurokiba_rouse", SfxKind.Thud, .66f);
                    break;
                case Lash:
                    Face(_side);
                    Move(_stand, 0f, Snap - Lash, ease: Ease.InQuad);
                    Sound("art_kurokiba_lash", SfxKind.SwordWhoosh, .72f);
                    break;
                case Snap:
                    Bind();
                    V?.KurokibaSwing(Chest + new Vector2(_side * .2f, .02f), On(_stand, .85f, 2.45f), On(_stand, -.75f, 1.7f), .17f, 11f);
                    Blow(SnapDamage, hitstop: 6, shake: .34f);
                    V?.KurokibaFlecks(On(_x, 0f, 1.9f * _tall), new Vector2(0f, 1.6f), 9, 1.9f);
                    GameFeel.Kick(Vector2.right * _side, .1f);
                    Camera(1.95f, On(_x, -.35f, 0f).x, pace: 4f);
                    Sound("art_kurokiba_trap", SfxKind.HitHeavy, .86f);
                    break;
                case Snap + 6:
                    Heat(.45f);
                    break;
            }
        }

        // =====================================================================================
        //  THE DRAG
        // =====================================================================================
        void TheDrag(int f)
        {
            switch (f)
            {
                case Drag:
                    Heat(1.2f);
                    Lift(0f, Home - Drag, On(_stand, Close, 0f).x, Ease.InOutQuad);
                    Move(_stand - _side * Lean, 0f, Home - Drag - 2, ease: Ease.InOutQuad);
                    GameFeel.Kick(Vector2.right * -_side, .12f);
                    Camera(1.8f, On(_stand, .55f, 0f).x, pace: 2.6f);
                    Sound("art_kurokiba_drag", SfxKind.Grab, .8f);
                    break;
                case Home:
                    Move(_stand, 0f, Haul - Home, ease: Ease.InQuad);
                    Heat(0f);
                    // the haft has no edge: two horns go before it, over it and under it
                    float mid = Chest.y;
                    V?.KurokibaGore(On(_stand, .15f, mid + .26f), On(_stand, .6f, mid + .62f), On(_stand, Close + .5f, mid + .05f), .1f, Haul - Home, 20f, Ease.InQuad, false);
                    V?.KurokibaGore(On(_stand, .15f, mid - .1f), On(_stand, .6f, mid - .55f), On(_stand, Close + .46f, mid - .06f), .085f, Haul - Home, 20f, Ease.InQuad, false);
                    break;
            }
            // what it is dragged over stands up behind it
            if (f > Drag + 2 && f < Home - 1 && (f - Drag) % 3 == 0)
            {
                float high = .3f + .12f * ((f - Drag) % 2);
                V?.KurokibaGore(On(FoeAt.x, .5f, 0f), On(FoeAt.x, .58f, high * .5f), On(FoeAt.x, .34f, high), .06f, 2, 13f, Ease.OutQuad, false);
                GameFeel.Shake(.05f);
            }
        }

        // =====================================================================================
        //  AT ARM'S LENGTH
        // =====================================================================================
        void ArmsLength(int f)
        {
            switch (f)
            {
                case Haul:
                    Blow(HaulDamage, hitstop: 4, shake: .28f);
                    V?.KurokibaFlecks(Chest, new Vector2(_side * 1.6f, .7f), 6, 1.5f);
                    GameFeel.Kick(Vector2.right * _side, .1f);
                    Camera(1.72f, On(_stand, .5f, 0f).x, pace: 3f);
                    Sound("art_kurokiba_haul", SfxKind.Hit, .82f);
                    break;
                case Scoop:
                    Heat(.8f);
                    Camera(1.95f, On(_stand, .6f, 0f).x, pace: 1.6f);
                    break;
                case Rising:
                    float x = FoeAt.x;
                    V?.KurokibaGore(On(x, -.85f, .04f), On(x, .62f, .1f), On(x, .2f, 2.95f), .2f, 4, 20f, Ease.OutQuad, true);
                    V?.KurokibaFlecks(On(x, .1f, .5f), new Vector2(_side * .5f, 3.2f), 9, 1.7f);
                    Blow(RiseDamage, hitstop: 5, shake: .32f);
                    Lift(Height, 16, _x, Ease.OutQuad);         // up, and off him again: he has to go after it
                    GameFeel.Kick(Vector2.up, .11f);
                    Camera(2.5f, On(_x, -.5f, 0f).x, 1.85f, 3.2f);
                    Sound("art_kurokiba_rise", SfxKind.Slash, .84f);
                    break;
                case Rising + 8:
                    Heat(0f);
                    break;
            }
        }

        // =====================================================================================
        //  THE WEDGE
        // =====================================================================================
        void TheWedge(int f)
        {
            switch (f)
            {
                case Leap:
                    V?.KurokibaRiven(On(_stand, 0f, 0f), _side, .5f);
                    Move(On(_x, -Strikes, 0f).x, 1.25f, Wedge - Leap, arch: 1.35f);
                    Camera(2.62f, On(_x, -.45f, 0f).x, 2f, 1.8f);
                    Sound("art_kurokiba_leap", SfxKind.Land, .7f);
                    break;
                case Leap + 7 or Leap + 14:
                    After(.4f);
                    break;
                case Wedge - 10:
                    Heat(1f);
                    break;
                case Wedge:
                    Vector2 chest = Chest;
                    V?.KurokibaSwing(chest + new Vector2(_side * .3f, .05f), chest + new Vector2(-_side * .05f, 1.25f), chest + new Vector2(-_side * 1.45f, .6f), .19f, 12f);
                    Blow(WedgeDamage, hitstop: 6, shake: .4f);
                    // it goes in over the shoulder and out into the deck, as fast as the foe falls
                    V?.KurokibaGore(chest + new Vector2(-_side * .42f, .6f), On(_x, .75f, chest.y * .62f), On(_x, .05f, .02f), .19f, Ground - Wedge, 19f, Ease.InQuad, false);
                    Lift(0f, Ground - Wedge, ease: Ease.InQuad);
                    Move(On(_x, -Short, 0f).x, 0f, Ground - Wedge, ease: Ease.InQuad);
                    GameFeel.Kick(Vector2.down, .14f);
                    Camera(2.15f, On(_x, -.4f, 0f).x, pace: 5f);
                    Sound("art_kurokiba_wedge", SfxKind.HitHeavy, .88f);
                    break;
                case Ground:
                    Heat(0f);
                    V?.KurokibaRiven(On(_x, 0f, 0f), _side, 1f);
                    V?.KurokibaFlecks(On(_x, 0f, .12f), new Vector2(0f, 2.3f), 8, 1.7f);
                    GameFeel.Shake(.34f);
                    Sound("art_kurokiba_deck", SfxKind.Thud, .78f);
                    break;
            }
        }

        // =====================================================================================
        //  THE TUSK
        // =====================================================================================
        void TheTusk(int f)
        {
            if (f > Raise && f < Hew) Heat(1.5f * (f - Raise) / (Hew - Raise));
            switch (f)
            {
                case Raise:
                    Camera(1.85f, On(_x, -.55f, 0f).x, pace: .9f);
                    break;
                case Raise + 4:
                    Sound("art_kurokiba_wake", SfxKind.Whoosh, .72f);       // the forge in the blade, up to the frame it falls on
                    break;
                case Hew - 7:
                    Move(On(_x, -Strikes, 0f).x, 0f, 7, ease: Ease.InQuad);
                    break;
                case Hew:
                    TheHew();
                    break;
                case Hew + 5:
                    Heat(0f);
                    break;
                case Cool:
                    _fang?.Cool();
                    V?.KurokibaFlecks(On(_x, .5f, 1.5f), new Vector2(0f, .5f), 10, 1.2f);
                    Camera(2.15f, Killed ? On(_x, -.45f, 0f).x : Kage.Pos.x + _side * .6f, pace: .8f);
                    Sound("art_kurokiba_cool", SfxKind.Shatter, .58f);
                    break;
            }
        }

        void TheHew()
        {
            GameFeel.ImpactFrame(Look.deep.WithA(.78f), 2f / 60f);
            _x = Mathf.Clamp(FoeAt.x, StageLeft + Trap, StageRight - Trap);
            V?.KurokibaSwing(On(_x, .1f, .95f), On(_x, -.75f, 3.3f), On(_x, -2.25f, 1.75f), .22f, 12f);
            _fang = V?.KurokibaGreatFang(Kage, new Vector2(_x, 0f), _side, Mathf.Clamp(_tall, .92f, 1.12f));
            V?.KurokibaRiven(On(_x, -.1f, 0f), _side, 1.45f);
            V?.KurokibaFlecks(On(_x, .2f, 1.1f), new Vector2(_side * 2.2f, 2.4f), 16, 2.6f);
            GameFeel.Kick(new Vector2(_side, -.4f), .16f);
            Camera(2.78f, On(_x, .2f, 0f).x, pace: 6f);
            Sound("art_kurokiba_tusk", SfxKind.HitHeavy);
            Finish(HewDamage, new Vector2(7f, 4.8f), hitstop: 10, slow: .3f, slowSeconds: .45f, shake: .8f, punch: .13f);
            BlowAround(_x, HewCatches, HewAround, new Vector2(3.6f, 3.2f), launch: true);
        }

        protected override void End(bool cut)
        {
            _blade?.Leave();
            _snare?.Leave();
            _fang?.Leave();
            if (cut) V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  HIS PICTURE
        // =====================================================================================
        /// <summary>
        /// His own moves, each with the drawing that strikes on the frame of its blow: the fifth of every clip and the fourth of the wedge. The hook has a second on its way home, and the
        /// drag begins on that.
        /// </summary>
        void StandIns()
        {
            const string hook = "kurokiba.hook", haul = "kurokiba.haul", rise = "kurokiba.rise", wedge = "kurokiba.wedge", hew = "kurokiba.hew", idle = "Idle";
            StandIn(0, Near, idle, 0f, 1f);
            StandIn(Near, Lash - Near, hook, 0f, 3.2f);
            StandIn(Lash, Snap - Lash, hook, 3.2f, 4f);
            StandIn(Snap, Drag - Snap, hook, 4f, 7f);
            StandIn(Drag, Home - Drag, hook, 7f, 9f);
            StandIn(Home, Haul - Home, haul, 0f, 4f);
            StandIn(Haul, Scoop - Haul, haul, 4f, 6.9f);
            StandIn(Scoop, 8, rise, .6f, 3f);
            StandIn(Scoop + 8, Rising - Scoop - 8, rise, 3f, 4f);
            StandIn(Rising, Leap - Rising, rise, 4f, 7.9f);
            StandIn(Leap, 14, wedge, 0f, 2f);
            StandIn(Leap + 14, 6, wedge, 2f, 2.5f);
            StandIn(Leap + 20, Wedge - Leap - 20, wedge, 2.5f, 3f);
            StandIn(Wedge, Ground - Wedge, wedge, 3f, 4.5f);
            StandIn(Ground, Raise - Ground, wedge, 4.5f, 5.9f);
            StandIn(Raise, 13, hew, 0f, 3f);
            StandIn(Raise + 13, Hew - Raise - 13, hew, 3f, 4f);
            StandIn(Hew, Cool - Hew, hew, 4f, 7.9f);
            StandIn(Cool, 18, hew, 8f, 9.9f);
            StandIn(Cool + 18, Last - Cool - 18, idle, 0f, 2.8f);
        }
    }

    /// <summary>Boar's Snare: the charcoal of a forge, its light low behind them, and sparks that rise out of it.</summary>
    public sealed class BoarsSnareTint : ArtTint
    {
        public override string WeaponId => "kurokiba";
        protected override float Edges => .86f;
        protected override float Middle => .46f;
        protected override float Light => .13f;
        protected override float LightAt => .7f;
        protected override int Motes => 16;
        protected override float Drift => .24f;
    }
}
