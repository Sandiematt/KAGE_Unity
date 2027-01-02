using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The horizontal limits of the view (SAN-89), set by a stretch session.</summary>
    public interface ICameraBounds
    {
        float CameraLeft { get; }
        float CameraRight { get; }
    }

    /// <summary>
    /// Fighting-game camera: frames both fighters (zooms out with distance), keeps the floor low
    /// in frame, clamps to the stage, and adds trauma shake, zoom punch and parallax layers.
    /// Runs on unscaled time so it stays smooth through hit-stop and slow motion.
    /// <para>It frames either <see cref="targets"/> (the duel) or, after <see cref="Frame"/>, a group fight (SAN-83): the
    /// focus fighter (Kage) and the foes engaged on him (<see cref="EngagementManager"/>), each frame, zooming out up to
    /// <see cref="groupMaxSize"/>. Waiting foes are not framed. The override fields win over both, and a rage art takes them with <see cref="Take"/>.</para>
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public readonly List<Transform> targets = new();
        public float minSize = 2.25f, maxSize = 3.6f, stageHalf = 9.4f;
        public Vector2 overrideCenter; public float overrideSize; public bool useOverride;
        /// <summary>The widest framing in a group fight (SAN-83): two engaged foes on either side of Kage need more room than a duel.</summary>
        public float groupMaxSize = 4.2f;
        /// <summary>How far ahead of Kage (metres, in his facing) the camera looks while he has nobody to fight: the road (SAN-89).</summary>
        public float lookAhead;
        /// <summary>
        /// How much further back the camera stands than every framing of the game asks for (the owner, 2026-12-29: "a little bit back, so that I can feel a difference but not too much"). The one
        /// number for it: the duel, a group fight, the road, the story scenes, the rage arts, the loadout and the results all go through <see cref="Back"/>.
        /// </summary>
        public const float PullBack = 1.12f;

        /// <summary>
        /// A framing seen from further back. The floor stays at its height in the picture, so nothing of what was in view leaves it. An override set by hand is not touched: it is shown as it is.
        /// </summary>
        public static (Vector2 center, float size) Back(Vector2 center, float size)
        {
            center.y += (PullBack - 1f) * size * Mathf.Clamp(center.y / size, -1f, 1f);
            return (center, size * PullBack);
        }
        float _size = 2.3f;
        float _look;
        float _low;             // the lowest floor in the picture: 0 but in an arena with ledges (SAN-315)
        bool _arena;

        // ---- a rage art's camera (RageArts/Fighter.RageArt.cs) ----
        object _taker;
        float _pace = 1f, _wasSize, _takenSize;
        bool _wasUsed;
        Vector2 _wasCenter, _takenCenter;

        /// <summary>
        /// The override, held by <paramref name="by"/> until <see cref="Give"/>: call it again to aim somewhere else. <paramref name="pace"/> times the
        /// speed of the follow. Seen from as far back as everything else (<see cref="Back"/>).
        /// </summary>
        internal void Take(object by, Vector2 center, float size, float pace)
        {
            if (_taker == null) (_wasUsed, _wasCenter, _wasSize) = (useOverride, overrideCenter, overrideSize);
            (center, size) = Back(center, size);
            _taker = by;
            useOverride = true;
            overrideCenter = _takenCenter = center;
            overrideSize = _takenSize = size;
            _pace = Mathf.Max(.1f, pace);
        }

        /// <summary>Lets the override go. One that a story scene has aimed since is left to it.</summary>
        internal void Give(object by)
        {
            if (!ReferenceEquals(_taker, by)) return;
            _taker = null;
            _pace = 1f;
            if (!useOverride || overrideCenter != _takenCenter || overrideSize != _takenSize) return;
            (useOverride, overrideCenter, overrideSize) = (_wasUsed, _wasCenter, _wasSize);
        }
        // ---- held wide: something in the fight is too big for the usual framing (Takashi's Susanoo) ----
        object _giant;
        float _giantLeft, _giantRight, _giantTop, _wide;
        /// <summary>Seconds it takes to go out to it, and to come home again.</summary>
        const float GoesWide = 1.15f, ComesHome = 1.5f;
        /// <summary>The share of the picture under the floor, and over what it has to show: the top of it belongs to the bars.</summary>
        const float UnderFloor = .13f, OverGiant = .11f;

        /// <summary>
        /// From now on every framing of the fight has all of this in it, beside the fighters: from <paramref name="left"/> to <paramref name="right"/> and up to <paramref name="top"/>, in the world. Ask again on every
        /// frame with where it is now, until <see cref="LetGo"/>. It goes out and comes home in an even move of its own, over a second each way, however suddenly it is asked. An override is shown as it is: a story
        /// scene or a rage art frames for itself. One holder at a time, the last who asked.
        /// </summary>
        public void Contain(object by, float left, float right, float top) => (_giant, _giantLeft, _giantRight, _giantTop) = (by, left, right, top);

        /// <summary>Whoever held it wide lets it come home. Somebody who no longer holds it changes nothing.</summary>
        public void LetGo(object by)
        {
            if (ReferenceEquals(_giant, by)) _giant = null;
        }

        /// <summary>How far it has gone out to what it was asked to hold: 0 the usual framing, 1 all of it is in the picture.</summary>
        public float Wide => KMath.Smooth01(_wide);

        void GoWide(float dt) => _wide = Mathf.MoveTowards(_wide, _giant != null ? 1f : 0f, dt / (_giant != null ? GoesWide : ComesHome));

        void Hold(ref Vector2 center, ref float size)
        {
            if (_giant is Object held && held == null) _giant = null;      // its holder was destroyed
            if (_wide <= 0f) return;
            float aspect = Mathf.Max(.5f, cam.aspect), all = Mathf.Max(size, Mathf.Max((_giantTop - _low) / (2f * (1f - UnderFloor - OverGiant)), (_giantRight - _giantLeft) / (2f * aspect))), half = all * aspect;
            // the two of them stay as near the middle as the giant lets them, and where it stands over the end of the stage the picture goes as far past it as it does
            var ends = Limits;
            ends = new Vector2(Mathf.Min(ends.x, _giantLeft), Mathf.Max(ends.y, _giantRight));
            float x = _giantRight - _giantLeft >= 2f * half ? (_giantLeft + _giantRight) * .5f : Within(ends, Mathf.Clamp(center.x, _giantRight - half, _giantLeft + half), half), k = Wide;
            center = Vector2.Lerp(center, new Vector2(x, _low + all * (1f - 2f * UnderFloor)), k);
            size = Mathf.Lerp(size, all, k);
        }

        Vector2 _pos = new(0f, 1.4f);
        Fighter _crossing;
        MoveDef _crossingMove;
        int _crossingEnd;
        Fighter _attackFocus;
        float _attackHeight, _attackWidth;

        // Requested each frame by attacks that can outrun the normal hip follow.
        internal void FrameAttack(Fighter attacker, float height, float width)
        {
            _attackFocus = attacker;
            _attackHeight = height;
            _attackWidth = width;
        }

        // Hold the target near centre while an attacker repeatedly changes sides.
        // The normal duel camera resumes on the first frame of an interruption.
        internal void FrameCrossing(Fighter attacker, int through)
        {
            _crossing = attacker;
            _crossingMove = attacker.move;
            _crossingEnd = through;
        }

        struct Layer { public Transform t; public float factor; public float baseX; public float baseY; public float yFactor; }
        readonly List<Layer> _layers = new();

        public void AddParallax(Transform t, float factor, float yFactor = 0f)
        {
            _layers.Add(new Layer { t = t, factor = factor, baseX = t.position.x, baseY = t.position.y, yFactor = yFactor });
        }

        /// <summary>The parallax factors a layer was registered with (SAN-138 tests); false for a transform that isn't a layer.</summary>
        public bool TryGetParallax(Transform t, out float factor, out float yFactor)
        {
            foreach (var l in _layers)
                if (l.t == t) { factor = l.factor; yFactor = l.yFactor; return true; }
            factor = yFactor = 0f;
            return false;
        }

        public void Snap()
        {
            if (_focus != null) _look = _focus.facing * lookAhead;
            _wide = _giant != null ? 1f : 0f;
            Compute(out var c, out var s);
            _pos = c; _size = s;
            Apply();
        }

        void Compute(out Vector2 center, out float size)
        {
            if (_taker is Object gone && gone == null) Give(_taker);        // whoever held it was destroyed
            _low = 0f;
            _arena = false;
            if (useOverride) { center = overrideCenter; size = overrideSize; return; }
            Framing(out center, out size);
            Hold(ref center, ref size);
        }

        void Framing(out Vector2 center, out float size)
        {
            if (_fight?.Floors != null && _bounds is StretchSession { GateClosed: true } road)
            {
                var arena = road.Data.Encounters[road.EncounterNumber - 1].Arena;
                if (arena is { Empty: false })
                {
                    _arena = true;
                    FrameArena(road, arena, out center, out size);
                    return;
                }
            }
            float minX = float.MaxValue, maxX = float.MinValue, maxY = 0f;
            int n = 0;
            void Include(Transform t)
            {
                if (t == null || !t.gameObject.activeInHierarchy) return;
                Vector3 p = t.position;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y);
                n++;
            }
            bool group = _focus != null && _fight != null;
            if (group)
            {
                Include(Hips(_focus));
                foreach (var e in _fight.Engagement.Engaged) if (e.opponent == _focus) Include(Hips(e));
            }
            else foreach (var t in targets) Include(t);
            if (n == 0) { (center, size) = Back(new Vector2(0f, 1.4f), minSize); return; }
            float spread = maxX - minX;
            float aspect = Mathf.Max(0.5f, cam.aspect);
            size = Mathf.Clamp((spread + 2.8f) / (2f * aspect), minSize, group ? Mathf.Max(maxSize, groupMaxSize) : maxSize);
            if (group && _fight.Floors != null)
            {
                // an arena with ledges: from a little under the lowest of them to over the head of the highest
                _low = LowestFloor();
                size = Mathf.Max(size, Mathf.Min((maxY - _low + 1.7f) * 0.5f, Mathf.Max(maxSize, groupMaxSize)));
            }
            float cx = (minX + maxX) * 0.5f;
            if (group && n == 1) cx += _look;          // nobody to fight: look down the road
            float cy = size * 0.64f + Mathf.Max(0f, maxY - _low - 1.6f) * 0.35f;        // over the floor
            if (_crossing != null && _crossing.IsAttacking && _crossing.move == _crossingMove &&
                _crossing.moveFrame <= _crossingEnd && _crossing.opponent != null)
            {
                size = Mathf.Max(size, 2.68f);
                float room = Mathf.Max(0f, size * aspect - 1.24f - spread * .5f);
                cx = Mathf.MoveTowards(cx, _crossing.opponent.Pos.x, room);
                cy = Mathf.Max(cy, 1.86f);
            }
            else { _crossing = null; _crossingMove = null; }
            (center, size) = Back(new Vector2(cx, cy), size);
            center.y += _low;
            center.x = ClampX(cx, size * aspect);
        }

        // Keep the road and the highest deck in view even between waves. A tell starts 2.3 m above
        // the feet and rises another .45. Leave the top 17% for the HUD and 10% below the road.
        void FrameArena(StretchSession road, Rules.StretchArena arena, out Vector2 center, out float size)
        {
            float high = 0f;
            foreach (var l in arena.Ledges) high = Mathf.Max(high, (float)l.Top + 2.85f);
            // A leap above the top deck can widen the view, but changing floors or targets doesn't.
            foreach (var f in _fight.Fighters)
                if (f != null && f.isActiveAndEnabled && f.state != FState.KO) high = Mathf.Max(high, f.Pos.y + 2.2f);
            float width = (road.CameraRight - road.CameraLeft) * PullBack;
            size = Mathf.Max(minSize * PullBack, .5f * Mathf.Max(width / cam.aspect, high / .73f));
            center = new Vector2((road.CameraLeft + road.CameraRight) * .5f, size * .8f);
        }

        /// <summary>The lowest floor that Kage or a foe engaged on him has under him, and somewhat below it, so that whoever stands on a ledge sees where it ends.</summary>
        float LowestFloor()
        {
            float low = _focus.Floor;
            foreach (var e in _fight.Engagement.Engaged) if (e.opponent == _focus) low = Mathf.Min(low, e.Floor);
            return Mathf.Max(0f, low - 0.8f);
        }

        // ---- bounds (SAN-89) ----
        ICameraBounds _bounds;

        /// <summary>The camera's horizontal limits: a road's level, or the arena of a locked encounter (<see cref="StretchSession"/>). Null goes back to the stage's ±<see cref="stageHalf"/>.</summary>
        public void SetBounds(ICameraBounds bounds) => _bounds = bounds;

        /// <summary>Left and right limit of what the camera shows, in world x.</summary>
        public Vector2 Limits => _bounds != null ? new Vector2(_bounds.CameraLeft, _bounds.CameraRight) : new Vector2(-stageHalf, stageHalf);

        /// <summary>
        /// Keeps a view centred on <paramref name="cx"/>, <paramref name="half"/> wide each side, inside <see cref="Limits"/>; when the
        /// limits are narrower than the view it is centred on them.
        /// </summary>
        public float ClampX(float cx, float half) => Within(Limits, cx, half);

        static float Within(Vector2 l, float cx, float half)
        {
            if (l.y - l.x <= 2f * half) return (l.x + l.y) * 0.5f;
            return Mathf.Clamp(cx, l.x + half, l.y - half);
        }

        // ---- group fights (SAN-83) ----
        FightContext _fight;
        Fighter _focus;

        /// <summary>Frames a group fight: <paramref name="focus"/> and the foes engaged on it. Null, null goes back to <see cref="targets"/>.</summary>
        public void Frame(FightContext fight, Fighter focus) { _fight = fight; _focus = focus; }

        static Transform Hips(Fighter f) => f != null && f.rig != null ? f.rig.Bone(B.Hips) : null;

        /// <summary>The focus fighter of a group fight (<see cref="Frame"/>), or null.</summary>
        public Fighter Focus => _focus;

        void LateUpdate()
        {
            if (cam == null) return;
            Follow(Time.unscaledDeltaTime);
        }

        /// <summary>One step of the follow: eases position and size towards the framing over <paramref name="dt"/> seconds.</summary>
        public void Follow(float dt)
        {
            if (_focus != null && lookAhead > 0f) _look = KMath.Damp(_look, _focus.facing * lookAhead, 1.6f, dt);
            GoWide(dt);
            Compute(out var c, out var s);
            var actor = _attackFocus;
            _attackFocus = null;
            bool track = actor != null && !useOverride && actor.rig != null;
            if (track)
            {
                // Ease out in anticipation of the vault or dash, keeping the floor visible.
                s = Mathf.Max(s, Mathf.Max(_attackHeight * .5f, _attackWidth / (2f * cam.aspect)));
                c.y = Mathf.Max(c.y, _low + s - .55f);
                if (_attackWidth > 0f) c.x = ClampX(c.x, s * cam.aspect);
            }
            // Pull out during the gate's 21-frame warning. Its release uses the usual softer follow.
            // It opens for a giant's raised blade as quickly as the blade goes up, and closes again at its usual pace.
            bool opens = _giant != null && _wide >= 1f && s > _size;
            _pos = KMath.Damp(_pos, c, (_arena ? 14f : opens ? 8f : 6f) * _pace, dt);
            _size = KMath.Damp(_size, s, (_arena ? 14f : opens ? 8f : 4f) * _pace, dt);
            if (track && !actor.Vanished) KeepAttackInView(actor);
            Apply();
        }

        void KeepAttackInView(Fighter actor)
        {
            var rig = actor.rig;
            Vector2 head = rig.Bone(B.Head).position;
            Vector2 tip = rig.World(B.Sword, actor.BladeTipLocal);
            Vector2 cap = rig.World(B.Sword, actor.BladeBaseLocal.normalized * -.5f);
            Vector2 hip = rig.Bone(B.Hips).position;
            float high = Mathf.Max(head.y + .72f, Mathf.Max(tip.y, cap.y) + .18f);
            float left = Mathf.Min(Mathf.Min(hip.x - .96f, head.x - .66f), Mathf.Min(tip.x, cap.x) - .32f);
            float right = Mathf.Max(Mathf.Max(hip.x + .96f, head.x + .66f), Mathf.Max(tip.x, cap.x) + .32f);
            if (actor.opponent != null)
            {
                left = Mathf.Min(left, actor.opponent.Pos.x - .65f);
                right = Mathf.Max(right, actor.opponent.Pos.x + .65f);
            }
            float zoom = 1f - GameFeel.punch * .6f;
            float half = Mathf.Max(_size * zoom, Mathf.Max((high - _low + .35f) * .5f, (right - left) / (2f * cam.aspect)));
            _size = half / zoom;
            _pos.y = Mathf.Clamp(_pos.y, high - half, _low + half - .35f);
            float width = half * cam.aspect;
            _pos.x = ClampX(Mathf.Clamp(_pos.x, right - width, left + width), width);
        }

        void Apply()
        {
            float tr = GameFeel.trauma * GameFeel.trauma * GameFeel.shakeScale;      // the player's Screen Shake setting
            float t = Time.unscaledTime * 22f;
            Vector2 shake = new Vector2(Mathf.PerlinNoise(t, 1.3f) - 0.5f, Mathf.PerlinNoise(4.1f, t) - 0.5f) * 2f * tr * 0.32f;
            shake += GameFeel.kick * GameFeel.shakeScale;
            float rot = (Mathf.PerlinNoise(t * 0.7f, 9.2f) - 0.5f) * 2f * tr * 2.2f;
            float size = _size * (1f - GameFeel.punch * 0.6f);
            cam.orthographicSize = size;
            transform.SetPositionAndRotation(new Vector3(_pos.x + shake.x, _pos.y + shake.y, -10f), Quaternion.Euler(0f, 0f, rot));
            foreach (var l in _layers)
            {
                if (l.t == null) continue;
                var p = l.t.position;
                p.x = l.baseX + _pos.x * l.factor;
                p.y = l.baseY + (_pos.y - 1.4f) * l.yFactor;
                l.t.position = p;
            }
        }
    }
}
