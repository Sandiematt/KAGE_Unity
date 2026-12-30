using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        Fighter _lockOn;
        DynFx _lock;

        /// <summary>
        /// The mark on the mini-boss Kage's next execution would go to: four corners that close on its chest and hold there, over everybody. Asked for on every
        /// frame it should show; it goes by itself when it is not, and jumps to another foe with the corners open again. One mesh in the shared batch.
        /// </summary>
        public void ChainLock(Fighter kage, Fighter foe, Color colour)
        {
            if (foe == null) return;
            if (_lock != null && _lockOn == foe && _lock.t < _lock.life * .5f) return;
            bool again = _lock != null && _lockOn == foe && _lock.t < _lock.life;       // it goes on: no second closing in
            if (_lock != null) _lock.t = _lock.life;
            _lockOn = foe;
            var core = Color.Lerp(colour, Color.white, .55f);
            _lock = Dyn("ChainLock", AddHDR(2.2f), Order + 90, .3f, true, (rib, u) =>
            {
                if (kage == null || foe == null || foe.rb == null || (kage.ChainTarget != foe && u > .1f)) return;
                float closing = again ? 1f : KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / .4f));
                float half = Mathf.Lerp(.95f, .44f, closing), arm = .17f, wide = .035f, a = (again ? 1f : Mathf.Clamp01(u / .12f)) * (1f - Mathf.InverseLerp(.75f, 1f, u));
                Vector2 c = foe.SeenHips + Vector2.up * .3f;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                    Vector2 corner = c + new Vector2(sx * half, sy * half * 1.25f);
                    Bar(rib, corner, corner - new Vector2(sx * arm, 0f), wide, core.WithA(a));
                    Bar(rib, corner, corner - new Vector2(0f, sy * arm), wide, core.WithA(a));
                }
            });
        }

        static void Bar(Ribbon rib, Vector2 from, Vector2 to, float width, Color colour)
        {
            Vector2 d = (to - from).normalized, n = new Vector2(-d.y, d.x) * (width * .5f);
            rib.Break();
            rib.Add(from + n, from - n, colour, colour);
            rib.Add(to + n, to - n, colour.WithA(colour.a * .25f), colour.WithA(colour.a * .25f));
        }
    }
}
