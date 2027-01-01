using UnityEngine;

namespace Kage
{
    /// <summary>
    /// <b>Sovereign Eclipse: Ten Thousand Echoes</b> (父・日蝕), Takashi's rage art, with Kage in it. A boss's: <see cref="RageArt.Kage"/> is here whoever casts it, Takashi, and the <see cref="RageArt.Foe"/> is
    /// his son. How it is caught is TakashiAbilities.RageArt.cs.
    /// <list type="number">
    /// <item><b>The war hero.</b> A throat in his hand, the elbow, two knees, the uppercut, and the hurricane kick that leaves Kage three metres up.</item>
    /// <item><b>Ten thousand echoes.</b> He is gone. Six of him in gold cut at Kage where he hangs, out of the sword forms of the stance he is in, and each blow carves a sixth of a covered sun and of a seal of
    /// waves into the night behind.</item>
    /// <item><b>The click.</b> He comes down with his back to his son and puts the sword away, slowly. Eighteen frames of nothing. Then the scabbard shuts, and the seal goes off as a pillar. ECLIPSE.</item>
    /// </list>
    /// The damage is a share of Kage's whole health, whatever he wears: 43 % in all. It may kill, and then only with the last blow, as every art does.
    /// </summary>
    public sealed class TakashiRageArt : RageArt
    {
        public const string ArtId = "takashi.sovereignEclipse";

        // ---- the beats ----
        public const int Throat = 4, Elbow = 16, KneeOne = 30, KneeTwo = 42, Uppercut = 54, Kick = 66, Down = 82, Gone = 88, Returns = 186, Lands = 200, Sheathes = 206, Hush = 248, Click = 266, Whole = 300;
        /// <summary>The six echoes, and how each cut goes through Kage, in degrees as seen with Kage on Takashi's right.</summary>
        public static readonly int[] Echoes = { 98, 112, 126, 139, 151, 162 };
        static readonly float[] Cuts = { 28f, 152f, 82f, -24f, 118f, 4f };
        /// <summary>Where each of them stands: metres from Kage along the deck (a minus: before him), and how far under his breast its feet are.</summary>
        static readonly (float x, float y)[] Places = { (-1.75f, 1.35f), (1.70f, 1.10f), (-1.15f, 2.15f), (1.85f, 1.75f), (-1.70f, .75f), (1.15f, .35f) };

        // ---- the blows, in thousandths of Kage's whole health: 30 + 25 + 25 + 40 + 40, 6 x 22, 138 = 430 ----
        public const int ElbowShare = 30, KneeShare = 25, UppercutShare = 40, KickShare = 40, EchoShare = 22, ClickShare = 138;
        public static int WholeShare => ElbowShare + 2 * KneeShare + UppercutShare + KickShare + 6 * EchoShare + ClickShare;

        // ---- the places ----
        /// <summary>Metres between the two for a hand, a knee, a leg. How high Kage hangs, and how near an end of the stage all this may be.</summary>
        const float Gap = .74f, Hang = 1.55f, Room = 2.1f, PastHim = 1.45f;
        /// <summary>The middle of the covered sun over the deck, as the scene has it: Kage's breast hangs there.</summary>
        internal const float SunUp = 2.55f;

        public override string WeaponId => ArtId;
        public override string Name => "Sovereign Eclipse: Ten Thousand Echoes";
        public override string Kanji => "父・日蝕";
        public override string Word => "ECLIPSE";
        /// <summary>No clip has the whole of it: <see cref="StandIns"/> puts it together out of what each stance has.</summary>
        public override string Clip => ArtId;
        public override int Total => Whole;
        public override bool OwnTitles => true;
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;
        protected override WeaponLook Look => Colours;
        static readonly WeaponLook Colours = new("#FFB82E", "#FFF6CC", "#050408");

        /// <summary>Later than the blow (<see cref="WordAt"/>): the word lies over the middle of the picture, and the pillar has to be seen first.</summary>
        protected override void SayWord(Hud hud) { }
        const int WordAt = Click + 11;
        internal override int Weigh(Fighter by, Fighter foe, int dmg) => Mathf.Max(1, Mathf.RoundToInt(foe.maxHealth * dmg / 1000f));

        /// <summary>How many sixths of the seal are carved.</summary>
        internal float Carved { get; private set; }
        /// <summary>Where it is, in the world.</summary>
        internal new float Middle { get; private set; }

        float _side = 1f;
        bool _domain;

