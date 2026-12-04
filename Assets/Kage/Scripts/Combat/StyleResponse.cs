using System.Collections.Generic;

namespace Kage
{
    /// <summary>One step of a <see cref="StyleResponse"/>: a button, an ability, a walk, a dash, a wait or a held guard.</summary>
    public readonly struct StyleStep
    {
        public enum Kind { Press, Ability, Walk, Dash, Wait, Guard }

        public readonly Kind kind;
        /// <summary>Press: the button. Directions are relative to the foe's facing: fwd +1 toward Kage, -1 away; dy -1 down, +1 up.</summary>
        public readonly Btn btn;
        public readonly int fwd, dy;
        /// <summary>Walk, Wait and Guard: how many frames.</summary>
        public readonly int frames;
        /// <summary>Ability: the ability id (its slot is looked up on the fighter).</summary>
        public readonly string ability;

        StyleStep(Kind kind, Btn btn = Btn.None, int fwd = 0, int dy = 0, int frames = 0, string ability = null)
        {
            this.kind = kind; this.btn = btn; this.fwd = fwd; this.dy = dy; this.frames = frames; this.ability = ability;
        }

        /// <summary>A button with a direction: one move of the fighter's move set (Weapon + Down is its low cut, Punch + forward its throw).</summary>
        public static StyleStep Press(Btn b, int fwd = 0, int dy = 0) => new(Kind.Press, b, fwd, dy, 2);
        /// <summary>One of the character's abilities, pressed in its slot.</summary>
        public static StyleStep Ability(string id) => new(Kind.Ability, ability: id, frames: 1);
        /// <summary>Walks toward Kage (<paramref name="fwd"/> +1) or away (-1) for <paramref name="frames"/>.</summary>
        public static StyleStep Walk(int fwd, int frames) => new(Kind.Walk, fwd: fwd, frames: frames);
        /// <summary>A dash toward Kage (+1) or away (-1).</summary>
        public static StyleStep Dash(int fwd) => new(Kind.Dash, fwd: fwd, frames: 1);
        /// <summary>Stands still for <paramref name="frames"/> (a string's beat).</summary>
        public static StyleStep Wait(int frames) => new(Kind.Wait, frames: frames);
        /// <summary>Holds the guard up for <paramref name="frames"/>, as a stance the shared AI may parry out of.</summary>
        public static StyleStep Guard(int frames) => new(Kind.Guard, frames: frames);

        /// <summary>The step moves the foe away from Kage (a walk or dash back): it cannot start with a wall behind.</summary>
        public bool Retreats => (kind == Kind.Walk || kind == Kind.Dash) && fwd < 0;
    }

    /// <summary>
    /// What a <see cref="StyleRule"/> does when it fires: a move, an ability, a string, a step in or out, or a held guard; a sequence of
    /// <see cref="StyleStep"/>s played through the same input as the player's. Each step after the first waits until the fighter can take
    /// it (a button in the running move's chain window, anything else once the move is over), and the string is dropped if that takes longer
    /// than <see cref="AIInputSource.StyleStepMaxWait"/> frames or the foe is hit.
    /// </summary>
    public sealed class StyleResponse
    {
        readonly StyleStep[] _steps;

        public IReadOnlyList<StyleStep> Steps => _steps;

        StyleResponse(StyleStep[] steps)
        {
            if (steps == null || steps.Length == 0) throw new System.ArgumentException("a style response needs at least one step");
            _steps = steps;
        }

        /// <summary>One move: a button with a direction.</summary>
        public static StyleResponse Move(Btn b, int fwd = 0, int dy = 0) => new(new[] { StyleStep.Press(b, fwd, dy) });
        /// <summary>One of the character's abilities.</summary>
        public static StyleResponse Ability(string id) => new(new[] { StyleStep.Ability(id) });
        /// <summary>A string: moves, abilities, walks, dashes, waits and guards one after another.</summary>
        public static StyleResponse String(params StyleStep[] steps) => new(steps);
        /// <summary>A walking step toward Kage.</summary>
        public static StyleResponse StepIn(int frames) => new(new[] { StyleStep.Walk(1, frames) });
        /// <summary>A walking step away from Kage (never into a wall behind).</summary>
        public static StyleResponse StepOut(int frames) => new(new[] { StyleStep.Walk(-1, frames) });
        /// <summary>A dash toward Kage.</summary>
        public static StyleResponse DashIn() => new(new[] { StyleStep.Dash(1) });
        /// <summary>A dash away from Kage (never into a wall behind).</summary>
        public static StyleResponse DashOut() => new(new[] { StyleStep.Dash(-1) });
        /// <summary>A guard held for <paramref name="frames"/>.</summary>
        public static StyleResponse Guard(int frames) => new(new[] { StyleStep.Guard(frames) });

        /// <summary>
        /// True when the response can start now: its first step is not a retreat into a wall behind the foe, and its first ability (if it
        /// starts with one) is one of the character's, enabled and off cooldown.
        /// </summary>
        public bool CanStart(Fighter self, Fighter opp)
        {
            var first = _steps[0];
            if (first.Retreats && AIInputSource.WallBehind(self, opp)) return false;
            if (first.kind == StyleStep.Kind.Ability)
            {
                int slot = AIInputSource.SlotOf(self, first.ability);
                if (slot <= 0 || !self.AbilityReady(slot)) return false;
            }
            return true;
        }
    }
}
