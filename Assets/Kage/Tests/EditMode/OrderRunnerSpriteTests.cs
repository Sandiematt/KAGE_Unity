using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class OrderRunnerSpriteTests
    {
        [Test]
        public void BothDaggersStayDrawnThroughEveryPose()
        {
            var set = SpriteRoster.Get(OrderRunner.Id);
            Assert.IsNotNull(set);
            foreach (var clip in set.Clips.Values)
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var image = clip.images[i];
                    Dagger(image.Blade_Hilt, image.Blade_Tip, $"{clip.id} {i} right");
                    Dagger(image.Off_Hilt, image.Off_Tip, $"{clip.id} {i} left");
                }

            void Dagger(float[] hilt, float[] tip, string where)
            {
                Assert.IsTrue(hilt is { Length: 2 } && tip is { Length: 2 }, where);
                // 20 mm of steel, from guard to tip, in a 172 / size mm cell.
                float length = Vector2.Distance(new Vector2(hilt[0], hilt[1]), new Vector2(tip[0], tip[1]));
                Assert.That(length, Is.EqualTo(20f * set.Size / 172f).Within(.002f), where);
            }
        }

        [Test]
        public void EachDaggerBlowUsesOnlyTheHandThatReachesKage()
        {
            var set = SpriteRoster.Get(OrderRunner.Id);
            Assert.IsNotNull(set);
            var moves = (OrderRunnerMoves)new MoveSets().For(CharacterCatalog.Get(OrderRunner.Id));
            foreach (var move in moves.Own)
            {
                if (move == moves.kick || move == moves.guard) continue;
                var clip = set.ForMove(move.id);
                Assert.AreEqual(move.hits.Count, clip.strikes.Length, move.id);
                for (int i = 0; i < clip.strikes.Length; i++)
                {
                    bool near = move == moves.low || (move == moves.burst && i == 0);
                    string where = $"{move.id} blow {i + 1}";
                    CollectionAssert.AreEqual(new[] { near ? HitPoint.BladeN : HitPoint.Blade }, move.hits[i].points, where);
                    for (int e = clip.strikes[i]; e <= clip.strikes[i] + 1; e++)
                    {
                        var pose = clip.frames[e];
                        var tip = near ? pose.Off_Tip : pose.Blade_Tip;
                        var other = near ? pose.Blade_Tip : pose.Off_Tip;
                        CollectionAssert.AreEqual(tip, pose.contact, where);
                        Assert.Greater(tip[0], other[0], where);
                    }
                }
            }
        }

        [Test]
        public void TheFallJoinsTheLaunchAndGetUpWithBothHandsInPlace()
        {
            var set = SpriteRoster.Get(OrderRunner.Id);
            Assert.IsNotNull(set);
            var fall = set.Clips[SpriteClips.Death];
            var launch = set.Clips[SpriteClips.Launched];
            var rise = set.Clips[SpriteClips.GetUp];
            SamePose(fall.frames[Mathf.RoundToInt(.648f * fall.frameCount)], launch.frames[launch.frameCount - 1], "landing");
            SamePose(fall.frames[fall.frameCount - 1], rise.frames[0], "get-up");

            void SamePose(SpriteExposure a, SpriteExposure b, string join)
            {
                float pixel = (join == "landing" ? 12f : 1f) / fall.cellWidth;        // the launch ends a hair before that exposure (LANDS in moves_body.py)
                Assert.That(b.pivot, Is.EqualTo(a.pivot).Within(pixel), join + " hips");
                Assert.That(b.Blade_Hilt, Is.EqualTo(a.Blade_Hilt).Within(pixel), join + " right grip");
                Assert.That(b.Blade_Tip, Is.EqualTo(a.Blade_Tip).Within(pixel), join + " right tip");
                Assert.That(b.Off_Hilt, Is.EqualTo(a.Off_Hilt).Within(pixel), join + " left grip");
                Assert.That(b.Off_Tip, Is.EqualTo(a.Off_Tip).Within(pixel), join + " left tip");
            }
        }
    }
}
