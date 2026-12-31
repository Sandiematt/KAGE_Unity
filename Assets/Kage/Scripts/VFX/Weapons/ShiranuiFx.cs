using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-vfx/shiranui.md): ghost lanterns.
    /// The live end leaves a row of curled green flames with dark hearts that go out
    /// one after another so the eye sees which end strikes next; a bright crown opens
    /// on the rear tip when Lantern Cut lands, and jumps along the shaft when Answering Flame fires.
    /// </summary>
    public sealed partial class ShiranuiFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "shiranui";
        bool _nextRear;
        bool _wasOpen;
        int _retreatDrop;

        public override void Equip()
        {
            _nextRear = false;
            _wasOpen = false;
            _retreatDrop = 0;
        }

        public override void Unequip()
        {
            _nextRear = false;
            _wasOpen = false;
            _retreatDrop = 0;
            base.Unequip();
        }

        public override void MoveStart(MoveDef move)
        {
            base.MoveStart(move);
            _wasOpen = false;
            _retreatDrop = 0;
            if (move?.id == "shiranui.quick")
            {
                _nextRear = false;
                if (OffWeapon(1f, out var rearTip))
                    ShaftJump(Weapon(1f), rearTip);
            }
            else if (move?.id is "shiranui.reverse" or "shiranui.hook" or "shiranui.turn" or "shiranui.rise" or "shiranui.wheel" or "shiranui.retreat")
                _nextRear = false;
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            base.MoveEnd(move, cut);
            if (cut || move?.id != ShiranuiMoves.CutId) _nextRear = false;
            _wasOpen = false;
        }

        public override void Swing(in SwingFx s)
        {
            if (s.move?.id == "shiranui.shove")
            {
                WrapRing(At(SpritePoint.Guard, s.tip), Vector2.right * Facing, .86f);
                return;
            }
            if (s.Body) KickWisp(s.tip, s.dir, s.heavy ? .76f : .56f);
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            Vector2 rearTip = default;
            bool paired = OffWeapon(0f, out var rearLily) && OffWeapon(1f, out rearTip);
            Vector2 frontLily = Weapon(0f), frontTip = Weapon(1f);

            // Guard stance: steady glow in the teal band along the shaft wrap between the lilies.
            if (move == null)
            {
                if (Kage.InGuardStance)
                {
                    if (paired) GuardWrap(r, frontLily, rearLily);
                    return;
                }
                if (Kage.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO)
                    _nextRear = false;
                // Quiet single ghost-lantern flame on whichever end strikes next.
                if (_nextRear && paired)
                    ReadyCrown(r, rearTip, Axis(rearTip - rearLily), false);
                else
                    ReadyCrown(r, frontTip, Axis(frontTip - frontLily), false);
                return;
            }

            switch (move.id)
            {
                case ShiranuiMoves.CutId:
                    if (frame is >= 8 and <= 15)
                        TrackLanterns(r, false, 7, 15, 5, false);
                    bool fastOpen = Kage.moveHit;
                    if (fastOpen && paired)
                    {
                        _nextRear = true;
                        // Bright twin-curled crown on rear tip: fast answer is open!
                        ReadyCrown(r, rearTip, Axis(rearTip - rearLily), true);
                        if (!_wasOpen) ReadyPulse(rearTip, Axis(rearTip - rearLily));
                        _wasOpen = true;
                    }
                    else if (frame >= 14 && paired)
                    {
                        _nextRear = true;
                        ReadyCrown(r, rearTip, Axis(rearTip - rearLily), false);
                    }
                    break;

                case "shiranui.quick":
                    // Brightest ghost-lantern row of the string on the rear blade.
                    if (paired && frame is >= 3 and <= 11)
                        TrackLanterns(r, true, 2, 11, 6, true);
                    if (frame >= 10)
                        ReadyCrown(r, frontTip, Axis(frontTip - frontLily), false);
                    break;

                case "shiranui.reverse":
                    // Slower, paler reverse without the shaft jump.
                    if (paired && frame is >= 8 and <= 16)
                        TrackLanterns(r, true, 7, 16, 4, false);
                    if (frame >= 15)
                        ReadyCrown(r, frontTip, Axis(frontTip - frontLily), false);
                    break;

                case "shiranui.turn":
                    if (frame is >= 5 and <= 18)
                        TrackLanterns(r, false, 5, 18, 5, false);
                    if (paired && frame is >= 18 and <= 27)
                        TrackLanterns(r, true, 17, 27, 6, true);
                    break;

                case "shiranui.lunge":
                    LanternThrust(r, path[0].grip, path[0].tip, frame, 10, 17, true);
                    break;

                case "shiranui.retreat":
                    if (paired && frame is >= 8 and <= 16)
                    {
                        TrackLanterns(r, true, 7, 16, 5, true);
                        // Leave hanging lanterns where he stood while he leaps away.
                        if (frame >= 10 && frame <= 14 && frame != _retreatDrop && (frame - 10) % 2 == 0)
                        {
                            _retreatDrop = frame;
                            HangingLantern(path[0].lead, Axis(path[0].lead - path[0].leadGrip), (frame - 10) / 2);
                        }
                    }
                    break;

                case "shiranui.sweep":
                    if (frame is >= 4 and <= 16)
                        TrackLanterns(r, false, 4, 16, 5, false, floorY: Kage.Floor + .06f);
                    break;

                case "shiranui.rise":
                    if (frame is >= 7 and <= 14)
                        TrackLanterns(r, false, 6, 14, 4, false);
                    if (paired && frame is >= 15 and <= 24)
                        TrackLanterns(r, true, 14, 24, 5, true);
                    break;

                case "shiranui.wheel":
                    if (frame is >= 6 and <= 13)
                        TrackLanterns(r, false, 5, 13, 4, false);
                    if (paired && frame is >= 14 and <= 21)
                        TrackLanterns(r, true, 13, 21, 5, true);
                    break;

                case "shiranui.jab":
                    LanternThrust(r, path[0].grip, path[0].tip, frame, 6, 10, false);
                    break;
                case "shiranui.lowJab":
                    LanternThrust(r, path[0].grip, path[0].tip, frame, 6, 11, false);
                    break;
                case "shiranui.pin":
                    LanternThrust(r, path[0].grip, path[0].tip, frame, 10, 17, true);
                    break;
                case "shiranui.airJab":
                    LanternThrust(r, path[0].grip, path[0].tip, frame, 7, 14, false);
                    break;

                case "shiranui.hook":
                    if (paired && frame is >= 7 and <= 13)
                        TrackLanterns(r, true, 7, 13, 4, false);
                    if (frame >= 13)
                        ReadyCrown(r, frontTip, Axis(frontTip - frontLily), false);
                    break;

                case "shiranui.shove":
                    // No flame: steady dull teal wrap pressure band during active frames.
                    if (frame is >= 9 and <= 12 && paired)
                        GuardWrap(r, frontLily, rearLily, 1.35f);
                    break;
            }
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.moveId == "shiranui.shove")
            {
                WrapRing(at, dir, .96f);
                return true;
            }
            if (!info.w.sword)
            {
                KickWisp(at, dir, strong ? .94f : .68f);
                return true;
            }
            HitFlames(at, dir, strong ? 1.12f : .88f, strong);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (info.moveId == "shiranui.shove")
            {
                WrapRing(at, -dir, .76f);
                return true;
            }
            GuardSnuff(at, dir, info.w.heavy ? 1.02f : .84f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            ParryRing(at, perfect ? 1.16f : .90f, perfect);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0 || frame == 6)
            {
                Vector2 at = _nextRear && OffWeapon(1f, out var rear) ? rear : Weapon(1f);
                HangingLantern(at, new Vector2(-dir, .55f), frame == 0 ? 0 : 1);
            }
            return true;
        }
    }
}
