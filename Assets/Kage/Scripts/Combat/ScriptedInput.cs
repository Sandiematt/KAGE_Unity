using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// Plays a fixed list of inputs (frames held + buttons on the first frame). Used to drive
    /// fighters from the Unity CLI (`unity command script eval`) for automated play tests.
    /// </summary>
    public class ScriptedInput : IInputSource
    {
        struct Step { public int frames; public FrameInput input; }
        readonly Queue<Step> _q = new();
        Step _cur;
        int _left;
        public bool Done => _left <= 0 && _q.Count == 0;
        public IInputSource fallback;
        /// <summary>The Weapon button is down from first to last, as a player holds it for the Tremor Drag. A step only presses it.</summary>
        public bool holdWeapon;

        /// <summary>
        /// dx is relative to the fighter's facing. Buttons P, K, S, X and R (Rage Art) are pressed on the step's first frame; G (Guard) is
        /// held for the whole step and pressed on its first frame (ADR-0004). <paramref name="dash"/> presses Dash on the first frame.
        /// </summary>
        public ScriptedInput Add(int frames, int fwd = 0, int dy = 0, string buttons = "", bool tapFwd = false, bool tapBack = false, bool dash = false, int ability = 0)
        {
            var f = new FrameInput { dx = fwd, dy = dy, p = buttons.Contains("P"), k = buttons.Contains("K"), s = buttons.Contains("S"), x = buttons.Contains("X"), rage = buttons.Contains("R"), dash = dash, ability = ability };
            f.guard = f.guardPressed = buttons.Contains("G");
            f.tapRight2 = tapFwd; f.tapLeft2 = tapBack;
            _q.Enqueue(new Step { frames = frames, input = f });
            return this;
        }

        public void Sample() { fallback?.Sample(); }

        public FrameInput Poll(Fighter self)
        {
            if (_left <= 0)
            {
                if (_q.Count == 0) return fallback != null ? fallback.Poll(self) : default;
                _cur = _q.Dequeue();
                _left = _cur.frames;
            }
            bool first = _left == _cur.frames;
            _left--;
            var o = _cur.input;
            float face = self.facing;
            o.dx = (int)(o.dx * face);
            bool tf = o.tapRight2, tb = o.tapLeft2;
            o.tapRight2 = o.tapLeft2 = false;
            if (first)
            {
                if (tf) { if (face > 0) o.tapRight2 = true; else o.tapLeft2 = true; }
                if (tb) { if (face > 0) o.tapLeft2 = true; else o.tapRight2 = true; }
            }
            else { o.p = o.k = o.s = o.x = o.rage = o.dash = o.guardPressed = false; o.ability = 0; }
            return o;
        }
    }
}
