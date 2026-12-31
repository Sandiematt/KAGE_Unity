using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Input buffer, move selection, starting a move and per-frame move playback.</summary>
    public partial class Fighter
    {
        // ---- fractional move playback (ADR-0006) ----
        // The move time advances by the playback rate each frame; moveFrame is its whole part. The whole frames
        // "passed" this frame are (_movePrev, moveFrame]; with none passed (rate below 1) the current frame still counts
        // as touched, so windows and root motion stay on for as long as the move sits in them. At rate 1 exactly one
        // frame passes each frame and playback is the authored one.
        float _moveTime;
        int _movePrev, _moveTicks;
        /// <summary>Move frames the current move advanced this logic frame (the playback rate with the style's), for a touch part way through it.</summary>
        float _moveRateNow = 1f;

        /// <summary>The move's time in (fractional) frames.</summary>
        public float MoveTime => _moveTime;

        /// <summary>A one-frame trigger at <paramref name="frame"/> fires on the frame that passes it: once, never skipped (frame 0 on the move's first update).</summary>
        bool Passed(int frame) => frame > _movePrev && frame <= moveFrame;

        /// <summary>True when a whole frame touched this frame lies in <paramref name="from"/>..<paramref name="to"/>.</summary>
        bool Touches(int from, int to)
        {
            int lo = moveFrame > _movePrev ? _movePrev + 1 : moveFrame;
            return lo <= to && moveFrame >= from;
        }

        bool TryBuffered(FrameInput inp, int fwd)
        {
            if (TryRagePress()) return true;                     // the Rage Art button (RageArts/Fighter.RageArt.cs)
            if (_bufferAge > FairT.attackBuffer || _buffer == Btn.None) return false;
            if (TryRiposte()) return true;                       // after a guard or a parry, the weapon's iai counter (Fighter.Style.cs)
            bool turned = FaceTargetForAttack();
            if (turned) fwd = -fwd;
            int dy = !FairT.queueInputs && inp.dy != 0 ? inp.dy : _bufferDy;
            int f = FairT.queueInputs ? _bufferFwd : fwd != 0 ? fwd : turned ? -_bufferFwd : _bufferFwd;
            if (_buffer == Btn.X && dy < 0 && TrySpecialDown()) return true;
            if (TryPlaceAnswer(f, dy)) return true;              // the place his last blow left (Fighter.Style.Hooks.cs)
            var m = moves.Select(_buffer, f, dy, !Grounded, this);
            if (m == null) { if (FairT.queueInputs) ConsumeBuffer(); return false; }
            m = Armed(m);
            if (m == null) { ConsumeBuffer(); return false; }    // a sword move with the sword broken: the press does nothing
            if (m.meterCost > 0 && meter < m.meterCost) { ConsumeBuffer(); KageGame.I?.Hud?.Float(Pos + Vector2.up * 2.1f, "NO SHADOW", new Color(0.7f, 0.7f, 0.7f), 0.7f); return false; }
            ConsumeBuffer();
            StartMove(m);
            return true;
        }

        // =====================================================================================
        public void StartMove(MoveDef m)
        {
            if (m == null) return;
            m = FinisherInstead(m) ?? m;         // a nearly beaten mini-boss or sub-boss in reach: the knockout finisher (Fighter.Finisher.cs)
            m = ExecutionFromHere(m);            // one that waited for him to land warps from where he stands now (Fighter.ChainExecution.cs)
            EndFxMove(state == FState.Attack ? m : null);        // his weapon's effects let go of the move before (Fighter.Weapon.cs)
            _legendaryChainEnd = LegendArmed && state == FState.Attack &&
                (LegendCloses(m) ||
                 (moves is NichirinMoves sun && move == sun.reverse && m == sun.wheel) ||
                 (moves is HammerMoves hammer && move == hammer.rise && m == hammer.haymaker));
            meter = Mathf.Max(0f, meter - m.meterCost);
            _fromJump = false;
            _walkHeld = 0f;
            SetState(FState.Attack);
            move = m;
            if (m.airborne && FairT.airRecovery) _pendingLanding = FairT.LandingFrames(m.id);
            moveFrame = 0;
            _moveTime = 0f;
            _movePrev = 0;
            _moveTicks = 0;
            moveHit = false;
            _moveContact = false;
            _contactOf = null;
            _hitLog.Clear();
            _sweepPrev.Clear();
            ctx?.Events.Publish(CombatEvent.MoveStarted(ctx.Clock.Frame, this, m.id));
            NoteMoveStart(m);
            WarnBackAttack(m);           // a foe behind Kage winds up: a "!" (Fighter.Counter.cs)
            AnswerTell(m);              // a foe's answer to its own parry: a glint and a "!" as it winds up (Fighter.Parry.cs)
            rig.SetSwordFront(m.swordFront);
            rig.SnapFacing();
            if (Grounded && !m.airborne) rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.3f, rb.linearVelocity.y);
            PlayDodgeSfx(m);
        }

        void AttackUpdate(FrameInput inp, int fwd)
        {
            var m = move;
            if (m == null) { SetState(FState.Idle); return; }
            if (ContactFollowUp(m)) return;                       // a blow of a move with onContact landed: its follow-up plays (SAN-104)
            float rate = CurrentMoveRate(m);           // the twin blades' momentum (Fighter.Style.cs); 1 for every other weapon
            _moveRateNow = rate;
            // the first update passes frame 0 as well (Passed is "after _movePrev"): a cue, hazard, impulse or dust authored on a move's first
            // frame fires once, like any other frame's (2026-12-01: Raikon's decoy, the Overload's dim and cloud and the blink links' eye flash never played)
            _movePrev = _moveTicks == 0 ? -1 : moveFrame;
            _moveTicks++;
            _moveTime += rate;
            moveFrame = Mathf.FloorToInt(_moveTime + 1e-4f);
            int f = moveFrame;
            if (_moveTicks == 1) BeginFxMove(m);                  // the first sign of it on his weapon (Fighter.Weapon.cs)
            if (BraceStep(m)) return;                             // a rush onto a braced spear sets off the thrust (SAN-106)
            if (StyleBraceStep(m)) return;                        // and onto a braced weapon of Kage's the shove (Fighter.Style.Hooks.cs)
            if (ExecutionStep(m, inp, fwd)) return;               // a chained execution: on to the next mini-boss, or out by a guard or a dash (Fighter.ChainExecution.cs)

            if (StyleCancelStep(m)) return;                       // his weapon lets a press cut it short (Fighter.Style.Hooks.cs)
            if (TryLink(m)) return;

            if (DashCancelStep(m, fwd)) return;                        // a landed twin cut flows into a dash (Fighter.Style.cs)
            if (RecoveryCancel(m, fwd)) return;                        // a move that connected: dash or guard out of its recovery (Fighter.Flow.cs)

            // launchers: after a hit, jump cancels the recovery so the launch can be chased
            if (moveHit && m.jumpCancelFrom >= 0 && f >= m.jumpCancelFrom && Grounded && (_jumpBuf <= FairT.jumpCancelBuffer || inp.dy > 0))
            {
                Jump(fwd);
                return;
            }

            // root motion
            bool driven = false;
            foreach (var e in m.motions)
            {
                if (!Touches(e.from, e.to)) continue;
                var v = rb.linearVelocity;
                v.x = e.vel.x * facing * rate;                 // the same distance over the scaled frames
                if (e.setY && Passed(e.from)) v.y = e.vel.y;   // a jump impulse: unscaled, so the arc is the authored one
                rb.linearVelocity = v;
                driven = true;
            }
            if (RanIntoWall(m, driven)) return;                   // a charge into the wall it faces staggers (SAN-104)
            if (VaultStep(m)) driven = true;                      // an arc over the target (SAN-105)
            if (FinisherStep(m)) driven = true;                   // a knockout finisher's blows and its drawing's travel (Fighter.Finisher.cs)
            if (!driven && Grounded && !m.airborne)
                rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, 0f, 16f * Time.fixedDeltaTime), rb.linearVelocity.y);

            // one-shot fx
            foreach (var e in m.fx)
            {
                switch (e.kind)
                {
                    case FxKind.AfterImage:
                        for (int k = _movePrev + 1; k <= f; k++)
                            if (k >= e.from && k <= e.to && (k - e.from) % 2 == 0 && !OwnsMoveFx(e.kind, m, k, Pos)) Vfx.I?.Ghost(rig, fxMain, 0.28f);
                        break;
                    case FxKind.Dust:
                        if (Passed(e.from) && !OwnsMoveFx(e.kind, m, e.from, Pos)) Vfx.I?.Dust(CharacterId == Raikon.Id && Sprites != null ? RaikonAnchors.Floor(this) : Pos, 0.9f, -facing);
                        break;
                    case FxKind.Shockwave:
                        if (Passed(e.from))
                        {
                            Vector2 ground = CharacterId == Raikon.Id && Sprites != null
                                ? RaikonAnchors.Floor(this, blade: true) : Pos + Vector2.right * facing * 0.45f;
                            if (!OwnsQuake(ground, 1.2f) && (Look == null || !Look.Quake(this, ground))) Vfx.I?.Shockwave(ground + Vector2.up * 0.02f, 1.2f, fxMain);
                            GameFeel.Shake(0.18f);
                        }
                        break;
                    case FxKind.Glint: if (Passed(e.from) && !OwnsMoveFx(e.kind, m, e.from, SeenWeapon(0.6f)) && (Look == null || !Look.Glint(this))) Vfx.I?.Glint(SeenWeapon(0.6f), fxCore); break;
                    case FxKind.SlashLine: if (Passed(e.from) && !OwnsMoveFx(e.kind, m, e.from, Pos + Vector2.up * 1.05f) && Ink == null) Vfx.I?.SlashLine(Pos + Vector2.up * 1.05f - Vector2.right * facing * 1.2f, Pos + Vector2.up * 1.05f + Vector2.right * facing * 0.6f, fxMain, fxCore); break;
                    case FxKind.ChargeDark: if (Touches(e.from, e.to) && !OwnsMoveFx(e.kind, m, f, SeenWeapon(0f, rig.World(B.HandF, Vector2.zero))) && (Look == null || !Look.Charge(this))) Vfx.I?.ChargeDark(SeenWeapon(0f, rig.World(B.HandF, Vector2.zero)), fxMain, fxDark); break;
                }
            }

            foreach (var s in m.steps)                                // frame actions (Raikon's blinks, ring lock, vanish): before the frame's cues
            {
                if (!Passed(s.frame)) continue;
                s.act(this);
                if (move != m || state != FState.Attack) return;      // the action started another move (a recall) or ended this one
            }
            foreach (var c in m.cues) if (Passed(c.frame)) PlayMoveCue(c.cue, c.sound);

            foreach (var w in m.hits) PlaySwingSfx(w, rate);
            BlowTells(m, rate);                                       // an ordinary foe's weapon flashes ahead of each blow (Fighter.Parry.cs)

            // hit windows: pose the rig at this exact logic frame before testing
            bool active = false;
            foreach (var w in m.hits) if (Touches(w.from, w.to)) active = true;
            if (active)
            {
                m.Evaluate(def, _moveTime, _start, _display);
                ApplyGrip(_display);
                rig.Apply(_display);
                FxSwings(m);                                      // his weapon's own swing, before anybody is hit (Fighter.Weapon.cs)
                foreach (var w in m.hits)
                {
                    if (Passed(w.from) && m.impulses.Count == 0 && m.gusts.Count == 0)
                    {
                        // Anime-style cloth/cape whip at the strike's active onset, scaled by move weight
                        float whipX = (w.heavy || w.launch || w.knockdown) ? 6.4f : w.sword ? 3.4f : 1.8f;
                        float whipY = (w.heavy || w.launch || w.knockdown) ? 2.2f : w.sword ? 1.1f : 0.5f;
                        rig?.Impulse(new Vector2(-facing * whipX, whipY), 1.15f);
                    }
                    if (Passed(w.from) && !OwnsStroke(m)) LegendarySwing(w);
                    if (Passed(w.from)) Look?.Strike(this, w);         // the look draws the strike itself (Raikon's close-quarters set)
                    if (Touches(w.from, w.to)) WindowActive(w);
                }
            }
            else FxSwings(m);                                     // the swing just over

            if (m.HasProjectile && Passed(m.projectileFrame))
            {
                if (ReleasesThing(m)) { }                              // what was in his hands (Fighter.Things.cs)
                else if (m.projectile != null) SpawnMoveProjectile(m);      // a thrown ability (Smoke Bomb, SAN-105)
                else if (IsKunaiThrow(m)) ThrowKunai();
                else SpawnCrescent();
            }
            foreach (var t in m.extraThrows) if (Passed(t.frame)) SpawnMoveProjectile(t.def, t.from, t.back);      // a second wave (SAN-107), a wave behind
            if (m.hazard != null && Passed(m.hazardFrame)) SpawnMoveHazard(m);
            foreach (var h in m.extraHazards) if (Passed(h.frame)) SpawnMoveHazard(h.def, h.frame, h.ahead, h.onTarget);   // more bolts and slashes (Raikon)
            foreach (var k in m.impulses) if (Passed(k.frame)) rig?.Impulse(new Vector2(k.impulse.x * facing, k.impulse.y));
            foreach (var g in m.gusts) if (Passed(g.frame)) rig?.SwingGust(new Vector2(g.gust.x * facing, g.gust.y), g.duration);
            if (m.pullTo >= m.pullFrom && m.pullFrom >= 0 && Touches(m.pullFrom, m.pullTo)) PullTarget(m.pullSpeed);
            if (m.selfPosture.Count > 0) ApplySelfPosture(m);
            if (m.isThrow) { ThrowUpdate(); if (state != FState.Attack) return; }

            if (m.airborne && m.endsOnLanding && (f > 4 || _pendingLanding > 0) && Grounded) { _fxDone = true; Landed(); return; }
            if (f >= m.total)
            {
                bool alone = m.thenNeedsFoe && opponent != null && (opponent.state == FState.KO || opponent.health <= 0f);
                var link = alone ? null : Armed(m.then);                // the next link of a chain (Blink Flurry); a blade link with the sword broken ends it
                if (link != null) { StartMove(link); return; }
                if (!Grounded) { _airFrame = 0; _jumpDir = 0; _airAttackUsed = true; SetState(FState.Air); }
                else SetState(FState.Idle);
            }
        }
    }
}
