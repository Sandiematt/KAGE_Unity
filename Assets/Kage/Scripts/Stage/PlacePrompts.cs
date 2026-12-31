using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The single source of truth for arena action names, prompt hints and control-guide labels (SAN-354): both the in-world
    /// tutorial slips (<see cref="PlacePrompts"/>) and the controls guide (<see cref="ControlsOverlay"/>) read from here, and
    /// every key or button label comes from <see cref="KeyBindings"/>. Nothing is hard-coded twice.
    /// <para>SAN-339 adds Pick up and Throw here once throwables exist.</para>
    /// </summary>
    public static class ArenaControls
    {
        public const string ClimbName = "Climb";
        public const string DropThroughName = "Drop through";

        // SAN-339 adds Pick up and Throw action names and key helpers here.

        /// <summary>The keys shown on the CLIMB paper slip for <paramref name="device"/>.</summary>
        public static string[] ClimbKeys(InputDeviceKind device) =>
            new[] { KeyBindings.ClimbUpLabel(device), KeyBindings.Label(GameAction.Down, device) };

        /// <summary>The keys shown on the DROP THROUGH paper slip for <paramref name="device"/>.</summary>
        public static string[] DropThroughKeys(InputDeviceKind device) =>
            device == InputDeviceKind.Gamepad
                ? new[] { KeyBindings.Label(GameAction.Down, device), KeyBindings.Label(GameAction.Down, device) }
                : new[] { KeyBindings.Label(GameAction.Down, device), KeyBindings.ShortLabel(GameAction.Jump, device) };

        /// <summary>The separator between the two caps on the DROP THROUGH paper slip ("+" on keyboard, "," on gamepad).</summary>
        public static string DropThroughKeySeparator(InputDeviceKind device) =>
            device == InputDeviceKind.Gamepad ? "," : "+";

        /// <summary>The hint line under the CLIMB paper slip.</summary>
        public static string ClimbHint(InputDeviceKind _) => "Climb up and down a chain or ladder";

        /// <summary>The hint line under the DROP THROUGH paper slip, matching how each device drops through.</summary>
        public static string DropThroughHint(InputDeviceKind device) =>
            device == InputDeviceKind.Gamepad
                ? "Tap down twice to drop through the ledge"
                : "Hold down and jump to drop through the ledge";

        /// <summary>The CLIMB row value in <see cref="ControlsOverlay"/> (caps separated by <c>"  ·  "</c>, then five spaces and note).</summary>
        public static string ClimbGuideValue(InputDeviceKind device)
        {
            const string note = "     up and down";
            if (device == InputDeviceKind.Gamepad)
            {
                string up = KeyBindings.ClimbUpLabel(device);
                string down = KeyBindings.Label(GameAction.Down, device);
                return $"Stick {up} {down}  ·  D-pad {up} {down}{note}";
            }
            return JoinCaps(KeyBindings.ClimbUpLabel(device), KeyBindings.Label(GameAction.Down, device)) + note;
        }

        /// <summary>The DROP THROUGH row value in <see cref="ControlsOverlay"/>.</summary>
        public static string DropThroughGuideValue(InputDeviceKind device)
        {
            const string note = "     on a ledge";
            if (device == InputDeviceKind.Gamepad)
            {
                string down = KeyBindings.Label(GameAction.Down, device);
                return $"Stick {down} {down}  ·  D-pad {down} {down}{note}";
            }
            var keys = DropThroughKeys(device);
            return $"{keys[0]} + {keys[1]}{note}";
        }

        static string JoinCaps(params string[] labels)
        {
            var parts = new List<string>();
            foreach (var label in labels)
            {
                if (string.IsNullOrEmpty(label)) continue;
                foreach (var k in label.Split(new[] { " / " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = k.Trim();
                    if (!parts.Contains(trimmed)) parts.Add(trimmed);
                }
            }
            return string.Join("  ·  ", parts.ToArray());
        }
    }

    /// <summary>
    /// A small floating key hint above an object in the arena (SAN-354, for SAN-339's throwables and other interactables).
    /// Drawn by <see cref="Hud.SetWorldHint"/> and kept clear of Kage, active telegraphs and the boss bar.
    /// </summary>
    public struct WorldHint
    {
        /// <summary>The short bound key or button from <see cref="KeyBindings.ShortLabel"/>.</summary>
        public string key;
        /// <summary>Optional short verb beside the key cap (empty for a key-only tag).</summary>
        public string label;
        /// <summary>World position above the object.</summary>
        public Vector2 world;
    }

    /// <summary>
    /// One in-world tutorial prompt drawn on the Prologue's paper slip at a place (SAN-354). Shows whenever <see cref="When"/>
    /// returns a world anchor, until <see cref="Done"/> is true; once done on a save it is stored under <see cref="SaveFlag"/>
    /// and never returns on any road or retry.
    /// </summary>
    public sealed class PlacePrompt
    {
        public readonly string Id;
        /// <summary>The <see cref="Kage.Rules.SaveData.storyFlags"/> key recording completion (<c>"tutorial." + Id</c>).</summary>
        public readonly string SaveFlag;
        public readonly string Verb;
        public readonly Func<InputDeviceKind, string> Hint;
        public readonly Func<InputDeviceKind, string[]> Keys;
        public readonly Func<InputDeviceKind, string> KeySeparator;
        /// <summary>Returns the world position to anchor the slip at when it should show, or null to hide.</summary>
        public readonly Func<Vector2?> When;
        /// <summary>Returns true once Kage has performed the action (read from fight state or events, never raw keys).</summary>
        public readonly Func<bool> Done;
        /// <summary>Optional combat-event hook for prompts that complete on a <see cref="CombatEvent"/> (e.g., SAN-339's throw).</summary>
        public readonly Action<CombatEvent> OnEvent;

        public PlacePrompt(
            string id,
            string verb,
            Func<InputDeviceKind, string> hint,
            Func<InputDeviceKind, string[]> keys,
            Func<Vector2?> when,
            Func<bool> done,
            Func<InputDeviceKind, string> keySeparator = null,
            Action<CombatEvent> onEvent = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Prompt id is required.", nameof(id));
            Id = id;
            SaveFlag = PlacePrompts.FlagOf(id);
            Verb = verb ?? "";
            Hint = hint ?? (_ => "");
            Keys = keys ?? (_ => Array.Empty<string>());
            KeySeparator = keySeparator;
            When = when ?? (() => null);
            Done = done ?? (() => false);
            OnEvent = onEvent;
        }
    }

    /// <summary>
    /// Contextual tutorial prompts shown at places in an arena (SAN-354), plus small key hints above objects.
    /// Runs in the fight loop's late tick (<see cref="ILateTick"/>) so every check is deterministic.
    /// <para><b>Built-in climbing prompts</b> (<see cref="ForClimbingArena"/>):
    /// <list type="bullet">
    /// <item><b>CLIMB</b> (<c>tutorial.climb</c>): at a chain or ladder when Kage is near its foot and no foe is attacking, until <see cref="FState.Climb"/>.</item>
    /// <item><b>DROP THROUGH</b> (<c>tutorial.drop_through</c>): when Kage first stands on a drop-through ledge, until <see cref="Fighter.DroppingThrough"/>.</item>
    /// </list>
    /// Completion is persisted immediately in <see cref="Kage.Rules.SaveData.storyFlags"/> via the host's <c>markDone</c> callback, so once done
    /// on a save a prompt never returns on any road or retry.</para>
    /// <para><b>How to add a prompt (e.g. SAN-339 pick up / throw) and a small object key hint:</b></para>
    /// <code>
    /// // 1. Add a one-time paper-slip tutorial prompt (saved automatically under "tutorial.&lt;id&gt;"):
    /// prompts.Add(new PlacePrompt(
    ///     id: "pick_up",
    ///     verb: ArenaControls.PickUpName,
    ///     hint: d =&gt; "Grab an object lying in the arena",
    ///     keys: d =&gt; new[] { KeyBindings.Label(GameAction.Interact, d) },
    ///     when: () =&gt; NearestPickup(kage) is { } p &amp;&amp; !PlacePrompts.AnyFoeAttacking(ctx, kage) ? p.Pos + Vector2.up * 1.1f : (Vector2?)null,
    ///     done: () =&gt; kage.Carrying != null));
    ///
    /// // 2. A prompt that completes on a CombatEvent can pass onEvent to latch a bool read by done:
    /// bool threw = false;
    /// prompts.Add(new PlacePrompt(
    ///     id: "throw",
    ///     verb: ArenaControls.ThrowName,
    ///     hint: d =&gt; "Hurl what you carry at a foe",
    ///     keys: d =&gt; new[] { KeyBindings.Label(GameAction.Interact, d) },
    ///     when: () =&gt; kage.Carrying != null ? kage.Pos + Vector2.up * 2.35f : (Vector2?)null,
    ///     done: () =&gt; threw,
    ///     onEvent: e =&gt; { if (e.Source == kage &amp;&amp; /* thrown */) threw = true; }));
    ///
    /// // 3. Add a recurring small key hint above a world object (hidden automatically while a paper slip is up):
    /// prompts.AddHint(d =&gt; NearestPickup(kage) is { } p
    ///     ? new WorldHint { key = KeyBindings.ShortLabel(GameAction.Interact, d), label = ArenaControls.PickUpName, world = p.Pos + Vector2.up * 0.9f }
    ///     : (WorldHint?)null);
    /// </code>
    /// </summary>
    public sealed class PlacePrompts : ILateTick, IDisposable
    {
        /// <summary>Namespace prefix in <see cref="Kage.Rules.SaveData.storyFlags"/> for one-time place prompts.</summary>
        public const string FlagPrefix = "tutorial.";
        public const string ClimbId = "climb";
        public const string DropThroughId = "drop_through";

        /// <summary>Horizontal reach (metres) from a climb's X within which the CLIMB prompt shows.</summary>
        public const float ClimbPromptReach = 1.6f;
        /// <summary>Vertical tolerance (metres) above a climb's foot for Kage to count as standing near its foot.</summary>
        public const float ClimbFootTolerance = 0.45f;
        /// <summary>Height (metres) above feet/foot where a paper-slip prompt anchors.</summary>
        public const float SlipAnchorHeight = 2.35f;

        /// <summary>Returns the <see cref="Kage.Rules.SaveData.storyFlags"/> key for prompt <paramref name="id"/>.</summary>
        public static string FlagOf(string id) => FlagPrefix + id;

        readonly FightContext _ctx;
        readonly Fighter _kage;
        readonly Func<string, bool> _isDone;
        readonly Action<string> _markDone;
        readonly List<PlacePrompt> _prompts = new();
        readonly List<Func<InputDeviceKind, WorldHint?>> _hints = new();
        readonly HashSet<string> _doneLocal = new();
        readonly List<(string id, int frame)> _completed = new();

        PlacePrompt _current, _justCleared;
        Vector2 _currentAnchor, _doneAnchor;
        int _showFrames, _clearedAge = int.MaxValue;

        /// <summary>The last input device used; the host updates it from <see cref="InputDeviceTracker"/>.</summary>
        public InputDeviceKind Device { get; set; } = InputDeviceKind.Keyboard;

        /// <summary>The prompt currently showing, or null.</summary>
        public PlacePrompt Current => _current;
        /// <summary>World anchor of <see cref="Current"/>.</summary>
        public Vector2 CurrentAnchor => _currentAnchor;
        /// <summary>The prompt just cleared while its crossed-out gold slip floats away, or null.</summary>
        public PlacePrompt JustCleared => _justCleared;
        /// <summary>World anchor where <see cref="JustCleared"/> completed.</summary>
        public Vector2 DoneAnchor => _doneAnchor;
        /// <summary>Every prompt completed during this session, with its fight frame.</summary>
        public IReadOnlyList<(string id, int frame)> Completed => _completed;

        /// <summary>Raised when a prompt is cleared while on screen (for the clear sound).</summary>
        public event Action<string> PromptCleared;

        public PlacePrompts(FightContext ctx, Fighter kage, Func<string, bool> isDone, Action<string> markDone)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _kage = kage ?? throw new ArgumentNullException(nameof(kage));
            _isDone = isDone;
            _markDone = markDone;
            _ctx.Events.Published += OnEvent;
            _ctx.LateTicks.Add(this);
        }

        public void Dispose()
        {
            _ctx.Events.Published -= OnEvent;
            _ctx.LateTicks.Remove(this);
        }

        /// <summary>Registers a one-time paper-slip prompt evaluated in registration order.</summary>
        public PlacePrompts Add(PlacePrompt prompt)
        {
            if (prompt == null) throw new ArgumentNullException(nameof(prompt));
            _prompts.Add(prompt);
            return this;
        }

        /// <summary>Registers a recurring small key-hint query above an object (suppressed while a paper slip is showing).</summary>
        public PlacePrompts AddHint(Func<InputDeviceKind, WorldHint?> query)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            _hints.Add(query);
            return this;
        }

        /// <summary>
        /// Builds the climbing-arena prompt set (SAN-354): CLIMB near a climb's foot when no foe is attacking, and DROP THROUGH
        /// when Kage first stands on a drop-through ledge. Callers may <see cref="Add"/> or <see cref="AddHint"/> more entries on the returned instance.
        /// </summary>
        public static PlacePrompts ForClimbingArena(FightContext ctx, Fighter kage, Func<string, bool> isDone, Action<string> markDone)
        {
            var prompts = new PlacePrompts(ctx, kage, isDone, markDone);
            prompts.Add(new PlacePrompt(
                id: ClimbId,
                verb: ArenaControls.ClimbName,
                hint: ArenaControls.ClimbHint,
                keys: ArenaControls.ClimbKeys,
                when: () => ClimbAnchor(ctx, kage),
                done: () => kage.state == FState.Climb));
            prompts.Add(new PlacePrompt(
                id: DropThroughId,
                verb: ArenaControls.DropThroughName,
                hint: ArenaControls.DropThroughHint,
                keys: ArenaControls.DropThroughKeys,
                when: () => DropThroughAnchor(kage),
                done: () => kage.DroppingThrough,
                keySeparator: ArenaControls.DropThroughKeySeparator));
            return prompts;
        }

        /// <summary>True when any live enemy is in an attack move, committed to a pending blow/ultimate, or has an active hazard telegraph/strike.</summary>
        public static bool AnyFoeAttacking(FightContext ctx, Fighter kage)
        {
            if (ctx == null || kage == null) return false;
            var fighters = ctx.Fighters;
            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                if (f == null || f == kage || f.team == kage.team || f.state == FState.KO) continue;
                if (f.InAttackMove || f.PendingBlow || f.state == FState.Ultimate) return true;
            }
            var hazards = ctx.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                if (h == null || !h.Alive) continue;
                if (h.Owner == null || h.Owner.team != kage.team) return true;
            }
            return false;
        }

        static Vector2? ClimbAnchor(FightContext ctx, Fighter kage)
        {
            var floors = ctx?.Floors;
            if (floors == null || floors.Climbs.Count == 0) return null;
            if (!kage.CanClimb || !kage.Grounded || kage.state is FState.Climb or FState.KO) return null;
            if (AnyFoeAttacking(ctx, kage)) return null;
            Vector2 pos = kage.Pos;
            ArenaFloors.Climb best = null;
            float bestDist = float.MaxValue;
            var climbs = floors.Climbs;
            for (int i = 0; i < climbs.Count; i++)
            {
                var c = climbs[i];
                float dx = Mathf.Abs(c.X - pos.x);
                if (dx > ClimbPromptReach) continue;
                if (pos.y < c.Foot - Fighter.TakesHoldAbove || pos.y > c.Foot + ClimbFootTolerance) continue;
                if (dx < bestDist) { bestDist = dx; best = c; }
            }
            if (best == null) return null;
            return new Vector2(best.X, Mathf.Max(best.Foot, pos.y) + SlipAnchorHeight);
        }

        static Vector2? DropThroughAnchor(Fighter kage)
        {
            if (!kage.Grounded || kage.state is FState.Climb or FState.KO) return null;
            var ledge = kage.FloorLedge;
            if (ledge == null) return null;
            return new Vector2(kage.Pos.x, ledge.Top + SlipAnchorHeight);
        }

        // ---------------- views for the HUD ----------------

        /// <summary>The active paper-slip prompt view, fading in over 20 frames, or null.</summary>
        public PromptView? NowView() => _current == null ? null : new PromptView
        {
            verb = _current.Verb,
            hint = _current.Hint(Device),
            keys = _current.Keys(Device),
            keySep = _current.KeySeparator?.Invoke(Device),
            alpha = Mathf.Clamp01(_showFrames / 20f),
        };

        /// <summary>The prompt just completed: gold, crossed out, rising and fading over 1.2 s, or null.</summary>
        public PromptView? DoneView()
        {
            if (_justCleared == null) return null;
            float age = _clearedAge / 60f;
            return new PromptView
            {
                verb = _justCleared.Verb,
                hint = _justCleared.Hint(Device),
                keys = _justCleared.Keys(Device),
                keySep = _justCleared.KeySeparator?.Invoke(Device),
                done = true,
                alpha = 1f - Mathf.Clamp01((age - 0.45f) / 0.7f),
                rise = age * 75f,
            };
        }

        /// <summary>The active small object key hint for <see cref="Device"/>, or null while a paper slip is up or no object is in range.</summary>
        public WorldHint? CurrentHint()
        {
            if (_current != null || _hints.Count == 0) return null;
            for (int i = 0; i < _hints.Count; i++)
            {
                var h = _hints[i](Device);
                if (h.HasValue && (!string.IsNullOrEmpty(h.Value.key) || !string.IsNullOrEmpty(h.Value.label)))
                    return h;
            }
            return null;
        }

        // ---------------- deterministic tick ----------------

        bool IsDone(PlacePrompt p) => _doneLocal.Contains(p.Id) || (_isDone != null && _isDone(p.SaveFlag));

        void OnEvent(CombatEvent e)
        {
            for (int i = 0; i < _prompts.Count; i++)
            {
                var p = _prompts[i];
                if (p.OnEvent != null && !IsDone(p)) p.OnEvent(e);
            }
        }

        public void LateTick()
        {
            if (_clearedAge < int.MaxValue && ++_clearedAge > StretchTutorial.ClearedFrames)
            {
                _justCleared = null;
                _clearedAge = int.MaxValue;
            }

            // Completion runs first so an action performed on any frame (even before its prompt appeared) marks done and never nags later.
            for (int i = 0; i < _prompts.Count; i++)
            {
                var p = _prompts[i];
                if (IsDone(p)) continue;
                if (p.Done()) Complete(p, showClearedSlip: p == _current);
            }

            if (_current != null && !IsDone(_current))
            {
                var stay = _current.When();
                if (stay.HasValue)
                {
                    _currentAnchor = stay.Value;
                    _showFrames++;
                    return;
                }
                _current = null;
                _showFrames = 0;
            }

            for (int i = 0; i < _prompts.Count; i++)
            {
                var p = _prompts[i];
                if (IsDone(p)) continue;
                var at = p.When();
                if (!at.HasValue) continue;
                _current = p;
                _currentAnchor = at.Value;
                _showFrames = 1;
                return;
            }
        }

        void Complete(PlacePrompt p, bool showClearedSlip)
        {
            _doneLocal.Add(p.Id);
            _completed.Add((p.Id, _ctx.Clock.Frame));
            if (showClearedSlip)
            {
                _justCleared = p;
                _doneAnchor = _currentAnchor;
                _clearedAge = 0;
                _current = null;
                _showFrames = 0;
                PromptCleared?.Invoke(p.Id);
            }
            _markDone?.Invoke(p.SaveFlag);
        }
    }
}
