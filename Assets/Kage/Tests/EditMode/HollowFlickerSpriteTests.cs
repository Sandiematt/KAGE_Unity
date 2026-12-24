using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class HollowFlickerSpriteTests
    {
        [Test]
        public void BothKnivesStayInHandEvenThroughRollAndFall()
        {
            var set = SpriteRoster.Get(HollowFlicker.Id);
            Assert.IsNotNull(set);
            foreach (var clip in set.Clips.Values)
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var pose = clip.images[i];
                    Check(pose.Blade_Hilt, pose.Blade_Tip, $"{clip.id} {i} right");
                    Check(pose.Off_Hilt, pose.Off_Tip, $"{clip.id} {i} left");
                }

            void Check(float[] hilt, float[] tip, string where)
            {
                Assert.IsTrue(hilt is { Length: 2 } && tip is { Length: 2 }, where);
                var blade = new Vector2(tip[0] - hilt[0], tip[1] - hilt[1]);
                Assert.That(blade.magnitude, Is.EqualTo(20f * set.Size / 172f).Within(.002f), where);
            }
        }

        [Test]
        public void OnlyTheLeadingDaggerHitsOnBothLiveExposures()
        {
            var set = SpriteRoster.Get(HollowFlicker.Id);
            Assert.IsNotNull(set);
            var moves = (HollowFlickerMoves)new MoveSets().For(CharacterCatalog.Get(HollowFlicker.Id));
            foreach (var move in moves.Own)
            {
                if (move == moves.kick) continue;
                var clip = set.ForMove(move.id);
                Assert.AreEqual(move.hits.Count, clip.strikes.Length, move.id);
                for (int i = 0; i < clip.strikes.Length; i++)
                {
                    string where = $"{move.id} blow {i + 1}";
                    for (int e = clip.strikes[i]; e <= clip.strikes[i] + 1; e++)
                    {
                        var pose = clip.frames[e];
                        bool near = pose.Off_Tip[0] > pose.Blade_Tip[0];
                        CollectionAssert.AreEqual(near ? pose.Off_Tip : pose.Blade_Tip, pose.contact, where);
                        CollectionAssert.AreEqual(new[] { near ? HitPoint.BladeN : HitPoint.Blade }, move.hits[i].points, where);
                    }
                }
            }
        }

        [Test]
        public void BothKnivesMatchAcrossTheLandingAndGetUp()
        {
            var set = SpriteRoster.Get(HollowFlicker.Id);
            Assert.IsNotNull(set);
            var death = set.Clips[SpriteClips.Death];
            var launch = set.Clips[SpriteClips.Launched];
            var rise = set.Clips[SpriteClips.GetUp];
            Match(death.frames[Mathf.RoundToInt(.648f * death.frameCount)], launch.frames[launch.frameCount - 1], "landing");
            Match(death.frames[death.frameCount - 1], rise.frames[0], "get-up");

            void Match(SpriteExposure a, SpriteExposure b, string join)
            {
                float pixel = (join == "landing" ? 12f : 1f) / death.cellWidth;        // the launch ends a hair before that exposure (LANDS in moves_body.py)
                Assert.That(b.pivot, Is.EqualTo(a.pivot).Within(pixel), join + " hips");
                Assert.That(b.Blade_Hilt, Is.EqualTo(a.Blade_Hilt).Within(pixel), join + " right grip");
                Assert.That(b.Blade_Tip, Is.EqualTo(a.Blade_Tip).Within(pixel), join + " right tip");
                Assert.That(b.Off_Hilt, Is.EqualTo(a.Off_Hilt).Within(pixel), join + " left grip");
                Assert.That(b.Off_Tip, Is.EqualTo(a.Off_Tip).Within(pixel), join + " left tip");
            }
        }
    }
}
