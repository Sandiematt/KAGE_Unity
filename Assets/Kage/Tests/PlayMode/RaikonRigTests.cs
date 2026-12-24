using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Raikon's gameplay skeleton in a fight, driven by scripted input.</summary>
    public class RaikonRigTests
    {
        static HeadlessFight Fight()
        {
            var f = new HeadlessFight(KageMoveScenarios.Seed, Foe.None, 0f, kageDef: CharacterCatalog.Get(Raikon.Id));
            f.Ctx.SimulateVisuals = true;
            return f;
        }

        [Test]
        public void RaikonSpawnsWithHisBodyScale()
        {
            using var f = Fight();
            f.Run(2);
            Assert.AreEqual(1.24f, f.Kage.transform.localScale.y, 1e-4f);
            Assert.AreEqual("raikon", f.Kage.CharacterId);
        }

        [Test]
        public void TheTachiIsHeldByTheHandBoneAndFollowsIt()
        {
            using var f = Fight();
            f.Run(2);
            var blade = f.Kage.rig.Bone(B.Sword);
            Assert.AreSame(f.Kage.rig.Bone(B.HandF), blade.parent);

            // The gameplay socket stays on the far hand throughout a swing.
            f.KageInput.Add(1, buttons: "S");
            Vector2 HandToBlade() => f.Kage.rig.Bone(B.HandF).InverseTransformPoint(blade.position);
            var before = HandToBlade();
            float moved = 0f;
            Vector2 hand0 = f.Kage.rig.Bone(B.HandF).position;
            for (int i = 0; i < 12; i++)
            {
                f.Run(1);
                moved = Mathf.Max(moved, ((Vector2)f.Kage.rig.Bone(B.HandF).position - hand0).magnitude);
                Assert.Less((HandToBlade() - before).magnitude, 0.25f, "the tachi stays in the hand");
            }
            Assert.Greater(moved, 0.05f, "the hand moved in the swing");
        }
    }
}
