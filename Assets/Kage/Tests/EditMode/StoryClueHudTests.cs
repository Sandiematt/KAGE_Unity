using System.Collections.Generic;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The HUD side of clues (SAN-143, SAN-133 HUD view model): given the dialogue box's view of a document step, the HUD shows the document
    /// panel for that clue kind instead of the dialogue box, and Kage's lines after it bring the box back; the clue prompt shows over a clue
    /// and goes when nothing is near. Judged by what the HUD reports (what shows, what kind), never by its widgets.
    /// </summary>
    public class StoryClueHudTests
    {
        readonly List<GameObject> _roots = new();
        float _captureWas;
        Hud _hud;

        [SetUp]
        public void SetUp()
        {
            StoryScripts.Reload();
            _captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;       // the HUD's clock in edit mode (Hud.UiDeltaTime)
            var camGo = new GameObject("HudCamera");
            _roots.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            var hudGo = new GameObject("HUD", typeof(RectTransform));
            _roots.Add(hudGo);
            _hud = hudGo.AddComponent<Hud>();
            _hud.Build(cam);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = _captureWas;
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
        }

        static StoryScenePlayer Player(string clue)
        {
            var script = StoryScripts.Main;
            return new StoryScenePlayer(script, script.ClueScene("prologue.1", clue), null);
        }

        void Show(StoryScenePlayer p)
        {
            for (int i = 0; i < 12; i++) _hud.SetDialogue(p.View(InputDeviceKind.Keyboard), null);
        }

        [TestCase("recording", ClueKind.Recording)]
        [TestCase("photograph", ClueKind.Photograph)]
        [TestCase("note", ClueKind.Letter)]
        public void A_clues_document_shows_as_its_own_kind_in_place_of_the_dialogue_box(string clue, ClueKind kind)
        {
            var p = Player(clue);
            Show(p);
            Assert.IsTrue(_hud.DocumentShowing, "the document is up");
            Assert.AreEqual(kind, _hud.DocumentKind);
            Assert.IsFalse(_hud.DialogueShowing, "the dialogue box waits for Kage's lines");
        }

        [Test]
        public void Kages_lines_after_the_document_bring_the_dialogue_box_back_and_take_the_document_off()
        {
            var p = Player("recording");
            Show(p);
            p.Advance();                 // finish the typing
            p.Advance();                 // close it: Kage's line
            Show(p);
            Assert.IsFalse(_hud.DocumentShowing);
            Assert.IsTrue(_hud.DialogueShowing);
            Assert.AreEqual("kage", _hud.DialogueView.Value.speakerId);
        }

        [Test]
        public void Each_document_kind_opens_in_turn_without_leaving_the_last_one_on_screen()
        {
            Show(Player("recording"));
            Show(Player("photograph"));
            Assert.AreEqual(ClueKind.Photograph, _hud.DocumentKind, "the photograph, not the recording");
            Show(Player("note"));
            Assert.AreEqual(ClueKind.Letter, _hud.DocumentKind);
            _hud.SetDialogue(null, null);
            Assert.IsFalse(_hud.DocumentShowing, "no scene: no document");
        }

        [Test]
        public void A_clue_with_no_kind_the_road_knows_is_still_shown_as_a_plain_document()
        {
            var s = StoryScript.Parse(@"{ ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
                ""scenes"": [ { ""id"": ""x"", ""stage"": ""nowhere"", ""hook"": ""road"", ""steps"": [
                { ""kind"": ""document"", ""clue"": ""c"", ""text"": ""Hello."" }, { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""Hm."" } ] } ] }");
            Show(new StoryScenePlayer(s, s.Scene("x"), null));
            Assert.IsTrue(_hud.DocumentShowing, "never a blank screen");
            Assert.IsNull(_hud.DocumentKind);
        }

        [Test]
        public void The_clue_prompt_shows_its_label_while_Kage_is_near_and_goes_when_he_is_not()
        {
            Assert.IsNull(_hud.ClueHintShowing);
            for (int i = 0; i < 12; i++) _hud.SetClueHint("A broken recording", new Vector2(4.8f, 1.5f));
            Assert.AreEqual("A broken recording", _hud.ClueHintShowing);
            for (int i = 0; i < 12; i++) _hud.SetClueHint(null, Vector2.zero);
            Assert.IsNull(_hud.ClueHintShowing);
        }
    }
}
