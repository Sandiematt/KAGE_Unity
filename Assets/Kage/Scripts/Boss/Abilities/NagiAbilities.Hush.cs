using System.Collections.Generic;
using UnityEngine;
using static Kage.NagiMoves;

namespace Kage
{
    /// <summary>
    /// "The Hush": the vow that opens it (<see cref="Entry"/>), and what Nagi does in it with the bound bell on its sling. What is thrown at a place is thrown at <see cref="NagiHush.Mark"/>: while he is lost
    /// Nagi turns to it (<see cref="Fighter.believesFoeAt"/>) and AIInputSource.Nagi.cs chooses among <see cref="Blind"/>.
    /// </summary>
    public static partial class NagiAbilities
    {
        /// <summary>What Nagi has for a Kage nobody hears, in the order it is asked.</summary>
        internal static readonly string[] Blind = { DeadCalm, Plummet, WhereYouStood, Unheard, UnheardLow };

        /// <summary>
        /// Dead Calm, the signature: everything of Nagi's stops. The bell goes once up and over behind the back without a sound, and then along the whole sling to where the last noise was. If it strikes nobody
        /// the sling lies stretched.
        /// </summary>
        static MoveDef Calm() => new MoveDef(DeadCalm, "Dead Calm", 118)
            .Hold(8, Hushed())
            .Swing(22, Gathered(), -0.20f, 1.00f, -1.20f, 1.80f, 0.56f, 0.90f, Ease.InOutQuad)
            .Swing(34, Gathered(), -0.24f, 1.10f, -1.40f, 2.40f, 0.60f, 0.92f, Ease.InOutQuad)
            .Swing(43, Gathered(), -0.34f, 0.94f, -2.50f, 1.10f, 0.62f, 0.92f)
            .Swing(46, Lunged(), 0.56f, 0.84f, 2.55f, 0.98f, -0.14f, 0.90f, Ease.OutExpo)
            .Swing(50, Lunged(), 0.62f, 0.82f, 3.00f, 0.91f, -0.24f, 0.88f, Ease.Linear)
            .Swing(54, Lunged(), 0.62f, 0.80f, 3.00f, 0.88f, -0.26f, 0.88f, Ease.Linear)
            .Swing(66, Lunged(), 0.60f, 0.70f, 2.90f, 0.12f, -0.20f, 0.88f, Ease.InOutQuad)
            .Swing(96, Lunged(), 0.56f, 0.66f, 2.80f, 0.10f, -0.10f, 0.88f)
            .Home(118, Hushed())
            .Travel(36, 47, 0.90f).Travel(100, 114, -0.20f)
            .Hit(46, 54, Bell, 11, HitLevel.Mid, new Vector2(4.2f, 1.6f), stun: 32, hitstop: 13, shake: 0.46f, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.8f)
            .Vector(StrikeVector.Thrust).Segment(0.55f, 1f)
            .Mark(4, NagiCues.CalmStills).Mark(22, NagiCues.CalmTurns).Mark(66, NagiCues.CalmSpent)
            .Gust(46, new Vector2(13f, 0f), 0.30f).Fx(44, 55, FxKind.TrailBlade).Fx(46, 46, FxKind.Dust).Fx(66, 66, FxKind.Dust).Sword();

