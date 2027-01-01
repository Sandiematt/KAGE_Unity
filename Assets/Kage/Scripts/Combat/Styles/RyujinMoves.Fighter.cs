using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The foe in the air and Ryūjin's fork (<see cref="RyujinMoves.fork"/>, <see cref="RyujinMoves.claim"/>). That the blow has caught somebody is the style's to say (<see cref="WeaponStyle.catchMoves"/>,
    /// <see cref="WeaponStyle.catchAnyAir"/>). Here he is drawn onto the horns before it lands, held between them, up on the catch and down before the thrust, and the impale begins by itself.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>How far ahead of him and how far over his deck the fork finds somebody to draw in, metres; where it draws him to; and how fast at most, metres a second.</summary>
        const float SkyFar = 2.8f, SkyHigh = 3.6f, SkyAhead = 1.05f, SkyUp = 1.2f, SkySpeed = 8f;

        Fighter _onHorns;
        int _onHornsSince;

        /// <summary>Off the ground in a jump, a leap, a dash or a launch, on the way up or down.</summary>
        public bool InTheAir => !Grounded && state is FState.Air or FState.Attack or FState.Launched or FState.Dash;

        /// <summary>The last blow landed with the outer end of the weapon. Known while the blow is being shown (Fighter.HitDetection.cs).</summary>
        internal bool OnPoints => _styleCall == StyleCall.Tip;

        /// <summary>Somebody the fork would draw in if it went up now: the horns say so (RyujinFx).</summary>
        internal bool SkyPrey
        {
            get
            {
                if (ctx == null || !Grounded) return false;
                var all = ctx.Fighters;
                for (int i = 0; i < all.Count; i++) if (ForkReaches(all[i], out _)) return true;
                return false;
            }
        }

        bool ForkReaches(Fighter foe, out float give)
        {
            give = 0f;
            if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.health <= 0f || !foe.InTheAir || foe.JuggleFull && foe.state == FState.Launched) return false;
            if (foe.state is FState.Attack && foe.move != null && foe.MoveInvulnerable()) return false;
            float ahead = (foe.Pos.x - Pos.x) * facing, over = foe.Pos.y - Floor;
            if (ahead < -0.4f || ahead > SkyFar || over < 0f || over > SkyHigh) return false;
            give = Mathf.Min(1f, ReferenceMass / foe.rb.mass * foe.KnockbackTaken);          // a heavy one comes more slowly, and one who cannot be moved not at all
            return give > 0.05f;
        }

        /// <summary>One frame before the fork lands, <paramref name="left"/> frames before it: whoever is in the air before him is drawn to where the horns will be.</summary>
        internal void DrawToHorns(int left)
        {
            if (ctx == null) return;
            var to = new Vector2(Mathf.Clamp(Pos.x + facing * SkyAhead, StageMin, StageMax), Floor + SkyUp);
            var all = ctx.Fighters;
            for (int i = 0; i < all.Count; i++)
                if (ForkReaches(all[i], out float give))
                    all[i].rb.linearVelocity = Vector2.ClampMagnitude((to - all[i].rb.position) * (60f / Mathf.Max(1, left)), SkySpeed * give);
        }

        /// <summary>
        /// One frame of holding him, from the catch until the thrust goes in. <paramref name="catching"/>: the fork itself, which takes whom it has caught. It lets go of whoever is out of the launch.
        /// </summary>
        internal void HoldOnHorns(bool catching)
        {
            if (catching)
            {
                var had = _onHorns;
                _onHorns = CaughtFalling ? CaughtBy(move) : null;
                if (_onHorns != null && _onHorns != had) _onHornsSince = moveFrame;
            }
            var foe = _onHorns;
            if (foe == null || !foe.isActiveAndEnabled || foe.state != FState.Launched || foe.health <= 0f) { _onHorns = null; return; }
            Vector2 horns = rig.World(B.Sword, Vector2.Lerp(def.bladeBaseLocal, StaticBladeTip, RyujinMoves.HornsMiddle));
            float s = Mathf.Abs(foe.transform.lossyScale.y);
            if (!catching)
            {
                // the shaft is drawn back out of him, and he is swung down and out before it, to where the thrust goes through
                float t = Mathf.Clamp01((moveFrame + 1) / 6f);
                horns = Vector2.Lerp(horns, new Vector2(Pos.x + facing * RyujinMoves.ClaimAhead, Floor + RyujinMoves.ClaimHeight), t);
            }
            // his hips to the middle of the fork. He never touches the deck in it: that would end his fall
            var to = new Vector2(Mathf.Clamp(horns.x, StageMin, StageMax), Mathf.Max(horns.y - foe.def.pivot[(int)B.Hips].y * s, foe.Floor + 0.12f));
            float most = RyujinMoves.HornsSpeed * Mathf.Min(1f, ReferenceMass / foe.rb.mass * foe.KnockbackTaken);      // a heavy one comes along more slowly
            foe.rb.linearVelocity = Vector2.ClampMagnitude((to - foe.rb.position) / Time.fixedDeltaTime, most);
        }

        /// <summary>
        /// He has somebody on the horns: straight on into the impale, by itself after <see cref="RyujinMoves.Holds"/> frames, sooner when a blow is pressed. Whoever wants something else has a dash
        /// (<see cref="RecoveryCancel"/>).
        /// </summary>
        internal void ClaimCaught(MoveDef claim)
        {
            if (_onHorns == null) return;
            bool pressed = _buffer is Btn.S or Btn.P or Btn.K;
            if (moveFrame - _onHornsSince < (pressed ? RyujinMoves.HoldsPressed : RyujinMoves.Holds) || Armed(claim) is not { } m) return;
            if (pressed) ConsumeBuffer();
            StartMove(m);
        }

        Fighter CaughtBy(MoveDef fork)
        {
            foreach (var (w, t) in _hitLog)
                if (fork.hits.Contains(w) && t is Fighter foe && foe.state == FState.Launched && !foe._absorbedHit) return foe;
            return null;
        }
    }
}
