using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Hundred Lanterns</b> (百灯), Shiranui's rage art: 4.3 seconds, <i>a ring of ghost fire that closes</i>. An Epic weapon's art: no scene behind it, only a stage that goes dark.
    /// <list type="number">
    /// <item><b>The wheel</b>: front end, rear end, front end, and a whole turn with both, each sooner than the last. Every blow throws lanterns of jade flame, and they go round the foe.</item>
    /// <item><b>The crown</b>: he stops. A flame runs down the shaft and stands up on the end before the foe, and all twelve lean in.</item>
    /// <item><b>The pin</b>: he drives the front end in at the foe's feet.</item>
    /// <item><b>The lanterns</b> wind inwards and go off, the oldest first, and where they meet a lotus opens. SHIRANUI.</item>
    /// <item><b>The snuffing</b>: its petals go out one by one, down to a spark.</item>
    /// </list>
    /// </summary>
    public sealed class HundredLanternsArt : RageArt
    {
        // ---- the beats ----
        public const int Closes = 10, Hold = 109, Dart = 122, Crown = 127, Surge = 145, Pin = 156, Domino = 160, Burst = 178, Snuff = 192, Spark = 220, Last = 258;
        /// <summary>The blows of the wheel, the damage of each and whether the rear end strikes.</summary>
        public static readonly int[] Blows = { 26, 48, 70, 92, 102 }, Damage = { 4, 4, 4, 3, 3 };
        static readonly bool[] Rear = { false, true, false, false, true };
        /// <summary>A lantern leaves the staff on each of these, and goes off on each of those.</summary>
        public static readonly int[] Lanterns = { 26, 30, 48, 51, 70, 73, 92, 94, 96, 102, 104, 106 }, Ticks = { 160, 163, 165, 167, 169, 171, 172, 173, 174, 175, 176, 177 };

        // ---- the places ----
        /// <summary>How far before the foe he stands as a blow lands, how far he steps back between two, and how far off he waits with the crown, metres.</summary>
        public const float Ahead = 1.15f, Back = .28f, Waits = 1.75f;
        /// <summary>The ring, and how near to the end of the stage he and its middle may come.</summary>
        public const float Ring = 1.45f, Wall = 1.15f;
        const float Hangs = .28f, Deck = .02f, Gone = 8f / 60f;

        // ---- the blows: 4 + 4 + 4 + 3 + 3 + 4 + 14 ----
        public const int PinDamage = 4, BurstDamage = 14;

        public override string WeaponId => "shiranui";
        public override string Name => "Hundred Lanterns";
        public override string Kanji => "百灯";
        public override string Word => "SHIRANUI";
        public override int Total => Last;
        public override float BandSeconds => .95f;
        public override string Clip => "HundredLanterns";
        /// <summary>Flames that curl, to the last: no ball of light over the fall either.</summary>
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;

        ShiranuiWheel _wheel;
        ShiranuiHalo _halo;
        ShiranuiCrown _crown;
        ShiranuiLotus _lotus;
        float _side = 1f, _x;           // from Kage to the foe, and where the foe is held

        protected override void Begin()
        {
            _side = Side;
            _x = FoeAt.x;
            StandIns();
            _wheel = V?.ShiranuiWheeling(Kage);
            Camera(1.75f, Kage.Pos.x + _side * .4f, pace: 1.4f);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Hold) Wheel(f);
                else if (f < Surge) TheCrown(f);
                else if (f < Burst) Close(f);
                else TheLotus(f);
                if (_halo != null && f < Burst) _halo.centre = RingAt;
            }
            finally { V?.Making(null); }
        }

        /// <summary>The middle of the ring: a little over the foe's chest.</summary>
        Vector2 RingAt => Chest + Vector2.up * .15f;
        float Before(float metres) => _x - _side * metres;

        // =====================================================================================
        //  THE WHEEL
        // =====================================================================================
        void Wheel(int f)
        {
            if (f == 5) Sound("art_shiranui_kindle", SfxKind.Whoosh, .62f);
            if (f == Closes) CloseIn();
            if (f is Closes + 2 or Closes + 6 or Closes + 10) After(.34f);
            for (int i = 0; i < Blows.Length; i++)
            {
                int at = Blows[i];
                if (f == at - 9 && i < 4) Sound("art_shiranui_whirl", SfxKind.SwordWhoosh, .52f + .05f * i, .92f + .09f * i);
                if (f == at - 6)
                {
                    if (_wheel != null) (_wheel.heat, _wheel.rearStrikes) = (.72f + .13f * i, Rear[i]);
                    if (i is > 0 and < 4) Move(Before(Ahead), 0f, 6, ease: Ease.InQuad);
                }
                if (f == at) Strike(i);
                if (f == at + 3 && i < 3) Move(Before(Ahead + Back), 0f, 9, ease: Ease.InOutQuad);
            }
            for (int i = 0; i < Lanterns.Length; i++)
                if (f == Lanterns[i]) _halo?.Light(i, Throws(f));
        }

        /// <summary>The end that struck last before this frame.</summary>
        static bool Throws(int f)
        {
            bool rear = false;
            for (int i = 0; i < Blows.Length && Blows[i] <= f; i++) rear = Rear[i];
            return rear;
        }

        /// <summary>He is before the foe in one dash. One that stands at the end of the stage is swept in, so that the ring and he have room.</summary>
        void CloseIn()
        {
            _side = Side;
            Face(_side);
            float left = StageLeft + (_side > 0f ? Wall + Waits : Ring + .05f), right = StageRight - (_side > 0f ? Ring + .05f : Wall + Waits);
            _x = left < right ? Mathf.Clamp(FoeAt.x, left, right) : (left + right) * .5f;
            Scene(true);                                        // HundredLanternsTint
            Lift(0f, 14, _x);
            Move(Before(Ahead), 0f, 15, ease: Ease.InOutQuad);
            Camera(2.05f, _x - _side * .4f, pace: 2.4f);
        }

        void Strike(int i)
        {
            bool rear = Rear[i];
            if (i == 0)
            {
                Vector2 at = RingAt + Vector2.up * Hangs;
                _halo = V?.ShiranuiRing(Kage, at, Ring, Mathf.Clamp(at.y - .28f, .9f, Ring), -_side);
                Lift(Hangs, 12);
            }
            if (_halo != null) _halo.wants = 70f + 42f * i;
            Blow(Damage[i], hitstop: i == 3 ? 3 : 4, shake: .14f + .025f * i);
            V?.ShiranuiThrough(Chest + new Vector2(0f, i == 0 ? .2f : i == 4 ? -.3f : -.05f), new Vector2(_side, i switch { 0 => -.45f, 1 => .12f, 2 => .5f, 3 => -.15f, _ => -.35f }), .92f + .07f * i);
            GameFeel.Kick(new Vector2(_side, 0f), .05f + .01f * i);
            Sound("art_shiranui_strike", SfxKind.Slash, .66f + .05f * i, (rear ? 1.08f : .96f) + .03f * i);
            Sound("art_shiranui_lantern", SfxKind.Crescent, .42f + .05f * i, .9f + .07f * i);
        }

        void After(float opacity) => V?.Ghost(Kage.rig, Look.col, 8f / 60f, default, opacity, GameFeel.reduceFlash ? .12f : .3f);

        // =====================================================================================
        //  THE CROWN
        // =====================================================================================
        void TheCrown(int f)
        {
            switch (f)
            {
                case Hold:
                    if (_wheel != null) _wheel.rearStrikes = true;
                    Move(Before(Waits), 0f, 9, ease: Ease.OutQuad);
                    Camera(1.9f, _x - _side * .55f, pace: 1.1f);
                    Sound("art_shiranui_hush", SfxKind.Whoosh, .55f);
                    break;
                case Hold + 9:                                  // everything stands
                    if (_wheel != null) _wheel.heat = 0f;
                    if (_halo != null) _halo.wants = 9f;
                    break;
                case Dart:
                    _crown = V?.ShiranuiCrowned(Kage);
                    _crown?.Dart();
                    _halo?.Lean();
                    Sound("art_shiranui_dart", SfxKind.SwordWhoosh, .66f);
                    break;
                case Crown:
                    Camera(1.8f, _x - _side * .6f, pace: .6f);
                    GameFeel.Shake(.10f);
                    Sound("art_shiranui_crown", SfxKind.Crescent, .76f);
                    break;
            }
        }

        // =====================================================================================
        //  THE PIN AND THE LANTERNS
        // =====================================================================================
        void Close(int f)
        {
            switch (f)
            {
                case Surge:
                    if (_wheel != null) (_wheel.heat, _wheel.rearStrikes) = (1.1f, false);
                    _crown?.Cross();
                    Move(Before(Ahead), 0f, Pin - Surge, ease: Ease.InQuad);
                    Lift(0f, Pin - Surge - 2, ease: Ease.InQuad);       // down on its feet, where the point comes in
                    Camera(2.05f, _x - _side * .3f, pace: 3f);
                    Sound("art_shiranui_surge", SfxKind.SwordWhoosh, .74f);
                    break;
                case Surge + 4:
                case Surge + 8:
                    After(.4f);
                    break;
                case Pin:
                    Vector2 foot = FoeAt + Vector2.up * .5f;
                    Blow(PinDamage, hitstop: 6, shake: .3f, at: foot);
                    V?.ShiranuiThrough(foot, new Vector2(_side, -.7f), 1.15f);
                    GameFeel.Kick(new Vector2(_side * .5f, -1f), .1f);
                    if (_crown != null) _crown.size = .8f;
                    _halo?.Wind((Burst - Pin) / 60f);
                    Sound("art_shiranui_pin", SfxKind.HitHeavy, .8f);
                    break;
                case Domino:
                    if (_wheel != null) _wheel.heat = 0f;
                    Camera(1.85f, _x - _side * .15f, pace: 2f);
                    Sound("art_shiranui_domino", SfxKind.Shatter, .74f);        // all twelve in one take, on the same frames
                    break;
            }
            for (int i = 0; i < Ticks.Length; i++)
            {
                if (f != Ticks[i]) continue;
                _halo?.Burst(i);
                if (i % 2 == 0) GameFeel.Shake(.05f + .012f * i);
            }
        }

        // =====================================================================================
        //  THE LOTUS
        // =====================================================================================
        void TheLotus(int f)
        {
            if (f == Burst)
            {
                _x = FoeAt.x;
                GameFeel.ImpactFrame(Look.deep.WithA(.74f), 2f / 60f);
                _halo?.Vanish();                                // the flower is what they were: nothing of them hangs in the slow motion
                _crown?.Vanish();
                _lotus = V?.ShiranuiBlooms(Kage, new Vector2(_x, Deck + .3f), 1f);
                Camera(2.35f, _x, pace: 6f);
                Sound("art_shiranui_lotus", SfxKind.HitHeavy);
                Finish(BurstDamage, new Vector2(5.5f, 4.2f), hitstop: 10, slow: .3f, slowSeconds: .45f, shake: .7f, punch: .12f);
            }
            for (int i = 0; i < ShiranuiLotus.Petals; i++) if (f == Snuff + 2 * i) _lotus?.Snuff(i);
            if (f == Snuff) Sound("art_shiranui_snuff", SfxKind.Whoosh, .6f);
            if (f == Snuff + 10) Camera(2.05f, (Kage.Pos.x + _x) * .5f, pace: .8f);
            if (f == Spark)
            {
                V?.ShiranuiLastSpark(new Vector2(_x, Deck + .8f), _side, (Last - 4 - Spark) / 60f);
                Sound("art_shiranui_spark", SfxKind.PerfectChime, .4f);
            }
        }

        protected override void End(bool cut)
        {
            _wheel?.Leave();
            _halo?.Leave();
            _crown?.Leave();
            _lotus?.Leave();
            if (cut) V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>His own moves, each with the drawing that strikes on the frame of its blow: the third of every clip, and the sixth of the turn too.</summary>
        void StandIns()
        {
            const string cut = "shiranui.cut", quick = "shiranui.quick", reverse = "shiranui.reverse", turn = "shiranui.turn", hook = "shiranui.hook", pin = "shiranui.pin", idle = "Idle";
            StandIn(0, Closes, idle, 0f, 1.2f);
            Swing(Closes, 16, cut, 11, 3.9f);
            Swing(38, 10, quick, 10, 3.9f);
            Swing(59, 11, reverse, 9, 3.4f);
            StandIn(79, 13, turn, 0f, 2f);
            StandIn(92, 10, turn, 2f, 5f);
            StandIn(102, Hold - 102, turn, 5f, 6.4f);
            StandIn(Hold, 9, hook, .5f, 2.4f);
            StandIn(Hold + 9, Surge - Hold - 9, hook, 2.4f, 2.9f);      // held, the rear end up before the foe
            StandIn(Surge, Pin - Surge, pin, .2f, 2f);
            StandIn(Pin, Burst - Pin, pin, 2f, 3.4f);
            StandIn(Burst, 16, pin, 3.4f, 4f);
            StandIn(Burst + 16, 26, pin, 4f, 6.9f);
            StandIn(Burst + 42, Last - Burst - 42, idle, 0f, 2f);

            void Swing(int from, int windup, string clip, int follows, float to)
            {
                StandIn(from, windup, clip, 0f, 2f);
                StandIn(from + windup, follows, clip, 2f, to);
            }
        }
    }

    /// <summary>Hundred Lanterns: a marsh at night, and motes of jade that rise out of it.</summary>
    public sealed class HundredLanternsTint : ArtTint
    {
        public override string WeaponId => "shiranui";
        protected override float Edges => .86f;
        protected override float Middle => .48f;
        protected override float Light => .14f;
        protected override float LightAt => .9f;
        protected override int Motes => 18;
        protected override float Drift => .22f;
    }
}
