using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Clips cut together from others (<see cref="SpriteSplice"/>).</summary>
    public class SpriteSpliceTests
    {
        static SpriteClip Clip(string id, int exposures, int each, float step)
        {
            int n = exposures * each;
            return new SpriteClip
            {
                id = id, attackType = "kick", frameCount = exposures, fps = 15, cellHeight = 768, strikes = new[] { 1 },
                drawings = Enumerable.Range(0, n).ToArray(), starts = Enumerable.Range(0, exposures + 1).Select(e => e * each).ToArray(),
                travel = Enumerable.Range(0, n).Select(i => i * step).ToArray(), images = Enumerable.Range(0, n).Select(_ => new SpriteDrawing()).ToArray(), sprites = new Sprite[n],
            };
        }

        [Test]
        public void ItShowsTheExposuresOfItsCuts_AndCarriesHimOn()
        {
            var clips = new Dictionary<string, SpriteClip> { ["a"] = Clip("a", 4, 3, .1f), ["b"] = Clip("b", 5, 2, .2f) };
            var made = new SpriteSplice("both").Cut("a", 1, 2).Cut("b", 2, 4).Cut("b", 4, 4).Strikes(1, 3).Build(clips);
            Assert.AreEqual(6, made.frameCount);
            Assert.AreEqual(14, made.drawings.Length);
            Assert.AreEqual(12, made.images.Length, "a picture shown twice is there once");
            Assert.AreEqual((clips["a"], 3), made.sources[made.At(0f)]);
            Assert.AreEqual((clips["b"], 4), made.sources[made.At(2f)]);
            Assert.AreEqual((clips["b"], 8), made.sources[made.At(5f)], "the held exposure");
            Assert.AreEqual(.5f, made.travel[made.Slot(2f)], 1e-4f, "the second cut goes on from where the first left him");
            for (int i = 1; i < made.travel.Length - 2; i++) Assert.GreaterOrEqual(made.travel[i], made.travel[i - 1] - 1e-4f);
        }

        [Test]
        public void AHeldPicture_StaysAsLongAsItSays_AndALoopGoesRound()
        {
            var clips = new Dictionary<string, SpriteClip> { ["a"] = Clip("a", 4, 3, .1f) };
            var made = new SpriteSplice("Block").Hold("a", 2, 0, 3).Hold("a", 2, 2, 2).Loops().Build(clips);
            Assert.IsTrue(made.loop);
            Assert.AreEqual(5, made.frameCount);
            Assert.AreEqual(2, made.images.Length);
            Assert.AreEqual((clips["a"], 6), made.sources[made.At(2.9f)]);
            Assert.AreEqual((clips["a"], 8), made.sources[made.At(3f)]);
            Assert.That(made.travel, Is.All.Zero, "he stands where he is");
            Assert.Throws<System.ArgumentException>(() => new SpriteSplice("Block").Hold("a", 2, 3, 1).Build(clips));
        }

        [Test]
        public void EverySetWithSplices_BuildsThem()
        {
            foreach (string path in SpriteRosterAssets())
            {
                var set = Resources.Load<SpriteFighterSet>(path);
                foreach (var splice in SpriteSplices.Of(set.Library.id))
                {
                    Assert.IsTrue(set.Clips.TryGetValue(splice.id, out var clip) && clip.sources != null, $"{path}: {splice.id}");
                    if (SpriteClips.IsAttack(splice.id)) Assert.IsNotEmpty(clip.strikes, $"{path}: {splice.id} is a blow without a strike");
                }
                set.Forget();
            }
        }

        static IEnumerable<string> SpriteRosterAssets() =>
            new[] { "kage", "kage_bare", "kage_kagetsu", "kage_shizuka", "kage_tsubame", "kage_onikiri", "kage_mizuchi", "kage_yamigama", "kage_nichirin", "kage_iwakudaki",
                    "kuroe", "garan", "hisame", "shiden", "tsugumi", "sayo", "utsushi", "kasane", "order_ironclad", "order_shieldbearer", "order_chainthrower",
                    "hollow_shade", "hollow_flicker", "hollow_husk", "hollow_mimic", "hollow_ward" }.Select(id => SpriteRoster.Folder + id);
    }
}
