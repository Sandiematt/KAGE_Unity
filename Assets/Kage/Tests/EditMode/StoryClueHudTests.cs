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

        // ---------------- the archive documents (SAN-150) ----------------

        static StoryScenePlayer ArchivePlayer(string clue)
        {
            var script = StoryScripts.Main;
            return new StoryScenePlayer(script, script.ClueScene("act1.stretch4", clue), null);
        }

        [TestCase("marks", ClueKind.SwordMarks)]
        [TestCase("report", ClueKind.Report)]
        [TestCase("recording", ClueKind.Recording)]
        public void An_archive_clues_document_shows_as_its_own_kind_in_place_of_the_dialogue_box(string clue, ClueKind kind)
        {
            Show(ArchivePlayer(clue));
            Assert.IsTrue(_hud.DocumentShowing);
            Assert.AreEqual(kind, _hud.DocumentKind);
            Assert.IsFalse(_hud.DialogueShowing);
        }

        [Test]
        public void The_pillars_two_cuts_trace_in_one_after_the_other_and_both_stay_cut()
        {
            var p = ArchivePlayer("marks");
            SwordMarksDocument marks = null;
            int firstStartsAt = -1, firstDoneAt = -1, secondStartsAt = -1, secondDoneAt = -1;
            for (int f = 0; f < 150; f++)
            {
                _hud.SetDialogue(p.View(InputDeviceKind.Keyboard), null);
                marks ??= _hud.DocumentArtShowing as SwordMarksDocument;
                Assert.IsNotNull(marks, "the pillar's art is up");
                float a = marks.Traced(0), b = marks.Traced(1);
                if (firstStartsAt < 0 && a > 0f) firstStartsAt = f;
                if (firstDoneAt < 0 && a >= 1f) firstDoneAt = f;
                if (secondStartsAt < 0 && b > 0f) secondStartsAt = f;
                if (secondDoneAt < 0 && b >= 1f) secondDoneAt = f;
                Assert.That(b, Is.InRange(0f, 1f));
                if (b > 0f) Assert.AreEqual(1f, a, "the second cut starts only once the first is all the way in");
            }
            Assert.That(firstStartsAt, Is.GreaterThanOrEqualTo(0), "the first cut traces in");
            Assert.Greater(firstDoneAt, firstStartsAt, "it takes a moment, not a frame");
            Assert.GreaterOrEqual(secondStartsAt, firstDoneAt, "then the second");
            Assert.Greater(secondDoneAt, secondStartsAt);
            Assert.AreEqual(1f, marks.Traced(0));
            Assert.AreEqual(1f, marks.Traced(1), "both cuts are in well within five seconds");
        }

        [Test]
        public void The_pillars_cuts_start_over_when_the_document_opens_again()
        {
            for (int i = 0; i < 100; i++) _hud.SetDialogue(ArchivePlayer("marks").View(InputDeviceKind.Keyboard), null);
            Assert.AreEqual(1f, ((SwordMarksDocument)_hud.DocumentArtShowing).Traced(1));
            _hud.SetDialogue(null, null);
            _hud.SetDialogue(ArchivePlayer("marks").View(InputDeviceKind.Keyboard), null);
            Assert.AreEqual(0f, ((SwordMarksDocument)_hud.DocumentArtShowing).Traced(0), "a fresh document: the cuts are not in yet");
        }

        [Test]
        public void The_reports_readable_fragments_come_up_in_order_among_the_blacked_out_lines()
        {
            var p = ArchivePlayer("report");
            for (int i = 0; i < 3; i++) _hud.SetDialogue(p.View(InputDeviceKind.Keyboard), null);
            var report = (ReportDocument)_hud.DocumentArtShowing;
            CollectionAssert.IsEmpty(report.ReadableLines, "nothing legible at the start");
            p.Update(0.3f);
            for (int i = 0; i < 3; i++) _hud.SetDialogue(p.View(InputDeviceKind.Keyboard), null);
            Assert.AreEqual("Operation —", report.ReadableLines[0], "the first fragment comes first");
            p.Advance();
            for (int i = 0; i < 3; i++) _hud.SetDialogue(p.View(InputDeviceKind.Keyboard), null);
            CollectionAssert.AreEqual(new[] { "Operation —", "subject: REM", "Core access: SEALED", "witnesses: none" }, report.ReadableLines);
            Assert.Greater(report.RedactedLines, 4, "most of the report is blacked out");
        }

        [Test]
        public void Takashis_recorder_shows_its_waveform_in_gold_and_the_broken_recorder_in_violet()
        {
            Show(ArchivePlayer("recording"));
            var gold = (RecordingDocument)_hud.DocumentArtShowing;
            Assert.AreEqual(KMath.Hex("#c9a45c"), gold.WaveformTint);
            Show(Player("recording"));
            Assert.AreEqual(KMath.Hex("#9b6bff"), ((RecordingDocument)_hud.DocumentArtShowing).WaveformTint, "the same machine art, recoloured by the speaker's data");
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
