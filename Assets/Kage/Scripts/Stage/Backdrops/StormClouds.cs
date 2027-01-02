using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The clouds' picture and what is where in it, written by Tools/tripo_ink beside each other under Resources/Kage/Storm. Until they are imported <see cref="Load"/> says null, and whoever asked
    /// draws the flat bank it drew before.
    /// </summary>
    [Serializable]
    public sealed class StormCloudArt
    {
        /// <summary>One cloud: its cell in the picture (0 to 1 from the bottom left), how much wider than tall it is, and its lower edge from left to right (0 the cell's foot, 1 its top: nothing there).</summary>
        [Serializable]
        public sealed class Form
        {
            public string name;
            public float x, y, w, h, aspect;
            public float[] under;

            /// <summary>Where the cloud ends below, a share of its height from its foot, at a share of its width.</summary>
            public float Under(float across)
            {
                float at = Mathf.Clamp01(across) * (under.Length - 1);
                int i = Mathf.Min((int)at, under.Length - 2);
                return Mathf.Lerp(under[i], under[i + 1], at - i);
            }
        }

        public Form[] forms;
        [NonSerialized] public Texture2D maps;
        [NonSerialized] public Shader shader;

        const string Folder = "Kage/Storm/";
        static StormCloudArt _art;

        public static StormCloudArt Load()
        {
            if (_art != null && _art.maps != null && _art.shader != null) return _art;
            _art = null;
            var maps = Resources.Load<Texture2D>(Folder + "storm_clouds");
            var cells = Resources.Load<TextAsset>(Folder + "storm_clouds_cells");
            var shader = Resources.Load<Shader>("Kage/StormCloud");
            if (maps == null || cells == null || shader == null || !shader.isSupported) return null;
            var art = JsonUtility.FromJson<StormCloudArt>(cells.text);
            if (art?.forms == null || art.forms.Length == 0) return null;
            foreach (var f in art.forms) if (f.under == null || f.under.Length < 2 || f.aspect <= 0f) return null;
            (art.maps, art.shader) = (maps, shader);
            return _art = art;
        }
    }

    /// <summary>
    /// Strips of inked storm clouds hanging from a line, drifting on the stage's wind (the owner, 2026-12-29: "the clouds appearing above does not have definition", "they should have 2d aesthetic").
    /// Each strip is an endless row of places a step apart; which cloud hangs in a place, how large, how low and whether mirrored is worked out from the place's number, so clouds come in on one side
    /// and go out on the other for as long as it likes and the row never repeats. Strips differ in depth, size and speed. Used by the backdrop itself (<see cref="StormCloudBank"/>) and, thicker and lower
    /// with each phase, by Raikon's own storm (<see cref="RaikonSkyStorm"/>). One mesh, one draw call a set, nothing made after the start.
    /// </summary>
    public sealed class StormClouds
    {
        /// <summary>One strip. Metres. <see cref="near"/> 0 to 1 picks the tones; <see cref="hang"/> is the share of the bank's thickness it hangs down; <see cref="drift"/> its share of the drift.</summary>
        public struct Strip
        {
            public float near, hang, step, width, drift, parallax;
            public int seed;
        }

        const int Columns = 8, Most = 64;
        const int Corners = (Columns + 1) * 2;
        static readonly int ColorId = Shader.PropertyToID("_Color"), ChurnId = Shader.PropertyToID("_Churn");

        readonly StormCloudArt _art;
        readonly Strip[] _strips;
        readonly float[] _travel;
        readonly Mesh _mesh;
        readonly Material _mat;
        readonly Vector3[] _at = new Vector3[Most * Corners];
        readonly Vector2[] _uv = new Vector2[Most * Corners];
        readonly Color[] _tone = new Color[Most * Corners];
        /// <summary>What hangs where now, for the lightning: left end, width, foot, height, form and whether mirrored.</summary>
        readonly (float x, float w, float y, float h, int form, bool flip)[] _hung = new (float, float, float, float, int, bool)[Most];
        int _count;
        Vector4 _churn;

        public readonly MeshRenderer renderer;

        /// <summary>How strongly lightning lights the clouds at an x, 0 to 1. Null: only the renderer's own colour does.</summary>
        public Func<float, float> Lit;
        /// <summary>The moon, whose middle stays free: its x, and how far to either side the clouds draw back from it.</summary>
        public float MoonX, MoonHalf = 2.6f;
        /// <summary>What is left of a strip's thickness right over the moon.</summary>
        public float OverMoon = 0.28f;

        public StormClouds(StormCloudArt art, string name, Transform parent, int order, params Strip[] strips)
        {
            (_art, _strips, _travel) = (art, strips, new float[strips.Length]);
            _mat = new Material(art.shader) { name = name, mainTexture = art.maps, renderQueue = 3000 };
            _mat.SetColor(ColorId, new Color(1f, 1f, 1f, 0f));
            if (Vfx.Hollow)         // the storm that Raikon's echo calls
                foreach (string tone in new[] { "_FarDark", "_FarMid", "_FarLight", "_NearDark", "_NearMid", "_NearLight", "_Ink", "_Rim", "_Flash", "_Hot" })
                    _mat.SetColor(tone, Vfx.Violet(_mat.GetColor(tone)));
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            var faces = new int[Most * Columns * 6];
            for (int c = 0, t = 0; c < Most; c++)
                for (int i = 0; i < Columns; i++, t += 6)
                {
                    int v = c * Corners + i * 2;
                    (faces[t], faces[t + 1], faces[t + 2], faces[t + 3], faces[t + 4], faces[t + 5]) = (v, v + 1, v + 2, v + 2, v + 1, v + 3);
                }
            _mesh.vertices = _at;
            _mesh.uv = _uv;
            _mesh.colors = _tone;
            _mesh.triangles = faces;
            renderer = MeshKit.MakeRenderer(name, parent, _mesh, _mat, order);
        }

        /// <summary>A colour of the shader's, for a phase's palette.</summary>
        public void Paint(int property, Color c) => _mat.SetColor(property, c);

        /// <summary>
        /// Hangs the clouds for this frame between <paramref name="xMin"/> and <paramref name="xMax"/> from the line <paramref name="top"/>, <paramref name="thickness"/> metres deep at most, after
        /// <paramref name="dt"/> seconds more of drifting <paramref name="speed"/> metres a second. <paramref name="view"/> is the x the parallax goes by (0 for a layer that has its own).
        /// </summary>
        public void Hang(float dt, float xMin, float xMax, float top, float thickness, float speed, float force, float view = 0f)
        {
            const float turn = Mathf.PI * 2f;
            float stir = dt * (0.16f + 0.4f * force);
            _churn = new Vector4(Mathf.Repeat(_churn.x + stir, turn), Mathf.Repeat(_churn.y + stir * 0.73f, turn), Mathf.Repeat(_churn.z + stir * 1.19f, turn), Mathf.Repeat(_churn.w + stir * 0.58f, turn));
            _mat.SetVector(ChurnId, _churn);
            _count = 0;
            for (int s = 0; s < _strips.Length; s++)
            {
                ref readonly var strip = ref _strips[s];
                _travel[s] += dt * speed * strip.drift;
                float zero = view * (1f - strip.parallax) + _travel[s], reach = strip.width * 1.4f;
                int first = Mathf.FloorToInt((xMin - reach - zero) / strip.step), last = Mathf.CeilToInt((xMax + reach - zero) / strip.step);
                for (int k = first; k <= last && _count < Most; k++) Place(strip, k, zero, xMin, xMax, top, thickness);
            }
            for (int v = _count * Corners; v < _at.Length; v++) _at[v] = Vector3.zero;          // the ones not used draw nothing
            _mesh.vertices = _at;
            _mesh.uv = _uv;
            _mesh.colors = _tone;
            _mesh.bounds = new Bounds(new Vector3((xMin + xMax) * 0.5f, top), new Vector3(xMax - xMin + 12f, 16f, 1f));
        }

        void Place(in Strip strip, int k, float zero, float xMin, float xMax, float top, float thickness)
        {
            int seed = strip.seed * 131;
            float R(int n) => Wind.Hash(seed + n, k);
            // never the same cloud next to itself
            int form = Pick(strip, k);
            var f = _art.forms[form];
            float w = strip.width * (0.72f + 0.56f * R(2)) * Mathf.Clamp(f.aspect / 2.2f, 0.62f, 1.25f), h = w / f.aspect;
            float x = zero + (k + 0.5f * (R(3) - 0.5f)) * strip.step - w * 0.5f;
            if (x > xMax || x + w < xMin) return;
            // drawn back from the moon: as far as the nearest part of its body says
            float off = Mathf.Max(0f, Mathf.Abs(x + w * 0.5f - MoonX) - w * 0.36f);
            float clear = Mathf.Lerp(OverMoon, 1f, Mathf.SmoothStep(0f, 1f, off / MoonHalf));
            float hang = thickness * strip.hang * (0.62f + 0.5f * R(4)) * clear;
            float y = top - hang;
            bool flip = R(5) < 0.5f;
            // a cloud too low to reach the line gets stretched a little, never more than a cloud can take
            float tall = Mathf.Clamp(hang + 0.12f, h, h * 1.3f);

            _hung[_count] = (x, w, y, tall, form, flip);
            int v = _count++ * Corners;
            for (int i = 0; i <= Columns; i++, v += 2)
            {
                float u = i / (float)Columns, px = x + w * u, from = f.x + f.w * (flip ? 1f - u : u);
                _at[v] = new Vector3(px, y);
                _at[v + 1] = new Vector3(px, y + tall);
                _uv[v] = new Vector2(from, f.y);
                _uv[v + 1] = new Vector2(from, f.y + f.h);
                float moon = Mathf.Clamp01(1.35f - Mathf.Abs(px - MoonX) / (MoonHalf * 1.7f));
                _tone[v] = _tone[v + 1] = new Color(strip.near, Lit != null ? Lit(px) * (1f - 0.62f * strip.near) : 0f, moon, 1f);
            }
        }

        int Pick(in Strip strip, int k)
        {
            int n = _art.forms.Length, one = (int)(Wind.Hash(strip.seed * 131 + 1, k) * n) % n;
            if (n < 2) return one;
            int before = (int)(Wind.Hash(strip.seed * 131 + 1, k - 1) * n) % n;
            return one == before ? (one + 1 + (int)(Wind.Hash(strip.seed * 131 + 6, k) * (n - 1))) % n : one;
        }

        /// <summary>How far down from <paramref name="top"/> the clouds reach at an x, metres; 0 where none hangs.</summary>
        public float Depth(float x, float top)
        {
            float deep = 0f;
            for (int i = 0; i < _count; i++)
            {
                var (left, w, y, h, form, flip) = _hung[i];
                float u = (x - left) / w;
                if (u <= 0f || u >= 1f) continue;
                float under = _art.forms[form].Under(flip ? 1f - u : u);
                if (under < 0.98f) deep = Mathf.Max(deep, top - (y + under * h));
            }
            return deep;
        }

        public void Free()
        {
            if (renderer != null) MeshKit.DestroySafe(renderer.gameObject);
            MeshKit.DestroySafe(_mesh);
            MeshKit.DestroySafe(_mat);
        }
    }

    /// <summary>The Gate Bridge's own clouds, there with or without Raikon's storm: two sets of strips in the far weather, behind his. They hang in the layer's own metres and drift on the stage's wind.</summary>
    public sealed class StormCloudBank : MonoBehaviour
    {
        StormClouds _clouds;
        float _left, _right, _top, _deep, _speed, _time;

        /// <summary>Null when the clouds' picture is not there; the caller paints its own then.</summary>
        public static StormCloudBank Make(Transform layer, string name, int order, float left, float right, float top, float deep, float speed, float moonX, params StormClouds.Strip[] strips)
        {
            var art = StormCloudArt.Load();
            if (art == null) return null;
            var clouds = new StormClouds(art, name, layer, order, strips) { MoonX = moonX, MoonHalf = 2.4f, OverMoon = 0.16f };
            var bank = clouds.renderer.gameObject.AddComponent<StormCloudBank>();
            (bank._clouds, bank._left, bank._right, bank._top, bank._deep, bank._speed) = (clouds, left, right, top, deep, speed);
            bank._time = StageWind.Now;
            bank.Tick(0f);
            return bank;
        }

        public MeshRenderer Renderer => _clouds.renderer;

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            _time += dt;
            float force = StageWind.Force(0f, _time);
            _clouds.Hang(dt, _left, _right, _top, _deep, _speed * (0.35f + 1.3f * force), force);
        }

        void OnDestroy() => _clouds?.Free();
    }

    /// <summary>Lets a painted wisp of cloud wander a little to and fro on a noise that never comes round. For pieces that must stay where they were painted, as the wisps before the moon.</summary>
    public sealed class WispDrift : MonoBehaviour
    {
        Vector3 _rest;
        float _far, _time;
        int _seed;

        public static void On(Transform part, float metres, int seed)
        {
            var d = part.gameObject.AddComponent<WispDrift>();
            (d._rest, d._far, d._seed, d._time) = (part.localPosition, metres, seed, StageWind.Now);
            d.Tick(0f);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            _time += dt * (0.6f + 0.8f * StageWind.Level);
            transform.localPosition = _rest + new Vector3((Wind.Noise(_seed, _time * 0.071f) - 0.5f) * 2f * _far, (Wind.Noise(_seed + 40, _time * 0.093f) - 0.5f) * 0.16f * _far);
        }
    }
}
