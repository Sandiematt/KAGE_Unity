using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai's rifts, beside the hook that keeps them (<see cref="Fighter.StylePlace"/>): once a frame it has the fighter look after them, and they close when he falls
    /// (<see cref="Fighter.KeepRift"/>). What is seen of them is the weapon's own (<see cref="TenkaiFx"/>).
    /// </summary>
    public sealed class TenkaiRift : MonoBehaviour, ILateTick
    {
        Fighter _who;
        FightContext _ctx;

        /// <summary>Asked by every blow that can tear one as it begins. One for a fighter, and it is in the late ticks of his fight once.</summary>
        internal static void Watch(Fighter self)
        {
            if (self == null || self.ctx == null) return;
            if (!self.TryGetComponent(out TenkaiRift rift)) rift = self.gameObject.AddComponent<TenkaiRift>();
            rift._who = self;
            if (rift._ctx == self.ctx) return;
            rift._ctx = self.ctx;
            self.ctx.LateTicks.Add(rift);
        }

        /// <summary>After the hits of a frame, so that a fall and the rifts go together. Nothing here depends on what is drawn.</summary>
        public void LateTick()
        {
            if (this == null || _who == null || _who.ctx != _ctx) return;
            _who.KeepRift();
        }
    }
}
