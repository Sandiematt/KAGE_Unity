using UnityEngine;

namespace Kage
{
    /// <summary>Basalt breaks across the barrel. It has no cutting edge, even on the inherited hacks.</summary>
    public sealed partial class TetsuganFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "tetsugan";

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null) return;
            var p = path[0];
            if (Kage.Style?.braces != null)
            {
                foreach (var brace in Kage.Style.braces)
                {
                    if (move.id != brace.moveId || frame < brace.from || frame > brace.to) continue;
                    // The same cap stays shut when a held check or sweep passes into Stone Brace.
                    Set(r, p.grip, p.tip, frame - brace.from);
                    return;
                }
            }
            foreach (var w in move.hits)
            {
                if (!w.sword || frame > w.to + 2) continue;
                int from = move.id switch
                {
                    "tetsugan.check" => 9,
                    "tetsugan.sweep" => 8,
                    "tetsugan.drop" => 18,
                    "tetsugan.heave" => 10,
                    "tetsugan.airDrop" => 7,
                    "tetsugan.barrel" => 12,
                    "tetsugan.shove" => 0,
                    _ => w.from - 3,
                };
                if (frame < from) continue;
                Wake(r, from, w.heavy || w.knockdown ? 1f : .74f, move.id == "tetsugan.drive");
                break;
            }
        }

        public override void Swing(in SwingFx s)
        {
            // A kick leaves only a few compact chips. Shoulder Drive leads with the cap alone.
            if (s.Body || s.move?.id == "tetsugan.drive")
                Break(s.tip, -s.dir, s.Body ? .44f : .67f);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait == "brace")
            {
                Break(Weapon(1f), dir, 1.1f);
                return true;
            }
            if (trait != "quake") return false;
            Dust(at, -1f, 1.25f);
            Dust(at, 1f, 1.25f);
            Break(at, Vector2.up, .85f);
            return true;
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Break(at, dir, strong ? 1.36f : .94f);
            if (Kage.Grounded && info.w.sword)
                Dust(new Vector2(at.x, Kage.Floor), Facing, strong ? 1.19f : .76f);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Break(at, -dir, .76f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Break(at, toward, perfect ? 1.32f : .96f);
            Break(at, -toward, .52f);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame % 5 != 0) return true;
            if (grounded) Dust(Kage.Pos, -dir, .71f);
            Break(Weapon(.82f), Vector2.left * dir, .44f);
            return true;
        }

        public override bool OwnSteps => true;
        public override void Step(Vector2 at, float weight) => Dust(at, -Facing, weight);

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind != FxKind.Dust) return base.MoveFx(kind, move, frame, at);
            // Drop's contact already has a quake. Other scuffs stay at the feet.
            if (move.id != "tetsugan.drop" && Kage.Grounded)
                Dust(at, -Facing, .62f);
            return true;
        }
    }
}
