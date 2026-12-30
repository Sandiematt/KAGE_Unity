using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Kage.CombatLab;

namespace Kage.CombatLab.Editor
{
    /// <summary>
    /// The clip contract (<see cref="SpriteClips"/>): a set that can't be shown is broken, one that still waits for its launched,
    /// get-up or kneel clip is only incomplete.
    /// </summary>
    public sealed class SpriteContractTests
    {
        static SpriteClip Clip(string id, params int[] strikes) => new() {
            id = id, frameCount = 4, fps = 15, strikes = strikes, drawings = new[] { 0, 1, 2, 3 }, travel = new float[4],
            loop = id is SpriteClips.Idle or SpriteClips.Walk or SpriteClips.Run
        };

        static SpriteManifest Set(bool subBoss, params string[] more) => new() {
            id = "Test", size = 1, subBoss = subBoss, clips = SpriteClips.Required.Concat(more).Select(id => Clip(id)).ToArray()
        };

        static SpriteManifest Read(string folder) =>
            JsonUtility.FromJson<SpriteManifest>(File.ReadAllText(Directory.GetFiles(folder, "*_anims.json").Single()));

        static string[] Folders() => Directory.GetDirectories(SpriteSheetImport.Roster)
            .Append(SpriteSheetImport.KageSheets).Append(SpriteSheetImport.KageBareSheets)
            .Concat(SpriteSheetImport.KageWeaponSheets.Select(s => s.folder)).ToArray();

        [Test]
        public void ASetWithoutTheNewClips_IsIncomplete_NotBroken()
        {
            var old = Set(false);
            CollectionAssert.IsEmpty(SpriteClips.Problems(old));
            CollectionAssert.AreEqual(new[] { "Launched", "GetUp" }, SpriteClips.Missing(old));
            CollectionAssert.AreEqual(new[] { "GetUp" }, SpriteClips.Missing(Set(false, SpriteClips.Launched)));
            CollectionAssert.IsEmpty(SpriteClips.Missing(Set(false, SpriteClips.Launched, SpriteClips.GetUp)));
        }

        [Test]
        public void OnlyASubBoss_NeedsAKneel()
        {
            var boss = Set(true, SpriteClips.Launched, SpriteClips.GetUp);
            CollectionAssert.IsEmpty(SpriteClips.Problems(boss));
            CollectionAssert.AreEqual(new[] { "Kneel" }, SpriteClips.Missing(boss));
            CollectionAssert.IsEmpty(SpriteClips.Missing(Set(true, SpriteClips.Launched, SpriteClips.GetUp, SpriteClips.Kneel)));
        }

        [Test]
        public void ASetWithoutABasicClip_OrWithALoopingFall_IsBroken()
        {
            var bare = Set(false);
            bare.clips = bare.clips.Where(c => c.id != SpriteClips.Death).ToArray();
            CollectionAssert.AreEqual(new[] { "Death is missing" }, SpriteClips.Problems(bare));
            var loops = Set(false, SpriteClips.Launched);
            loops.clips.Last().loop = true;
            CollectionAssert.AreEqual(new[] { "Launched must not loop" }, SpriteClips.Problems(loops));
        }

        [Test]
        public void TheNewClips_AreNotAttacks()
        {
            foreach (string id in new[] { SpriteClips.Launched, SpriteClips.GetUp, SpriteClips.Kneel })
                Assert.IsFalse(SpriteClips.IsAttack(id), id);
            Assert.IsTrue(SpriteClips.IsAttack("cleaver.slam"));
        }

        /// <summary>"Idle@storm" is no attack and no clip of its own: it stands in for Idle while he is in that stance.</summary>
        [Test]
        public void AStanceClip_StandsInForThePlainOne()
        {
            Assert.IsFalse(SpriteClips.IsAttack("Idle@storm"));
            Assert.AreEqual(("Idle", "storm"), (SpriteClips.Base("Idle@storm"), SpriteClips.Stance("Idle@storm")));
            Assert.AreEqual("Idle", SpriteClips.Base("Idle"));
            Assert.IsNull(SpriteClips.Stance("Idle"));

            var library = Set(false, "Kneel", "Walk@storm");
            library.clips.Last().loop = true;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            library.clips.Last().loop = false;
            CollectionAssert.AreEqual(new[] { "Walk@storm must loop" }, SpriteClips.Problems(library));
            CollectionAssert.AreEqual(new[] { "Roll@storm is a stance of no clip" }, SpriteClips.Problems(Set(false, "Roll@storm")));
        }

