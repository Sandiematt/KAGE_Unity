using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-vfx/kurokiba.md): a boar's tusk. A swing is one broad black horn, blunt at the axe and drawn out to a point behind it, with an ember along
    /// its outer side. The hook is the one stroke that runs the other way: from far out home to Kage, with a barb at its near end.
    /// </summary>
    public sealed partial class KurokibaFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "kurokiba";

        /// <summary>Where the edge had got to when he began to haul, and where the beard was when it was plain that it had caught nobody.</summary>
        Vector2 _far, _dropped;
        bool _turned, _caught, _missed;
        float _foeFrom;
        int _struck = -1;           // the frame of the move on which it last met somebody
        bool[] _bitten;             // told to the mark of the hook's blow: it held, so the bite is drawn instead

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
                return;
            }
            switch (move.id)
            {
                case "kurokiba.chop": Horn(r, 12, 20, .3f, 1.15f); break;
                case "kurokiba.hew": Horn(r, 20, 29, .39f, 1.75f); break;
                case "kurokiba.reap": Horn(r, 12, 20, .27f, 1.25f); break;
                case "kurokiba.rise": Horn(r, 13, 23, .36f, 1.5f); break;
                case "kurokiba.wedge": Horn(r, 9, 33, .36f, 1.6f); break;
                case "kurokiba.poll": Butt(r, 10, 17, .24f, .85f); break;
                case KurokibaMoves.HookId: Hook(r, frame); break;
                case "kurokiba.haul": if (frame <= 11) Charge(r, frame); break;
                case "cleaver.hack": Horn(r, 8, 17, .25f, 1f); break;
                case "cleaver.stepHack": Horn(r, 8, 17, .26f, 1.05f); break;
                case "cleaver.hack2": Butt(r, 8, 18, .22f, .85f); break;
                case "cleaver.lowHack": Horn(r, 8, 17, .24f, .95f); break;
                case "cleaver.hew": Horn(r, 16, 27, .36f, 1.5f); break;
                case "cleaver.airChop": Horn(r, 8, 19, .29f, 1.3f); break;
            }
        }

        void Hook(Ribbon r, int frame)
        {
            // Out, the edge alone: a slight horn, for it only chops.
            if (frame < KurokibaMoves.HookBack) { Horn(r, 14, 21, .19f, 1f); return; }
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
                if (frame <= KurokibaMoves.HookBackEnd + 4) Home(r, beard, 1f - Mathf.Max(0, frame - KurokibaMoves.HookBackEnd) / 5f, true);
                if (Kage.HookedFoe is { } foe) Furrow(r, foe.Pos.x, foe.Floor);
            }
            else if (frame <= KurokibaMoves.HookBackEnd) Home(r, beard, 1f, false);
            else if (!Kage.moveHit && frame <= 58) Slack(r, beard, (frame - KurokibaMoves.HookBackEnd) / 30f);
            if (Kage.moveHit) Lit(r, path[0].grip, beard, frame);
        }

        public override void Swing(in SwingFx s)
        {
            if (!s.Body) return;
            if (s.move?.id is "kurokiba.check" or "kurokiba.haul") Shove(s.tip, Vector2.right * Facing, .82f);
            else Tusks(s.tip, s.dir, .46f, false, 6);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait != "pull") return false;
            _caught = true;
            if (_bitten != null) _bitten[0] = true;
            _foeFrom = Kage.HookedFoe != null ? Kage.HookedFoe.Pos.x : at.x;
            Bite(at, dir);
            return true;
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            _struck = Kage.moveFrame;
            if (KurokibaMoves.Blunt(info.moveId)) { Knock(at, dir, strong ? 1.12f : .92f); return true; }
            if (!info.w.sword) { Tusks(at, dir, strong ? .8f : .62f, false, 7); return true; }
            // The inside of the beard goes in toward Kage. When it holds, the bite takes the place of this.
            if (info.moveId == KurokibaMoves.HookId && info.window == KurokibaMoves.HookWindow)
            {
                Tusks(at, new Vector2(-Facing, .12f), .78f, true, 8, _bitten = new bool[1]);
                return true;
            }
            Tusks(at, dir, strong ? 1.32f : 1.02f, true, 8);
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
            if (move.id == "kurokiba.haul" && frame < 10) Rooted(new Vector2(at.x + .3f * Facing, Kage.Floor), -Facing, .74f);
            else Scuff(at, -Facing, .74f);
            return true;
        }
    }
}