        /// <summary>The bell rises over the hood, hangs there, and drops on the mark.</summary>
        static MoveDef Drops() => new MoveDef(Plummet, "Plummet", 84)
            .Swing(12, Gathered(), -0.10f, 1.10f, -0.70f, 1.60f, 0.46f, 0.96f, Ease.OutQuad)
            .Swing(20, Upright(), 0.10f, 1.56f, 0.10f, 3.10f, 0.40f, 1.10f, Ease.InOutQuad)
            .Swing(28, Upright(), 0.12f, 1.58f, 0.20f, 3.20f, 0.40f, 1.12f)
            .Swing(30, Leaning(), 0.50f, 1.30f, 1.90f, 2.20f, 0.10f, 1.00f, Ease.InCubic)
            .Swing(33, Lunged(), 0.62f, 0.90f, 2.60f, 0.80f, -0.06f, 0.92f, Ease.Linear)
            .Swing(35, Lunged(), 0.62f, 0.74f, 2.60f, 0.12f, -0.10f, 0.90f, Ease.Linear)
            .Swing(66, Lunged(), 0.58f, 0.70f, 2.60f, 0.08f, -0.06f, 0.90f)
            .Home(84, Hushed())
            .Travel(20, 29, 0.10f).Travel(68, 80, -0.10f)
            .Hit(30, 35, Bell, 9, HitLevel.Overhead, new Vector2(2.6f, 0.8f), stun: 28, hitstop: 10, shake: 0.36f, heavy: true, radius: 0.18f, postureMul: 1.6f)
            .Vector(StrikeVector.HighOverhead).Segment(0.58f, 1f)
            .Mark(35, NagiCues.BellOnStone)
            .Gust(30, new Vector2(5f, -12f), 0.22f).Fx(8, 8, FxKind.Glint).Fx(28, 36, FxKind.TrailBlade).Fx(34, 34, FxKind.Dust).Sword();

        /// <summary>High, chest, a stop with the bell overhead, and down. A blow into the stop ends it: nothing covers Nagi there.</summary>
        static MoveDef Breath() => new MoveDef(LongBreath, "Long Breath", 132)
            .Swing(9, Gathered(), -0.20f, 1.10f, -1.10f, 1.60f, 0.40f, 1.00f, Ease.OutQuad)
            .Swing(19, Gathered(), -0.26f, 1.16f, -1.50f, 1.70f, 0.42f, 1.00f)
            .Swing(22, Upright(), 0.50f, 1.18f, 2.10f, 1.60f, 0.00f, 1.04f, Ease.OutExpo)
            .Swing(26, Upright(), 0.48f, 1.18f, 2.20f, 1.60f, -0.06f, 1.04f)
            .Swing(36, Gathered(), -0.16f, 1.10f, -1.50f, 1.20f, 0.36f, 1.00f, Ease.InOutQuad)
            .Swing(43, Gathered(), -0.24f, 1.08f, -1.90f, 1.10f, 0.40f, 1.00f)
            .Swing(46, Leaning(), 0.54f, 1.00f, 2.20f, 1.10f, -0.08f, 0.98f, Ease.OutExpo)
            .Swing(50, Leaning(), 0.52f, 1.00f, 2.30f, 1.10f, -0.12f, 0.98f)
            .Swing(62, Tall(), 0.10f, 1.66f, -0.20f, 3.10f, 0.20f, 1.20f, Ease.InOutQuad)
            .Swing(83, Tall().Chest(14f), 0.06f, 1.68f, -0.50f, 3.15f, 0.20f, 1.24f)
            .Swing(86, Leaning(), 0.52f, 1.28f, 1.90f, 2.10f, 0.02f, 1.02f, Ease.InCubic)
            .Swing(91, Lunged(), 0.62f, 0.76f, 2.40f, 0.12f, -0.10f, 0.92f, Ease.Linear)
            .Swing(112, Lunged(), 0.58f, 0.72f, 2.40f, 0.08f, -0.06f, 0.92f)
            .Home(132, Hushed())
            .Travel(12, 21, 0.50f).Travel(36, 45, 0.60f).Travel(74, 85, 0.60f)
            .Hit(22, 26, Bell, 4, HitLevel.High, new Vector2(0.8f, 0f), stun: 28, hitstop: 6, shake: 0.14f, radius: 0.09f)
            .Vector(StrikeVector.Mid).Segment(0.55f, 1f)
            .Hit(46, 50, Bell, 4, HitLevel.Mid, new Vector2(1.0f, 0f), stun: 26, hitstop: 7, shake: 0.16f, radius: 0.16f)
            .Vector(StrikeVector.Mid).Segment(0.55f, 1f)
            .Hit(86, 91, Bell, 8, HitLevel.Overhead, new Vector2(2.8f, 1.0f), stun: 28, hitstop: 11, shake: 0.38f, knockdown: true, heavy: true, radius: 0.18f, postureMul: 1.6f)
            .Vector(StrikeVector.HighOverhead).Segment(0.55f, 1f)
            .Mark(4, NagiCues.PalmCloses).Mark(62, NagiCues.BreathHeld)
            .Gust(22, new Vector2(9f, 1f), 0.16f).Gust(46, new Vector2(9f, 0f), 0.16f).Gust(86, new Vector2(4f, -12f), 0.22f)
            .Fx(4, 4, FxKind.Glint).Fx(20, 27, FxKind.TrailBlade).Fx(44, 51, FxKind.TrailBlade).Fx(66, 66, FxKind.Glint).Fx(84, 92, FxKind.TrailBlade).Fx(90, 90, FxKind.Dust).Sword();

