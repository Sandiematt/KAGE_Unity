using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// The stage worlds of the campaign (SAN-109) through the real flow: each stage is built from its data as the world its kind says
    /// (a road with its session, HUD layout and title card; a sub-boss or the boss in a boss-format fight with the boss bar), a stage's end
    /// reaches the rules through <see cref="FlowController.FinishStage"/>, and a clear opens the next stage and is on disk. Fights run on
    /// the real clock, so the test decides when one ends (<see cref="StageWorld.ForceKnockOut"/>); the full fights are the bot run's.
    /// </summary>
    public class SagaStageWorldTests
    {
        string dir;
        GameFlow flow;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "kage_saga_world_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (flow != null) Object.DestroyImmediate(flow.gameObject);
            foreach (var cam in Object.FindObjectsByType<Camera>()) Object.DestroyImmediate(cam.gameObject);
            Time.timeScale = 1f;
            GameFeel.paused = false;
            try { Directory.Delete(dir, true); } catch { }
        }

        GameFlow StartFlow(bool devMode)
        {
            new SaveStore(dir).Save(GameRules.SetDevMode(GameRules.DefaultSave(false), devMode));
            flow = GameFlow.Create(dir);
            return flow;
        }

        IEnumerator Until(System.Func<bool> cond, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!cond())
            {
                StoryScenes.Skip(flow);
                if (Time.realtimeSinceStartup > end) Assert.Fail("timed out waiting for " + what);
                yield return null;
            }
        }

        /// <summary>Opens the loadout of a stage from the map (the stage must be open). The spar has none: its fight begins at once.</summary>
        void ToLoadout(string stage)
        {
            if (flow.Controller.Screen == FlowScreen.Title) flow.Controller.OpenCampaign();
            Assert.IsTrue(flow.Controller.SelectStage(stage), stage);
            Assert.IsTrue(flow.Controller.BeginLoadout(), stage + " is open");
        }

        // ---------------- every stage builds the world its kind says ----------------

        [UnityTest]
        public IEnumerator Every_stage_builds_its_world_from_its_data([ValueSource(nameof(StageIds))] string stage)
        {
            StartFlow(devMode: true);
            yield return null;
            ToLoadout(stage);
            var w = flow.World;
            Assert.IsNotNull(w, "the world stands behind the loadout");
            Assert.AreEqual(GameRules.IsSpar(stage) ? StageWorld.Phase.Intro : StageWorld.Phase.Tableau, w.phase, "the spar begins with no loadout");
            Assert.AreEqual(GameRules.WorldKindOf(stage), w.Kind);
            var st = GameRules.Stage(stage);

            if (w.Kind == StageWorldKind.Road)
            {
                Assert.IsNotNull(w.Stretch, "the road's session");
                Assert.IsNotNull(w.Road, "the road");
                Assert.IsNull(w.Match);
                var data = StretchData.FromId(stage);
                Assert.AreSame(data.Id, w.Stretch.Data.Id);
                Assert.AreEqual(data.Encounters.Length, w.Stretch.EncounterCount);
                Assert.AreEqual(data.TotalWaves, w.Stretch.TotalWaves);
                Assert.AreEqual(data.Prompts.Length > 0, w.Tutorial != null, "only the Prologue teaches");
                Assert.IsFalse(w.Stretch.Foes.Any(), "no foe stands before the first gate");
            }
            else
            {
                Assert.IsNotNull(w.Match, "the boss fight's match");
                Assert.IsNull(w.Stretch);
                // the campaign's single fight is one round with no clock; the interlude spar's has no knock-out either (SAN-158)
                Assert.AreSame(w.Kind == StageWorldKind.Spar ? FightFormat.Spar : FightFormat.Boss, w.Match.Format, "one round; no clock");
                Assert.AreEqual(st.Enemy, w.Foe.Character.id, "the stage's boss");
            }

            // the stage starts: the title card then the fight, with the stage's own HUD
            flow.Controller.StartStage();
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the fight to begin");
            w = flow.World;
            if (w.Kind == StageWorldKind.Road)
                Assert.IsTrue(w.Hud.gameObject.activeSelf);
            else if (w.Kind != StageWorldKind.Spar)      // the spar's sparring partner has no phases, so no boss bar
                Assert.IsNotNull(w.Hud.Boss, "the boss bar of " + st.Enemy + " when it has phases");
        }

        static string[] StageIds() => Played.Select(s => s.Id).ToArray();
        /// <summary>Every stage but the Witness, who is only a name on the map.</summary>
        static IEnumerable<CampaignStage> Played => GameRules.Stages.Where(s => !s.ComingSoon);

        [UnityTest]
        public IEnumerator InterludeSpar_shows_actions_at_the_point_of_impact()
        {
            StartFlow(devMode: true);
            yield return null;
            ToLoadout("interlude.spar");
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the spar");
            var w = flow.World;
            var events = w.Fight.Events;
            var contact = new Vector2(.37f, .83f);
            void Check(string label, Vector2 point)
            {
                Assert.AreEqual(label, w.Hud.LatestCalloutLabel);
                var entry = w.Hud.Model.Callouts.Entries[0];
                Assert.IsTrue(entry.HasWorldPos);
                Assert.AreEqual(point, entry.WorldPos);
                Assert.IsTrue(w.Hud.transform.Find("JsHud/Callouts/Callout_0").gameObject.activeInHierarchy);
            }
            void Resolve(CombatEventType type, Fighter source, Fighter target) =>
                events.Publish(CombatEvent.HitResolved(1, type, source, target, target.FighterId,
                    "iai", 0, 0f, false, default, default, contact, Vector2.zero));

            Resolve(CombatEventType.Parried, w.Foe, w.Player);
            Check("PARRY", contact);
            events.Publish(CombatEvent.MoveStarted(2, w.Foe, "backflip"));
            Check("DODGE", w.Foe.rig.Bone(B.Hips).position);
            contact = new Vector2(-.41f, 1.15f);
            Resolve(CombatEventType.PerfectDodged, w.Foe, w.Player);
            Check("DODGE", contact);
            events.Publish(CombatEvent.CounterHit(3, w.Player, w.Foe, "iai", 0, 10, contact));
            Check("COUNTER", contact);
            Resolve(CombatEventType.Countered, w.Player, w.Foe);
            Check("COUNTER", contact);
            Resolve(CombatEventType.Parried, w.Player, w.Foe);
            Check("PARRY", contact);
            w.Hud.SetSparCall(.2f);
            Assert.Zero(w.Hud.ActiveCalloutCount);
        }

        [UnityTest]
        public IEnumerator InterludeSpar_stops_for_Takashis_line_before_results()
        {
            StartFlow(devMode: true);
            yield return null;
            ToLoadout("interlude.spar");
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the spar");
            var w = flow.World;
            Assert.IsFalse(w.Player.rig.wind.IsCalm);
            Assert.AreEqual(w.Player.rig.wind, w.Foe.rig.wind);
            var icons = w.Hud.GetComponentsInChildren<UnityEngine.UI.RawImage>()
                .Where(img => img.name == "Portrait" && img.transform.parent.name == "PortraitMask").ToArray();
            Assert.AreEqual(2, icons.Length);
            foreach (var icon in icons)
            {
                bool left = icon.transform.IsChildOf(w.Hud.transform.Find("JsHud/Left"));
                Assert.AreEqual(left ? "young_kage_hud_portrait" : "young_rem_hud_portrait", icon.texture?.name);
                Assert.Greater(icon.texture.mipmapCount, 1);
                Assert.AreEqual(1f, icon.color.a);
            }
            w.Hud.RefreshPortraits();
            yield return null;
            Assert.IsTrue(icons.All(icon => icon.color.a == 1f && icon.texture is Texture2D));
            w.ForceKnockOut(true);
            Assert.AreEqual(0f, w.Foe.health);
            Assert.AreNotEqual(FState.KO, w.Foe.state, "nobody is knocked out of the spar");
            yield return Until(() => w.Match.Interrupted && w.Match.StateTime > .32f, 3f, "the call");
            var panel = w.Hud.GetComponentsInChildren<CanvasGroup>().Single(g => g.name == "TakashiCall");
            Assert.AreEqual(1f, panel.alpha, .01f);
            Assert.IsFalse(panel.blocksRaycasts);
            Assert.IsFalse(w.Hud.InkBannerShowing);
            Assert.IsTrue(panel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text == "Enough! Both of you. Inside, now."));
            Assert.Greater(((RectTransform)panel.transform).anchoredPosition.y, 0);
            Assert.IsFalse(w.Player.controlEnabled || w.Foe.controlEnabled);
            yield return Until(() => w.Match.Over, 6f, "the end of the interruption");
            Assert.AreEqual(FState.Down, w.Foe.state, "the beaten one is on the ground");
            Assert.IsFalse(panel.gameObject.activeSelf);
            Assert.IsNull(w.Match.MatchWinner);
        }

        // ---------------- the end of a stage goes through the rules ----------------

        [UnityTest]
        public IEnumerator A_fresh_save_plays_the_stages_in_order_and_every_clear_is_saved()
        {
            StartFlow(devMode: false);
            yield return null;
            flow.Controller.OpenCampaign();
            var store = new SaveStore(dir);
            foreach (var st in Played)
            {
                Assert.AreEqual(st.Id, flow.Controller.SelectedStage, "the map lands on the stage that just opened");
                var later = Played.SkipWhile(s => s.Id != st.Id).Skip(1).FirstOrDefault();
                if (later != null) Assert.IsFalse(GameRules.IsStageUnlocked(flow.Controller.Save, later.Id), later.Id + " waits for " + st.Id);
                ToLoadout(st.Id);
                flow.Controller.StartStage();
                yield return Until(() => flow.World != null && flow.World.phase == StageWorld.Phase.Fight, 6f, st.Id + " to begin");
                flow.World.ForceKnockOut(foeLoses: true);
                yield return Until(() => flow.Controller.Screen == FlowScreen.Results, StageWorld.OverSeconds + 3f, st.Id + " results");
                Assert.IsTrue(flow.Controller.LastOutcome.Win && flow.Controller.LastOutcome.FirstClear, st.Id);
                Assert.IsTrue(GameRules.IsStageComplete(store.Load(), st.Id), st.Id + " is saved when the results show");
                if (later != null) Assert.IsTrue(GameRules.IsStageUnlocked(store.Load(), later.Id), later.Id + " opened");
                flow.Controller.ContinueFromResults();
            }
            Assert.IsNull(flow.Controller.Save.cleared.Where(kv => !kv.Value).Select(kv => kv.Key).FirstOrDefault());
            Assert.IsFalse(GameRules.Owns(store.Load(), GearKind.Weapons, "raiko_no_tachi"), "Raikō no Tachi is withheld for now");
        }

        [UnityTest]
        public IEnumerator A_lost_stage_stays_the_frontier_with_nothing_unlocked([ValueSource(nameof(OneOfEach))] string stage)
        {
            StartFlow(devMode: true);
            yield return null;
            ToLoadout(stage);
            flow.Controller.StartStage();
            yield return Until(() => flow.World != null && flow.World.phase == StageWorld.Phase.Fight, 6f, "the fight to begin");
            flow.World.ForceKnockOut(foeLoses: false);
            yield return Until(() => flow.Controller.Screen == FlowScreen.Results, StageWorld.OverSeconds + 3f, "the results");
            Assert.IsFalse(flow.Controller.LastOutcome.Win);
            Assert.IsFalse(GameRules.IsStageComplete(flow.Controller.Save, stage), "a loss clears nothing");
        }

        static string[] OneOfEach() => new[] { "prologue.1", "act1.sub1", "act1.boss" };
    }
}