        [Test]
        public void TheRenderer_KeepsTheSameLists()
        {
            string contract = File.ReadAllText("Tools/kage_combat/contract.py");
            string[] List(string name) => Regex.Matches(Regex.Match(contract, "^" + name + @" = .*$", RegexOptions.Multiline).Value, "'(\\w+)'")
                .Select(m => m.Groups[1].Value).ToArray();
            CollectionAssert.AreEqual(SpriteClips.Required, List("LOOPS").Concat(List("REQUIRED")));
            CollectionAssert.AreEqual(SpriteClips.Later, List("LATER"));
            CollectionAssert.AreEqual(new[] { SpriteClips.Kneel }, List("KNEEL"));
            CollectionAssert.AreEqual(SpriteClips.Optional, List("OPTIONAL"));
        }

        /// <summary>
        /// Every slice a baked set points at is in the .meta of its sheet. Read from the files, because the Editor that built a set shows it from its own cache whatever git has: until 2026-12-30
        /// ninety-eight sheets were stored with half of their slices, and on any other machine those drawings were gone. Kage / Sprites / Build Roster mends it.
        /// </summary>
        [Test]
        public void EverySliceOfABakedSet_IsInItsSheetsMeta()
        {
            var slices = new Dictionary<string, HashSet<string>>();
            var sheets = new Dictionary<string, string>();
            foreach (string meta in Directory.GetFiles("Assets/Kage/Art/Sprites", "*.png.meta", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(meta), guid = Regex.Match(text, @"^guid: (\w+)", RegexOptions.Multiline).Groups[1].Value;
                slices[guid] = Regex.Matches(text, @"^\s+internalID: (-?\d+)\s*$", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToHashSet();
                sheets[guid] = meta;
            }
            var missing = new SortedDictionary<string, int>();
            foreach (string folder in new[] { "Assets/Kage/Content/Sprites", "Assets/Kage/Art/IdlePreviews" })
                foreach (string set in Directory.GetFiles(folder, "*.asset"))
                    foreach (var (file, guid) in Regex.Matches(File.ReadAllText(set), @"\{fileID: (-?\d+), guid: (\w+), type: 3\}").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).Distinct())
                        if (slices.TryGetValue(guid, out var has) && file != "2800000" && !has.Contains(file))
                            missing[sheets[guid]] = missing.TryGetValue(sheets[guid], out int n) ? n + 1 : 1;
            Assert.IsEmpty(missing.Select(m => $"{m.Key}: {m.Value}"));
        }

        [Test]
        public void NoSetInTheProject_IsBroken()
        {
            foreach (string folder in Folders())
            {
                var library = Read(folder);
                CollectionAssert.IsEmpty(SpriteClips.Problems(library), library.id + " breaks the clip contract");
                if (SpriteClips.Missing(library) is { Count: > 0 } missing)
                    TestContext.WriteLine($"INCOMPLETE {library.id}: {string.Join(", ", missing)}");
            }
        }

        [Test]
        public void OrderIronclad_HasEveryClip_AndMovesAt45DrawingsASecond()
        {
            var library = Read(SpriteSheetImport.Roster + "OrderIronclad");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            foreach (var clip in library.clips)
                if (clip.id is SpriteClips.Idle or SpriteClips.Walk or SpriteClips.Run or SpriteClips.Death)
                    Assert.GreaterOrEqual(clip.drawings.Length, clip.frameCount * 45 / clip.fps, clip.id);
                else if (SpriteClips.IsAttack(clip.id))
                    Assert.Greater(clip.drawings.Length, clip.frameCount, clip.id + " is stepped: the foes' blows are drawn between their poses too since 2026-12-24");
        }
    }
}
