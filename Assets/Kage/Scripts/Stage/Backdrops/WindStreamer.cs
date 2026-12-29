using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A strip of cloth tethered at the hoist. The inked hem and seam share the cloth vertices.
    /// It hangs in the stage's wind (<see cref="StageWind"/>): a lull lets it sink and barely stir, a gust lifts it straight and sends quick ripples down it. The ripples run from the
    /// hoist to the tip on two clocks that the wind turns faster or slower, so it never comes back to where it was (until 2026-12-29 it was one sine of two seconds).
    /// </summary>
    public sealed class WindStreamer : MonoBehaviour
    {
        const int Sections = 14, Rows = 6;
        readonly Vector3[] _vertices = new Vector3[(Sections + 1) * Rows];
        static readonly float[] Across = { 0f, 0.09f, 0.22f, 0.29f, 0.88f, 1f };
        Mesh _mesh;
        float _length, _height, _phase, _quick, _time, _pull = 0.4f;

        public static void Hang(BackdropCanvas c, BackdropLayer layer, Vector2 at, float length, float height, Color cloth, int order)
        {
            var mesh = new Mesh { name = "Inked cloth" };
            mesh.MarkDynamic();
            var renderer = MeshKit.MakeRenderer("Wind streamer", c.Layer(layer), mesh, MeshKit.Alpha, BackdropCanvas.OrderOf(layer) + order);
            renderer.transform.localPosition = at;
            var streamer = renderer.gameObject.AddComponent<WindStreamer>();
            streamer._length = length;
            streamer._height = height;
            streamer._phase = at.x * 1.7f;
            streamer._quick = at.x * 2.9f;
            streamer._time = StageWind.Now;
            streamer._mesh = mesh;
            streamer.Tick(0f);
            var colors = new Color[streamer._vertices.Length];
            var triangles = new int[Sections * (Rows - 1) * 6];
            var ink = Color.Lerp(cloth, new Color(0.06f, 0.04f, 0.08f), 0.8f);
            for (int i = 0; i <= Sections; i++)
            {
                var face = Color.Lerp(cloth, ink, (i % 7) / 17f);
                for (int j = 0; j < Rows; j++)
                {
                    int v = i * Rows + j;
                    colors[v] = MeshKit.L(j == 0 || j == Rows - 1 ? ink : j == 2 ? Color.Lerp(face, Color.white, 0.34f) : face);
                    if (i == Sections || j == Rows - 1) continue;
                    int t = (i * (Rows - 1) + j) * 6;
                    triangles[t] = v; triangles[t + 1] = v + Rows; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + Rows; triangles[t + 5] = v + Rows + 1;
                }
            }
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(length * 0.5f, -height * 0.5f),
                new Vector3(Mathf.Abs(length) + 0.05f, height * 5f, 0.1f));
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            _time += dt;
            float force = StageWind.Force(transform.position.x, _time);
            // cloth takes the wind a moment late, and lets it go more slowly than it takes it
            _pull = Mathf.Lerp(_pull, force, 1f - Mathf.Exp(-dt * (force > _pull ? 5f : 2.2f)));
            _phase += dt * (1.6f + 4.2f * _pull);
            _quick += dt * (2.9f + 7.4f * _pull);
            float roll = _height * (0.62f - 0.2f * _pull), flap = _height * (0.05f + 0.2f * _pull), sink = _height * Mathf.Lerp(0.75f, -0.1f, _pull);
            for (int i = 0; i <= Sections; i++)
            {
                float u = i / (float)Sections;
                float lift = u * (roll * Mathf.Sin(_phase - u * 5.6f) + u * flap * Mathf.Sin(_quick - u * 13.3f)) - u * u * sink;
                float drawn = _length * u * (1f - 0.1f * u * (1f - _pull));          // slack cloth reaches less far
                for (int j = 0; j < Rows; j++)
                {
                    float v = Across[j];
                    float tip = Mathf.Max(0f, 1f - Mathf.Abs(v - 0.5f) * 2f) * 0.2f * u * u * u;
                    _vertices[i * Rows + j] = new Vector3(drawn - _length * tip, lift - v * _height * (1f - 0.35f * u));
                }
            }
            _mesh.vertices = _vertices;
        }

        void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }
    }
}
