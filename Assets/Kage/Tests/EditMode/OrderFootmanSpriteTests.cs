using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class OrderFootmanSpriteTests
    {
        [Test]
        public void TheBodyAndCutterMeetAtBothEndsOfTheLanding()
        {
            var set = SpriteRoster.Get(OrderFootman.Id);
            Assert.IsNotNull(set);
            var fall = set.Clips[SpriteClips.Death];
            var launch = set.Clips[SpriteClips.Launched];
            var rise = set.Clips[SpriteClips.GetUp];

            // SpriteFall resumes the fall at 64.8 %. Compare the nearest authored pose.
            int landing = Mathf.RoundToInt(.648f * fall.frameCount);
            SamePose(fall.frames[landing], launch.frames[launch.frameCount - 1], "landing");
            SamePose(fall.frames[fall.frameCount - 1], rise.frames[0], "get-up");

            void SamePose(SpriteExposure a, SpriteExposure b, string join)
            {
                float pixel = (join == "landing" ? 12f : 1f) / fall.cellWidth;        // the launch ends a hair before that exposure (LANDS in moves_body.py)
                Assert.That(b.pivot, Is.EqualTo(a.pivot).Within(pixel), join + " hips");
                Assert.That(b.Blade_Hilt, Is.EqualTo(a.Blade_Hilt).Within(pixel), join + " hilt");
                Assert.That(b.Blade_Tip, Is.EqualTo(a.Blade_Tip).Within(pixel), join + " tip");
            }
        }
    }
}