        protected override void Begin()
        {
            _side = Side;
            Face(_side);
            _domain = TakashiAbilities.PhaseOf(Kage) == TakashiAbilities.InfiniteSilence;
            float lo = StageLeft + Room, hi = StageRight - Room;
            Middle = lo > hi ? (StageLeft + StageRight) * .5f : Mathf.Clamp(FoeAt.x, lo, hi);
            StandIns();
            Camera(1.75f, Kage.Pos.x + _side * .4f, pace: 2.4f);
        }

        protected override void Frame(int f)
        {
            V?.Making(this);
            try
            {
                if (f < Gone) TheWarHero(f);
                else if (f < Returns) TenThousandEchoes(f);
                else TheLastClick(f);
            }
            finally { V?.Making(null); }
        }

        // =====================================================================================
        //  THE WAR HERO
        // =====================================================================================
        void TheWarHero(int f)
        {
            switch (f)
            {
                case 1:
                    Lift(.14f, 8, Middle);
                    Move(Middle - _side * Gap, 0f, 7, ease: Ease.OutQuad);
                    break;
                case Throat:
                    Sound("boss_takashi_rage_grip", SfxKind.Grab);
                    V?.TakashiImpact(Chest + Vector2.up * .35f, new Vector2(_side, .2f), .5f);
                    GameFeel.Shake(.16f);
                    break;
                case Elbow: Hand(ElbowShare, new Vector2(_side, .25f), .8f, 4, "boss_takashi_rage_blow"); break;
                case KneeOne: Hand(KneeShare, new Vector2(_side * .5f, .9f), .75f, 4, "boss_takashi_rage_blow"); Lift(.24f, 6, ease: Ease.OutQuad); break;
                case KneeTwo: Hand(KneeShare, new Vector2(_side * .5f, .9f), .85f, 5, "boss_takashi_rage_blow"); Lift(.30f, 6, ease: Ease.OutQuad); break;
                case Uppercut:
                    Hand(UppercutShare, Vector2.up, 1.15f, 8, "boss_takashi_rage_upper");
                    Lift(1.35f, Kick - Uppercut, ease: Ease.OutQuad);
                    Camera(2.6f, Middle, pace: 3f);
                    break;
                case Uppercut + 5: Move(Middle - _side * (Gap + .18f), 1.2f, Kick - Uppercut - 6, ease: Ease.OutQuad); break;
                case Kick:
                    Hand(KickShare, new Vector2(_side * .4f, 1f), 1.35f, 9, "boss_takashi_rage_kick");
                    V?.TakashiCrescent(Kage, new Vector2(.15f, 1.15f), 1.05f, 190f, 380f, .28f, .26f);
                    Lift(SunUp - 1.05f, 22, Middle, Ease.OutQuad);
                    Camera(3.2f, Middle, SunUp - .25f, 2.6f);
                    Kage.Guarded(() => Screen?.NegativeFrames(2));
                    break;
                case Kick + 7: Move(Middle - _side * (Gap + .45f), 0f, Down - Kick - 8, ease: Ease.InQuad); break;
                case Down: V?.TakashiDeckRing(Kage, Kage.Pos.x, 1.4f, .35f); break;
            }
        }

        void Hand(int share, Vector2 way, float size, int stop, string key)
        {
            if (!Blow(share, stop, .14f + .18f * size)) return;
            V?.TakashiImpact(Chest, way, size);
            GameFeel.Kick(way, .05f + .05f * size);
            Sound(key, SfxKind.HitHeavy, .7f + .2f * size);
        }

        // =====================================================================================
        //  TEN THOUSAND ECHOES
        // =====================================================================================
        void TenThousandEchoes(int f)
        {
            if (f == Gone)
            {
                V?.TakashiGone(Kage, float.NaN, 0f);
                Hide(true);
                Sound("boss_takashi_rage_gone", SfxKind.Whoosh);
            }
            for (int i = 0; i < Echoes.Length; i++) if (f == Echoes[i]) Echo(i);
            if (f == Echoes[^1] + 14) Sound("boss_takashi_rage_seal", SfxKind.Gong, .9f);
        }

