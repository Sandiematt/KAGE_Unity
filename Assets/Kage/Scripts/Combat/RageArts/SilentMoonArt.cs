using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Silent Moon</b> (静月), Shizuka's rage art: 4.4 seconds, <i>silence, then one line</i>. An Epic weapon's art: no scene behind it, only a stage that goes dark.
    /// <list type="number">
    /// <item><b>The hush</b>: the blade slides home and clicks, a ring runs out, petals stop in the air.</item>
    /// <item><b>The stillness</b>: he sinks into the crouch of the draw, and nothing moves.</item>
    /// <item><b>The line</b>: he stands behind the foe with his back to it. A hair lies across the whole screen.</item>
    /// <item><b>Eight cuts</b> show on the foe, one after another and ever quicker. It has not felt them.</item>
    /// <item><b>The click</b>: he flicks the blade clean and slides it home, and all of them come open. SILENCE.</item>
    /// </list>
    /// </summary>
    public sealed class SilentMoonArt : RageArt
    {
        // ---- the beats ----
        public const int Click = 22, Sink = 40, Draw = 88, Chiburi = 146, Slide = 158, Home = 196, Release = 202, Last = 264;
        /// <summary>The cuts show on these.</summary>
        public static readonly int[] Cuts = { 104, 111, 117, 122, 127, 131, 135, 139 };

        // ---- the places ----
        /// <summary>Metres beyond the foe he comes to a stand, and the least that will do.</summary>
        public const float Past = 1.75f, Least = 1f;

        // ---- the blows: 4 + 8 x 2 + 16 ----
        public const int DrawDamage = 4, CutDamage = 2, ReleaseDamage = 16;

        const float Second = 60f, Gone = 8f / 60f;

        // The cuts, as if he came from the left: where on the foe (metres from the middle of its chest), the lean, how far each reaches and half its width.
        // A lattice down the body, four one way and three the other, and the level one last. No three cross in one place, so they never make a star.
        static readonly (float x, float y, float lean, float reach, float half)[] Marks =
        {
            (-.02f, .50f, -26f, .50f, .030f), (.04f, -.62f, -24f, .56f, .031f), (-.06f, .22f, 27f, .54f, .030f), (.03f, -.14f, -25f, .64f, .034f),
            (.08f, -.40f, 26f, .52f, .030f), (-.03f, .74f, 24f, .40f, .026f), (.02f, -.86f, 25f, .44f, .027f), (0f, .06f, -3f, .92f, .038f),
        };

        public override string WeaponId => "shizuka";
        public override string Name => "Silent Moon";
        public override string Kanji => "静月";
        public override string Word => "SILENCE";
        public override int Total => Last;
        public override string Clip => "SilentMoon";
        /// <summary>Straight lines and thin lenses to the last: no blob of light over the fall either.</summary>
        public override bool QuietKnockOut => true;

        ShizukaPetals _petals;
        ShizukaWounds _cuts;
        ShizukaLine _line;
        float _side = 1f, _way = 1f, _from;       // from Kage to the foe; the way he stands past it; where he drew
        Vector2 _on;                              // the middle of the foe as the draw goes through it
        float _tall = 1f;                         // its size: 1 is a man

        protected override void Begin()
        {
            _side = Side;
            StandIns();
            Camera(1.7f, Kage.Pos.x + _side * .45f, pace: 1.4f);
        }

        /// <summary>Metres of deck from the foe to the end of the stage, that way.</summary>
        float Room(float way) => way > 0f ? StageRight - FoeAt.x : FoeAt.x - StageLeft;
        /// <summary>Half the height of a view that holds both of them, and no less than <paramref name="least"/>.</summary>
        float Both(float least) => Mathf.Clamp((Mathf.Abs(FoeAt.x - Kage.Pos.x) + 2.4f) / 3.4f, least, 3f);

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Draw) Silence(f);
                else if (f < Chiburi) OneLine(f);
                else TheClick(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE HUSH AND THE STILLNESS
        // =====================================================================================
        void Silence(int f)
        {
            switch (f)
            {
                case Click:
                    Scene(true);                                // the hush takes the light with it (SilentMoonTint)
                    Vector2 mouth = At(CombatLab.SpritePoint.Hips, Kage.Pos + Vector2.up * .85f);
                    V?.ShizukaMouth(mouth, 78f, .5f, 8f / Second);
                    V?.ShizukaHush(mouth, 2.1f, 0f, 22f, .3f);
                    float left = Mathf.Min(Kage.Pos.x, FoeAt.x) - .7f, right = Mathf.Max(Kage.Pos.x, FoeAt.x) + .9f;
                    _petals = V?.ShizukaStill(Kage, mouth, left, right, .02f, 15f / Second, 8f);
                    Sound("art_shizuka_hush", SfxKind.Clang, .8f);
                    break;
                case Sink:
                    if (Live && FoeAt.y > .05f) Bind();         // a foe caught in the air is drawn down first
                    Camera(Both(1.8f), Middle, pace: 1.5f);
                    break;
                case Draw - 26:
                    Camera(Both(1.62f), Middle, pace: .5f);
                    break;
                case Draw - 1:
                    Bind();                                     // it still looks at where he was
                    break;
            }
        }

        // =====================================================================================
        //  THE LINE AND THE CUTS
        // =====================================================================================
        void OneLine(int f)
        {
            if (f == Draw) Cross();
            if (f == Draw + 1) Outlines();
            if (f == Cuts[0] - 6) Camera(1.75f, FoeAt.x + _way * .55f, pace: 1.1f);
            for (int i = 0; i < Cuts.Length; i++)
            {
                if (f != Cuts[i]) continue;
                var m = Marks[i];
                V?.ShizukaCut(_cuts ??= V.ShizukaUnfelt(), _on + new Vector2(m.x * _side, m.y) * _tall, _side > 0f ? m.lean : 180f - m.lean, m.reach * _tall, m.half);
                Strike(CutDamage, 1, .03f);
                Sound("art_shizuka_cut", SfxKind.Slash, .44f + .045f * i, .86f + .05f * i);
            }
        }

        /// <summary>Nobody sees it: he stands past the foe. With a wall behind it he is through it and out again, and has the open deck before him.</summary>
        void Cross()
        {
            _from = Kage.Pos.x;
            _on = Chest;
            _tall = Mathf.Clamp((Chest.y - FoeAt.y) / 1.05f, .8f, 1.6f);
            _way = Room(_side) >= Least || Room(_side) >= Room(-_side) ? _side : -_side;
            Place(FoeAt.x + _way * Mathf.Min(Past, Room(_way)), 0f, _way);
            float height = Mathf.Max(.75f, FoeAt.y + .98f), low = Mathf.Min(_from, Mathf.Min(Kage.Pos.x, FoeAt.x)) - 2.6f, high = Mathf.Max(_from, Mathf.Max(Kage.Pos.x, FoeAt.x)) + 2.6f;
            Vector2 a = new(_side > 0f ? low : high, height + .07f), b = new(_side > 0f ? high : low, height - .07f);
            _line = V?.ShizukaDraw(a, b, .034f, 34f / Second, (Release - Draw + 6) / Second);
            GameFeel.ImpactFrame(Look.deep.WithA(.82f), 2f / 60f);
            Strike(DrawDamage, 6, .12f);
            GameFeel.Kick(new Vector2(_side, 0f), .1f);
            Camera(2.3f, FoeAt.x + (_from - FoeAt.x) * .12f, pace: 9f);
            Sound("art_shizuka_line", SfxKind.Slash, .76f);
        }

        /// <summary>A blow it has not felt: it goes on looking at where he was, and does not turn to him.</summary>
        void Strike(int damage, int hitstop, float shake)
        {
            if (!Blow(damage, hitstop, shake) || !Live) return;
            Foe.SetFacing(-_side, true);
            if (Foe.rig != null) Foe.rig.Flash(Look.deep, 0f, 40f);         // ink for a moment, no white: eight of those would hide the cuts
        }

        /// <summary>His outlines stand along the way he came, and fold one after another from where he began.</summary>
        void Outlines()
        {
            float far = _way == _side ? Kage.Pos.x : FoeAt.x + _side * Mathf.Min(.6f, Room(_side));      // out of the wall again, he still went through the foe
            for (int i = 0; i < 3; i++) V?.ShizukaPassing(Kage.rig, Mathf.Lerp(_from, far, i * .27f) - Kage.Pos.x, 4f + 3f * i);
        }

        // =====================================================================================
        //  THE CLICK
        // =====================================================================================
        void TheClick(int f)
        {
            switch (f)
            {
                case Chiburi + 2:
                    Vector2 tip = Weapon(1f);
                    V?.ShizukaSlivers(tip, _way > 0f ? -34f : 214f, 5, 5f, .75f, 16f / Second);
                    Sound("art_shizuka_flick", SfxKind.SwordWhoosh, .63f);
                    break;
                case Slide:
                    Sound("art_shizuka_slide", SfxKind.SwordWhoosh, .65f);
                    Camera(1.6f, Middle, pace: .7f);
                    break;
                case Home:
                    V?.ShizukaMouth(At(CombatLab.SpritePoint.Hips, Kage.Pos + Vector2.up * .85f), 82f, .42f, 6f / Second);
                    Sound("art_shizuka_click", SfxKind.Clang, .83f);
                    break;
                case Release:
                    Open();
                    break;
                case Release + 26:
                    Camera(2f, Middle, pace: .8f);
                    break;
            }
        }

        void Open()
        {
            GameFeel.ImpactFrame(Look.deep.WithA(.74f), 2f / 60f);
            V?.ShizukaOpen(_cuts, 1.3f);
            _line?.Leave();
            _petals?.Fall();
            Camera(2.05f, FoeAt.x + _way * .35f, pace: 6f);
            Sound("art_shizuka_release", SfxKind.Slash);
            Finish(ReleaseDamage, new Vector2(.9f, 1.5f), hitstop: 10, slow: .28f, slowSeconds: .5f, shake: .4f, punch: .05f);
        }

        protected override void End(bool cut)
        {
            _cuts?.Leave();
            _line?.Leave();
            if (!cut) { _petals?.Fall(); return; }
            if (_petals is { over: false }) _petals.Fold();
            V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The blade goes home as at the end of Noto; the crouch, the draw, the flick and the slow way home are the last third of his blade finisher.</summary>
        void StandIns()
        {
            const string noto = "Noto", still = CombatLab.SpriteClips.FinisherBladeCut;
            StandIn(0, Click, noto, 4.6f, 7.4f);
            StandIn(Click, Sink - Click, noto, 7.4f, 9.2f);
            StandIn(Sink, Draw - Sink, still, 50.4f, 53f);
            StandIn(Draw, 4, still, 54f, 54.9f);
            StandIn(Draw + 4, Chiburi - Draw - 4, still, 55f, 60.6f);
            StandIn(Chiburi, Slide - Chiburi, still, 60.6f, 62.4f);
            StandIn(Slide, Home - Slide, still, 62.4f, 67.9f);
            StandIn(Home, Release - Home, still, 67.9f, 68.9f);
            // the frame everything opens on hides the change of his stance
            StandIn(Release, Last - Release, noto, 7.2f, 11.9f);
        }
    }
}
