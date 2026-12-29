using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Hell Splitter</b> (鬼斬), Onikiri's rage art: 4.2 seconds, <i>iron and an oven under the deck</i>. An Epic weapon's art: no scene behind it, only a stage that goes dark.
    /// <list type="number">
    /// <item><b>The forge</b>: he sinks under the cleaver, its iron goes white, and the deck cracks under his boots in three jolts.</item>
    /// <item><b>The leap</b>: molten iron gathers round the lifted blade, a slab as long as two men.</item>
    /// <item><b>The split</b>: it comes down through the foe into the deck, breaks into slag, and the deck tears open both ways.</item>
    /// <item><b>Three pairs of columns</b> stand up along the tear, each further out, and catch whoever stands there.</item>
    /// <item><b>The wrench</b>: he tears the blade up out of the deck, and the largest comes up under the foe. HELL SPLIT.</item>
    /// </list>
    /// </summary>
    public sealed class HellSplitterArt : RageArt
    {
        // ---- the beats ----
        public const int Leap = 60, Gathers = 76, Falls = 93, Split = 104, Grip = 156, Burst = 168, Last = 252;
        /// <summary>The deck cracks under his boots on these, and the pairs of columns stand up on these.</summary>
        public static readonly int[] Jolts = { 12, 28, 44 }, Pairs = { 118, 130, 142 };

        // ---- the places ----
        /// <summary>How far ahead of his feet the foe stands as the slab comes down, and the height of the leap, metres.</summary>
        public const float Ahead = 1.15f, Height = 1.2f;
        /// <summary>How far from the split each pair stands, how high, and how far to either side one catches.</summary>
        public static readonly float[] Out = { 1.95f, 3.1f, 4.25f }, High = { 1.25f, 1.6f, 2f };
        public const float Catches = .75f, SplitCatches = 1.5f;

        // ---- the blows: 14 + 3 x 3 + 14; 6 and 5 on everybody else ----
        public const int SplitDamage = 14, HeatDamage = 3, BurstDamage = 14, SplitAround = 6, ColumnAround = 5;

        const float Gone = 8f / 60f, Deck = .02f;

        public override string WeaponId => "onikiri";
        public override string Name => "Hell Splitter";
        public override string Kanji => "鬼斬";
        public override string Word => "HELL SPLIT";
        public override int Total => Last;
        public override string Clip => "HellSplitter";

        HellHeat _forge;
        HellSlab _slab;
        readonly Vfx.OnikiriBout _bout = new();
        float _way = 1f, _x;            // the way he faces as he comes down, and where the deck splits

        protected override void Begin()
        {
            _way = Side;
            StandIns();
            _forge = V?.HellForge(Kage, Deck);
            Camera(1.75f, Kage.Pos.x + _way * .3f, pace: 1.4f);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Leap) Forge(f);
                else if (f < Split) Fly(f);
                else if (f < Burst) Tear(f);
                else TheBurst(f);
            }
            finally { V?.Making(null); }
        }

        static Vector2 OnDeck(float x) => new(x, Deck);

        // =====================================================================================
        //  THE FORGE
        // =====================================================================================
        void Forge(int f)
        {
            if (f == 6) Sound("art_onikiri_furnace", SfxKind.Whoosh, .73f);
            if (_forge != null) _forge.heat = Mathf.Clamp01((f - 6) / 48f);
            for (int i = 0; i < Jolts.Length; i++)
            {
                if (f != Jolts[i]) continue;
                if (i == 0) Scene(true);                        // HellSplitterTint
                Vector2 under = OnDeck(Kage.Pos.x);
                V?.OnikiriCracks(under, .55f + .42f * i, .14f + .08f * i, 1.7f - .2f * i, _way, i == 2 ? .22f : 0f);
                V?.OnikiriThud(under, .8f + .25f * i);
                V?.OnikiriShards(under + Vector2.up * .06f, 4 + 3 * i, .045f, new Vector2(0f, 1.6f), 1.3f, 1.4f + .5f * i, Deck, .5f, new Vector2(.45f, .02f), _bout, false);
                GameFeel.Shake(.10f + .05f * i);
                Sound("art_onikiri_jolt", SfxKind.Thud, .48f + .17f * i, 1.12f - .11f * i);
            }
            if (f == Jolts[1]) Camera(1.6f, Kage.Pos.x + _way * .25f, pace: .8f);
            if (f == Leap - 8 && Live && FoeAt.y > .05f) Bind();         // a foe caught in the air is drawn down first
        }

        // =====================================================================================
        //  THE LEAP
        // =====================================================================================
        void Fly(int f)
        {
            switch (f)
            {
                case Leap:
                    _way = Side;
                    float lands = FoeAt.x - _way * Ahead;
                    // no room on this side of a foe at the wall: over it, and down facing back
                    if (lands < StageLeft || lands > StageRight) { _way = -_way; lands = FoeAt.x - _way * Ahead; }
                    lands = Mathf.Clamp(lands, StageLeft, StageRight);
                    V?.OnikiriThud(OnDeck(Kage.Pos.x), 1.7f);
                    V?.OnikiriShards(OnDeck(Kage.Pos.x), 9, .06f, new Vector2(0f, 2.4f), 1.8f, 2f, Deck, .6f, new Vector2(.4f, .02f), _bout, false);
                    GameFeel.Shake(.2f);
                    Move(Mathf.Lerp(Kage.Pos.x, lands, .72f), Height, 22, ease: Ease.OutQuad);
                    _x = lands;
                    Camera(3.15f, (Kage.Pos.x + FoeAt.x) * .5f, 2.5f, 3.2f);
                    Sound("art_onikiri_leap", SfxKind.Thud, .85f);
                    break;
                case Gathers:
                    Face(_way);
                    _slab = V?.HellIron(Kage, Deck);
                    Sound("art_onikiri_molten", SfxKind.Whoosh, .69f);
                    break;
                case Falls:
                    Bind();
                    Face(_way);
                    Move(_x, 0f, Split - Falls - 1, ease: Ease.InQuad);
                    _slab?.Swing((Split - Falls) / 60f);
                    Camera(2.5f, FoeAt.x, pace: 3f);
                    Sound("art_onikiri_plunge", SfxKind.SwordWhoosh, .72f);
                    break;
            }
        }

        // =====================================================================================
        //  THE SPLIT
        // =====================================================================================
        void Tear(int f)
        {
            if (f == Split) TheSplit();
            if (f == Split + 2) _slab?.Shatter();
            if (f == Split + 2) Sound("art_onikiri_slag", SfxKind.Shatter, .76f);
            for (int i = 0; i < Pairs.Length; i++) if (f == Pairs[i]) Pair(i);
            if (f == Pairs[0] - 4) Camera(2.85f, _x, pace: 1.6f);
            if (f == Grip) Sound("art_onikiri_wrench", SfxKind.Grab, .73f);
            if (f == Grip) Camera(2.2f, FoeAt.x - _way * .3f, pace: 2.2f);
            if (f > Grip && f % 3 == 0) GameFeel.Shake(.05f);                   // the blade is stuck, and it gives
        }

        void TheSplit()
        {
            _x = FoeAt.x;
            if (_forge != null) _forge.heat = .55f;
            GameFeel.ImpactFrame(Look.deep.WithA(.78f), 2f / 60f);
            Blow(SplitDamage, hitstop: 9, shake: .6f, at: FoeAt + Vector2.up * .9f);
            BlowAround(_x, SplitCatches, SplitAround, new Vector2(1.4f, 0f), stun: 60);
            GameFeel.Kick(Vector2.down, .16f);
            GameFeel.Punch(.1f);
            V?.HellRift(_x, Deck, 4.6f, 2.3f, _way);
            V?.OnikiriThud(OnDeck(_x), 2.4f, real: true);
            V?.OnikiriShards(OnDeck(_x) + Vector2.up * .1f, 14, .075f, new Vector2(_way * .8f, 3.4f), 2.6f, 2.4f, Deck, .8f, new Vector2(.9f, .05f), _bout, false);
            Sound("art_onikiri_split", SfxKind.HitHeavy, .88f);
        }

        /// <summary>One of the pairs: both ways along the tear, and the heat of it goes through the foe that is stuck in its middle.</summary>
        void Pair(int i)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = _x + side * Out[i];
                if (x < StageLeft - .4f || x > StageRight + .4f) continue;
                V?.HellColumn(Kage, OnDeck(x), High[i], .50f + .07f * i, .42f + .05f * i, behind: true, real: false);
                V?.OnikiriTusk(OnDeck(x + side * .34f), High[i] * .72f, .15f, side * .5f, 3f / 60f, false, _bout);
                BlowAround(x, Catches, ColumnAround, new Vector2(0f, 2f), stun: 50);
            }
            Blow(HeatDamage, hitstop: 3, shake: .24f + .05f * i, at: FoeAt + Vector2.up * .4f);
            if (Live && Foe.rig != null) Foe.rig.Flash(Look.col, 0f, 26f);          // lit from below, and not white
            V?.OnikiriShards(OnDeck(_x), 5, .05f, new Vector2(0f, 2.2f), 1.2f, 1.6f, Deck, .5f, new Vector2(.3f, .02f), _bout, false);
            Sound("art_onikiri_columns", SfxKind.Thud, .57f + .13f * i, 1.14f - .12f * i);
        }

        // =====================================================================================
        //  THE BURST
        // =====================================================================================
        void TheBurst(int f)
        {
            if (f == Burst)
            {
                Vector2 foot = OnDeck(_x);
                if (_forge != null) _forge.heat = 1f;
                GameFeel.ImpactFrame(Look.deep.WithA(.76f), 2f / 60f);
                Camera(3f, _x, 2.05f, 6f);
                V?.OnikiriCracks(foot, 2.1f, .75f, 1.5f, _way, .5f);
                V?.HellColumn(Kage, foot, 3.5f, 1.2f, .92f, behind: true, real: true);
                V?.OnikiriTusk(foot + new Vector2(-.78f, 0f), 1.9f, .24f, -.42f, 3f / 60f, true, _bout, true);
                V?.OnikiriTusk(foot + new Vector2(.86f, 0f), 2.2f, .26f, .40f, 7f / 60f, true, _bout, true);
                Sound("art_onikiri_burst", SfxKind.HitHeavy);
                Finish(BurstDamage, new Vector2(1.5f, 7.4f), hitstop: 10, slow: .3f, slowSeconds: .5f, shake: .8f, punch: .13f);
                BlowAround(_x, SplitCatches, SplitAround, new Vector2(1.6f, 4f), launch: true);
            }
            if (_forge != null && f > Burst) _forge.heat = Mathf.Clamp01(1f - (f - Burst - 10) / 44f);
            if (f == Burst + 34) Sound("art_onikiri_crust", SfxKind.Shatter, .75f);
            if (f == Burst + 34) Camera(2.2f, Killed ? Middle : Kage.Pos.x + _way * .6f, pace: .8f);
        }

        protected override void End(bool cut)
        {
            if (_forge != null) _forge.over = true;
            if (!cut) return;
            _bout.cut = true;
            _slab?.Leave();
            V?.LetGo(this, Gone);
        }

        // =====================================================================================
        //  UNTIL THE CLIP IS THERE
        // =====================================================================================
        /// <summary>The crouch, the Plunging Cleave whole, and the backhand hack, which begins as low as the plunge ends and tears the blade up.</summary>
        void StandIns()
        {
            const string plunge = "cleaver.airPlunge", hack = "cleaver.hack2";
            StandIn(0, 6, "Idle", 0f, 1.2f);
            StandIn(6, Leap - 6, "Crouch", 0f, 4.9f);
            StandIn(Leap, 5, "Jump", 0f, 1.2f);
            StandIn(Leap + 5, Gathers - Leap - 5, plunge, 0f, 1.6f);
            StandIn(Gathers, Falls - Gathers, plunge, 1.6f, 2.5f);
            StandIn(Falls, Split - Falls, plunge, 2.5f, 4f);
            StandIn(Split, Grip - Split, plunge, 4f, 7.2f);
            StandIn(Grip, Burst - Grip, hack, 1.9f, 2.9f);
            StandIn(Burst, 26, hack, 3f, 5.4f);
            StandIn(Burst + 26, 38, hack, 5.4f, 7.9f);
            StandIn(Burst + 64, Last - Burst - 64, "Idle", 0f, 1.8f);
        }
    }
}
