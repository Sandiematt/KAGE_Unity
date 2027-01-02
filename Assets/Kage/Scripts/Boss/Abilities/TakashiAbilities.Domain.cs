using System.Collections.Generic;
using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// Infinite Silence, his last phase. The giant falls in on him, he folds his hands, and the Fortress breaks like glass (<see cref="DomainExpansion"/>). From then on he does nothing in a hurry, and then
    /// he is there. What belongs to this phase alone are the hanging lines (<see cref="TakashiVoid"/>): hairlines of gold that stand in the air for a third of a second and tear open. Everybody can see where
    /// and when.
    /// </summary>
    public static partial class TakashiAbilities
    {
        // A guarded blow costs Kage its damage times what the phase deals times the window's posture. A whole string held on guard, or one of the heaviest blows, takes most of a fresh bar of 60:
        // he may guard anything once, and has to answer after it.

        // ---------------------------------------------------------------- the body in this phase
        /// <summary>Both palms before his breast.</summary>
        static Pose Praying() => Hands(Tall().Head(-9f), .22f, 1.16f, .24f, 1.18f);
        /// <summary>Off the deck, and nothing in him that works to stay there.</summary>
        static Pose Afloat() => P().Hip(0f, 0f, 2f).Chest(6f).Head(-8f).LegF(18f, -26f, -30f).LegN(-4f, -12f, -38f);
        /// <summary>One hand out, at Kage. The sword hangs in the other.</summary>
        static Pose Pointing(Pose p) => One(p, -.16f, .84f, -64f, .78f, 1.30f);
        static Pose OnOneKnee() => P().Hip(.02f, -.46f, -4f).Chest(-14f).Head(-4f).FootN(.38f, .13f).FootF(-.38f, .10f, -60f);

        // ---------------------------------------------------------------- off the deck
        /// <summary>His feet follow these heights over the deck, in metres at these frames of the move, and gravity waits. Whatever ends the move lets him fall.</summary>
        static MoveDef Borne(this MoveDef m, params (int frame, float up)[] way)
        {
            int from = way[0].frame, to = way[^1].frame;
            m.Hang(from, to);
            for (int k = from; k <= to; k++) m.Step(k, f => FliesAt(f, HeightOf(way, f.MoveTime)));
            return m;
        }

        /// <summary>Fastest off the deck, slowest at the top, and faster and faster down.</summary>
        static float HeightOf((int frame, float up)[] way, float t)
        {
            for (int i = 1; i < way.Length; i++)
            {
                if (t > way[i].frame) continue;
                float u = Mathf.InverseLerp(way[i - 1].frame, way[i].frame, t), a = way[i - 1].up, b = way[i].up;
                return Mathf.Lerp(a, b, b > a ? 1f - (1f - u) * (1f - u) : u * u);
            }
            return way[^1].up;
        }

        /// <summary>The speed that has him at this height by the end of the step.</summary>
        internal static void FliesAt(Fighter f, float up)
        {
            if (f.rb != null) f.rb.linearVelocity = new Vector2(f.rb.linearVelocity.x, (f.Floor + up - f.rb.position.y) / Time.fixedDeltaTime);
        }

        /// <summary>A step that does not run past Kage: he stops this far before him.</summary>
        static MoveDef StopsAt(this MoveDef m, int from, int to, float metres)
        {
            for (int k = from; k <= to; k++)
                m.Step(k, f =>
                {
                    if (f.opponent == null || f.rb == null) return;
                    float ahead = (f.opponent.Pos.x - f.Pos.x) * f.facing;
                    if (ahead > 0f && ahead < metres) f.rb.linearVelocity = new Vector2(0f, f.rb.linearVelocity.y);
                });
            return m;
        }

        static void FacesHim(Fighter f)
        {
            if (f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) > .05f) f.SetFacing(f.opponent.Pos.x - f.Pos.x, true);
        }

        /// <summary>Kage is put back, gently and unhurt, until he is this far off. With a wall at his back it is Takashi who gives way.</summary>
        static void HoldsOff(Fighter f, float metres, float speed)
        {
            var k = f.opponent;
            if (k == null || k.rb == null || f.rb == null || k.state is FState.KO or FState.Thrown or FState.Ultimate or FState.Intro or FState.Victory) return;
            float dx = k.Pos.x - f.Pos.x, side = Mathf.Abs(dx) > .01f ? Mathf.Sign(dx) : f.facing, lacks = metres - Mathf.Abs(dx);
            if (lacks <= 0f) return;
            float step = Mathf.Min(lacks, speed * Time.fixedDeltaTime), x = Mathf.Clamp(k.Pos.x + side * step, f.StageLeft, f.StageRight), left = step - Mathf.Abs(x - k.Pos.x);
            k.rb.position = new Vector2(x, k.rb.position.y);
            if (left > 1e-4f) f.rb.position = new Vector2(Mathf.Clamp(f.rb.position.x - side * left, f.StageLeft, f.StageRight), f.rb.position.y);
        }

        // ================================================================ the entry
        /// <summary>The seal, the sky, and where he stands again.</summary>
        internal const int SealAt = 36, SealTo = 78, SkyBreaks = 79, StandsAt = 138;

        /// <summary>
        /// Domain Expansion: Infinite Silence. The giant falls in on him, his palms meet, and the bell is the only thing that is heard. Then he leaves the deck and the sky breaks. Nothing hurts him in it and
        /// nothing hurts Kage.
        /// </summary>
        static MoveDef Expands()
        {
            var m = new MoveDef(DomainExpansion, "Domain Expansion: Infinite Silence", 150).TrueTime()
                .Key(10, Hands(Deep().Head(-4f), .20f, .90f, .26f, .88f), Ease.OutQuad).Key(30, Hands(Deep().Hip(.06f, -.44f, -12f), .16f, .84f, .22f, .82f))
                .Key(38, Praying(), Ease.InOutQuad).Key(SealTo, Praying())
                .Key(90, Hands(Afloat().Chest(12f), -.34f, 1.34f, .56f, 1.36f), Ease.OutExpo).Key(114, Hands(Afloat().Chest(13f), -.36f, 1.38f, .58f, 1.40f))
                .Key(132, One(Deep().Hip(0f, -.26f, -4f), .20f, .90f, -40f, .30f, .90f), Ease.InOutQuad).Key(StandsAt, One(Tall(), .30f, 1.16f, 24f, -.10f, .96f), Ease.OutExpo).Key(150, Drawn(), Ease.InOutQuad)
                .Invuln(0, 150).NoPush(0, 150).Borne((SkyBreaks, 0f), (96, .60f), (116, .60f), (132, 0f))
                .Step(0, f => { FacesHim(f); TakashiVoid.Of(f)?.Clear(); TakashiSusanoo.Implode(f, 35); })
                .Step(SealAt - 7, f => { if (f.PresentsCombat) f.CombatAudio?.Vacuum(); })
                .Step(SealAt, f => { f.CombatAudio?.EndVacuum(); f.ArtHud?.DomainInvocation(1.5f); })
                .Step(SkyBreaks - 7, f => { if (f.PresentsCombat) f.CombatAudio?.Vacuum(); })
                .Step(SkyBreaks, f =>
                {
                    f.CombatAudio?.EndVacuum();
                    f.CombatAudio?.BreakHush();
                    TakashiDomain.Open(f);
                    f.ArtHud?.NegativeFrames(3);
                    GameFeel.Shake(.55f);
                })
                .Mark(0, TakashiCues.GiantFalls).Mark(SealAt, TakashiCues.Seal).Mark(SkyBreaks, TakashiCues.SkyBreaks).Mark(StandsAt, TakashiCues.StandsInIt)
                .Gust(SkyBreaks, new Vector2(0f, 9f), .5f).Gust(StandsAt, new Vector2(6f, 1f), .2f).Sword();
            for (int k = 0; k <= 150; k++) m.Step(k, f => HoldsOff(f, 2.7f, 3.4f));
            return m;
        }

        // ================================================================ the sword on fire
        /// <summary>Each cut leaves the hairline it went along. It opens 20 frames later. Not the last of a string: that line would only find a Kage it has just floored.</summary>
        static MoveDef LeavesLines(this MoveDef m, params int[] of)
        {
            foreach (int i in of)
            {
                var w = m.hits[i];
                float reach = w.line(w.to).Item2.x, height = Mathf.Max(.75f, w.line(w.to).Item2.y), lean = w.level == HitLevel.Overhead ? -52f : i % 2 == 0 ? 8f : -11f;
                m.Step(w.to, f => TakashiVoid.Of(f)?.Remember(new Vector2(f.Pos.x + f.facing * (reach - .75f), f.Floor + height), f.facing * lean, true));
            }
            return m;
        }

        /// <summary>The sword and its light: the trail runs while the edge does.</summary>
        static MoveDef Burns(this MoveDef m, int from, int to) => m.Fx(from - 2, to + 1, FxKind.TrailBlade);

        /// <summary>Three Suns: in, out, and down. The first is on him before he has seen the arm move.</summary>
        static MoveDef Suns() => new MoveDef(SolarCuts, "Three Suns", 96)
            .Key(7, One(Coiled(), -.18f, 1.30f, 152f), Ease.OutQuad).Key(13, One(Coiled(), -.22f, 1.32f, 158f))
            .Key(17, Point(Driven(), 2.45f, 1.25f, 6f), Ease.OutExpo).Key(22, Point(Driven(), 2.30f, 1.05f, -8f)).Key(30, One(Coiled().Chest(-26f), .08f, 1.04f, 204f), Ease.InOutQuad)
            .Key(36, Point(Driven().Chest(-4f), 2.50f, 1.15f, 2f), Ease.OutExpo).Key(41, Point(Driven().Chest(0f), 2.34f, 1.30f, 12f)).Key(52, One(Tall().Chest(13f), -.12f, 1.74f, 122f), Ease.InOutQuad)
            .Key(58, Point(Driven(), 2.10f, 1.55f, 14f), Ease.InCubic).Key(64, Point(Deep(), 2.35f, .65f, -18f), Ease.Linear).Key(78, Point(Deep(), 2.30f, .62f, -19f)).Key(96, Drawn(), Ease.InOutQuad)
            .Travel(7, 17, .30f).Travel(27, 36, .34f).Travel(46, 58, .40f)
            .Cut(17, 21, HitLevel.Mid, 8, 2.45f, 1.25f, StrikeVector.Mid, last: false, posture: .5f).Cut(36, 40, HitLevel.Mid, 8, 2.50f, 1.15f, StrikeVector.Mid, last: false, posture: .5f)
            .Cut(58, 64, HitLevel.Overhead, 12, 2.35f, .65f, StrikeVector.HighOverhead, sweep: 72f, down: true, posture: .5f)
            .LeavesLines(0).Armour(6, 21).Fx(3, 3, FxKind.Glint).Burns(17, 21).Burns(36, 40).Fx(48, 48, FxKind.Glint).Burns(58, 64).Fx(62, 62, FxKind.Dust)
            .Gust(17, new Vector2(9f, 1f), .16f).Gust(36, new Vector2(9f, 1f), .16f).Gust(58, new Vector2(4f, -11f), .2f).Sword();

        /// <summary>The Sun Turns: a whole turn that walks to him, another at his head, and all of it down.</summary>
        static MoveDef SunTurns() => new MoveDef(SolarCleave, "The Sun Turns", 104)
            .Key(9, One(Coiled().Chest(-24f), .08f, 1.04f, 200f), Ease.OutQuad).Key(17, One(Coiled().Chest(-28f), .04f, 1.02f, 206f))
            .Key(22, Point(Driven(), 2.35f, 1.25f, 4f), Ease.OutExpo).Key(28, One(Wide().Chest(22f), -.34f, 1.22f, 176f), Ease.Linear).Key(34, One(Wide().Chest(-18f), .10f, 1.30f, 196f), Ease.Linear)
            .Key(38, Point(Wide(), 2.30f, 1.55f, 4f), Ease.OutExpo).Key(44, One(Tall(), -.10f, 1.66f, 130f), Ease.InOutQuad).Key(55, One(Tall().Chest(13f), -.12f, 1.72f, 120f))
            .Key(60, Point(Driven(), 2.10f, 1.60f, 16f), Ease.InCubic).Key(66, Point(Deep(), 2.35f, .65f, -18f), Ease.Linear).Key(82, Point(Deep(), 2.30f, .62f, -20f)).Key(104, Drawn(), Ease.InOutQuad)
            .Travel(10, 60, 2.40f).StopsAt(10, 60, 1.05f)
            .Cut(22, 28, HitLevel.Mid, 7, 2.35f, 1.25f, StrikeVector.Mid, last: false, push: 1.6f, posture: .5f).Cut(38, 43, HitLevel.High, 7, 2.30f, 1.55f, StrikeVector.Mid, last: false, push: 1.4f, radius: .07f, posture: .5f)
            .Cut(60, 66, HitLevel.Overhead, 14, 2.35f, .65f, StrikeVector.HighOverhead, sweep: 70f, down: true, posture: .5f)
            .LeavesLines(0).Armour(10, 43).Fx(5, 5, FxKind.Glint).Burns(22, 28).Burns(38, 43).Fx(48, 48, FxKind.Glint).Burns(60, 66).Fx(64, 64, FxKind.Dust)
            .Gust(22, new Vector2(9f, 1f), .2f).Gust(60, new Vector2(4f, -11f), .2f).Sword();

        /// <summary>Sunfall: three metres of air, and down. The ring on the mirror says where.</summary>
        static MoveDef Falls() => new MoveDef(Sunfall, "Sunfall", 116)
            .Key(12, One(Deep(), -.14f, 1.08f, 150f), Ease.OutQuad).Key(18, One(Deep().Hip(.02f, -.50f, -8f), -.16f, 1.08f, 152f))
            .Key(30, One(P().Hip(0f, .10f, -4f).Chest(13f).Head(-4f), -.06f, 1.80f, 120f).LegN(70f, -90f).LegF(20f, -96f), Ease.OutQuad).Key(44, One(P().Hip(0f, .06f, -6f).Chest(15f).Head(-2f), -.10f, 1.82f, 126f).LegN(74f, -84f).LegF(24f, -92f))
            .Key(50, Point(Driven(), 1.95f, 1.60f, 16f), Ease.InCubic).Key(56, Point(Deep(), 2.20f, .55f, -20f), Ease.Linear).Key(84, Point(Deep(), 2.18f, .52f, -21f)).Key(116, Drawn(), Ease.InOutQuad)
            .Travel(18, 50, 2.80f).StopsAt(24, 50, .95f).NoPush(20, 46).Borne((18, 0f), (34, 1.75f), (48, 0f))
            .Cut(50, 56, HitLevel.Overhead, 15, 2.20f, .55f, StrikeVector.HighOverhead, sweep: 84f, down: true, posture: .8f, push: 3.2f, radius: .13f)
            .Armour(8, 56).Mark(18, TakashiCues.SunLeaps).Mark(54, TakashiCues.SunLands).Fx(5, 5, FxKind.Glint).Fx(40, 40, FxKind.Glint).Burns(50, 56)
            .Gust(18, new Vector2(3f, 10f), .2f).Gust(50, new Vector2(4f, -14f), .26f).Sword();

        /// <summary>Nothing Under the Heel: the elbow, and the heel that comes round after it at the same height.</summary>
        static MoveDef Heel() => new MoveDef(VoidHeel, "Nothing Under the Heel", 92)
            .Key(8, One(Coiled(), -.16f, 1.18f, 192f, .30f, 1.18f), Ease.OutQuad).Key(15, One(Coiled(), -.18f, 1.20f, 194f, .32f, 1.18f))
            .Key(18, One(Driven().Chest(-28f), .24f, 1.24f, 190f, .08f, 1.10f), Ease.OutExpo).Key(23, One(Driven().Chest(-30f), .26f, 1.18f, 192f, .06f, 1.08f))
            .Key(36, One(Deep().Chest(-46f), -.26f, .84f, 176f, .34f, .40f), Ease.InOutQuad)
            .Key(42, One(P().Hip(.04f, -.12f, 24f).Chest(42f).Head(-16f).FootF(-.04f, .13f), -.34f, .96f, 196f, -.16f, .70f).LegN(112f, -4f, 20f), Ease.OutExpo).Key(48, One(P().Hip(.04f, -.12f, 24f).Chest(40f).Head(-16f).FootF(-.04f, .13f), -.34f, .98f, 196f, -.16f, .74f).LegN(104f, -6f, 20f))
            .Key(92, Drawn(), Ease.InOutQuad)
            .Travel(9, 18, .24f).Travel(28, 42, .40f)
            .Blow(18, 22, HitLevel.High, 6, .58f, 1.52f, StrikeVector.HighOverhead, last: false, posture: .8f, push: .8f).Blow(42, 47, HitLevel.High, 9, 1.25f, 1.58f, StrikeVector.Mid, down: true, posture: 1f, push: 3.4f, radius: .15f)
            .Armour(6, 22).Fx(3, 3, FxKind.Glint).Fx(17, 23, FxKind.TrailFist).Fx(41, 48, FxKind.TrailFootN).Mark(42, TakashiCues.HeelTurns)
            .Gust(18, new Vector2(6f, 0f), .14f).Gust(42, new Vector2(8f, 2f), .2f).Sword();

        /// <summary>Stand Back: an open palm, and two metres.</summary>
        static MoveDef StandBack() => new MoveDef(Palm, "Stand Back", 54)
            .Key(8, One(Coiled(), -.16f, .96f, 196f, .04f, 1.20f), Ease.OutQuad).Key(14, One(Coiled(), -.18f, .96f, 198f, 0f, 1.20f))
            .Key(17, One(Driven(), -.28f, 1.00f, 200f, .68f, 1.12f), Ease.OutExpo).Key(23, One(Driven(), -.28f, 1.00f, 200f, .70f, 1.10f)).Key(54, Drawn(), Ease.InOutQuad)
            .Travel(8, 17, .28f).Travel(34, 46, -.18f)
            .Blow(17, 21, HitLevel.Mid, 4, .88f, 1.35f, StrikeVector.Thrust, posture: 1.4f, push: PushAway.Shove + .8f, radius: .16f)
            .Armour(3, 21).Fx(3, 3, FxKind.Glint).Mark(17, TakashiCues.PalmPushes).Gust(17, new Vector2(8f, 0f), .18f).Sword();

        /// <summary>Sunrise: straight up before him.</summary>
        static MoveDef Rising() => new MoveDef(RisingSun, "Sunrise", 72)
            .Key(8, One(Deep().Head(-12f), .10f, .86f, 216f), Ease.OutQuad).Key(15, One(Deep().Head(-14f), .06f, .82f, 220f))
            .Key(19, Point(Tall().Head(-14f), 2.00f, 1.70f, 40f), Ease.OutExpo).Key(25, Point(Tall().Head(-16f), 1.55f, 2.55f, 66f)).Key(40, Point(Tall().Head(-12f), 1.40f, 2.60f, 72f)).Key(72, Drawn(), Ease.InOutQuad)
            .Travel(8, 18, .14f)
            .Cut(19, 25, HitLevel.Mid, 10, 1.55f, 2.55f, StrikeVector.Upward, sweep: -78f, launch: true, posture: 1.5f, push: 1.2f, radius: .14f)
            .Armour(6, 25).Fx(4, 4, FxKind.Glint).Burns(19, 25).Fx(19, 19, FxKind.Dust).Gust(19, new Vector2(2f, 11f), .2f).Sword();

        // ================================================================ gone, and there
        /// <summary>He is gone from <see cref="GoneAt"/>, and stands on Kage's other side this far from where Kage stood then.</summary>
        internal const int GoneAt = 20, BackAt = 28;
        const float BehindHim = 1.65f;

        /// <summary>
        /// Between Two Breaths: low, still, and gone. A ring opens on the mirror behind Kage where he will stand, and the cut comes from there. It is for where Kage was when he went. With a wall at Kage's
        /// back there is no room, and it comes from the side he was on.
        /// </summary>
        static MoveDef Steps() => new MoveDef(FlashStep, "Between Two Breaths", 88)
            .Key(8, One(Deep().Hip(-.04f, -.42f, 5f), .24f, .84f, 206f, .22f, .84f), Ease.OutQuad).Key(GoneAt, One(Deep().Hip(-.06f, -.46f, 6f), .20f, .82f, 208f, .20f, .82f))
            .Key(30, Point(Driven(), 2.40f, 1.15f, 4f), Ease.OutExpo).Key(36, Point(Driven().Chest(-4f), 2.24f, 1.40f, 16f)).Key(54, Point(Driven().Chest(-4f), 2.20f, 1.42f, 18f)).Key(88, Drawn(), Ease.InOutQuad)
            .Vanish(GoneAt, BackAt - 1).Invuln(GoneAt, BackAt).NoPush(12, 40)
            .Step(GoneAt, ChoosesHisPlace).Step(BackAt - 1, f => f.Warp(new Vector2(f.MarkedBlinkX, f.Floor + .02f), f.opponent != null ? f.opponent.Pos.x : float.NaN))
            .Cut(30, 35, HitLevel.Mid, 11, 2.40f, 1.15f, StrikeVector.Mid, down: true, posture: .85f, push: 3.2f, inside: .05f, radius: .13f)
            .LeavesLines(0).Mark(12, TakashiCues.StepLow).Mark(GoneAt, TakashiCues.StepGone).Mark(BackAt, TakashiCues.StepThere).Burns(30, 35).Fx(30, 30, FxKind.Dust)
            .Gust(30, new Vector2(12f, 1f), .24f).Sword();

        static void ChoosesHisPlace(Fighter f)
        {
            var k = f.opponent;
            if (k == null) { f.MarkedBlinkX = f.Pos.x; return; }
            float way = Mathf.Abs(k.Pos.x - f.Pos.x) > .05f ? Mathf.Sign(k.Pos.x - f.Pos.x) : f.facing, x = k.Pos.x + way * BehindHim;
            if (x < f.StageLeft + .2f || x > f.StageRight - .2f) x = k.Pos.x - way * BehindHim;
            f.MarkedBlinkX = Mathf.Clamp(x, f.StageLeft, f.StageRight);
            TakashiDomain.Ripple(f, f.MarkedBlinkX, .7f);
        }

        // ================================================================ lines in the air
        /// <summary>The frames the three of <see cref="InfiniteCuts"/> tear open on.</summary>
        internal static readonly int[] Tears = { 50, 56, 62 };
        static readonly float[] Leans = { 84f, -74f, 66f };
        const int LinesHang = 24;

        /// <summary>
        /// Infinite Cuts: he lifts a hand and points, and is quite still. Three hairlines meet where Kage stands, and stay there. They open one after the other, each a blow that a guard stops and a parry
        /// turns aside. They stand so steep that one dash, or a roll, is out of all of them.
        /// </summary>
        static MoveDef Lines()
        {
            var m = new MoveDef(InfiniteCuts, "Infinite Cuts", 100)
                .Key(18, Pointing(Tall()), Ease.InOutQuad).Key(64, Pointing(Tall())).Key(74, One(Wide(), .02f, .92f, -30f, .40f, .96f), Ease.InOutQuad).Key(100, Drawn(), Ease.InOutQuad)
                .Armour(8, 62).Mark(LinesHang, TakashiCues.LinesHang);
            for (int i = 0; i < Tears.Length; i++)
            {
                int n = i;
                m.Step(LinesHang + n, f => TakashiVoid.Of(f)?.LayOnHim(Leans[n] * f.facing, 1.45f, n == 2 ? LastTear : Tear, m, Tears[n], n > 0));
            }
            return m.Step(LinesHang, f => TakashiDomain.Flare(f, .5f, 30)).Sword();
        }

        /// <summary>A hanging line opens: what it does. The last of three has weight.</summary>
        internal static readonly HitWindow Tear = new()
        {
            dmg = 6, level = HitLevel.Mid, kb = new Vector2(.5f, 0f), stun = 18, hitstop = 4, shake = .14f, sword = true, postureMul = .4f, keepsFeet = true, trueStun = true, strikeVector = StrikeVector.Mid,
        };
        internal static readonly HitWindow LastTear = new()
        {
            dmg = 8, level = HitLevel.Mid, kb = new Vector2(2.6f, .6f), stun = 24, hitstop = 7, shake = .24f, sword = true, heavy = true, postureMul = .5f, trueStun = true, strikeVector = StrikeVector.HighOverhead,
        };

        /// <summary>
        /// The Last Click: he puts the sword away as if it were over. What his last cuts left hangs in the air again while he does it, and on the click all of it opens at once. Then his hand stays on the
        /// grip.
        /// </summary>
        static MoveDef SheathesLast()
        {
            var m = new MoveDef(LastClick, "The Last Click", 92)
                .Key(10, One(Wide(), .30f, 1.24f, 96f, .20f, .92f), Ease.OutQuad).Key(20, One(Wide(), .36f, 1.10f, 182f, .20f, .90f), Ease.InOutQuad).Key(41, Hands(Wide().Head(6f), .32f, .94f, .22f, .88f), Ease.InOutQuad)
                .Key(48, Hands(Coiled(), .30f, .90f, .20f, .86f), Ease.InOutQuad).Key(74, Hands(Coiled(), .30f, .89f, .20f, .85f)).Key(92, Drawn(), Ease.InOutQuad)
                .Mark(20, TakashiCues.LastHome).Mark(42, TakashiCues.LastClicks).Mark(48, TakashiCues.RingGlint).Sword();
            m.Step(18, f => TakashiVoid.Of(f)?.Recall(m, 42));
            // what the sheath keeps is the answer here too, the one Zanshin has (TakashiAbilities.Flow.cs, registered before this)
            m.counterAnswer = AbilityCatalog.Get(Zanshin)?.move?.counterAnswer;
            if (m.counterAnswer == null) return m;
            m.counterFrom = 48;
            m.counterTo = 74;
            m.counterFrontOnly = true;
            return m;
        }

        // ================================================================ the mirror
        /// <summary>The frames the break in the deck is seen coming.</summary>
        internal const int StompAt = 30, BreaksAt = 54;

        /// <summary>The deck breaks up where Kage stood as the foot came down. It comes at the ankles: over it, or a low guard.</summary>
        static readonly HazardDef Broken = new()
        {
            id = FracturedHorizon + ".break", telegraphFrames = BreaksAt - StompAt, withMove = true, endsWithMove = true, strikeFrames = 6, size = new Vector2(2.5f, .42f), noHit = true,
            touch = (h, foe) => TakashiVoid.Of(h.Owner)?.Ground(h, foe, new Vector2(0f, 1f)), telegraphCue = TakashiCues.HorizonRuns, strikeCue = TakashiCues.HorizonBreaks,
            hit = new HitWindow { dmg = 10, level = HitLevel.Low, kb = new Vector2(1.0f, 4.6f), stun = 26, hitstop = 9, shake = .34f, heavy = true, knockdown = true, postureMul = 1.1f, strikeVector = StrikeVector.Upward },
        };

        /// <summary>Fractured Horizon: a knee, a foot, and the mirror cracks from it all the way to Kage. 24 frames later it breaks up under him.</summary>
        static MoveDef Stomps() => new MoveDef(FracturedHorizon, "Fractured Horizon", 96)
            .Key(12, One(Tall().Hip(-.04f, -.04f, 8f).FootF(-.06f, .13f), -.18f, .98f, 200f, .28f, 1.10f).LegN(96f, -104f, 10f), Ease.OutQuad).Key(26, One(Tall().Hip(-.06f, -.02f, 10f).FootF(-.06f, .13f), -.20f, 1.00f, 200f, .30f, 1.14f).LegN(106f, -108f, 10f))
            .Key(StompAt, One(Deep(), -.24f, .92f, 196f, .34f, .82f), Ease.InCubic).Key(48, One(Deep(), -.24f, .90f, 196f, .34f, .80f)).Key(96, Drawn(), Ease.InOutQuad)
            .HazardOnTarget(StompAt, Broken).Step(StompAt, f =>
            {
                GameFeel.Shake(.3f);
                TakashiDomain.Ripple(f, f.Pos.x + f.facing * .5f, 1f);
            })
            .Armour(6, StompAt).Mark(18, TakashiCues.HorizonLifts).Mark(StompAt, TakashiCues.HorizonFoot).Fx(6, 6, FxKind.Glint).Gust(StompAt, new Vector2(0f, 7f), .3f).Sword();

        /// <summary>The ring of fire that goes out from his blade in the deck.</summary>
        static readonly HazardDef Burst = new()
        {
            id = KneelingSun + ".burst", telegraphFrames = 28, withMove = true, endsWithMove = true, strikeFrames = 7, size = new Vector2(5.4f, 2.0f), noHit = true,
            touch = (h, foe) => TakashiVoid.Of(h.Owner)?.Ground(h, foe, new Vector2(1f, .2f)), telegraphCue = TakashiCues.KneelWarns, strikeCue = TakashiCues.KneelBursts,
            hit = new HitWindow { dmg = 12, level = HitLevel.Mid, kb = new Vector2(5.2f, 2.4f), stun = 28, hitstop = 10, shake = .42f, heavy = true, knockdown = true, postureMul = 1f, strikeVector = StrikeVector.Mid },
        };

        /// <summary>The Kneeling Sun: the sword over his head, point down, and into the mirror. All round him, as far as the ring on the deck shows.</summary>
        static MoveDef Kneels() => new MoveDef(KneelingSun, "The Kneeling Sun", 108)
            .Key(12, One(Tall(), .10f, 1.50f, -96f, .14f, 1.44f), Ease.OutQuad).Key(22, One(Tall().Chest(12f), .10f, 1.82f, -94f, .14f, 1.76f), Ease.OutQuad).Key(35, One(Tall().Chest(13f), .10f, 1.84f, -94f, .14f, 1.78f))
            .Key(40, One(OnOneKnee(), .34f, 1.00f, -86f, .30f, .94f), Ease.InCubic).Key(70, One(OnOneKnee(), .34f, .99f, -86f, .30f, .93f)).Key(108, Drawn(), Ease.InOutQuad)
            .Hazard(12, Burst, 0f).Step(22, f => TakashiDomain.Flare(f, .8f, 22)).Step(40, f => f.ArtHud?.NegativeFrames(2))
            .Armour(8, 48).Mark(22, TakashiCues.KneelLifts).Fx(6, 6, FxKind.Glint).Fx(30, 30, FxKind.Glint).Gust(40, new Vector2(0f, 12f), .3f).Sword();

        // ================================================================ his kit
        static partial void RegisterDomain()
        {
            const int k = InfiniteSilence;
            ExpansionMove = GonryuCues.Beats(Expands(), SkyBreaks - 3);
            Art(k, Suns(), 14, 3.6, .4f, 2.9f, .80f).weight = 1.5f;
            Art(k, SunTurns(), 19, 6.0, .8f, 4.4f, .70f).weight = 1.2f;
            Art(k, Steps(), 27, 4.6, .9f, 6.4f, .80f).weight = 1.4f;
            Art(k, Lines(), 47, 7.0, 1.1f, 7.5f, .75f, Settled).weight = 1.2f;
            Art(k, Rushes(), RushComes, 17.0, 2.4f, 7.5f, .80f, (f, kage) => Settled(f, kage) || kage != null && kage.IsDown).weight = 1.7f;
            Art(k, Stomps(), 27, 7.5, 1.0f, 6.0f, .65f, Settled);
            Art(k, Falls(), 47, 7.0, 1.9f, 5.6f, .65f);
            Art(k, Heel(), 15, 4.6, 0f, 1.55f, .80f).weight = .5f;
            Art(k, Kneels(), 37, 9.0, 0f, 2.4f, .55f).weight = .6f;
            Art(k, Rising(), 16, 3.0, 0f, 2.1f, .95f, (_, kage) => kage != null && !kage.Grounded && kage.state is FState.Air or FState.Dash or FState.Attack).reactive = true;
            Art(k, SheathesLast(), 39, 11.0, .7f, 4.2f, .60f).weight = .7f;
            // nothing throws Kage off the man who kneels before him with his silence broken
            Shove(k, StandBack(), 14, 1.3f).mayStart = f => !InBroken(f);
        }

        /// <summary>For what is laid on the place where Kage stands: he is on his feet, and there is nothing else of it in the air.</summary>
        static bool Settled(Fighter f, Fighter kage) => kage != null && kage.Grounded && !kage.IsDown && !(TakashiVoid.Peek(f) is { Hanging: > 1 });
    }

    /// <summary>A line that hangs in the air until it tears open.</summary>
    internal sealed class TakashiSeam
    {
        public enum Kind { Cut, Judgment, Lane }
        public Kind kind;
        /// <summary>Its middle, how it lies in degrees, and half its length in metres.</summary>
        public Vector2 at;
        public float angle, half;
        /// <summary>It belongs to a move and opens on a frame of it: gone if he is stopped before. Null: it opens by itself on <see cref="opens"/>, in his own time.</summary>
        public MoveDef of;
        public int frame, opens, laid, number;
        /// <summary>It goes with Kage until the move's frame <see cref="locks"/>; -1: it stays where it was laid.</summary>
        public int locks = -1;
        public HitWindow hit;
        public string id;
        /// <summary>The frames of his it is open for, and the one it opened on; -1 while it hangs.</summary>
        public int lasts = 3, openedAt = -1;
        public bool met, gone;
        /// <summary>0 as it is laid to 1 as it opens: what the effects are drawn by.</summary>
        public float near;
        public bool Open => openedAt >= 0;
        public Vector2 Way => KMath.Dir(angle);
    }

    /// <summary>
    /// What goes on in his last phase beside the move he is in, one for each Takashi, in the fight's late tick: the lines that hang in the air, the Silence Ring and the verdict it brings
    /// (TakashiAbilities.Verdict.cs), his rage (TakashiAbilities.RageArt.cs), and who has the camera. All of it is counted in his own time, which stands still when his world does.
    /// </summary>
    public sealed partial class TakashiVoid : ILateTick
    {
        /// <summary>Never more lines at once than this, and how long one left by a cut hangs.</summary>
        internal const int MostLines = 5, Hangs = 20;
        /// <summary>He remembers where a cut went for this many of his frames (<see cref="Recall"/>).</summary>
        const int Remembers = 240;

        readonly Fighter _f;
        readonly FightContext _ctx;
        internal readonly List<TakashiSeam> Seams = new();
        readonly List<(Vector2 at, float angle, int frame)> _went = new();
        bool _over, _cameraHeld;

        /// <summary>His own time in frames.</summary>
        internal int Now { get; private set; }
        /// <summary>How many lines hang, and have not opened yet.</summary>
        public int Hanging { get { int n = 0; foreach (var s in Seams) if (!s.Open) n++; return n; } }

        TakashiVoid(Fighter f)
        {
            (_f, _ctx) = (f, f.ctx);
            _ctx.LateTicks.Add(this);
            _ctx.Events.Published += Hears;
            SeedRage();
        }

        public static TakashiVoid Peek(Fighter f)
        {
            if (f?.ctx != null) foreach (var t in f.ctx.LateTicks) if (t is TakashiVoid v && v._f == f) return v;
            return null;
        }

        /// <summary>His, made when it is first asked for; null outside a fight.</summary>
        public static TakashiVoid Of(Fighter f) => f == null || f.ctx == null || !TakashiAbilities.IsTakashi(f) ? null : Peek(f) ?? new TakashiVoid(f);

        bool Shown => _f.PresentsCombat && Vfx.I != null;
        static bool Plays(Fighter f, MoveDef m) => m != null && f.IsAttacking && f.move == m;
        void Sound(Vector2 at, string key, float intensity = 1f, float pitch = 1f) { if (_f.PresentsCombat) _f.CombatAudio?.PlayAt(at, key, null, intensity, pitch); }

        // ================================================================ the lines
        /// <summary>A cut of his went through here. With <paramref name="hangs"/> the hairline it leaves opens by itself a third of a second later.</summary>
        internal void Remember(Vector2 at, float angle, bool hangs)
        {
            _went.Add((at, angle, Now));
            if (_went.Count > 3) _went.RemoveAt(0);
            if (hangs) Lay(new TakashiSeam { at = at, angle = angle, half = 1.15f, opens = Now + Hangs, hit = TakashiAbilities.Tear, id = "takashi.line" });
        }

        /// <summary>A line through Kage's breast. <paramref name="same"/>: through the place the last one was laid on, so that they meet.</summary>
        internal void LayOnHim(float angle, float half, HitWindow hit, MoveDef of, int frame, bool same)
        {
            var k = _f.opponent;
            if (k == null) return;
            Vector2 at = same && Seams.Count > 0 && Seams[^1].of == of ? Seams[^1].at : ChestOf(k);
            Lay(new TakashiSeam { at = at, angle = angle, half = half, of = of, frame = frame, hit = hit, id = of.id });
        }

        /// <summary>What still hangs waits for the click, and where his last cuts went hangs again. Without any, two before him.</summary>
        internal void Recall(MoveDef of, int frame)
        {
            _went.RemoveAll(w => Now - w.frame > Remembers);
            foreach (var s in Seams) if (!s.Open && s.of == null) (s.of, s.frame) = (of, frame);
            if (_went.Count == 0)
                for (int i = 0; i < 2; i++) _went.Add((new Vector2(_f.Pos.x + _f.facing * (1.5f + 1.3f * i), _f.Floor + 1.1f), _f.facing * (i == 0 ? 52f : -58f), Now));
            foreach (var (at, angle, _) in _went)
            {
                bool there = false;
                foreach (var s in Seams) there |= !s.Open && (s.at - at).sqrMagnitude < .04f;
                if (!there) Lay(new TakashiSeam { at = at, angle = angle, half = 1.25f, of = of, frame = frame, hit = TakashiAbilities.LastTear, id = of.id });
            }
            _went.Clear();
        }

        internal TakashiSeam Lay(TakashiSeam s)
        {
            if (_over) return null;
            int most = MostLines;
            for (int i = 0; i < Seams.Count && Hanging >= most; i++) if (!Seams[i].Open) Seams[i].gone = true;
            Seams.RemoveAll(x => x.gone);
            s.laid = Now;
            Seams.Add(s);
            if (Shown) Vfx.I.TakashiSeamHangs(_f, s);
            Sound(s.at, s.kind == TakashiSeam.Kind.Cut ? "boss_takashi_domain_line" : s.kind == TakashiSeam.Kind.Judgment ? "boss_takashi_domain_tick" : "boss_takashi_domain_ring", .9f, 1f + .03f * s.number);
            return s;
        }

        internal static Vector2 ChestOf(Fighter k) => k.Pos + Vector2.up * 1.05f;

        void TickSeams()
        {
            for (int i = 0; i < Seams.Count; i++)
            {
                var s = Seams[i];
                if (s.gone) continue;
                // he was stopped before it came to that
                if (s.of != null && !s.Open && !Plays(_f, s.of)) { s.gone = true; continue; }
                int left = s.of != null ? _f.TicksUntil(s.frame) : s.opens - Now;
                if (!s.Open)
                {
                    if (s.locks >= 0 && _f.opponent != null && _f.moveFrame <= s.locks) s.at = Vector2.Lerp(s.at, ChestOf(_f.opponent), .6f);
                    s.near = Mathf.Clamp01((Now - s.laid) / Mathf.Max(1f, Now - s.laid + left));
                    if (left > 0) continue;
                    s.openedAt = Now;
                    s.near = 1f;
                    Opens(s);
                }
                if (s.kind == TakashiSeam.Kind.Lane) MeetsLane(s);
                else if (!s.met) Meets(s);
                if (Now - s.openedAt >= s.lasts - 1) s.gone = true;
                if (_over) break;
            }
            Seams.RemoveAll(s => s.gone);
        }

        void Opens(TakashiSeam s)
        {
            if (Shown) Vfx.I.TakashiSeamTears(_f, s);
            if (s.kind == TakashiSeam.Kind.Lane) return;
            Sound(s.at, s.kind == TakashiSeam.Kind.Judgment ? "boss_takashi_domain_judgment" : "boss_takashi_domain_tear", 1f, 1f + .04f * s.number);
            GameFeel.Shake(s.kind == TakashiSeam.Kind.Judgment ? .16f : .07f);
        }

        void Meets(TakashiSeam s)
        {
            var result = Strikes(s.hit, s.id, s.at - s.Way * s.half, s.at + s.Way * s.half, .07f);
            if (result == null) return;
            s.met = true;
            if (s.kind == TakashiSeam.Kind.Judgment) Judged(s, result.Value);
        }

        static readonly List<(Vector2 from, Vector2 to)> Samples = new();

        /// <summary>
        /// A blow along a line in the air, through Kage's whole defence: dodged, guarded, parried or taken. It is delivered as something thrown that can be parried, so a parry costs him nothing but the line.
        /// Null: it met nobody who can be struck.
        /// </summary>
        HitResult? Strikes(HitWindow w, string id, Vector2 a, Vector2 b, float radius)
        {
            var foe = _f.opponent;
            if (foe == null || foe.team == _f.team || foe.state == FState.KO) return null;
            // only the part of it that is near him
            Vector2 way = (b - a).normalized, mid = ChestOf(foe);
            float whole = (b - a).magnitude, on = Mathf.Clamp(Vector2.Dot(mid - a, way), 0f, whole), from = Mathf.Max(0f, on - 1.5f), to = Mathf.Min(whole, on + 1.5f);
            Samples.Clear();
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) / .14f));
            for (int i = 0; i <= n; i++) { Vector2 p = a + way * Mathf.Lerp(from, to, i / (float)n); Samples.Add((p, p)); }
            Hurtbox.SyncAll();
            if (!ExternalHit.FindContact(ExternalHit.PhysicsOf(_ctx), foe, Samples, radius, out var zone, out var contact)) return null;
            return Delivers(foe, w, id, contact, zone, way, DamageCalc.For(_f, foe, w.dmg, false, false), HitOrigin.Projectile, -1);
        }

        HitResult? Delivers(Fighter foe, HitWindow w, string id, Vector2 contact, HitZone zone, Vector2 way, int dmg, HitOrigin origin, int window)
        {
            float side = Mathf.Abs(foe.Pos.x - _f.Pos.x) > .05f ? Mathf.Sign(foe.Pos.x - _f.Pos.x) : _f.facing;
            var info = new HitInfo
            {
                attacker = _f, w = w, dmg = dmg, kb = new Vector2(w.kb.x * side, w.kb.y), zone = zone, contact = contact, moveId = id, window = window, origin = origin, parryable = origin == HitOrigin.Projectile,
                strikeVector = w.strikeVector, hasStrikeGeometry = true, strikePoint = HitPoint.Blade, strikeBase = contact - way * .8f, strikeTip = contact + way * .8f, swingDir = way, strikeTime = -1f,
            };
            return ExternalHit.Deliver(_f, foe, info, out var result) == ExternalHit.Outcome.Missed ? null : result;
        }

        /// <summary>The deck's own blows (the break under Kage, the burst round the blade), once each. Hazards can't be parried; these can, as everything of his can that no crimson says otherwise of.</summary>
        internal void Ground(Hazard h, Fighter foe, Vector2 way)
        {
            if (h.Tag != null) return;
            float side = Mathf.Abs(foe.Pos.x - h.Centre.x) > .05f ? Mathf.Sign(foe.Pos.x - h.Centre.x) : _f.facing;
            var w = h.Def.hit;
            var result = Delivers(foe, w, h.Def.id, new Vector2(foe.Pos.x - side * .1f, foe.Pos.y + (w.level == HitLevel.Low ? .25f : .95f)), w.level == HitLevel.Low ? HitZone.Legs : HitZone.Body,
                new Vector2(way.x * side, way.y).normalized, DamageCalc.For(_f, foe, w.dmg, false, false), HitOrigin.Projectile, -1);
            if (result != null) h.Tag = result;
        }

        // ================================================================ the watch
        /// <summary>Nothing of his hangs in the air or lies on the deck any more.</summary>
        internal void Clear()
        {
            foreach (var s in Seams) s.gone = true;
            Seams.Clear();
            _went.Clear();
            RushStops();
            // one that is striking may be what has just felled him, in the middle of its own tick: it ends by itself, and has nobody left to strike
            bool won = _f.opponent != null && _f.opponent.state == FState.KO;
            foreach (var h in _ctx.Hazards.ToArray()) if (h != null && h.Owner == _f && !(won && h.Phase == HazardPhase.Strike)) h.Kill();
        }

        void Hears(CombatEvent e)
        {
            if (_f == null) return;
            using var voice = Vfx.As(_f);
            switch (e.Type)
            {
                // on the frame somebody falls: the knock-out's slow motion skips the late ticks that follow, and a line still hanging could open on the Kage who has won
                case CombatEventType.KnockedOut when e.Target == _f || e.Target == _f.opponent: Ends(); break;
                case CombatEventType.BossPhaseChanged when e.Target == _f:
                    if (e.Index == 0) Begins();
                    else if (e.Index != TakashiAbilities.InfiniteSilence) Clear();
                    // put straight into the phase (PhaseController.JumpTo): no entry waits that would open it
                    else if (_f.ForcedMove == null && _f.Phases is { HasDeferredEntry: false }) TakashiDomain.Open(_f, true);
                    break;
                case CombatEventType.Hit when e.Source == _f: Struck(e); break;
                case CombatEventType.Hit when e.Target == _f: TookOne(e); break;
            }
        }

        /// <summary>Somebody has won, or he is gone: everything is given back.</summary>
        void Ends()
        {
            if (_over) return;
            _over = true;
            Clear();
            EndsVerdict();
            FreeCamera();
            if (_f.state == FState.KO) TakashiDomain.Close(_f);
        }

        /// <summary>A new round.</summary>
        void Begins()
        {
            _over = false;
            Clear();
            BeginsVerdict();
            BeginsRage();
            FreeCamera();
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            using var voice = Vfx.As(_f);
            if (_over)
            {
                // both stand again: another round, whoever began it
                if (_f.state is FState.KO or FState.Victory || _f.health <= 0f || _f.opponent == null || _f.opponent.state is FState.KO or FState.Victory || _f.opponent.health <= 0f) return;
                Begins();
            }
            if (_f.state == FState.KO || _f.health <= 0f) { Ends(); return; }
            var kage = _f.opponent;
            // Kage's rage art has the floor from its first frame
            bool art = kage != null && kage.Art != null;
            if (art && !_kagesArt) Clear();
            _kagesArt = art;
            TickRage();
            if (_f.Art == null)
            {
                bool runs = _ctx.Clock.Advances(_f);
                if (runs) Now++;
                if (runs && !art) TickSeams();
                if (_over) return;
                TickVerdict(runs, art);
                TickRush(runs, art);
            }
            else if (Rush.Count > 0) RushStops();
            if (Shown && TakashiAbilities.In(_f, TakashiAbilities.InfiniteSilence) && Mathf.Abs(_ctx.Clock.Frame - FireAt) > 20 && _f.Art == null)
            {
                FireAt = _ctx.Clock.Frame;
                Vfx.I.TakashiFire(_f, this);
            }
            Frames();
        }
        bool _kagesArt;
        /// <summary>The frame of the fight his fire was last seen to in (<see cref="Vfx.TakashiFire"/>): when that is some time ago, it is asked for again.</summary>
        internal int FireAt = -99;

        // ================================================================ the camera and the quiet
        /// <summary>What the entry and the verdict show, and how quiet it is. Asked for anew on every frame, so whatever ends them gives it back.</summary>
        void Frames()
        {
            if (_f.Art != null) { _cameraHeld = false; return; }           // the art has it
            float t = _f.moveFrame;
            if (Plays(_f, TakashiAbilities.ExpansionMove))
            {
                if (t < TakashiAbilities.SealAt) Aim(3.0f, .5f, 1.9f, 1.3f);
                else if (t <= TakashiAbilities.SealTo) { Aim(1.35f, 0f, 1.62f, 1.9f); _f.CombatAudio?.Hush(.6f, .04f); }
                else if (t < 128f) Aim(3.5f, .35f, 2.25f, 3.0f);
                else FreeCamera();
                return;
            }
            if (FramesVerdict()) return;
            FreeCamera();
        }

        /// <summary><paramref name="size"/>: half the height of the view. <paramref name="between"/>: 0 on him, 1 on Kage. <paramref name="up"/>: metres over the deck.</summary>
        void Aim(float size, float between, float up, float pace)
        {
            var camera = _f.PresentsCombat ? _ctx.Camera : null;
            if (camera == null || camera.cam == null) return;
            float x = _f.opponent != null ? Mathf.Lerp(_f.Pos.x, _f.opponent.Pos.x, between) : _f.Pos.x;
            camera.Take(_f, new Vector2(camera.ClampX(x, size * CameraRig.PullBack * Mathf.Max(.5f, camera.cam.aspect)), _f.Floor + up), size, pace);
            _cameraHeld = true;
        }

        void FreeCamera()
        {
            if (!_cameraHeld) return;
            _cameraHeld = false;
            _ctx.Camera?.Give(_f);
        }
    }
}
