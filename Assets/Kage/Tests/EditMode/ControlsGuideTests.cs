using System.Linq;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// The controls guide (pause menu and title Codex) shows the fight's real bindings: every key and gamepad button the fight reads for an
    /// action (<see cref="KeyBindings"/>) is named on that action's row, so the guide cannot say "RB" for an art that RB does not throw.
    /// </summary>
    public class ControlsGuideTests
    {
        static string Row(string[][] rows, string name)
        {
            var r = rows.FirstOrDefault(x => x[0] == name);
            Assert.IsNotNull(r, "the guide has a " + name + " row");
            return r[1];
        }

        [TestCase("Punch", "J", "Z")]
        [TestCase("Kick", "K", "X")]
        [TestCase("Katana", "L", "C")]
        [TestCase("Shadow art", "U", "V")]
        [TestCase("Rage art", "I")]
        [TestCase("Guard", "O", "B")]
        [TestCase("Dash", "Shift")]
        public void Keyboard_rows_name_every_bound_key(string row, params string[] keys)
        {
            string text = Row(ControlsOverlay.KeyboardRows(), row);
            foreach (var k in keys) StringAssert.Contains(k, text);
        }

        [TestCase("Punch", "X")]
        [TestCase("Kick", "A")]
        [TestCase("Katana", "Y")]
        [TestCase("Shadow art", "B")]
        [TestCase("Rage art", "R3")]
        [TestCase("Guard", "RB", "RT")]
        [TestCase("Dash", "LB", "LT")]
        public void Gamepad_rows_name_every_bound_button(string row, params string[] buttons)
        {
            string text = Row(ControlsOverlay.GamepadRows(), row);
            foreach (var b in buttons) StringAssert.Contains(b, text);
        }

        [Test]
        public void Guard_and_dash_are_not_mixed_up_on_the_gamepad()
        {
            StringAssert.DoesNotContain("RT", Row(ControlsOverlay.GamepadRows(), "Dash"));
            StringAssert.DoesNotContain("RB", Row(ControlsOverlay.GamepadRows(), "Shadow art"));
        }

        [Test]
        public void Both_columns_list_the_same_actions_in_the_same_order()
        {
            CollectionAssert.AreEqual(ControlsOverlay.KeyboardRows().Select(r => r[0]).ToArray(), ControlsOverlay.GamepadRows().Select(r => r[0]).ToArray());
        }
    }
}
