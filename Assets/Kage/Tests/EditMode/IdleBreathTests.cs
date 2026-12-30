using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// He breathes calmly while he stands (the owner, 2026-12-29: "Kage's breathing in the idle state currently feels very shaky"): one drawing, a slow bend of it that nothing of the fight
    /// reads, his feet on the floor and no jump as he comes to stand. How it looks is for the eye (Tools/kage_combat/breath.py).
    /// </summary>
    public class IdleBreathTests
    {
        const float Frame = 1f / 60f;
        static readonly string[] Weapons = new[] { "mumei", "kagetsu", "shizuka", "fists" }.Concat(SpriteRoster.KageWeapons.Keys).Distinct().ToArray();

        [Test]
        public void ABreath_IsSlow_AndSmooth_AndComesFromNothing()
        {
            var breath = new IdleBreath(1f, true);
            breath.Step(Frame, false, false);
            Assert.AreEqual(0f, breath.On, "none before he stands");
            var starts = new List<float>();
            float last = 0f, pace = 0f, phase = 0f;
            for (int i = 0; i < 60 * 40; i++)
            {
                breath.Step(Frame, true, false);
                float full = IdleBreath.Full(breath.Phase) * breath.Shown, now = full - last;
                Assert.Less(Mathf.Abs(now), .04f, "a chest does not jump");
                Assert.Less(Mathf.Abs(now - pace), .004f, "nor start or stop at once");
                if (breath.Phase < phase) starts.Add(i * Frame);
                (last, pace, phase) = (full, now, breath.Phase);
            }
            for (int i = 1; i < starts.Count; i++) Assert.That(starts[i] - starts[i - 1], Is.InRange(3f, 4.2f), "seconds of a breath at rest");
        }

        [Test]
        public void AfterAFight_HeBreathesFaster_AndCalmsDown()
        {
            var breath = new IdleBreath(1f, true);
            for (int i = 0; i < 180; i++) breath.Step(Frame, false, true);
            Assert.AreEqual(1f, breath.Exertion);
            int Breaths(int frames)
            {
                int n = 0;
                for (int i = 0; i < frames; i++)
                {
                    float was = breath.Phase;
                    breath.Step(Frame, true, false);
                    if (breath.Phase < was) n++;
                }
                return n;
            }
            Assert.GreaterOrEqual(Breaths(60 * 7), 2);
            Assert.AreEqual(0f, breath.Exertion);
            for (int i = 0; i < 7; i++) breath.Step(Frame, false, false);
            Assert.AreEqual(0f, breath.On, "gone a tenth of a second after he stops standing");
        }

        [TestCaseSource(nameof(Weapons))]
        public void Kage_StandsInOneDrawing_AndOnlyThePictureBreathes(string weapon)
        {
            var root = new GameObject("Breath");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 45, manualClock: true);
                b.Context.SpriteFighters = true;
                b.AddGround();
                var def = CharacterCatalog.Get(KageCharacter.Id);
                def.weaponId = weapon;
                def.family = WeaponFamilies.FamilyIdOf(weapon);
                var kage = b.Spawn(def, 0, new ScriptedInput());
                var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
                b.Build().Begin();
                foe.ResetForRound(6f, -1f);
                kage.ResetForRound(-5f, 1f);
                kage.BeginFight();
                b.Loop.StepHeadless();
                var sprites = kage.Sprites;
                var idle = sprites.Set.Clips[SpriteClips.Idle];
                Vector2 tip = sprites.Weapon(1f), floor = sprites.Body.transform.position;
                float most = 0f;
                Vector2 head = floor + new Vector2(0f, 1.6f), before = default;
                for (int i = 0; i < 60 * 8; i++)
                {
                    b.Loop.StepHeadless();
                    Assert.AreEqual(FState.Idle, kage.state);
                    Assert.AreEqual(idle.sprites[idle.At(0f)], sprites.Body.sprite, "one drawing");
                    Assert.Less(Vector2.Distance(tip, sprites.Weapon(1f)), 1e-3f, "the weapon's point is where it was");
                    Assert.Less(sprites.Breath.Carries(floor).magnitude, 1e-5f, "his feet stand");
                    Vector2 now = sprites.Breath.Carries(head);
                    Assert.Less((now - before).magnitude, .001f, "a millimetre in a frame at most");
                    (before, most) = (now, Mathf.Max(most, now.y));
                }
                Assert.That(most, Is.InRange(.015f, .03f), "metres his head rises");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }
    }
}
