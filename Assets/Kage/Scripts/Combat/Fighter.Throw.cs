using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Grab, carry, release and being thrown.</summary>
    public partial class Fighter
    {
        // =====================================================================================
        //  THROWS
        // =====================================================================================
        bool _techInput;
        int _techLeft;

        // Both inputs were polled before either fighter ticked. Count game ticks
        // from the actual catch, even when a clinch skips ahead to its carry.
        bool TryThrowTech()
        {
            if (_techLeft <= 0) return false;
            _techLeft--;
            var v = _victim;
            if (!v._techInput) return false;
            float away = v.Pos.x == Pos.x ? facing : Mathf.Sign(v.Pos.x - Pos.x);
            ReleaseVictim(false);
            SetState(FState.Idle);
            v._inp = default;
            v._presses.Clear();
            v._rageBuf = 99;
            v._techInput = false;
            Vector2 push = Vector2.right * (away * FairT.techPush);
            rb.linearVelocity = -push;
            v.rb.linearVelocity = push;
            (ctx?.Hud ?? KageGame.I?.Hud)?.Float(v.Pos + Vector2.up * FairT.techLabelHeight, "BREAK", Color.white, FairT.techLabelScale);
            return true;
        }

        void ThrowUpdate()
        {
            var m = move;
            if (m.grabTo > m.grabFrame) { if (!ReachUpdate(m)) return; }     // a grab window (the clinch, SAN-104)
            else if (Passed(m.grabFrame))
            {
                bool inReach = opponent != null && Mathf.Abs(opponent.Pos.x - Pos.x) < m.grabRange && (opponent.CanBeThrown || m.grabsReeling && opponent.state == FState.Hitstun && opponent.Grounded) && SameFloor(opponent);
                bool noGrab = inReach && opponent.Has(CharacterFlags.NoGrab);     // every throw fails on a no-grab character, the heavy grapple too (SAN-102)
                if (!inReach || noGrab)
                {
                    if (noGrab)
                    {
                        KageGame.I?.Hud?.Float(opponent.Pos + Vector2.up * 2.0f, "NO GRAB", new Color(0.8f, 0.8f, 0.85f), 0.8f);
                        CombatAudio?.Play("throw_nograb");
                    }
                    move = m.whiff;     // the whiff carries on from the same move time
                    return;
                }
                _victim = opponent;
                opponent.BeginThrown(this);
                CombatAudio?.Play("throw_grab", SfxKind.Grab);
            }
            if (_victim == null || TryThrowTech()) return;
            float f = _moveTime;
            int caught = Mathf.Max(m.grabFrame, m.grabTo);       // the carry starts where the grab took (its window's end for the clinch)
            if (f > caught && f < m.releaseFrame)
            {
                float u = (f - caught) / (float)(m.releaseFrame - caught);
                float e = KMath.Apply(Ease.InOutQuad, u);
                Vector2 p = Pos + new Vector2(facing * Mathf.Lerp(m.carryFrom, m.carryTo, e), Mathf.Sin(e * Mathf.PI) * m.carryHeight + 0.02f);
                if (m.carryPath != null)
                {
                    var (at, tip) = m.carryPath(f);
                    (p, e) = (Pos + new Vector2(facing * at.x, at.y + 0.02f), tip / 90f);
                }
                p.x = Mathf.Clamp(p.x, StageMin, StageMax);       // at the wall the carry stops there: past it he was pulled back every other frame, and shook
                _victim.rb.MovePosition(p);
                _victim._thrownSpin = e * 90f;         // tipped onto its back over the carry, never turned upside down (no flip)
            }
            if (Passed(m.releaseFrame)) ReleaseVictim(true);
        }

        /// <summary>
        /// A grab window (<see cref="MoveDef.grabTo"/>, SAN-104): on every frame of it the grab takes the foe if it is in reach and can be
        /// thrown, and the move jumps to the window's end so the carry is the authored one; a no-grab foe in reach, or the window passing
        /// with nobody taken, turns it into the whiff. False when the move became its whiff (nothing more this frame).
        /// </summary>
        bool ReachUpdate(MoveDef m)
        {
            if (_victim != null || !Touches(m.grabFrame, m.grabTo)) return true;
            bool inReach = opponent != null && Mathf.Abs(opponent.Pos.x - Pos.x) < m.grabRange && (opponent.CanBeThrown || m.grabsReeling && opponent.state == FState.Hitstun && opponent.Grounded) && SameFloor(opponent);
            bool noGrab = inReach && opponent.Has(CharacterFlags.NoGrab);
            if (inReach && !noGrab)
            {
                _victim = opponent;
                opponent.BeginThrown(this);
                CombatAudio?.Play("throw_grab", SfxKind.Grab);
                _moveTime = m.grabTo;
                _movePrev = moveFrame = m.grabTo;
                return true;
            }
            if (noGrab || moveFrame >= m.grabTo)
            {
                if (noGrab) KageGame.I?.Hud?.Float(opponent.Pos + Vector2.up * 2.0f, "NO GRAB", new Color(0.8f, 0.8f, 0.85f), 0.8f);
                move = m.whiff;
                return false;
            }
            return true;
        }

        void ReleaseVictim(bool slam)
        {
            var v = _victim;
            _victim = null;
            if (v == null) return;
            v._thrower = null;
            v.rb.bodyType = RigidbodyType2D.Dynamic;
            if (!slam) { v.SetState(FState.Idle); return; }
            int throwDmg = move != null ? move.throwDmg : 12;
            var info = new HitInfo
            {
                attacker = this,
                w = new HitWindow { dmg = throwDmg, level = HitLevel.Unblockable, knockdown = true, heavy = true, hitstop = 8, shake = 0.35f },
                dmg = DamageCalc.For(this, v, throwDmg, false, false),     // a body move: the weapon doesn't count
                kb = move != null ? new Vector2(facing * move.throwKb.x, move.throwKb.y) : new Vector2(-facing * 2.4f, -3f),
                zone = HitZone.Body,
                contact = v.Pos + Vector2.up * 0.4f,
                moveId = move != null ? move.id : "throw", window = -1,
            };
            v.state = FState.Idle;
            float before = v.health;
            v.health = Mathf.Max(v.healthFloor, v.health - info.dmg);
            v.LastDamageTaken = before - v.health;
            v.rig.Flash(Color.white, 0.9f);
            v.JoltSoftParts(info, 1.3f);
            if (v.health <= 0f) { if (!v.TryBeginFinisher(info)) v.KnockOut(info); }
            else
            {
                if (FairT.comboLimits) v._comboHits = 1;
                v.Launch(info);
                v._tumbleVel = Mathf.Abs(v._tumbleVel) * 0.5f;
                v._tumbleTo = Mathf.Abs(v._tumbleTo);    // thrown onto its back
            }
            v._bounces = -1;
            comboCount++;
            GameFeel.Hitstop(8);
            GameFeel.Shake(0.35f);
            if (Look == null || !Look.Quake(this, v.Pos)) Vfx.I?.HitBurst(info.contact, Vector2.down, 1.3f, false, fxMain, fxCore, fxDark);
            CombatAudio?.Play("throw_slam", SfxKind.HitHeavy);
            PublishHit(v, info, HitResult.Hit);
            onHit?.Invoke(this, v, info, HitResult.Hit);
        }

        public void BeginThrown(Fighter by)
        {
            if (move != null && move.isThrow && _victim != null) ReleaseVictim(false);
            SetState(FState.Thrown);
            _thrower = by;
            if (by != null) by._techLeft = FairT.throwTech ? FairT.techFrames : 0;
            _thrownSpin = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rig.Flash(Color.white, 0.5f);
        }
    }
}