        // ---------------------------------------------------------------- Where You Stood
        /// <summary>How far Nagi runs at most, and how far apart the lengths of it are.</summary>
        const float RunsUpTo = 3.2f, RunsBy = 0.4f, PalmMeets = 0.85f;
        static readonly List<MoveDef> Runs = new();

        /// <summary>A run to the mark and the open palm into whoever stands there. Whoever doesn't has Nagi's back.</summary>
        static MoveDef Run(float metres) => new MoveDef(WhereYouStood, "Where You Stood", 76)
            .Hold(8, Hands(Hushed(), -0.30f, 0.66f, 212f, 0.64f, 1.00f))
            .Hold(17, Hands(Gathered(), -0.32f, 0.68f, 208f, 0.52f, 1.04f))
            .Hold(29, Hands(Leaning().Chest(-24f), -0.30f, 0.80f, 200f, 0.20f, 1.10f), Ease.InOutQuad)
            .Hold(32, Hands(Lunged(), -0.34f, 0.80f, 196f, 0.80f, 1.00f), Ease.OutExpo)
            .Hold(37, Hands(Lunged(), -0.36f, 0.78f, 196f, 0.82f, 0.96f))
            .Hold(58, Hands(Lunged(), -0.32f, 0.72f, 200f, 0.70f, 0.92f))
            .Home(76, Hushed())
            .Travel(15, 33, metres)
            .Hit(32, 37, Palm, 7, HitLevel.Mid, new Vector2(3.4f, 0.8f), stun: 26, hitstop: 9, shake: 0.28f, heavy: true, radius: 0.17f, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust)
            .Mark(4, NagiCues.PalmPoints)
            .Gust(30, new Vector2(9f, 0f), 0.20f).Fx(4, 4, FxKind.Glint).Fx(17, 17, FxKind.Dust).Fx(24, 24, FxKind.Dust).Fx(31, 38, FxKind.TrailFist).Sword();

        /// <summary>The length of run that ends an arm short of where Nagi thinks he is.</summary>
        static MoveDef RunFor(Fighter f)
        {
            if (f?.opponent == null || Runs.Count == 0) return null;
            float way = Mathf.Abs((f.believesFoeAt ?? f.opponent.Pos.x) - f.Pos.x) - PalmMeets;
            return Runs[Mathf.Clamp(Mathf.RoundToInt(way / RunsBy), 0, Runs.Count - 1)];
        }

        // ---------------------------------------------------------------- the unheard rings
        /// <summary>Nagi kneels and lays the bound bell on the deck: a flat ring that is not heard until it arrives.</summary>
        static MoveDef SilentLow() => new MoveDef(UnheardLow, "Unheard, low", 72)
            .Hold(12, Hands(Kneeling(), 0.44f, 0.62f, -90f, 0.10f, 0.76f))
            .Hold(24, Hands(Kneeling(), 0.44f, 0.60f, -90f, -0.16f, 0.88f))
            .Hold(28, Hands(Kneeling().Chest(-34f), 0.44f, 0.60f, -88f, 0.34f, 0.40f), Ease.OutExpo)
            .Hold(46, Hands(Kneeling().Chest(-34f), 0.44f, 0.60f, -90f, 0.34f, 0.42f))
            .Home(72, Hushed())
            .Tolls(28, NagiRings.Height.Low, 7, () => T.lowSpeed, silent: true)
            .Fx(8, 8, FxKind.Glint).Fx(28, 28, FxKind.Dust).Sword();

