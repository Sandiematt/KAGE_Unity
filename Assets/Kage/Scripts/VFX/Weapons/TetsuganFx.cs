using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tetsugan, the basalt kanabo (docs/weapon-vfx/tetsugan.md): black stone that breaks. A swing is one blunt slab dragged through the air with a vermilion seam in it, and it comes apart behind
    /// him; a blow splits; the deck answers with plates of the same stone. No edge, no gold, no light of its own but the seam.
    /// </summary>
    public sealed partial class TetsuganFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "tetsugan";

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (move == null)
            {
                if (Threatened()) Woken(r, Weapon(0f), Weapon(1f), 1f);
                return;
            }
            if (move.id == TetsuganMoves.BraceId)
            {
                if (frame >= TetsuganMoves.BraceSet) Set(r, path[0].grip, path[0].tip, frame);
                return;
            }
            if (Kage.HoldsBack) Woken(r, Weapon(0f), Weapon(1f), .35f + .65f * Kage.HoldPower);        // the longer it is held back, the more of the seam is awake
            // Every stroke goes by the move's own window: it begins some frames before the first that can land and is gone six after the last.
            if (move.hits.Count == 0 || !move.id.StartsWith("tetsugan.") && !move.hits[0].sword && !TetsuganMoves.Butt(move.id)) return;
            var w = move.hits[0];
            var (wide, longest) = move.id switch
            {
                TetsuganMoves.MountainId => (.31f, 2.6f),
                "tetsugan.drop" or "cleaver.hew" => (.28f, 2.1f),
                "tetsugan.sweep" => (.25f, 1.9f),
                "tetsugan.heave" or "tetsugan.airDrop" => (.24f, 1.6f),
                "tetsugan.drive" or TetsuganMoves.ShoveId => (.22f, 0f),
                "tetsugan.check" or "tetsugan.barrel" => (.22f, 1.6f),
                "cleaver.hack" => (.08f, .7f),
                _ => (.19f, 1.3f),
            };
            int live = Mathf.Min(w.to, w.from + 6);         // the drop out of the air is live as long as he falls: its smear is not
            if (frame < w.from - 4 || frame > live + 5) return;
            // it runs out on real time as well, so that a hit-stop shows the stone in the body and not the way it came
            float fade = (1f - Mathf.Clamp01((frame - live) / 5f)) * (1f - Mathf.Clamp01((_still - .05f) / .09f));
            if (longest <= 0f) Ram(r, wide, fade);
            else Slab(r, w.from - 5, wide, longest, fade);
        }

        float _still;               // seconds the fight has stood on this frame
        int _stillAt = -1;

        public override void Tick(float dt, float real)
        {
            int frame = Kage.IsAttacking ? Kage.moveFrame : -1;
            _still = frame == _stillAt ? _still + real : 0f;
            _stillAt = frame;
            base.Tick(dt, real);
        }

        /// <summary>A foe near enough for the brace strikes or comes at him, and he is free to set it: the seam in the stone wakes.</summary>
        bool Threatened()
        {
            var foe = Kage.opponent;
            if (foe == null || foe.health <= 0f || !Kage.Grounded || Kage.IsAttacking || !Kage.SameFloor(foe)) return false;
            float ahead = (foe.Pos.x - Kage.Pos.x) * Facing;
            return ahead > 0f && ahead < 2.6f && (foe.Rushes(Kage, 1.5f) || foe.state == FState.Attack && foe.move != null && foe.move.hits.Count > 0 && foe.moveFrame <= foe.move.hits[0].to);
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) Chips(s.tip, s.dir, .5f);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "brace": return true;          // the shove has its own picture, from its first frame
                case "stomp": Plates(at, .6f * amount, .17f, 7); return true;
                case "quake": Plates(at, Mathf.Max(1f, amount), amount > 2.5f ? .56f : .38f, 8); return true;
                case "hold": return true;
                case "held": Chips(at, Vector2.up, 1.3f); return true;          // all of it is in the stone: it spits
                case "crush": Chips(at, dir, 1.15f); return true;
                default: return false;
            }
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            float size = info.moveId switch
            {
                TetsuganMoves.MountainId => 1.75f,
                "tetsugan.drop" => 1.5f,
                "tetsugan.drive" or "tetsugan.heave" or TetsuganMoves.ShoveId => 1.3f,
                "tetsugan.sweep" => 1.15f,
                _ => info.w.sword ? .95f : .72f,
            };
            // a boot's split stays level, below the foe's face
            Split(at, info.w.sword ? dir : new Vector2(Facing, -.12f), size, info.w.sword ? strong ? 7 : 5 : 3);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Chips(at, -dir, info.w.heavy ? 1.05f : .8f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Split(at, toward, perfect ? 1.3f : .95f, perfect ? 6 : 4);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (grounded && frame is 0 or 6) Plates(new Vector2(Kage.Pos.x - dir * .1f, Kage.Floor), .5f, .1f, 8);
            return true;
        }

        public override bool OwnSteps => true;
        public override void Step(Vector2 at, float weight) => Scuff(at, -Facing, .6f + .5f * weight);

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            // the ram and the somersault leave two of him behind, and no more
            if (kind == FxKind.AfterImage) return !(move.id is "tetsugan.drive" or TetsuganMoves.MountainId && (frame - 1) % 6 is 2 or 3);
            if (kind != FxKind.Dust) return base.MoveFx(kind, move, frame, at);
            if (Kage.Grounded) Scuff(new Vector2(at.x, Kage.Floor), -Facing, .9f);
            return true;
        }
    }
}
