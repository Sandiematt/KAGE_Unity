using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Boss-move hooks (SAN-104, Garan): three things a move can ask for that no move needed before, each off unless the move sets it
    /// (<see cref="MoveDef.hazard"/>, <see cref="MoveDef.onContact"/>, <see cref="MoveDef.wallStagger"/>), so every other move plays as it did.
    /// <list type="bullet">
    /// <item>A <b>hazard</b> laid down on a frame of the move, in front of the fighter (Storm Fist's shock area, ADR-0007).</item>
    /// <item>An <b>on-contact follow-up</b>: once a hit window lands or is blocked, the follow-up plays in place (the charge skids to a stop).</item>
    /// <item>A <b>wall stagger</b>: root motion that runs the fighter into the wall it faces leaves it staggered (the charge, dodged, meets the wall).</item>
    /// </list>
    /// The clinch's grab window (<see cref="MoveDef.grabTo"/>) is in Fighter.Throw.cs.
    /// SAN-105 (Hisame) adds three more, each off unless a move sets it: a <b>vault</b> over the target (<see cref="MoveDef.vaultFrom"/>,
    /// Kocho), a <b>thrown projectile</b> (<see cref="MoveDef.projectile"/>, Smoke Bomb) and <b>move cues</b> (<see cref="MoveDef.cues"/>,
    /// her glint before the cut).
    /// SAN-106 (Shiden) adds the <b>brace</b> (<see cref="MoveDef.braceFrom"/>, the Braced Spear): a rush onto the held weapon sets off the answer.
    /// </summary>
    public partial class Fighter
    {
        MoveDef _contactOf;     // the move whose blow made contact this frame; its onContact plays next frame

        void SpawnMoveHazard(MoveDef m)
        {
            if (ctx == null) return;
            float x = Pos.x + facing * m.hazardAhead;
            if (m.hazardOnTarget && opponent != null) x = Mathf.Clamp(opponent.Pos.x, StageMin, StageMax);       // Skyfall's mark opens under Kage (SAN-107)
            Hazard.Spawn(ctx, this, m.hazard, new Vector2(x, HazardFloor(x, m.hazardOnTarget)), TelegraphNow(m.hazard, m.hazardFrame));
        }

        /// <summary>The fight frames from now to the move frame <paramref name="def"/> strikes on, laid on <paramref name="laid"/> (<see cref="HazardDef.withMove"/>); else its own telegraph.</summary>
        int TelegraphNow(HazardDef def, int laid)
        {
            if (!def.withMove || _moveRateNow <= 0f) return def.telegraphFrames;
            return Mathf.Max(0, Mathf.CeilToInt((laid + def.telegraphFrames - _moveTime) / _moveRateNow - 1e-3f));
        }

        /// <summary>The x a hazard of this fighter follows to: the current target's, inside the stage (SAN-107). False when there is no target.</summary>
        public bool TryHazardFollowX(out float x)
        {
            x = 0f;
            if (opponent == null) return false;
            x = Mathf.Clamp(opponent.Pos.x, StageMin, StageMax);
            return true;
        }

        /// <summary>Posture the move's own bar takes on a frame it passes (SAN-107: Redline's spent stance).</summary>
        void ApplySelfPosture(MoveDef m)
        {
            foreach (var p in m.selfPosture)
                if (Passed(p.frame)) AddPosture(PostureMax * p.fraction, null, m.id);
        }

        /// <summary>Queue a contact follow-up. A hit-only capture requires this move's own blow to land on its target.</summary>
        void NoteContact(IHittable target, in HitInfo info, HitResult res)
        {
            if (state != FState.Attack || move?.onContact == null) return;
            if (move.contactRequiresHit && (res != HitResult.Hit || !ReferenceEquals(target, opponent) ||
                info.origin != HitOrigin.Melee || info.moveId != move.id)) return;
            if (res is HitResult.Hit or HitResult.Blocked) _contactOf = move;
        }

        /// <summary>At the start of a move frame: the follow-up of a move whose blow made contact. True when it started.</summary>
        bool ContactFollowUp(MoveDef m)
        {
            if (_contactOf == null) return false;
            bool mine = ReferenceEquals(_contactOf, m);
            _contactOf = null;
            if (!mine) return false;
            StartMove(m.onContact);
            return true;
        }

        // ---- SAN-105 (Hisame): the vault, a thrown projectile, move cues ----
        float _vaultX0, _vaultY0, _vaultDest, _vaultY1;

        /// <summary>
        /// After root motion: a move with a vault (<see cref="MoveDef.vaultFrom"/>, Kocho) drives the body along its arc over the target.
        /// The destination is fixed on the vault's first frame from where the target stands then; each frame the body is given the
        /// velocity that reaches the arc's point at the move's time by the end of the physics step; on the last frame it lands, facing
        /// the target. True while it drives the body.
        /// </summary>
        bool VaultStep(MoveDef m)
        {
            if (m.vaultTo <= m.vaultFrom || moveFrame < m.vaultFrom || _movePrev >= m.vaultTo) return false;
            if (Passed(m.vaultFrom)) BeginVault(m);
            float u = Mathf.Clamp01((_moveTime - m.vaultFrom) / (m.vaultTo - m.vaultFrom));
            if (u >= 1f)
            {
                var at = new Vector2(_vaultDest, _vaultY1);
                rb.position = at;
                transform.position = new Vector3(at.x, at.y, transform.position.z);
                rb.linearVelocity = Vector2.zero;
                float to = opponent != null ? Mathf.Sign(opponent.Pos.x - at.x) : -facing;
                if (to != 0f) SetFacing(to, true);
                return true;
            }
            var want = new Vector2(Mathf.Lerp(_vaultX0, _vaultDest, KMath.Apply(Ease.InOutCubic, u)), _vaultY0 + Mathf.Sin(u * Mathf.PI) * m.vaultHeight);
            if (m.vaultOnto) want.y += (_vaultY1 - _vaultY0) * u * u;       // down to the floor below, faster and faster
            float dt = Time.fixedDeltaTime;
            var v = (want - rb.position) / dt;
            v.y -= Physics2D.gravity.y * rb.gravityScale * dt;      // the step adds gravity before it moves the body
            rb.linearVelocity = v;
            return true;
        }

        void BeginVault(MoveDef m)
        {
            _vaultX0 = Pos.x;
            _vaultY0 = _vaultY1 = Pos.y;
            _vaultDest = _vaultX0;
            var tgt = opponent;
            if (tgt == null) return;
            if (m.vaultOnto)
            {
                (_vaultDest, _vaultY1) = Landing(m, tgt);
                if (_ledge != null && _vaultY1 < _ledge.Top - OffFloor)     // through the ledge under him
                {
                    _dropping = _ledge;
                    _held[_ledge.Index] = false;
                    _ledge.Hold(body, false);
                    Grounded = false;
                }
                return;
            }
            float toward = Mathf.Sign(tgt.Pos.x - Pos.x);
            if (toward == 0f) toward = facing;
            float lo = StandMin + m.vaultMargin, hi = StandMax - m.vaultMargin;
            float dest = Mathf.Clamp(tgt.Pos.x + toward * m.vaultPast, lo, hi);
            // no room at his back (a wall): come down beside him, on her own side
            if (Mathf.Abs(dest - tgt.Pos.x) < m.vaultRoom) dest = Mathf.Clamp(tgt.Pos.x - toward * m.vaultPast, lo, hi);
            _vaultDest = dest;
        }

        /// <summary>
        /// Where a vault onto the target's floor comes down when it leaves now: x, and the height of the floor there. Beside a target who stands lower it stays on his ledge.
        /// </summary>
        (float x, float y) Landing(MoveDef m, Fighter tgt)
        {
            bool below = tgt.Floor < Floor - OffFloor;
            float lo = (below ? tgt.StandMin : StandMin) + m.vaultMargin, hi = (below ? tgt.StandMax : StandMax) - m.vaultMargin;
            float toward = Mathf.Sign(tgt.Pos.x - Pos.x);
            if (toward == 0f) toward = facing;
            float x = Mathf.Clamp(tgt.Pos.x + toward * m.vaultPast, lo, hi);
            if (Mathf.Abs(x - tgt.Pos.x) < m.vaultRoom) x = Mathf.Clamp(tgt.Pos.x - toward * m.vaultPast, lo, hi);
            return (x, ctx?.Floors == null ? Pos.y : FloorAt(x, Mathf.Min(Floor, tgt.Floor) + OffFloor));
        }

        /// <summary>He is in a vault that comes down on another floor.</summary>
        bool FallsOntoFloor => state == FState.Attack && move is { vaultOnto: true } && moveFrame >= move.vaultFrom && moveFrame <= move.vaultTo;

        /// <summary>The same for its shadow on the floor (SAN-350): it follows the target until he leaves the ground, and stays where he will come down from then on.</summary>
        internal Vector2 LandingOf(MoveDef m)
        {
            if (move == m && moveFrame >= m.vaultFrom) return new Vector2(_vaultDest, _vaultY1);
            if (opponent == null) return Pos;
            var (x, y) = Landing(m, opponent);
            return new Vector2(x, y);
        }

        /// <summary>Throws the move's projectile (Smoke Bomb): a speed in the def's band from the fighter's own "throw/" stream.</summary>
        void SpawnMoveProjectile(MoveDef m) => SpawnMoveProjectile(m.projectile, m.projectileFrom);

        void SpawnMoveProjectile(ProjectileDef d, Vector2 from)
        {
            if (ctx == null) return;
            float speed = d.speedMax > d.speed ? ctx.Random.Stream("throw/" + FighterId).Range(d.speed, d.speedMax) : d.speed;
            var at = new Vector2(Pos.x + facing * from.x, Pos.y + from.y);
            Projectile.Spawn(ctx, this, d, at, facing, speed);
        }

        /// <summary>Plays a move cue at the far hand (the fan, the blade), the fighter as its owner.</summary>
        void PlayMoveCue(string id, bool sound)
        {
            Vector2 at = rig != null ? rig.World(B.HandF, Vector2.zero) : Pos + Vector2.up;
            EffectCues.Play(id, at, new CueArgs { owner = this, muteSound = !sound, dir = new Vector2(facing, 0f), scale = 1f });
        }

        // ---- SAN-106 (Shiden): the brace ----
        /// <summary>
        /// A move with a brace (<see cref="MoveDef.braceFrom"/>, Shiden's Braced Spear): while the brace is held, a current target in front
        /// of the fighter, within the trigger distance and rushing in (<see cref="MoveDef.braceWhen"/>), sets off the answer at once (the
        /// thrust). True when it did.
        /// </summary>
        bool BraceStep(MoveDef m)
        {
            if (m.braceAnswer == null || m.braceTo < m.braceFrom || !Touches(m.braceFrom, m.braceTo)) return false;
            var t = opponent;
            if (t == null || t.state == FState.KO) return false;
            float dx = t.Pos.x - Pos.x;
            if (Mathf.Sign(dx) != facing || Mathf.Abs(dx) >= m.braceTrigger) return false;
            if (m.braceWhen != null && !m.braceWhen(this, t)) return false;
            StartMove(m.braceAnswer);
            return true;
        }

        /// <summary>After root motion: a move with a wall stagger that drove the fighter into the wall it faces staggers it. True when it did.</summary>
        bool RanIntoWall(MoveDef m, bool driven)
        {
            if (m.wallStagger <= 0 || !driven || WallSide != facing) return false;
            Stagger(m.wallStagger);
            GameFeel.Shake(0.4f);
            Vfx.I?.Dust(Pos + Vector2.right * facing * 0.3f, 1.4f, -facing);
            KageGame.I?.Hud?.Float(Pos + Vector2.up * 2.2f, "STAGGERED", new Color(0.79f, 0.64f, 0.36f), 0.9f);
            return true;
        }
    }
}
