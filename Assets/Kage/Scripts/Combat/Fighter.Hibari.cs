using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Hibari's fork needs of a fighter's body (docs/weapon-moves/hibari.md): the blow the bind does to whoever's weapon it has, wherever the end of the rod is, and the fork that comes up
    /// out of a blow. <see cref="HibariMoves"/> asks for both on the frames of its own moves; nobody else does.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>
        /// The bind bites: a blow of this move on <paramref name="foe"/>, who holds the other end of what is in the fork, so it needs no reach. It goes the way of every blow
        /// (<see cref="ResolveContact"/>): the opening his parried weapon left makes it a counter hit.
        /// </summary>
        internal void BindBlow(Fighter foe, HitWindow blow)
        {
            if (foe == null || foe == this || !foe.isActiveAndEnabled || foe.health <= 0f || foe.state is FState.KO or FState.Thrown) return;
            Vector2 at = foe.Pos + new Vector2(-facing * 0.22f, 1.12f);
            ResolveContact(foe, blow, HitZone.Body, at, BuildStrike(HitPoint.Blade, blow, new Vector2(facing * 0.02f, -0.02f), at));
        }

        /// <summary>Back + Weapon is waiting and his blow has met somebody: the fork comes up out of it. Steps ask on every frame from the blow's first link on.</summary>
        internal void IntoFork(MoveDef fork)
        {
            if (_buffer != Btn.S || _bufferFwd >= 0 || _bufferDy != 0 || _bufferAge > FairT.chainBuffer || !Grounded || !(moveHit || _moveContact)) return;
            var stance = Armed(fork);
            if (stance == null) return;
            ConsumeBuffer();
            FaceTargetForAttack();
            StartMove(stance);
        }
    }
}
