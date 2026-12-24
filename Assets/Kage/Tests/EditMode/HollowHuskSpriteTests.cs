using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>What no shared test looks at: the Husk's falls joining up, and every heavy blow it throws leaving it open.</summary>
    public class HollowHuskSpriteTests
    {
        [Test]
        public void TheFallJoinsTheLaunchAndTheGetUp()
        {
            var set = SpriteRoster.Get(HollowHusk.Id);
            Assert.IsNotNull(set);
            var fall = set.Clips[SpriteClips.Death];
            var launch = set.Clips[SpriteClips.Launched];
            var rise = set.Clips[SpriteClips.GetUp];
            Same(fall.frames[Mathf.RoundToInt(.648f * fall.frameCount)], launch.frames[launch.frameCount - 1], "landing");
            Same(fall.frames[fall.frameCount - 1], rise.frames[0], "get-up");

            void Same(SpriteExposure a, SpriteExposure b, string join)
            {
                float pixel = (join == "landing" ? 12f : 1f) / fall.cellWidth;        // the launch ends a hair before that exposure (LANDS in moves_body.py)
                Assert.That(b.pivot, Is.EqualTo(a.pivot).Within(pixel), join + " hips");
                Assert.That(b.Blade_Hilt, Is.EqualTo(a.Blade_Hilt).Within(pixel), join + " fist");
                Assert.That(b.Blade_Tip, Is.EqualTo(a.Blade_Tip).Within(pixel), join + " knuckles");
            }
        }

        [Test]
        public void EveryHeavyBlowLeavesItOpen_AndItsArmourCoversTheGatheringOnly()
        {
            var own = (HollowHuskMoves)new MoveSets().For(CharacterCatalog.Get(HollowHusk.Id));
            var heavy = own.Own.Append(AbilityCatalog.Get(HollowHusk.SlamId).move).Where(m => m.hits.Any(w => w.heavy)).ToList();
            CollectionAssert.IsSupersetOf(heavy, new[] { own.swipe, own.hook, own.barge });
            foreach (var move in heavy)
            {
                var blow = move.hits[0];
                Assert.GreaterOrEqual(move.total - blow.to, 24, $"{move.id}: the opening after the blow");
                Assert.IsEmpty(move.chain, $"{move.id}: a heavy blow is never cut short");
                if (move.armorFrom < 0) continue;
                Assert.Less(move.armorFrom, blow.from, $"{move.id}: armoured as it gathers");
                Assert.LessOrEqual(move.armorTo, blow.to, $"{move.id}: and not a frame after the blow");
            }
            Assert.IsNull(own.Select(Btn.P, 0, 0, true, null), "nothing in the air: no drawing shows it");
        }
    }
}
