using UnityEngine;

namespace Kage
{
    public sealed partial class AkariAura
    {
        /// <summary>Petals a second in the standing blizzard round her fight, by phase (the hanafubuki pass, docs/akari-fans-combat.md).</summary>
        static readonly float[] BlizzardRate = { 16f, 28f, 44f, 62f };
        float _blizzard;

        /// <summary>
        /// The standing blizzard: petals blowing across the whole fight toward Kage, a little gusty, thicker each phase, more than twice as thick
        /// while she attacks, thinning as she falls or vanishes (Vfx.HanaDrift draws each petal).
        /// </summary>
        void Blizzard(Vfx v, float dt)
        {
            if (dt <= 0f || _alive <= 0f) return;
            float rate = BlizzardRate[Mathf.Clamp(_phase, 0, 3)] * (_f.IsAttacking ? 2.2f : 1f) * _alive * (1f - 0.5f * _hide);
            _blizzard += rate * dt;
            int n = (int)_blizzard;
            if (n <= 0) return;
            _blizzard -= n;
            Vector2 me = _f.Pos;
            Vector2 foe = _f.opponent != null ? _f.opponent.Pos : me + Vector2.right * (_f.facing * 2f);
            float toward = foe.x >= me.x ? 1f : -1f;
            float wind = toward * (1.1f + 0.35f * _phase) * (0.75f + 0.45f * Mathf.Sin(_t * 0.9f) * Mathf.Sin(_t * 0.37f + 1.3f));
            Vector2 mid = (me + foe) * 0.5f;
            for (int i = 0; i < n; i++) v.HanaDrift(mid, _groundY, wind, _phase);
        }
    }
}
