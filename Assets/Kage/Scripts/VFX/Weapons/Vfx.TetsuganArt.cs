using UnityEngine;
using static Kage.OniBulwarkArt;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>The oni and the wall share one sheet of basalt behind the fighters. The jaws ride the drawn club in front.</summary>
        internal sealed class TetsuganBulwark
        {
            static readonly Color Coal = KMath.Hex("#0d0b11"), Stone = KMath.Hex("#332b36"), Grey = KMath.Hex("#564d58");
            static readonly Color Ridge = KMath.Hex("#958c93"), Cinder = KMath.Hex("#8f1c1d");
            Color _red, _hot;
            Transform _root;
            Ribbon _back, _light, _front;
            float _chest;
            const int Gone = Break + 56;

            // The wall seen edge on. Each stone has its own place, half axes and tilt, from the deck to the broken crown.
            static readonly (float x, float y, float w, float h, float tilt)[] Blocks =
            {
                (.41f, .31f, .56f, .39f, -9f), (1.13f, .32f, .62f, .4f, 4f),
                (1.34f, .76f, .4f, .53f, -17f), (.66f, .83f, .66f, .51f, 14f),
                (.21f, 1.15f, .46f, .53f, -21f), (1.18f, 1.28f, .49f, .54f, 18f),
                (.78f, 1.62f, .65f, .58f, -13f), (1.4f, 1.97f, .36f, .56f, 19f),
                (.32f, 2.04f, .48f, .43f, 8f), (.89f, 2.29f, .55f, .52f, 23f),
                (.22f, 2.53f, .29f, .43f, 26f), (1.35f, 2.58f, .32f, .38f, -15f),
                (.76f, 2.77f, .38f, .54f, -19f),
            };

            // Coordinates face right, with zero where the foe comes to a stop.
            internal void Build(Vfx v, Fighter kage, WeaponLook look, float step, float stop, float chest)
            {
                _root = new GameObject("Oni Bulwark").transform;
                _root.SetParent(v.transform, false);
                _root.position = new Vector3(stop, 0f, 0f);
                _root.localScale = new Vector3(step, 1f, 1f);
                _chest = chest;
                _red = look.col;
                _hot = look.hot;
                int behind = BehindBoth(kage, 50);
                _back = new Ribbon("Oni basalt", _root, MeshKit.Alpha, behind);
                _light = new Ribbon("Oni eyes", _root, MeshKit.Additive, behind + 1);
                _front = new Ribbon("Oni jaws", _root, MeshKit.Alpha, Order + 3);

                // Grow the ribbon buffers here, including the largest shower of stone.
                _back.Begin();
                _light.Begin();
                _front.Begin();
                Mask(Clamp);
                Bulwark(Break);
                Jaws(Clamp, Vector2.zero, Vector2.right);
                Ram(Drive, Vector2.right);
                Sweep(Break);
                Splinters(Break, 0, Vector2.up, 26, 1f);
                _root.gameObject.SetActive(false);
            }

            internal void Draw(int f, Fighter kage)
            {
                if (_root == null) return;
                bool show = f >= Plant && f < Gone;
                if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
                if (!show) return;

                _back.Begin();
                _light.Begin();
                _front.Begin();
                if (f < DriveFrom) Mask(f);
                if (f >= Wall) Bulwark(f);
                if (f < Wall && kage.Sprites is { Clip: not null } view)
                {
                    Vector2 cap = _root.InverseTransformPoint(view.Weapon(1f));
                    if (f < ShoveFrom + 3) Jaws(f, _root.InverseTransformPoint(view.Weapon(0f)), cap);
                    if ((f >= Shove - 2 && f < DriveFrom) || f >= Drive - 1) Ram(f, cap);
                }
                if (f >= Break - 3 && f < Break + 14) Sweep(f);

                Splinters(Shove, f - Shove, new Vector2(-Carry, _chest + ShoveHeight), 7, .55f);
                Splinters(Drive, f - Drive, new Vector2(ShoveTravel - Carry, _chest + DriveHeight), 10, .69f);
                Splinters(Wall, f - Wall, new Vector2(.34f, _chest), 14, .85f);
                Splinters(Break, f - Break, new Vector2(.54f, _chest), 26, 1f);
                _back.End();
                _light.End();
                _front.End();
            }

            static float Ramp(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));

            static void Face(Ribbon r, Vector2 a, Vector2 b, Vector2 c, Color color) =>
                r.AddTriangle(a, b, c, color, color, color);

            static void Edge(Ribbon r, Vector2 from, Vector2 to, float a, float b, Color color)
            {
                Vector2 n = Vector2.Perpendicular((to - from).normalized);
                r.Break();
                r.Add(from - n * a, from + n * a, color, color);
                r.Add(to - n * b, to + n * b, color, color);
            }

            void Glow(Vector2 at, float width, float height, float alpha) =>
                _light.AddSoftBlob(at, width, height, _red.WithA(alpha * (GameFeel.reduceFlash ? .4f : 1f)), .08f);

            // A split crosses the same five unequal faces on the cap, in the wall and among the flying chips.
            void Piece(Ribbon r, Vector2 p, Vector2 d, Vector2 n, float heat, float fade)
            {
                Vector2 a = p - d + n * .31f, b = p - d * .26f + n, c = p + d + n * .57f;
                Vector2 e = p - d * .55f - n * .84f, k = p + d * .71f - n * .92f;
                Vector2 bend = p + d * .14f - n * .11f;
                Face(r, a, b, bend, Grey.WithA(fade));
                Face(r, b, c, bend, Stone.WithA(fade));
                Face(r, c, k, bend, Coal.WithA(fade));
                Face(r, k, e, bend, Stone.WithA(fade));
                Face(r, e, a, bend, Coal.WithA(fade));
                Face(r, a, b, b - n * .19f, Ridge.WithA(fade));
                Face(r, b, c, b - n * .09f, Grey.WithA(fade));
                if (heat <= 0f) return;
                Color red = _red.WithA(fade * heat);
                Vector2 lip = bend + d * (.08f + .11f * heat);
                Face(r, b, lip, bend, red);
                Face(r, bend, lip, k, red);
                Face(r, Vector2.Lerp(b, bend, .25f), bend, Vector2.Lerp(bend, lip, .38f), _hot.WithA(fade * heat));
            }

            /// <summary>Two halves of a carved face. The lower jaw closes with the club and the eyes narrow as he breaks guard.</summary>
            void Mask(int f)
            {
                float loom = Mathf.SmoothStep(0f, 1f, Ramp(f, Plant, ShoveFrom));
                float bite = Ramp(f, Clamp - 6, Clamp), leave = Ramp(f, ShoveFrom, DriveFrom);
                float fade = Ramp(f, Plant - 1, Plant + 8) * (1f - leave * leave);
                float size = .76f + .42f * loom;
                Vector2 centre = new(-Carry - Brace + .15f + .86f * leave * leave, 1.84f + .24f * loom - .32f * leave);
                Color black = Coal.WithA(fade), stone = Stone.WithA(fade), grey = Grey.WithA(fade), lip = Ridge.WithA(fade);
                Color red = _red.WithA(fade * (.28f + .72f * bite));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 P(float x, float y) => centre + new Vector2(s * x, y) * size;
                    Vector2 crown = P(0f, .95f), brow = P(.66f, .78f), temple = P(1.02f, .32f);
                    Vector2 cheek = P(.83f, -.32f), nose = P(0f, -.16f), bridge = P(0f, .21f);
                    Vector2 joint = P(.58f, -.71f), ear = P(1.24f, .23f);
                    // Forehead, ear and the double bevel of the horn.
                    Face(_back, crown, brow, bridge, stone);
                    Face(_back, crown, P(.25f, .73f), bridge, grey);
                    Face(_back, brow, temple, bridge, black);
                    Face(_back, temple, ear, cheek, grey);
                    Face(_back, ear, P(1.04f, .11f), cheek, black);
                    Face(_back, bridge, temple, cheek, black);
                    Face(_back, bridge, cheek, nose, black);
                    Face(_back, P(.38f, .66f), P(.93f, 1.32f), P(.83f, .49f), black);
                    Face(_back, P(.38f, .66f), P(.93f, 1.32f), P(.67f, .59f), grey);
                    Face(_back, P(.38f, .66f), P(.93f, 1.32f), P(.5f, .68f), lip);
                    Face(_back, P(.18f, .87f), P(.29f, .6f), P(.24f, .58f), red);
                    Face(_back, P(.24f, .58f), P(.29f, .6f), P(.17f, .41f), red);
                    // A heavy brow over a triangular opening.
                    Vector2 inner = P(.11f, .14f), outer = P(.79f, .43f), lower = P(.48f, .08f + .13f * leave);
                    Face(_back, P(.02f, .21f), P(.94f, .6f), P(.4f, .58f), grey);
                    Face(_back, P(.02f, .21f), P(.94f, .6f), P(.35f, .39f), lip);
                    Face(_back, inner, outer, lower, red);
                    Face(_back, inner, P(.64f, .33f), P(.41f, .15f), _hot.WithA(fade * bite));
                    Glow(P(.42f, .22f), .51f * size, .24f * size, fade * bite * .64f);
                    Face(_back, bridge, nose, P(.2f, -.09f), grey);
                    Face(_back, temple, P(.4f, -.02f), cheek, stone);
                    Face(_back, temple, P(.4f, -.02f), P(.72f, .04f), grey);
                    Face(_back, cheek, P(.4f, -.02f), joint, grey);
                    Face(_back, nose, cheek, joint, black);
                    // The tusks project above the jaw, with a red mouth between them.
                    float drop = .21f * (1f - bite * bite);
                    Vector2 chin = P(0f, -.93f - drop), tooth = P(.52f, -.57f - drop);
                    Face(_back, nose, joint, chin, black);
                    Face(_back, chin, joint, P(0f, -.69f - drop), stone);
                    Face(_back, nose, P(.57f, -.23f), P(0f, -.48f - drop), Cinder.WithA(fade));
                    Face(_back, P(0f, -.4f - drop), tooth, P(0f, -.5f - drop), red);
                    Face(_back, tooth, P(.34f, -.59f - drop), P(.67f, -.08f - drop), lip);
                    Face(_back, tooth, P(.67f, -.08f - drop), P(.49f, -.55f - drop), grey);
                    Face(_back, P(.13f, -.2f), P(.32f, -.22f), P(.28f, -.46f), grey);
                }
            }

            void Jaws(int f, Vector2 grip, Vector2 cap)
            {
                float bite = Ramp(f, Plant + 2, Clamp), fade = 1f - Ramp(f, ShoveFrom, ShoveFrom + 3);
                Vector2 d = (cap - grip).normalized, n = Vector2.Perpendicular(d);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 outwards = s * n;
                    Vector2 p = cap - d * .11f + outwards * (.22f + .42f * (1f - bite * bite));
                    Piece(_front, p, d * .29f, outwards * .15f, bite, fade);
                    Vector2 lip = p - outwards * .105f;
                    Edge(_front, lip - d * .18f, lip + d * .2f, .017f, .042f, _red.WithA(fade));
                    Face(_front, lip + d * .2f, lip + d * .1f, lip + d * .16f - outwards * .11f, _hot.WithA(fade));
                }
                Glow(cap, .61f, .46f, bite * fade * .55f);
                if (f >= Clamp) Splinters(Clamp, f - Clamp, cap, 6, .35f);
            }

            void Ram(int f, Vector2 cap)
            {
                float force = f >= DriveFrom ? 1f - Ramp(f, Wall - 4, Wall) : .74f * (1f - Ramp(f, Shove, DriveFrom));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 end = cap + new Vector2(-.1f, s * .34f);
                    Face(_front, cap + Vector2.right * .14f, cap + Vector2.right * .04f, end, Coal.WithA(force));
                    Edge(_front, cap + Vector2.right * .1f, end, .031f, .003f, _red.WithA(force));
                    Vector2 tail = end - Vector2.right * ((s > 0 ? 1.54f : 1.22f) * force);
                    Edge(_front, end, tail, .088f, .002f, Coal.WithA(force));
                    Edge(_front, end, tail, .021f, .001f, _red.WithA(force));
                }
            }

            /// <summary>The blocks lock sideways at once. The first picture of the last blow already has daylight between them.</summary>
            void Bulwark(int f)
            {
                float shock = 1f - Ramp(f, Wall, Wall + 7);
                float heat = .28f + .72f * (shock + Ramp(f, OniBulwarkArt.Wind, Break));
                float age = Mathf.Max(0f, f - Break + 1f), time = age / 60f;
                float fade = 1f - Ramp(f, Rubble, Gone);
                heat *= 1f - Ramp(age, 0f, 21f);
                Glow(new Vector2(.74f, 1.38f), 1.26f, 1.72f, .36f * heat);

                for (int i = 0; i < Blocks.Length; i++)
                {
                    var (x, y, w, h, tilt) = Blocks[i];
                    float a = KMath.Hash(i + 17), b = KMath.Hash(i + 181);
                    float sign = i % 4 == 0 ? -1f : 1f;
                    x += shock * (a - .5f) * .18f;
                    float scale = 1f;
                    if (age > 0f)
                    {
                        // The lighter pieces tumble farther. Lose speed in flight, bounce once and crumble.
                        float up = 1.1f + b * 5.4f + (y - 1.3f) * 1.4f;
                        float land = (up + Mathf.Sqrt(up * up + 60f * (y - .17f))) / 30f;
                        float bounce = Mathf.Max(0f, time - land);
                        float travel = Mathf.Min(time, land) + .48f * Mathf.Min(bounce, .22f);
                        x += sign * (4.6f + 10f * a) * travel / (1f + travel);
                        scale = (1f - .4f * Ramp(age, 1f, 16f)) * fade;
                        y = bounce > 0f ? h * scale + Mathf.Max(0f, bounce * (3.3f - 15f * bounce)) : y + time * (up - 15f * time);
                        y = Mathf.Max(h * scale, y);
                        tilt += sign * travel * 60f * (5f + 11f * b);
                    }
                    Vector2 d = KMath.Dir(tilt);
                    Piece(_back, new Vector2(x, y), d * (w * scale), Vector2.Perpendicular(d) * (h * scale), heat, fade);
                }
            }

            // A blunt stroke broadside through the wall, breaking into torn horizontal streaks.
            void Sweep(int f)
            {
                float hit = Ramp(f, Break - 4, Break), run = Ramp(f, Break, Break + 14);
                float width = hit * (1f - run), reach = -2.7f + 4.47f * hit * hit + 4f * run;
                Vector2 head = new(reach, _chest + .13f);
                Vector2 tail = new(-4.2f + 8f * run, _chest - .08f);
                Edge(_front, head, tail, .35f * width, .035f * width, Coal.WithA(.88f * width));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 tip = head + new Vector2(-.2f, s * .34f * width);
                    Vector2 end = tail + new Vector2(s * .32f, s * .15f * width);
                    Vector2 bend = Vector2.Lerp(tip, end, .31f) - Vector2.up * (s * .17f * width);
                    Edge(_front, tip, end, .04f * width, 0f, Ridge.WithA(width));
                    Edge(_front, tip, bend, .065f * width, .04f * width, _red.WithA(width));
                    Edge(_front, bend, end, .04f * width, 0f, _red.WithA(width));
                }
                Edge(_front, head, tail, .082f * width, 0f, _red.WithA(width));
                Edge(_front, head, tail, .034f * width, 0f, _hot.WithA(width));
                Glow(head, 1.46f, .46f, width * .56f);
            }

            void Splinters(int hit, int age, Vector2 at, int count, float strength)
            {
                int life = hit == Break ? 34 : 12;
                if (age < 0 || age >= life) return;
                float t = (age + 1f) / 60f, fade = 1f - Ramp(age, life * .44f, life);
                for (int i = 0; i < count; i++)
                {
                    float a = KMath.Hash(23 * hit + i), b = KMath.Hash(47 * hit + i);
                    float way = hit == Wall || i % 4 == 1 ? -1f : 1f;
                    Vector2 speed = new(way * (3f + 8f * a), -6f + 15f * b);
                    Vector2 p = at + speed * (strength * (t + .025f)) - Vector2.up * (13f * t * t);
                    if (p.y < .06f) continue;
                    Vector2 d = KMath.Dir(a * 180f + way * age * (9f + 13f * b)) * ((.05f + .11f * b) * strength * fade);
                    Piece(_front, p, d, Vector2.Perpendicular(d) * .63f, i % 3 == 0 ? fade : 0f, fade);
                }
            }

            internal void End()
            {
                if (_root != null)
                {
                    _root.gameObject.SetActive(false);
                    MeshKit.DestroySafe(_root.gameObject);
                }
                MeshKit.DestroySafe(_back?.mesh);
                MeshKit.DestroySafe(_light?.mesh);
                MeshKit.DestroySafe(_front?.mesh);
            }
        }
    }
}
