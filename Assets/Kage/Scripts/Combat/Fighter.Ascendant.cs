using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant's hooks (Raikon's three-phase fight, docs/raikon-ascendant-vfx.md). Each one is off unless a move, an ability or a
    /// phase asks for it, so every other fighter plays as before:
    /// <list type="bullet">
    /// <item><b>Extra hazards and backward throws</b> (<see cref="MoveDef.extraHazards"/>, <see cref="MoveDef.ThrowBack"/>): Heavens' Verdict's three bolts,
    /// Blink Flurry's delayed slashes, Final Overload's twin waves.</item>
    /// <item><b>The pull</b> (<see cref="MoveDef.pullFrom"/>): the target is drawn along the floor towards the fighter. It is a nudge of its
    /// position each frame, so walking or dashing away still beats it.</item>
    /// <item><b>A forced move</b> (<see cref="QueueForcedMove"/>): a move that starts on the fighter's next frame from any state that can act,
    /// hit-stun included (a boss phase's entry move, an escape). It waits while the fighter is in the air, launched, down or thrown.</item>
    /// <item><b>An escape</b> (<see cref="AbilityDef.escapeAfterHits"/>): an ability the fighter itself starts once it has taken that many blows in a row
    /// (<see cref="HitsTakenInARow"/>), out of the hit-stun or through its armour (Afterimage Feint).</item>
    /// <item><b>Light-attack tracking</b> (<see cref="LightAttacksWithin"/>): how many light attacks this fighter started lately, the trigger of Iron
    /// Guard Counter.</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        MoveDef _forced;
        readonly int[] _lightStarts = new int[8];      // clock frames of the last light attacks this fighter started (a ring)
        int _lightNext;

        /// <summary>The move <see cref="QueueForcedMove"/> is holding for the next frame it can start; null when none.</summary>
        public MoveDef ForcedMove => _forced;

        /// <summary>Starts <paramref name="m"/> on the fighter's next frame that it can act, whatever it is doing then (see the class notes).</summary>
        public void QueueForcedMove(MoveDef m) => _forced = m;

        /// <summary>Drops a queued forced move (a new round).</summary>
        public void ClearForcedMove() => _forced = null;

        /// <summary>A new round: no forced move, no run of blows taken, no light attacks remembered.</summary>
        void ResetAscendantHooks()
        {
            _forced = null;
            HitsTakenInARow = 0;
            _lastTakenFrame = -9999;
            System.Array.Clear(_lightStarts, 0, _lightStarts.Length);
            _lightNext = 0;
            if (_vanished && rig != null) rig.SetVisible(true);
            _vanished = false;
        }

        /// <summary>At the top of a frame: starts the queued forced move when the fighter can take it. True when it started.</summary>
        bool TryForcedMove()
        {
            if (_forced == null) return false;
            switch (state)
            {
                case FState.KO: case FState.Thrown: case FState.Launched: case FState.Down: case FState.Ultimate: case FState.Intro: case FState.Victory: case FState.Air: case FState.Climb:
                    return false;
            }
            if (_victim != null) ReleaseVictim(false);
            var m = _forced;
            _forced = null;
            _stun = 0;
            StartMove(m);
            return true;
        }

        // ---------------------------------------------------------------- the expansion's frame actions (MoveDef.Step)
        /// <summary>The stage's left and right walls for this fighter, metres.</summary>
        public float StageLeft => StageMin;
        public float StageRight => StageMax;

        // The floor mark belongs to this caster and stays fixed if the target moves during the tell.
        internal float MarkedBlinkX { get; set; }

        /// <summary>True while the move holds the fighter out of sight (<see cref="MoveDef.vanishFrom"/>): the eye trail and the aura go with it.</summary>
        public bool Vanished => rig != null && _vanished;
        bool _vanished;
        bool Vanishing => state == FState.Attack && move != null && move.Vanished(moveFrame) && !Kneeling;

        /// <summary>
        /// Shows the fighter again as soon as its move no longer holds it out of sight. The pose output asks each frame it draws (Fighter.StoryPose.cs),
        /// because <see cref="AscendantTick"/> does not run once it is knocked out: it would lie, and kneel in its after-scene, unseen.
        /// </summary>
        void Reappear()
        {
            if (!_vanished || Vanishing) return;
            _vanished = false;
            rig.SetVisible(true);
        }

        /// <summary>
        /// Puts the fighter at <paramref name="at"/> at once (a blink: Arc Anchor's arrival at the blade, Tempest Cage's chord ends, Zenith Guillotine's
        /// drop point), x inside the stage, its velocity cleared, and turned to face <paramref name="faceX"/> unless that is NaN.
        /// </summary>
        public void Warp(Vector2 at, float faceX = float.NaN)
        {
            at.x = Mathf.Clamp(at.x, StageMin, StageMax);
            rb.position = at;
            transform.position = new Vector3(at.x, at.y, transform.position.z);
            rb.linearVelocity = Vector2.zero;
            if (!float.IsNaN(faceX))
            {
                float to = Mathf.Sign(faceX - at.x);
                if (to != 0f) SetFacing(to, true);
            }
        }

        /// <summary>Lays <paramref name="def"/> on the floor at <paramref name="x"/> (inside the stage), owned by this fighter.</summary>
        public Hazard LayHazard(HazardDef def, float x)
        {
            if (ctx == null || def == null) return null;
            return Hazard.Spawn(ctx, this, def, new Vector2(Mathf.Clamp(x, StageMin, StageMax), HazardFloor(Mathf.Clamp(x, StageMin, StageMax), false)));
        }

        /// <summary>
        /// Once a frame: a fighter with no weapon style (Raikon) shows its blade sheathed on a move's sheathed frames (the style's own step does it for the
        /// rest), and it hides on a move's vanished frames and shows again as soon as they are over, whatever ended the move (<see cref="Reappear"/>).
        /// Hiding reaches a sprite fighter's drawing (<see cref="FighterRig.Tint"/>). Sheathing only moves the parts of the rig: his clips draw the sword
        /// in his hand, in the scabbard or gone.
        /// </summary>
        void AscendantTick()
        {
            if (rig == null) return;
            bool attacking = state == FState.Attack && move != null;
            if (Style == null)
            {
                bool sheathed = attacking && move.Sheathed(moveFrame);
                // Sheathe Cross keeps both hands on the grip. Arc Anchor throws the entire sword.
                rig.SetSheathed(sheathed, sheathed && (move == RaikonAscendant.SheatheCross ||
                    move == RaikonAscendant.SheatheCrossStorm));
            }
            Reappear();
            if (_vanished || !Vanishing) return;
            _vanished = true;
            rig.SetVisible(false);
        }

        // ---------------------------------------------------------------- hazards, throws, the pull
        void SpawnMoveHazard(HazardDef def, int laid, float ahead, bool onTarget)
        {
            if (ctx == null || def == null) return;
            float x = Mathf.Clamp(Pos.x + facing * ahead, StageMin, StageMax);
            if (onTarget && opponent != null) x = Mathf.Clamp(opponent.Pos.x, StageMin, StageMax);
            Hazard.Spawn(ctx, this, def, new Vector2(x, HazardFloor(x, onTarget)), TelegraphNow(def, laid));
        }

        void SpawnMoveProjectile(ProjectileDef d, Vector2 from, bool back)
        {
            if (!back) { SpawnMoveProjectile(d, from); return; }
            if (ctx == null) return;
            float speed = d.speedMax > d.speed ? ctx.Random.Stream("throw/" + FighterId).Range(d.speed, d.speedMax) : d.speed;
            var at = new Vector2(Pos.x - facing * from.x, Pos.y + from.y);
            Projectile.Spawn(ctx, this, d, at, -facing, speed);
        }

        static readonly HitWindow PullProbe = new() { level = HitLevel.Unblockable };

        /// <summary>The nearest a pulled target is drawn to the fighter, metres.</summary>
        public const float PullStopDistance = 0.9f;

        /// <summary>One frame of the pull: the target slides <paramref name="speed"/> m/s towards the fighter, inside the stage.</summary>
        void PullTarget(float speed)
        {
            if (speed > 0f) DrawIn(opponent, speed * Time.fixedDeltaTime, PullStopDistance);
        }

        /// <summary><paramref name="t"/> slides <paramref name="most"/> metres towards him, no nearer than <paramref name="stop"/>, inside the stage. False when it can't be drawn, or is there.</summary>
        bool DrawIn(Fighter t, float most, float stop)
        {
            if (t == null || t.rb == null) return false;
            if (t.state is FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Intro or FState.Victory || !t.HittableBy(PullProbe)) return false;
            float dx = Pos.x - t.Pos.x;
            if (Mathf.Abs(dx) <= stop) return false;
            float step = Mathf.Min(most, Mathf.Abs(dx) - stop);
            float x = Mathf.Clamp(t.rb.position.x + Mathf.Sign(dx) * step, StageMin, StageMax);
            t.rb.position = new Vector2(x, t.rb.position.y);
            return true;
        }

        // ---------------------------------------------------------------- the escape
        /// <summary>
        /// Blows that landed on this fighter in a row, each within <see cref="ComboGapFrames"/> of the last (guarded, parried and countered blows don't
        /// count). Counted on the victim, not read from the attacker's combo counter: armour (Raikon's) takes light blows without a flinch, and the
        /// attacker's counter is reset whenever its victim is not in hit-stun.
        /// </summary>
        public int HitsTakenInARow { get; private set; }

        /// <summary>The longest gap between two blows of one run, in clock frames (0.75 s).</summary>
        public const int ComboGapFrames = 45;
        int _lastTakenFrame = -9999;

        void NoteHitTaken()
        {
            int now = ctx != null ? ctx.Clock.Frame : _lastTakenFrame + 1;
            HitsTakenInARow = now - _lastTakenFrame <= ComboGapFrames ? HitsTakenInARow + 1 : 1;
            _lastTakenFrame = now;
        }

        /// <summary>
        /// After a blow landed (in hit-stun, or through armour): an enabled, ready ability with <see cref="AbilityDef.escapeAfterHits"/> is queued as a
        /// forced move once <see cref="HitsTakenInARow"/> reaches that many. A player-driven fighter never escapes on its own; a launched or downed one waits.
        /// </summary>
        void TryEscapeAbility(in HitInfo hit)
        {
            if (isPlayer || _forced != null || state is FState.Launched or FState.Down or FState.Thrown or FState.KO) return;
            if (state == FState.Attack && AIInputSource.Of(this)?.MakesRoomWith(this, move, moveFrame) == true) return;       // his shove is his way out already (Akari's slip used to drop it)
            var ids = AbilityIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || a.escapeAfterHits <= 0 || HitsTakenInARow < a.escapeAfterHits || !AbilityReady(i + 1)) continue;
                if (a.escapeIf != null && !a.escapeIf(this, hit)) continue;
                var m = Armed(AbilityMove(ids[i]));
                if (m == null) continue;
                if (a.cooldownFrames > 0 && ctx != null) _abilityReady[a.id] = ctx.Clock.Frame + Mathf.RoundToInt(a.cooldownFrames * AbilityCooldownMul);
                _forced = m;
                HitsTakenInARow = 0;
                MarkAbilitySeen(a.id);
                return;
            }
        }

        // ---------------------------------------------------------------- light attacks
        /// <summary>A light attack: a move with hit windows, none of them heavy or unblockable, and not a throw.</summary>
        public static bool IsLightAttack(MoveDef m)
        {
            if (m == null || m.isThrow || m.hits.Count == 0) return false;
            foreach (var w in m.hits) if (w.heavy || w.level == HitLevel.Unblockable) return false;
            return true;
        }

        void NoteMoveStart(MoveDef m)
        {
            if (ctx == null || !IsLightAttack(m)) return;
            _lightStarts[_lightNext] = ctx.Clock.Frame + 1;        // +1 so an empty slot (0) never counts
            _lightNext = (_lightNext + 1) % _lightStarts.Length;
        }

        /// <summary>How many light attacks this fighter started in the last <paramref name="frames"/> clock frames.</summary>
        public int LightAttacksWithin(int frames)
        {
            if (ctx == null) return 0;
            int now = ctx.Clock.Frame + 1, n = 0;
            foreach (var at in _lightStarts) if (at > 0 && now - at <= frames) n++;
            return n;
        }
    }
}
