using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-vfx/kurokiba.md): a boar's tusk. A swing is one broad black horn, blunt at the axe and drawn out to a point behind it, with an ember along
    /// its outer side. Where it lands there is one bite of ember in the way the edge goes. The hook is the one stroke that runs the other way: a taut line from the beard home to Kage.
    /// </summary>
    public sealed partial class KurokibaFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "kurokiba";

        /// <summary>Where the edge had got to when he began to haul, and where the beard was when it was plain that it had caught nobody.</summary>
        Vector2 _far, _dropped;
        bool _turned, _caught, _missed;
        float _foeFrom;
        int _struck = -1;           // the frame of the move on which it last met somebody
        bool[] _bitten;             // told to the mark of the hook's blow: it held, so the taut line is drawn instead

        void Forget()
        {
            _turned = _caught = _missed = false;
            _struck = -1;
            _bitten = null;
        }

        public override void Equip() => Forget();
        public override void Unequip() { Forget(); base.Unequip(); }

        public override void MoveStart(MoveDef move)
        {
            base.MoveStart(move);
            Forget();
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            base.MoveEnd(move, cut);
            Forget();
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null)
            {
                if (Kage.InGuardStance) Braced(r, Weapon(0f), Weapon(1f));
                else if (InReach()) Hungry(r, Weapon(0f), Weapon(1f));
                return;
            }
            if (Kage.HoldsBack) Hungry(r, Weapon(0f), Weapon(1f));          // held up there, the ember is awake along the blade
            // Every stroke goes by the move's own window: it begins two frames before the first that can land and is gone six after the last.
            switch (move.id)
            {
                case KurokibaMoves.HookId: Hook(r, move, frame); break;
                case KurokibaMoves.HaulId: if (frame <= move.hits[0].from) Charge(r, frame); break;
                case KurokibaMoves.DropId: Horn(r, move, .42f, 3f); break;
                case KurokibaMoves.CleaveId: Horn(r, move, .4f, 2.9f); break;
                case "kurokiba.hew": case "cleaver.hew": Horn(r, move, .36f, 2.6f); break;
                case "kurokiba.rise": Rise(r, move, frame); break;
                case "kurokiba.wedge": Horn(r, move, .32f, 2.3f); break;
                case "kurokiba.chop": Horn(r, move, .27f, 2f); break;
                case "kurokiba.reap": case "cleaver.stepHack": Horn(r, move, .25f, 1.9f); break;
                case "cleaver.hack": case "cleaver.lowHack": case "cleaver.airChop": Horn(r, move, .22f, 1.6f); break;
                case "kurokiba.poll": Butt(r, move, .21f, 2.4f); break;
                case "cleaver.hack2": Butt(r, move, .2f, 2f); break;
            }
        }

        void Horn(Ribbon r, MoveDef m, float width, float longest) => Horn(r, m.hits[0].from - 2, m.hits[0].to + 6, width, longest);
        void Butt(Ribbon r, MoveDef m, float width, float longest) => Butt(r, m.hits[0].from - 4, m.hits[0].to + 6, width, longest);

        /// <summary>A foe stands where the hook would get him, and Kage is free to throw it: the beard is hungry.</summary>
        bool InReach()
        {
            var foe = Kage.opponent;
            if (foe == null || foe.health <= 0f || !Kage.Grounded || !Kage.SameFloor(foe) || foe.state is FState.Down or FState.Launched or FState.KO) return false;
            float ahead = (foe.Pos.x - Kage.Pos.x) * Facing;
            return ahead > KurokibaMoves.HookNear && ahead < KurokibaMoves.HookFar;
        }

        void Hook(Ribbon r, MoveDef move, int frame)
        {
            // Out: the head, a horn like any other. It is let go when he begins to haul.
            if (frame < KurokibaMoves.HookBack) { Horn(r, move.hits[0].from - 2, KurokibaMoves.HookBack, .22f, 1.9f); return; }
            Vector2 beard = path[0].tip;
            if (!_turned)
            {
                _turned = true;
                _far = beard + new Vector2(.6f * Facing, -.1f);
                for (int i = 1; i < count; i++)
                    if (path[i].frame < KurokibaMoves.HookBack) { _far = path[i].tip; break; }
            }
            if (_caught)
            {
                if (frame <= KurokibaMoves.HookBackEnd + 4) Taut(r, beard, 1f - Mathf.Max(0, frame - KurokibaMoves.HookBackEnd) / 5f);
                if (Kage.HookedFoe is { } foe) Furrow(r, foe.Pos.x, foe.Floor);
            }
            else if (frame <= KurokibaMoves.HookBackEnd) Home(r, beard);
            else if (!Kage.moveHit && frame <= move.total - 2) Slack(r, beard, (frame - KurokibaMoves.HookBackEnd) / (move.total - 2f - KurokibaMoves.HookBackEnd));
            if (Kage.moveHit && frame >= KurokibaMoves.HookOpens) Lit(r, path[0].grip, beard, frame, move.total);
        }

        public override void Swing(in SwingFx s)
        {
            if (!s.Body) return;
            // on somebody, the mark of the blow says it
            if (!Kage.moveHit) Shove(s.tip, s.move?.id is "kurokiba.check" or KurokibaMoves.HaulId ? Vector2.right * Facing : s.dir, .5f);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait == "quake")
            {
                // the edge in the deck (hew, drop): where the axe is, not where he stands
                Riven(new Vector2(Mathf.Lerp(Kage.Pos.x, Weapon(1f).x, .9f), Kage.Floor), Kage.move?.id == KurokibaMoves.DropId ? 1.5f : 1.05f);
                return true;
            }
            if (trait != "pull") return false;
            _caught = true;
            if (_bitten != null) _bitten[0] = true;      // the taut line is the mark of a hook that holds
            _foeFrom = Kage.HookedFoe != null ? Kage.HookedFoe.Pos.x : at.x;
            return true;
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            _struck = Kage.moveFrame;
            if (info.moveId is "kurokiba.check" or KurokibaMoves.HaulId) { Knock(at + Vector2.right * (.3f * Facing), Vector2.right * Facing, .74f); return true; }     // the haft goes straight out
            if (KurokibaMoves.Blunt(info.moveId)) { Knock(at, dir, strong ? .86f : .7f); return true; }
            if (!info.w.sword) { Knock(at, dir, strong ? .7f : .56f); return true; }
            // The inside of the beard goes in toward Kage. When it holds, the taut line takes the place of this.
            if (info.moveId == KurokibaMoves.HookId && info.window == KurokibaMoves.HookWindow) Gash(at, new Vector2(-Facing, .12f), .8f, _bitten = new bool[1]);
            else Gash(at, dir, info.moveId is KurokibaMoves.DropId or KurokibaMoves.CleaveId ? 2f : info.moveId is "kurokiba.hew" or "cleaver.hew" ? 1.5f : strong ? 1.3f : 1f);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            _struck = Kage.moveFrame;
            Glance(at, dir, info.w.heavy ? 1.1f : .92f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Locked(at, toward, perfect ? 1.18f : .92f, perfect);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 6 && grounded) Rooted(new Vector2(Kage.Pos.x - dir * .12f, Kage.Floor), -dir, frame == 0 ? .7f : .52f);
            return true;
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind != FxKind.Dust || !Kage.Grounded) return base.MoveFx(kind, move, frame, at);
            // The Step In stamps: his front foot tears the deck the way he comes.
            if (move.id is KurokibaMoves.HaulId or KurokibaMoves.DropId) Rooted(new Vector2(at.x + .3f * Facing, Kage.Floor), -Facing, .74f);
            else Scuff(at, -Facing, .74f);
            return true;
        }
    }
}
