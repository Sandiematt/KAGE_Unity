using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>Fire that is not the arena's own (SAN-361: the Lamp Caster's) and the things that lie in it.</summary>
    public sealed partial class ArenaThings
    {
        /// <summary>Frames from the fire to the burst: time to run, less than after a throw.</summary>
        const int InFire = 45;

        /// <summary>
        /// <paramref name="by"/>'s fire burns on the floor at the height <paramref name="floor"/>, <paramref name="half"/> metres to either side of <paramref name="x"/>. A keg in it catches, and where
        /// Powder Bearers are no more of them than may burn at once. A lantern breaks and its oil burns on. Crates and jars don't mind.
        /// </summary>
        internal void Scorch(Fighter by, float x, float half, float floor)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var g = _all[i];
                if (!g.Lies || g.Burns || Mathf.Abs(g.Feet.x - x) > half + .1f || Mathf.Abs(g.Feet.y - floor) > .2f) continue;
                if (g.Explodes)
                {
                    if (_powder && g.Kind == RoadThing.Keg && Alight() >= MostAlight) continue;
                    if (g.thrower == null) g.thrower = by;          // so that Kage's guard holds against the burst, as against any other
                    Arm(g);
                    Light(g, InFire);
                }
                else if (g.Kind == RoadThing.Lantern)
                {
                    g.thrower = by;
                    Break(g);
                }
            }
        }
    }
}
