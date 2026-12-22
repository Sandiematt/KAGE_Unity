using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class NichirinFightTests
    {
        static HeadlessFight Fight(Foe foe, float gap = 1.52f, int level = 1) =>
            new(KageMoveScenarios.Seed, foe, -gap / 2, gap / 2, kageDef: SpearFamilyFightTests.KageWith("nichirin", level));

        [Test]
        public void Weapon_string_rotates_through_a_full_turn_and_returns_to_guard()
        {
            using var f = Fight(Foe.None);
            f.KageInput.Add(1, buttons: "S").Add(12).Add(1, buttons: "S").Add(13).Add(1, buttons: "S");
            float previous = 0, turn = 0;
            bool tracking = false;
            for (int i = 0; i < 100; i++)
            {
                f.Run(1);
                var k = f.Kage;
                if (k.state != FState.Attack || k.move.id != "nichirin.wheel" || k.moveFrame < 5 || k.moveFrame > 31) continue;
                Vector2 tip = k.rig.World(B.Sword, k.BladeTipLocal);
                float angle = KMath.Ang(tip - k.rig.World(B.Sword, k.BladeBaseLocal));
                if (tracking) turn += Mathf.DeltaAngle(previous, angle);
                tracking = true;
                previous = angle;
                Assert.Greater(tip.y, -0.035f, "wheel frame " + k.moveFrame);
            }
            CollectionAssert.AreEqual(new[] { "nichirin.cut", "nichirin.reverse", "nichirin.wheel" },
                f.Events(CombatEventType.MoveStarted).Select(e => e.MoveId));
            Assert.Less(turn, -360f);
            Assert.AreEqual(FState.Idle, f.Kage.state);
        }

        [Test]
        public void The_three_weapon_inputs_link_all_four_impacts_in_a_duel()
        {
            using var f = Fight(Foe.Scripted);
            f.RoninInput.Add(120);
            f.KageInput.Add(1, buttons: "S").Add(12).Add(1, buttons: "S").Add(13).Add(1, buttons: "S");
            f.Run(110);
            CollectionAssert.AreEqual(new[] { "nichirin.cut", "nichirin.reverse", "nichirin.wheel", "nichirin.wheel" },
                f.Events(CombatEventType.Hit).Select(e => e.MoveId));
        }

        [TestCase(0, 0, false, "nichirin.cut")]
        [TestCase(0, -1, false, "nichirin.orbit")]
        [TestCase(0, 1, false, "nichirin.rise")]
        [TestCase(1, 0, false, "nichirin.fall")]
        [TestCase(0, 0, true, "nichirin.rush")]
        public void Directional_attacks_connect(int forward, int dy, bool dash, string id)
        {
            using var f = Fight(Foe.Scripted, dash ? 2.65f : 1.52f);
            f.RoninInput.Add(120);
            if (dash) f.KageInput.Add(1, fwd: 1, dash: true).Add(5, fwd: 1);
            f.KageInput.Add(1, fwd: forward, dy: dy, buttons: "S");
            f.Run(70);
            Assert.IsTrue(f.Events(CombatEventType.Hit).Any(e => e.MoveId == id && e.TargetId == "ronin"), id);
        }

        [TestCase(1)]
        [TestCase(8)]
        public void Both_passes_of_the_wheel_land_and_equipping_Mizuchi_restores_its_moves(int level)
        {
            using var f = Fight(Foe.Scripted, level: level);
            f.RoninInput.Add(120);
            var m = (NichirinMoves)f.Kage.moves;
            Assert.AreSame(m.wheel, m.rush.chain[Btn.S]);
            f.Kage.StartMove(m.wheel);
            f.Run(70);
            Assert.AreEqual(2, f.Events(CombatEventType.Hit).Count(e => e.MoveId == m.wheel.id));
            f.Kage.EquipWeapon("mizuchi");
            Assert.IsInstanceOf<SpearMoves>(f.Kage.moves);
            Assert.IsFalse(f.Kage.rig.Renderers.Any(r => r != null && r.name.StartsWith("Nichirin_")));
        }
    }
}
