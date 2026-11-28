using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Survivor's fire (SAN-136): a ring of stones, crossed logs and a flickering flame with drifting embers and a warm pool of light on
    /// the ground, beside the log he sits on. <see cref="PutOut"/> is the "kicks dirt over the fire" staging: the flame and its light sink away
    /// over <see cref="DieSeconds"/>, a puff of smoke rises and the logs are left dark under dirt. Cosmetic only: no collider, no gameplay.
    /// <see cref="Tick"/> advances it (Update calls it; tests and edit-mode renders call it directly). Flicker comes from a fixed seed, never
    /// the fight's random streams.
    /// </summary>
    public sealed class Campfire : StageProp
    {
        public enum FireState { Burning, Dying, Out }

        /// <summary>The story prop id and its states (SAN-141): a scene's cue "fire" → "out" puts it out.</summary>
        public const string PropId = "fire", Lit = "lit", OutState = "out";

        public override string Id => PropId;
        public override string State => Fire == FireState.Burning ? Lit : OutState;

        /// <summary>Who keeps this fire (the Survivor): putting it out has him sweep a foot over it, kicking the dirt in.</summary>
        public StoryActor Tender;

        public override void SetState(string state, bool instant)
        {
            if (state != OutState) return;
            if (instant) { SetOut(); return; }
            if (Tender != null && Tender.gameObject.activeInHierarchy) { Tender.Play(ActorPose.Kick); Tender.Play(ActorPose.Stand); }
            PutOut();
        }

        /// <summary>Seconds from <see cref="PutOut"/> to the last ember.</summary>
        public const float DieSeconds = 0.9f;

        /// <summary>Draw order: behind the actors (<see cref="StoryActor.SortOrder"/>) and the fighters, in front of the backdrop.</summary>
        public const int SortOrder = 700;

        public FireState Fire { get; private set; } = FireState.Burning;
        /// <summary>How strongly the fire burns, 1 lit to 0 out.</summary>
        public float Strength { get; private set; } = 1f;
        /// <summary>The embers in the air now (they stop rising once the fire is out).</summary>
        public int EmberCount => _embers.Count;
        /// <summary>The smoke puffs in the air now.</summary>
        public int SmokeCount => _smoke.Count;

        Transform _flameOuter, _flameInner, _flameCore, _glow, _dirt, _seat;
        MeshRenderer _outerR, _innerR, _coreR, _glowR, _dirtR;
        readonly List<(Transform t, MeshRenderer r, Vector2 v, float life, float age)> _embers = new(), _smoke = new();
        float _time, _emberClock, _dieT;
        uint _seed = 0x5EED_F1E5u;

        static readonly Color Stone = KMath.Hex("#3E4349"), StoneLit = KMath.Hex("#5C5A55"), Log = KMath.Hex("#3B2A1E"), LogLit = KMath.Hex("#5E412A"),
            LogBurnt = KMath.Hex("#17120F"), FlameOuter = KMath.Hex("#C8442A"), FlameInner = KMath.Hex("#F08A35"), FlameCore = KMath.Hex("#FFE2A0"),
            Glow = KMath.Hex("#E0782E"), Ember = KMath.Hex("#FFB357"), Smoke = KMath.Hex("#5C5F66"), Dirt = KMath.Hex("#2A241E");

        /// <summary>Builds a lit fire at <paramref name="x"/> on the ground at <paramref name="groundY"/>, with the log seat <paramref name="seatOffset"/> metres to its side.</summary>
        public static Campfire Build(Transform parent, float x, float groundY, float seatOffset = 0.9f)
        {
            var go = new GameObject("Campfire");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            var f = go.AddComponent<Campfire>();
            f.Draw(seatOffset);
            f.Tick(1f / 60f);
            return f;
        }

        /// <summary>The x of the middle of the seat log (world): <see cref="SurvivorPoses.SitX"/> places him on it.</summary>
        public float SeatX => _seat != null ? _seat.position.x : transform.position.x;

        /// <summary>Where the top of the seat log is (world): the Survivor's hips go just above it when he sits.</summary>
        public Vector2 SeatTop => _seat != null ? (Vector2)_seat.position + new Vector2(0f, SurvivorPoses.SeatHeight) : (Vector2)transform.position;

        void Draw(float seatOffset)
        {
            // the light pool on the ground, under everything
            _glow = Node("Glow");
            _glowR = MeshKit.MakeRenderer("GlowMesh", _glow, MeshKit.Disc(Vector2.zero, 1f, Glow.WithA(0.38f), Glow.WithA(0f), 32, 1.6f, 0.32f), MeshKit.Additive, SortOrder - 2);
            _glow.localPosition = new Vector3(0f, 0.02f, 0f);

            // the seat: a log on its side
            _seat = Node("Seat");
            _seat.localPosition = new Vector3(seatOffset, 0f, 0f);
            float h = SurvivorPoses.SeatHeight, w = 0.62f;
            MeshKit.MakeRenderer("SeatLog", _seat, MeshKit.Poly(new[] { new Vector2(-w / 2, 0f), new Vector2(w / 2, 0f), new Vector2(w / 2 + 0.03f, h * 0.5f), new Vector2(w / 2, h), new Vector2(-w / 2, h), new Vector2(-w / 2 - 0.03f, h * 0.5f) }, Log), MeshKit.Alpha, SortOrder);
            MeshKit.MakeRenderer("SeatTop", _seat, MeshKit.Poly(new[] { new Vector2(-w / 2, h - 0.03f), new Vector2(w / 2, h - 0.03f), new Vector2(w / 2, h), new Vector2(-w / 2, h) }, LogLit), MeshKit.Alpha, SortOrder + 1);
            MeshKit.MakeRenderer("SeatRing", _seat, MeshKit.Disc(new Vector2(-w / 2 - 0.005f, h * 0.5f), h * 0.5f, LogLit, Log, 16, 0.45f, 1f), MeshKit.Alpha, SortOrder + 1);

            // stones round the pit
            for (int i = 0; i < 7; i++)
            {
                float sx = Mathf.Lerp(-0.34f, 0.34f, i / 6f), r = 0.07f + 0.02f * Hash(i);
                MeshKit.MakeRenderer("Stone" + i, transform, MeshKit.Disc(new Vector2(sx, r * 0.7f), r, StoneLit, Stone, 12, 1.2f, 0.8f), MeshKit.Alpha, SortOrder + 3);
            }

            // two crossed logs
            Bar("LogA", new Vector2(-0.26f, 0.06f), new Vector2(0.2f, 0.2f), 0.07f, Log, SortOrder + 2);
            Bar("LogB", new Vector2(0.26f, 0.06f), new Vector2(-0.2f, 0.2f), 0.07f, LogLit, SortOrder + 2);

            // the flame: three nested tongues
            _flameOuter = Node("FlameOuter");
            _outerR = MeshKit.MakeRenderer("Mesh", _flameOuter, MeshKit.Poly(Tongue(0.2f, 0.62f), FlameOuter), MeshKit.Alpha, SortOrder + 4);
            _flameInner = Node("FlameInner");
            _innerR = MeshKit.MakeRenderer("Mesh", _flameInner, MeshKit.Poly(Tongue(0.13f, 0.44f), FlameInner), MeshKit.Alpha, SortOrder + 5);
            _flameCore = Node("FlameCore");
            _coreR = MeshKit.MakeRenderer("Mesh", _flameCore, MeshKit.Poly(Tongue(0.07f, 0.24f), FlameCore), MeshKit.Additive, SortOrder + 6);
            foreach (var t in new[] { _flameOuter, _flameInner, _flameCore }) t.localPosition = new Vector3(0f, 0.12f, 0f);

            // the dirt kicked over it, shown once it is out
            _dirt = Node("Dirt");
            _dirtR = MeshKit.MakeRenderer("Mesh", _dirt, MeshKit.Poly(new[] { new Vector2(-0.3f, 0.04f), new Vector2(-0.16f, 0.16f), new Vector2(0.02f, 0.2f), new Vector2(0.2f, 0.15f), new Vector2(0.32f, 0.04f) }, Dirt), MeshKit.Alpha, SortOrder + 3);
            _dirt.gameObject.SetActive(false);
        }

        /// <summary>Puts the fire out (the kicked dirt): it dies over <see cref="DieSeconds"/> with a puff of smoke. Nothing happens if it is already going out.</summary>
        public void PutOut()
        {
            if (Fire != FireState.Burning) return;
            Fire = FireState.Dying;
            _dieT = 0f;
            _dirt.gameObject.SetActive(true);
            for (int i = 0; i < 5; i++) Spawn(_smoke, "Smoke", new Vector2(-0.16f + 0.08f * i, 0.18f), new Vector2(0.05f * (Rand() - 0.5f), 0.35f + 0.2f * Rand()), 1.6f, true);
        }

        /// <summary>Snaps to the out state with no smoke (staging that skips to its end).</summary>
        public void SetOut()
        {
            Fire = FireState.Out;
            Strength = 0f;
            _dirt.gameObject.SetActive(true);
            Clear(_embers);
            Clear(_smoke);
            Paint();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _time += dt;
            if (Fire == FireState.Dying)
            {
                _dieT += dt;
                Strength = Mathf.Clamp01(1f - _dieT / DieSeconds);
                if (Strength <= 0f) Fire = FireState.Out;
            }

            // embers rise while it burns
            if (Fire == FireState.Burning)
            {
                _emberClock += dt;
                while (_emberClock > 0.16f)
                {
                    _emberClock -= 0.16f;
                    Spawn(_embers, "Ember", new Vector2(0.18f * (Rand() - 0.5f), 0.3f), new Vector2(0.14f * (Rand() - 0.5f), 0.45f + 0.35f * Rand()), 0.9f + 0.6f * Rand(), false);
                }
            }
            Step(_embers, dt, 0.6f);
            Step(_smoke, dt, 0.4f);
            Paint();
        }

        void Paint()
        {
            float s = Strength;
            // flicker: two slow sines and a hash step, never the fight's random
            float fl = 0.88f + 0.08f * Mathf.Sin(_time * 11.3f) + 0.05f * Mathf.Sin(_time * 23.7f + 1.3f);
            SetFlame(_flameOuter, _outerR, s * fl, s * 0.95f, Mathf.Sin(_time * 7.1f) * 4f);
            SetFlame(_flameInner, _innerR, s * (fl + 0.04f), s, Mathf.Sin(_time * 9.4f + 0.7f) * 5f);
            SetFlame(_flameCore, _coreR, s * fl, s, Mathf.Sin(_time * 12.2f) * 3f);
            _glow.localScale = new Vector3(0.5f + 0.5f * fl, 0.5f + 0.5f * fl, 1f) * Mathf.Max(0.001f, s);
            SetAlpha(_glowR, s);
            if (_dirt.gameObject.activeSelf) SetAlpha(_dirtR, 1f - s * 0.6f);
        }

        static void SetFlame(Transform t, MeshRenderer r, float height, float alpha, float lean)
        {
            t.localScale = new Vector3(Mathf.Max(0.001f, 0.6f + 0.4f * height), Mathf.Max(0.001f, height), 1f);
            t.localRotation = Quaternion.Euler(0f, 0f, lean);
            SetAlpha(r, alpha);
            r.enabled = alpha > 0.01f;
        }

        static MaterialPropertyBlock _mpb;
        static Mesh _emberMesh, _smokeMesh;

        static void SetAlpha(MeshRenderer r, float a)
        {
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>One shared mesh per particle kind: embers and smoke come and go, their meshes don't.</summary>
        static Mesh ParticleMesh(bool smoke)
        {
            if (smoke) return _smokeMesh != null ? _smokeMesh : (_smokeMesh = MeshKit.Disc(Vector2.zero, 0.09f, Smoke.WithA(0.55f), Smoke.WithA(0f), 10));
            return _emberMesh != null ? _emberMesh : (_emberMesh = MeshKit.Disc(Vector2.zero, 0.012f, Ember, Ember, 10));
        }

        static void Kill(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        void Spawn(List<(Transform, MeshRenderer, Vector2, float, float)> into, string name, Vector2 at, Vector2 v, float life, bool smoke)
        {
            var t = Node(name);
            t.localPosition = at;
            var mr = MeshKit.MakeRenderer("Mesh", t, ParticleMesh(smoke), smoke ? MeshKit.Alpha : MeshKit.Additive, SortOrder + 7);
            into.Add((t, mr, v, life, 0f));
        }

        static void Step(List<(Transform t, MeshRenderer r, Vector2 v, float life, float age)> list, float dt, float grow)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                p.age += dt;
                if (p.age >= p.life) { if (p.t != null) Kill(p.t.gameObject); list.RemoveAt(i); continue; }
                p.t.localPosition += (Vector3)(p.v * dt) + new Vector3(Mathf.Sin(p.age * 5f) * 0.05f * dt, 0f, 0f);
                p.t.localScale = Vector3.one * (1f + grow * p.age);
                SetAlpha(p.r, 1f - p.age / p.life);
                list[i] = p;
            }
        }

        static void Clear(List<(Transform t, MeshRenderer r, Vector2 v, float life, float age)> list)
        {
            foreach (var p in list) if (p.t != null) Kill(p.t.gameObject);
            list.Clear();
        }

        void Bar(string name, Vector2 a, Vector2 b, float w, Color c, int order)
        {
            Vector2 n = Vector2.Perpendicular((b - a).normalized) * (w * 0.5f);
            MeshKit.MakeRenderer(name, transform, MeshKit.Poly(new[] { a - n, b - n, b + n, a + n }, c), MeshKit.Alpha, order);
        }

        static Vector2[] Tongue(float halfWidth, float height) => new[]
        {
            new Vector2(-halfWidth, 0f), new Vector2(halfWidth, 0f), new Vector2(halfWidth * 0.8f, height * 0.35f),
            new Vector2(halfWidth * 0.25f, height * 0.7f), new Vector2(0.02f, height), new Vector2(-halfWidth * 0.35f, height * 0.62f),
            new Vector2(-halfWidth * 0.85f, height * 0.3f),
        };

        Transform Node(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        float Rand()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / (float)0x1000000;
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f);
    }
}
