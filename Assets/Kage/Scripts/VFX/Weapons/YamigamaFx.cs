using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamigama, the reaper chain (docs/weapon-vfx/yamigama.md): alpha-black crescents lit on their cutting edge, runes that run along the chain and
    /// home again, hooks that shut on the foe. Hook and reap are the two halves of one sign. Everything he does draws inwards. The shapes are in
    /// Vfx.Yamigama*.cs.
    /// </summary>
    public sealed class YamigamaFx : WeaponFx
    {
        public override string WeaponId => "yamigama";

        int _seed;
        Vfx.ReaperSign _sign;
        Vfx.ReaperContact _contact;
        Vfx.ReaperVeil _veil;
        float _veilHeld;                    // his own seconds the ink still streams for after the last frame that asked for it
        ulong _gathered;                    // the blows of this move whose shadows are on their way, a bit each
        float _was = -1f;                   // the move's time at the last picture
        int _strike;                        // the next strike of his finisher's clip

        int Seed => _seed = _seed % 997 + 1;
        float Rate => Mathf.Max(.4f, Kage.PlaybackRate);

        static bool Heavy(HitWindow w) => w.heavy || w.launch || w.knockdown;

        public override bool OwnStroke(MoveDef move)
        {
            foreach (var w in move.hits) if (w.sword) return true;
            return false;                   // his kicks and fists keep the shared ink
        }

        public override void Unequip()
        {
            if (_sign != null) _sign.gone = true;
            if (_veil != null) _veil.on = false;
            (_sign, _veil, _contact) = (null, null, null);
        }

        // =====================================================================================
        //  A MOVE
        // =====================================================================================
        public override void MoveStart(MoveDef move)
        {
            (_gathered, _was, _contact) = (0, -1f, null);
            if (move.id == YamigamaMoves.LassoId) V.ReaperLasso(Kage, move);
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) return;
            switch (s.move.id)
            {
                case YamigamaMoves.LassoId when s.index == 0:
                    return;                                         // the ring is turning already
                case YamigamaMoves.TetherId when s.index == 0:
                    float held = (YamigamaMoves.TetherTorn - YamigamaMoves.TetherBite) / Rate;
                    V.ReaperBite(new Vector2(s.tip.x, Kage.Pos.y + .01f), held, Seed);
                    V.ReaperCast(Kage, s.move, s.grip, s.tip, held - 6f, Seed);
                    return;
                case YamigamaMoves.TetherId when s.index == 1:
                    V.ReaperWheel(Kage, s.move, YamigamaMoves.TetherWheelEnd);
                    return;
                case YamigamaMoves.ShadowReapId:
                    bool tear = s.index > 0;
                    V.ReaperCross(Kage.Pos + new Vector2(s.facing * (tear ? 1f : .95f), tear ? 1.35f : 1.2f), tear ? 1.12f : .95f, tear);
                    return;
            }
            if (s.window.chainWhip) Cast(s.move, s.grip, s.tip, s.dir, s.heavy, Sweeps(s.move.id));
            else Cut(s.tip, s.dir, s.heavy, s.facing, s.window.to - s.window.from + 1);
        }

        /// <summary>The casts that swing the weight round him. The others throw it straight.</summary>
        static bool Sweeps(string id) => id is "chain.cyclone" or "chain.pull" or "chain.airReap";

        /// <summary>The sickle's crescent: on the circle its point runs round his shoulder, the beak a little ahead of the drawn point.</summary>
        void Cut(Vector2 tip, Vector2 dir, bool heavy, float facing, float live)
        {
            Vector2 F = Vfx.ChestOf(Kage);
            F.x = Mathf.Clamp(F.x, Kage.Pos.x - .22f, Kage.Pos.x + .22f);
            Vector2 arm = tip - F;
            float turn = Turn(arm, dir, facing), ahead = Mathf.Repeat(turn * (KMath.Ang(arm + StillToGo()) - KMath.Ang(arm)), 360f);
            // a blade that goes on a long way through its blow has its crescent waiting for it
            float a1 = KMath.Ang(arm) + turn * (14f + (ahead < 150f ? .6f * ahead : 0f));
            V.ReaperSwing(Kage, F, Mathf.Clamp(arm.magnitude, .74f, 1.3f) * 1.04f, a1 - turn * (heavy ? 158f : 122f), a1, Mathf.Clamp(live / Rate, 3f, 6f), heavy ? .31f : .24f, heavy ? 20f : 15f);
        }

        /// <summary>How far the drawn point still travels in the strike on show, from the picture this frame brings to the strike's last.</summary>
        Vector2 StillToGo()
        {
            if (Kage.Sprites == null || Kage.move == null) return Vector2.zero;
            var (clip, now) = Finishers.IsFinisher(Kage.move.id) ? (Kage.Sprites.Clip, Kage.Sprites.Exposure) : Kage.Sprites.Shows(Kage.move);
            if (clip?.strikes == null) return Vector2.zero;
            int strike = -1;
            foreach (int s in clip.strikes) if (now >= s && s > strike) strike = s;
            if (strike < 0 || now > strike + 2f) return Vector2.zero;
            float[] from = clip.images[clip.At(now)].Blade_Tip, to = clip.images[clip.At(Mathf.Min(strike + 1.9f, clip.frameCount - .01f))].Blade_Tip;
            if (from is not { Length: >= 2 } || to is not { Length: >= 2 }) return Vector2.zero;
            return SpriteFighterView.Anchor(clip, to, Vector2.zero, Facing, Kage.Sprites.Scale) - SpriteFighterView.Anchor(clip, from, Vector2.zero, Facing, Kage.Sprites.Scale);
        }

        void Cast(MoveDef move, Vector2 grip, Vector2 tip, Vector2 dir, bool heavy, bool sweeps)
        {
            V.ReaperCast(Kage, move, grip, tip, heavy ? 6f : 4f, Seed);
            Vector2 chain = tip - grip;
            if (!sweeps || chain.sqrMagnitude < .6f * .6f) return;
            float turn = Turn(chain, dir, Kage.facing), a1 = KMath.Ang(chain) + turn * 26f;
            V.ReaperSwing(Kage, grip, chain.magnitude * 1.02f, a1 - turn * (heavy ? 144f : 96f), a1, 5f, heavy ? .15f : .11f, heavy ? 18f : 14f);
        }

        static float Turn(Vector2 arm, Vector2 dir, float facing)
        {
            float cross = arm.x * dir.y - arm.y * dir.x;
            return Mathf.Abs(cross) < .05f * arm.magnitude ? -Mathf.Sign(facing) : Mathf.Sign(cross);
        }

        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (!info.w.sword)
            {
                V.ReaperHit(at, dir, strong ? .4f : .28f, 0, Facing, Seed);
                return true;
            }
            bool heavy = Heavy(info.w) || info.crit, cross = Kage.move != null && Kage.move.id == YamigamaMoves.ShadowReapId && !Heavy(info.w);
            float size = heavy ? .7f : strong ? .58f : .42f;
            _contact = V.ReaperHit(at, dir, size + (info.crit ? .08f : 0f), cross ? 0 : heavy ? 3 : 2, Facing, Seed);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            V.ReaperGuarded(at, dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(Facing, 0f), Facing, Seed);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            V.ReaperParry(at, toward, perfect, Seed);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "hook":
                    if (_sign != null) _sign.gone = true;
                    var foe = Hooked(at);
                    _sign = foe != null ? V.ReaperMark(foe, Kage.Style != null ? Kage.Style.hookFrames : 90f) : null;
                    return true;
                case "reap":
                    if (_sign != null) _sign.gone = true;
                    _sign = null;
                    if (_contact != null) _contact.quiet = true;            // the whole sign takes the hit's place
                    V.ReaperClose(at, dir.sqrMagnitude > 1e-6f ? dir : new Vector2(-Facing, 0f), Seed);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The foe the mark has just taken hold of: the hooked one nearest to the blow.</summary>
        Fighter Hooked(Vector2 at)
        {
            Fighter best = Kage.opponent != null && Kage.opponent.Hooked ? Kage.opponent : null;
            if (Kage.ctx == null) return best;
            float near = best != null ? Mathf.Abs(best.Pos.x - at.x) : float.MaxValue;
            foreach (var f in Kage.ctx.Fighters)
            {
                if (f == null || f == Kage || !f.Hooked) continue;
                float d = Mathf.Abs(f.Pos.x - at.x);
                if (d < near) (best, near) = (f, d);
            }
            return best;
        }

        // =====================================================================================
        //  FOOTWORK
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded) { Stream(dir); return true; }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind != FxKind.AfterImage) return false;
            Stream(Facing);                                         // the hook lunge goes as his dash does
            return true;
        }

        void Stream(float dir)
        {
            if (_veil == null || !_veil.on) _veil = V.ReaperDash(Kage, dir >= 0f ? 1f : -1f);
            _veilHeld = .06f;
        }

        public override void Step(Vector2 at, float weight)
        {
            if (weight >= .5f) V.InkPool(new Vector2(at.x, at.y + .01f), .12f + .26f * weight, 17f / 60f);
        }

        // =====================================================================================
        //  THE FINISHER
        // =====================================================================================
        public override bool OwnFinisherStroke(string finisherId) => finisherId == SpriteClips.FinisherChainExecution;
        public override bool SwingsExecutions => true;

        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            if (finisherId != SpriteClips.FinisherChainExecution) return false;
            if (last) V.RequiemClose(at, Facing);
            else V.ReaperHit(at, dir, .74f, 3, Facing, Seed);
            return true;
        }

        /// <summary>The finisher has no swings of its own: each strike of its clip draws one, from the pictures.</summary>
        void FinisherStrokes()
        {
            var clip = Kage.Sprites?.Clip;
            if (clip == null || clip.id != SpriteClips.FinisherChainExecution || Kage.move == null) { _strike = 0; return; }
            float now = Kage.Sprites.Exposure;
            if (now < 1f) _strike = 0;
            for (; _strike < clip.strikes.Length && now >= clip.strikes[_strike]; _strike++)
            {
                if (now > clip.strikes[_strike] + 2f) continue;     // it was passed over long ago
                Vector2 grip = Weapon(0f), tip = Weapon(1f);
                int slot = clip.Slot(now);
                Vector2 before = tip;
                for (int back = 1; back <= 4 && (tip - before).sqrMagnitude < .04f; back++)
                {
                    var image = clip.images[clip.drawings[Mathf.Max(0, slot - back)]];
                    before = SpriteFighterView.Anchor(clip, image.Blade_Tip, Kage.Sprites.Stands, Kage.Sprites.Facing, Kage.Sprites.Scale);
                }
                Vector2 dir = (tip - before).sqrMagnitude > 1e-6f ? (tip - before).normalized : new Vector2(Facing, -.3f).normalized;
                if ((tip - grip).sqrMagnitude > .85f * .85f) Cast(Kage.move, grip, tip, dir, true, true);
                else Cut(tip, dir, true, Facing, 5f);
            }
        }

        // =====================================================================================
        //  EACH PICTURE
        // =====================================================================================
        public override void Tick(float dt, float real)
        {
            if (_veil != null && (_veilHeld -= dt) <= 0f) { _veil.on = false; _veil = null; }
            if (_sign != null)
            {
                _sign.left -= dt * 60f;
                if (_sign.on == null || !_sign.on.isActiveAndEnabled || !_sign.on.Hooked) { _sign.gone = true; _sign = null; }
            }
            FinisherStrokes();
            var move = Kage.move;
            if (Kage.state != FState.Attack || move == null) { _was = -1f; return; }
            float now = Kage.MoveTime;
            if (now < _was) _was = -1f;
            if (move.id == YamigamaMoves.ShadowReapId) ShadowStep(now);
            else if (move.id != YamigamaMoves.TetherId) Gather(move, now);
            _was = now;
        }

        bool Passed(float frame, float now) => _was < frame && now >= frame;

        /// <summary>A moment before a heavy blow the shadows run into the weapon.</summary>
        void Gather(MoveDef move, float now)
        {
            for (int i = 0; i < move.hits.Count && i < 64; i++)
            {
                var w = move.hits[i];
                float to = w.from - now;
                if (!w.sword || !Heavy(w) || to > 12f || to < 4f || (_gathered & 1UL << i) != 0) continue;
                _gathered |= 1UL << i;
                var kage = Kage;
                V.ReaperGather(() => kage.SeenWeapon(1f), to / Rate, .62f, Seed);
            }
        }

        /// <summary>He goes down into one pool and stands up out of another.</summary>
        void ShadowStep(float now)
        {
            if (Passed(YamigamaMoves.StepSink, now)) V.InkPool(Deck(Kage.Pos), .72f, 22f / 60f / Rate);
            if (Passed(YamigamaMoves.StepTell, now)) V.InkPool(Deck(YamigamaMoves.StepTo(Kage)), .78f, (YamigamaMoves.StepRise + 14 - YamigamaMoves.StepTell) / 60f / Rate);
            if (Passed(YamigamaMoves.StepGone - 2, now)) V.ReaperSink(Kage);
            if (Passed(YamigamaMoves.StepRise, now)) V.ReaperRise(Kage, 10f / Rate);
        }

        static Vector2 Deck(Vector2 at) => new(at.x, at.y + .01f);
    }
}