        /// <summary>The bound bell drawn up against the breast with both arms. Turned aside, it rings aloud, and Nagi hears nothing else for two seconds.</summary>
        static MoveDef SilentMid() => new MoveDef(Unheard, "Unheard", 72)
            .Hold(12, Hands(Gathered(), 0.24f, 1.18f, -90f, 0.20f, 0.90f))
            .Hold(24, Hands(Gathered(), 0.20f, 1.20f, -90f, -0.20f, 1.00f))
            .Hold(28, Hands(Leaning(), 0.44f, 1.22f, -84f, 0.42f, 0.98f), Ease.OutExpo)
            .Hold(46, Hands(Leaning(), 0.42f, 1.20f, -88f, 0.40f, 0.98f))
            .Home(72, Hushed())
            .Tolls(28, NagiRings.Height.Mid, 7, () => T.midSpeed, silent: true)
            .Fx(8, 8, FxKind.Glint).Sword();

        // ---------------------------------------------------------------- Listening
        internal const int LaysAt = 24;

        /// <summary>One ear and one palm on the deck. If the hush is lifted it is laid again from here. It strikes at nothing, and any blow opens it.</summary>
        static MoveDef Ear() => new MoveDef(Listen, "Listening", 70)
            .Hold(16, Hands(Kneeling().Hip(-0.02f, -0.54f, -12f).Chest(-54f).Head(40f), -0.30f, 0.56f, 220f, 0.50f, 0.14f), Ease.InOutQuad)
            .Hold(52, Hands(Kneeling().Hip(-0.02f, -0.55f, -12f).Chest(-56f).Head(42f), -0.30f, 0.55f, 220f, 0.50f, 0.13f))
            .Home(70, Hushed())
            .Step(LaysAt, f => { if (NagiHush.Of(f) is { MayLay: true } hush) hush.Lay(); })
            .Mark(16, NagiCues.EarToDeck).Fx(16, 16, FxKind.Dust).Sword();

        /// <summary>Nagi has heard him coming, and is up again (<see cref="NagiHush"/>).</summary>
        internal static readonly MoveDef Up = new MoveDef(ListenUp, "Listening", 12).Home(12, Hushed()).Sword();

        /// <summary>
        /// What "found" and "lost" sound like, for whoever plays without sound (<see cref="NagiHush"/> starts them when Nagi stands free): the head snaps round to him and the open palm points; or the head
        /// goes on turning and the palm sinks.
        /// </summary>
        internal static readonly MoveDef Finds = new MoveDef(FoundId, "Found", 16)
                .Hold(4, Hands(Hushed().Chest(-12f).Head(0f), -0.28f, 0.68f, 212f, 0.72f, 1.14f), Ease.OutExpo)
                .Hold(11, Hands(Hushed().Chest(-12f).Head(0f), -0.28f, 0.68f, 212f, 0.72f, 1.14f))
                .Home(16, Hushed()).Sword(),
            Loses = new MoveDef(LostId, "Lost", 24)
                .Hold(8, Hands(Hushed().Chest(-24f).Head(18f), -0.28f, 0.66f, 214f, 0.50f, 0.70f), Ease.InOutQuad)
                .Hold(15, Hands(Hushed().Chest(-25f).Head(20f), -0.28f, 0.66f, 214f, 0.48f, 0.64f))
                .Home(24, Hushed()).Sword();

