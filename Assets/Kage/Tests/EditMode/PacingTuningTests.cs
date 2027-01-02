using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// The pacing numbers (SAN-110, ADR-0010): the one shared health scale, the per-character health multipliers that tune each foe's
    /// time-to-kill, and the guarantee that nothing else moved: every foe's damage, defence and speed multipliers are still the JS table's and
    /// every move's damage is the one recorded before the pacing pass.
    /// </summary>
    public class PacingTuningTests
    {
        [TearDown]
        public void TearDown() => Tuning.ClearOverrides();

        /// <summary>The per-foe health multipliers the pacing report (PacingReportTests) tuned. Every other character stays at 1.</summary>
        static readonly Dictionary<string, float> Multipliers = new Dictionary<string, float>
        {
            { "hollow_shade", 1.4f }, { "order_footman", 1.8f }, { "order_runner", 1.75f }, { "order_chainthrower", 1.45f },
            { "order_shieldbearer", 1.35f }, { "hollow_flicker", 2.5f }, { "order_ironclad", 1.25f }, { "hollow_husk", 1.4f },
            { "hollow_ward", 1.35f }, { "hollow_mimic", 1.6f },      // SAN-159, by analogy (the Shieldbearer's guard, the Chainthrower's range); PlayMode pacing report not run
            // 2026-12-13 (owner): retuned after the combat-improvement pass moved the pacing report (docs/adr/0010, implementation notes)
            { "kuroe", 1.05f }, { "garan", 1.0f }, { "hisame", 1.74f }, { "shiden", 1.75f }, { "raikon", 2.6f },
            { "tsugumi", 2.40f }, { "sayo", 2.20f }, { "utsushi", 2.80f }, { "kasane", 2.60f },
            { "akari", 4.16f },     // Act II boss, half again Raikon's health (2026-12-06), checked against Raikon in Act2StretchesTests
            // Act III (SAN-358), and Act IV as it was balanced on paper (2027-01-02)
            { "order_guard", 0.7f }, { "order_halberdier", 0.6f }, { "order_stalker", 0.85f }, { "order_powder", 1.5f }, { "order_mute", 1.1f }, { "order_mirror", 0.75f }, { "order_lamp", 0.8f }, { "order_dancer", 1.45f }, { "order_breaker", 0.65f },
            { "gonryu", 3f }, { "shizune", 3f }, { "moro", 3f }, { "nagi", 3.05f }, { "soma", 3.05f }, { "takashi", 4.2f },
            { "hollow_raikon", 4.2f }, { "hollow_akari", 4.5f }, { "hollow_takashi", 4.5f }, { "corrupted_rem", 5.7f },
            { "hollow_stalker", 1.25f }, { "hollow_dancer", 2.7f }, { "hollow_halberdier", 0.82f }, { "hollow_mute", 1.5f }, { "hollow_breaker", 0.9f },
            { "young_kage", 1.5f }, { "young_rem", 1.5f },      // the brothers' spar is fought until a bar is empty (GameRules.Spar.cs)
        };

        static readonly string[] Foes =
        {
            "hollow_tutorial", "hollow_shade", "order_footman", "order_runner", "order_chainthrower", "order_shieldbearer", "hollow_flicker",
            "order_ironclad", "hollow_husk", "hollow_ward", "hollow_mimic", "kuroe", "garan", "hisame", "shiden", "raikon", "tsugumi", "sayo", "utsushi", "kasane",
            "order_guard", "order_halberdier", "order_stalker", "order_powder", "order_mute", "order_mirror", "order_lamp", "order_dancer", "order_breaker", "gonryu", "shizune", "moro", "nagi", "soma", "takashi",
            "hollow_raikon", "hollow_akari", "hollow_takashi", "hollow_stalker", "hollow_dancer", "hollow_halberdier", "hollow_mute", "hollow_breaker", "corrupted_rem",
        };

        [Test]
        public void The_shared_health_scale_keeps_Kages_fresh_save_health_at_100()
        {
            Assert.AreEqual(100.0 / 232.0, Tuning.Get<HealthTuning>().healthScale, 1e-9);
            Assert.AreEqual(100f, KageCharacter.Def(GameRules.DefaultSave(false)).MaxHealth(), 1e-3);
        }

        [Test]
        public void Every_foes_health_is_its_JS_health_times_its_multiplier_times_the_shared_scale()
        {
            double scale = Tuning.Get<HealthTuning>().healthScale;
            foreach (var id in Foes)
            {
                float mul = Multipliers.TryGetValue(id, out var m) ? m : 1f;
                var d = CharacterDef.FromJs(id);
                Assert.AreEqual(mul, d.healthMul, 1e-6, id + " multiplier");
                Assert.AreEqual(JsTables.Enemy(id).Hp * mul * scale, d.MaxHealth(), 1e-3, id + " health");
            }
        }

        [Test]
        public void Only_characters_with_a_tuned_multiplier_have_one()
        {
            foreach (var kv in Tuning.Get<HealthTuning>().multipliers)
                Assert.IsTrue(Multipliers.ContainsKey(kv.id), kv.id + " has a multiplier in health.json that this table does not know");
            Assert.AreEqual(1f, KageCharacter.Def(GameRules.DefaultSave(false)).healthMul, "Kage is never scaled by a multiplier");
        }

        [Test]
        public void No_damage_defence_or_speed_multiplier_of_a_foe_moved_off_the_JS_table()
        {
            foreach (var id in Foes)
            {
                var d = CharacterDef.FromJs(id);
                var js = JsTables.Enemy(id);
                Assert.AreEqual((float)js.Dmg, d.damageMul, 1e-6, id + " damage");
                Assert.AreEqual((float)js.Def, d.defense, 1e-6, id + " defence");
                Assert.AreEqual((float)js.Speed, d.speedMul, 1e-6, id + " speed");
            }
        }

        // ---------------- move damage did not change ----------------

        /// <summary>Every hit window's damage of every weapon family's moves and every registered character's abilities, as one text.</summary>
        static string DamageSignature()
        {
            var lines = new List<string>();
            foreach (var id in CharacterCatalog.Ids) CharacterCatalog.Get(id);
            var sets = new MoveSets();
            void Add(string owner, MoveDef m)
            {
                if (m == null) return;
                lines.Add($"{owner}|{m.id}|" + string.Join(",", m.hits.Select(h => $"{h.from}-{h.to}:{h.dmg}")));
            }
            foreach (var fam in new[] { "katana", "twin", "spear", "chain", "cleaver", "fists", "tachi" })
            {
                var set = sets.Get(fam);
                if (set == null) continue;
                foreach (var m in set.All) Add(fam, m);
            }
            foreach (var id in CharacterCatalog.Ids)
                foreach (var a in CharacterCatalog.Get(id).abilities ?? new List<string>())
                    Add("ability:" + a, AbilityCatalog.Get(a)?.move);
            lines.Sort(System.StringComparer.Ordinal);
            return string.Join("\n", lines.Distinct());
        }

        static string Fnv(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (var c in Encoding.UTF8.GetBytes(s)) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        // SAN-118 cleave rework (+ katana|airCleave|10-17:12) + Raikon Ascendant & Act I sub-boss martial abilities; no weapon-family or prior ability damage changed.
        // The Lightning Ascendant expansion (2026-11-27) adds nine abilities' lines only; the signature without them still hashes to the old 4ee367fd82c0cc64.
        // The reference kata (2026-11-27, the contact-matched parry pass) add four moves' lines only (katana and tachi crownWheel and tameCut);
        // the signature without them still hashes to the old 426889ffedf59f2e.
        // The chain / cleaver / spear rework (2026-11-27, owner-approved re-bless): new chain.cyclone 18-25:12, chain.dashHook 7-13:9,
        // spear.crescentCleave 12-18:12, spear.dashSkewer 7-14:10, spear.twinFang 8-11:5,15-20:6; changed chain.crescentLift 5-10:8 -> 6-10:5,8-14:7,
        // chain.graveHook 8-13:7 -> 8-14:7, chain.groundHook 8-13:4 -> 8-13:5, chain.pull 8-14:4 -> 8-13:4,20-24:7, chain.reap 7-11:7 -> 6-10:7,
        // chain.reapUp 6-11:7 -> 7-11:7, cleaver.charge 16-32:14 -> 17-26:15, cleaver.hack 11-16:8 -> 10-15:9, cleaver.hack2 12-17:9 -> 11-17:10,
        // cleaver.lowHack 10-15:7 -> 10-15:8, cleaver.slam 31-40:26 -> 27-36:26, cleaver.sweep 23-32:16 -> 22-30:16, spear.lunge 9-18:11 -> 10-20:12,
        // spear.sweep 10-16:8 -> 10-17:8, spear.vault 8-16:8 -> 8-17:9, and Shiden's chargingThrust 35-106:11 -> 35-106:12. Nothing else moved.
        // The Back + Weapon counters for the spear, chain sickle and cleaver (2026-11-27) and Mumei's Mikazuki rage art add seven moves' lines only
        // (spear.counterGuard/counterThrust 2-7:12, chain.counterGuard/counterReap 2-7:11, cleaver.counterGuard/counterHack 3-8:14, katana mikazuki);
        // the signature without them still hashes to the old 2979bded56742b6a.
        // The sub-bosses' second martial moves (2026-12-01) add eight moves' lines only: garan.hammerDrop 15-19:3,42-46:7 and faultSteps (no blow of its own),
        // hisame.partingFan 13-17:3 and rainScissors 16-20:5,36-40:6, kuroe.quillReversal 16-19:3,33-37:5 and crossedSeal (none), shiden.stormFurrow 16-21:4
        // and yieldingPoint 27-33:6; the signature without them still hashes to the old 95d206569737fb23.
        // Tsugumi, the first Act II sub-boss (SAN-163), adds five abilities' lines only (courierStep, lunge, tsugumi.dashCut, tsugumi.risingKnife,
        // tsugumiFan); the signature without them still hashes to the old a00470c31e91ea8c.
        // SAN-164 adds eight ability lines only: halfFang, counterStance, sayoSlowHand, sayo.overhead, sayo.dashCut, sayo.risingCut, sayo.pocketCuts and
        // sayo.kaeshi; the signature without them still hashes to the old a00470c31e91ea8c.
        // Together (act2-migration): without Tsugumi's five lines the hash is Sayo's 1433289be37cd956, without Sayo's eight it is Tsugumi's 5c6db372ca51223e.
        // SAN-166 (Kasane) adds five ability lines only: kasaneChain, ledgerFang, ledgerStep, kasane.weightFlick and kasane.overheadHook (the reaps ride
        // on the chain moves' onContact); the signature without them still hashes to the Tsugumi + Sayo ad958ac5ea5f655a.
        // Akari's war fans (2026-12-04) add one ability line only: akari.petalWaltz 16-20:3,26-30:3,36-40:3,47-51:6 (her fan cuts are the twin
        // family's own); the signature without it still hashes to the old dc27c1b283c4d8fd.
        // Akari's boss fight (2026-12-05, docs/akari-fans-combat.md) adds 37 ability lines only (akari.fan1..fan4 and their directional cuts, fanAir,
        // fanCounter, tell/tellShort, and every signature: twinFang, smokeStep, blink, poisonKunai, shadowFlip, blossomArc, returningBloom, falseOpening,
        // petalStorm, kunaiFan, aerialDive, poisonTrap, petalBurst, lotusBind, petalCross, phantomDash, thousandCuts, petalTornado, mirrorClones,
        // akariSweep, akariCross(Evade), akariKawarimi, akariSkyKunai, risingFang); the signature without them still hashes to the old e3b471afcc6dd3d2.
        // 2026-12-13 (owner): Akari's combat is designed without the five war-fan pattern moves, which never reached the code, so the
        // hash is the one from before they were counted.
        // The combat swarm (2026-12-21) adds 26 ability lines (akari.hazyMoon/peonyWheel/skywardBloom/springGale, chainthrower.snare,
        // garan.gateLift/ironReap, hisame.rainLift/thunderFold, husk.slam, ironclad.sunder, kasane.auditSlam/ledgerSweep, kuroe.inkUndertow/
        // marginStroke, raikon.kabutoWari/raijinCoil/raikoThrust/thunderProcession, sayo.mistSweep/quietPierce, shiden.forkedBolt/gateSplitter,
        // shieldbearer.bash, tsugumi.backstepToss/glassScissor) and changes two: akari.petalWaltz's closer 47-51:6 -> 47-51:7 (now fixed JS
        // damage like the rest of her kit) and halfFang 35-38:4,47-50:6 -> 35-39:4,47-51:6 (its lunge reaches the window). Without those, the
        // signature still hashes to the old 2a584aebe1302153. Utsushi's two new lines are in the utsushi list above.
        // SAN-172 (2026-12-22) removes the rage arts, so Mumei's katana|mikazuki| line only; with it put back the signature still hashes to the old
        // be1026dc1a4f1fb5.
        // SAN-183 (2026-12-22) retimes Kuroe from her drawings. Her eight lines are listed below instead of hashed, as a sub-boss who gets moves of
        // his own will have his; with her old eight put back the signature still hashes to the old 3be85a6f1d0e7936.
        // SAN-185 (2026-12-23) retimes Hisame from her drawings: her ten lines are listed below too. With her old ten put back the signature still
        // hashes to the old 01f8e7e61fe0fa74. Changed: kasumiMai 40-48:6 -> 40-45:6, rainScissors 16-20:5 -> 17-20:5, partingFan + 36-39:2.
        // SAN-186 (2026-12-23) retimes Shiden from his drawings: his eleven lines are listed below too. With his old eleven put back the signature
        // still hashes to the old bc2e8684caf202d4. Changed: forkedBolt 40-46:7 -> 40-44:7, makiOtoshi 43-49:6 -> 43-47:6, sojutsuSweep 35-40:6 -> 35-39:6,
        // stormFurrow 16-21:4 -> 19-24:5, yieldingPoint 27-33:6 -> 26-30:6.
        // The drawings pass (2026-12-23, docs/combat-nine-sols.md) moves the windows of the spear, cleaver, twin and tachi families onto their clips. The damage
        // of every blow is the same, checked line by line against MoveFrameData.txt from before it. The hash holds the frames too, so it was 7d51b84147458ffa.
        // SAN-214 (2026-12-25) gives Act II's four sub-bosses fights of their own (docs/act2-sprite-moves). Their lines are listed below, and OldActTwo holds the 24 they had
        // in the hash, so that it still stands for everybody else: Kage's families, Act I and Akari.
        const string DamageHash = "75395a5c059205bc";

        /// <summary>What Tsugumi, Sayo and Kasane had in the hash before SAN-214. Utsushi's lines and the shoves never were in it.</summary>
        static readonly string[] OldActTwo =
        {
            "ability:counterStance|counterStance|",
            "ability:courierStep|courierStep|34-53:6",
            "ability:halfFang|halfFang|35-39:4,47-51:6",
            "ability:kasane.auditSlam|kasane.auditSlam|34-39:8",
            "ability:kasane.ledgerSweep|kasane.ledgerSweep|20-25:6",
            "ability:kasane.overheadHook|kasane.overheadHook|22-27:7",
            "ability:kasane.weightFlick|kasane.weightFlick|16-20:4",
            "ability:kasaneChain|kasaneChain|30-34:6",
            "ability:ledgerFang|ledgerFang|30-34:5,42-46:8",
            "ability:ledgerStep|ledgerStep|42-47:6",
            "ability:lunge|tsugumi.lunge|25-39:12",
            "ability:sayo.dashCut|sayo.dashCut|24-27:9",
            "ability:sayo.kaeshi|sayo.kaeshi|14-17:10",
            "ability:sayo.mistSweep|sayo.mistSweep|19-23:8",
            "ability:sayo.overhead|sayo.overhead|23-26:12",
            "ability:sayo.pocketCuts|sayo.pocketCuts|11-14:5,23-26:6",
            "ability:sayo.quietPierce|sayo.quietPierce|23-28:11",
            "ability:sayo.risingCut|sayo.risingCut|13-16:8",
            "ability:sayoSlowHand|sayoSlowHand|38-41:8",
            "ability:tsugumi.backstepToss|tsugumi.backstepToss|",
            "ability:tsugumi.dashCut|tsugumi.dashCut|21-31:6",
            "ability:tsugumi.glassScissor|tsugumi.glassScissor|19-23:6,31-36:9",
            "ability:tsugumi.risingKnife|tsugumi.risingKnife|8-15:6",
            "ability:tsugumiFan|tsugumiFan|",
        };

        /// <summary>What Akari had in the hash while she fought with the fans of December (docs/akari-fans-combat.md). Her four later patterns and her shove never were in it.</summary>
        static readonly string[] OldAkari =
        {
            "ability:akari.aerialDive|akari.aerialDive|",
            "ability:akari.akariCrossEvade|akari.akariCrossEvade|24-28:6",
            "ability:akari.akariCross|akari.akariCross|41-45:6",
            "ability:akari.akariKawarimi|akari.akariKawarimi|34-39:9",
            "ability:akari.akariSkyKunai|akari.akariSkyKunai|",
            "ability:akari.akariSweep|akari.akariSweep|20-28:3,32-37:7",
            "ability:akari.blink|akari.blink|",
            "ability:akari.blossomArc|akari.blossomArc|26-33:10,38-45:6",
            "ability:akari.falseOpening|akari.falseOpening|",
            "ability:akari.fan1Fwd|akari.fan1Fwd|4-8:4",
            "ability:akari.fan1|akari.fan1|3-6:4",
            "ability:akari.fan2DiagDown|akari.fan2DiagDown|4-8:5",
            "ability:akari.fan2|akari.fan2|3-6:4",
            "ability:akari.fan3Up|akari.fan3Up|4-7:4,11-14:4",
            "ability:akari.fan3|akari.fan3|3-6:4",
            "ability:akari.fan4DiagUp|akari.fan4DiagUp|4-8:5",
            "ability:akari.fan4|akari.fan4|3-6:5",
            "ability:akari.fanAir|akari.fanAir|11-17:6",
            "ability:akari.fanCounter|akari.fanCounter|2-7:11",
            "ability:akari.hazyMoon|akari.hazyMoon|",
            "ability:akari.kunaiFan|akari.kunaiFan|",
            "ability:akari.lotusBind|akari.lotusBind|",
            "ability:akari.mirrorClones|akari.mirrorClones|",
            "ability:akari.peonyWheel|akari.peonyWheel|20-24:4,29-33:4,42-47:7",
            "ability:akari.petalBurst|akari.petalBurst|",
            "ability:akari.petalCross|akari.petalCross|43-47:8,49-54:12",
            "ability:akari.petalStorm|akari.petalStorm|",
            "ability:akari.petalTornado|akari.petalTornado|",
            "ability:akari.petalWaltz|akari.petalWaltz|16-20:3,26-30:3,36-40:3,47-51:7",
            "ability:akari.phantomDash|akari.phantomDash|",
            "ability:akari.poisonKunai|akari.poisonKunai|",
            "ability:akari.poisonTrap|akari.poisonTrap|",
            "ability:akari.returningBloom|akari.returningBloom|",
            "ability:akari.risingFang|akari.risingFang|6-9:4,13-16:4",
            "ability:akari.shadowFlip|akari.shadowFlip|",
            "ability:akari.skywardBloom|akari.skywardBloom|",
            "ability:akari.smokeStep|akari.smokeStep|50-55:8",
            "ability:akari.springGale|akari.springGale|18-23:5",
            "ability:akari.tellShort|akari.tellShort|",
            "ability:akari.tell|akari.tell|",
            "ability:akari.thousandCuts|akari.thousandCuts|24-26:2,29-31:2,34-36:2,39-41:2,44-46:2,49-51:2,64-70:10",
            "ability:akari.twinFang|akari.twinFang|25-34:6,40-49:10",
        };

        /// <summary>The abilities of Act II's four sub-bosses, by how their lines begin.</summary>
        static bool OfActTwosSubBosses(string line) => new[]
        {
            "courierStep|", "lunge|", "tsugumi", "halfFang|", "counterStance|", "sayo", "stolenBlink|", "stolenFang|", "utsushi.", "kasane", "ledgerFang|", "ledgerStep|",
        }.Any(id => line.StartsWith("ability:" + id));

        [Test]
        public void No_move_damage_changed_in_the_pacing_pass()
        {
            // Akari is a sprite fighter with moves of her own since 2026-12-30: AkariMoveSetTests holds every blow of hers, and the hash holds for everybody else
            // Acts III and IV came later: what their bosses do is an addition, and an echo's abilities are those of the one it repeats
            var later = new[] { "gonryu.", "shizune.", "moro.", "nagi.", "soma.", "takashi.", "rem." };
            var lines = DamageSignature().Split('\n').Where(line => !line.StartsWith("ability:akari.") && !later.Any(who => line.StartsWith("ability:" + who))).Concat(OldAkari).ToArray();
            var actTwo = lines.Where(OfActTwosSubBosses).ToArray();
            CollectionAssert.AreEquivalent(new[]
            {
                // Tsugumi
                "ability:courierStep|courierStep|34-53:6",
                "ability:lunge|tsugumi.lunge|26-39:12",
                "ability:tsugumi.backstepToss|tsugumi.backstepToss|",
                "ability:tsugumi.coldCall|tsugumi.coldCall|18-21:3,35-39:3,54-58:5",
                "ability:tsugumi.dashCut|tsugumi.dashCut|22-29:6",
                "ability:tsugumi.deadLetters|tsugumi.deadLetters|",
                "ability:tsugumi.express|tsugumi.express|18-20:2,33-35:2,50-53:3,69-73:5",
                "ability:tsugumi.falseAddress|tsugumi.falseAddress|",
                "ability:tsugumi.glassScissor|tsugumi.glassScissor|20-23:6,37-41:9",
                "ability:tsugumi.overflight|tsugumi.overflight|25-29:4,57-61:6",
                "ability:tsugumi.returnPost|tsugumi.returnPost|",
                "ability:tsugumi.returned|tsugumi.returned|17-23:6",
                "ability:tsugumi.risingKnife|tsugumi.risingKnife|18-24:6",
                "ability:tsugumi.undelivered|tsugumi.undelivered|",
                "ability:tsugumi.wingbeat|tsugumi.wingbeat|18-23:5",
                "ability:tsugumiFan|tsugumiFan|",
                // Sayo
                "ability:counterStance|counterStance|",
                "ability:halfFang|halfFang|35-38:4,53-56:6",
                "ability:sayo.bothHands|sayo.bothHands|20-23:3,38-41:4,56-60:7",
                "ability:sayo.dashCut|sayo.dashCut|26-29:9",
                "ability:sayo.fallingMoon|sayo.fallingMoon|42-46:14",
                "ability:sayo.gripStrike|sayo.gripStrike|19-22:4",
                "ability:sayo.hiltCheck|sayo.hiltCheck|20-24:6",
                "ability:sayo.hookAndFall|sayo.hookAndFall|20-23:4,45-49:8",
                "ability:sayo.kaeshi|sayo.kaeshi|20-23:10",
                "ability:sayo.lateMoon|sayo.lateMoon|108-111:7,128-131:6,148-152:12",
                "ability:sayo.mistSweep|sayo.mistSweep|22-26:8",
                "ability:sayo.moonrise|sayo.moonrise|20-25:9",
                "ability:sayo.overhead|sayo.overhead|24-28:12",
                "ability:sayo.pocketCuts|sayo.pocketCuts|19-22:4,37-40:6",
                "ability:sayo.quietPierce|sayo.quietPierce|26-31:11",
                "ability:sayo.risingCut|sayo.risingCut|20-25:8",
                "ability:sayo.scabbardCheck|sayo.scabbardCheck|20-24:6",
                "ability:sayo.secondKaeshi|sayo.secondKaeshi|20-23:11",
                "ability:sayoSlowHand|sayoSlowHand|42-45:8",
                // Utsushi
                "ability:stolenBlink|stolenBlink|47-50:4",
                "ability:stolenFang|stolenFang|31-34:4,43-46:5,65-69:5",
                "ability:utsushi.borrowedCounter|utsushi.borrowedCounter|",
                "ability:utsushi.borrowedCut|utsushi.borrowedCut|",
                "ability:utsushi.echoStep|utsushi.echoStep|",
                "ability:utsushi.emptyHeel|utsushi.emptyHeel|17-23:8",
                "ability:utsushi.emptyPalm|utsushi.emptyPalm|16-22:9",
                "ability:utsushi.faceToFace|utsushi.faceToFace|17-21:3,34-38:3,55-59:4",
                "ability:utsushi.insideOut|utsushi.insideOut|17-21:3,34-38:4,54-58:7",          // a little heavier since 2026-12-29
                "ability:utsushi.masquerade|utsushi.masquerade|",
                "ability:utsushi.mirrorCrescent|utsushi.mirrorCrescent|18-21:4,38-42:6",
                // Kasane
                "ability:kasane.auditSlam|kasane.auditSlam|34-39:8",
                "ability:kasane.closedAccount|kasane.closedAccount|46-51:5,74-79:5,102-107:5",
                "ability:kasane.collateral|kasane.collateral|20-24:4,39-45:7",
                "ability:kasane.contraEntry|kasane.contraEntry|",
                "ability:kasane.countersign|kasane.countersign|19-23:3,36-41:5",
                "ability:kasane.deadWeight|kasane.deadWeight|20-24:4,46-52:7",
                "ability:kasane.dottedLine|kasane.dottedLine|19-23:3,44-49:6",
                "ability:kasane.doubleEntry|kasane.doubleEntry|21-26:4,42-47:5,70-76:9",
                "ability:kasane.finalNotice|kasane.finalNotice|19-25:6",
                "ability:kasane.foreclosure|kasane.foreclosure|20-26:6",
                "ability:kasane.garnish|kasane.garnish|22-27:4,48-53:8",
                "ability:kasane.lateFee|kasane.lateFee|41-46:7",
                "ability:kasane.ledgerSweep|kasane.ledgerSweep|21-26:6",
                "ability:kasane.overheadHook|kasane.overheadHook|24-29:7",
                "ability:kasane.weightFlick|kasane.weightFlick|19-23:4",
                "ability:kasaneChain|kasaneChain|30-35:6",
                "ability:ledgerFang|ledgerFang|30-34:5,46-50:8",
                "ability:ledgerStep|ledgerStep|62-67:6",
                // the owner, 2026-12-29: three more in each phase for a Kage who stands against them (TsugumiInside and the others)
                "ability:tsugumi.knockTwice|tsugumi.knockTwice|18-21:3,38-43:6",
                "ability:tsugumi.signedFor|tsugumi.signedFor|17-21:2,36-40:3,57-60:6",
                "ability:tsugumi.doorShut|tsugumi.doorShut|18-21:3,37-43:5",
                "ability:tsugumi.postageDue|tsugumi.postageDue|19-22:3,35-38:3,54-60:8",
                "ability:tsugumi.smallPrint|tsugumi.smallPrint|16-19:3,34-38:3,60-65:8",
                "ability:tsugumi.homeAddress|tsugumi.homeAddress|18-24:4,45-49:9",
                "ability:sayo.sheathedLesson|sayo.sheathedLesson|19-22:3,39-42:3,57-60:6",
                "ability:sayo.wristTrap|sayo.wristTrap|18-22:3,45-48:7",
                "ability:sayo.lowCourtesy|sayo.lowCourtesy|19-22:3,45-49:7",
                "ability:sayo.underAndOver|sayo.underAndOver|20-23:4,38-41:4,63-67:8",
                "ability:sayo.turnedWrist|sayo.turnedWrist|22-25:4,46-49:8",
                "ability:sayo.longKnock|sayo.longKnock|20-23:4,42-46:7",
                "ability:utsushi.shadowBoxing|utsushi.shadowBoxing|16-22:3,37-41:3,55-59:5",
                "ability:utsushi.lowMirror|utsushi.lowMirror|17-20:3,41-45:6",
                "ability:utsushi.heldReflection|utsushi.heldReflection|17-21:3,41-47:6",
                "ability:utsushi.takenHand|utsushi.takenHand|22-26:3,43-49:6",
                "ability:utsushi.wrongWay|utsushi.wrongWay|17-21:4,36-40:4,62-66:9",
                "ability:utsushi.cutShort|utsushi.cutShort|17-21:4,36-40:4,55-61:8",
                "ability:utsushi.twoFaces|utsushi.twoFaces|18-22:4,41-45:9",
                "ability:kasane.woundFist|kasane.woundFist|19-23:3,39-43:3,59-64:6",
                "ability:kasane.overdue|kasane.overdue|19-23:3,42-48:6",
                "ability:kasane.stampedTwice|kasane.stampedTwice|19-24:3,48-53:6",
                "ability:kasane.hauledIn|kasane.hauledIn|24-28:5,45-51:10",
                "ability:kasane.trippedUp|kasane.trippedUp|22-27:4,54-60:10",
                "ability:kasane.compoundInterest|kasane.compoundInterest|20-24:4,43-49:5,67-73:9",
            }, actTwo);
            lines = lines.Except(actTwo).ToArray();
            // What the Flicker and the Husk have for Act II's roads alone (SAN-214) are additions. Nothing they fight with in Act I changed.
            var echoes = lines.Where(line => new[] { EchoFlickerMoves.ThroughId, EchoHuskMoves.ClutchId, EchoHuskMoves.TremorId }.Any(id => line.StartsWith("ability:" + id + "|"))).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "ability:echoFlickerThrough|flicker.through|27-32:7",
                "ability:huskClutch|husk.clutch|",
                "ability:huskTremor|husk.tremor|24-29:8",
            }, echoes);
            lines = lines.Except(echoes).ToArray();
            // The shoves (2026-12-24, PushAway) are additions, one for every boss and two for Garan. The boots of the Ironclad and the Chainthrower are moves they had.
            var shoves = lines.Where(line => new[] { KuroeAbilities.HaftShoveId, GaranAbilities.ShoulderId, GaranAbilities.PommelId, HisameAbilities.SquallId,
                ShidenAbilities.KneeCheckId,
                OrderIronclad.BootId, OrderChainthrower.ShoveId }.Any(id => line.StartsWith("ability:" + id + "|"))).ToArray();
            CollectionAssert.AreEquivalent(new[]
            {
                "ability:kuroe.haftShove|kuroe.haftShove|16-19:4",
                "ability:garan.shoulder|garan.shoulder|20-23:6",
                "ability:garan.pommel|garan.pommel|20-23:6",
                "ability:hisame.squall|hisame.squall|20-23:4",
                "ability:shiden.kneeCheck|shiden.kneeCheck|16-21:3",
            }, shoves);
            lines = lines.Except(shoves).ToArray();
            // So are the close-range attacks of Act I's sub-bosses (2026-12-24, CloseQuarters): every blow with its frames and its damage before the ladder's.
            var inside = lines.Where(line => AbilityCatalog.Get(line.Split('|')[0].Replace("ability:", ""))?.inside == true).ToArray();
            CollectionAssert.AreEquivalent(new[]
            {
                "ability:kuroe.stampSeal|kuroe.stampSeal|16-20:3,33-37:5",
                "ability:kuroe.shortStrokes|kuroe.shortStrokes|15-19:3,30-34:3,47-51:5",
                "ability:garan.grindstone|garan.grindstone|17-21:4,34-38:5,55-60:8",
                "ability:garan.threshingKnee|garan.threshingKnee|17-21:5,39-43:7",
                "ability:garan.butcherBlock|garan.butcherBlock|17-21:5,34-38:5,55-59:8",
                "ability:garan.hornRam|garan.hornRam|19-24:9",
                "ability:hisame.patter|hisame.patter|16-19:2,29-32:2,42-45:3,59-62:5",
                "ability:hisame.eavesElbow|hisame.eavesElbow|19-23:6",
                "ability:shiden.shortDrill|shiden.shortDrill|17-21:3,33-37:3,53-57:5",
                "ability:shiden.hobnail|shiden.hobnail|18-22:3,37-40:5",
                // the strings of 2026-12-29 (CloseQuarters.Strings.cs)
                "ability:kuroe.hookAndShove|kuroe.hookAndShove|16-20:3,36-40:3,58-61:5",
                "ability:kuroe.strikeOut|kuroe.strikeOut|16-19:3,44-48:7",
                "ability:kuroe.finalNotice|kuroe.finalNotice|16-20:3,36-39:5",
                "ability:kuroe.redLine|kuroe.redLine|15-19:2,30-34:2,48-52:3,69-73:5",
                "ability:garan.twinGates|garan.twinGates|17-20:4,30-33:4,51-55:7",
                "ability:garan.collarTie|garan.collarTie|17-20:3",
                "ability:garan.pestle|garan.pestle|16-20:4,34-38:4,56-60:7",
                "ability:garan.reapAndRam|garan.reapAndRam|17-21:5,41-46:8",
                "ability:garan.hiltStorm|garan.hiltStorm|17-21:4,37-41:4,64-68:8",
                "ability:garan.hornsAndGate|garan.hornsAndGate|19-24:5,49-53:10",
                "ability:hisame.gutterKnee|hisame.gutterKnee|16-20:3,34-38:4,56-60:6",
                "ability:hisame.flashFlood|hisame.flashFlood|16-19:2,29-32:2,45-49:3,64-67:5",
                "ability:hisame.eddy|hisame.eddy|16-21:4,39-43:6",
                "ability:hisame.cloudburst|hisame.cloudburst|17-20:3,35-39:3,53-57:3,76-81:5",
                "ability:shiden.breach|shiden.breach|17-21:2,41-45:4",
                "ability:shiden.ferruleReap|shiden.ferruleReap|17-21:2,38-42:3,54-58:4",
                "ability:shiden.bootDrill|shiden.bootDrill|18-22:2,34-38:3,56-60:4",
                "ability:shiden.lastDrill|shiden.lastDrill|17-21:2,37-41:3,61-66:4,82-86:6",
            }, inside);
            // and their answers to a spent string, which are asked on every free frame and not only inside
            var answers = lines.Where(line => CloseQuarters.Answers.Any(id => line.StartsWith("ability:" + id + "|"))).ToArray();
            CollectionAssert.AreEquivalent(new[]
            {
                "ability:kuroe.turnedPage|kuroe.turnedPage|15-19:4",
                "ability:garan.hornToll|garan.hornToll|17-22:6",
                "ability:garan.tollGate|garan.tollGate|17-21:4,37-41:6",
                "ability:hisame.passingShower|hisame.passingShower|34-38:8",
                "ability:shiden.turnedHaft|shiden.turnedHaft|16-20:3,33-37:3",
            }, answers);
            lines = lines.Except(inside).Except(answers).Concat(OldActTwo).OrderBy(line => line, System.StringComparer.Ordinal).ToArray();
            var techniques = lines.Where(line => line.StartsWith("fists|fists.fallingHammer|") ||
                line.StartsWith("fists|fists.lowHook|") || line.StartsWith("fists|fists.risingPalm|")).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "fists|fists.fallingHammer|18-23:11",
                "fists|fists.lowHook|7-11:5",
                "fists|fists.risingPalm|7-13:8",
            }, techniques);
            var kuroe = lines.Where(line => line.StartsWith("ability:kuroe.")).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "ability:kuroe.bokuseki|kuroe.bokuseki|24-28:5",
                "ability:kuroe.crossedSeal|kuroe.crossedSeal|",
                "ability:kuroe.inkUndertow|kuroe.inkUndertow|",
                "ability:kuroe.marginStroke|kuroe.marginStroke|22-26:5",
                "ability:kuroe.quillReversal|kuroe.quillReversal|16-19:3,33-37:4",
                "ability:kuroe.sumiBarai|kuroe.sumiBarai|20-24:4",
                "ability:kuroe.sumiNidan|kuroe.sumiNidan|19-23:4,35-39:5",
                "ability:kuroe.thunderRedaction|kuroe.thunderRedaction|",
            }, kuroe);
            var hisame = lines.Where(line => line.StartsWith("ability:hisame") || line.StartsWith("ability:lightningCut|") || line.StartsWith("ability:smokeBomb|")).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "ability:hisame.inazumaStep|hisame.inazumaStep|25-32:5",
                "ability:hisame.kasumiMai|hisame.kasumiMai|14-17:3,26-30:4,40-45:6",
                "ability:hisame.partingFan|hisame.partingFan|13-17:3,36-39:2",
                "ability:hisame.rainGust|hisame.rainGust|",
                "ability:hisame.rainLift|hisame.rainLift|17-22:6",
                "ability:hisame.rainScissors|hisame.rainScissors|17-20:5,36-40:6",
                "ability:hisame.thunderFold|hisame.thunderFold|16-20:3,38-42:7",
                "ability:hisameKocho|hisame.kocho|40-42:4",
                "ability:lightningCut|hisame.lightningCut|36-40:7",
                "ability:smokeBomb|hisame.smokeBomb|",
            }, hisame);
            // SAN-195 (2026-12-23) makes three road foes' abilities lighter. Counted with their old damage, so that the hash holds for everything else.
            foreach (var (now, before) in new[]
            {
                ("ability:huskSlam|husk.slam|28-33:11", "14"), ("ability:ironcladSunder|ironclad.sunder|28-33:11", "15"), ("ability:shieldbearerBash|shieldbearer.bash|18-24:6", "9"),
            })
            {
                int at = System.Array.IndexOf(lines, now);
                Assert.GreaterOrEqual(at, 0, now);
                lines[at] = now.Substring(0, now.LastIndexOf(':') + 1) + before;
            }
            // Garan's four abilities with the cleaver out are additions (2026-12-23). His eleven bare-handed ones are still in the hash.
            var garan = lines.Where(line => GaranAbilities.Stormbroken.Any(id => line.StartsWith("ability:" + id + "|"))).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "ability:garan.fallingGate|garan.fallingGate|46-50:11",
                "ability:garan.quake|garan.quake|42-46:10",
                "ability:garan.tempest|garan.tempest|24-28:6,44-48:8",
                "ability:garan.walkingFaults|garan.walkingFaults|25-29:5,56-60:6",
            }, garan);
            // Shiden's acrobatics (2026-12-23) add greatWheel, skyfall and vaultingPoint
            var shiden = lines.Where(line => line.StartsWith("ability:shiden") || line.StartsWith("ability:vanguardBreak|") || line.StartsWith("ability:vanguardGuard|")).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "ability:shiden.chargingThrust|shiden.chargingThrust|35-106:12",
                "ability:shiden.forkedBolt|shiden.forkedBolt|18-22:4,40-44:7",
                "ability:shiden.gateSplitter|shiden.gateSplitter|26-31:9",
                "ability:shiden.greatWheel|shiden.greatWheel|24-28:5,44-48:6",
                "ability:shiden.makiOtoshi|shiden.makiOtoshi|16-20:4,29-33:4,43-47:6",
                "ability:shiden.raijinLance|shiden.raijinLance|28-32:7",
                "ability:shiden.skyfall|shiden.skyfall|46-50:10",
                "ability:shiden.sojutsuSweep|shiden.sojutsuSweep|20-24:5,35-39:6",
                "ability:shiden.stormFurrow|shiden.stormFurrow|19-24:5",
                "ability:shiden.vaultingPoint|shiden.vaultingPoint|42-46:8",
                "ability:shiden.yieldingPoint|shiden.yieldingPoint|26-30:6",
                "ability:shidenBrace|shiden.brace|",
                "ability:vanguardBreak|shiden.vanguardBreak|40-44:12",
                "ability:vanguardGuard|shiden.holdTheLine|",
            }, shiden);
            var sig = string.Join("\n", lines.Except(techniques).Except(kuroe).Except(hisame).Except(garan).Except(shiden));
            Assert.AreEqual(DamageHash, Fnv(sig), $"{sig.Split('\n').Length} moves; the signature:\n{sig}");
        }
    }
}
