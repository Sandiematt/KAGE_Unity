using System.Collections.Generic;
using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The voiced lines (StoryVoice.cs, Tools/voice): a line's clip id is the same hash the voice tools name its recording by, and every
    /// spoken line of the game's script (story, fight, and the recordings found as clues) has its recording under Resources/Audio/Voice. A line reworded since it was voiced
    /// fails here by name: run Tools/voice (cast.py jobs, then generate and finish) for it, or it plays silent.
    /// </summary>
    public class VoiceLineTests
    {
        [Test]
        public void TheClipIdIsTheVoiceToolsHash()
        {
            // the same key Tools/voice/cast.py gives these lines (FNV-1a 32 of the UTF-8 text)
            Assert.AreEqual("raikon_6b634c74", VoiceLine.Key("raikon", "Pathetic! Rem swung harder than that while bleeding out!"));
            Assert.AreEqual("kage_65b40bee", VoiceLine.Key("kage", "Shiden."));
            Assert.AreEqual("Audio/Voice/kage/kage_65b40bee", VoiceLine.ResourcePath("kage", "Shiden."));
        }

        [Test]
        public void EverySpokenLineHasItsRecording()
        {
            StoryScripts.Reload();
            var script = StoryScripts.Main;
            var missing = new List<string>();
            int lines = 0;
            void Check(string speaker, string text, string clip)
            {
                if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(text)) return;
                lines++;
                string id = clip ?? VoiceLine.Key(speaker, text);
                string file = Path.Combine(Application.dataPath, "Kage/Resources/Audio/Voice", speaker, id + ".ogg");
                if (!File.Exists(file)) missing.Add(id + " \"" + text + "\"");
            }
            foreach (var scene in script.scenes)
                foreach (var st in scene.steps)
                    if (st != null && (st.kind == StoryStepKind.Line || (st.kind == StoryStepKind.Document && st.speaker != null)))
                        Check(st.speaker, st.text, null);     // a recording found as a clue is spoken by its machine
            foreach (var fl in script.fightLines) Check(fl.speaker, fl.text, fl.voice);
            Assert.Greater(lines, 200, "the script's spoken lines");
            Assert.IsEmpty(missing, "lines with no recording:\n" + string.Join("\n", missing));
        }
    }
}
