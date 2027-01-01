using UnityEngine;

namespace Kage
{
    /// <summary>What Tetsugan (<see cref="TetsuganMoves"/>) asks of the fighter: the brace he holds, and the deck that shakes under his armoured blows.</summary>
    public partial class Fighter
    {
        bool _braceHeld;
        int _braceStick, _braceEntry = -1, _braced, _braceUp;

        /// <summary>The Weapon button and the stick, before this frame's move reads them (Fighter.cs). Only with this weapon.</summary>
        void ReadBrace(in FrameInput inp)
        {
            _braceHeld = inp.weaponHeld || HoldsWeapon;
            _braceStick = System.Math.Sign(inp.dx * facing);
        }

        /// <summary>
        /// One frame of the Stone Brace. A press goes straight to its blow, and Weapon to the Overhead Drop; forward is the Shoulder Drive; a guard or a dash simply leaves. A foe near him, the button
        /// let go or the end of his breath is the shove. Nothing else ends it, and nothing of it leaves him open.
        /// </summary>
        internal void HoldBrace(TetsuganMoves set)
        {
            if (_braceEntry != _stateEntries) (_braceEntry, _braced, _braceUp) = (_stateEntries, 0, 0);
            _braced++;
            _braceUp = _braceHeld ? 0 : _braceUp + 1;
            if (_buffer != Btn.None)
            {
                var m = _buffer == Btn.X && _bufferDy < 0 ? null : _buffer == Btn.S && _bufferDy == 0 && _bufferFwd <= 0 ? set.drop : Armed(set.Select(_buffer, _bufferFwd, _bufferDy, false, this));
                ConsumeBuffer();
                if (m != null && m != set.brace && m.meterCost <= meter) { Out(m); return; }
            }
            if (_braced < TetsuganMoves.BraceSet) return;
            if (_braceStick > 0) { Out(set.drive); return; }
            if (_guardHeld) { SetState(FState.Idle); return; }
            if (TakeDash(_braceStick, out int dir)) { StartDash(dir, false); return; }
            if (_braced >= TetsuganMoves.BraceLeast && (_braceUp >= TetsuganMoves.BraceLetGo || _braced >= TetsuganMoves.BraceMost || FoeAtTheStone()))
            {
                Out(TetsuganMoves.Shove);
                OwnsTrait("brace", SeenWeapon(0.6f), new Vector2(facing, 0f), 1f);
                return;
            }
            if (moveFrame >= TetsuganMoves.BraceTo) _moveTime = moveFrame = TetsuganMoves.BraceFrom;       // the wait goes round

            void Out(MoveDef next)
            {
                FaceTargetForAttack();
                StartMove(next);
            }
        }

        /// <summary>Somebody on his feet is within arm's length of the braced stone.</summary>
        bool FoeAtTheStone()
        {
            if (ctx == null) return false;
            var all = ctx.Fighters;
            for (int i = 0; i < all.Count; i++)
            {
                var foe = all[i];
                if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.health <= 0f || !SameFloor(foe)) continue;
                if (foe.state is FState.KO or FState.Down or FState.Launched or FState.Thrown) continue;
                float ahead = (foe.Pos.x - Pos.x) * facing;
                if (ahead > 0f && ahead <= TetsuganMoves.NearReach) return true;
            }
            return false;
        }

        /// <summary>
        /// The deck answers a blow <paramref name="ahead"/> metres in front of him: every foe on his feet within <paramref name="radius"/> staggers for <paramref name="stun"/> frames, and with
        /// <paramref name="crush"/> a guard does not hold him up either. Whoever reels from the blow itself keeps that; a jump, a roll and a dodge clear it.
        /// </summary>
        internal void Tremor(float ahead, float radius, int stun, bool crush)
        {
            Vector2 at = new(Pos.x + facing * ahead, Floor);
            bool shown = OwnsTrait(crush ? "quake" : "stomp", at, new Vector2(facing, 0f), radius);
            if (!shown && crush) Vfx.I?.QuakeStomp(at, radius, Floor);
            GameFeel.Shake(crush ? 0.3f : 0.14f);
            if (PresentsCombat) CombatAudio?.PlayAt(at, crush ? "wpn_iwakudaki_ground_slam" : "wpn_tetsugan_brace", SfxKind.Thud);
            if (ctx == null) return;
            var all = ctx.Fighters;
            for (int i = 0; i < all.Count; i++)
            {
                var foe = all[i];
                if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.health <= 0f || !foe.Grounded || foe.Pinned || !SameFloor(foe)) continue;
                if (foe.state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Ultimate or FState.Hitstun || Mathf.Abs(foe.Pos.x - at.x) > radius) continue;
                if (!crush && (foe.state == FState.Blockstun || foe.GuardHeld)) continue;
                if (foe.state == FState.Attack && foe.move != null && foe.MoveInvulnerable()) continue;
                foe.Stagger(foe.ScaleStun(stun, HardStunResist));
                foe.rig?.Flash(new Color(0.95f, 0.3f, 0.2f), 0.35f, 12f);
            }
        }
    }
}
