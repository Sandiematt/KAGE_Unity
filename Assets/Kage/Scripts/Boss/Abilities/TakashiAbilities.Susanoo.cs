using System.Collections.Generic;
using UnityEngine;
using static Kage.TakashiCues;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// The Echo Susanoo, Takashi's second phase. He presses with his hands from up close, and the giant round him strikes late, huge and where Kage has to stand to fight him. Nothing of the giant's is a
    /// fighter: each great blow is a <see cref="HazardDef"/> that warns over exactly what it strikes and is there on a frame of his move (<see cref="Great"/>), or a wave that runs on as a projectile.
    /// <para>
    /// A hazard is never parried (Fighter.Parry.cs), and these have to be. So the hazard carries only the warning, the place and the frames, and the blow is delivered here as something thrown that may be
    /// parried (<see cref="Strikes"/>), by the same road as Akari's rings. It costs the thrower nothing by itself: what a parry does to the giant is <see cref="TitanWatch.Parried"/>.
    /// </para>
    /// Three of them no parry stops, and each says so beforehand: the slam of the heaven-splitter and the grasp with a crimson and gold glint, the wave of the eclipse with the black core that draws the light in.
    /// </summary>
    public static partial class TakashiAbilities
    {
        /// <summary>What the giant strikes with, by the move it belongs to.</summary>
        public const string RibBurst = SovereignPressure + ".burst", TitanSweep = Tsunami + ".sweep", TitanCrest = Tsunami + ".crest", TitanFist = TitanGauntlet + ".fist", TitanBlade = HeavenSplitter + ".blade",
            TitanFissure = HeavenSplitter + ".fissure", BlackWave = EclipseBeam + ".wave", TitanHand = TitanGrasp + ".hand", TrapFist = ColossalTrap + ".fist", FarRake = TitanSwipe + ".far", NearRake = TitanSwipe + ".near",
            OpeningWave = Awakening + ".wave";

        // ================================================================ what the giant strikes with
        // Posture: Kage has 60, and in this phase a blow of 14 is one of 30. Guarding one great blow costs him two thirds of it, the burst of the ribs nearly all; the second one breaks him.
        static HitWindow Weight(int dmg, HitLevel level, Vector2 push, StrikeVector way, float posture, bool down = true, int stun = 32, int stop = 12, float shake = .5f) => new()
        {
            dmg = dmg, level = level, kb = push, strikeVector = way, postureMul = posture, knockdown = down, stun = stun, hitstop = stop, shake = shake, heavy = true,
        };

        /// <summary>A great blow: it warns for so many frames of the move that lays it, lives for so many of the fight, and never comes when he has been knocked out of that move first.</summary>
        static HazardDef Great(string id, int warns, int lives, Vector2 box, HitWindow hit, string mark, string strikes) => new()
        {
            id = id, telegraphFrames = warns, withMove = true, endsWithMove = true, strikeFrames = lives, size = box, hit = hit, noHit = true, touch = Strikes, telegraphCue = mark, strikeCue = strikes,
        };

        /// <summary>One great blow meets whoever stands in it, once. Whoever rolls through it is asked again on its next frame.</summary>
        static void Strikes(Hazard h, Fighter who)
        {
            if (h.Owner == null) return;
            var met = h.Tag as List<Fighter>;
            if (met != null && met.Contains(who)) return;
            var w = h.Def.hit;
            float away = who.Pos.x == h.Owner.Pos.x ? h.Owner.facing : Mathf.Sign(who.Pos.x - h.Owner.Pos.x);
            var info = new HitInfo
            {
                attacker = h.Owner, w = w, dmg = DamageCalc.For(h.Owner, who, w.dmg, false, false), kb = new Vector2(w.kb.x * away, w.kb.y), zone = HitZone.Body,
                contact = new Vector2(who.Pos.x - away * .22f, who.Pos.y + Mathf.Min(1.15f, h.Def.size.y * .8f)), moveId = h.Def.id, window = -1, origin = HitOrigin.Projectile, parryable = true,
            };
            var outcome = ExternalHit.Deliver(h.Owner, who, info, out var result);
            if (outcome == ExternalHit.Outcome.Missed) return;
            if (met == null) h.Tag = met = new List<Fighter>();
            met.Add(who);
            TitanWatch.Of(h.Owner).Landed(h.Def.id, who, info.contact, result);
        }

        static ProjectileDef Breaker() => new()
        {
            id = TitanCrest, hit = Weight(12, HitLevel.Mid, new Vector2(4.6f, 2.2f), StrikeVector.Mid, .95f, stop: 10), speed = 8.6f, groundWave = true, radius = .40f, lifeFrames = 74, maxHits = 1,
            samples = new[] { new Vector2(0f, .40f), new Vector2(.12f, .95f) }, flightCue = CrestRuns, endCue = CrestBreaks, parryable = true,
            // whoever the blade has met has had his share of it
            canHit = (p, t) => t is not Fighter k || TitanWatch.Of(p.Owner).MayMeet(TitanSweep, k),
            onHit = (p, t, result) => { if (t is Fighter k) TitanWatch.Of(p.Owner).Landed(TitanCrest, k, p.Position + Vector2.up * .9f, result); },
        };

        static ProjectileDef Molten() => new()
        {
            id = TitanFissure, hit = Weight(11, HitLevel.Low, new Vector2(2.0f, 4.2f), StrikeVector.Low, .90f, stop: 9), speed = 8.2f, groundWave = true, radius = .20f, lifeFrames = 66, maxHits = 1,
            samples = new[] { new Vector2(0f, .18f) }, flightCue = FissureRuns, endCue = FissureEnds, parryable = true,
            canHit = (p, t) => t is not Fighter k || TitanWatch.Of(p.Owner).MayMeet(TitanBlade, k),
            onHit = (p, t, result) => { if (t is Fighter k) TitanWatch.Of(p.Owner).Landed(TitanFissure, k, p.Position + Vector2.up * .3f, result); },
        };

        // ================================================================ the entry
        /// <summary>Kagami-Susanoo: he folds together, and the giant is thrown open round him out of light. The wave of it pushes and does not hurt.</summary>
        static MoveDef Awakens() => new MoveDef(Awakening, "Kagami-Susanoo", 150)
            .Key(20, Hands(Deep().Chest(-44f).Head(-10f), .12f, 1.02f, .20f, .96f), Ease.InOutQuad).Key(56, Hands(Deep().Hip(.02f, -.46f, -12f).Chest(-52f).Head(-16f), .10f, .94f, .18f, .90f))
            .Key(62, Hands(Tall().Chest(26f).Head(-26f), -.46f, 1.30f, .56f, 1.36f), Ease.OutExpo).Key(98, Hands(Tall().Chest(28f).Head(-28f), -.50f, 1.34f, .58f, 1.40f))
            .Key(132, Sheathed(), Ease.InOutQuad).Key(150, Sheathed())
            .Invuln(0, 150).NoPush(0, 60).TrueTime()
            .Step(1, f => TakashiSusanoo.Raise(f, 62))
            .Hazard(62, new HazardDef
            {
                id = OpeningWave, telegraphFrames = 0, strikeFrames = 4, size = new Vector2(8.4f, 3.2f), telegraphCue = Silent(Awakening + ".laid"), strikeCue = Silent(Awakening + ".pushes"),
                hit = new HitWindow { dmg = 0, level = HitLevel.Unblockable, kb = new Vector2(8.2f, 2.0f), stun = 30, hitstop = 8, shake = .7f, heavy = true },
            }, 0f)
            .Gust(62, new Vector2(0f, 16f), .5f);

        // ================================================================ up close
        /// <summary>Sovereign Pressure: his fists come in, the ribs of the giant light, and everything round him is thrown out. It costs a guard more than anything else he has.</summary>
        static MoveDef Pressure() => new MoveDef(SovereignPressure, "Sovereign Pressure", 88)
            .Key(20, Hands(Deep().Chest(-30f), .16f, 1.10f, .24f, 1.04f), Ease.InOutQuad).Key(30, Hands(Deep().Hip(.02f, -.44f, -6f).Chest(-36f), .14f, 1.06f, .22f, 1.00f))
            .Key(34, Hands(Wide().Chest(16f).Head(-14f), -.40f, 1.26f, .50f, 1.30f), Ease.OutExpo).Key(46, Hands(Wide().Chest(16f).Head(-14f), -.40f, 1.24f, .50f, 1.28f))
            .Key(88, Sheathed(), Ease.InOutQuad)
            .Unflinching(6, 42)
            .Hazard(8, Great(RibBurst, 26, 8, new Vector2(3.8f, 2.4f), Weight(11, HitLevel.Mid, new Vector2(7.2f, 1.4f), StrikeVector.Mid, 1.5f, down: false, stun: 28), TitanMark, RibsBurst), 0f)
            .Gust(34, new Vector2(0f, 12f), .3f);

        /// <summary>Titan Gauntlet: his fist, and eighteen frames after it the giant's, through the whole lane. Who parries the first never sees the second.</summary>
        static MoveDef Gauntlet() => new MoveDef(TitanGauntlet, "Titan Gauntlet", 112)
            .Key(8, Hands(Coiled(), -.20f, 1.16f, .22f, 1.16f), Ease.OutQuad).Key(14, Hands(Coiled(), -.24f, 1.16f, .18f, 1.16f))
            .Key(18, Hands(Driven(), .60f, 1.02f, -.04f, 1.08f), Ease.OutExpo).Key(34, Hands(Driven(), .58f, 1.02f, -.06f, 1.08f)).Key(40, Hands(Driven().Chest(-26f), .66f, 1.04f, -.10f, 1.06f), Ease.OutExpo)
            .Key(70, Hands(Driven(), .50f, 1.00f, -.02f, 1.02f)).Key(112, Sheathed(), Ease.InOutQuad)
            .Travel(8, 18, .30f)
            .Blow(18, 22, HitLevel.Mid, 5, .78f, 1.20f, StrikeVector.Thrust, last: false, push: 1.4f)
            .Armour(22, 42)
            .Hazard(14, Great(TitanFist, 26, 5, new Vector2(4.3f, 1.8f), Weight(14, HitLevel.Mid, new Vector2(6.4f, 1.8f), StrikeVector.Thrust, .88f), TitanMark, TitanPunches), 2.65f)
            .Gust(18, new Vector2(7f, 0f), .14f).Gust(40, new Vector2(12f, 0f), .26f);

        /// <summary>Close, then Colossal: an elbow, and for whoever guards it the fist out of the sky. It hangs there either way, and only falls on a guard. Roll behind him, or meet it.</summary>
        static MoveDef Trap() => new MoveDef(ColossalTrap, "Close, then Colossal", 108)
            .Key(9, Hands(Coiled(), -.18f, 1.18f, .12f, 1.34f), Ease.OutQuad).Key(13, Hands(Coiled(), -.18f, 1.18f, .08f, 1.36f))
            .Key(17, Hands(Driven(), -.10f, 1.10f, .34f, 1.34f), Ease.OutExpo).Key(32, Hands(Driven(), -.10f, 1.10f, .32f, 1.32f)).Key(38, Hands(Deep().Chest(-34f), .20f, .80f, .40f, .82f), Ease.InQuad)
            .Key(66, Hands(Deep().Chest(-30f), .18f, .82f, .38f, .84f)).Key(108, Sheathed(), Ease.InOutQuad)
            .Travel(9, 17, .24f)
            .Blow(17, 20, HitLevel.High, 6, .58f, 1.52f, StrikeVector.Mid, last: false, posture: .7f, push: .4f, radius: .15f)
            .Armour(20, 40)
            .Step(1, f => TitanWatch.Of(f).Guarded = false)
            .Hazard(12, Great(TrapFist, 26, 4, new Vector2(2.3f, 2.6f), Weight(15, HitLevel.Overhead, new Vector2(3.4f, 1.6f), StrikeVector.HighOverhead, .80f), TitanMark, TitanPunches), .95f)
            .Step(23, f => { if (!TitanWatch.Of(f).Guarded) TitanWatch.Of(f).CallOff(TrapFist); })
            .Gust(38, new Vector2(2f, -12f), .24f);

        /// <summary>The Hands of the Dead: the far hand rakes across and drags him in, the near one comes back and throws him out. High enough to take him out of the air.</summary>
        static MoveDef Rakes() => new MoveDef(TitanSwipe, "The Hands of the Dead", 104)
            .Key(14, Hands(Coiled(), -.36f, 1.34f, .10f, 1.10f), Ease.InOutQuad).Key(27, Hands(Coiled(), -.40f, 1.38f, .08f, 1.10f)).Key(32, Hands(Driven(), .60f, 1.04f, .04f, 1.06f), Ease.OutExpo)
            .Key(40, Hands(Driven(), .58f, 1.02f, -.14f, 1.14f)).Key(52, Hands(Driven().Chest(-8f), .10f, 1.04f, -.38f, 1.30f), Ease.InOutQuad).Key(58, Hands(Driven().Chest(-26f), -.04f, 1.02f, .60f, .96f), Ease.OutExpo)
            .Key(72, Hands(Driven(), -.02f, 1.00f, .54f, .94f)).Key(104, Sheathed(), Ease.InOutQuad)
            .Armour(8, 60)
            .Hazard(6, Great(FarRake, 26, 5, new Vector2(3.9f, 2.7f), Weight(11, HitLevel.Mid, new Vector2(-2.2f, .6f), StrikeVector.Mid, .70f, down: false, stun: 30, stop: 9), TitanMark, HandRakes), 2.35f)
            .HazardAlso(32, Great(NearRake, 26, 5, new Vector2(3.9f, 2.3f), Weight(12, HitLevel.Mid, new Vector2(6.0f, 2.2f), StrikeVector.Mid, .80f), TitanMark, HandRakes), 1.35f)
            .Gust(32, new Vector2(10f, 2f), .24f).Gust(58, new Vector2(10f, 2f), .24f);

        // ================================================================ the lane
        /// <summary>Tidal Tsunami Cleave: the great blade goes back, light swells on it for 26 frames, and it comes round over four and a half metres with the sea behind it. What breaks off it runs on.</summary>
        static MoveDef Cleaves() => new MoveDef(Tsunami, "Tidal Tsunami Cleave", 128)
            .Key(6, Hands(Coiled(), .02f, 1.10f, .14f, 1.10f), Ease.OutQuad).Key(26, Hands(Coiled().Chest(20f), -.34f, 1.44f, -.24f, 1.40f), Ease.InOutQuad).Key(50, Hands(Coiled().Hip(-.12f, -.28f, 9f).Chest(24f), -.38f, 1.48f, -.28f, 1.44f))
            .Key(56, Hands(Driven().Chest(-28f), .58f, 1.00f, .52f, .96f), Ease.OutExpo).Key(70, Hands(Deep().Chest(-36f), .50f, .78f, .44f, .74f)).Key(96, Hands(Deep().Chest(-34f), .44f, .76f, .40f, .74f))
            .Key(128, Sheathed(), Ease.InOutQuad)
            .Armour(20, 60)
            .Mark(28, TitanSwell)
            .Hazard(28, Great(TitanSweep, 26, 8, new Vector2(4.3f, 2.1f), Weight(15, HitLevel.Mid, new Vector2(6.0f, 2.4f), StrikeVector.Mid, .86f), TitanMark, TitanSweeps), 2.4f)
            .Throw(60, Breaker(), new Vector2(4.5f, 0f))
            .Gust(54, new Vector2(14f, 1f), .34f);

        /// <summary>Eclipse Core: both arms open, and the black on its breast draws in the light of the whole stage. Then a wave lies level along the lane, no higher than a knee. Roll through it or be over it.</summary>
        static MoveDef Core() => new MoveDef(EclipseBeam, "Eclipse Core", 140)
            .Key(8, Hands(Wide().Chest(10f), -.30f, 1.24f, .42f, 1.28f), Ease.OutQuad).Key(34, Hands(Tall().Chest(16f).Head(-12f), -.52f, 1.44f, .58f, 1.48f), Ease.InOutQuad).Key(57, Hands(Tall().Chest(19f).Head(-14f), -.54f, 1.48f, .60f, 1.52f))
            .Key(62, Hands(Driven(), .56f, 1.10f, .52f, 1.02f), Ease.OutExpo).Key(78, Hands(Driven().Chest(-24f), .56f, 1.08f, .52f, 1.00f)).Key(108, Hands(Deep(), .24f, .92f, .30f, .88f), Ease.InOutQuad).Key(140, Sheathed(), Ease.InOutQuad)
            .Armour(20, 76)
            .Mark(34, CoreDraws)
            .Hazard(34, Great(BlackWave, 28, 8, new Vector2(12f, .64f), Weight(16, HitLevel.Unblockable, new Vector2(6.8f, 2.6f), StrikeVector.Mid, 1f), TitanMarkWave, CoreWave), 6.7f)
            .Gust(36, new Vector2(-7f, 2f), .4f).Gust(62, new Vector2(15f, 0f), .4f);

        // ================================================================ the leap
        /// <summary>How high he is over the deck at a frame of the leap: three metres up at 38, a breath there, and down with everything they weigh.</summary>
        internal static float LeapHeight(float frame)
        {
            const float top = 3f;
            if (frame <= 18f || frame >= 59f) return 0f;
            if (frame < 38f) return top * Mathf.Sin((frame - 18f) / 20f * Mathf.PI * .5f);
            float fall = Mathf.Clamp01((frame - 47f) / 12f);
            return top * (1f - fall * fall);
        }

        /// <summary>The body is given the speed that has it at its height by the end of this step (as Fighter.VaultStep).</summary>
        static void Leaps(Fighter f)
        {
            float dt = Time.fixedDeltaTime, want = f.Floor + LeapHeight(f.MoveTime + f.PlaybackRate);
            var v = f.rb.linearVelocity;
            v.y = (want - f.rb.position.y) / dt - Physics2D.gravity.y * f.rb.gravityScale * dt;
            f.rb.linearVelocity = v;
        }

        /// <summary>Lays what strikes out of the leap. He is in the air by then, and its place is the deck under him: <see cref="MoveDef.Hazard"/> would lay it at his feet.</summary>
        static void Lays(Fighter f, int laid, HazardDef def) =>
            Hazard.Spawn(f.ctx, f, def, new Vector2(f.Pos.x + f.facing * 3.4f, f.Floor), Mathf.Max(1, Mathf.CeilToInt((laid + def.telegraphFrames - f.MoveTime) / Mathf.Max(.1f, f.PlaybackRate) - 1e-3f)));

        /// <summary>Heaven-Splitting Drop: they leave the deck together, and the blade comes straight down where it was marked. Out of the cut two molten seams run left and right along the whole deck.</summary>
        static MoveDef Drop()
        {
            HazardDef blade = Great(TitanBlade, 30, 4, new Vector2(4.2f, 3.0f), Weight(16, HitLevel.Unblockable, new Vector2(3.2f, 3.0f), StrikeVector.HighOverhead, 1f, stop: 14, shake: .8f), TitanMarkRed, TitanCleaves), line = new HazardDef { id = TitanFissure + ".line", telegraphFrames = 34, withMove = true, endsWithMove = true, strikeFrames = 1, size = new Vector2(17f, .38f), noHit = true, telegraphCue = TitanMarkCrack, strikeCue = FissuresOpen };
            var m = new MoveDef(HeavenSplitter, "Heaven-Splitting Drop", 152)
                .Key(12, Hands(Deep(), -.20f, .90f, .24f, .88f), Ease.OutQuad).Key(18, Hands(Deep().Hip(.02f, -.50f, -8f), -.26f, .84f, .18f, .82f))
                .Key(28, Hands(Tall().Hip(.04f, 0f, 2f).Chest(6f).LegN(40f, -60f).LegF(10f, -50f), .06f, 1.60f, .14f, 1.62f), Ease.OutQuad).Key(48, Hands(Tall().Hip(.04f, 0f, 8f).Chest(20f).LegN(50f, -80f).LegF(20f, -70f), -.12f, 1.74f, -.04f, 1.76f))
                .Key(59, Hands(Deep().Chest(-42f), .50f, .74f, .56f, .70f), Ease.InQuad).Key(104, Hands(Deep().Hip(.06f, -.50f, -10f).Chest(-40f), .46f, .62f, .52f, .58f))
                .Key(152, Sheathed(), Ease.InOutQuad)
                .Travel(18, 56, 1.60f).NoPush(18, 60).Armour(10, 62)
                .Mark(18, TitanLeaps).Mark(28, TitanGlint)
                .Step(30, f => Lays(f, 30, blade)).Step(30, f => Lays(f, 30, line))
                .Step(64, f =>
                {
                    var seam = Molten();
                    var at = new Vector2(f.Pos.x + f.facing * 2.3f, f.Floor);
                    Projectile.Spawn(f.ctx, f, seam, at, f.facing);
                    Projectile.Spawn(f.ctx, f, seam, at, -f.facing);
                })
                .Gust(20, new Vector2(3f, -9f), .3f).Gust(50, new Vector2(0f, 14f), .24f).Gust(60, new Vector2(4f, 9f), .4f);
            for (int k = 18; k <= 59; k++) m.Step(k, Leaps);
            return m;
        }

        // ================================================================ the grasp
        static MoveDef _reaches, _holds;

        /// <summary>
        /// Titan Grasp: a crimson and gold flash, and the great hand closes on the deck 2.4 metres ahead of him. No guard stops it. Jump it, or be out of the mark. The one that reaches is no throw; when the hand has
        /// somebody in it the one that holds goes on from the same frame (<see cref="Catches"/>), so that it takes what stands in the mark and never whoever stands beside him.
        /// </summary>
        static MoveDef Grasp(bool holds)
        {
            var m = new MoveDef(TitanGrasp, "Titan Grasp", 140)
                .Key(12, Hands(Coiled(), -.14f, 1.14f, .14f, 1.04f), Ease.OutQuad).Key(30, Hands(Coiled().Chest(16f), -.24f, 1.24f, .12f, 1.02f)).Key(36, Hands(Driven().Chest(-16f), .62f, 1.16f, -.08f, 1.00f), Ease.OutExpo);
            if (holds) m.Key(70, Hands(Tall().Chest(8f).Head(-14f), .50f, 1.66f, -.12f, .98f), Ease.InOutQuad).Key(90, Hands(Tall().Chest(10f).Head(-14f), .46f, 1.70f, -.12f, .98f)).Key(100, Hands(Deep().Chest(-40f), .62f, .52f, -.10f, .90f), Ease.InQuad).Key(116, Hands(Deep().Chest(-38f), .60f, .54f, -.10f, .90f));
            else m.Key(72, Hands(Driven().Chest(-20f), .58f, 1.00f, -.06f, .98f));
            m.Key(140, Sheathed(), Ease.InOutQuad).Travel(14, 34, .30f).Armour(8, 42).Gust(36, new Vector2(8f, -2f), .2f);
            if (!holds) return m.Mark(10, TitanGlint).Hazard(10, new HazardDef
            {
                id = TitanHand, telegraphFrames = 26, withMove = true, endsWithMove = true, strikeFrames = 6, size = new Vector2(1.7f, 1.9f), hit = new HitWindow { dmg = 14, level = HitLevel.Unblockable, heavy = true }, noHit = true,
                touch = Catches, telegraphCue = TitanMarkRed, strikeCue = HandCloses,
            }, 2.70f);
            m.Invuln(43, 100).NoPush(36, 104).Mark(70, HandHolds).Mark(100, HandFlings).Gust(96, new Vector2(4f, -12f), .24f);
            m.isThrow = true;
            (m.grabFrame, m.grabTo, m.releaseFrame, m.grabRange, m.throwDmg) = (36, 44, 100, 3.8f, 14);
            (m.carryFrom, m.carryTo, m.carryHeight, m.throwKb) = (2.40f, 2.30f, 2.35f, new Vector2(2.2f, -5f));
            m.whiff = _reaches;
            return m;
        }

        static void Catches(Hazard h, Fighter who)
        {
            var f = h.Owner;
            if (h.Tag != null || f == null || f.move != _reaches || who != f.opponent || !who.CanBeThrown || who.Has(CharacterFlags.NoGrab)) return;
            h.Tag = who;
            f.move = _holds;
        }

        // ================================================================ his kit
        static partial void RegisterSusanoo()
        {
            const int two = EchoSusanoo;
            AwakeningMove = GonryuCues.Beats(Awakens(), 62);
            Shove(two, Pressure(), 32, 1.85f);
            var wave = Art(two, Cleaves(), 52, 7.0, .8f, 6.5f, .7f);
            Art(two, Gauntlet(), 16, 4.6, 0f, 3.4f, .6f).weight = 1.3f;
            var drop = Art(two, Drop(), 56, 9.0, 1.5f, 5.6f, .7f);
            Art(two, Core(), 60, 12.0, 1.5f, 9.0f, .6f).weight = 1.3f;
            _reaches = GonryuCues.Beats(Grasp(false), 34);
            _holds = Grasp(true);
            Art(two, _reaches, 34, 7.0, 1.6f, 3.3f, .7f, (_, kage) => kage != null && kage.Grounded).weight = 2.2f;
            Art(two, Trap(), 15, 4.2, 0f, 1.15f, .6f).weight = 1.3f;
            Art(two, Rakes(), 30, 6.0, 0f, 3.8f, .5f);
            // the crest and the seams are still on their way when he is done
            wave.landsLater = drop.landsLater = true;
            // he is a brawler and mostly stands close: what wants a little room is wanted the more when there is some
            (wave.weight, drop.weight) = (1.7f, 2f);
            foreach (string id in MartialInSusanoo) if (AbilityCatalog.Get(id) != null) Also(two, id);
        }
    }
}
