using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The bar across the road (<see cref="GonryuAbilities.TollBar"/>). When it has come down it stays level at the height of a head, and a Kage on his feet outside it can't walk through:
    /// the end of it is his wall for as long as it lies there. It hurts nobody.
    /// <para>
    /// Nothing in the game shut a road for a part of a second and only to one who stands, so this is Gonryu's alone. What holds Kage is the cage Hannya's Prison has
    /// (<see cref="Fighter.Cage"/>), with one side.
    /// </para>
    /// <list type="bullet">
    /// <item>Whoever is low goes under: he crouches, rolls, slides or dashes, and from then on it holds him no more, wherever he stands up.</item>
    /// <item>It never moves while it holds and has only this one side, so nobody is pushed by it, and never against the edge. With less than <see cref="Room"/> metres of road
    /// behind him it does not hold him at all.</item>
    /// <item>It lets go the frame the move ends, whatever ended it.</item>
    /// </list>
    /// </summary>
    sealed class GonryuTollBar : ILateTick
    {
        /// <summary>The frames of the move in which the bar lies across the road.</summary>
        public const int From = 45, To = 68;
        /// <summary>Metres: how near his middle comes to the end of the bar, and the road he must have behind him.</summary>
        const float Skin = 0.34f, Room = 1.1f;

        readonly Fighter _f;
        Fighter _held;
        bool _under;

        GonryuTollBar(Fighter f) => _f = f;

        /// <summary>From the first cast on there is one watching over each fighter who has the move, for as long as the fight lasts.</summary>
        internal static void Watch(Fighter f)
        {
            if (f == null || f.ctx == null) return;
            foreach (var t in f.ctx.LateTicks) if (t is GonryuTollBar b && b._f == f) return;
            f.ctx.LateTicks.Add(new GonryuTollBar(f));
        }

        /// <summary>He is low enough to pass, or on his way through.</summary>
        static bool Low(Fighter kage) => kage.LowGuard && kage.Grounded || kage.state is FState.Crouch or FState.Dash || kage.IsDown || kage.PassesThrough;

        public void LateTick()
        {
            var kage = _f != null && _f.IsAttacking && _f.move != null && _f.move.id == GonryuAbilities.TollBar ? _f.opponent : null;
            if (kage == null || kage.state == FState.KO || _f.moveFrame < From || _f.moveFrame > To)
            {
                Free();
                _under = false;
                return;
            }
            float ahead = (kage.Pos.x - _f.Pos.x) * _f.facing, end = _f.StrikeExtent(_f.move, _f.move.hits[0]);
            if (Low(kage) || ahead < end) _under = true;
            float room = _f.facing > 0f ? kage.StageRight - kage.Pos.x : kage.Pos.x - kage.StageLeft;
            if (_under || room < Room) { Free(); return; }
            // never nearer than he stands now, so that it takes hold of him without moving him
            float x = _f.Pos.x + _f.facing * Mathf.Min(ahead, end + Skin);
            if (_f.facing > 0f) kage.Cage(_f, x, Far); else kage.Cage(_f, -Far, x);
            _held = kage;
        }

        const float Far = 1000f;

        void Free()
        {
            if (_held != null && _held.CagedBy == _f) _held.Uncage();
            _held = null;
        }
    }
}
