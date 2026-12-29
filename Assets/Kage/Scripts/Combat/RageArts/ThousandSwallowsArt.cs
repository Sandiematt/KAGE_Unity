using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Thousand Swallows</b> (雷燕), Tsubame's rage art, a Rare one: 2.75 seconds, beat by beat in docs/weapon-styles.md.
    /// <list type="number">
    /// <item><b>The storm gathers</b>: arcs jump from fang to fang.</item>
    /// <item><b>Six strikes</b>, nine frames apart. He does not run from one to the next: he is the bolt, gone from one place and standing in the next with it
    /// through the foe. Each leaves a torn shade of him where he struck.</item>
    /// <item><b>He lands past the foe</b>, his back to it. Nothing moves.</item>
    /// <item><b>All the shades strike at once</b>, a great cross of two bolts. RAIJIN.</item>
    /// </list>
    /// No clip of its own: it is made of the twin blades' own blows.
    /// </summary>
    public sealed class ThousandSwallowsArt : RageArt
    {
        public const int Raise = 14, Apart = 9, Gone = 3, Landed = 84, Snap = 104, Rise = 126, Last = 165;
        /// <summary>The frames he strikes on.</summary>
        public static readonly int[] Strikes = { 32, 41, 50, 59, 68, 77 };
        public const int StrikeDamage = 3, SnapDamage = 12;

        public override string WeaponId => "tsubame";
        public override string Name => "Thousand Swallows";
        public override string Kanji => "雷燕";
        public override string Word => "RAIJIN";
        public override int Total => Last;
        public override string Clip => "ThousandSwallows";
        public override float BandSeconds => .75f;
        protected override bool Strides => false;

        // Where he strikes from: metres beyond the foe as he came, up from the deck, and whether he looks back the way he came. Far enough apart for the shades
        // to be told from one another.
        static readonly (float beyond, float up, bool back, string clip, float first, float last)[] Spots =
        {
            (1.05f, 0f, true, "twin.fang1", 1.6f, 3.6f),
            (-1.45f, .95f, false, "twin.airSpin", 1.7f, 3.4f),
            (1.5f, 1.3f, true, "twin.airSpin", 4.6f, 6.4f),
            (-.15f, 1.8f, false, "twin.dive", 1.4f, 3.4f),
            (-1.25f, 0f, false, "twin.lowSlice", 2.4f, 4.4f),
            (2f, 0f, false, "twin.dashThrough", 2.6f, 4.6f),
        };

        Vfx.TsubameStorm _storm;            // one of the art's own, so that what it leaves goes with it
        readonly Vector2[] _shades = new Vector2[6];
        float _side = 1f;
        Vector2 _from;

        protected override void Begin()
        {
            _side = Side;
            _storm = V != null ? Vfx.TsubameFollow(Kage) : null;
            StandIn(0, Raise, "Crouch", 0f, 3f);
            StandIn(Raise, Strikes[0] - Gone - Raise, "twin.crossSlash", .4f, 2.4f);
            for (int i = 0; i < Strikes.Length; i++) StandIn(Strikes[i] - Gone, Apart, Spots[i].clip, Spots[i].first, Spots[i].last);
            StandIn(Landed, Snap - Landed, "twin.dashThrough", 4.6f, 5.6f);
            StandIn(Snap, Rise - Snap, "twin.dashThrough", 5.6f, 7.4f);
            StandIn(Rise, Last - Rise, "Idle", 0f, 5f);
            Camera(1.55f, Kage.Pos.x + _side * .3f, 1.05f, 2.2f);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try { Beat(f); }
            finally { V?.Making(null); }
        }

        void Beat(int f)
        {
            if (f < Strikes[0] - Gone) _storm?.ArtGather(f);
            if (f < Strikes[0] - Gone && f % (f < Raise ? 6 : 4) == 0)
                Sound("art_tsubame_arc", SfxKind.Clang, .44f + .012f * f, .91f + .013f * f);
            if (f < Strikes[0] - Gone && f % 9 == 4) Sound("art_tsubame_ground", SfxKind.Hit, .6f);
            for (int i = 0; i < Strikes.Length; i++)
            {
                if (f == Strikes[i] - Gone) Vanish(i);
                if (f == Strikes[i]) Strike(i);
                if (f == Strikes[i] + 1 && i < Strikes.Length - 1) _storm?.ArtShade(Snap - f);       // at the last he stands himself
            }
            switch (f)
            {
                case 20:
                    Camera(2.45f, FoeAt.x, pace: 3f);
                    break;
                case Landed:
                    Camera(2.1f, FoeAt.x + _side * .5f, 1.32f, 1.7f);
                    break;
                case Snap - 5:
                    _storm?.ArtSign();
                    Sound("art_tsubame_static", SfxKind.Whoosh, .57f);
                    break;
                case Snap:
                    Raijin();
                    break;
                case Snap + 30:
                    Camera(2.1f, Killed ? Middle : Kage.Pos.x, pace: .9f);
                    break;
            }
        }

        /// <summary>He is out of the place he stood in, and three frames later he strikes from the next.</summary>
        void Vanish(int i)
        {
            var spot = Spots[i];
            _from = At(CombatLab.SpritePoint.Chest, Kage.Pos + Vector2.up * 1.05f);
            Hide(true);
            float beyond = spot.beyond, room = _side > 0f ? StageRight - FoeAt.x : FoeAt.x - StageLeft;
            bool back = spot.back;
            // no room behind a foe at the wall: from as far on his own side, a little further out each time
            if (beyond > 0f && room < .7f) (beyond, back) = (-beyond - .12f * i, false);
            else beyond = Mathf.Min(beyond, room);
            Place(FoeAt.x + _side * beyond, spot.up, back ? -_side : _side);
        }

        void Strike(int i)
        {
            Hide(false);
            Vector2 at = Chest, to = Kage.Pos + Vector2.up * 1.05f;
            _shades[i] = to;
            _storm?.ArtPass(_from, at, to, i);
            Blow(StrikeDamage, hitstop: i == Strikes.Length - 1 ? 4 : 2, shake: .12f + .02f * i);
            Vector2 way = at - _from;
            GameFeel.Kick(way.sqrMagnitude > .01f ? way.normalized : new Vector2(_side, 0f), .05f);
            Sound("art_tsubame_strike", SfxKind.Slash, .65f + .04f * i, .92f + .07f * i);
        }

        void Raijin()
        {
            Vector2 at = Chest;
            _storm?.ArtRelease(at, _shades, _side);
            Camera(2.5f, FoeAt.x + _side * .2f, pace: 7f);
            Finish(SnapDamage, new Vector2(2.4f, 3.6f), at, hitstop: 8, slow: .3f, slowSeconds: .32f, shake: .5f, punch: .1f);
            Sound("art_tsubame_cross", SfxKind.Thunder);
        }

        protected override void Draw(float dt, float real) => _storm?.Tick(dt, real);

        /// <summary>The storm has long run out by the last frame. One that is cut short goes at once.</summary>
        protected override void End(bool cut)
        {
            _storm?.End();
            _storm = null;
        }
    }
}
