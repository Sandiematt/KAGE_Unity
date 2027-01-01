using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        readonly struct Press
        {
            public readonly Btn button;
            public readonly int forward, dy;
            public Press(Btn button, int forward, int dy)
            {
                this.button = button;
                this.forward = forward;
                this.dy = dy;
            }
        }

        // The front is the only press eligible to play. Later presses start their clocks
        // when they reach the front, so the second link can wait through the first.
        readonly Queue<Press> _presses = new();
        Btn _buffer => _presses.Count == 0 ? Btn.None : _presses.Peek().button;
        int _bufferDy => _presses.Peek().dy;
        int _bufferFwd => _presses.Peek().forward;
        int _bufferAge, _dashForward;

        void Buffer(Btn button, FrameInput inp)
        {
            if (ExecutionTakes(button, inp)) return;        // in a chained execution it asks for the next link (Fighter.ChainExecution.cs)
            var t = FairT;
            if (!t.queueInputs) _presses.Clear();
            else if (Style != null && Style.pressQueue > 0) KeepRoom(Style.pressQueue);
            else if (_presses.Count >= Mathf.Max(1, t.queueSize)) return;
            if (_presses.Count == 0) _bufferAge = 0;
            _presses.Enqueue(new Press(button, (int)(inp.dx * facing), inp.dy));
        }

        /// <summary>The newest press takes the place of the last one waiting, so that what he does is what was asked for last (<see cref="WeaponStyle.pressQueue"/>).</summary>
        void KeepRoom(int size)
        {
            if (_presses.Count < size) return;
            int keep = size - 1, had = _presses.Count;
            for (int i = 0; i < had; i++)
            {
                var press = _presses.Dequeue();
                if (i < keep) _presses.Enqueue(press);
            }
        }

        /// <summary>He guards, or dashes out of a string: blows that were asked for before that are off (<see cref="WeaponStyle.pressQueue"/>).</summary>
        void DropStalePresses(in FrameInput inp)
        {
            if (_presses.Count == 0 || Style == null || Style.pressQueue <= 0 || LegacyAI) return;
            if (inp.guardPressed || (inp.dash && state == FState.Attack)) _presses.Clear();
        }

        void ConsumeBuffer()
        {
            if (_presses.Count > 0) _presses.Dequeue();
            _bufferAge = 0;
        }

        void AgeBuffer()
        {
            if (_presses.Count == 0) return;
            var t = FairT;
            if (!t.queueInputs) { _bufferAge++; return; }
            int window = t.attackBuffer;
            if (state == FState.Attack && move != null && LinkWindow(move, out int opens))
            {
                if (moveFrame < opens) return;
                window = t.chainBuffer;
            }
            else if (state == FState.Attack && move != null && StyleCancelWaits(move, out opens))
            {
                if (moveFrame < opens) return;
                window = t.chainBuffer;
            }
            else if (state == FState.Air || (state == FState.Dash && _dashAir)) window = t.airBuffer;
            else if (state == FState.Blockstun && _buffer == Btn.S && RiposteReady) window = t.riposteBuffer;
            if (++_bufferAge > window) ConsumeBuffer();
        }

        bool LinkWindow(MoveDef m, out int opens)
        {
            opens = moveHit && m.cancelOnHitFrom >= 0 ? m.cancelOnHitFrom : m.cancelFrom;
            if (_buffer == Btn.None) return false;
            if (m.airborne && FairT.airChain && _buffer == Btn.S && _bufferDy == 0 && _bufferFwd == 0 &&
                m == moves.Select(Btn.P, 0, 0, true, this))
            {
                opens = LastActiveFrame(m) + 1;
                return true;
            }
            if (_buffer == Btn.X && FairT.specialCancel && _bufferDy == 0 && _bufferFwd == 0 &&
                !m.airborne && m.hits.Count > 0 && m.chain.Count > 0) return true;
            return m.chain.ContainsKey(_buffer) && !(m.taught != null && m.taught.Contains(_buffer) && OldRules);
        }

        MoveDef Link(MoveDef m)
        {
            if (m.airborne && FairT.airChain)
                return Grounded ? null : moves.Select(Btn.S, 0, 0, true, this);
            if (_buffer == Btn.X && FairT.specialCancel)
                return moveHit && Grounded ? moves.CancelSpecial(this) : null;

            var neutral = m.chain[_buffer];
            if (!FairT.directionalChains || (_bufferFwd == 0 && _bufferDy == 0)) return neutral;
            // Only buttons with an authored link can branch. Never chain into a throw,
            // a counter stance or the same move.
            var branch = moves.Select(_buffer, _bufferFwd, _bufferDy, false, this);
            return branch != null && branch != m && branch.hits.Count > 0 && !branch.isThrow ? branch : null;
        }

        bool TryLink(MoveDef m)
        {
            if (_buffer == Btn.None || _bufferAge > FairT.chainBuffer || !LinkWindow(m, out int opens) || moveFrame < opens) return false;
            if (_buffer == Btn.X && !moveHit) return false;
            var link = Link(m);
            if (link == null) return false;
            var next = Armed(link);
            if (next == null || (_buffer == Btn.X && next.meterCost > meter))
            {
                if (FlowT.consumeRejectedLinks && !LegacyAI) ConsumeBuffer();
                return false;
            }
            ConsumeBuffer();
            if (!next.airborne) FaceTargetForAttack();
            StartMove(next);
            return true;
        }

        bool TakeDash(int forward, out int dir, bool air = false)
        {
            var t = FairT;
            dir = (t.keepDashThroughCooldown ? _dashForward : forward) < 0 ? -1 : 1;
            if (_dashBuf > t.dashBuffer || (!air && _dashCool > 0)) return false;
            _dashBuf = 99;
            return true;
        }
    }
}
