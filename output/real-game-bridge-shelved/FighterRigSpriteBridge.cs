using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Draws a <see cref="Fighter"/> with a sprite set in place of his <see cref="FighterRig"/>'s own parts. It only reads:
    /// the fighter's state picks the clip and the move's clock picks the drawing. Everything that decides the fight stays
    /// on the hidden skeleton: hit points, hurt circles, the push body and the parry's contact. So the character keeps his
    /// CharacterDef, his AI, his boss phases and his moves.
    /// </summary>
    [DefaultExecutionOrder(200)]        // after the fighter has posed the rig and its hit shake
    [RequireComponent(typeof(SpriteFighterView))]
    public sealed class FighterRigSpriteBridge : MonoBehaviour
    {
        /// <summary>Metres per sprite unit for Kage: 1.9 m on the rig, 2.98 units on his sheets.</summary>
        public const float Metres = 1.9f / 2.98f;

        Fighter _f;
        SpriteFighterView _view;
        MaterialPropertyBlock _block;
        FState _was;
        float _clock, _fall, _step, _lastX, _lunge;
        // How far a live blow may pull the picture to where it really lands, and how fast it eases back, metres.
        const float MaxLunge = .45f, LungeBack = 1.6f;
        bool _fallen;

        public SpriteFighterView View => _view;
        public string Clip { get; private set; }
        public float Exposure { get; private set; }

        /// <summary>World size of a sprite unit on a fighter: his sheets drawn at his body scale.</summary>
        public static float ScaleOf(SpriteFighterSet set, float bodyScale) => Metres * bodyScale * SpriteClips.KageSize / set.Size;

        /// <summary>Gives a fighter his sprites when his character has a set. Headless fights have no pictures, so they are left alone.</summary>
        public static FighterRigSpriteBridge TryAttach(Fighter f)
        {
            if (!f.PresentsCombat) return null;
            var set = SpriteRoster.Get(f.CharacterId);
            if (set == null) return null;
            var root = new GameObject("Sprites", typeof(SpriteFighterView));
            root.layer = f.gameObject.layer;
            root.transform.SetParent(f.transform, false);
            var picture = new GameObject("Body", typeof(SpriteRenderer));
            picture.layer = root.layer;
            picture.transform.SetParent(root.transform, false);
            var view = root.GetComponent<SpriteFighterView>();
            view.set = set;
            view.body = picture.GetComponent<SpriteRenderer>();
            view.body.sharedMaterial = MeshKit.Alpha;
            float scale = ScaleOf(set, f.Character.bodyScale) / f.transform.lossyScale.y;
            picture.transform.localScale = new Vector3(scale, scale, 1);
            var bridge = root.AddComponent<FighterRigSpriteBridge>();
            bridge._f = f;
            bridge._view = view;
            bridge._lastX = f.transform.position.x;
            f.rig.DrawAs(view.body);
            bridge.Draw(0);
            return bridge;
        }

        void LateUpdate()
        {
            if (_f != null && _f.rig != null) Draw(Time.deltaTime * _f.WorldTimeScale);
        }

        void Draw(float dt)
        {
            var state = _f.state;
            bool falling = state is FState.Launched or FState.Down or FState.KO;
            if (state != _was) { _was = state; _clock = 0; }
            _clock += dt;
            // One fall from the launch to the floor, however many states it passes through.
            _fall = falling ? _fallen ? _fall + dt : 0 : 0;
            _fallen = falling;
            Vector2 at = _f.transform.position;
            float moved = (at.x - _lastX) * _f.facing;
            _lastX = at.x;

            var set = _view.set;
            var (clip, exposure) = Pick(set, moved);
            Clip = clip.id;
            Exposure = exposure;
            if (state == FState.KO && _f.FallBody(B.Hips) is Rigidbody2D hips) at = new Vector2(hips.position.x, 0);
            _lunge = Lunge(clip, exposure, at, _view.body.transform.lossyScale.y, dt);
            _view.Show(clip, exposure, at + _f.rig.PaintOffset + new Vector2(_lunge * _f.facing, 0), _f.rig.facing);

            var body = _view.body;
            var (colour, flash, alpha) = _f.rig.Tint;
            body.enabled = alpha > 0;
            body.sortingOrder = _f.rig.baseOrder;
            _block ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(_block);
            _block.SetVector(MeshKit.PropColor, new Vector4(1, 1, 1, alpha));
            _block.SetColor(MeshKit.PropFlashColor, colour);
            _block.SetFloat(MeshKit.PropFlash, flash);
            body.SetPropertyBlock(_block);
        }

        /// <summary>
        /// The skeleton decides what a blow reaches, and its arms aren't the drawing's. While the blow is live the
        /// picture steps in (or back) until the drawn hammer or boot ends where the skeleton's does.
        /// </summary>
        float Lunge(SpriteClip clip, float exposure, Vector2 at, float scale, float dt)
        {
            var move = _f.state == FState.Attack ? _f.move : null;
            if (move != null && move.hits.Count > 0 && SpriteClips.IsAttack(clip.id) && clip.Live((int)exposure))
            {
                float tip = move.hits[0].points[0] switch
                {
                    HitPoint.Blade => _f.rig.World(B.Sword, _f.BladeTipLocal).x,
                    HitPoint.FootN => _f.rig.World(B.FootN, _f.def.footTipLocal).x,
                    _ => float.NaN
                };
                float drawn = SpriteFighterView.Anchor(clip, clip.images[clip.At(exposure)].contact, at, _f.facing, scale).x;
                float gap = (tip - drawn) * _f.facing;
                // Only ever outward along the blow: the skeleton's swing may still be behind him as the window opens.
                if (!float.IsNaN(gap)) return Mathf.Max(_lunge, Mathf.Clamp(gap, -MaxLunge, MaxLunge));
            }
            return Mathf.MoveTowards(_lunge, 0, LungeBack * dt);
        }

        (SpriteClip, float) Pick(SpriteFighterSet set, float moved)
        {
            SpriteClip Of(string id) => set.Clips[id];
            (SpriteClip, float) Loop(string id) { var c = Of(id); return (c, _clock * c.fps % c.frameCount); }
            (SpriteClip, float) Once(string id, float seconds) { var c = Of(id); return (c, Mathf.Min(seconds * c.fps, c.frameCount - .01f)); }
            // Steps follow the ground he covers, forwards or backwards, so a planted boot stays put.
            (SpriteClip, float) Steps(string id)
            {
                var c = Of(id);
                _step = Mathf.Repeat(_step + moved / (c.stride * _view.body.transform.lossyScale.y) * c.frameCount, c.frameCount);
                return (c, _step);
            }
            switch (_f.state)
            {
                case FState.Attack when _f.move != null: return Move(set, _f.move, Steps, Once);
                case FState.Walk: return Steps(SpriteClips.Walk);
                case FState.Run or FState.Dash or FState.Skid: return Steps(SpriteClips.Run);
                case FState.Blockstun: return (Of(SpriteClips.Block), Of(SpriteClips.Block).frameCount - .01f);
                case FState.Hitstun or FState.Thrown: return Once(SpriteClips.HitRecoil, _clock);
                case FState.Launched or FState.Down or FState.KO: return Once(SpriteClips.Death, _fall);
                default: return _f.GuardUp ? Once(SpriteClips.Block, _clock) : Loop(SpriteClips.Idle);
            }
        }

        (SpriteClip, float) Move(SpriteFighterSet set, MoveDef move, System.Func<string, (SpriteClip, float)> steps,
            System.Func<string, float, (SpriteClip, float)> once)
        {
            float time = _f.MoveTime;
            if (move == _f.moves?.getUp || move == _f.moves?.getUpFront)
            {
                var fall = set.Clips[SpriteClips.Death];
                return (fall, (1 - Mathf.Clamp01(time / move.total)) * (fall.frameCount - .01f));
            }
            var clip = set.ForMove(move.id) ?? SpriteTiming.Closest(move, set.Clips.Values);
            if (clip == null) return move.counterFrom >= 0 ? once(SpriteClips.Block, _clock) : steps(SpriteClips.Run);
            if (!SpriteClips.IsAttack(clip.id)) return once(clip.id, _clock);
            return (clip, SpriteTiming.Attack(move, clip, time));
        }
    }
}