        void Echo(int i)
        {
            var (x, y) = Places[i];
            Vector2 at = Chest, feet = new(at.x + _side * x, Mathf.Max(Kage.Floor + .02f, at.y - y));
            // two forms of the stance he is in, each blow of them in turn
            string cuts = _domain ? TakashiAbilities.SolarCuts : TakashiAbilities.MasterCut, turns = _domain ? TakashiAbilities.SolarCleave : TakashiAbilities.EclipseCleave;
            V?.TakashiEcho(Kage, i % 2 == 0 ? cuts : turns, i / 2, feet, x < 0f ? _side : -_side, .48f);
            Blow(EchoShare, 3, .20f + .03f * i);
            float angle = _side > 0f ? Cuts[i] : 180f - Cuts[i];
            V?.TakashiCarves(at, angle, i);
            Carved = i + 1;
            GameFeel.Kick(KMath.Dir(angle), .06f + .012f * i);
            // it throws him a little, and he hangs on
            Lift(SunUp - 1.05f + (i % 2 == 0 ? .10f : -.06f), 8, Middle + _side * (i % 2 == 0 ? .12f : -.10f), Ease.OutQuad);
            Camera(3.15f + .06f * i, Middle, SunUp - .30f, 2f);
            Sound("boss_takashi_rage_echo", SfxKind.Slash, .8f + .03f * i, 1f + .05f * i);
        }

        // =====================================================================================
        //  THE CLICK
        // =====================================================================================
        void TheLastClick(int f)
        {
            if (f >= Hush - 20 && f < Click) Kage.CombatAudio?.Hush(f >= Hush ? .35f : .8f, .02f);
            switch (f)
            {
                case Returns:
                    // past his son, and not looking back
                    Place(Middle + _side * PastHim, 2.0f, _side);
                    Hide(false);
                    Move(Middle + _side * PastHim, 0f, Lands - Returns, ease: Ease.InQuad);
                    Lift(Hang - .55f, 40, Middle, Ease.InOutQuad);
                    Camera(2.95f, Middle + _side * .45f, 2.0f, 1.6f);
                    break;
                case Lands:
                    V?.TakashiDeckRing(Kage, Kage.Pos.x, 1.5f, .5f);
                    Sound("boss_takashi_rage_land", SfxKind.Land);
                    GameFeel.Shake(.12f);
                    break;
                case Sheathes:
                    Sound("boss_takashi_rage_sheathe", SfxKind.Clang, .8f);
                    Camera(2.55f, Middle + _side * .75f, 1.75f, .7f);
                    break;
                case Hush: GameFeel.trauma = 0f; break;
                case Click: TheFinisher(); break;
                case WordAt: Kage.Guarded(() => Screen?.TakashiRageWord(Word)); break;
                case Click + 20: Camera(2.9f, Middle + _side * .5f, pace: 1f); break;
            }
        }

        void TheFinisher()
        {
            Vector2 at = Chest;
            Sound("boss_takashi_rage_click", SfxKind.Clang);
            Sound("boss_takashi_rage_pillar", SfxKind.Ultimate);
            V?.TakashiClicks(Kage, at, Cuts);
            V?.TakashiPillar(Kage, at.x);
            GameFeel.ImpactFrame(Look.deep.WithA(.8f), 2f / 60f);
            GameFeel.Kick(Vector2.up, .18f);
            Camera(3.5f, Middle + _side * .2f, pace: 6f);
            Finish(ClickShare, new Vector2(2.4f, 5.6f), at, hitstop: 13, slow: .3f, slowSeconds: .5f, shake: .9f, punch: .16f);
            Kage.Guarded(() => Screen?.NegativeFrames(3));
        }

        protected override void End(bool cut)
        {
            if (cut) V?.LetGo(this, 8f / 60f);
        }

        // =====================================================================================
        //  WHAT SHOWS HIM
        // =====================================================================================
        /// <summary>An exposure is two frames of a move. The war hero is a clip of its own; the sword is put away in Zanshin, or in the last phase in The Last Click, up to its click.</summary>
        void StandIns()
        {
            StandIn(0, Gone, TakashiAbilities.RageLaunch, 0f, Gone * .5f);
            string home = _domain ? TakashiAbilities.LastClick : TakashiAbilities.Zanshin;
            float shuts = (_domain ? 42f : 40f) * .5f;
            StandIn(Returns, Sheathes - Returns, home, 0f, 1f);
            StandIn(Sheathes, Hush - Sheathes, home, 1f, shuts - 1.2f);
            StandIn(Hush, Click - Hush, home, shuts - 1.2f, shuts - 1.1f);
            StandIn(Click, 6, home, shuts, shuts + 2f);
            StandIn(Click + 6, Whole - Click - 6, home, shuts + 2f, shuts + 2.9f);
        }
    }
}
