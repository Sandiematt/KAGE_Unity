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

        /// <summary>The light the moon lent: how much of the first charge is to be seen on the sun crescent, and of the second round both, 0 to 1.</summary>
        float _lent, _full;
        bool _shut;                 // the disc is out on the foe: the one between his hands is gone
        bool _total;                // the blow he is in is a Total Eclipse: its disc is the largest

        bool _crowned;              // Corona has opened

        protected override void Forget() { base.Forget(); _shut = _total = _crowned = false; }

        public override void Equip() { base.Equip(); _lent = _full = 0f; }

        public override void Tick(float dt, float real)
        {
            // It comes on as the light arrives there (Lend), and is gone at once when it is spent or lost: those have a picture of their own.
            _lent = Kage.StyleCharge > 0 ? Mathf.Min(1f, _lent + real / .1f) : 0f;
            _full = Kage.StyleCharge > 1 ? Mathf.Min(1f, _full + real / .12f) : 0f;
            base.Tick(dt, real);
        }

        static bool OfTheMoon(string id) => NisshokuMoves.OfTheMoon(id);
        static bool OfBoth(string id) => Array.IndexOf(NisshokuMoves.Together, id) >= 0;

        /// <summary>How broad a swing is at its widest, and how long a way of it is drawn, metres.</summary>
        static (float depth, float longest) Breadth(string id) => id switch
        {
            NisshokuMoves.HookId or NisshokuMoves.RetreatId or NisshokuMoves.AnkleId or NisshokuMoves.AuId => (.16f, 1.5f),
            NisshokuMoves.ShoulderId or NisshokuMoves.LaunchId => (.27f, 2.2f),
            NisshokuMoves.UpperId or NisshokuMoves.PressId => (.24f, 1.9f),
            NisshokuMoves.FlareId => (.19f, 1.5f),
            NisshokuMoves.SwatId => (.14f, 1.15f),
            NisshokuMoves.EclipseId => (.27f, 0f),
            NisshokuMoves.CoronaId or NisshokuMoves.ImplodeId => (.32f, 0f),
            NisshokuMoves.PinId or NisshokuMoves.DiveId => (.19f, 0f),
            _ => (.12f, 1f),
        };

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (_full > 0f && !Kage.MoonAway) Whole(r, _full);
            else if (_lent > 0f) Lit(r, Weapon(0f), Weapon(1f), _lent);            // the moon out there has the gold on its own edge (Vfx.ThrownFx)
            if (move == null)
            {
                if (Kage.InGuardStance) Braced(r);
                return;
            }
            // Every cue goes by the blow's own window: the arc begins as the arm comes through, is broadest on contact and gone six frames after it
            if (move.hits.Count == 0 || !move.hits[0].sword || !Ours(move.id)) return;
            int from = move.hits[0].from, to = move.hits[0].to;
            var (depth, longest) = Breadth(move.id);
            if (move.id == NisshokuMoves.CoronaId && frame >= from && !_crowned) { _crowned = _shut = true; Crown(); }
            if (move.id == NisshokuMoves.ImplodeId && Kage.MoonAway) { Narrows(r, frame); return; }
            if (OfBoth(move.id)) Closing(r, frame, Mathf.Max(1, from - (from > 14 ? 8 : 6)), from, move.airborne ? Kage.Grounded ? 0 : to + 3 : to + 5, depth);
            else if (OfTheMoon(move.id)) Moonrise(r, from - 3, to + 6, depth, longest);
            else Sunrise(r, from - 3, to + 8, depth, longest);          // the sun hangs on a little longer
        }

        static bool Ours(string id) => id.StartsWith("nisshoku.", StringComparison.Ordinal);

        public override void Swing(in SwingFx s)
        {
            if (s.Body) Round(s.tip, s.dir, .72f, null, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.origin == HitOrigin.Projectile)
            {
                // the moon out there: a small round where it cut. What has shut between the two has its own picture (Implode)
                if (info.moveId == NisshokuMoves.OrbitCutId) Round(at, dir, .8f, true, 7);
                return true;
            }
            Met(true);
            Prism(info, at, strong);
            if (!info.w.sword) Round(at, dir, strong ? 1.3f : 1.05f, null, 7);
            else if (OfBoth(info.moveId))
            {
                _shut = true;
                if (info.moveId is not (NisshokuMoves.CoronaId or NisshokuMoves.ImplodeId)) Eclipse(at, dir, _total ? 1.4f : info.moveId == NisshokuMoves.EclipseId ? 1.2f : .8f);        // Corona has its crown, and what shut between the two has its own
            }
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
                case "total": _total = true; return true;
                case "placeCut": Wave(at, amount); return true;
                case "implode": _shut = true; Implode(at, dir); return true;
                case "orbit": Round(at, dir, 1.2f, true, 8); return true;       // it has stopped, and wheels: from here on it has its own picture (Vfx.ThrownFx)
                case "hold": return true;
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
