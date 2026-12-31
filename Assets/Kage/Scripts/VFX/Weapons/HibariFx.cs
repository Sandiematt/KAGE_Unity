using UnityEngine;

namespace Kage
{
    /// <summary>The lark changes direction once, sharply. Its hinge is the bottom of the fork.</summary>
    public sealed partial class HibariFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "hibari";

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait != "bind") return false;
            // The clash is now. MoveStart comes only after the catch's eight stopped frames.
            Ring(Weapon(0f), 1.24f);
            return true;
        }

        public override void Swing(in SwingFx s)
        {
            if (s.move?.id == "hibari.drop") Ring(s.tip, .67f);
            else if (s.Body) Flight(s.tip, s.dir, .52f);
            else if (s.move?.id == "hibari.tap") Flight(s.tip, Vector2.right * Facing, .39f);
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            if (Kage.moves is HibariMoves moves && moves.SwitchReady(Kage))
                Prong(r, Weapon(0f), Axis(Weapon(1f) - Weapon(0f)), 1.12f, true);
            if (move == null) return;

            Vector2 fork = path[0].grip;
            Vector2 tip = path[0].tip;
            Vector2 rod = Axis(tip - fork);
            switch (move.id)
            {
                case "hibari.catch":
                    if (frame >= move.counterFrom && frame <= move.counterTo)
                        Prong(r, fork, rod, frame < 7 ? 1.2f : .87f, false);
                    break;
                case "hibari.bind" when frame <= 14:
                    // Steel in the fork turns down with his wrist. The incoming leg stays put.
                    Vector2 from = fork + new Vector2(Facing * .48f, .31f);
                    Steel(r, from, fork, .034f, .25f, 1f);
                    Steel(r, fork, fork + rod * .56f, .034f, 1f, .08f);
                    break;
                case "hibari.turn" when frame >= 2 && frame <= HibariMoves.TurnFrame + 5:
                    Switch(r, 2, .025f);
                    break;
                case "hibari.turn" when frame is >= 18 and <= 24:
                case "hibari.thrust" when frame is >= 6 and <= 11:
                case "hibari.lunge" when frame is >= 9 and <= 17:
                    float reach = move.id == "hibari.thrust" ? .65f : 1.08f;
                    Steel(r, tip - rod * reach, tip, move.id == "hibari.turn" ? .041f : .027f, .05f, 1f);
                    break;
                case "hibari.scoop" when frame is >= 9 and <= 17:
                    Trace(r, 8, .032f);
                    Prong(r, fork, rod, .79f, false);
                    break;
                case "hibari.check" when frame is >= 8 and <= 12:
                case "hibari.backhand" when frame is >= 9 and <= 16:
                case "hibari.tap" when frame is >= 8 and <= 13:
                    Trace(r, move.hits[0].from - 3, move.id == "hibari.backhand" ? .043f : .03f);
                    break;
                case "hibari.drop" when frame is >= 7 and <= 16:
                    Steel(r, path[0].contact + Vector2.up * .29f, path[0].contact, .032f, .04f, 1f);
                    break;
            }
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Flight(at, dir, strong ? 1.22f : .91f);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Flight(at, -dir, .75f);
            Ring(at, .49f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Ring(at, perfect ? 1.22f : .86f);
            Flight(at, toward, perfect ? 1.35f : 1f);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0 || frame == 6) Flight(Weapon(1f), new Vector2(-dir, frame == 0 ? .27f : -.26f), .88f);
            return true;
        }
    }
}
