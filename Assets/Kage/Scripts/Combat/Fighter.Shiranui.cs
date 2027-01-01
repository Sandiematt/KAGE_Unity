using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiranui's spin flow (<see cref="WeaponStyle.spinFlow"/>, docs/weapon-moves/shiranui.md), on top of the momentum every landed blow gives (Fighter.Style.cs): the staff that goes on
    /// turning. Each blow of the wheel that follows another adds as much as a landed one and begins the clock again, so it can be wound up out of reach; whoever holds the Weapon button goes
    /// from one into the next by himself; and the faster it turns the wider its edges reach. A weapon without the flag never comes here.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Frames the button has to be down before it counts as held. A tap is shorter, and its next blow is the player's to ask for.</summary>
        const int HeldFrom = 12;
        int _weaponHeld, _spinEntry = -1;
        bool _flowFull;

        /// <summary>The share of the full momentum he has now, 0 to 1.</summary>
        public float Flow => Style != null && Style.HasMomentum ? Mathf.Clamp01(_tempo / Style.tempoMax) : 0f;

        /// <summary>One frame of the button, after this frame's presses: held, it asks for the next blow of the wheel the moment nothing else is asked for, and from his feet for the first one.</summary>
        void SpinOn(in FrameInput inp)
        {
            _weaponHeld = inp.weaponHeld ? _weaponHeld + 1 : 0;
            if (_weaponHeld < HeldFrom || _presses.Count > 0 || inp.guard || inp.dash || inp.dy != 0 || moves is not ShiranuiMoves set) return;
            if (state is FState.Idle or FState.Walk or FState.Run ? Grounded : state == FState.Attack && move != null && set.GoesRound(move))
                Buffer(Btn.S, default);
        }

        /// <summary>One frame of the flow: a blow of the wheel that came out of another blow has begun.</summary>
        void SpinTick()
        {
            if (!Style.spinFlow || moves is not ShiranuiMoves set) return;
            bool wheel = state == FState.Attack && move != null && set.Wheels(move);
            if (wheel && _stateEntries != _spinEntry)
            {
                _tempo = Mathf.Min(Style.tempoMax, _tempo + Style.tempoPerHit);
                _tempoIdle = 0;
                OwnsTrait("tempo", SeenWeapon(1f), new Vector2(facing, 0f), Flow);
            }
            if (wheel) _spinEntry = _stateEntries;
            bool full = _tempo >= Style.tempoMax - 1e-4f;
            if (full && !_flowFull)
            {
                Vector2 tip = SeenWeapon(1f);
                OwnsTrait("full", tip, new Vector2(facing, 0f), 1f);
                if (PresentsCombat) CombatAudio?.PlayAt(tip, "wpn_shiranui_ready", SfxKind.Counter);
            }
            _flowFull = full;
        }

        /// <summary>How much wider an edge strikes now, metres.</summary>
        float SpinWidth(HitWindow w) => Style != null && Style.spinWidth > 0f && w.sword ? Style.spinWidth * Flow : 0f;
    }
}
