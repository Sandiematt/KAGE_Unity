using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Crimson Moon</b> (紅月), Kagetsu's rage art, a Rare one: 2.7 seconds of plain kenjutsu, beat by beat in docs/weapon-styles.md.
    /// <list type="number">
    /// <item><b>The focus</b>: low, his thumb on the guard, a hand's breadth of the steel in the light.</item>
    /// <item><b>Two strokes of the brush</b>: the draw, level through the foe, and the cut back up out of it.</item>
    /// <item><b>The blade goes home</b>, and he is still.</item>
    /// <item><b>The last draw</b> takes him past the foe. The full moon stands behind it, split along the cut, and comes apart. MOONFALL.</item>
    /// </list>
    /// No clip of its own: it is made of what he has, the last draw being the one of his finisher.
    /// </summary>
    public sealed class CrimsonMoonArt : RageArt
    {
        public const int Close = 14, First = 27, Second = 44, Home = 68, Still = 74, Lunge = 90, Fall = 96, Sheathe = 128, Last = 162;
        /// <summary>Metres from his feet to the foe's for the two cuts, and how far past it the last one takes him.</summary>
        public const float Reach = 1.15f, Past = 1.25f;
        public const int FirstDamage = 6, SecondDamage = 7, FallDamage = 17;
        /// <summary>The moon's radius, metres. The one of the Iai Counter has 1.2, and his finisher's 1.6.</summary>
        const float MoonSize = 1.95f;

        public override string WeaponId => "kagetsu";
        public override string Name => "Crimson Moon";
        public override string Kanji => "紅月";
        public override string Word => "MOONFALL";
        public override int Total => Last;
        public override string Clip => "CrimsonMoon";
        public override float BandSeconds => .75f;
        protected override bool Strides => false;

        const string Iai = "FinisherBladeCut", Cross = "CrossCut", Noto = "Noto";
        /// <summary>The strikes whose strokes are drawn: from which frame on they are looked for, in which clip, and at which exposure.</summary>
        static readonly (int from, string clip, int strike)[] Cuts = { (Close, Iai, 54), (First + 6, Cross, 7), (Lunge - 2, Iai, 54) };

        readonly Vfx.KagetsuStroke[] _strokes = new Vfx.KagetsuStroke[3];
        Vfx.KagetsuStreak _streak;
        float _side = 1f, _past;
        int _cut;

        protected override void Begin()
        {
            _side = Side;
            // past the foe if there is room to stand there, else up to it
            float room = _side > 0f ? StageRight - FoeAt.x : FoeAt.x - StageLeft;
            _past = room >= .75f ? Mathf.Min(Past, room) : -Reach * .8f;
            StandIn(0, 24, Iai, 50.4f, 53.2f);
            StandIn(24, 12, Iai, 53.3f, 56.9f);
            StandIn(36, 18, Cross, 4.9f, 9.6f);           // its strike, 7, on the frame of the blow
            StandIn(54, 20, Noto, 4.6f, 8.6f);
            StandIn(Still, Lunge - Still, Iai, 51.2f, 53f);
            StandIn(Lunge, 10, Iai, 53.1f, 55.9f);
            StandIn(Lunge + 10, Sheathe - Lunge - 10, Iai, 56f, 61.9f);
            StandIn(Sheathe, Last - Sheathe, Iai, 62f, 70f);
            Camera(1.5f, Kage.Pos.x + _side * .35f, 1.05f, 2.2f);
            V?.KagetsuDraw(Kage, .22f, .4f);
        }

        float Deck => Kage.rig.groundY + .015f;
        int Under => Kage.rig.baseOrder - 6;
        int Behind => Mathf.Min(Kage.rig.baseOrder, FightBuilder.FoeSortOrder) - 40;

        protected override void Frame(int f)
        {
            V?.Making(this);
            try { Beat(f); }
            finally { V?.Making(null); }
        }

        void Beat(int f)
        {
            switch (f)
            {
                case Close:
                    Sound("art_kagetsu_guard", SfxKind.Clang, .78f);
                    if (Mathf.Abs(FoeAt.x - _side * Reach - Kage.Pos.x) > .04f) Move(FoeAt.x - _side * Reach, 0f, First - Close - 2, ease: Ease.InCubic);
                    break;
                case First - 6:
                    Sound("art_kagetsu_draw", SfxKind.SwordWhoosh, .74f);
                    Camera(2f, Middle, pace: 4f);
                    break;
                case First:
                    Cut(FirstDamage, new Vector2(1f, .14f), .1f);
                    break;
                case Second:
                    Cut(SecondDamage, new Vector2(1f, .85f), .24f);
                    break;
                case Second + 10:
                    Sound("art_kagetsu_slide", SfxKind.SwordWhoosh, .66f);
                    Camera(1.75f, Middle, 1.15f, 1.6f);
                    break;
                case Home:
                    Sound("art_kagetsu_click", SfxKind.Clang, .8f);
                    break;
                case Still:
                    Sound("art_kagetsu_breath", SfxKind.Whoosh, .62f);
                    // the only quiet in it: he sinks, and the camera with him
                    Camera(1.5f, Middle, 1.05f, 1.3f);
                    V?.KagetsuDraw(Kage, .22f, (Lunge - Still) / 60f);
                    break;
                case Lunge:
                    Camera(2.4f, FoeAt.x + _side * .15f, pace: 6f);
                    Move(FoeAt.x + _side * _past, 0f, 6, ease: Ease.OutCubic);
                    V?.Ghost(Kage.rig, Look.col.WithA(.3f), .3f);
                    if (V != null)
                    {
                        _streak = new Vfx.KagetsuStreak();
                        _streak.Begin(V, Heel, 41f, Under);
                    }
                    Sound("art_kagetsu_lunge", SfxKind.SwordWhoosh, .76f);
                    break;
                case Lunge + 6:
                    _streak?.End();
                    _streak = null;
                    Moonfall();
                    break;
                case Fall + 34:
                    Camera(2.1f, Killed ? Middle : Kage.Pos.x + _side * .4f, pace: .9f);
                    break;
                case Sheathe + 22:
                    Sound("art_kagetsu_click", SfxKind.Clang, .48f, .93f);
                    break;
            }
            if (f > Lunge && f < Fall) _streak?.Go(Heel);
        }

        Vector2 Heel => new(Kage.Pos.x - _side * .22f, Deck);

        void Cut(int damage, Vector2 way, float shake)
        {
            way.x *= _side;
            Blow(damage, hitstop: 5, shake: .18f + shake * .4f);
            V?.KagetsuSplash(Chest, way.normalized, true, Deck, 17f + damage * 5f);
            GameFeel.Kick(way.normalized, .07f);
            Sound("art_kagetsu_stroke", SfxKind.Slash, .84f, damage == FirstDamage ? .93f : 1.1f);
        }

        void Moonfall()
        {
            Vector2 at = Chest;
            float angle = _side >= 0f ? 14f : 166f;
            V?.CrimsonMoonfall(new Vector2(at.x, Deck + 1.62f), MoonSize, angle, at, Deck, Behind, Under - 2, 61f);
            V?.KagetsuSplash(at, KMath.Dir(angle), true, Deck, 83f, false);
            // he stands behind it now: without a knock-out it is thrown the way he came from
            Finish(FallDamage, new Vector2(2.2f, 3.4f), at, hitstop: 8, slow: .3f, slowSeconds: .34f, shake: .45f, punch: .09f);
            Sound("art_kagetsu_moon", SfxKind.Gong);
        }

        // ---- the strokes of his blade, read from the drawings ----
        protected override void Draw(float dt, float real)
        {
            if (V == null || Kage.Sprites is not { Clip: { } clip } view) return;
            V.Making(this);
            for (int i = 0; i < _strokes.Length; i++)
            {
                if (_strokes[i] is not { Following: true } stroke) continue;
                if (stroke.Clip == clip) stroke.Follow(view.Exposure, view.Stands);
                else stroke.Leave();
            }
            if (_cut < Cuts.Length && F >= Cuts[_cut].from && clip.id == Cuts[_cut].clip)
            {
                var stroke = _strokes[_cut] ??= new Vfx.KagetsuStroke(clip, Cuts[_cut].strike, Vfx.KagetsuKind.Cut, true, view.Scale, 7f + 31f * _cut);
                if (view.Exposure >= Mathf.Min(stroke.From, stroke.Strike))
                {
                    stroke.Begin(V, view.Stands, view.Facing, Deck, Under);
                    stroke.Follow(view.Exposure, view.Stands);
                    _cut++;
                }
            }
            V.Making(null);
        }

        protected override void End(bool cut)
        {
            _streak?.End();
            _streak = null;
            foreach (var stroke in _strokes) stroke?.Leave();
            if (cut) V?.LetGo(this, 8f / 60f);
        }
    }
}
