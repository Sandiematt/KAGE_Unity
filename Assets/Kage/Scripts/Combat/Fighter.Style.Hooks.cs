using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The hooks the second-phase weapons ask for (<see cref="WeaponStyle"/>, docs/weapon-styles.md "Hooks of the second phase"): each is read here and only
    /// here, called from Fighter.Style.cs and from the few places of a fight it bears on. A style that sets none of the fields runs none of it.
    /// <list type="bullet">
    /// <item><b>In the hand</b>: the grip, the length and the second edge of a weapon that is not held as its family's (<see cref="HeldGrip"/>, <see cref="NearBladeBone"/>).</item>
    /// <item><b>Cancels</b> (<see cref="StyleCancelStep"/>): out of a blow that landed, after a last-moment block, a caught fall, or into one more air strike.</item>
    /// <item><b>The brace</b> (<see cref="StyleBraceStep"/>), <b>the charge</b>, <b>the place</b> (<see cref="StylePlace"/>) and its one answer, <b>the catch</b> of a falling foe,
    /// <b>the hook</b> that pulls a foe one step (<see cref="PullStep"/>).</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        // =====================================================================================
        //  IN THE HAND
        // =====================================================================================
        /// <summary>How he holds the weapon: the style's grip, or its family's.</summary>
        GripPose HeldGrip => Style?.grip ?? Family?.grip ?? GripPose.TwoHand;

        bool RearEdge => Style != null && Style.rearTo > 0f;

        /// <summary>The bone <see cref="HitPoint.BladeN"/> goes with: the near hand's, or the weapon's own where the style has the second edge at the far end of its shaft.</summary>
        public B NearBladeBone => RearEdge ? B.Sword : B.HandN;

        /// <summary>A place on the shaft behind the guard, on the Sword bone.</summary>
        Vector2 BehindGuard(float metres) => def.bladeBaseLocal - BladeDirLocal * (metres * Weapon.reach);

        // =====================================================================================
        //  STATE
        // =====================================================================================
        int _lastMomentLeft;                    // a last-moment block opened its cancels
        int _airStrikes;                        // one more strike in the air is allowed
        int _charge;
        ChargeSpend? _spending;                 // the blow being resolved spends the charge
        bool _chargeBounced;                    // on the victim: the charge has bounced it in this combo
        bool _catching;                         // the blow being resolved meets a falling foe
        int _caughtEntry = -1;                  // the move that caught one, by its state entry
        int _hooking = -1;                      // the pull the blow being resolved starts
        Fighter _fled;                          // who was backing away when an earlier window of the hook met him
        long _fledAt;                           // and the frame of the fight it was
        Fighter _pulled;
        int _pullLeft;
        float _pullStep, _pullStop;
        Vector2 _place;
        int _placeLeft;
        PlaceAnswer _answer;
        MoveDef _answerMove;
        Vector2 _answerAt;
        int _answerEntry;
        float _stepFromX, _stepToX;
        bool _stepping;

        /// <summary>Charges stored now (<see cref="WeaponStyle.chargeMoves"/>).</summary>
        public int StyleCharge => _charge;
        /// <summary>The place a blow left in the world, while <see cref="StylePlaceLeft"/> is above 0 (<see cref="WeaponStyle.placeMarks"/>).</summary>
        public Vector2 StylePlace => _place;
        /// <summary>Frames the place can still be answered.</summary>
        public int StylePlaceLeft => _placeLeft;
        /// <summary>The move he is in has caught a falling foe (<see cref="WeaponStyle.catchMoves"/>).</summary>
        public bool CaughtFalling => _caughtEntry == _stateEntries && state == FState.Attack;

        /// <summary>Metres a second downwards from which a fighter in the air is falling, not hanging at the top of his jump.</summary>
        const float FallSpeed = 0.5f;

        /// <summary>He is in the air and on his way down: out of a jump, an attack in the air or a launch.</summary>
        public bool IsFalling => !Grounded && state is FState.Air or FState.Attack or FState.Launched && LogicVelocity.y < -FallSpeed;

        void ResetStyleHooks()
        {
            _lastMomentLeft = _airStrikes = _charge = _pullLeft = _placeLeft = 0;
            _spending = null;
            _chargeBounced = _catching = false;
            _caughtEntry = _hooking = -1;
            _pulled = _fled = null;
            _answerMove = null;
        }

        static bool Names(string[] moves, string id) => moves != null && System.Array.IndexOf(moves, id) >= 0;

        /// <summary>One frame of the clocks, after his state has moved on. Only with a style.</summary>
        void StyleHooksTick()
        {
            if (_lastMomentLeft > 0) _lastMomentLeft--;
            if (_placeLeft > 0) _placeLeft--;
            if (_charge > 0 && state is FState.Thrown or FState.KO) LoseCharge();
            AirStrikeStep();
            AnswerStep();
            PullStep();
        }

        // =====================================================================================
        //  CANCELS
        // =====================================================================================
        /// <summary>He guarded a blow with a press almost in time for a parry, or parried it.</summary>
        void NoteLastMomentBlock()
        {
            if (Style == null || Style.lastMomentFrames <= 0) return;
            _lastMomentLeft = Style.lastMomentFrames;
            if (!OwnsTrait("opening", SeenWeapon(0.6f), new Vector2(facing, 0f), 1f)) Vfx.I?.Glint(SeenWeapon(0.6f), fxCore);
        }

        bool CancelOpen(in StyleCancel c, MoveDef m) => c.moveId == m.id && c.button == _buffer && c.when switch
        {
            CancelWhen.LastMomentBlock => _lastMomentLeft > 0,
            CancelWhen.CaughtFalling => CaughtFalling,
            CancelWhen.AirStrike => _airStrikes > 0 && !Grounded,
            _ => true,
        };

        /// <summary>The press waiting now has a cancel of the style in this move, from the frame <paramref name="opens"/>: the buffer keeps it until then.</summary>
        bool StyleCancelWaits(MoveDef m, out int opens)
        {
            opens = 0;
            if (Style?.cancels == null || _buffer == Btn.None) return false;
            foreach (var c in Style.cancels)
                if (CancelOpen(c, m)) { opens = c.from; return true; }
            return false;
        }

        /// <summary>A move of the style's lets a press cut it short. True when the next one started.</summary>
        bool StyleCancelStep(MoveDef m)
        {
            var s = Style;
            if (s == null || _buffer == Btn.None || _bufferAge > FairT.chainBuffer) return false;
            if (_placeLeft > 0 && s.placeMarks != null)
                foreach (var mark in s.placeMarks)
                    if (mark.moveId == m.id && mark.cancelFrom > 0 && moveFrame >= mark.cancelFrom && TryPlaceAnswer(_bufferFwd, _bufferDy)) return true;
            if (s.cancels == null || !moveHit) return false;
            foreach (var c in s.cancels)
            {
                if (moveFrame < c.from || !CancelOpen(c, m)) continue;
                bool air = !Grounded;
                var next = Armed(c.into ?? moves.Select(_buffer, air ? 0 : _bufferFwd, _bufferDy, air, this));
                if (next == null || next == m || next.meterCost > meter || next.airborne != air) continue;
                if (c.when == CancelWhen.LastMomentBlock) _lastMomentLeft = 0;
                if (c.when == CancelWhen.AirStrike) _airStrikes = 0;
                ConsumeBuffer();
                if (!air) FaceTargetForAttack();
                StartMove(next);
                if (air) _airAttackUsed = _fromJump = true;
                return true;
            }
            return false;
        }

        /// <summary>
        /// One more strike before he lands: when the first is over he may attack again, once. It is gone as soon as he stands on the ground in anything but the
        /// launcher that earned it.
        /// </summary>
        void AirStrikeStep()
        {
            if (_airStrikes <= 0) return;
            if (state == FState.Air)
            {
                if (_airAttackUsed) { _airAttackUsed = false; _airStrikes = 0; }
            }
            else if (state is not (FState.Attack or FState.Dash) || (Grounded && (move == null || (!move.airborne && !Names(Style.airStrikeAfter, move.id))))) _airStrikes = 0;
        }

        // =====================================================================================
        //  THE BRACE
        // =====================================================================================
        /// <summary>He comes at <paramref name="other"/>: in a dash, or on his feet or in an attack at <paramref name="speed"/> metres a second or more.</summary>
        public bool Rushes(Fighter other, float speed)
        {
            if (other == null) return false;
            float toward = LogicVelocity.x * Mathf.Sign(other.Pos.x - Pos.x);
            return state switch
            {
                FState.Dash => toward > 0f,
                FState.Walk or FState.Run => toward >= speed,
                // a lunge carries a foe at 1.6 m/s where a run has 4.6, and it is a rush all the same
                FState.Attack => move != null && toward >= speed * 0.5f && moveFrame <= LastActiveFrame(move),
                _ => false,
            };
        }

        /// <summary>A foe runs onto the braced weapon: the shove, at once. True when it started.</summary>
        bool StyleBraceStep(MoveDef m)
        {
            if (Style?.braces == null || ctx == null) return false;
            foreach (var b in Style.braces)
            {
                if (b.moveId != m.id || !Touches(b.from, b.to) || Armed(b.shove) is not { } shove) continue;
                foreach (var foe in ctx.Fighters)
                {
                    if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.health <= 0f) continue;
                    float ahead = (foe.Pos.x - Pos.x) * facing;
                    if (ahead <= 0f || ahead > b.reach || Mathf.Abs(foe.Pos.y - Pos.y) >= PushClearance || !foe.Rushes(this, Style.rushSpeed)) continue;
                    StartMove(shove);
                    Vector2 at = SeenWeapon(0.6f);
                    if (!OwnsTrait("brace", at, new Vector2(facing, 0f), 1f)) Vfx.I?.Dust(Pos, 0.9f, -facing);
                    return true;
                }
            }
            return false;
        }

        // =====================================================================================
        //  BLOWS
        // =====================================================================================
        /// <summary>
        /// Before a blow lands, for <see cref="StyleShapeHit"/>: a spent charge makes it stronger and may throw the foe up, a catch and a hook set where the foe goes.
        /// Returns the factor on its damage. <see cref="HitInfo.w"/> may leave as a copy; the attacker puts the move's own window back once the foe has taken the blow.
        /// </summary>
        float StyleHooksShape(IHittable t, HitWindow w, ref HitInfo info)
        {
            _spending = null;
            _catching = false;
            _hooking = -1;
            if (t is not Fighter foe || move == null) return 1f;
            var s = Style;
            float dmg = 1f;
            if (_charge > 0 && s.chargeSpends != null)
                foreach (var c in s.chargeSpends)
                {
                    if (c.moveId != move.id) continue;
                    _spending = c;
                    if (c.damage > 0f) dmg = c.damage;
                    if (c.launch != Vector2.zero)
                    {
                        info.w = w.Copy();
                        info.w.launch = true;
                        info.w.bounce = c.bounce && !foe._chargeBounced;
                        info.kb = new Vector2(c.launch.x * facing, c.launch.y);
                    }
                    break;
                }
            if (Names(s.catchMoves, move.id) && foe.IsFalling)
            {
                _catching = true;
                if (s.catchKb != Vector2.zero) info.kb = new Vector2(s.catchKb.x * facing, s.catchKb.y);
            }
            if (s.pulls != null)
                for (int i = 0; i < s.pulls.Length; i++)
                {
                    var p = s.pulls[i];
                    if (p.moveId != move.id) continue;
                    if (p.retreatingOnly && info.window < p.window && foe.Retreats(this))
                    {
                        // The edge meets him on the way out, before the hook does. It stops him where he is: knocked on, he would be out of reach of it, and reeling he no longer backs away.
                        (_fled, _fledAt) = (foe, ctx.Clock.Frame);
                        info.kb = new Vector2(facing * 0.01f, 0f);
                    }
                    if (p.window >= 0 && p.window != info.window) continue;
                    if (p.retreatingOnly && !foe.Retreats(this) && !(_fled == foe && ctx.Clock.Frame - _fledAt < 40)) continue;
                    _hooking = i;
                    info.kb = new Vector2(facing * 0.01f, 0f);      // held, not knocked away; its sign still tells a guard which way the blow came
                    break;
                }
            return dmg;
        }

        /// <summary>After a blow of his weapon's or his body's resolved, for <see cref="StyleAfterHit"/>.</summary>
        void StyleHooksAfter(IHittable t, in HitInfo info, HitResult res)
        {
            var spent = _spending;
            bool caught = _catching;
            int hook = _hooking;
            _spending = null;
            _catching = false;
            _hooking = -1;
            if (res != HitResult.Hit) return;
            var s = Style;
            var foe = t as Fighter;
            bool clean = foe == null || !foe._absorbedHit;
            Vector2 on = new(facing, 0f);

            if (spent is { } c)
            {
                _charge--;
                if (foe != null && clean && c.bounce) foe._chargeBounced = true;
                if (!OwnsTrait("spend", info.contact, on, 1f)) Vfx.I?.Glint(info.contact, fxCore);
            }
            else if (Names(s.chargeMoves, info.moveId) && _charge < s.chargeMax)
            {
                _charge++;
                if (!OwnsTrait("charge", info.contact, on, _charge / (float)s.chargeMax)) Vfx.I?.Glint(SeenWeapon(0.6f), fxCore);
            }

            if (s.placeMarks != null)
                foreach (var mark in s.placeMarks)
                {
                    if (mark.moveId != info.moveId) continue;
                    _place = info.contact;          // there is only ever one: a new one takes the place of the old
                    _placeLeft = s.placeFrames;
                    if (!OwnsTrait("place", _place, on, 1f)) Vfx.I?.Glint(_place, fxCore);
                    break;
                }

            if (!clean) return;
            if (caught)
            {
                _caughtEntry = _stateEntries;
                if (!OwnsTrait("catch", info.contact, on, 1f)) Vfx.I?.Glint(info.contact, fxCore);
            }
            if (Names(s.airStrikeAfter, info.moveId)) _airStrikes = 1;
            if (hook >= 0 && foe != null)
            {
                var p = s.pulls[hook];
                _pulled = foe;
                _pullLeft = Mathf.Max(1, p.frames);
                // a heavy foe comes less far, as it is knocked less far
                _pullStep = p.metres * Mathf.Min(1f, ReferenceMass / foe.rb.mass * foe.KnockbackTaken) / _pullLeft;
                _pullStop = Mathf.Max(PushWidth, p.stopAt);
                if (!OwnsTrait("pull", info.contact, -on, 1f)) Vfx.I?.Dust(foe.Pos, 0.6f, -facing);
            }
        }

        /// <summary>A clean blow reached him: armour did not hold it, and no guard.</summary>
        void StyleHitTaken()
        {
            if (Style != null && _charge > 0) LoseCharge();
        }

        void LoseCharge()
        {
            _charge = 0;
            OwnsTrait("chargeLost", SeenWeapon(0.6f), new Vector2(-facing, 0f), 0f);
        }

        // =====================================================================================
        //  THE HOOK
        // =====================================================================================
        /// <summary>He moves away from <paramref name="other"/> of his own will: a back step, a dash or a run away, or an attack that carries him off.</summary>
        public bool Retreats(Fighter other)
        {
            if (other == null || state is not (FState.Walk or FState.Run or FState.Dash or FState.Skid or FState.Air or FState.Attack)) return false;
            return LogicVelocity.x * Mathf.Sign(Pos.x - other.Pos.x) > 0.4f;
        }

        /// <summary>One frame of the pull. It ends at the edge of the stage, at arm's length from him, and when the foe is out of his hands.</summary>
        void PullStep()
        {
            if (_pullLeft <= 0) return;
            _pullLeft--;
            if (_pulled == null || !_pulled.isActiveAndEnabled || !DrawIn(_pulled, _pullStep, _pullStop)) _pullLeft = 0;
            if (_pullLeft == 0) _pulled = null;
        }

        // =====================================================================================
        //  THE PLACE
        // =====================================================================================
        /// <summary>
        /// A press in the direction of one of the style's answers, while the place his blow left is still open: that answer instead of the move the button
        /// has, and the place is used up. True when it started.
        /// </summary>
        bool TryPlaceAnswer(int fwd, int dy)
        {
            var s = Style;
            if (_placeLeft <= 0 || s?.placeAnswers == null || dy != 0 || !Grounded || _buffer == Btn.None) return false;
            if (s.placeReach > 0f && Mathf.Abs(_place.x - Pos.x) > s.placeReach) return false;
            foreach (var a in s.placeAnswers)
            {
                if ((a.button == Btn.None ? Btn.S : a.button) != _buffer || a.forward != System.Math.Sign(fwd)) continue;
                var m = Armed(a.move);
                if (m == null || m.meterCost > meter) continue;
                ConsumeBuffer();
                _placeLeft = 0;
                FaceTargetForAttack();
                StartMove(m);
                (_answer, _answerMove, _answerAt, _answerEntry, _stepping) = (a, m, _place, _stateEntries, false);      // a finisher that takes the move's place ends it on the next step
                return true;
            }
            return false;
        }

        /// <summary>One frame of an answer: his step into the place, and the cut that opens there.</summary>
        void AnswerStep()
        {
            if (_answerMove == null) return;
            if (state != FState.Attack || move != _answerMove || _stateEntries != _answerEntry) { _answerMove = null; return; }
            if (_moveTicks == 0) return;                    // it starts this frame
            var a = _answer;
            if (a.stepTo > a.stepFrom)
            {
                if (Passed(a.stepFrom)) (_stepFromX, _stepToX) = (Pos.x, StepEnd(a.stepStop));
                if (moveFrame >= a.stepFrom && _movePrev < a.stepTo)
                {
                    _stepping = true;
                    float u = Mathf.Clamp01((_moveTime - a.stepFrom) / (a.stepTo - a.stepFrom));
                    rb.linearVelocity = new Vector2((Mathf.Lerp(_stepFromX, _stepToX, u) - Pos.x) / Time.fixedDeltaTime, rb.linearVelocity.y);
                }
                else if (_stepping)
                {
                    _stepping = false;
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);       // he stops there and does not coast on
                }
            }
            if (a.cut != null && Passed(a.cutFrame)) CutPlace(_answerAt, a.cut, move.id + ".place");
        }

        /// <summary>Where the step into the place ends: short of it by <paramref name="stop"/>, never behind him, past a foe that stands in the way or off the stage.</summary>
        float StepEnd(float stop)
        {
            float far = Mathf.Max(0f, (_answerAt.x - Pos.x) * facing - stop);
            if (ctx != null)
                foreach (var foe in ctx.Fighters)
                {
                    if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.PassesThrough || Mathf.Abs(foe.Pos.y - Pos.y) >= PushClearance) continue;
                    float ahead = (foe.Pos.x - Pos.x) * facing;
                    if (ahead > 0f) far = Mathf.Min(far, Mathf.Max(0f, ahead - PushDistance(this, foe)));
                }
            return Mathf.Clamp(Pos.x + facing * far, StageMin, StageMax);
        }

        static readonly List<IHittable> AtPlace = new();
        static readonly List<(Vector2 from, Vector2 to)> PlaceSample = new();

        /// <summary>
        /// A blow opens at a place in the world and strikes everybody there once, wherever he stands. It goes through a foe's defence as a thrown thing does (<see cref="ExternalHit"/>):
        /// it can be guarded and dodged, and a parry does not reel him.
        /// </summary>
        void CutPlace(Vector2 at, HitWindow w, string moveId)
        {
            if (!OwnsTrait("placeCut", at, new Vector2(facing, 0f), w.radius)) Vfx.I?.CrossedSteel(at, new Vector2(facing, 0.6f).normalized, fxMain, fxCore, 0.55f);
            if (PresentsCombat) GameFeel.Shake(w.shake);
            if (ctx == null) return;
            Hurtbox.Overlap(ctx.Physics, at, w.radius, BoxTmp);
            ExternalHit.OrderedTargets(ctx, BoxTmp, AtPlace);
            PlaceSample.Clear();
            PlaceSample.Add((at, at));
            var met = AtPlace.ToArray();        // a knock-out may start another blow
            foreach (var t in met)
            {
                if (!ExternalHit.CanTarget(this, t) || !ExternalHit.FindContact(ctx.Physics, t, PlaceSample, w.radius, out var zone, out var contact)) continue;
                ExternalHit.Deliver(this, t, new HitInfo
                {
                    attacker = this, w = w, dmg = StyleScale(DamageCalc.For(this, t, w.dmg, false, !w.fixedDamage), Style.damageMul), kb = new Vector2(w.kb.x * facing, w.kb.y),
                    posture = Style.postureMul != 1f ? Style.postureMul : 0f, zone = zone, contact = contact, moveId = moveId, window = -1, origin = HitOrigin.Projectile,
                    strikeVector = w.strikeVector,
                }, out _);
            }
        }
    }
}
