using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-vfx/ryujin.md): three points and the two gaps between them. A blow leaves three horns that run together behind it, dark and dry. Lightning stands in the gaps
    /// only where the points themselves have landed, in the catch, and in the storm he calls. While somebody in the air is within reach of the fork, a spark goes from horn to horn: now.
    /// <para>Every stroke is read off the move's own hit windows: it begins two frames before the first and is gone eight after it, whatever the table says.</para>
    /// </summary>
    public sealed partial class RyujinFx : LegendaryWeaponFx
    {
        public override string WeaponId => "ryujin";

        /// <summary>The frame of the fork on which it caught somebody, -1 when it has not.</summary>
        int _caught = -1;
        /// <summary>The points themselves have landed in this move, or the storm has.</summary>
        bool _lit;

        protected override void Forget() { base.Forget(); _caught = -1; _lit = false; }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null)
            {
                if (Kage.InGuardStance) Barred(r, Weapon(0f), Weapon(1f));
                else if (Kage.SkyPrey) Beckon(r, Weapon(0f), Weapon(1f));
                return;
            }
            if (move.hits.Count == 0) return;
            int on = move.hits[0].from, gone = on + 7;
            switch (move.id)
            {
                case "ryujin.thrust": Thrust(r, on - 2, gone, 1.05f, 1.7f); break;
                case "ryujin.impale": Thrust(r, on - 2, gone, 1.2f, 2.1f); break;
                case "ryujin.jab": Thrust(r, on - 1, gone - 2, .76f, 1f); break;
                case "ryujin.step": Thrust(r, on - 2, gone - 1, .9f, 1.35f); break;
                case "ryujin.lowJab": Thrust(r, on - 1, gone - 2, .74f, 1f); break;
                case "ryujin.airJab": Thrust(r, on - 1, gone, .8f, 1.1f); break;
                case RyujinMoves.BlinkId: Sweep(r, on - 2, gone + 2, 1.35f, 3f); break;
                case RyujinMoves.ClaimId: Thrust(r, on - 1, gone + 1, 1.45f, 2.3f); break;
                case "ryujin.check": Sweep(r, on - 3, gone - 1, .95f, 2.1f); break;
                case "ryujin.rake": Sweep(r, on - 3, gone, 1.05f, 2.4f); break;
                case "ryujin.pin": Sweep(r, on - 2, gone, .9f, 1.7f); break;
                case RyujinMoves.ProngsId: Sweep(r, on - 3, gone + 1, 1.2f, 2.6f); break;
                case RyujinMoves.SweepId: Sweep(r, on - 3, gone, 1.05f, 2.3f); break;
                case RyujinMoves.StormId: Sweep(r, on - 3, gone, 1.3f, 2.9f); break;
                case RyujinMoves.ForkId: Sweep(r, on - 2, _caught >= 0 ? 0 : gone, 1.05f, 1.7f); break;
                case "ryujin.plunge": Thrust(r, on - 2, Kage.Grounded ? 0 : move.hits[0].to + 2, .95f, 1.5f); break;
            }
            Vector2 neck = path[0].grip, point = path[0].tip;
            if (move.id == RyujinMoves.ForkId && _caught >= 0 && Kage.CaughtFalling) Held(r, neck, point, frame - _caught);
            else if (move.id == RyujinMoves.ClaimId && frame < on) Held(r, neck, point, RyujinMoves.Holds + frame);
            else if (move.id == RyujinMoves.StormId && frame >= 3 && frame <= on) Gather(r, neck, point, frame / (float)on);
            else if (_lit && struck >= 0 && frame <= struck + 8) Gaps(r, neck, point, 1f - (frame - struck) / 9f);
            else if (frame > move.hits[0].to && Kage.moveHit && Kage.SkyPrey) Beckon(r, neck, point);
        }

        public override void Swing(in SwingFx s)
        {
            if (s.move?.id == RyujinMoves.ButtId) Knob(s.tip, Vector2.right * Facing, .62f, 6);
            else if (s.Body) Scales(s.tip, s.dir, .5f, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.origin == HitOrigin.Projectile)
            {
                // the trident out of his hands: through him, back through him, and the lightning round it
                if (info.moveId == RyujinMoves.HarpoonId) Discharge(at, dir);
                else Pierced(at, dir, info.moveId == RyujinMoves.RecallId ? 1.35f : .7f, true);
                return true;
            }
            if (info.moveId == RyujinMoves.ButtId) { struck = Kage.moveFrame; Prism(info, at, strong); Knob(at, dir, 1.1f, 8); return true; }
            if (!info.w.sword) { Scales(at, dir, strong ? 1.05f : .78f, 7); return true; }
            Met(true);
            Prism(info, at, strong);
            _lit |= Kage.OnPoints || info.moveId is RyujinMoves.ClaimId or RyujinMoves.StormId or RyujinMoves.BlinkId;
            if (info.moveId is RyujinMoves.ClaimId or RyujinMoves.BlinkId) Discharge(at, dir);
            else if (info.moveId != RyujinMoves.StormId) Pierced(at, dir, strong ? 1.25f : .92f, Kage.OnPoints);        // the storm's own bolt is its mark
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Met(false);
            Splayed(at, dir, info.w.heavy ? 1.1f : .9f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Caught(at, toward, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "tip": return true;            // its lightning is in the mark of the blow itself (Hit)
                case "catch":
                    _caught = Kage.moveFrame;
                    Snap(at);
                    return true;
                case "blink": Vfx.ThrownFx.Blinked(at); return true;
                case "planted": case "spark": return true;          // the trident has its own picture while it stands (Vfx.ThrownFx)
                case "hold": return true;
                case "quake" when Kage.move?.id == RyujinMoves.ClaimId: Earthed(at); return true;
                case "quake" when Kage.move?.id == RyujinMoves.StormId:
                    _lit = true;
                    if (struck < 0) struck = Kage.moveFrame;
                    Stormfall();
                    return true;
                default: return false;
            }
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 6) Skim(Kage.Pos + new Vector2(-dir * .12f, grounded ? .05f : .55f), -dir, frame == 0 ? 1f : .7f);
            return true;
        }
    }
}
