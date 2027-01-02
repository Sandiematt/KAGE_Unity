using System;
using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Chorus of Hollows: once in a fight, at 15 % of his health (<see cref="PhaseDef.lastStand"/>). The arena goes dark, and the three who have left something in him come one after the other, and then he:
    /// <list type="number">
    /// <item>Raikon's bolt, where Kage stood when it was marked: it is left.</item>
    /// <item>Akari's three shards: each is parried, guarded, or not there for.</item>
    /// <item>Takashi's cut, and the one that hangs after it: both can be parried.</item>
    /// <item><see cref="Clash"/>: he himself, from over the deck. Parried, the mask breaks and he kneels for <see cref="KneelsFor"/> frames (<see cref="MaskFalls"/>). Not parried, he goes on fighting.</item>
    /// </list>
    /// All of it is in true time, nothing touches him from the first frame to the end of the clash, and a parry of what comes before the clash ends nothing (<see cref="InChorus"/>). What keeps a great blow from
    /// taking his last health before it, and what it leaves behind, is in <see cref="RemSingularity"/>. The bolt, the shards and the cut are the scars of the second phase (RemAbilities.Siphon.cs).
    /// </summary>
    public static partial class RemAbilities
    {
        /// <summary>The mask is broken and he is on one knee. It has no drawing of its own: it is shown by his clip Kneel (SpriteBridge).</summary>
        public const string MaskFalls = "rem.p3.maskFalls";

        static MoveDef _clash, _maskFalls;
        public static MoveDef ClashMove => _clash;
        public static MoveDef MaskFallsMove => _maskFalls;

        /// <summary>He kneels from this frame of <see cref="MaskFalls"/> on, and for so many.</summary>
        public const int KneelsFrom = 8, KneelsFor = 90;
        /// <summary>The last frame of the clash on which it strikes: from the next on he can be struck.</summary>
        internal const int ClashTo = 41;
        static readonly int[] ChorusShards = { 84, 96, 106 };
        const int ChorusBolt = 20, ChorusRise = 72, ChorusEcho = 144;

        /// <summary>He is in the three borrowed blows. Nothing he is parried in ends them.</summary>
        public static bool InChorus(Fighter f) => f != null && f.health > 0f && f.IsAttacking && f.move != null && f.move == ChorusMove;
        /// <summary>His mask is broken, and he kneels.</summary>
        public static bool InMaskFalls(Fighter f) => f != null && f.IsAttacking && f.move != null && f.move == _maskFalls;

        static MoveDef Borrows()
        {
            var m = new MoveDef(Chorus, "Chorus of Hollows", 176).TrueTime()
                // Raikon's: the sword up, and the sky
                .Key(12, One(Tall(), .10f, 1.00f, 60f, .30f, 1.10f), Ease.InOutQuad).Key(24, One(Tall().Chest(13f), .06f, 1.44f, 90f, .36f, 1.68f), Ease.OutQuad).Key(48, One(Tall().Chest(13f), .05f, 1.45f, 91f, .36f, 1.69f))
                .Key(54, One(Deep(), .30f, .84f, -24f, .34f, .70f), Ease.OutExpo).Key(64, One(Deep(), .28f, .84f, -24f, .32f, .72f))
                // Akari's: one hand, three times
                .Key(74, One(Tall(), -.16f, 1.00f, -60f, .24f, 1.50f), Ease.InOutQuad).Key(81, One(Tall().Chest(13f), -.18f, 1.00f, -60f, -.10f, 1.40f)).Key(84, One(Driven(), -.22f, 1.00f, -58f, .62f, 1.30f), Ease.OutExpo)
                .Key(92, One(Coiled(), -.20f, 1.00f, -58f, -.06f, 1.20f), Ease.InOutQuad).Key(96, One(Driven(), -.22f, 1.00f, -58f, .64f, 1.16f), Ease.OutExpo).Key(103, One(Coiled(), -.20f, 1.00f, -58f, .02f, 1.10f), Ease.InOutQuad)
                .Key(106, One(Driven(), -.26f, 1.02f, -58f, .66f, 1.04f), Ease.OutExpo).Key(114, One(Driven(), -.24f, 1.02f, -58f, .60f, 1.02f))
                // Takashi's: home in his fist, still, and out of it
                .Key(124, One(Deep(), -.10f, .92f, 190f, .00f, .92f), Ease.InOutQuad).Key(136, One(Deep(), -.13f, .92f, 192f, -.02f, .92f))
                .Key(140, Point(Driven(), 1.90f, 1.50f, 12f), Ease.OutExpo).Key(147, Point(Driven().Chest(-4f), 1.74f, 1.66f, 24f)).Key(160, One(Wide(), .16f, 1.06f, 176f, .12f, .94f), Ease.InOutQuad).Key(170, One(Coiled(), .02f, 1.06f, 100f, .06f, 1.00f), Ease.InOutQuad)
                .Key(176, One(Coiled(), .00f, 1.20f, 96f, .04f, 1.12f))
                .Invuln(0, 176).NoPush(0, 30)
                .Cut(140, 144, HitLevel.High, 9, 1.90f, 1.50f, sweep: -35f, last: false, posture: 1.2f, stun: 18)
                .Travel(130, 140, .45f)
                .Step(0, f => RemSingularity.Of(f)?.ChorusBegins()).Step(66, TurnsToHim).Step(82, TurnsToHim).Step(120, TurnsToHim).Step(129, TurnsToHim)
                .HazardOnTarget(ChorusBolt, Bolt).HazardAlso(ChorusEcho, Hanging, 1.15f)
                .Mark(4, RemCues.FinaleStart).Mark(ChorusRise, RemCues.ShardsRise).Mark(ChorusShards[0] - 10, RemCues.SteelGlint).Mark(124, RemCues.EchoClick)
                .Shines(140, 144).Gust(54, new Vector2(0f, 8f), .3f).Gust(140, new Vector2(10f, 2f), .18f).Sword();
            for (int i = 0; i < ChorusShards.Length; i++)
            {
                int number = i;
                m.Step(ChorusShards[i], f => SendsShard(f, number));
            }
            return m;
        }

        /// <summary>
        /// His own: off the deck with both hands on the sword, and down on Kage. He comes to where Kage is, as far as that is, and no further than a sword's length before him: whoever has got away from the other
        /// three is not to miss the one that can be answered.
        /// </summary>
        static MoveDef Dives()
        {
            var m = new MoveDef(Clash, "Chorus of Hollows", 64).TrueTime()
                .Key(8, One(Deep(), -.06f, 1.14f, 128f, -.10f, 1.06f), Ease.OutQuad).Key(13, One(Deep().Hip(.02f, -.44f, -6f), -.10f, 1.12f, 132f, -.14f, 1.04f))
                .Key(22, One(Afloat().Chest(15f), -.02f, 1.78f, 118f, -.06f, 1.68f), Ease.OutQuad).Key(30, One(Afloat().Chest(17f), -.06f, 1.80f, 122f, -.10f, 1.70f))
                .Key(36, Point(Driven(), 1.50f, 1.50f, 18f, .32f, 1.20f), Ease.InCubic).Key(41, Point(Deep(), 1.70f, .60f, -18f, .34f, .80f), Ease.Linear).Key(54, Point(Deep(), 1.66f, .58f, -19f, .34f, .78f)).Key(64, Hovering(), Ease.InOutQuad)
                .Invuln(0, ClashTo).NoPush(0, ClashTo).Floats((14, 0f), (26, 2.1f), (34, 0f))
                .Cut(36, 41, HitLevel.Overhead, 14, 1.70f, .60f, sweep: 80f, down: true, posture: 1.6f, push: 2.8f, inside: .05f, radius: .15f)
                .Step(0, TurnsToHim).Step(13, TurnsToHim).Mark(14, RemCues.ClashLeaps).Mark(36, RemCues.ClashLands).Shines(36, 41).Fx(36, 36, FxKind.Dust).Gust(14, new Vector2(4f, 9f), .2f).Gust(36, new Vector2(4f, -12f), .24f).Sword();
            for (int k = 14; k < 34; k++)
            {
                int left = 34 - k;
                m.Step(k, f => Reaches(f, 1.35f, left, 13f));
            }
            return m.Step(34, f => { if (f.rb != null) f.rb.linearVelocity = new Vector2(0f, f.rb.linearVelocity.y); });
        }

        /// <summary>He will be <paramref name="metres"/> before Kage in so many frames, if that can be done at <paramref name="most"/> metres a second.</summary>
        static void Reaches(Fighter f, float metres, int frames, float most)
        {
            if (f.opponent == null || f.rb == null) return;
            float dx = f.opponent.Pos.x - f.Pos.x, goes = Mathf.Max(0f, dx * f.facing - metres);
            f.rb.linearVelocity = new Vector2(f.facing * Mathf.Min(most, goes / Mathf.Max(1, frames) * 60f), f.rb.linearVelocity.y);
        }

        static MoveDef Kneels() => new MoveDef(MaskFalls, "The Mask Breaks", KneelsFrom + KneelsFor + 12).TrueTime()
            .Key(4, One(Leaning(), -.24f, 1.26f, 130f, -.26f, 1.20f), Ease.OutExpo).Key(KneelsFrom, One(P().Hip(.02f, -.44f, -4f).Chest(-16f).Head(-6f).FootN(.34f, .13f).FootF(-.36f, .10f, -60f), .30f, .86f, -84f, .16f, .52f), Ease.InQuad)
            .Key(KneelsFrom + KneelsFor, One(P().Hip(.02f, -.46f, -4f).Chest(-22f).Head(6f).FootN(.34f, .13f).FootF(-.36f, .10f, -60f), .30f, .84f, -84f, .14f, .48f)).Key(KneelsFrom + KneelsFor + 12, Hovering(), Ease.InOutQuad)
            .Unflinching(KneelsFrom + KneelsFor).NoPush(0, KneelsFrom).Fx(KneelsFrom, KneelsFrom, FxKind.Dust).Sword();

        static partial void RegisterFinale()
        {
            _maskFalls = GonryuCues.Beats(Kneels(), 2);
            _clash = GonryuCues.Beats(Dives(), 33);
            ChorusMove = GonryuCues.Beats(Borrows(), 12).ThenAgainst(_clash);
        }
    }

    public sealed partial class RemSingularity
    {
        /// <summary>How far he is with the Chorus. It goes one way only, and back to <see cref="Waits"/> with a new round.</summary>
        enum Finale { Waits, Sings, Clashes, Over }
        Finale _finale;
        bool _answered;

        /// <summary>The Chorus has come and is over, however the clash went.</summary>
        public bool ChorusOver => _finale == Finale.Over;
        /// <summary>The clash was turned aside, and the face of the pictures is free for the rest of the fight.</summary>
        public bool MaskBroken { get; private set; }

        internal void ChorusBegins()
        {
            _finale = Finale.Sings;
            RemMemory.Clear(_f);
            _f.EasePosture(_f.PostureMax);          // three shards turned aside must not break his guard, and with it the Chorus
            RemAbilities.TurnsToHim(_f);
        }

        /// <summary>
        /// Until the clash is over he keeps a little less than the health it begins at, whatever Kage strikes him with and in whichever phase: so no great blow goes past it. Once it has begun it goes to its end. If
        /// something has thrown him out of the three (nothing should), what is left of it is the clash.
        /// </summary>
        void TickFinale()
        {
            float floor = _f.maxHealth * RemAbilities.ChorusAt - .5f;
            switch (_finale)
            {
                case Finale.Waits:
                    HoldsHealth(floor);
                    break;
                case Finale.Sings:
                    HoldsHealth(floor);
                    if (RemAbilities.InChorus(_f)) break;
                    if (Plays(RemAbilities.ClashMove)) _finale = Finale.Clashes;
                    else if (_f.ForcedMove == null && _f.opponent != null && _f.opponent.state is not (FState.KO or FState.Victory)) _f.QueueForcedMove(RemAbilities.ClashMove);
                    break;
                case Finale.Clashes:
                    if (_answered) { Breaks(); break; }
                    if (Plays(RemAbilities.ClashMove) && _f.moveFrame <= RemAbilities.ClashTo) { HoldsHealth(floor); break; }
                    _finale = Finale.Over;
                    LetsGo();
                    if (_f.PresentsCombat) EffectCues.Play(RemCues.FinaleEnd, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
                    break;
            }
        }

        float _held;
        void HoldsHealth(float floor)
        {
            if (_f.healthFloor >= floor) return;
            _f.healthFloor = _held = floor;
        }
        /// <summary>His last health can be taken again. A floor somebody else has set stays.</summary>
        void LetsGo()
        {
            if (_held > 0f && Mathf.Approximately(_f.healthFloor, _held)) _f.healthFloor = 0f;
            _held = 0f;
        }

        /// <summary>The parry of the clash, in the late tick of the frame it was made on, when everything the parry itself does is done: he is before Kage and on one knee.</summary>
        void Breaks()
        {
            _answered = false;
            _finale = Finale.Over;
            LetsGo();
            MaskBroken = true;
            RemMemory.Clear(_f);
            var k = _f.opponent;
            if (k != null)
            {
                // where a sword reaches him, on the side he is on, or with a wall there on the other
                float dx = _f.Pos.x - k.Pos.x, side = Mathf.Abs(dx) > .05f ? Mathf.Sign(dx) : -_f.facing, x = Mathf.Abs(dx) < 1.1f ? k.Pos.x + side * 1.25f : _f.Pos.x;
                if (Mathf.Abs(RemAbilities.Standing(_f, x) - k.Pos.x) < .8f) x = k.Pos.x - side * 1.25f;
                _f.Warp(new Vector2(RemAbilities.Standing(_f, x), _f.Floor + .02f), k.Pos.x);
            }
            _f.StartMove(RemAbilities.MaskFallsMove);
            if (_f.PresentsCombat) EffectCues.Play(RemCues.MaskCrack, _f.Pos + Vector2.up * 1.6f, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
            GameFeel.Hitstop(14);
        }
    }
}
