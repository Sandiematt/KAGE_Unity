using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The names <see cref="NichirinMoves"/> still calls on its frames. The Yari draws itself now, from the drawings and the fight's hooks
    /// (<see cref="NichirinFx"/>; its shapes are in Weapons/Vfx.Nichirin*.cs), so there is nothing left for them to draw. They go with those calls.
    /// </summary>
    public partial class Vfx
    {
        public void SunWheel(Vector2 centre, float face, float radius, float life) { }
        public void SunArc(Vector2 origin, float face, float height, float start, float sweep, float radius, float aspect, float life, float travel = 0.62f) { }
        public void SunRush(Vector2 origin, float face, float length) { }
        public void SunBreak(Vector2 origin, float face, float length) { }
    }
}
