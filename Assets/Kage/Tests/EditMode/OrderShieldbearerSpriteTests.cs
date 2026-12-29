using Kage.CombatLab;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class OrderShieldbearerSpriteTests
    {
        [Test]
        public void EveryDrawingKeepsTheSpearAndShieldInHand()
        {
            var set = SpriteRoster.Get(OrderShieldbearer.Id);
            Assert.IsNotNull(set);
            float mm = set.Size / 172f;
            foreach (var clip in set.Clips.Values.Where(c => c.sources == null))      // a splice shows pictures of these (SpriteSplice)
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var pose = clip.images[i];
                    string where = $"{clip.id} drawing {i}";
                    // his level cut brings the spear round towards us, and it looks shorter on the way
                    Assert.That(Length(pose.Blade_Hilt, pose.Blade_Tip), clip.id == "shieldbearer.cut" || clip.id == "shieldbearer.rise" ? Is.InRange(8 * mm, 64 * mm + .002f) : Is.InRange(64 * mm - .002f, 64 * mm + .002f), where);
                    // The grip-to-boss normal turns 34 degrees towards us and tips up as he falls.
                    Assert.That(Length(pose.Off_Hilt, pose.Off_Tip), Is.InRange(9 * mm, 11.5f * mm), where);
                }

            static float Length(float[] a, float[] b)
            {
                Assert.IsTrue(a is { Length: 2 } && b is { Length: 2 });
                return Vector2.Distance(new Vector2(a[0], a[1]), new Vector2(b[0], b[1]));
            }
        }

        [Test]
        public void TheShieldCoversHisFrontThroughWindupStrikeAndRecovery()
        {
            var set = SpriteRoster.Get(OrderShieldbearer.Id);
            Assert.IsNotNull(set);
            foreach (var clip in set.Clips.Values)
            {
                // HitRecoil also plays on a broken guard. He can't brace during the fall or rise.
                if (clip.id is SpriteClips.HitRecoil or SpriteClips.Death or SpriteClips.Launched or SpriteClips.GetUp or SpriteClips.KnockOutLoser) continue;
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var pose = clip.images[i];
                    string where = $"{clip.id} drawing {i}";
                    Assert.Greater(pose.Off_Tip[0], pose.pivot[0] + .10f, where);
                    Assert.Greater(pose.Off_Tip[0], pose.Off_Hilt[0] + .05f, where);
                    Assert.That(pose.Off_Tip[1], Is.InRange(.33f, .54f), where);
                }
            }
        }

        [Test]
        public void AStaggerTipsTheShieldAwayFromHisChest()
        {
            var set = SpriteRoster.Get(OrderShieldbearer.Id);
            foreach (var image in set.Clips[SpriteClips.HitRecoil].images)
            {
                Assert.Less(image.Off_Tip[0] - image.pivot[0], .12f);
                Assert.Greater(image.Off_Tip[1] - image.Off_Hilt[1], .02f);
            }
        }

        [Test]
        public void BothHandsMatchWhereTheFallsJoin()
        {
            var set = SpriteRoster.Get(OrderShieldbearer.Id);
            var death = set.Clips[SpriteClips.Death];
            var launch = set.Clips[SpriteClips.Launched];
            Same(death.frames[Mathf.RoundToInt(.648f * death.frameCount)], launch.frames[launch.frameCount - 1]);
            Same(death.frames[death.frameCount - 1], set.Clips[SpriteClips.GetUp].frames[0]);

            void Same(SpriteExposure a, SpriteExposure b)
            {
                float pixel = 12f / death.cellWidth;        // the launch ends a hair before that exposure (LANDS in moves_body.py)
                Assert.That(b.pivot, Is.EqualTo(a.pivot).Within(pixel));
                Assert.That(b.Blade_Hilt, Is.EqualTo(a.Blade_Hilt).Within(pixel));
                Assert.That(b.Blade_Tip, Is.EqualTo(a.Blade_Tip).Within(pixel));
                Assert.That(b.Off_Hilt, Is.EqualTo(a.Off_Hilt).Within(pixel));
                Assert.That(b.Off_Tip, Is.EqualTo(a.Off_Tip).Within(pixel));
            }
        }

        [Test]
        public void EachStrikeUsesTheSpearPointOrShieldBoss()
        {
            var set = SpriteRoster.Get(OrderShieldbearer.Id);
            var own = (OrderShieldbearerMoves)new MoveSets().For(CharacterCatalog.Get(OrderShieldbearer.Id));
            foreach (var move in new[] { own.thrust, own.low, own.cut, own.rise, own.shove, AbilityCatalog.Get(OrderShieldbearer.BashId).move })
            {
                bool shield = move == own.shove || move.id == "shieldbearer.bash";
                CollectionAssert.AreEqual(new[] { shield ? HitPoint.Fist : HitPoint.Blade }, move.hits[0].points, move.id);
                var clip = set.ForMove(move.id);
                for (int e = clip.strikes[0]; e <= clip.strikes[0] + 1; e++)
                {
                    var pose = clip.frames[e];
                    if (shield) Assert.Greater(pose.Off_Tip[0], pose.Blade_Tip[0], move.id);
                    CollectionAssert.AreEqual(shield ? pose.Off_Tip : pose.Blade_Tip, pose.contact, move.id);
                }
            }
        }
    }
}
