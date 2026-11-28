using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Weather in the air (SAN-138): flakes or drops in a box round the camera, drifting and wrapping, never touching gameplay. Lives in the
    /// <see cref="BackdropLayer.Particles"/> layer (fixed to the camera). Cosmetic seed, never the fight's random streams. <see cref="Tick"/>
    /// advances it (Update calls it; tests and edit-mode renders call it directly).
    /// </summary>
    public sealed class WeatherFx : MonoBehaviour
    {
        /// <summary>The box (camera-relative metres) the particles live in and wrap round.</summary>
        public const float HalfWidth = 9.5f, Bottom = -2.6f, Top = 4.8f;

        Transform[] _items;
        Vector2[] _vel;
        float[] _phase, _spin;
        float _sway;

        public int Count => _items?.Length ?? 0;

        /// <summary>
        /// Falling ash (Hoshimura): <paramref name="count"/> small flakes of <paramref name="a"/> and <paramref name="b"/>, falling slowly and
        /// swaying like snow, turning as they fall.
        /// </summary>
        public static WeatherFx Ash(Transform layer, int count, Color a, Color b, int order, int seed)
        {
            var go = new GameObject("Ash");
            go.transform.SetParent(layer, false);
            var fx = go.AddComponent<WeatherFx>();
            fx._sway = 0.35f;
            var meshA = MeshKit.Poly(new[] { new Vector2(-0.022f, -0.012f), new Vector2(0.02f, -0.016f), new Vector2(0.024f, 0.012f), new Vector2(-0.016f, 0.018f) }, a, "AshA");
            var meshB = MeshKit.Poly(new[] { new Vector2(-0.016f, -0.01f), new Vector2(0.016f, -0.012f), new Vector2(0.014f, 0.012f), new Vector2(-0.012f, 0.012f) }, b, "AshB");
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 31 + i * 7);
                return (i % 3 == 0 ? meshB : meshA, new Vector2(0.05f + 0.1f * h, -(0.18f + 0.22f * KMath.Hash(seed + i * 13))), 0.6f + 0.9f * h);
            }, order);
            return fx;
        }

        void Init(int count, int seed, System.Func<int, (Mesh mesh, Vector2 vel, float scale)> make, int order)
        {
            _items = new Transform[count];
            _vel = new Vector2[count];
            _phase = new float[count];
            _spin = new float[count];
            for (int i = 0; i < count; i++)
            {
                var (mesh, vel, scale) = make(i);
                var r = MeshKit.MakeRenderer("P", transform, mesh, MeshKit.Alpha, order);
                var t = r.transform;
                t.localPosition = new Vector3(Mathf.Lerp(-HalfWidth, HalfWidth, KMath.Hash(seed * 7 + i * 3)), Mathf.Lerp(Bottom, Top, KMath.Hash(seed * 11 + i * 5)), 0f);
                t.localScale = Vector3.one * scale;
                _items[i] = t;
                _vel[i] = vel;
                _phase[i] = KMath.Hash(seed * 17 + i) * 6.28f;
                _spin[i] = (KMath.Hash(seed * 19 + i) - 0.5f) * 240f;
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (_items == null || dt <= 0f) return;
            for (int i = 0; i < _items.Length; i++)
            {
                var t = _items[i];
                _phase[i] += dt * 1.6f;
                Vector3 p = t.localPosition + (Vector3)(_vel[i] * dt) + new Vector3(Mathf.Sin(_phase[i]) * _sway * dt, 0f, 0f);
                if (p.y < Bottom) p.y += Top - Bottom;
                if (p.x > HalfWidth) p.x -= HalfWidth * 2f;
                if (p.x < -HalfWidth) p.x += HalfWidth * 2f;
                t.localPosition = p;
                t.localRotation = Quaternion.Euler(0f, 0f, t.localEulerAngles.z + _spin[i] * dt);
            }
        }
    }
}
