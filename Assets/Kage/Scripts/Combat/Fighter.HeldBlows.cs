using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Two things the slow weapons of the second phase have (docs/act3-weapon-overhaul.md, "Pacing"), each off unless the style asks for it: a blow that waits at the top of its windup while the Weapon
    /// button stays down (<see cref="WeaponStyle.holds"/>), and levels that make a weapon heavier and not faster (<see cref="WeaponStyle.levelSpeed"/>).
    /// </summary>
    public partial class Fighter
    {
        bool _weaponDown, _punchDown;
        int _holdEntry = -1, _holdFor;
        HoldBlow _hold;
        float _levelPosture = 1f;

        /// <summary>He stands wound up over a blow he is holding back.</summary>
        public bool HoldsBack { get; private set; }

        /// <summary>How much of its charge the blow he is in has, 0 to 1. 0 for every blow that was not held back.</summary>
        public float HoldPower => _holdEntry == _stateEntries && state == FState.Attack && _hold.most > 0 && _hold.into == null ? Mathf.Clamp01(_holdFor / (float)_hold.most) : 0f;

        float HeldDamage() => HoldPower is var p && p > 0f ? Mathf.Lerp(1f, _hold.damage, p) : 1f;
        float HeldPosture() => HoldPower is var p && p > 0f ? Mathf.Lerp(1f, _hold.posture, p) : 1f;
        int HeldStop() => HoldPower is var p && p > 0f ? Mathf.RoundToInt(_hold.stop * p) : 0;

        void ResetHold() => (_holdEntry, _holdFor, HoldsBack) = (-1, 0, false);

        /// <summary>The Weapon button and the Punch button, before this frame's move reads them (Fighter.cs).</summary>
        void ReadHold(in FrameInput inp) => (_weaponDown, _punchDown) = (inp.weaponHeld || HoldsWeapon, inp.punchHeld);

        /// <summary>
        /// One frame after the move has gone on: at the top of its windup the move's time stands still while the button is down. Its frame was played when it was reached and is not played again, and he
        /// does not slide on under it. A tap is up long before.
        /// </summary>
        void HoldTick()
        {
            HoldsBack = false;
            if (Style.holds == null || state != FState.Attack || move == null) return;
            foreach (var h in Style.holds)
            {
                if (h.moveId != move.id) continue;
                bool mine = _holdEntry == _stateEntries, down = h.button == Btn.P ? _punchDown : _weaponDown;
                if (!mine && !Passed(h.at)) continue;
                if (!mine)
                {
                    if (!down || h.when != null && !h.when(this)) return;
                    (_hold, _holdEntry, _holdFor) = (h, _stateEntries, 0);
                }
                else if (moveFrame > h.at) return;                  // it has been let go
                if (!down) return;
                if (_holdFor >= h.most)
                {
                    if (h.into != null && Armed(h.into) is { } other) { FaceTargetForAttack(); StartMove(other); }
                    return;
                }
                _holdFor++;
                HoldsBack = true;
                _moveTime = h.at - _moveRateNow;
                moveFrame = h.at;
                if (Grounded) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (h.into == null && _holdFor == h.most) OwnsTrait("held", SeenWeapon(0.8f), new Vector2(facing, 0f), 1f);
                else if (_holdFor == 1) OwnsTrait("hold", SeenWeapon(0.8f), new Vector2(facing, 0f), 0f);
                return;
            }
        }

        /// <summary>
        /// The weapon's level, weighed its own way: of what its levels add to its speed it keeps <see cref="WeaponStyle.levelSpeed"/>, and the rest becomes damage (half of it) and posture (all of it).
        /// At level 1 there is nothing to weigh, and a weapon without the field is as the rules have it.
        /// </summary>
        void WeighLevels()
        {
            _levelPosture = 1f;
            if (Style == null || Style.levelSpeed >= 1f || Weapon.speed <= 1f) return;
            var w = Weapon;
            float over = (w.speed - 1f) * (1f - Style.levelSpeed);
            w.speed -= over;
            w.dmg *= 1f + over * 0.5f;
            _levelPosture = 1f + over;
            Weapon = w;
        }
    }
}
