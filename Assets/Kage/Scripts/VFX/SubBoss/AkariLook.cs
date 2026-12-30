using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's combat look. What strikes, lands and is stopped has a cue in her fight (<see cref="RingCue"/>), so the shared sparks, glints and trails stay away; the slot of the blade only sees to it that her aura
    /// stands about her from the first moment of a fight.
    /// </summary>
    public sealed class AkariLook : CombatLook
    {
        sealed class Quiet : WeaponTrail
        {
            readonly Fighter _f;
            internal Quiet(Fighter f) => _f = f;

            public override void Tick(bool emit, Vector2 inner, Vector2 outer)
            {
                if (_f != null && _f.Phases != null && _f.PresentsCombat && AkariAura.Of(_f) == null) AkariAura.Attach(_f, Mathf.Clamp(_f.Phases.Index, 0, 2));
            }

            public override void Dispose() { }
        }

        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => new Quiet(slot == TrailSlot.Blade ? f : null);

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit) => true;

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w) => true;

        /// <summary>Her own tells are the rings that close on a fist or a heel, so the shared glint stays away.</summary>
        public override bool Glint(Fighter f) => true;
    }
}
