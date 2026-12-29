using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A practice sword knocked out of a hand in the brothers' spar: it turns over in the air, knocks on the floor of the yard twice or three times and lies
    /// there for the rest of the bout. One piece of pale oak in the colours of <see cref="KatanaVisual"/>'s bokken, inked. A picture only: nothing in the fight touches it.
    /// </summary>
    sealed class DroppedBokken : MonoBehaviour
    {
        const float Grip = .23f, Bow = .034f, Half = .019f, Ink = .011f;       // shares of its length
        const float Gravity = 17f, Bounce = .36f;
        static readonly Color Wood = KMath.Hex("#d9b885"), Light = KMath.Hex("#f0d6a6"), Shade = KMath.Hex("#a27b4e"), Cord = KMath.Hex("#3b2c22"), Line = KMath.Hex("#1b1310");
        static readonly List<DroppedBokken> Lying = new();

        Fighter _owner;
        Mesh _mesh;
        Vector2 _speed;
        float _spin, _angle, _length, _floor;
        int _knocks;
        bool _rests;

        public static void Fling(Transform world, Vector2 hilt, Vector2 tip, Vector2 speed, float spin, float floor, int order, Fighter owner)
        {
            var along = tip - hilt;
            float length = Mathf.Clamp(along.magnitude * (1f + Grip), .55f, 1.05f);
            if (along.sqrMagnitude < .01f) along = Vector2.up;
            var mesh = Draw(length);
            var r = MeshKit.MakeRenderer("Dropped bokken", world, mesh, MeshKit.Alpha, order - 4);
            var b = r.gameObject.AddComponent<DroppedBokken>();
            (b._owner, b._mesh, b._speed, b._spin, b._length, b._floor) = (owner, mesh, speed, spin, length, floor);
            b._angle = KMath.Ang(along);
            b.transform.position = Vector2.Lerp(hilt, tip, .4f);
            b.transform.rotation = Quaternion.Euler(0f, 0f, b._angle);
            Lying.Add(b);
        }

        /// <summary>A new round: the yard is swept.</summary>
        public static void Clear()
        {
            foreach (var b in Lying.ToArray()) if (b != null) MeshKit.DestroySafe(b.gameObject);
            Lying.Clear();
        }

        void OnDestroy() { MeshKit.DestroySafe(_mesh); Lying.Remove(this); }

        void Update() => Tick(Time.deltaTime);

        /// <summary>Its flight by <paramref name="dt"/> seconds; stepped by hand where nothing is played.</summary>
        public void Tick(float dt)
        {
            if (_rests) return;
            dt = Mathf.Min(dt, 1f / 30f);
            _speed.y -= Gravity * dt;
            Vector2 at = (Vector2)transform.position + _speed * dt;
            _angle += _spin * dt;
            // its lower end is what meets the floor
            float reach = Mathf.Abs(Mathf.Sin(_angle * Mathf.Deg2Rad)) * _length * .5f + Half * _length;
            if (at.y - reach < _floor && _speed.y < 0f)
            {
                at.y = _floor + reach;
                float hit = -_speed.y;
                _knocks++;
                _owner?.CombatAudio?.PlayAt(at, "wpn_bokken_hit", SfxKind.Hit, Mathf.Clamp01(hit * .12f), 1.1f + _knocks * .08f);
                Vfx.I?.Puff(at + Vector2.down * reach, Vector2.up * .3f, Wood.WithA(.3f), .1f, .22f);
                if (hit < 1.4f || _knocks >= 4)
                {
                    // it settles flat, the way it was falling
                    _rests = true;
                    _angle = Mathf.Round(_angle / 180f) * 180f + (_spin > 0f ? 2f : -2f);
                    at.y = _floor + Half * _length * 1.3f;
                }
                else
                {
                    _speed = new Vector2(_speed.x * .62f, hit * Bounce);
                    // the further end swings down after the one that struck
                    float lean = Mathf.DeltaAngle(Mathf.Round(_angle / 180f) * 180f, _angle);
                    _spin = -Mathf.Sign(lean == 0f ? _spin : lean) * Mathf.Min(Mathf.Abs(_spin) * .6f, 420f);
                }
            }
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, _angle));
        }

        static Mesh Draw(float length)
        {
            const int n = 18;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            Vector2 Mid(float u) => new((u - .5f) * length, -Bow * length * (u * u - .33f));
            float Thick(float u) => length * Half * Mathf.Lerp(1.08f, .84f, u) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Min((u + .012f) / .03f, (1.012f - u) / .03f)));
            // strips from one side of the wood to the other, each a share of its thickness
            void Strip(float from, float to, float low, float high, float grow, System.Func<float, Color> paint)
            {
                int first = v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float u = Mathf.Lerp(from, to, i / (float)n), h = Thick(u) + grow;
                    var m = Mid(u) + new Vector2((i == 0 ? -1f : i == n ? 1f : 0f) * grow, 0f);
                    v.Add(m + new Vector2(0f, low * h));
                    v.Add(m + new Vector2(0f, high * h));
                    var p = MeshKit.L(paint(u));
                    c.Add(p); c.Add(p);
                    if (i == n) break;
                    int k = first + i * 2;
                    t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
            }
            Strip(0f, 1f, -1f, 1f, Ink * length * .5f, _ => Line);
            Strip(0f, 1f, -1f, 1f, 0f, _ => Wood);
            Strip(0f, 1f, -1f, -.3f, 0f, _ => Shade);
            Strip(Grip, .97f, .42f, .74f, 0f, _ => Light);
            Strip(.015f, Grip - .02f, -1f, 1f, 0f, u => (int)(u * 60f) % 3 == 0 ? Shade : Cord);
            Strip(Grip - .016f, Grip, -2.1f, 2.1f, 0f, _ => Line);
            var mesh = new Mesh { name = "Bokken" };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
