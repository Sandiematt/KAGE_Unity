using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nisshoku, the eclipse crescents (docs/weapon-vfx/nisshoku.md): a round that is never whole. Each blow is an arc of the hand that strikes and, across an open gap, a thin one of the other: the moon's
    /// smooth and silver, the sun's gold and rayed. Only the blows of both hands shut them into one black disc with a thin corona.
    /// </summary>
    public sealed partial class NisshokuFx : LegendaryWeaponFx
    {
        public override string WeaponId => "nisshoku";

        /// <summary>The light the moon lent, on the sun crescent: how much of it is to be seen, 0 to 1.</summary>
        float _lent;
        bool _shut;                 // the disc is out on the foe: the one between his hands is gone

        protected override void Forget() { base.Forget(); _shut = false; }

        public override void Equip() { base.Equip(); _lent = 0f; }

        public override void Tick(float dt, float real)
        {
            // It comes on as the light arrives there (Lend), and is gone at once when it is spent or lost: those have a picture of their own.
            _lent = Kage.StyleCharge > 0 ? Mathf.Min(1f, _lent + real / .1f) : 0f;
            base.Tick(dt, real);
        }

        static bool OfTheMoon(string id) => Array.IndexOf(NisshokuMoves.Moon, id) >= 0;
        static bool OfBoth(string id) => id is "nisshoku.eclipse" or "nisshoku.dive" or "nisshoku.pin";

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (_lent > 0f) Lit(r, Weapon(0f), Weapon(1f), _lent);
            if (move == null)
            {
                if (Kage.InGuardStance) Braced(r);
                return;
            }
            switch (move.id)
            {
                case NisshokuMoves.HookId: Moonrise(r, 6, 15, .15f, 1.25f); break;
                case NisshokuMoves.RetreatId: Moonrise(r, 7, 16, .15f, 1.25f); break;
                case NisshokuMoves.AnkleId: Moonrise(r, 7, 15, .13f, 1.15f); break;
                case NisshokuMoves.TapId: case NisshokuMoves.DipId: Moonrise(r, 4, 10, .1f, .7f); break;
                case NisshokuMoves.SwatId: Moonrise(r, 4, 11, .11f, .8f); break;
                case NisshokuMoves.UpperId: Sunrise(r, 7, 17, .17f, 1.5f); break;
                case NisshokuMoves.ShoulderId: Sunrise(r, 9, 21, .19f, 1.9f); break;
                case NisshokuMoves.LaunchId: Sunrise(r, 8, 19, .19f, 1.7f); break;
                case NisshokuMoves.FlareId: Sunrise(r, 6, 13, .12f, .85f); break;
                case NisshokuMoves.PressId: Sunrise(r, 7, 14, .12f, .85f); break;
                case "nisshoku.eclipse": Closing(r, frame, 4, 12, 18, .21f); break;
                case "nisshoku.pin": Closing(r, frame, 5, 9, 15, .17f); break;
                case "nisshoku.dive": Closing(r, frame, 5, 9, Kage.Grounded ? 0 : 28, .19f); break;
            }
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) Round(s.tip, s.dir, .52f, null, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Met(true);
            Prism(info, at, strong);
            if (!info.w.sword) Round(at, dir, strong ? 1f : .8f, null, 7);
            else if (OfBoth(info.moveId)) { _shut = true; Eclipse(at, dir, info.moveId == "nisshoku.eclipse" ? 1f : .8f); }
            else Round(at, dir, strong ? 1.35f : 1f, OfTheMoon(info.moveId), 8);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Met(false);
            _shut |= OfBoth(info.moveId);
            Dented(at, dir, info.w.heavy ? 1.15f : .92f, OfTheMoon(info.moveId));
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Crossed(at, toward, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "charge": Lend(at); return true;
                case "spend": Spent(at, dir); return true;
                case "chargeLost": Lost(); return true;
                default: return false;
            }
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 6) Skim(Kage.Pos + new Vector2(-dir * .1f, grounded ? .05f : .5f), -dir, frame == 0);
            return true;
        }
    }
}
