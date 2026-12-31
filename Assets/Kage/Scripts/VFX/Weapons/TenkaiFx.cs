using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai, the rift greatblade (docs/weapon-vfx/tenkai.md): every swing is two cuts, one of ink with gold in its cracks and one of white light, and between them a gap that nothing crosses. Where the
    /// breach lands the gap itself stays in the air: the rift, the only thing of the three legendary weapons that outlives its blow.
    /// </summary>
    public sealed partial class TenkaiFx : LegendaryWeaponFx
    {
        public override string WeaponId => "tenkai";

        // The rift, as the fighter has it (Fighter.RiftSeen). It has a picture of its own: it goes on through his moves, his falls and the drawings that show no sword.
        Vfx.RiftFx _rift;

        public override void Tick(float dt, float real)
        {
            base.Tick(dt, real);
            _rift ??= new Vfx.RiftFx();
            _rift.Tick(Kage, clock, real);
        }

        public override void Unequip()
        {
            _rift?.Drop();
            base.Unequip();
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null)
            {
                if (Kage.InGuardStance) Braced(r, Weapon(.12f), Weapon(.96f));
                return;
            }
            switch (move.id)
            {
                case "tenkai.check": Rails(r, 13, 23, 1f, 1.9f); break;
                case "tenkai.split": Rails(r, 11, 22, 1.05f, 2.2f); break;
                case TenkaiMoves.BreachId: Rails(r, 20, 31, 1.3f, 2.6f); break;
                case "tenkai.lunge": Through(r, 14, 25, .95f, 1.5f); break;
                case "tenkai.step": Through(r, 6, 24, 1.15f, 2.6f); break;
                case "tenkai.close": Rails(r, 19, 30, 1.15f, 2.4f); break;
                case "tenkai.draw": Rails(r, 13, 23, 1f, 2.1f); break;
                case "tenkai.rise": Rails(r, 14, 26, 1.15f, 2.3f); break;
                case "tenkai.cleave": Rails(r, 9, Kage.Grounded ? 0 : 30, 1.15f, 2.2f); break;
                case "tachi.groundStab": Through(r, 11, 23, .7f, 1.1f); break;
            }
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) Blunt(s.tip, s.dir, .55f, 6);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Met(true);
            Prism(info, at, strong);
            if (!info.w.sword) Blunt(at, dir, strong ? 1.05f : .85f, 7);
            else Parted(at, dir, info.moveId is TenkaiMoves.BreachId or "tenkai.step" ? 1.55f : strong ? 1.3f : 1.05f, true);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Met(false);
            Turned(at, dir, info.w.heavy ? 1.15f : .92f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Shut(at, toward, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "place": return true;                          // it opens by itself, where the fighter has it (RiftFx)
                case "placeCut": _rift?.Cut(); Closed(at, dir, amount); return true;
                case "quake": Sundered(at); return true;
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
