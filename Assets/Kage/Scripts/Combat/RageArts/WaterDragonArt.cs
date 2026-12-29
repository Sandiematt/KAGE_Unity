using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Rising Water Dragon</b> (水龍), Mizuchi's rage art: 4.2 seconds, <i>water under pressure</i>. An Epic weapon's art: no scene behind it, only a stage that goes dark.
    /// <list type="number">
    /// <item><b>The surge</b>: water runs in along the deck from both sides and winds up the shaft of the lifted spear.</item>
    /// <item><b>The dragon</b> bursts out of the point as he throws the spear forward, and goes through the foe.</item>
    /// <item><b>The coils</b>: twice and a half round the foe, over it and behind it, five times tighter, and up with it.</item>
    /// <item><b>The dive</b>: over the top and straight down on it.</item>
    /// <item><b>The crash</b>: the foe goes into the deck under the whole of it, and a crown of water stands up. MIZUCHI.</item>
    /// </list>
    /// </summary>
    public sealed class WaterDragonArt : RageArt
    {
        // ---- the beats ----
        public const int Surge = 4, Raise = 24, Loose = 56, Bite = 64, Wound = 122, Whirl = 122, Top = 146, Seize = 155, Crash = 166, Last = 252;
        /// <summary>The coils draw tight on these.</summary>
        public static readonly int[] Tightens = { 76, 87, 98, 108, 117 };

        // ---- the places ----
        /// <summary>He stands no nearer and no further than this from the foe as the dragon comes out, metres, and changes sides where the wall leaves him less than the last.</summary>
        public const float Nearest = 2.35f, Furthest = 3.1f, Least = 1.4f;
        /// <summary>How high the coils lift the foe, and how high it hangs as the dragon turns over it.</summary>
        public const float Lifted = 1.55f, Hangs = 1.95f;

        // ---- the blows: 6 + 5 x 3 + 16 ----
        public const int BiteDamage = 6, CoilDamage = 3, CrashDamage = 16;

        const float Gone = 8f / 60f, Deck = .02f;

        public override string WeaponId => "mizuchi";
        public override string Name => "Rising Water Dragon";
        public override string Kanji => "水龍";
        public override string Word => "MIZUCHI";
        public override int Total => Last;
        public override string Clip => "WaterDragon";

        MizuchiFlood _flood;
        MizuchiPressure _wind;
        MizuchiGreatDragon _dragon;
        float _side = 1f;
        bool _through;                  // a wall behind him leaves the dragon no room: the water takes him past the foe

        protected override void Begin()
        {
            _side = Side;
            StandIns();
            Vfx.MizuchiLoad();
            Camera(1.8f, Kage.Pos.x + _side * .45f, pace: 1.4f);
        }

        /// <summary>Metres of deck from the foe to the end of the stage, that way.</summary>
        float Room(float way) => way > 0f ? StageRight - FoeAt.x : FoeAt.x - StageLeft;

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Loose) Pressure(f);
                else if (f < Whirl) Coils(f);
                else Dive(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE SURGE
        // =====================================================================================
        void Pressure(int f)
        {
            if (f == Surge)
            {
                Scene(true);                                    // WaterDragonTint
                _flood = V?.MizuchiRunIn(Kage, Kage.Pos.x + _side * .25f, Deck);
                Sound("art_mizuchi_surge", SfxKind.Whoosh, .72f);
            }
            if (f == Surge + 6)
            {
                _wind = V?.MizuchiWind(Kage);
                Sound("art_mizuchi_wind", SfxKind.Whoosh, .76f);
                // too near or too far for the dragon: the water carries him
                float gap = Mathf.Abs(FoeAt.x - Kage.Pos.x), to = Mathf.Clamp(gap, Nearest, Furthest), stands = -_side;
                _through = Room(stands) < Least && Room(-stands) > Room(stands);
                if (_through) stands = -stands;
                to = Mathf.Min(to, Room(stands));
                if (_through || Mathf.Abs(to - gap) > .05f)
                {
                    Move(FoeAt.x + stands * to, 0f, 22, ease: Ease.InOutQuad);
                    V?.MizuchiStomp(Kage.Pos.x, Deck, .3f);
                }
            }
            if (_through && Side != _side)
            {
                _side = Side;
                Face(_side);
            }
            if (_wind != null) _wind.power = Mathf.Clamp01((f - Surge - 6) / 40f);
            if (f == Surge + 10) V?.MizuchiStomp(Kage.Pos.x + _side * .2f, Deck, .34f);
            if (f == Raise)
            {
                Camera(2.05f, Middle, pace: 1.2f);
            }
            if (f > Raise && f % 6 == 0) GameFeel.Shake(.03f + .04f * (_wind?.power ?? 1f));
            if (f == Loose - 10 && Live && FoeAt.y > .05f) Bind();       // a foe caught in the air is drawn down first
        }

        // =====================================================================================
        //  THE DRAGON
        // =====================================================================================
        void Coils(int f)
        {
            if (f == Loose + 4)
            {
                // off the drawn spear, which has come down by now: its point, or as much of the shaft as is on his side of the foe
                float along = 1f, size = Mathf.Clamp((Chest.y - FoeAt.y) / 1.05f, 1f, 1.4f), near = FoeAt.x * _side - MizuchiGreatDragon.Round * size - .15f;
                while (along > .2f && Weapon(along).x * _side > near) along -= .1f;
                Vector2 tip = Weapon(along);
                tip.y = Mathf.Clamp(tip.y, .35f, 1.2f);
                if (_wind != null) _wind.over = true;
                _dragon = new MizuchiGreatDragon(tip, FoeAt.x, Deck, _side, size, Bite - f, Wound - f, Top - f, Crash - f);
                V?.MizuchiLoose(Kage, _dragon, Deck);
                V?.MizuchiHit(tip, new Vector2(_side, -.15f).normalized, .7f, true, Deck);
                GameFeel.Shake(.22f);
                GameFeel.Kick(new Vector2(_side, 0f), .08f);
                Camera(2.35f, FoeAt.x - _side * .6f, pace: 3f);
                Sound("art_mizuchi_roar", SfxKind.Whoosh, .66f);
            }
            if (f == Bite)
            {
                Vector2 through = new(_side, .1f);
                V?.MizuchiFlash(Chest, through.normalized, .6f);
                V?.MizuchiHit(Chest, through.normalized, .6f, true, Deck);
                Blow(BiteDamage, hitstop: 6, shake: .34f);
                Lift(.22f, 9);
                Sound("art_mizuchi_bite", SfxKind.HitHeavy, .68f);
            }
            if (f == Bite + 9)
            {
                Lift(Lifted, Wound - f, ease: Ease.InOutQuad);
                Camera(2.75f, FoeAt.x - _side * .35f, 1.95f, 1.1f);
            }
            for (int i = 0; i < Tightens.Length; i++)
            {
                if (f != Tightens[i]) continue;
                float way = i % 2 == 0 ? 1f : -1f;
                V?.MizuchiHit(Chest + new Vector2(way * .1f, -.1f), new Vector2(way, .25f).normalized, .5f + .04f * i, false, Deck);
                Blow(CoilDamage, hitstop: 3, shake: .16f + .03f * i);
                if (Live && Foe.rig != null) Foe.rig.Flash(Look.hot, 0f, 34f);         // a glint of the water, and not white
                Sound("art_mizuchi_coil", SfxKind.Hit, .56f + .06f * i, .94f + .07f * i);
            }
        }

        // =====================================================================================
        //  THE DIVE
        // =====================================================================================
        void Dive(int f)
        {
            switch (f)
            {
                case Whirl:
                    Lift(Hangs, Top - Whirl);
                    Camera(3.05f, FoeAt.x - _side * .3f, 2.2f, 1.6f);
                    Sound("art_mizuchi_climb", SfxKind.Whoosh, .77f);
                    break;
                case Seize:
                    Lift(0f, Crash - Seize - 1, ease: Ease.Linear);                  // the head has it by the chest
                    Camera(2.95f, FoeAt.x - _side * .2f, 2f, 3f);
                    Sound("art_mizuchi_dive", SfxKind.SwordWhoosh, .65f);
                    break;
                case Crash:
                    TheCrash();
                    break;
                case Crash + 24:
                    Sound("art_mizuchi_drain", SfxKind.Whoosh, .68f);
                    _flood?.Leave(.8f);
                    Camera(2.2f, Killed ? Middle : Kage.Pos.x + _side * .8f, pace: .8f);
                    break;
            }
        }

        void TheCrash()
        {
            Vector2 at = new(FoeAt.x, Deck);
            GameFeel.ImpactFrame(Look.deep.WithA(.78f), 2f / 60f);
            V?.MizuchiCrash(Kage, at, Deck);
            _flood?.Crash(at.x);
            GameFeel.Kick(Vector2.down, .16f);
            Sound("art_mizuchi_crash", SfxKind.HitHeavy);
            Finish(CrashDamage, new Vector2(2.2f, 4.2f), hitstop: 10, slow: .3f, slowSeconds: .5f, shake: .78f, punch: .13f);
        }

        protected override void End(bool cut)
        {
            float gone = cut ? Gone : .25f;
            _flood?.Leave(gone);
            _dragon?.Leave();
            if (_wind != null) _wind.over = true;
            if (cut) V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The guard, the Skewer lifted and thrown down, the Vault's rising sweep that calls the dragon up, and the whirl and the slam of his spear finisher that call it down.</summary>
        void StandIns()
        {
            const string skewer = "spear.skewer", vault = "spear.vault", whirl = CombatLab.SpriteClips.FinisherSpearImpale, cleave = "spear.crescentCleave";
            StandIn(0, Raise, "IronGuard", 0f, 6.2f);
            StandIn(Raise, Loose - Raise, skewer, .3f, 4.6f);
            StandIn(Loose, 5, skewer, 4.7f, 5.6f);
            StandIn(Loose + 5, 15, skewer, 5.6f, 7.4f);
            StandIn(Loose + 20, 8, vault, .8f, 2.9f);
            StandIn(Loose + 28, 6, vault, 3f, 3.9f);
            StandIn(Loose + 34, Whirl - Loose - 34, vault, 3.9f, 6.2f);
            StandIn(Whirl, Seize - Whirl, whirl, 22.4f, 27.9f);
            StandIn(Seize, Crash - Seize, whirl, 28f, 29.8f);
            StandIn(Crash, 30, cleave, 6f, 7.8f);
            StandIn(Crash + 30, 34, cleave, 7.8f, 10.9f);
            StandIn(Crash + 64, Last - Crash - 64, "Idle", 0f, 1.6f);
        }
    }
}
