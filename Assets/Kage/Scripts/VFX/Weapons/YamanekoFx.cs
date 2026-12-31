using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-vfx/yamaneko.md): three parallel curved scratches
    /// torn open and closing from one end, violet-black with a thin silver edge; a fourth, longer
    /// set on the chasing air strike. Replaces the shared 0.42 m dual trail on the 0.20 m claws.
    /// </summary>
    public sealed partial class YamanekoFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "yamaneko";
        bool _wasReady;

        public override void Equip() => _wasReady = false;

        public override void Unequip()
        {
            _wasReady = false;
            base.Unequip();
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) KickCut(s.tip, s.dir, s.heavy ? .76f : .54f);
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            Vector2 leadTip = default;
            bool paired = OffWeapon(0f, out var leadGrip) && OffWeapon(1f, out leadTip);
            Vector2 rearGrip = Weapon(0f), rearTip = Weapon(1f);

            // Chase-ready cue: the golden slit eyes on both gauntlet plates light up when a clean
            // Rising Rake opens the chase, and stay lit until the extra air strike is used or he lands.
            bool chaseReady = Kage.moves is YamanekoMoves ym && ym.ChaseReady(Kage);
            bool airReady = chaseReady || Kage.AirStrikeReady;
            if (airReady)
            {
                Vector2 rearAxis = Axis(rearTip - rearGrip);
                Vector2 rearPlate = rearGrip - rearAxis * .035f;
                CatEye(r, rearPlate, rearAxis, chaseReady ? 1.05f : .84f, chaseReady);
                if (paired)
                {
                    Vector2 leadAxis = Axis(leadTip - leadGrip);
                    Vector2 leadPlate = leadGrip - leadAxis * .035f;
                    CatEye(r, leadPlate, leadAxis, chaseReady ? 1.05f : .84f, chaseReady);
                }
                if (!_wasReady) EyeFlare(rearPlate, rearAxis);
            }
            _wasReady = airReady;

            // Guard stance: subtle curved violet-black and silver edge along both raised bracers.
            if (move == null)
            {
                if (Kage.InGuardStance)
                {
                    GuardEdge(r, rearGrip, rearTip);
                    if (paired) GuardEdge(r, leadGrip, leadTip);
                }
                return;
            }

            switch (move.id)
            {
                case "yamaneko.rake":
                    if (paired) TrackClaws(r, true, 4, 10, 3, .022f);
                    break;
                case "yamaneko.cross":
                    TrackClaws(r, false, 5, 12, 3, .024f);
                    break;
                case "yamaneko.rip":
                    TrackClaws(r, false, 8, 17, 3, .026f, -1f);
                    if (paired) TrackClaws(r, true, 8, 17, 3, .026f, 1f);
                    if (frame is >= 10 and <= 13 && paired)
                        ScissorFlash(r, (path[0].tip + path[0].lead) * .5f, 1f - (frame - 10) * .25f);
                    break;
                case "yamaneko.pounce":
                    if (frame is >= 6 and <= 14)
                        PounceWake(r, new Vector2(Kage.SeenHips.x, Kage.Floor), (frame - 6) / 8f);
                    if (frame is >= 12 and <= 20)
                    {
                        TrackClaws(r, false, 12, 20, 3, .025f, -1f);
                        if (paired) TrackClaws(r, true, 12, 20, 3, .025f, 1f);
                    }
                    break;
                case "yamaneko.slip":
                    if (frame is >= 2 and <= 8)
                        SlipLines(r, rearGrip, paired ? leadGrip : rearGrip, (frame - 2) / 6f);
                    else if (frame is >= 12 and <= 19)
                        TrackClaws(r, false, 12, 19, 3, .026f);
                    break;
                case "yamaneko.gut":
                    TrackClaws(r, false, 6, 13, 3, .024f);
                    break;
                case YamanekoMoves.RiseId:
                    if (paired) TrackClaws(r, true, 7, 17, 3, .028f);
                    break;
                case YamanekoMoves.ChaseId:
                    // Fourth, longer claw set on the chasing air strike.
                    TrackClaws(r, false, 4, 13, 4, .027f, 1f, extraReach: true);
                    break;
                case YamanekoMoves.DiveId:
                    TrackClaws(r, false, 7, 25, 3, .024f, -1f);
                    if (paired) TrackClaws(r, true, 7, 25, 3, .024f, 1f);
                    break;
                case "yamaneko.jab":
                    if (paired) ClawThrust(r, path[0].leadGrip, path[0].lead, frame, 4, 8);
                    break;
                case "yamaneko.duck":
                    if (paired) ClawThrust(r, path[0].leadGrip, path[0].lead, frame, 4, 9);
                    break;
                case "yamaneko.stab":
                    ClawThrust(r, path[0].grip, path[0].tip, frame, 7, 13);
                    break;
                case "yamaneko.hook":
                    TrackClaws(r, false, 5, 12, 3, .023f);
                    break;
                case "yamaneko.pin":
                    TrackClaws(r, false, 7, 15, 3, .024f, -1f);
                    if (paired) TrackClaws(r, true, 7, 15, 3, .024f, 1f);
                    break;
                case YamanekoMoves.SwatId:
                    TrackClaws(r, false, 4, 11, 3, .022f);
                    break;
            }
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (!info.w.sword)
            {
                KickCut(at, dir, strong ? .95f : .68f);
                return true;
            }
            if (info.moveId == YamanekoMoves.ChaseId)
            {
                Rend(at, dir, strong ? 1.18f : 1.04f, 4);
                return true;
            }
            if (strong && info.w.points is { Length: > 1 })
            {
                Rend(at, KMath.Rot(dir, 26f), 1.02f, 3);
                Rend(at, KMath.Rot(dir, -28f), .94f, 3);
                return true;
            }
            Rend(at, dir, strong ? 1.12f : .88f, 3);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            GuardDeflect(at, dir, info.w.heavy ? 1.04f : .86f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            ParryCross(at, toward, perfect ? 1.12f : .90f, perfect);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0 || frame == 5)
                DashScrape(Weapon(1f), dir, frame == 0 ? .88f : .66f);
            return true;
        }
    }
}
