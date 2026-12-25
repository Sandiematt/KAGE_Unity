using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsubame, the twin blades, Twin Storm (docs/weapon-vfx/tsubame.md): two swallows in a storm. Says when; <see cref="Vfx.TsubameStorm"/> has the shapes. It has no counter stance and no
    /// riposte. Its knock-outs are the fists' and the legs', and the storm goes with them.
    /// </summary>
    public sealed class TsubameFx : WeaponFx
    {
        public override string WeaponId => "tsubame";

        Vfx.TsubameStorm _storm;
        Vfx.TsubameStorm Storm => _storm ??= Vfx.TsubameFollow(Kage);

        /// <summary>The bolt is the stroke. A grab and a kunai cut nothing.</summary>
        public override bool OwnStroke(MoveDef move) => move != null && move.hits.Count > 0 && !move.isThrow;
        public override bool OwnFinisherStroke(string finisherId) => true;

        public override void Equip()
        {
            _storm?.End();
            _storm = null;
        }

        public override void Unequip() => Equip();

        public override void MoveStart(MoveDef move) => Storm?.Wake(move);
        public override void MoveEnd(MoveDef move, bool cut) { if (cut) _storm?.Broken(); }

        public override void Swing(in SwingFx s) => Storm?.Swung(s);
        public override void SwingFrame(in SwingFx s) => _storm?.Falling(s);
        public override void SwingEnd(in SwingFx s, bool landed) => _storm?.Spent(s, landed);

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (Storm == null) return false;
            Storm.Land(at, dir, info.w.sword, strong);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (Storm == null) return false;
            Storm.Turned(at, dir);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            if (Storm == null) return false;
            Storm.Parry(at, toward, perfect);
            return true;
        }

        /// <summary>The Pass leaves shades of its own, and the Cross Slash draws its own lines. The dust stays the game's.</summary>
        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (Storm == null) return false;
            if (kind == FxKind.AfterImage) Storm.Passing(frame);
            return kind is FxKind.AfterImage or FxKind.SlashLine;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (Storm == null) return false;
            Storm.Dash(frame, dir, grounded);
            return true;
        }

        public override void Step(Vector2 at, float weight) => Storm?.Step(at, weight);

        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            if (Storm == null) return false;
            Storm.KnockOut(blow, last, at, dir);
            return true;
        }

        public override void Tick(float dt, float real) => Storm?.Tick(dt, real);
    }
}
