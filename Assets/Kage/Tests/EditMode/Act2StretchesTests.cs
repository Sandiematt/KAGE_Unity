using System;
using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Act II stretches on the campaign with Akari's "Coming soon" slot (SAN-161): chapter metadata, the four City of Echoes stretches
    /// matching JS 10-data.js (lengths, start, encounter x/gate, waves in metres, and road prop layouts without the teacups clue or looping
    /// street), wave foe resolution, unlock order from the Interlude, Akari's unplayable/unreachable/unclearable Coming soon rules,
    /// CampaignView model (including per-chapter boss art and Akari's card/record/kanji), and save round-trip normalisation.
    /// </summary>
    public class Act2StretchesTests
    {
        const double Px = 115.0;

        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        static SaveData Fresh() => GameRules.DefaultSave(false);

        static SaveData InterludeCleared()
        {
            var s = Fresh();
            foreach (var st in GameRules.Stages)
            {
                GameRules.MarkStageCleared(s, st.Id);
                if (st.Id == "interlude.spar") break;
            }
            return s;
        }

        static FightResult Win() => new FightResult { win = true, hpLeft = 0.8, time = 40, maxCombo = 4 };
        static FightResult Loss() => new FightResult { win = false, hpLeft = 0.0, time = 30 };

        // ---------------------------------------------------------------- chapter & stage table

        [Test]
        public void Act_II_chapter_carries_its_JS_metadata_and_stages_in_order()
        {
            var ch = GameRules.Chapter("act2");
            Assert.IsNotNull(ch);
            Assert.AreEqual("Act II", ch.Name);
            Assert.AreEqual("The City of Echoes", ch.Title);
            Assert.AreEqual("Where the Hollows gather", ch.Place);
            Assert.AreEqual(2, ch.Diff);
            Assert.AreEqual("akari", ch.BossArt);

            CollectionAssert.AreEqual(
                new[] { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4", "act2.sub4", "act2.boss" },
                ch.Stages.Select(s => s.Id).ToArray());
            CollectionAssert.AreEqual(
                new[] { "The Repeating Street", "Tsugumi, the Memory Courier", "Lantern Row", "Sayo, the Quiet Hand", "The Two-Ended Bridge", "The Unfinished Ward", "Kasane, the Ledger Warden", "Akari" },
                ch.Stages.Select(s => s.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { StageKind.Stretch, StageKind.SubBoss, StageKind.Stretch, StageKind.SubBoss, StageKind.Stretch, StageKind.Stretch, StageKind.SubBoss, StageKind.Boss },
                ch.Stages.Select(s => s.Kind).ToArray());

            foreach (var st in ch.Stages)
            {
                Assert.AreEqual(Location.CityOfEchoes, st.Location, st.Id);
                Assert.IsNull(st.Reward, st.Id + ": no gear rewards in SAN-161");
            }
            Assert.IsTrue(GameRules.Stage("act2.boss").ComingSoon);
            foreach (var id in new[] { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4" })
                Assert.IsFalse(GameRules.Stage(id).ComingSoon, id);
        }

        // ---------------------------------------------------------------- stretch road data (JS 10-data.js / 115)

        [Test]
        public void Stretch_1_The_Repeating_Street_matches_JS_layout()
        {
            var d = StretchData.FromStage("act2.stretch1");
            Assert.IsNotNull(d);
            Assert.AreEqual("The Repeating Street", d.Name);
            Assert.AreEqual("Act II", d.ChapterName);
            Assert.AreEqual(5200 / Px, d.Length, 1e-6);
            Assert.AreEqual(160 / Px, d.Start, 1e-6);
            Assert.AreEqual(2, d.Encounters.Length);
            Assert.AreEqual(1100 / Px, d.Encounters[0].X, 1e-6);
            Assert.AreEqual(1750 / Px, d.Encounters[0].Gate, 1e-6);
            Assert.AreEqual(3000 / Px, d.Encounters[1].X, 1e-6);
            Assert.AreEqual(3700 / Px, d.Encounters[1].Gate, 1e-6);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_shade" }, d.Encounters[0].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_flicker" }, d.Encounters[0].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_flicker", "hollow_shade" }, d.Encounters[1].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_flicker", "hollow_shade", "order_runner" }, d.Encounters[1].Waves[1]);
            CollectionAssert.IsEmpty(d.Clues);
        }

        [Test]
        public void Stretch_2_Lantern_Row_matches_JS_layout_with_no_teacups_clue()
        {
            var d = StretchData.FromStage("act2.stretch2");
            Assert.IsNotNull(d);
            Assert.AreEqual("Lantern Row", d.Name);
            Assert.AreEqual(5400 / Px, d.Length, 1e-6);
            Assert.AreEqual(160 / Px, d.Start, 1e-6);
            Assert.AreEqual(3, d.Encounters.Length);
            Assert.AreEqual(1000 / Px, d.Encounters[0].X, 1e-6);
            Assert.AreEqual(1650 / Px, d.Encounters[0].Gate, 1e-6);
            Assert.AreEqual(2400 / Px, d.Encounters[1].X, 1e-6);
            Assert.AreEqual(3050 / Px, d.Encounters[1].Gate, 1e-6);
            Assert.AreEqual(3800 / Px, d.Encounters[2].X, 1e-6);
            Assert.AreEqual(4500 / Px, d.Encounters[2].Gate, 1e-6);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_mimic" }, d.Encounters[0].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_flicker", "hollow_shade" }, d.Encounters[0].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_ward", "hollow_shade" }, d.Encounters[1].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_mimic", "hollow_flicker" }, d.Encounters[1].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_ward", "hollow_flicker", "hollow_mimic" }, d.Encounters[2].Waves[0]);
            CollectionAssert.IsEmpty(d.Clues, "teacups clue is not included in SAN-161");
        }

        [Test]
        public void Stretch_3_The_Two_Ended_Bridge_matches_JS_layout()
        {
            var d = StretchData.FromStage("act2.stretch3");
            Assert.IsNotNull(d);
            Assert.AreEqual("The Two-Ended Bridge", d.Name);
            Assert.AreEqual(5700 / Px, d.Length, 1e-6);
            Assert.AreEqual(160 / Px, d.Start, 1e-6);
            Assert.AreEqual(3, d.Encounters.Length);
            Assert.AreEqual(1100 / Px, d.Encounters[0].X, 1e-6);
            Assert.AreEqual(1750 / Px, d.Encounters[0].Gate, 1e-6);
            Assert.AreEqual(2600 / Px, d.Encounters[1].X, 1e-6);
            Assert.AreEqual(3250 / Px, d.Encounters[1].Gate, 1e-6);
            Assert.AreEqual(4100 / Px, d.Encounters[2].X, 1e-6);
            Assert.AreEqual(4800 / Px, d.Encounters[2].Gate, 1e-6);
            CollectionAssert.AreEqual(new[] { "hollow_flicker", "hollow_flicker" }, d.Encounters[0].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_mimic", "hollow_shade" }, d.Encounters[0].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_ward", "hollow_mimic" }, d.Encounters[1].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_flicker", "order_runner" }, d.Encounters[1].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_husk" }, d.Encounters[2].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_ward", "hollow_mimic", "hollow_flicker" }, d.Encounters[2].Waves[1]);
            CollectionAssert.IsEmpty(d.Clues);
        }

        [Test]
        public void Stretch_4_The_Unfinished_Ward_matches_JS_layout()
        {
            var d = StretchData.FromStage("act2.stretch4");
            Assert.IsNotNull(d);
            Assert.AreEqual("The Unfinished Ward", d.Name);
            Assert.AreEqual(6000 / Px, d.Length, 1e-6);
            Assert.AreEqual(160 / Px, d.Start, 1e-6);
            Assert.AreEqual(3, d.Encounters.Length);
            Assert.AreEqual(1000 / Px, d.Encounters[0].X, 1e-6);
            Assert.AreEqual(1650 / Px, d.Encounters[0].Gate, 1e-6);
            Assert.AreEqual(2600 / Px, d.Encounters[1].X, 1e-6);
            Assert.AreEqual(3300 / Px, d.Encounters[1].Gate, 1e-6);
            Assert.AreEqual(4200 / Px, d.Encounters[2].X, 1e-6);
            Assert.AreEqual(5000 / Px, d.Encounters[2].Gate, 1e-6);
            CollectionAssert.AreEqual(new[] { "hollow_shade", "hollow_mimic", "hollow_flicker" }, d.Encounters[0].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_ward", "hollow_shade" }, d.Encounters[0].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_husk", "hollow_shade" }, d.Encounters[1].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_mimic", "hollow_flicker", "hollow_ward" }, d.Encounters[1].Waves[1]);
            CollectionAssert.AreEqual(new[] { "hollow_husk", "hollow_ward", "hollow_shade" }, d.Encounters[2].Waves[0]);
            CollectionAssert.AreEqual(new[] { "hollow_mimic", "hollow_flicker", "hollow_shade", "hollow_husk" }, d.Encounters[2].Waves[1]);
            CollectionAssert.IsEmpty(d.Clues);
        }

        // ---------------------------------------------------------------- wave foe resolution

        [TestCase("act2.stretch1")]
        [TestCase("act2.stretch2")]
        [TestCase("act2.stretch3")]
        [TestCase("act2.stretch4")]
        public void Every_wave_foe_on_every_Act_II_stretch_resolves_to_a_character(string stageId)
        {
            var foes = GameRules.StageFoeIds(stageId);
            Assert.IsNotEmpty(foes);
            foreach (var id in foes)
            {
                Assert.IsNotNull(CharacterCatalog.Get(id), $"{stageId}: '{id}' missing from CharacterCatalog");
                Assert.DoesNotThrow(() => StretchSession.ResolveFoe(id), $"{stageId}: '{id}' failed to resolve");
            }
        }

        // ---------------------------------------------------------------- road props (City of Echoes)

        [TestCase("act2.stretch1", "TACHIBANA TEA HOUSE", false, false)]
        [TestCase("act2.stretch2", "LANTERNS \u00b7 REPAIRED", false, false)]
        [TestCase("act2.stretch3", "HASHI BRIDGE \u2192 HOSHIMURA", true, false)]
        [TestCase("act2.stretch4", "WARD 9 \u00b7 RESIDENTS ONLY", false, true)]
        public void Each_Act_II_stretch_builds_its_City_of_Echoes_road_props_without_loop_seams(
            string stageId, string expectedSign, bool hasShrine, bool hasUnfinished)
        {
            _root = new GameObject("Act2Road_" + stageId);
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            var data = StretchData.FromStage(stageId);
            Assert.IsNotEmpty(data.Props, stageId + " carries JS road props");
            var road = StretchRoad.Build(_root.transform, data, new StageBounds(), cam);

            var backdrop = road.Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Backdrop_CityOfEchoes");
            Assert.IsNotNull(backdrop, stageId + " paints City of Echoes");
            var near = backdrop.Find((int)BackdropLayer.Near + "_" + BackdropLayer.Near);
            Assert.IsNotNull(near);

            var signs = near.GetComponentsInChildren<TextMesh>(true).Select(t => t.text).ToArray();
            Assert.AreEqual(3, signs.Length, stageId + " places three fixed signs");
            foreach (var text in signs) Assert.AreEqual(expectedSign, text);

            var names = near.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            Assert.AreEqual(hasShrine, names.Any(n => n == "BridgeShrine"), stageId + " bridge shrine");
            Assert.AreEqual(hasUnfinished, names.Any(n => n == "GhostOutline"), stageId + " unfinished house");
            Assert.IsFalse(names.Any(n => n.Contains("Seam")), stageId + " has no looping-street seam glitch");
            Assert.IsNotEmpty(names.Where(n => n == "LanternPost"), stageId + " has lantern posts");
        }

        // ---------------------------------------------------------------- unlocking & Coming soon rules

        [Test]
        public void Interlude_unlocks_Act_II_stretch_1_and_stretches_unlock_in_order()
        {
            var s = Fresh();
            foreach (var st in GameRules.Stages)
            {
                if (st.Id == "interlude.spar") break;
                GameRules.MarkStageCleared(s, st.Id);
            }
            Assert.IsFalse(GameRules.IsChapterUnlocked(s, "act2"), "Act II waits for the Interlude");
            Assert.IsFalse(GameRules.IsStageUnlocked(s, "act2.stretch1"));

            var spar = GameRules.CompleteStage(s, "interlude.spar", Win());
            Assert.AreEqual("act2.stretch1", spar.Next);
            Assert.IsTrue(spar.Unlocks.Any(u => u.Kind == "chapter" && u.Id == "act2"), "Interlude opens Act II");
            Assert.IsTrue(GameRules.IsChapterUnlocked(s, "act2"));
            Assert.IsTrue(GameRules.IsStageUnlocked(s, "act2.stretch1"));
            Assert.IsFalse(GameRules.IsStageUnlocked(s, "act2.stretch2"));

            string[] playable = { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4", "act2.sub4" };
            for (int i = 0; i < playable.Length; i++)
            {
                for (int j = 0; j < playable.Length; j++)
                    Assert.AreEqual(j <= i, GameRules.IsStageUnlocked(s, playable[j]), $"before {playable[i]}: {playable[j]}");

                var o = GameRules.CompleteStage(s, playable[i], Win());
                Assert.IsTrue(o.Win && o.FirstClear && !o.Rejected, playable[i]);
                string expectedNext = i + 1 < playable.Length ? playable[i + 1] : null;
                Assert.AreEqual(expectedNext, o.Next, "frontier after " + playable[i]);
            }
            Assert.IsNull(GameRules.NextStage(s), "Akari is never the next playable stage");
        }

        [Test]
        public void Clearing_Kasane_exhausts_the_playable_stages_and_keeps_Akari_locked_even_in_dev_mode()
        {
            var s = InterludeCleared();
            foreach (var id in new[] { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4" })
                GameRules.MarkStageCleared(s, id);

            Assert.AreEqual(Kasane.Id, GameRules.Stage("act2.sub4").Enemy);
            Assert.AreEqual("act2.sub4", GameRules.NextStage(s));
            var clear = GameRules.CompleteStage(s, "act2.sub4", Win());
            Assert.IsTrue(clear.Win && clear.FirstClear);
            Assert.IsEmpty(clear.Unlocks);
            Assert.IsNull(clear.Next);
            Assert.IsNull(GameRules.NextStage(s));
            Assert.IsTrue(GameRules.IsStageComplete(s, "act2.sub4"));
            Assert.IsFalse(GameRules.IsStageUnlocked(s, "act2.boss"), "locked after Kasane");
            Assert.IsFalse(GameRules.IsStageComplete(s, "act2.boss"));
            Assert.IsFalse(GameRules.IsChapterComplete(s, "act2"), "Act II is not complete while Akari waits");
            Assert.IsNull(GameRules.MarkStageCleared(s, "act2.boss"));
            Assert.AreNotEqual("act2.boss", GameRules.NextStage(s));

            int coinsBefore = s.coins;
            var winOutcome = GameRules.CompleteStage(s, "act2.boss", Win());
            Assert.IsTrue(winOutcome.Rejected);
            Assert.AreEqual(coinsBefore, s.coins);
            Assert.IsFalse(GameRules.IsStageComplete(s, "act2.boss"));

            var lossOutcome = GameRules.CompleteStage(s, "act2.boss", Loss());
            Assert.IsTrue(lossOutcome.Rejected);
            Assert.AreEqual(coinsBefore, s.coins);

            var dev = GameRules.SetDevMode(Fresh(), true);
            Assert.IsTrue(GameRules.IsStageUnlocked(dev, "act2.stretch1"));
            Assert.IsTrue(GameRules.IsStageUnlocked(dev, "act2.stretch4"));
            Assert.IsFalse(GameRules.IsStageUnlocked(dev, "act2.boss"), "Coming soon stays locked even in dev mode");
            Assert.IsNull(GameRules.MarkStageCleared(dev, "act2.boss"));
            Assert.IsTrue(GameRules.CompleteStage(dev, "act2.boss", Win()).Rejected);

            Assert.Throws<ArgumentException>(() => GameRules.WorldKindOf("act2.boss"), "no playable world for Coming soon");

            var flow = new FlowController(dev, _ => { });
            flow.OpenCampaign();
            Assert.IsTrue(flow.SelectStage("act2.boss"), "player can inspect Akari's slot on the map");
            Assert.IsFalse(flow.BeginLoadout(), "player can never enter loadout for Akari");
            Assert.AreEqual(FlowScreen.Campaign, flow.Screen);
        }

        // ---------------------------------------------------------------- CampaignView model

        [Test]
        public void Campaign_view_shows_Act_II_slots_and_Akaris_card_record_and_coming_soon_state()
        {
            var s = InterludeCleared();
            var v = CampaignView.Build(s, "act2", "act2.boss");

            Assert.AreEqual("act2", v.Chapter.Id);
            Assert.AreEqual("Act II", v.Chapter.Name);
            Assert.AreEqual("The City of Echoes", v.Chapter.Title);
            Assert.AreEqual("Where the Hollows gather", v.Chapter.Place);
            Assert.AreEqual(ChapterState.Open, v.Chapter.State);
            Assert.AreEqual(8, v.Stages.Length);

            var slot = v.Stages.Last();
            Assert.AreEqual("act2.boss", slot.Id);
            Assert.AreEqual(StageKind.Boss, slot.Kind);
            Assert.AreEqual(StageState.ComingSoon, slot.State);
            Assert.IsTrue(slot.ComingSoon);
            Assert.IsFalse(slot.IsNext);
            Assert.AreEqual("Akari", slot.Label);
            Assert.AreEqual("Coming soon", slot.TypeLine);
            Assert.AreEqual("boss_akari", slot.CardArt);
            Assert.AreEqual("霧", slot.Kanji);

            var card = v.Card;
            Assert.AreEqual("act2.boss", card.StageId);
            Assert.AreEqual("Akari", card.Title);
            Assert.AreEqual("Akari", card.FoeName);
            Assert.AreEqual("the Memory Blade", card.FoeTitle);
            Assert.AreEqual("Act II · Main boss", card.KindLine);
            Assert.AreEqual("akari", card.BossArt, "per-chapter boss art data names Akari");
            Assert.AreEqual("boss_akari", card.BossCardArt);
            Assert.IsNotNull(Ui.Tex(card.BossCardArt), "boss_akari painted texture exists in Resources");
            Assert.AreEqual("霧", card.Kanji);
            Assert.IsTrue(card.ComingSoon);
            Assert.IsFalse(card.CanStart, "no Fight action");
            Assert.AreEqual("Coming soon", card.Action);
            Assert.AreEqual(0, card.Coins);
            Assert.AreEqual(0, card.Gems);
            Assert.IsEmpty(card.Spoils);

            // Even in dev mode, Akari's card remains Coming soon and cannot be started.
            var devCard = CampaignView.Build(GameRules.SetDevMode(Fresh(), true), "act2", "act2.boss").Card;
            Assert.IsTrue(devCard.ComingSoon);
            Assert.IsFalse(devCard.CanStart);
            Assert.AreEqual("Coming soon", devCard.Action);
        }

        // ---------------------------------------------------------------- save round-trip & normalisation

        [Test]
        public void Save_round_trip_keeps_the_roads_and_Kasane_and_rejects_Akari_clears()
        {
            var s = InterludeCleared();
            foreach (var id in new[] { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4", "act2.sub4" })
                GameRules.CompleteStage(s, id, Win());
            // Tampered clear/defeat on Akari must never survive normalisation.
            s.cleared["act2.boss"] = true;
            s.defeated["act2.boss"] = 1;

            var back = GameRules.NormalizeSave(GameRules.OpenSave(SaveSerializer.Serialize(s)).Save);
            foreach (var id in new[] { "act2.stretch1", "act2.sub1", "act2.stretch2", "act2.sub2", "act2.stretch3", "act2.stretch4", "act2.sub4" })
            {
                Assert.IsTrue(GameRules.IsStageComplete(back, id), id + " cleared kept");
                Assert.AreEqual(1, GameRules.DefeatedCount(back, id), id + " defeated kept");
            }
            Assert.IsFalse(back.cleared.ContainsKey("act2.boss"), "Akari can never be cleared via save");
            Assert.IsFalse(back.defeated.ContainsKey("act2.boss"), "Akari can never be defeated via save");
            Assert.IsFalse(GameRules.IsStageComplete(back, "act2.boss"));
        }
    }
}
