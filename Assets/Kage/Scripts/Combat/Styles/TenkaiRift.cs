using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai's rift, beside the hook that keeps it (<see cref="Fighter.StylePlace"/>): once a frame it has the fighter look after his rift, which closes when he falls (<see cref="Fighter.KeepRift"/>), and
    /// it hears it shut. What is seen of it is the weapon's own (<see cref="TenkaiFx"/>).
    /// </summary>
    public sealed class TenkaiRift : MonoBehaviour, ILateTick
    {
        Fighter _who;
        FightContext _ctx;
        Vector2 _at;
        bool _open;

        /// <summary>Asked by every breach as it begins. One for a fighter, and it is in the late ticks of his fight once.</summary>
        internal static void Watch(Fighter self)
        {
            if (self == null || self.ctx == null) return;
            if (!self.TryGetComponent(out TenkaiRift rift)) rift = self.gameObject.AddComponent<TenkaiRift>();
            rift._who = self;
            if (rift._ctx == self.ctx) return;
            rift._ctx = self.ctx;
            self.ctx.LateTicks.Add(rift);
        }

        /// <summary>After the hits of a frame, so that a fall and the rift go together. Nothing here depends on what is drawn.</summary>
        public void LateTick()
        {
            if (this == null || _who == null || _who.ctx != _ctx) return;
            _who.KeepRift();
            bool open = _who.RiftSeen(out var at, out _);
            if (open) _at = at;
            else if (_open && _who.move != TenkaiMoves.Close) _who.RiftShuts(_at);       // the Closing Cut has a sound of its own
            _open = open;
        }
    }
}
