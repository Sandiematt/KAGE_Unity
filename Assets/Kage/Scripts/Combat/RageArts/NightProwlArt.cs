using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Night Prowl</b> (夜狩), Yamaneko's rage art: 4 seconds, <i>a cat hunts in the dark</i>. An Epic weapon's art: no scene behind it, only a stage that goes almost black.
    /// <list type="number">
    /// <item><b>The creep</b>: low across the deck, and a rising rake throws the foe up.</item>
    /// <item><b>The lights go out</b>, and he is gone. Two golden eyes look at it from where he stood.</item>
    /// <item><b>Three stalks</b>, each sooner than the last: the eyes dart to another corner, he is there for four frames, and three claw marks stay open in the air.</item>
    /// <item><b>The eyes above</b>, as wide as the cage of nine marks.</item>
    /// <item><b>The pounce</b>: he drops out of them and drives the foe into the deck. The light comes back and all nine shut at once. FERAL.</item>
    /// </list>
    /// </summary>
    public sealed class NightProwlArt : RageArt
    {
        // ---- the beats ----
        public const int Creep = 4, Near = 8, Launch = 24, Dark = 36, Above = 139, Dive = 156, Catch = 163, Slam = 170, Rise = 212, Last = 240;
        /// <summary>The eyes dart to the next corner on these, and he strikes from it on those.</summary>
        public static readonly int[] Darts = { 48, 76, 102 }, Stalks = { 64, 92, 116 };
        /// <summary>He is seen from this long before a strike until this long after it: four frames.</summary>
        const int Shown = 2;

        // ---- the places ----
        /// <summary>How high the foe hangs, how far from it he strikes it up, and how far short of it he comes down, metres.</summary>
        public const float Height = 1.65f, Gap = .75f, Short = .62f;
        /// <summary>The least room from the end of the stage to him, and to the foe as it hangs.</summary>
        const float Room = 1.1f, HangRoom = 1.75f;

        // ---- the blows: 5 + 4 + 4 + 5 + 18 ----
        public const int LaunchDamage = 5, SlamDamage = 18;
        public static readonly int[] StalkDamage = { 4, 4, 5 };

        const float Gone = 8f / 60f, Deck = .02f, Small = .42f, Giant = 1.35f;
        const string RiseClip = "yamaneko.rise", ChaseClip = "yamaneko.chase", RipClip = "yamaneko.rip", DiveClip = "yamaneko.dive", PinClip = "yamaneko.pin";

        // All of these as if he came from the left: metres from the middle of the hanging foe, beyond it and up.
        static readonly Vector2[] Corners = { new(1.7f, .55f), new(-1.75f, -.75f), new(1.75f, -.35f) };
        // Where he strikes from: beyond the foe, how far its chest is over his feet so that the claws meet it, and the way they go.
        static readonly (float beyond, float under, string clip, float way)[] Pounces =
        {
            (.55f, 1.4f, ChaseClip, 118f), (-.55f, 1.4f, ChaseClip, 62f), (.62f, 1.1f, RipClip, 188f),
        };
        // The three marks of each: their middle and how far apart they are. The middle ones never cross in one place, so the nine are a cage and not a star.
        static readonly (Vector2 at, float apart)[] Marks = { (new(.14f, .08f), .4f), (new(-.14f, .08f), .4f), (new(0f, -.16f), .5f) };

        public override string WeaponId => "yamaneko";
        public override string Name => "Night Prowl";
        public override string Kanji => "夜狩";
        public override string Word => "FERAL";
        public override int Total => Last;
        public override string Clip => "NightProwl";
        public override float BandSeconds => .95f;
        protected override bool Strides => false;

        /// <summary>The lights are out (<see cref="NightProwlTint"/>).</summary>
        internal bool LightsOut { get; private set; }

        YamanekoCage _cage;
        YamanekoGaze _gaze;
        float _side = 1f, _from, _x, _tall = 1f;        // from Kage to the foe; where he strikes it up; where it hangs; its size, 1 is a man
        Vector2 _heart, _eyes;                          // the middle of the foe as it hangs; where the eyes opened last

        protected override void Begin()
        {
            _side = Side;
            _from = Inside(FoeAt.x - _side * Gap, Room);
            _x = Inside(FoeAt.x, HangRoom);
            StandIns();
            Camera(1.75f, Kage.Pos.x + _side * .45f, pace: 1.5f);
        }

        /// <summary>x, at least <paramref name="room"/> metres from either end of the stage.</summary>
        float Inside(float x, float room)
        {
            room = Mathf.Min(room, (StageRight - StageLeft) * .5f);
            return Mathf.Clamp(x, StageLeft + room, StageRight - room);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f <= Launch) TheCreep(f);
                if (f == Dark) LightsGoOut();
                for (int i = 0; i < Stalks.Length; i++) Stalk(i, f);
                if (f >= Above) ThePounce(f);
                Gaze(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE CREEP AND THE DARK
        // =====================================================================================
        void TheCreep(int f)
        {
            switch (f)
            {
                case Creep:
                    Sound("art_yamaneko_creep", SfxKind.Whoosh, .58f);
                    break;
                case Near:
                    // a foe in the air is drawn down first, and one at a wall is drawn off it: he needs the deck on his own side
                    float stands = _from + _side * Gap;
                    if (Live && (FoeAt.y > .05f || Mathf.Abs(stands - FoeAt.x) > .05f)) { Bind(); Lift(0f, 12, stands); }
                    if (Mathf.Abs(_from - Kage.Pos.x) > .04f) Move(_from, 0f, 12, ease: Ease.InOutQuad);
                    Camera(2f, (_from + stands) * .5f, pace: 2.4f);
                    break;
                case Near + 4 or Near + 8 when Mathf.Abs(_from - Kage.Pos.x) > .25f:
                    Shade(.4f);                                 // he had a long way to come
                    break;
                case Launch:
                    Up();
                    break;
            }
        }

        void Up()
        {
            Vector2 at = Chest;
            float chest = at.y - FoeAt.y;
            _tall = Mathf.Clamp(chest / 1.05f, .85f, 1.5f);
            _x = Inside(FoeAt.x, HangRoom);
            _heart = new Vector2(_x, Height + chest);
            V?.YamanekoRake(at + new Vector2(-_side * .42f, -.75f), at + new Vector2(_side * .12f, .95f), .2f * _side, .17f, .06f, 13f);
            Blow(LaunchDamage, hitstop: 5, shake: .26f);
            Lift(Height, Dark - Launch, _x, Ease.OutQuad);
            GameFeel.Kick(Vector2.up, .1f);
            Camera(2.35f, _x, 2.1f, 3f);
            Sound("art_yamaneko_launch", SfxKind.Slash, .82f);
        }

        void LightsGoOut()
        {
            LightsOut = true;
            _eyes = At(CombatLab.SpritePoint.Eyes, Kage.Pos + Vector2.up * 1.45f);
            Vanish();
            _gaze = V?.YamanekoEyes(Kage);
            V?.YamanekoFlare(_eyes, Small);
            GameFeel.Shake(.14f);
            Sound("art_yamaneko_dark", SfxKind.Thud, .82f);
        }

        void Shade(float opacity) => V?.Ghost(Kage.rig, Look.col, Gone, default, opacity, GameFeel.reduceFlash ? .2f : .5f);

        /// <summary>A violet shade of him for a moment, and he waits out of sight where he struck the foe up.</summary>
        void Vanish()
        {
            Shade(.45f);
            Hide(true);
            Place(_from, 0f, _side);
        }

        // =====================================================================================
        //  THE THREE STALKS
        // =====================================================================================
        void Stalk(int i, int f)
        {
            int at = Stalks[i];
            var p = Pounces[i];
            if (f == Darts[i]) Sound("art_yamaneko_dart", SfxKind.Whoosh, .5f + .06f * i, .94f + .08f * i);
            if (f == at - Shown)
            {
                float y = _heart.y - p.under;
                Place(_x + _side * p.beyond, y, p.beyond > 0f ? -_side : _side);
                Hide(false);
                Move(_x + _side * p.beyond * .5f, y, 2 * Shown, ease: Ease.OutQuad);
            }
            if (f == at) Tear(i);
            if (f == at + Shown)
            {
                Vanish();
                _eyes = _heart + new Vector2(-_side * Mathf.Sign(p.beyond) * 1.05f, .4f);           // he went through it
            }
            if (f == at + 3) Lift(Height, 14, _x);
        }

        void Tear(int i)
        {
            float way = _side > 0f ? Pounces[i].way : 180f - Pounces[i].way;
            var (at, apart) = Marks[i];
            // the second three are behind the foe and the others before it: it is inside
            _cage ??= V?.YamanekoOpenCage(Kage);
            V?.YamanekoTear(_cage, _heart + new Vector2(at.x * _side, at.y) * _tall, way, apart * _tall, 1.18f * _tall, .06f, .11f * _side, i == 1);
            Blow(StalkDamage[i], hitstop: i < 2 ? 4 : 5, shake: .18f + .05f * i);
            Lift(Height + .12f, 3, _x, Ease.OutQuad);
            GameFeel.Kick(KMath.Dir(way), .07f + .02f * i);
            Camera(2.28f - .09f * i, _x, 2.1f, 2.6f);
            Sound("art_yamaneko_rip", SfxKind.Slash, .72f + .07f * i, .94f + .07f * i);
        }

        // =====================================================================================
        //  THE EYES
        // =====================================================================================
        Vector2 GiantAt => _heart + Vector2.up * (.65f + .85f * _tall);

        /// <summary>1 from <paramref name="to"/> on, 0 until <paramref name="from"/>.</summary>
        static float Ramp(float from, float to, float f) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, f));

        void Gaze(int f)
        {
            if (_gaze == null) return;
            _gaze.open = _gaze.streak = 0f;
            if (f >= Above)
            {
                _gaze.at = GiantAt;
                _gaze.size = Giant;
                _gaze.open = Ramp(Above - 1, Above + 9, f) * (1f - Ramp(Dive, Dive + 4, f));
                _gaze.wide = 1f - .9f * Ramp(Above + 10, Above + 15, f);            // it has seen enough
                _gaze.look = Vector2.down;
                return;
            }
            for (int i = 0; i < Stalks.Length; i++)
            {
                int opens = i == 0 ? Dark : Stalks[i - 1] + 5, shuts = Stalks[i] - Shown;
                if (f < opens || f >= shuts) continue;
                Vector2 corner = new(Inside(_x + _side * Corners[i].x, .8f), Mathf.Max(.6f, _heart.y + Corners[i].y * _tall));
                int takes = 7 - i;
                float u = Mathf.Clamp01((f - Darts[i]) / (float)takes), leaps = Ramp(shuts - 4, shuts, f);
                Vector2 at = Vector2.Lerp(Vector2.Lerp(_eyes, corner, KMath.Apply(Ease.OutCubic, u)), _heart, .3f * leaps);
                _gaze.from = _eyes;
                _gaze.streak = f < Darts[i] ? 0f : 1f - Mathf.Clamp01((f - Darts[i]) / (takes + 4f));
                _gaze.at = at;
                _gaze.size = Small * (1f + .25f * leaps);
                _gaze.open = Ramp(opens - 1, opens + 2, f) * (1f - Ramp(shuts - 2, shuts, f)) * (u > 0f && u < 1f ? .5f : 1f);       // narrow as they dart
                _gaze.wide = f < Darts[i] ? .15f : .8f * (1f - leaps);
                _gaze.look = (_heart - at).normalized;
                return;
            }
        }

        // =====================================================================================
        //  THE POUNCE
        // =====================================================================================
        void ThePounce(int f)
        {
            float x = _x - _side * Short;
            switch (f)
            {
                case Above:
                    Camera(2.75f, _x, 2.45f + .5f * (GiantAt.y - 4.2f), 2.4f);
                    Sound("art_yamaneko_gaze", SfxKind.Whoosh, .72f);
                    break;
                case Above + 8:
                    V?.YamanekoFlare(GiantAt, Giant);
                    break;
                case Dive:
                    Place(x, GiantAt.y - 1f, _side);
                    Hide(false);
                    Move(x, Height + .35f, Catch - Dive);
                    Sound("art_yamaneko_plunge", SfxKind.SwordWhoosh, .78f);
                    break;
                case Dive + 3 or Catch + 1 or Catch + 4:
                    Shade(.4f);
                    break;
                case Catch:
                    Lift(0f, Slam - 1 - Catch, _x, Ease.Linear);
                    Move(x, 0f, Slam - 1 - Catch);
                    Camera(2.45f, _x, 1.75f, 4f);
                    break;
                case Slam:
                    IntoTheDeck();
                    break;
                case Slam + 28:
                    Camera(2.1f, Killed ? Middle : Kage.Pos.x + _side * .6f, pace: .9f);
                    break;
            }
        }

        void IntoTheDeck()
        {
            Vector2 foot = new(_x, Deck);
            GameFeel.ImpactFrame(Look.deep.WithA(.8f), 2f / 60f);
            V?.YamanekoShut(_cage);
            V?.YamanekoRake(foot + new Vector2(-_side * .5f, 2.5f), foot + new Vector2(_side * .1f, .04f), .24f * _side, .26f, .085f, 16f);
            V?.YamanekoGouges(Kage, foot, _side);
            GameFeel.Kick(Vector2.down, .16f);
            Camera(2.5f, _x, pace: 6f);
            Finish(SlamDamage, new Vector2(2.8f, 4.2f), FoeAt + Vector2.up * .6f, hitstop: 10, slow: .3f, slowSeconds: .5f, shake: .75f);
            Sound("art_yamaneko_slam", SfxKind.HitHeavy);
            Sound("art_yamaneko_shut", SfxKind.Shatter, .78f);
        }

        protected override void End(bool cut)
        {
            _cage?.Leave();
            _gaze?.Leave();
            if (cut) V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  HIS PICTURE
        // =====================================================================================
        /// <summary>Of each clip the third exposure is the one that strikes, and it is on the screen on the frame of its blow.</summary>
        void StandIns()
        {
            StandIn(0, Launch - 4, RiseClip, 0f, 1.7f);
            StandIn(Launch - 4, 4, RiseClip, 1.7f, 2f);
            StandIn(Launch, Dark - Launch, RiseClip, 2f, 3.9f);
            for (int i = 0; i < Stalks.Length; i++) StandIn(Stalks[i] - Shown, 2 * Shown, Pounces[i].clip, 1f, 3f);
            StandIn(Dive, Catch - Dive, DiveClip, .3f, 2f);
            StandIn(Catch, Slam - Catch, DiveClip, 2f, 2.95f);
            StandIn(Slam, 10, PinClip, 2f, 2.95f);
            StandIn(Slam + 10, Rise - Slam - 10, PinClip, 3f, 5.95f);
            StandIn(Rise, Last - Rise, "Idle", 0f, 3f);
        }
    }

    /// <summary>
    /// Night Prowl: almost no light at all. The first blow opens it as it does every scene, but it stays out of sight until the art puts the lights out, and then they are out in three frames.
    /// </summary>
    public sealed class NightProwlTint : ArtTint
    {
        const float Falls = .05f;
        float _out;

        public override string WeaponId => "yamaneko";
        protected override float OpenSeconds => .02f;
        protected override float CloseSeconds => .36f;
        protected override float Edges => .95f;
        protected override float Middle => .82f;
        protected override float Light => .06f;
        protected override float LightAt => 2.2f;
        protected override int Motes => 14;
        protected override float Drift => .2f;

        protected override void Frame(float open, float dt)
        {
            bool lit = Kage != null && Kage.Art is NightProwlArt { LightsOut: false };
            if (!lit) _out = Mathf.MoveTowards(_out, 1f, dt / Falls);
            base.Frame(Mathf.Min(open, _out), dt);
        }
    }
}
