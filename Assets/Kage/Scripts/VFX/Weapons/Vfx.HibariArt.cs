using UnityEngine;
using static Kage.LarksTurnArt;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>The fork closes like an eyelid. One length of steel goes round it, pulled tight at each turn.</summary>
        internal sealed class HibariLine
        {
            const int Gone = Verdict + 26, Samples = 12;
            static readonly (int from, int hit)[] Turns = { (FirstFrom, First), (SecondFrom, Second), (ThirdFrom, Third) };
            readonly Vector2[] _corners = new Vector2[3], _normal = new Vector2[3], _miter = new Vector2[3];
            Ribbon _steel;
            Color _ink, _blue, _core;

            internal void Build(Vfx v, WeaponLook look, float side)
            {
                _ink = look.deep;
                _blue = look.col;
                _core = look.hot;
                _steel = new Ribbon("Hibari steel", v.transform, MeshKit.Alpha, Order + 3);
                _steel.renderer.transform.localScale = new Vector3(side, 1f, 1f);
                // Reserve the strip for all three sides and the two echoes of the lid.
                _steel.Begin();
                Eye(Catch);
                Triangle(Third, 1.05f);
                _steel.Begin();
                _steel.renderer.enabled = false;
            }

            internal void Draw(int f, Vector2 chest)
            {
                if (_steel?.renderer == null) return;
                bool visible = f >= OpenFork && f < Gone;
                if (_steel.renderer.enabled != visible) _steel.renderer.enabled = visible;
                if (!visible) return;
                _steel.renderer.transform.position = chest;
                _steel.Begin();
                if (f >= FirstFrom) Triangle(f, chest.y);
                if (f < Verdict) Eye(f);
                else Needle(f - Verdict);
                _steel.End();
            }

            Color Face(int layer, float life)
            {
                if (layer == 0) return _ink.WithA(life);
                if (layer == 1) return _blue.WithA(life);
                return _core.WithA(life * (GameFeel.reduceFlash ? .4f : 1f));
            }

            static float Width(int layer) => layer == 0 ? 1f : layer == 1 ? .65f : .24f;

            void Section(Vector2 p, Vector2 half, Color c) => _steel.Add(p - half, p + half, c, c);

            // Both lids meet on the bind. Their echoes ring out like the two tines of the fork.
            void Eye(int f)
            {
                int age = f - Catch;
                float close = Mathf.InverseLerp(OpenFork, Catch, f);
                float open = .44f * (1f - close * close);
                float ring = 1f - Mathf.Clamp01(age / 13f);
                float bow = -.12f + (age < 0 ? 0f : .065f * ring * Mathf.Sin(age * 1.45f));
                float tucked = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FirstFrom, First, f));
                float span = (.65f + .48f * close - .62f * tucked) * (1f - .28f * Mathf.InverseLerp(LarksTurnArt.Still, Verdict, f));
                float width = .042f + .024f * ring - .016f * tucked;
                float life = (.3f + .7f * close) * (1f - .26f * tucked);
                if (age < 0) Lid(span, bow + open, width, life);
                Lid(span, bow - open, width, life);
                if (age < 0 || ring <= 0f) return;
                for (int sign = -1; sign <= 1; sign += 2)
                    Lid(span + .32f * (1f - ring), bow + sign * (.09f + .55f * (1f - ring * ring)), .028f * ring, ring);
            }

            void Lid(float span, float bow, float width, float life)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    _steel.Break();
                    Color c = Face(layer, life);
                    for (int j = 0; j <= 20; j++)
                    {
                        float x = j * .1f - 1f, profile = 1f - x * x;
                        Section(new Vector2(span * x, bow * profile), Vector2.up * (width * Width(layer) * profile), c);
                    }
                }
            }

            void Triangle(int f, float height)
            {
                float tight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LarksTurnArt.Still, Verdict - 1, f));
                float scale = 1f - .22f * tight;
                _corners[0] = Vector2.up * (1.6f * scale);
                _corners[1] = new Vector2(1.62f, .18f - height) * scale;
                _corners[2] = new Vector2(-1.62f, .18f - height) * scale;
                for (int i = 0; i < 3; i++)
                    _normal[i] = Vector2.Perpendicular((_corners[(i + 1) % 3] - _corners[i]).normalized);
                // Bisect the angle. Both sides share this very section, even as the steel trembles.
                for (int i = 0; i < 3; i++)
                {
                    Vector2 bisect = _normal[i] + _normal[(i + 2) % 3];
                    _miter[i] = bisect / Vector2.Dot(bisect, _normal[i]);
                }
                if (f >= Verdict)
                {
                    for (int i = 0; i < 3; i++) Snap(i, f - Verdict);
                    return;
                }

                float width = .035f + .016f * tight;
                for (int layer = 0; layer < 3; layer++)
                {
                    _steel.Break();
                    Color c = Face(layer, 1f);
                    for (int i = 0; i < 3; i++)
                    {
                        var (from, hit) = Turns[i];
                        if (f <= from) break;
                        int next = (i + 1) % 3;
                        float drawn = Mathf.InverseLerp(from, hit, f);
                        float age = Mathf.Max(0, f - hit);
                        float recoil = Mathf.Exp(-.16f * age);
                        float vibration = (.056f * recoil + .01f) * Mathf.Sin(age * 1.32f) * (1f - tight);
                        float w = width * Width(layer);
                        if (i == 0) Section(_corners[0], _miter[0] * w, c);
                        for (int j = 1; j <= Samples; j++)
                        {
                            float u = j / (float)Samples, t = u * drawn;
                            if (t >= 1f)
                            {
                                Section(_corners[next], _miter[next] * w, c);
                                continue;
                            }
                            Vector2 p = Vector2.Lerp(_corners[i], _corners[next], t);
                            p += _normal[i] * (vibration * Mathf.Sin(Mathf.PI * t));
                            float head = Mathf.Clamp01((1f - u) * 5f);
                            float bite = 1f + recoil * .84f * Mathf.Clamp01((u - .55f) * 3f);
                            Section(p, _normal[i] * (w * bite * (drawn < 1f ? head : 1f)), c);
                        }
                    }
                }
            }

            // Leave a gap at every hinge on the very frame of the blow. The lower edge skips along the deck.
            void Snap(int i, int age)
            {
                float t = (age + 1f) / (Gone - Verdict), fly = t * (2f - t);
                Vector2 a = _corners[i], b = _corners[(i + 1) % 3];
                Vector2 middle = (a + b) * .5f;
                middle += _normal[i] * (fly * (i == 1 ? .24f : 1.32f));
                middle.y += .32f * Mathf.Sin(Mathf.PI * t);
                Vector2 half = KMath.Rot((b - a) * (.5f * (1f - fly)), fly * (i == 1 ? 9f : 35f));
                Stroke(middle - half, middle + half, .058f * (1f - t), 1f - t * t);
            }

            void Needle(int age)
            {
                if (age >= 14) return;
                float t = age / 14f, left = 1f - t;
                Vector2 at = Vector2.down * .12f;
                Stroke(at + Vector2.right * (1.35f - 3.23f * t), at - Vector2.right * (1.58f + .3f * (1f - left * left)),
                    .093f * left, 1f - t * t);
            }

            void Stroke(Vector2 a, Vector2 b, float width, float life)
            {
                Vector2 n = Vector2.Perpendicular((b - a).normalized) * width;
                for (int layer = 0; layer < 3; layer++)
                {
                    _steel.Break();
                    Color c = Face(layer, life);
                    Section(a, Vector2.zero, c);
                    Section(Vector2.Lerp(a, b, .33f), n * Width(layer), c);
                    Section(Vector2.Lerp(a, b, .68f), n * Width(layer) * .71f, c);
                    Section(b, Vector2.zero, c);
                }
            }

            internal void End()
            {
                if (_steel?.renderer != null)
                {
                    _steel.renderer.enabled = false;
                    MeshKit.DestroySafe(_steel.renderer.gameObject);
                }
                MeshKit.DestroySafe(_steel?.mesh);
            }
        }
    }
}
