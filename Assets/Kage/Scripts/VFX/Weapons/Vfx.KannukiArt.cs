using UnityEngine;
using static Kage.IronGateArt;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>Two leaves of iron and three bolts. Only the locks on his arms and the chips the blows send up are redrawn.</summary>
        internal sealed class KannukiGate
        {
            static readonly Color Iron = KMath.Hex("#45545C"), Edge = KMath.Hex("#A9BEC4"), Shade = KMath.Hex("#283138");
            static readonly Color Copper = KMath.Hex("#E89656"), Rust = KMath.Hex("#904626"), Brass = KMath.Hex("#DBA742");
            static readonly (int hit, float height)[] Rows = { (Jab, JabHeight), (Elbow, ElbowHeight), (Drive, DriveHeight) };
            const float Half = 1.48f;
            const int Gone = Break + 30;
            readonly Ribbon[] _leaves = new Ribbon[2], _bolts = new Ribbon[3];
            Ribbon _front;
            Transform _root;
            Color _ink, _wrap, _glint;
            float _side, _x, _chest;
            int _behind, _over;
            Vector2 _rear, _lead;
            bool _released;

            internal void Build(Vfx v, Fighter kage, WeaponLook look, float x, float side, float chest)
            {
                _root = new GameObject("Iron Gate").transform;
                _root.SetParent(v.transform, false);
                _ink = look.deep;
                _wrap = look.col;
                _glint = GameFeel.reduceFlash ? Copper : look.hot;
                _side = side;
                _x = x;
                _chest = chest;
                _behind = BehindBoth(kage, 50);
                _over = kage.rig.baseOrder - 20;
                for (int i = 0; i < _leaves.Length; i++)
                {
                    var r = _leaves[i] = new Ribbon("Gate leaf", _root, MeshKit.Alpha, _behind);
                    Leaf(r, i);
                    r.renderer.transform.localScale = new Vector3(i == 0 ? -1f : 1f, 1f, 1f);
                }
                for (int i = 0; i < Rows.Length; i++)
                {
                    var r = _bolts[i] = new Ribbon("Gate bolt", _root, MeshKit.Alpha, _behind + 1);
                    Bolt(r);
                    r.renderer.transform.localScale = new Vector3(side, 1f, 1f);
                }
                _front = new Ribbon("Gate iron", _root, MeshKit.Alpha, Order + 3);
                // Give the ribbon room for its largest shower before the first drawn frame.
                _front.Begin();
                Chips(Break, 0, _chest, 34, 1f, 30);
                _front.Begin();
                _root.gameObject.SetActive(false);
            }

            static void Strip(Ribbon r, Vector2 a, Vector2 b, Vector2 half, Color c)
            {
                r.Break();
                r.Add(a - half, a + half, c, c);
                r.Add(b - half, b + half, c, c);
            }

            static void Box(Ribbon r, float x, float y, float w, float h, Color c) =>
                Strip(r, new Vector2(x - w * .5f, y), new Vector2(x + w * .5f, y), Vector2.up * (h * .5f), c);

            // A square nail hammered to a point, one face to the light.
            void Stud(Ribbon r, float x, float y, float size)
            {
                Box(r, x, y, size * 2.6f, size * 2.6f, _ink);
                Vector2 p = new(x, y), a = new(x - size, y + size), b = new(x + size, y + size);
                Vector2 c = new(x + size, y - size), d = new(x - size, y - size);
                r.AddTriangle(a, b, p, _glint, _glint, _glint);
                r.AddTriangle(b, c, p, Copper, Copper, Copper);
                r.AddTriangle(c, d, p, Rust, Rust, Rust);
                r.AddTriangle(d, a, p, Brass, Brass, Brass);
            }

            // The inner edge is the hinge of the drawing. Mirror it for the other leaf.
            void Leaf(Ribbon r, int index)
            {
                r.Begin();
                Box(r, .64f, 0f, 1.28f, 2f * Half, _ink);
                for (int i = 0; i < 4; i++)
                {
                    float x = .19f + i * .30f;
                    Box(r, x, 0f, .276f, 2.88f, Shade);
                    Box(r, x - .02f, .02f, .236f, 2.84f, Iron);
                    Box(r, x - .126f, 0f, .018f, 2.82f, Edge);
                    for (int j = 0; j < 5; j++)
                    {
                        int seed = 103 * index + 11 * i + j;
                        Vector2 a = new(x - .11f, 2.6f * KMath.Hash(seed) - 1.3f);
                        Vector2 b = a + new Vector2(.06f + .14f * KMath.Hash(seed + 78), .09f);
                        r.AddTriangle(a, a + Vector2.up * .024f, b, Shade, Shade, Shade);
                    }
                }
                Box(r, .073f, 0f, .105f, 2.91f, _ink);
                Box(r, .065f, 0f, .045f, 2.86f, _wrap);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float y = sign * 1.15f;
                    Box(r, .66f, y, 1.32f, .32f, _ink);
                    Box(r, .66f, y, 1.26f, .24f, Shade);
                    Box(r, .66f, y + .096f, 1.26f, .036f, Edge);
                    Box(r, 1.19f, y, .18f, .24f, Rust);
                    Box(r, 1.19f, y + .04f, .18f, .16f, Copper);
                    for (int i = 0; i < 4; i++) Stud(r, .15f + i * .282f, y, .064f);
                }
                // Sockets on the far edges stay visible on either side of the fighters.
                foreach (var row in Rows)
                {
                    float y = _chest + row.height - Half;
                    Box(r, .95f, y, .55f, .228f, _ink);
                    Box(r, .95f, y, .51f, .158f, Shade);
                    Stud(r, 1.13f, y, .057f);
                }
                r.End();
            }

            void Bolt(Ribbon r)
            {
                r.Begin();
                Box(r, 0f, 0f, 2.11f, .2f, _ink);
                Box(r, 0f, 0f, 2.04f, .148f, Rust);
                Box(r, 0f, .02f, 2.04f, .107f, Brass);
                Box(r, 0f, .06f, 2.04f, .027f, _glint);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(r, s * .91f, 0f, .268f, .237f, _ink);
                    Box(r, s * .91f, 0f, .207f, .184f, Copper);
                    Stud(r, s * .91f, 0f, .06f);
                    Box(r, s * .71f, 0f, .044f, .15f, Rust);
                }
                r.End();
            }

            internal void Draw(int f, Fighter kage)
            {
                if (_root == null) return;
                bool visible = f >= Plant && f < Gone;
                if (_root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
                if (!visible) return;

                float shut = Mathf.Clamp01((f - Plant) / (float)(Shut - Plant));
                float gap = 5.6f * (1f - shut * shut);
                if (f > Shut && f < Shut + 6) gap = .074f * Mathf.Sin((f - Shut) * Mathf.PI / 6f);
                // The seam has already split in the picture held by the kick's hit-stop.
                float kick = Mathf.Max(0f, f - Break + .42f);
                for (int i = 0; i < _leaves.Length; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    float outwards = gap + kick * (.58f - .006f * kick);
                    Vector2 at = new(_x + sign * outwards, Half + kick * (.16f - .009f * kick));
                    _leaves[i].renderer.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, -sign * kick * 5.5f));
                }

                _front.Begin();
                if (f < Break) Keepers(f, kage);
                Chips(Shut, f - Shut, _chest, 18, .73f, 17);
                for (int i = 0; i < Rows.Length; i++)
                {
                    var (hit, height) = Rows[i];
                    float y = _chest + height;
                    int age = f - hit;
                    var r = _bolts[i].renderer;
                    r.enabled = age >= -7;
                    if (!r.enabled) continue;
                    // It crosses the foe for the blow, then seats in the gate behind it.
                    r.sortingOrder = age < 4 ? _over : _behind + 1;
                    float run = Mathf.Clamp01(1f + age / 7f);
                    float way = i == 1 ? -_side : _side;
                    float x = _x - _side * 5.3f * (1f - run * run) + way * .51f * kick;
                    Vector2 at = new(x, y + kick * (.035f + .089f * i - .007f * kick));
                    r.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, way * kick * (7f + 4f * i)));
                    Chips(hit, age, y, 11, .6f + .09f * i, 13);
                }
                Chips(Break, f - Break, _chest, 34, 1f, Gone - Break);
                _front.End();
            }

            void Keepers(int f, Fighter kage)
            {
                if (!_released && kage.Sprites is { Clip: not null } view)
                {
                    _rear = view.Weapon(1f);
                    bool paired = view.OffWeapon(1f, out _lead);
                    if (f < Spring)
                    {
                        float u = Mathf.Clamp01(1f + (f - Shut) / 7f);
                        Latch(view.Weapon(0f), _rear, u * u);
                        if (paired && view.OffWeapon(0f, out var grip)) Latch(grip, _lead, u * u);
                        return;
                    }
                    _released = true;
                    if (!paired) _lead = _rear;
                }
                if (!_released) return;
                float t = (f - Spring) / (float)(Break - Spring);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 at = (s < 0 ? _rear : _lead) + new Vector2(-_side * .55f, s * .64f - .25f * t) * t;
                    Keeper(at, KMath.Dir(s * t * 220f), 1f - t * t);
                }
            }

            void Latch(Vector2 grip, Vector2 cap, float shut)
            {
                Vector2 d = (cap - grip).normalized, n = new(-d.y, d.x);
                Vector2 pin = Vector2.Lerp(grip, cap, .12f + .72f * shut);
                Strip(_front, grip, cap, n * .045f, _ink);
                Strip(_front, grip, cap, n * .022f, _wrap);
                Strip(_front, pin - d * .085f, pin + d * .085f, n * .068f, _ink);
                Strip(_front, pin - d * .061f, pin + d * .061f, n * .047f, Copper);
                Keeper(cap, n, 1f);
            }

            void Keeper(Vector2 p, Vector2 d, float size)
            {
                Vector2 n = new Vector2(-d.y, d.x) * size;
                d *= size;
                Strip(_front, p - d * .135f, p + d * .135f, n * .054f, _ink);
                Strip(_front, p - d * .11f, p + d * .11f, n * .031f, Iron);
                for (int s = -1; s <= 1; s += 2)
                    Strip(_front, p + s * d * .061f, p + s * d * .11f, n * .031f, _glint);
            }

            // Each chip turns about its own centre. The deck takes them as they fall.
            void Chips(int seed, int age, float y, int count, float size, int life)
            {
                if (age < 0 || age >= life) return;
                float t = age / 60f, left = 1f - age * age / (float)(life * life);
                for (int i = 0; i < count; i++)
                {
                    int key = seed * 37 + i;
                    float turn = KMath.Hash(key), speed = KMath.Hash(key + 93);
                    float sign = (i % 2 == 0 ? _side : -_side);
                    float x = _x + sign * (.42f + t * (2f + speed * 8f)) * size;
                    float h = y + (turn - .38f) * (.54f + 13f * t) * size - 13f * t * t;
                    if (h < .04f) continue;
                    Vector2 p = new(x, h), d = KMath.Dir(sign * (turn * 180f + age * (7f + speed * 16f))) * (.035f + .06f * speed) * left * size;
                    Vector2 n = new(-d.y * .48f, d.x * .48f);
                    Strip(_front, p - d, p + d, n, _ink);
                    Strip(_front, p - d * .72f, p + d * .72f, n * .6f, i % 3 == 0 ? Edge : Copper);
                }
            }

            internal void End()
            {
                if (_root != null)
                {
                    _root.gameObject.SetActive(false);
                    MeshKit.DestroySafe(_root.gameObject);
                }
                foreach (var r in _leaves) MeshKit.DestroySafe(r?.mesh);
                foreach (var r in _bolts) MeshKit.DestroySafe(r?.mesh);
                MeshKit.DestroySafe(_front?.mesh);
            }
        }
    }
}
