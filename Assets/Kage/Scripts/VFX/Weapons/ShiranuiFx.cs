using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-vfx/shiranui.md): ghost fire on a wheel. The end that strikes leaves one crescent of green flame along the way its point really went, dark at
    /// the rim and hot along the edge, and a flame stands on the end that strikes next. When it is drawn and which end draws it is read from the move's own windows, so the picture follows the
    /// table. How fast the staff turns (<see cref="Fighter.Flow"/>) is how high both ends burn and how deep the crescents are.
    /// </summary>
    public sealed partial class ShiranuiFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "shiranui";
        /// <summary>Frames of a move a stroke is drawn before its window opens, and after it has shut.</summary>
        const int Lead = 3, Trail = 5;
        bool _nextRear;

        public override void Equip() => _nextRear = false;

        public override void Unequip()
        {
            _nextRear = false;
            base.Unequip();
        }

        public override void MoveStart(MoveDef move)
        {
            base.MoveStart(move);
            // the fire runs along the shaft to the end that comes next: it has to say "now"
            if (Kage.moves is not ShiranuiMoves set || !set.Wheels(move) || !OffWeapon(1f, out var rear)) return;
            Vector2 front = Weapon(1f);
            if (Rear(move.hits[0])) ShaftJump(front, rear); else ShaftJump(rear, front);
            if (Kage.Flow > .6f) After(.3f);
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            base.MoveEnd(move, cut);
            if (cut || Kage.moves is not ShiranuiMoves) _nextRear = false;
        }

        static bool Rear(HitWindow w) => w.sword && System.Array.IndexOf(w.points, HitPoint.BladeN) >= 0;

        static bool Thrust(MoveDef move) => move.id is "shiranui.lunge" or "shiranui.jab" or "shiranui.lowJab" or "shiranui.pin" or "shiranui.airJab";

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            Vector2 rearTip = default;
            bool paired = OffWeapon(0f, out var rearLily) && OffWeapon(1f, out rearTip);
            Vector2 frontLily = Weapon(0f), frontTip = Weapon(1f);
            float flow = Kage.Flow;

            if (move == null)
            {
                if (Kage.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) _nextRear = false;
                if (Kage.InGuardStance && paired) GuardWrap(r, frontLily, rearLily);
            }
            else
            {
                // the window he is in, or on his way into, or has just left; of two in reach the later one. The end that has struck goes out and the other one is lit
                HitWindow at = null;
                foreach (var w in move.hits)
                {
                    if (frame >= w.from - Lead && frame <= w.to + Trail) at = w;
                    if (!w.sword) continue;
                    if (frame > w.to) _nextRear = !Rear(w);
                    else { if (frame >= 1) _nextRear = Rear(w); break; }
                }
                if (at != null)
                {
                    // it swells into the contact, stands while the blow does, and is gone five frames after
                    float life = frame < at.from ? .5f + .5f * (frame - at.from + Lead) / Lead : frame <= at.to ? 1f : 1f - (frame - at.to) / (Trail + 1f);
                    float strength = move.meterCost > 0 && at.knockdown ? 1.7f : at.knockdown || at.launch ? 1.35f : at.heavy ? 1.15f : 1f;      // the Special ends in the largest of them all
                    if (!at.sword)
                    {
                        if (move.id == "shiranui.shove") { if (paired) GuardWrap(r, frontLily, rearLily, 1.5f * life); }
                        else BootStroke(r, at.from - Lead - 1, strength, life);
                    }
                    else if (Thrust(move)) FireLance(r, path[0].grip, path[0].tip, strength, life, flow);
                    else if (!Rear(at)) Crescent(r, false, at.from - Lead - 1, strength, life, flow);
                    else if (paired) Crescent(r, true, at.from - Lead - 1, strength, life, flow);
                }
            }
            // the sign: the next end burns, and the faster the staff turns the higher both do
            if (paired) TipFire(r, rearTip, Axis(rearTip - rearLily), _nextRear ? .45f + .55f * flow : flow * .8f);
            TipFire(r, frontTip, Axis(frontTip - frontLily), _nextRear ? flow * .8f : .45f + .55f * flow);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            bool ender = info.w.knockdown || info.w.launch;
            if (info.moveId == "shiranui.shove") WrapRing(at, dir, 1.05f);
            else if (!info.w.sword) KickWisp(at, dir, ender ? 1.35f : strong ? 1.1f : .85f);
            else HitFlames(at, dir, ender ? 1.4f : strong ? 1.12f : .9f, ender ? 7 : strong ? 5 : 4);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (info.moveId == "shiranui.shove") WrapRing(at, -dir, .8f);
            else GuardSnuff(at, dir, info.w.heavy ? 1.02f : .84f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            ParryRing(at, perfect ? 1.16f : .90f, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "tempo": return true;                       // the tips show it, frame by frame
                case "full":                                    // as fast as it goes: both ends flare up once
                    Flare(Weapon(1f), Axis(Weapon(1f) - Weapon(0f)));
                    if (OffWeapon(0f, out var lily) && OffWeapon(1f, out var tip)) Flare(tip, Axis(tip - lily));
                    return true;
                default: return false;
            }
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind == FxKind.AfterImage)
            {
                // two of them, four frames apart, in the green of the flames
                foreach (var e in move.fx)
                    if (e.kind == kind && frame >= e.from && frame <= e.to && frame - e.from is 0 or 4) After(.38f);
                return true;
            }
            return base.MoveFx(kind, move, frame, at);
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 5) After(frame == 0 ? .4f : .26f);
            if (frame == 0) HangingLantern(_nextRear && OffWeapon(1f, out var rear) ? rear : Weapon(1f), new Vector2(-dir, .55f), 0);
            return true;
        }

        void After(float opacity) => V.Ghost(Kage.rig, Flame, 8f / 60f, default, opacity, GameFeel.reduceFlash ? .15f : .3f);
    }
}
