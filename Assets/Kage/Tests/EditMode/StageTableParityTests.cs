using System.IO;
using System.Linq;
using Kage.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The stage table moved into Unity (SAN-137, ADR-0011) and plays exactly as before: every chapter, stage, road, encounter, wave,
    /// tutorial prompt and reward equals today's values. The fixture (<c>Data/campaign_snapshot.json</c>) is a one-time snapshot of what
    /// Unity played before the move (the generated JS campaign with the SAN-134 names, and the Prologue road with its additions), taken
    /// before the export stopped writing its campaign table. Names, locations and clue positions are new and tested in
    /// <see cref="StageTableTests"/> and <see cref="ScreenplayTests"/>.
    /// </summary>
    public class StageTableParityTests
    {
        static JObject _snapshot;
        static JObject Snapshot => _snapshot ??= JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Kage", "Tests", "EditMode", "Data", "campaign_snapshot.json")));

        static string[] Strings(JToken t) => t == null || t.Type == JTokenType.Null ? new string[0] : t.Select(x => (string)x).ToArray();

        static string[] StageIds() => Snapshot["stages"].Select(s => (string)s["id"]).ToArray();
        static string[] RoadIds() => Snapshot["stages"].Where(s => s["road"] != null).Select(s => (string)s["id"]).ToArray();
        static JToken SnapStage(string id) => Snapshot["stages"].Single(s => (string)s["id"] == id);

        [Test]
        public void The_chapters_and_their_stages_come_in_today_s_order()
        {
            var snap = Snapshot["chapters"].ToArray();
            CollectionAssert.AreEqual(snap.Select(c => (string)c["id"]), GameRules.Chapters.Select(c => c.Id));
            foreach (var c in snap)
            {
                var ch = GameRules.Chapter((string)c["id"]);
                Assert.AreEqual((string)c["name"], ch.Name, ch.Id);
                Assert.AreEqual((string)c["place"], ch.Place, ch.Id);
                Assert.AreEqual((int)c["diff"], ch.Diff, ch.Id + ": the difficulty tier that scales coins and XP");
                CollectionAssert.AreEqual(Strings(c["stages"]), ch.Stages.Select(s => s.Id), ch.Id);
            }
            CollectionAssert.AreEqual(StageIds(), GameRules.Stages.Select(s => s.Id), "every stage, in play order");
        }

        [TestCaseSource(nameof(StageIds))]
        public void A_stage_keeps_its_kind_chapter_foe_and_rewards(string id)
        {
            var snap = SnapStage(id);
            var st = GameRules.Stage(id);
            Assert.IsNotNull(st);
            Assert.AreEqual((string)snap["kind"], st.Kind);
            Assert.AreEqual((string)snap["chapter"], st.Chapter);
            Assert.AreEqual((string)snap["enemy"], st.Enemy);
            Assert.AreEqual((string)snap["foe"], st.Foe);
            Assert.AreEqual((string)snap["foeTitle"], st.FoeTitle);
            var r = snap["reward"];
            if (r == null || r.Type == JTokenType.Null) { Assert.IsNull(st.Reward, "no reward"); return; }
            Assert.IsNotNull(st.Reward);
            CollectionAssert.AreEqual(Strings(r["weapons"]), st.Reward.Weapons, "weapons");
            CollectionAssert.AreEqual(Strings(r["helmets"]), st.Reward.Helmets, "helmets");
            CollectionAssert.AreEqual(Strings(r["armors"]), st.Reward.Armors, "armours");
        }

        [TestCaseSource(nameof(RoadIds))]
        public void A_road_keeps_its_length_start_encounters_and_waves(string id)
        {
            var snap = SnapStage(id)["road"];
            var d = StretchData.FromStage(id);
            Assert.IsNotNull(d);
            Assert.AreEqual((double)snap["length"], d.Length, 1e-9, "length");
            Assert.AreEqual((double)snap["start"], d.Start, 1e-9, "start");
            var enc = snap["encounters"].ToArray();
            Assert.AreEqual(enc.Length, d.Encounters.Length, "encounters");
            for (int i = 0; i < enc.Length; i++)
            {
                Assert.AreEqual((double)enc[i]["x"], d.Encounters[i].X, 1e-9, $"encounter {i + 1}: trigger");
                Assert.AreEqual((double)enc[i]["gate"], d.Encounters[i].Gate, 1e-9, $"encounter {i + 1}: gate");
                var waves = enc[i]["waves"].ToArray();
                Assert.AreEqual(waves.Length, d.Encounters[i].Waves.Length, $"encounter {i + 1}: waves");
                for (int w = 0; w < waves.Length; w++)
                    CollectionAssert.AreEqual(Strings(waves[w]), d.Encounters[i].Waves[w], $"encounter {i + 1}, wave {w + 1}");
            }
            Assert.AreEqual((int)snap["totalWaves"], d.TotalWaves);
            Assert.AreEqual((string)snap["chapterName"], d.ChapterName);
        }

        [TestCaseSource(nameof(RoadIds))]
        public void A_road_keeps_its_tutorial_prompts(string id)
        {
            var snap = SnapStage(id)["road"]["prompts"].ToArray();
            var d = StretchData.FromStage(id);
            Assert.AreEqual(snap.Length, d.Prompts.Length, "prompts");
            for (int i = 0; i < snap.Length; i++)
            {
                var p = d.Prompts[i];
                string step = (string)snap[i]["step"];
                Assert.AreEqual(step, p.Step, $"prompt {i + 1}");
                Assert.AreEqual((double)snap[i]["at"], p.At, 1e-9, step + ": position");
                Assert.AreEqual((string)snap[i]["verb"], p.Verb, step);
                Assert.AreEqual((string)snap[i]["hint"], p.Hint, step);
                Assert.AreEqual((string)snap[i]["partner"], p.Partner, step + ": practice partner");
            }
        }

        [TestCaseSource(nameof(RoadIds))]
        public void The_road_a_stage_names_is_the_road_that_is_played(string id)
        {
            var stage = StretchData.FromStage(id);
            var played = StretchData.FromId(id);
            Assert.AreEqual(stage.Encounters.Length, played.Encounters.Length, "one road: no JS road beside a road with additions");
            Assert.AreEqual(stage.Prompts.Length, played.Prompts.Length);
            Assert.AreEqual(stage.TotalWaves, played.TotalWaves);
        }
    }
}
