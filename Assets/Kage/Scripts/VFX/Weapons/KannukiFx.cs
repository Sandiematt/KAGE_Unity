using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>The square end of a bolt. A folded bar knocks, an extended one stamps its path.</summary>
    public sealed partial class KannukiFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "kannuki";
        float _closing;

        public override void Tick(float dt, float real)
        {
            _closing = Mathf.Max(0f, _closing - real * 60f);
            base.Tick(dt, real);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait == "bind")
            {
                Clack(OffWeapon(.5f, out var near) ? (near + Weapon(.5f)) * .5f : at, dir, 1.04f, true);
                return true;
            }
            if (trait != "opening") return false;
            _closing = 6f;
            return true;
        }

        public override void MoveStart(MoveDef move)
        {
            base.MoveStart(move);
            if (move == KannukiMoves.OpenedGate && OffWeapon(1f, out var cap))
                Clack(cap, Vector2.right * Facing, .68f, true);
        }

        public override void Swing(in SwingFx s)
        {
            if (s.move == KannukiMoves.OpenedGate || s.move?.id == "kannuki.step") return;
            if (s.Body || s.move?.id == "kannuki.answer")
                Clack(s.tip, s.dir, s.heavy ? .77f : .51f, true);
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            bool paired = OffWeapon(0f, out var collar);
            int left = Kage.GateOpeningLeft;
            bool cross = move?.id == "kannuki.guard" && frame >= move.counterFrom && frame <= move.counterTo;
            if (left > 0 || cross)
            {
                float shut = Out(1f - _closing / 6f);
                float size = left > 0 ? (left < 9 ? .72f : 1f) : .62f;
                Latch(r, Weapon(0f), Weapon(1f), shut, size, left > 0);
                if (paired && OffWeapon(1f, out var end))
                {
                    Latch(r, collar, end, shut, size, left > 0);
                    if (cross && frame is >= 4 and <= 7)
                        Block(r, (Vector2.Lerp(collar, end, .5f) + Weapon(.5f)) * .5f, Vector2.right, .16f, .16f);
                }
            }
            if (move == null) return;
            var p = path[0];
            switch (move.id)
            {
                case "kannuki.swing": TrackBar(r, true, 8, 18); break;
                case "kannuki.low": TrackBar(r, false, 7, 17); break;
                case "kannuki.lift": TrackBar(r, false, 6, 14); break;
                case "kannuki.drop":
                    TrackBar(r, false, 6, 14);
                    if (paired) TrackBar(r, true, 6, 14);
                    break;
                case "kannuki.elbow" when frame is >= 7 and <= 11:
                case "kannuki.answer" when frame is >= 3 and <= 9:
                    Block(r, p.tip - Vector2.right * (.12f * Facing), Vector2.right, .30f, .08f);
                    break;
                case "kannuki.drive" when frame is >= 8 and <= 14:
                    Block(r, (p.grip + p.tip) * .5f, Axis(p.tip - p.grip), (p.tip - p.grip).magnitude, .065f);
                    break;
                case "kannuki.step" when frame is >= 3 and <= 20:
                    Vector2 front = paired ? (collar + p.grip) * .5f : p.grip;
                    float spread = frame < 16 ? .11f : .23f;
                    Block(r, front + Vector2.right * (Facing * spread), Vector2.up, .56f, frame < 16 ? .036f : .12f);
                    break;
                case "kannuki.kick" when frame is >= 7 and <= 11:
                    Open(r, At(SpritePoint.Hips, Kage.SeenHips), p.contact, (frame - 7) / 4f);
                    break;
            }
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Clack(at, dir, strong ? 1.23f : .91f, false);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Clack(at, -dir, .91f, true);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Clack(at, toward, perfect ? 1.12f : .92f, true);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame % 5 != 0) return true;
            Skip(Weapon(1f), dir);
            if (OffWeapon(1f, out var tip)) Skip(tip, dir);
            return true;
        }
    }
}
