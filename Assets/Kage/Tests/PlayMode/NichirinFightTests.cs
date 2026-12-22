using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class NichirinWheelVisualTests
    {
        [TestCase(1)]
        [TestCase(-1)]
        public void Tip_trail_and_wheel_agree_with_the_rendered_blade_including_between_ticks(int side)
        {
            var previous = Vfx.I;
            var world = new GameObject("Tenrin visuals");
            try
            {
                world.AddComponent<Vfx>();
                using var fight = new HeadlessFight(KageMoveScenarios.Seed, Foe.Scripted, -side, side, 100,
                    kageDef: SpearFamilyFightTests.KageWith("nichirin"));
                fight.Ctx.SimulateVisuals = true;
                fight.RoninInput.Add(300);
                fight.KageInput.Add(1, dy: -1, buttons: "X").Add(300);
                var k = fight.Kage;
                fight.RunUntil(() => k.RageArtFrame == 35, 65);
                var stage = world.transform.Find("Tenrin");
                Assert.IsNotNull(stage);
                var wake = stage.Find("Yari wake").GetComponent<MeshFilter>();
                var thread = stage.Find("Yari thread").GetComponent<MeshRenderer>();
                var braid = Resources.Load<Mesh>("Kage/YariThread");
                Assert.IsNotNull(braid);
                Assert.AreSame(braid, thread.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreEqual("Kage/YariSilk", thread.sharedMaterial.shader.name);
                var mat = stage.Find("Solar wind").GetComponent<MeshRenderer>().sharedMaterial;
                var points = new System.Collections.Generic.List<Vector3>();
                int measured = 0;
                float lastAngle = 0f;
                Vector2 lastRadii = Vector2.zero, lastPass = Vector2.zero;
                int passes = 0;

                void CheckPose()
                {
                    Vector2 tip = k.rig.World(B.Sword, k.BladeDirLocal * (SpearMoves.BladeLength + 0.08f));
                    wake.sharedMesh.GetVertices(points);
                    Assert.IsNotEmpty(points);
                    Vector2 head = wake.transform.TransformPoint(points[0]);
                    Assert.Less((tip - head).magnitude, 0.002f, "trail starts on the point");
                    Vector4 spin = mat.GetVector("_Spin");
                    Vector2 source = stage.TransformPoint(new Vector3(spin.x, spin.y, 0));
                    Vector2 ray = tip - source;
                    float actual = KMath.Ang(new Vector2(ray.x * side, ray.y));
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(actual, -spin.z * Mathf.Rad2Deg)), 0.02f);
                    Assert.AreEqual(ray.magnitude, spin.w, 0.002f);
                    Assert.GreaterOrEqual(spin.z, lastAngle - 0.0001f, "spin never rewinds between hits");
                    lastAngle = spin.z;

                    Vector4 wheel = mat.GetVector("_Wheel");
                    Vector2 radii = new(wheel.z, wheel.w);
                    Assert.GreaterOrEqual(radii.x, lastRadii.x - 0.0001f, "rim width never contracts");
                    Assert.GreaterOrEqual(radii.y, lastRadii.y - 0.0001f, "rim height never contracts");
                    lastRadii = radii;
                    if (spin.z >= (passes + 1) * 2 * Mathf.PI - 0.001f)
                    {
                        Assert.Greater(radii.x, lastPass.x + 0.12f, "each turn broadens the wheel");
                        Assert.Greater(radii.y, lastPass.y + 0.20f, "each turn raises the rim");
                        lastPass = radii;
                        passes++;
                    }
                    measured++;
                }

                for (int i = 0; i < 180; i++)
                {
                    CheckPose();
                    if (k.RageArtFrame is >= 124 and <= 148)
                    {
                        Assert.IsTrue(thread.enabled);
                        var coils = stage.GetComponentsInChildren<MeshRenderer>()
                            .Where(r => r.name == "Sun binding" && r.enabled);
                        Assert.IsTrue(coils.Any(r => r.sortingOrder < fight.Ronin.rig.baseOrder));
                        Assert.IsTrue(coils.Any(r => r.sortingOrder > fight.Ronin.rig.baseOrder));
                        Vector4 dial = mat.GetVector("_Wheel");
                        Vector2 hub = new(dial.x, dial.y);
                        foreach (var bone in new[] { B.Head, B.HandF, B.HandN, B.FootF, B.FootN })
                        {
                            Vector2 point = stage.InverseTransformPoint(fight.Ronin.rig.Bone(bone).position);
                            Assert.Less(Vector2.Distance(hub, point), Mathf.Min(dial.z, dial.w) - 0.25f, bone.ToString());
                        }
                    }
                    if (k.RageArtFrame >= 160) break;
                    k.PoseOutput(0.5f, 0, 0);
                    CheckPose();
                    fight.Run(1);
                }
                Assert.AreEqual(6, passes);
                Assert.Greater(measured, 230);
                Assert.IsFalse(stage.GetComponentsInChildren<MeshRenderer>()
                    .Any(r => r.name == "Sun binding" && r.enabled), "release the binding on impact");
                Vector4 slam = mat.GetVector("_Wheel");
                Assert.AreEqual(1, mat.GetVector("_Impact").y, 0.001f, "pillar appears on contact");
                Assert.Less(slam.y, 0.4f);
                Assert.AreEqual(3, slam.x, 0.03f);
                Assert.AreEqual(6f, lastAngle / (2 * Mathf.PI), 0.025f);
                fight.Run(110);
                Assert.IsFalse(stage != null && stage.gameObject.activeSelf, "the trail ends with the cast");
            }
            finally
            {
                Object.DestroyImmediate(world);
                Vfx.I = previous;
            }
        }
    }

    public class NichirinFightTests
    {
        static HeadlessFight Fight(Foe foe, float gap = 1.52f, int level = 1) =>
            new(KageMoveScenarios.Seed, foe, -gap / 2, gap / 2, kageDef: SpearFamilyFightTests.KageWith("nichirin", level));

        [TestCase(-0.8f, 0.8f)]
        [TestCase(7.7f, 8.3f)]
        [TestCase(-7.7f, -8.3f)]
        public void Heavenly_Wheel_lifts_locks_and_slams_the_same_foe(float caster, float foe)
        {
            using var f = new HeadlessFight(KageMoveScenarios.Seed, Foe.Scripted, caster, foe, 100,
                kageDef: SpearFamilyFightTests.KageWith("nichirin"));
            f.RoninInput.Add(400);
            f.KageInput.Add(1, dy: -1, buttons: "X").Add(400);
            float plant = 0, lockX = 0;
            int seen = 0, last = -1;
            for (int i = 0; i < 330; i++)
            {
                f.Run(1);
                int a = f.Kage.RageArtFrame;
                if (a == last || a < 34 || a > 160) continue;
                last = a;
                if (a == 34) plant = f.Kage.Pos.x;
                Assert.AreEqual(plant, f.Kage.Pos.x, 0.035f, "Kage holds his ground");
                Assert.Less(f.Kage.Pos.y, 0.05f);
                Assert.AreEqual(Mathf.Sign(foe - caster), Mathf.Sign(f.Ronin.Pos.x - plant));
                if (a == 54) { Assert.That(f.Ronin.Pos.y, Is.InRange(0.4f, 0.8f)); seen++; }
                if (a == 95) { Assert.Greater(f.Ronin.Pos.y, 1.6f); seen++; }
                if (a == 124)
                {
                    lockX = f.Ronin.Pos.x;
                    Assert.Greater(f.Ronin.Pos.y, 1.45f);
                    Assert.AreEqual(FState.Hitstun, f.Ronin.state);
                    Assert.AreEqual(6, f.Events(CombatEventType.Hit).Count(e => e.MoveId == Fighter.Tenrin));
                    seen++;
                }
                if (a is >= 124 and < 160)
                {
                    Assert.AreEqual(lockX, f.Ronin.Pos.x, 0.01f);
                    Assert.AreEqual(0, f.Ctx.Clock.WorldScale);
                }
                if (a == 160)
                {
                    Assert.Less(f.Ronin.Pos.y, 0.15f);
                    Assert.AreEqual(FState.Launched, f.Ronin.state);
                    Assert.AreEqual(1, f.Ctx.Clock.WorldScale);
                    Assert.AreEqual(7, f.Events(CombatEventType.Hit).Count(e => e.MoveId == Fighter.Tenrin));
                    seen++;
                    break;
                }
            }
            Assert.AreEqual(4, seen);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void Tenrin_rotates_the_equipped_Yari_once_per_pass_without_effects(int facing)
        {
            using var f = Fight(Foe.Scripted, gap: 1.6f * facing);
            f.RoninInput.Add(400);
            var k = f.Kage;
            k.meter = 100;
            f.KageInput.Add(1, dy: -1, buttons: "X").Add(400);
            float previous = 0, travel = 0;
            int last = -1, turns = 0;
            for (int i = 0; i < 330; i++)
            {
                f.Run(1);
                int frame = k.RageArtFrame;
                if (frame < 34 || frame == last) continue;
                Vector2 tip = k.rig.World(B.Sword, k.BladeTipLocal);
                Vector2 tail = k.rig.World(B.Sword, -0.92f * k.BladeDirLocal);
                Vector2 shaft = tip - tail;
                float angle = KMath.Ang(new Vector2(shaft.x * facing, shaft.y));
                if (frame > 34 && frame <= 160)
                {
                    float delta = Mathf.DeltaAngle(previous, angle);
                    Assert.That(delta, Is.InRange(-35f, -0.1f), "shaft motion at " + frame);
                    travel += delta;
                }
                if (frame is 54 or 72 or 88 or 102 or 124 or 160)
                {
                    turns++;
                    Assert.AreEqual(-360f * turns, travel, 7f, "forward pass at " + frame);
                    Assert.Greater(shaft.x * facing, 2f);
                }
                Assert.Greater(Mathf.Min(tip.y, tail.y), -0.02f, "floor clearance at " + frame);
                if (frame <= 160)
                {
                    Vector2 normal = Vector2.Perpendicular(shaft).normalized;
                    float HandOffset(B hand) => Mathf.Abs(Vector2.Dot(k.rig.World(hand, k.def.fistLocal) - tail, normal));
                    Assert.Less(HandOffset(B.HandF), 0.02f, "primary grip at " + frame);
                    Assert.Less(HandOffset(B.HandN), 0.02f, "second grip at " + frame);
                }
                else Assert.Less(Mathf.Abs(angle), 12f, "stop at the slam");
                if (frame == 175) break;
                previous = angle;
                last = frame;
            }
            Assert.AreEqual(6, turns);
        }

        [Test]
        public void Interrupting_the_wheel_releases_the_suspended_fighter()
        {
            using var f = Fight(Foe.Scripted);
            f.RoninInput.Add(400);
            f.Kage.meter = 100;
            f.KageInput.Add(1, dy: -1, buttons: "X").Add(400);
            f.Run(105);
            Assert.Greater(f.Ronin.Pos.y, 1.4f);
            f.Kage.ResetForRound(-1, 1);
            f.Kage.BeginFight();
            Assert.AreEqual(1, f.Ctx.Clock.WorldScale);
            f.Run(90);
            Assert.Less(f.Ronin.Pos.y, 0.05f);
            Assert.AreEqual(1, f.Ronin.WorldTimeScale);
            Assert.AreNotEqual(FState.Hitstun, f.Ronin.state);
        }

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
