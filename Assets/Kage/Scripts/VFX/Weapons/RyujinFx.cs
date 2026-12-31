using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-vfx/ryujin.md): three points and the two gaps between them. A blow leaves three horns that run together behind it, dark and dry. Only when it lands does thin
    /// violet-white lightning stand in the gaps, from horn to horn. A foe caught on his way down is held in the jaws of the dragon.
    /// </summary>
    public sealed partial class RyujinFx : LegendaryWeaponFx
    {
        public override string WeaponId => "ryujin";

        const string Claim = "ryujin.claim";
        /// <summary>The frame of the fork on which it caught somebody, -1 when it has not.</summary>
        int _caught = -1;

        protected override void Forget() { base.Forget(); _caught = -1; }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null)
            {
                if (Kage.InGuardStance) Barred(r, Weapon(0f), Weapon(1f));
                return;
            }
            switch (move.id)
            {
                case "ryujin.thrust": Thrust(r, 10, 21, 1f, 1.5f); break;
                case "ryujin.impale": Thrust(r, 13, 27, 1.15f, 2.1f); break;
                case "ryujin.jab": Thrust(r, 6, 13, .72f, .95f); break;
                case "ryujin.step": Thrust(r, 8, 17, .8f, 1.15f); break;
                case "ryujin.lowJab": Thrust(r, 6, 13, .7f, .95f); break;
                case "ryujin.pin": Thrust(r, 12, 20, .85f, 1.1f); break;
                case "ryujin.airJab": Thrust(r, 6, 16, .8f, 1.1f); break;
                case "ryujin.plunge": Thrust(r, 6, Kage.Grounded ? 0 : 32, .95f, 1.5f); break;
                case Claim: Thrust(r, 7, 20, 1.35f, 1.9f); break;
                case "ryujin.check": Sweep(r, 9, 17, .85f, 1.3f); break;
                case RyujinMoves.ProngsId: Sweep(r, 13, 23, 1.15f, 2.1f); break;
                case RyujinMoves.SweepId: Sweep(r, 11, 20, 1f, 1.9f); break;
                case RyujinMoves.ForkId: Sweep(r, 10, _caught >= 0 ? 0 : 21, 1.05f, 1.5f); break;
                case "ryujin.rake": Sweep(r, 8, 16, .85f, 1.3f); break;
            }
            Vector2 neck = path[0].grip, point = path[0].tip;
            if (move.id == RyujinMoves.ForkId && _caught >= 0 && Kage.CaughtFalling) Held(r, neck, point, frame - _caught);
            else if (move.id == Claim && frame < 9) Held(r, neck, point, 14 + frame);
            else if (landed && struck >= 0 && move.id != "ryujin.butt" && frame <= struck + 9) Gaps(r, neck, point, 1f - (frame - struck) / 10f);
        }

        public override void Swing(in SwingFx s)
        {
            if (s.move?.id == "ryujin.butt") Knob(s.tip, Vector2.right * Facing, .62f, 6);
            else if (s.Body) Scales(s.tip, s.dir, .5f, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.moveId == "ryujin.butt") { struck = Kage.moveFrame; Prism(info, at, strong); Knob(at, dir, 1.05f, 8); return true; }
            if (!info.w.sword) { Scales(at, dir, strong ? 1f : .78f, 7); return true; }
            Met(true);
            Prism(info, at, strong);
            if (info.moveId == Claim) Discharge(at, dir);
            else Pierced(at, dir, strong ? 1.3f : 1f, true);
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
            if (trait != "catch") return false;
            _caught = Kage.moveFrame;
            Snap(at);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 6) Skim(Kage.Pos + new Vector2(-dir * .12f, grounded ? .05f : .55f), -dir, frame == 0 ? 1f : .7f);
            return true;
        }
    }
}
