using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Total Eclipse</b> (皆既日蝕), Nisshoku's rage art, beat by beat in docs/weapon-moves/nisshoku.md. Not the wave of his two charges, which has the same name among the moves
    /// (Fighter.Nisshoku.cs).
    /// <list type="number">
    /// <item><b>Wax and wane.</b> Moon, sun, sun, moon, sun. The moon leaves a silver ring that runs round the foe, the sun a golden one against it. The third blow throws it up, it bounces, and the
    /// back flip and the wheel over the shoulder take it out of the air. Every blow pulls the two great crescents in the sky nearer to each other.</item>
    /// <item><b>The dive.</b> He leaps over it and both crescents bring it down.</item>
    /// <item><b>Totality.</b> Nothing moves but the sky, which clicks shut in three notches, and the two rings with it.</item>
    /// <item><b>The eclipse.</b> One whole turn with both blades: silver and gold are one black disc with a corona as thin as a hair. ECLIPSE. A knock-out splits the screen along the seam
    /// (Hud.CrescentShutter.cs).</item>
    /// </list>
    /// </summary>
    public sealed class TotalEclipseArt : RageArt
    {
        // ---- the beats ----
        public const int Raise = 6, Close = 14, Hook = 30, Haul = 46, Upper = 58, Launch = 86, Falls = 101, Bounce = 112, Retreat = 126, Flip = 130, Wheel = 144, Shoulder = 154,
            Leap = 179, Top = 197, Dive = 206, Deck = 212, Turn = 238, Finisher = 252, Rise = 300, Whole = 348;
        /// <summary>The notches the sky shuts in while nothing else moves.</summary>
        public static readonly int[] Clicks = { 222, 229, 236 };

        // ---- the blows: 4 + 5 + 5 + 4 + 5 + 4 + 15 = 42 ----
        public const int HookDamage = 4, UpperDamage = 5, LaunchDamage = 5, RetreatDamage = 4, ShoulderDamage = 5, DiveDamage = 4, FinishDamage = 15, WaveDamage = 10;
        public const float WaveReach = 2.8f;

        // ---- the places ----
        /// <summary>Metres from his feet to the foe's as a blow lands, in the last turn, and how far the back flip takes him off.</summary>
        const float Gap = .95f, TurnGap = .78f, Back = 1.05f;
        /// <summary>How near an end of the stage he may stand, and the foe.</summary>
        const float HisRoom = 1.25f, FoeRoom = 1.6f;
        const float LaunchHeight = 1.55f, BounceHeight = .45f, DiveHeight = 1.35f;

        /// <summary>How near the sky is to totality from a beat on, 0 to 1.</summary>
        static readonly (int at, float to)[] Waxing =
        {
            (Hook, .13f), (Upper, .27f), (Launch, .41f), (Retreat, .54f), (Shoulder, .67f), (Dive, .79f), (222, .86f), (229, .93f), (236, .985f), (Finisher, 1f),
        };

        public override string WeaponId => "nisshoku";
        public override string Name => "Total Eclipse";
        public override string Kanji => "皆既日蝕";
        public override string Word => "ECLIPSE";
        public override string Clip => "NisshokuTotality";
        public override int Total => Whole;
        public override float BandSeconds => 1.08f;
        /// <summary>Every step of his is a <see cref="RageArt.Move"/>: the clips hop.</summary>
        protected override bool Strides => false;

        /// <summary>How far the two crescents of the sky have come together (<see cref="TotalEclipseScene"/>).</summary>
        public float Progress
        {
            get
            {
                float to = 0f;
                foreach (var step in Waxing) if (F >= step.at) to = step.to;
                return to;
            }
        }

        Vfx.NisshokuArtCast _cast;
        float _side = 1f;           // from Kage to the foe
        float _first, _hooked, _x;  // where the foe is struck first, where the hook pulls it to, and where the rest is played

        protected override void Begin()
        {
            _side = Side;
            Face(_side);
            // Behind him there has to be room for the gap and the back flip. A foe at the far wall is pulled off it.
            _first = Within(FoeAt.x, HisRoom + Gap, HisRoom - Gap);
            _hooked = Within(_first, HisRoom + Gap, HisRoom);
            _x = Within(_hooked, HisRoom + Gap + Back, FoeRoom);
            StandIns();
            _cast = V?.NisshokuArtBegin(Kage, _side);
            Camera(1.75f, Kage.Pos.x + _side * .35f, pace: 1.6f);
        }

        /// <summary>x no nearer than <paramref name="behind"/> to the end at Kage's back and <paramref name="ahead"/> to the other. A stage too narrow for both gives its middle.</summary>
        float Within(float x, float behind, float ahead)
        {
            float lo = StageLeft + (_side > 0f ? behind : ahead), hi = StageRight - (_side > 0f ? ahead : behind);
            return lo > hi ? (StageLeft + StageRight) * .5f : Mathf.Clamp(x, lo, hi);
        }

        protected override void Frame(int f)
        {
            if (f < Leap) WaxAndWane(f);
            else TheEclipse(f);
        }

        // =====================================================================================
        //  WAX AND WANE
        // =====================================================================================
        void WaxAndWane(int f)
        {
            switch (f)
            {
                case Raise:
                    Sound("art_nisshoku_raise", SfxKind.SwordWhoosh, .7f);
                    break;
                case Close:
                    if (Live && (FoeAt.y > .05f || Mathf.Abs(_first - FoeAt.x) > .02f)) Lift(0f, 13, _first);
                    Move(_first - _side * Gap, 0f, Hook - Close - 3, .12f, Ease.InOutQuad);
                    Camera(2.3f, _first - _side * .4f, pace: 2.2f);
                    break;
                case Hook:
                    if (!Strike(HookDamage, 4, .16f, new Vector2(_side, .1f), true, .9f)) break;
                    Sound("art_nisshoku_hook", SfxKind.Slash, .8f);
                    GameFeel.Kick(new Vector2(_side, 0f), .05f);
                    break;
                case Hook + 6:
                    // the hook draws it along with him
                    Lift(0f, 14, _hooked, Ease.InOutQuad);
                    Move(_hooked - _side * (Gap + .14f), 0f, 14, .05f, Ease.InOutQuad);
                    break;
                case Haul:
                    Sound("art_nisshoku_haul", SfxKind.Whoosh, .62f);
                    break;
                case Upper - 7:
                    Move(_hooked - _side * Gap, 0f, 6, ease: Ease.InQuad);
                    break;
                case Upper:
                    if (!Strike(UpperDamage, 6, .24f, new Vector2(_side * .4f, 1f), false, 1f)) break;
                    Lift(.3f, 7, ease: Ease.OutQuad);
                    Sound("art_nisshoku_flare", SfxKind.HitHeavy, .84f);
                    GameFeel.Kick(Vector2.up, .07f);
                    GameFeel.Punch(.04f);
                    Camera(2.45f, _hooked - _side * .35f, pace: 2f);
                    break;
                case Upper + 11:
                    Lift(0f, 9, ease: Ease.InQuad);
                    break;
                case Launch - 9:
                    Move(_hooked - _side * (Gap - .06f), 0f, 8, .06f, Ease.InQuad);
                    break;
                case Launch:
                    if (!Strike(LaunchDamage, 7, .32f, new Vector2(_side * .2f, 1f), false, 1.15f)) break;
                    Lift(LaunchHeight, Falls - Launch, Mathf.Lerp(_hooked, _x, .55f), Ease.OutQuad);
                    Sound("art_nisshoku_launch", SfxKind.HitHeavy, .9f);
                    GameFeel.Kick(Vector2.up, .11f);
                    GameFeel.Punch(.06f);
                    Camera(3f, _x - _side * .3f, pace: 2.4f);
                    break;
                case Falls:
                    Lift(0f, Bounce - Falls, _x, Ease.InQuad);
                    Move(_x - _side * Gap, 0f, 18, .05f, Ease.InOutQuad);
                    break;
                case Bounce:
                    if (!Live) break;
                    V?.NisshokuArtDeck(_cast, FoeAt.x, .75f);
                    Lift(BounceHeight, 11, ease: Ease.OutQuad);
                    Sound("art_nisshoku_bounce", SfxKind.Thud, .68f);
                    GameFeel.Shake(.16f);
                    break;
                case Retreat:
                    if (!Strike(RetreatDamage, 4, .18f, new Vector2(_side * .5f, .8f), true, 1f)) break;
                    Lift(.85f, 12, ease: Ease.OutQuad);
                    Sound("art_nisshoku_wane", SfxKind.Slash, .8f, 1.06f);
                    Camera(2.85f, _x - _side * .55f, pace: 2f);
                    break;
                case Flip:
                    Move(_x - _side * (Gap + Back), 0f, Wheel - Flip - 1, .32f, Ease.OutQuad);
                    Sound("art_nisshoku_flip", SfxKind.Whoosh, .5f);
                    break;
                case Retreat + 14:
                    Lift(.35f, 13, ease: Ease.InQuad);
                    break;
                case Wheel:
                    Move(_x - _side * Gap, 0f, Shoulder - Wheel, .3f, Ease.InQuad);
                    Sound("art_nisshoku_wheel", SfxKind.SwordWhoosh, .72f);
                    break;
                case Shoulder:
                    if (!Strike(ShoulderDamage, 8, .34f, new Vector2(_side, .5f), false, 1.2f)) break;
                    Lift(DiveHeight, 17, _x, Ease.OutQuad);
                    Sound("art_nisshoku_wax", SfxKind.HitHeavy, .9f);
                    GameFeel.Kick(new Vector2(_side, .4f), .1f);
                    GameFeel.Punch(.07f);
                    Camera(3f, _x - _side * .25f, pace: 2f);
                    break;
            }
        }

        /// <summary>A blow of one crescent with what is seen of it. False when there is nobody left to strike.</summary>
        bool Strike(int dmg, int stop, float shake, Vector2 way, bool moon, float power)
        {
            if (!Blow(dmg, stop, shake)) return false;
            V?.NisshokuArtMeet(_cast, Chest, way, moon, power);
            if (_cast != null)
            {
                if (moon) _cast.silverAt = Mathf.Min(_cast.silverAt, F);
                else _cast.goldAt = Mathf.Min(_cast.goldAt, F);
                _cast.pulledAt = F;
            }
            return true;
        }

        // =====================================================================================
        //  THE ECLIPSE
        // =====================================================================================
        void TheEclipse(int f)
        {
            for (int i = 0; i < Clicks.Length; i++) if (f == Clicks[i]) Click(i);
            switch (f)
            {
                case Leap:
                    V?.NisshokuArtDeck(_cast, Kage.Pos.x, .6f);
                    Move(_x - _side * (Gap + .1f), DiveHeight + 1.75f, Top - Leap, ease: Ease.OutCubic);
                    Camera(3.7f, _x - _side * .2f, 2.65f, 2.4f);
                    Sound("art_nisshoku_leap", SfxKind.Whoosh, .78f);
                    break;
                case Top:
                    Move(_x - _side * (Gap - .12f), DiveHeight + .15f, Dive - Top, ease: Ease.InQuad);
                    break;
                case Dive:
                    Move(_x - _side * (Gap - .05f), 0f, Deck - Dive, ease: Ease.InQuad);
                    if (_cast != null) _cast.pulledAt = f;
                    if (!Blow(DiveDamage, 7, .36f)) break;
                    V?.NisshokuArtMeet(_cast, Chest, new Vector2(_side * .3f, -1f), null, 1.25f);
                    Lift(0f, Deck - Dive - 1, _x, Ease.InQuad);
                    Sound("art_nisshoku_dive", SfxKind.HitHeavy, .9f);
                    GameFeel.Kick(Vector2.down, .12f);
                    Camera(3.2f, _x - _side * .15f, pace: 4f);
                    break;
                case Deck:
                    V?.NisshokuArtDeck(_cast, _x, 1.25f);
                    Sound("art_nisshoku_deck", SfxKind.Thud, .86f);
                    GameFeel.Shake(.34f);
                    Camera(3.35f, _x - _side * .1f, pace: 1.2f);
                    break;
                case Turn:
                    Sound("art_nisshoku_turn", SfxKind.SwordWhoosh, .78f);
                    Move(_x - _side * TurnGap, 0f, Finisher - Turn - 2, .08f, Ease.InOutQuad);
                    Camera(2.75f, _x - _side * .2f, pace: 2.6f);
                    break;
                case Finisher:
                    TheFinisher();
                    break;
                case Finisher + 24:
                    Camera(Killed ? 3.3f : 2.95f, _x, pace: 1.2f);
                    break;
                case Rise:
                    Camera(Killed ? 2.9f : 2.35f, Killed ? _x : Kage.Pos.x + _side * .4f, pace: 1f);
                    break;
            }
        }

        /// <summary>The sky goes one notch further, and the rings round the foe with it. He and the foe stand as they stood.</summary>
        void Click(int i)
        {
            if (_cast != null) _cast.clicks = i + 1;
            V?.NisshokuArtClick(_cast, Chest, i);
            Sound("art_nisshoku_click", SfxKind.Clang, .6f + .12f * i, 1f + .12f * i);
            if (i == Clicks.Length - 1) GameFeel.Shake(.1f);
        }

        void TheFinisher()
        {
            Vector2 at = Chest;
            if (_cast != null) (_cast.shutAt, _cast.hub) = (F, NisshokuArtPen.In(at, _side));
            GameFeel.ImpactFrame(Look.deep.WithA(.76f), 2f / 60f);
            GameFeel.Kick(new Vector2(_side, -.3f), .17f);
            Camera(3.4f, _x, pace: 6f);
            Sound("art_nisshoku_totality", SfxKind.Gong);
            Sound("art_nisshoku_corona", SfxKind.PerfectChime, .78f);
            bool killed = Finish(FinishDamage, new Vector2(6.5f, 4.5f), at, hitstop: 12, slow: .3f, slowSeconds: .5f, shake: .85f, punch: .16f);
            V?.NisshokuArtTotality(_cast, at);
            // the shadow runs out along the deck and throws whoever else stands near
            BlowAround(_x, WaveReach, WaveDamage, new Vector2(4.2f, 4.2f), launch: true, stun: 60);
            if (!killed) return;
            Kage.Guarded(() => { if (Screen is { } hud) hud.SplitCrescentShutter(at, Look, .2f); });
            Sound("art_nisshoku_shutter", SfxKind.Shatter, .8f);
        }

        // =====================================================================================
        //  WHAT THE EFFECTS ARE TOLD
        // =====================================================================================
        protected override void Draw(float dt, float real)
        {
            if (_cast == null) return;
            var c = _cast;
            c.frame = Mathf.Clamp(c.frame + dt * 60f, F, F + .999f);
            c.near = Progress;
            c.feet = NisshokuArtPen.In(Kage.Sprites != null ? new Vector2(Kage.Sprites.X, Kage.Pos.y) : Kage.Pos, _side);
            c.sun = NisshokuArtPen.In(Weapon(1f), _side);
            c.moon = Kage.Sprites != null && Kage.Sprites.OffWeapon(1f, out var moon) ? NisshokuArtPen.In(moon, _side) : c.sun;
            if (c.shutAt < 0f) c.hub = NisshokuArtPen.In(Chest, _side);       // from then on the disc stands where it shut, and the foe flies
        }

        protected override void End(bool cut)
        {
            V?.NisshokuArtEnd(_cast, cut);
            _cast = null;
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The art in the clips he has. Each is timed so that its striking drawing comes up on the frame of the blow: the third of the moon's and of the dive, the fifth of the sun's.</summary>
        void StandIns()
        {
            const string hook = NisshokuMoves.HookId, upper = NisshokuMoves.UpperId, launch = NisshokuMoves.LaunchId, retreat = NisshokuMoves.RetreatId, shoulder = NisshokuMoves.ShoulderId,
                dive = NisshokuMoves.DiveId, eclipse = NisshokuMoves.EclipseId;
            const float Moon = 2f, Sun = 4f;
            StandIn(0, 9, launch, 0f, 1.3f);                    // the moon is lifted to the sky
            StandIn(9, 8, launch, 1.3f, 1.9f);
            StandIn(17, 9, hook, 0f, 1.3f);
            StandIn(26, 4, hook, 1.3f, Moon);
            StandIn(Hook, 14, hook, Moon, 5.4f);
            StandIn(Hook + 14, 8, upper, 0f, 2.2f);
            StandIn(Hook + 22, 3, upper, 2.2f, 3f);
            StandIn(Upper - 3, 3, upper, 3f, Sun);
            StandIn(Upper, 12, upper, Sun, 7.4f);
            StandIn(Upper + 12, 9, launch, .6f, 2.4f);
            StandIn(Launch - 7, 4, launch, 2.4f, 3f);
            StandIn(Launch - 3, 3, launch, 3f, Sun);
            StandIn(Launch, 15, launch, Sun, 7f);
            StandIn(Launch + 15, 12, launch, 7f, 9.6f);
            StandIn(Launch + 27, 10, retreat, 0f, 1.4f);
            StandIn(Retreat - 3, 3, retreat, 1.4f, Moon);
            StandIn(Retreat, Flip - Retreat, retreat, Moon, 3.2f);
            StandIn(Flip, Wheel - Flip, retreat, 3.2f, 8f);
            StandIn(Wheel, 6, shoulder, .8f, 2.9f);
            StandIn(Shoulder - 4, 4, shoulder, 3f, Sun);
            StandIn(Shoulder, 14, shoulder, Sun, 7.6f);
            StandIn(Shoulder + 14, Leap - Shoulder - 14, shoulder, 7.6f, 9.6f);
            StandIn(Leap, 13, dive, 0f, 1f);
            StandIn(Leap + 13, 11, dive, 1f, 1.7f);
            StandIn(Dive - 3, 3, dive, 1.7f, Moon);
            StandIn(Dive, Deck - Dive, dive, Moon, 3f);
            StandIn(Deck, 9, dive, 3f, 4.4f);
            StandIn(Clicks[0], Turn - Clicks[0], dive, 4.4f, 4.4f);
            StandIn(Turn, 7, eclipse, 0f, 2f);
            StandIn(Turn + 7, 4, eclipse, 2f, 3f);
            StandIn(Finisher - 3, 3, eclipse, 3f, Sun);
            StandIn(Finisher, 9, eclipse, Sun, 6f);
            StandIn(Finisher + 9, Rise - Finisher - 9, eclipse, 6f, 7.6f);
            StandIn(Rise, 18, eclipse, 7.6f, 9.8f);
            StandIn(Rise + 18, Whole - Rise - 18, "Idle", 0f, 4f);
        }
    }
}