        // ================================================================ the phase change
        /// <summary>
        /// Taking the Vow (<see cref="PhaseDef.enterMove"/>): the bell is lifted as for the loudest stroke of all, and is not struck. It goes down with its mouth on the stone, both palms on the bronze, and the hush runs
        /// out from there: a ring along the deck to where its edge will stand. The surplice is wound round the bell. Nothing hurts Nagi before that, and whoever has gone quiet by the end of it begins the phase lost.
        /// </summary>
        public static readonly MoveDef Entry = GonryuCues.Beats(new MoveDef(TheVow, "Taking the Vow", 120)
            .Hold(16, Hands(Tall(), 0.24f, 1.68f, 80f, 0.14f, 1.62f), Ease.InOutQuad)
            .Hold(31, Hands(Tall().Chest(12f), 0.20f, 1.72f, 84f, 0.10f, 1.66f))
            .Hold(45, Hands(Kneeling(), 0.46f, 0.62f, -90f, 0.38f, 0.60f), Ease.InOutQuad)
            .Hold(62, Hands(Kneeling(), 0.46f, 0.60f, -90f, 0.38f, 0.56f))
            .Hold(84, Hands(Kneeling(), 0.40f, 0.74f, -90f, 0.10f, 0.92f), Ease.InOutQuad)
            .Hold(104, Hands(Gathered(), -0.10f, 0.80f, 230f, 0.40f, 0.92f), Ease.InOutQuad)
            .Home(120, Hushed())
            .Invuln(0, 84).Armour(0, 120)
            .Step(46, RunsOut)
            .Mark(16, NagiCues.VowLift).Mark(45, NagiCues.VowDown).Mark(46, NagiCues.VowRunsOut).Mark(62, NagiCues.VowCloth).Mark(100, NagiCues.VowSling)
            .Gust(46, new Vector2(2f, 7f), 0.40f).Fx(45, 45, FxKind.Dust).Fx(46, 46, FxKind.Dust).Sword(), 45);

        static void RunsOut(Fighter f)
        {
            NagiHush.Of(f)?.Lay();
            const float from = 0.35f;
            float metres = Mathf.Max(0.5f, T.hushWide * 0.5f - from);
            NagiRings.Of(f)?.Send(NagiRings.Height.Low, 5, T.lowSpeed, from, 1, metres);
            NagiRings.Of(f)?.Send(NagiRings.Height.Low, 5, T.lowSpeed, -from, -1, metres);
        }

        // ================================================================ the kit of it
        /// <summary>Nagi knows where he is.</summary>
        static bool Hears(Fighter self, Fighter kage) => NagiHush.Of(self) is not { Lost: true };

        static void RegisterHush()
        {
            Runs.Clear();
            for (float m = 0f; m <= RunsUpTo + 0.01f; m += RunsBy) Runs.Add(GonryuCues.Beats(Run(m), 29));

            Art(Calm(), 43, 46, 12, 1.5f, 3.6f, 0.4f, Hears).weight = 1.4f;
            Art(Drops(), 28, 30, 5.5, 1.5f, 2.8f, 0.4f, Hears);
            Art(Breath(), 19, 22, 7.5, 1.0f, 2.7f, 0.5f, Hears);
            var run = Art(Run(1.6f), 29, 32, 5.5, 1.3f, 4.2f, 0.4f, Hears);
            run.move.variantFor = RunFor;
            Art(SilentLow(), 24, 28, 5.0, 2.2f, 6.0f, 0.45f, Hears).mayStart = f => NagiRings.Fair(f, 28) && NagiRings.MayToll(f, NagiRings.Height.Low);
            Art(SilentMid(), 24, 28, 5.0, 2.2f, 6.0f, 0.45f, Hears).mayStart = f => NagiRings.Fair(f, 28) && NagiRings.MayToll(f, NagiRings.Height.Mid);
            // laying it again comes before anything else Nagi might want, from where he can't strike at once
            var ear = Art(Ear(), 16, 0, 5.0, 2.0f, 12f, 1f, (self, kage) => NagiHush.Of(self) is { MayLay: true });
            ear.weight = 4f;
            ear.landsLater = false;
        }

        static void StringsOfHush(SubBossTier rung)
        {
            rung.Chain(DeadCalm);               // nothing follows the signature, nor an ear on the deck
            rung.Chain(Listen);
            rung.Chain(LongBreath);
            rung.Chain(WhereYouStood);          // Nagi has run past him and listens
            rung.Chain(Plummet, LongBreath, UnheardLow);
            rung.Chain(Unheard, WhereYouStood, UnheardLow);
            rung.Chain(UnheardLow, Unheard, Plummet);
            rung.Chain(BeStill, Unheard, UnheardLow, DeadCalm);
        }
    }
}
