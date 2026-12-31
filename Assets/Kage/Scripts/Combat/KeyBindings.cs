using System.Collections.Generic;
using System.Text;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace Kage
{
    /// <summary>
    /// A fight action the player can bind (ADR-0004). Directions on a gamepad are the left stick and the d-pad. <see cref="Confirm"/> and
    /// <see cref="SkipScene"/> are the story scene's (SAN-135): Confirm (or an attack) finishes a line or moves to the next, Skip scene ends it.
    /// </summary>
    public enum GameAction { Left, Right, Up, Down, Jump, Punch, Kick, Weapon, Special, Guard, Dash, Confirm, SkipScene, Interact, RageArt }

    /// <summary>Which kind of device a prompt shows the binding for.</summary>
    public enum InputDeviceKind { Keyboard, Gamepad }

    /// <summary>
    /// The one table of fight bindings (ADR-0004, SAN-86): each action's keyboard keys and gamepad buttons.
    /// <see cref="PlayerInputSource"/> reads it; tutorial prompts show <see cref="Label"/> (SAN-96). Directions on a
    /// gamepad also come from the left stick and the d-pad, which the input source reads as axes.
    /// <para>
    /// Keyboard: A/D or ←/→ move, W/↑/Space jump, S/↓ down, J (or Z) punch, K (or X) kick, L (or C) weapon,
    /// I rage art, U (or V) special, O (or B) guard, Shift dash.
    /// Gamepad: stick or d-pad, X/□ punch, A/✕ kick, Y/△ weapon, B/○ special, right stick click (R3) rage art, RB/R1 or RT/R2 guard, LB/L1 or LT/L2 dash.
    /// The rage art has a key of its own (I, by the owner's word, 2026-12-29), so the Special moved from I to its neighbour U.
    /// </para>
    /// </summary>
    public static class KeyBindings
    {
        static readonly Dictionary<GameAction, Key[]> Keys = new()
        {
            [GameAction.Left] = new[] { Key.A, Key.LeftArrow },
            [GameAction.Right] = new[] { Key.D, Key.RightArrow },
            [GameAction.Up] = new[] { Key.W, Key.UpArrow, Key.Space },
            [GameAction.Down] = new[] { Key.S, Key.DownArrow },
            [GameAction.Jump] = new[] { Key.Space, Key.W, Key.UpArrow },
            [GameAction.Punch] = new[] { Key.J, Key.Z },
            [GameAction.Kick] = new[] { Key.K, Key.X },
            [GameAction.Weapon] = new[] { Key.L, Key.C },
            [GameAction.Special] = new[] { Key.U, Key.V },
            [GameAction.RageArt] = new[] { Key.I },
            [GameAction.Guard] = new[] { Key.O, Key.B },
            [GameAction.Dash] = new[] { Key.LeftShift, Key.RightShift },
            [GameAction.Confirm] = new[] { Key.Enter, Key.Space, Key.NumpadEnter },
            [GameAction.SkipScene] = new[] { Key.Tab, Key.Backspace },
            [GameAction.Interact] = new[] { Key.E },
        };

        static readonly Dictionary<GameAction, GamepadButton[]> Buttons = new()
        {
            [GameAction.Left] = new[] { GamepadButton.DpadLeft },
            [GameAction.Right] = new[] { GamepadButton.DpadRight },
            [GameAction.Up] = new[] { GamepadButton.DpadUp },
            [GameAction.Down] = new[] { GamepadButton.DpadDown },
            [GameAction.Jump] = new GamepadButton[0],          // up on the stick or d-pad
            [GameAction.Punch] = new[] { GamepadButton.West },
            [GameAction.Kick] = new[] { GamepadButton.South },
            [GameAction.Weapon] = new[] { GamepadButton.North },
            [GameAction.Special] = new[] { GamepadButton.East },
            [GameAction.RageArt] = new[] { GamepadButton.RightStick },
            [GameAction.Guard] = new[] { GamepadButton.RightShoulder, GamepadButton.RightTrigger },
            [GameAction.Dash] = new[] { GamepadButton.LeftShoulder, GamepadButton.LeftTrigger },
            [GameAction.Confirm] = new[] { GamepadButton.South },
            [GameAction.SkipScene] = new[] { GamepadButton.Select },
            [GameAction.Interact] = new[] { GamepadButton.DpadUp },
        };

        /// <summary>The keyboard keys bound to <paramref name="action"/>, first one first.</summary>
        public static IReadOnlyList<Key> KeysOf(GameAction action) => Keys[action];

        /// <summary>The gamepad buttons bound to <paramref name="action"/>, first one first.</summary>
        public static IReadOnlyList<GamepadButton> ButtonsOf(GameAction action) => Buttons[action];

        /// <summary>True when a key or button bound to <paramref name="action"/> went down this rendered frame.</summary>
        public static bool Pressed(GameAction action, Keyboard kb, Gamepad gp)
        {
            if (kb != null) foreach (var k in Keys[action]) if (kb[k].wasPressedThisFrame) return true;
            if (gp != null) foreach (var b in Buttons[action]) if (gp[b].wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>True while a key or button bound to <paramref name="action"/> is held.</summary>
        public static bool Held(GameAction action, Keyboard kb, Gamepad gp)
        {
            if (kb != null) foreach (var k in Keys[action]) if (kb[k].isPressed) return true;
            if (gp != null) foreach (var b in Buttons[action]) if (gp[b].isPressed) return true;
            return false;
        }

        /// <summary>
        /// The bound key or button as a prompt shows it: "O" for Guard on the keyboard, "RB" on a gamepad. Several
        /// keyboard keys are joined with " / " ("J / Z"); a gamepad shows its first button.
        /// </summary>
        public static string Label(GameAction action, InputDeviceKind device)
        {
            if (device == InputDeviceKind.Gamepad)
            {
                var bs = Buttons[action];
                if (bs.Length == 0) return action == GameAction.Jump ? "↑" : "";
                return ButtonName(bs[0]);
            }
            var sb = new StringBuilder();
            foreach (var k in Keys[action])
            {
                if (sb.Length > 0) sb.Append(" / ");
                sb.Append(KeyName(k));
            }
            return sb.ToString();
        }

        /// <summary>The keyboard key bound only to a leap (never grabs a climb; lets go of one, Fighter.Floors.cs).</summary>
        public const Key LeapKey = Key.Space;

        /// <summary>
        /// The bound keys or button for climbing up: <see cref="GameAction.Up"/> without <see cref="LeapKey"/> on the keyboard
        /// (Space jumps and never takes hold of a climb), and <see cref="GameAction.Up"/> on a gamepad.
        /// </summary>
        public static string ClimbUpLabel(InputDeviceKind device)
        {
            if (device == InputDeviceKind.Gamepad) return Label(GameAction.Up, device);
            var sb = new StringBuilder();
            foreach (var k in Keys[GameAction.Up])
            {
                if (k == LeapKey) continue;
                if (sb.Length > 0) sb.Append(" / ");
                sb.Append(KeyName(k));
            }
            return sb.ToString();
        }

        /// <summary>The first bound key (keyboard) or button (gamepad) alone, for a short hint ("Enter", "Tab", "A / ✕").</summary>
        public static string ShortLabel(GameAction action, InputDeviceKind device)
        {
            if (device == InputDeviceKind.Gamepad) return Label(action, device);
            var ks = Keys[action];
            return ks.Length > 0 ? KeyName(ks[0]) : "";
        }

        static string KeyName(Key k) => k switch
        {
            Key.LeftArrow => "←", Key.RightArrow => "→", Key.UpArrow => "↑", Key.DownArrow => "↓",
            Key.LeftShift => "Shift", Key.RightShift => "Right Shift", Key.Space => "Space",
            Key.Enter => "Enter", Key.NumpadEnter => "Num Enter", Key.Backspace => "Backspace",
            _ => k.ToString(),
        };

        static string ButtonName(GamepadButton b) => b switch
        {
            GamepadButton.West => "X / □", GamepadButton.South => "A / ✕", GamepadButton.North => "Y / △", GamepadButton.East => "B / ○",
            GamepadButton.RightShoulder => "RB / R1", GamepadButton.RightTrigger => "RT / R2",
            GamepadButton.LeftShoulder => "LB / L1", GamepadButton.LeftTrigger => "LT / L2",
            GamepadButton.Select => "View / Share",
            GamepadButton.RightStick => "R3",
            GamepadButton.DpadLeft => "←", GamepadButton.DpadRight => "→", GamepadButton.DpadUp => "↑", GamepadButton.DpadDown => "↓",
            _ => b.ToString(),
        };
    }
}
