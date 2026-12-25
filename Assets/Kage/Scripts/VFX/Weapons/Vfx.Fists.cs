using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The shapes of Kage's bare hands (docs/weapon-vfx/fists.md): air, bone and dust. Pressure is always a bowed plate seen from its edge: a cone of them off
    /// a fist, a crescent off a shin, two back to back for a palm's parry. Flat pieces with a hard edge in alpha blend, a white core, a bone body, a warm grey
    /// shade and an ink rim. A piece flattens, parts, is eaten or lies down; none only grows and fades. <see cref="FistsFx"/> says when. Times are frames of
    /// 1/60 s, sizes metres.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color FistsWhite = Color.white, FistsBone = KMath.Hex("#f4efe4"), FistsBody = KMath.Hex("#d8d1c3"), FistsGrey = KMath.Hex("#a89f92"),
            FistsInk = KMath.Hex("#17120f");

        // Pressure over both fighters, what cracks over it, the star over all of it. The far half of a ring, the dust and the vacuum lie behind both.
        const int FistsFront = Order + 30, FistsOver = Order + 36, FistsTop = Order + 60, FistsFloor = Order - 20, FistsUnder = 40;
        const float FistsLine = 0.013f;

        /// <summary>What one move has put into the air. Its pieces thin out together, in 8 frames, when the move is broken off.</summary>
        public sealed class FistsBreath
        {
            const float Frames = 8f;
            float _gone;
            bool _cut;
            /// <summary>The boards under him: a plate that is driven down flattens on them.</summary>
            public float Floor = float.MinValue;
            /// <summary>1 while the move stands, to 0.</summary>
            public float Left => 1f - _gone;
            /// <summary>The move is over: its windup's signs stop. What has left his hands plays on.</summary>
            public bool Over { get; private set; }
            public void End() => Over = true;
            public void Cut() { Over = true; _cut = true; }
            public void Clear() { Over = true; _gone = 1f; }
            /// <summary>Nobody steps it from now on: what was thinning is gone, the rest plays to its end.</summary>
            public void Drop() { if (_cut) _gone = 1f; }
            public void Step(float seconds) { if (_cut) _gone = Mathf.Min(1f, _gone + seconds * 60f / Frames); }
        }

        /// <summary>A place and a way: x runs along the blow, y across it and always up for a level blow, so a blow to the left is the mirrored picture of one to the right.</summary>
        readonly struct FistsFrame
        {
            readonly Vector2 _o, _x, _y;
            readonly float _floor;
            public FistsFrame(Vector2 at, Vector2 dir, float facing, FistsBreath breath = null)
            {
                _floor = breath?.Floor ?? float.MinValue;
                _o = at;
                _x = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(facing, 0f);
                _y = new Vector2(-_x.y, _x.x) * (facing < 0f ? -1f : 1f);
            }
            FistsFrame(Vector2 o, Vector2 x, Vector2 y, float floor) { _o = o; _x = x; _y = y; _floor = floor; }
            public Vector2 At(float x, float y)
            {
                var p = _o + _x * x + _y * y;
                if (p.y < _floor) p.y = _floor;
                return p;
            }
            public FistsFrame Moved(float x, float y) => new(_o + _x * x + _y * y, _x, _y, _floor);
            public FistsFrame Turned(float deg)
            {
                float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
                return new FistsFrame(_o, _x * c + _y * s, _y * c - _x * s, _floor);
            }
        }

        static float FistsSeed() => Random.value * 97f;
        static float FistsOut(float t) => KMath.Apply(Ease.OutCubic, t);
        static float FistsSnap(float t) => KMath.Apply(Ease.OutExpo, t);

        /// <summary>A piece of <paramref name="frames"/> frames on real time, so it opens through the hit-stop its own blow sets off.</summary>
        void FistsPiece(string name, int order, float frames, FistsBreath breath, System.Action<Ribbon, float, float> draw)
        {
            Dyn(name, MeshKit.Alpha, order, frames / 60f, true, (rib, u) =>
            {
                float left = breath?.Left ?? 1f;
                if (left > 0.01f) draw(rib, u * frames, left);
            });
        }

        // =====================================================================================
        //  THE PIECES
        // =====================================================================================
        /// <summary>
        /// One plate of pressure from its edge, across the way at <paramref name="x"/>: <paramref name="half"/> to each side, <paramref name="thick"/> in its middle,
        /// its ends bowed back by <paramref name="bow"/>. <paramref name="keep"/> 1 to 0 eats it from both ends. <paramref name="side"/> -1 bows it the other way.
        /// </summary>
        static void FistsPlate(Ribbon rib, in FistsFrame f, float x, float half, float bow, float thick, float keep, Color body, Color core, float side = 1f)
        {
            if (keep <= 0.05f || half <= 0.01f || thick <= 0.002f) return;
            const int seg = 16;
            // a stout plate has a stout line: it has to stand on a foe that flashes white
            float line = FistsLine * Mathf.Clamp01(thick / 0.03f) * (1.15f + 0.75f * Mathf.Clamp01((thick - 0.05f) / 0.09f));
            for (int layer = 0; layer < 4; layer++)
            {
                float l = layer == 0 ? line : 0f;
                Color c = layer == 0 ? FistsInk : layer == 1 ? body : layer == 2 ? FistsGrey : core;
                float front = layer == 2 ? 0.62f : 0.04f, back = layer == 2 ? 1f : 0.32f;           // the shaded back, the lit front edge
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float r = -1f + 2f * i / seg, p = r * keep;
                    float w = thick * Mathf.Pow(Mathf.Max(0f, 1f - r * r), 0.62f);
                    float xx = x - side * bow * p * p, y = half * p + (i == 0 ? -l : i == seg ? l : 0f) * 2.2f;
                    if (layer >= 2) rib.Add(f.At(xx - side * w * front, y), f.At(xx - side * w * back, y), c, c);
                    else rib.Add(f.At(xx + side * l, y), f.At(xx - side * (w + l), y), c, c);
                }
                rib.Break();
            }
        }

        /// <summary>A chain of points as one tapered band with its outline: the splinters of a ring, the arcs of the vacuum. <paramref name="lead"/> puts its weight at its end.</summary>
        static void FistsArc(Ribbon rib, in FistsFrame f, float centre, float half, float r, float depth, float thick, int steps, Color col, bool lead)
        {
            if (thick <= 0.002f || half <= 0.5f) return;
            float line = FistsLine * Mathf.Clamp01(thick / 0.03f);
            Vector2 P(int i)
            {
                float a = (centre + half * (-1f + 2f * i / steps)) * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(a) * r * depth, Mathf.Sin(a) * r);
            }
            for (int layer = 0; layer < 2; layer++)
            {
                float l = layer == 0 ? line : 0f;
                Color c = layer == 0 ? FistsInk : col;
                rib.Break();
                for (int i = 0; i <= steps; i++)
                {
                    float s = i / (float)steps;
                    Vector2 at = P(i), along = (P(Mathf.Min(steps, i + 1)) - P(Mathf.Max(0, i - 1))).normalized, n = new(-along.y, along.x);
                    float w = thick * 0.5f * (lead ? s < 1f ? Mathf.Pow(s, 0.8f) : 0.35f : 1f - 0.92f * Mathf.Abs(2f * s - 1f)) + l;
                    at += along * (i == 0 ? -l : i == steps ? l : 0f) * 1.8f;
                    rib.Add(f.At(at.x + n.x * w, at.y + n.y * w), f.At(at.x - n.x * w, at.y - n.y * w), c, c);
                }
                rib.Break();
            }
        }

        /// <summary>A hard triangle with its outline: base at (<paramref name="x"/>, 0), half as wide as <paramref name="wide"/>, its point <paramref name="reach"/> along the way (negative: back).</summary>
        static void FistsWedge(Ribbon rib, in FistsFrame f, float x, float wide, float reach, Color col)
        {
            if (wide <= 0.002f || Mathf.Abs(reach) <= 0.004f) return;
            float l = 0.011f * Mathf.Clamp01(wide / 0.02f), s = Mathf.Sign(reach);
            rib.AddTriangle(f.At(x - s * l, wide + l * 1.1f), f.At(x - s * l, -wide - l * 1.1f), f.At(x + reach + s * l * 3.5f, 0f), FistsInk, FistsInk, FistsInk);
            rib.AddTriangle(f.At(x, wide), f.At(x, -wide), f.At(x + reach, 0f), col, col, col);
        }

        /// <summary>
        /// A jagged crack in the air, <paramref name="length"/> metres: from its root to its point in two frames, a breath still, then the root runs after the point.
        /// </summary>
        static void FistsCrack(Ribbon rib, in FistsFrame f, float t, float frames, float length, float seed, float left)
        {
            const int seg = 5;
            float q = t / frames;
            if (q < 0f || q >= 1f) return;
            float grow = Mathf.Clamp01((t + 1f) / 2f), lost = KMath.Smooth01((q - 0.38f) / 0.62f), from = lost * seg, to = grow * seg;
            if (to - from < 0.05f) return;
            Vector2 Corner(int i)
            {
                float x = 0.1f * length;
                for (int k = 1; k <= i; k++) x += length * Mathf.Lerp(0.13f, 0.25f, Hash(k, seed));
                float y = i == 0 ? 0f : (i % 2 == 1 ? 1f : -1f) * length * Mathf.Lerp(0.035f, 0.1f, Hash(i + 9, seed)) * (i < seg ? 1f : 0.2f);
                return new Vector2(x, y);
            }
            Vector2 On(float m)
            {
                int i = Mathf.Min(seg - 1, (int)m);
                return Vector2.Lerp(Corner(i), Corner(i + 1), m - i);
            }
            float Wide(float m) => length * 0.056f * Mathf.Pow(Mathf.Max(0f, 1f - m / seg), 0.8f) * (from > 0f ? Mathf.Min(1f, (m - from) * 1.6f + 0.15f) : 1f) * (1f - 0.45f * lost) * left;
            for (int layer = 0; layer < 2; layer++)
            {
                float l = layer == 0 ? FistsLine * Mathf.Min(1f, left * 2f) : 0f;
                Color c = layer == 0 ? FistsInk : FistsWhite;
                for (int i = (int)from; i < seg && i < to; i++)
                {
                    float a = Mathf.Max(from, i), b = Mathf.Min(to, i + 1);
                    if (b - a < 0.02f) continue;
                    Vector2 p = On(a), r = On(b), d = (r - p).normalized, n = new(-d.y, d.x);
                    float w0 = Wide(a) + l, w1 = Wide(b) + l;
                    p -= d * l;
                    r += d * l;
                    rib.Break();
                    rib.Add(f.At(p.x + n.x * w0, p.y + n.y * w0), f.At(p.x - n.x * w0, p.y - n.y * w0), c, c);
                    rib.Add(f.At(r.x + n.x * w1, r.y + n.y * w1), f.At(r.x - n.x * w1, r.y - n.y * w1), c, c);
                }
            }
            rib.Break();
        }

        // =====================================================================================
        //  THE WINDUP
        // =====================================================================================
        /// <summary>
        /// The windup's sign on a limb: a heavy blow's four hard points close on it, and in the last frames before contact three arcs of a ring snap shut round it,
        /// behind both fighters. <paramref name="until"/> gives the frames left to the contact as the drawing has it, 0 or less once it is there.
        /// </summary>
        public void FistsDraw(Fighter f, FistsBreath breath, System.Func<float> until, float size, bool heavy, float lead)
        {
            if (f == null || f.rig == null) return;
            float shut = heavy ? 4f : 3f;
            Track("FistsVacuum", MeshKit.Alpha, BehindBoth(f, FistsUnder), 4f, (rib, _) =>
            {
                if (breath.Over || f == null || f.rig == null) return false;
                float left = until();
                if (left <= 0f) return false;
                float q = 1f - left / shut;
                if (q < 0f) return true;
                var frame = new FistsFrame(FistsLimb(f), new Vector2(f.facing, 0f), f.facing);
                float r = size * Mathf.Lerp(1f, 0.2f, q * q);
                for (int i = 0; i < 3; i++)
                    FistsArc(rib, frame, i * 120f + 30f + q * 50f, Mathf.Lerp(44f, 30f, q), r, 0.45f, size * Mathf.Lerp(0.06f, 0.2f, q), 10, FistsWhite, true);
                return true;
            });
            if (!heavy || lead < 5f) return;
            Track("FistsPoints", MeshKit.Alpha, FistsFront, 4f, (rib, _) =>
            {
                if (breath.Over || f == null || f.rig == null) return false;
                float left = until() - 2f;
                if (left <= 0f) return false;
                float q = Mathf.Clamp01(1f - left / Mathf.Min(10f, lead - 2f));
                if (q <= 0f) return true;
                var frame = new FistsFrame(FistsLimb(f), new Vector2(f.facing, 0f), f.facing).Turned(25f + 40f * q);
                float r = size * Mathf.Lerp(0.42f, 0.13f, q * q), length = size * 0.3f * Mathf.Clamp01(q * 4f + 0.3f);
                for (int i = 0; i < 4; i++) FistsWedge(rib, frame.Turned(i * 90f), r + length, size * 0.075f, -length, FistsWhite);
                return true;
            });
        }

        /// <summary>Air drawn into a hand: the same three arcs shut on it once, wherever it moves. Behind both fighters.</summary>
        public void FistsGather(Fighter f, float size, float frames, FistsBreath breath) =>
            FistsPiece("FistsVacuum", BehindBoth(f, FistsUnder), frames, breath, (rib, t, left) =>
            {
                if (f == null || f.rig == null) return;
                float q = t / frames;
                var frame = new FistsFrame(FistsLimb(f), new Vector2(f.facing, 0f), f.facing);
                for (int i = 0; i < 3; i++)
                    FistsArc(rib, frame, i * 120f - 20f + q * 50f, Mathf.Lerp(44f, 30f, q), size * Mathf.Lerp(1f, 0.2f, q * q), 0.45f, size * Mathf.Lerp(0.05f, 0.17f, q) * left, 10, FistsBone, true);
            });

        /// <summary>The fist, boot or knee that strikes, as his drawing has it.</summary>
        internal static Vector2 FistsLimb(Fighter f) => f.Sprites != null ? f.Sprites.Contact : f.rig.World(B.HandN, Vector2.zero);

        // =====================================================================================
        //  THE BLOWS
        // =====================================================================================
        /// <summary>
        /// The shock-cone off the knuckles: <paramref name="count"/> plates along the blow, the widest first, clear air between them. They lose their bow as they go and
        /// the last run into the first. <paramref name="wide"/> above 1 with 2 plates is a palm's: broad and already flat. <paramref name="stout"/>: how thick they are.
        /// </summary>
        public void FistsCone(Vector2 at, Vector2 dir, float facing, float size, int count, float frames, FistsBreath breath, float wide = 1f, float stout = 1f)
        {
            var f = new FistsFrame(at, dir, facing, breath);
            FistsPiece("FistsCone", FistsFront, frames, breath, (rib, t, left) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float g = count > 1 ? i / (count - 1f) : 1f, late = (1f - g) * 1.2f, own = t - late, q = own / (frames - late);
                    if (own < 0f || q >= 1f) continue;
                    float x = size * Mathf.Lerp(0.02f + 0.1f * g, Mathf.Lerp(0.16f, 1f, g), FistsOut(q * 1.35f));
                    x = Mathf.Lerp(x, size * 0.94f, KMath.Smooth01((q - 0.45f) / 0.55f) * (1f - g) * 0.8f);
                    float half = size * wide * Mathf.Lerp(0.14f, 0.47f, g) * Mathf.Lerp(0.45f, 1f, FistsSnap(q * 1.6f + 0.08f));
                    float bow = half * Mathf.Lerp(0.95f, 0.1f, KMath.Smooth01(q * 1.35f)) / (wide * wide);
                    float thick = size * stout * Mathf.Lerp(0.075f, 0.135f, g) * (1f - KMath.Smooth01((q - 0.1f) / 0.9f)) * left;
                    FistsPlate(rib, f, x, half, bow, thick, 1f - KMath.Smooth01((q - 0.5f) / 0.5f), g > 0.4f ? FistsBody : FistsGrey, q < 0.6f ? FistsWhite : FistsBone);
                }
            });
        }

        /// <summary>
        /// A kick's pressure crescent: heavy at the boot, a horn trailing behind it on the side <paramref name="horn"/> (1 above, -1 below), a smaller one after it.
        /// It runs off the shin along the blow and is eaten from the horn.
        /// </summary>
        public void FistsShin(Vector2 at, Vector2 dir, float facing, float size, float horn, float frames, FistsBreath breath, float wait = 0f)
        {
            var f = new FistsFrame(at, dir, facing, breath);
            FistsPiece("FistsShin", FistsFront, frames + wait, breath, (rib, t, left) =>
            {
                for (int k = 0; k < 2; k++)
                {
                    float late = k * 1.4f, own = t - wait - late, q = own / (frames - late);
                    if (own < 0f || q >= 1f) continue;
                    const float a0 = -42f, a1 = 62f;
                    const int seg = 18;
                    float scale = size * (k == 0 ? 1f : 0.62f), r = scale * Mathf.Lerp(0.56f, 0.72f, FistsOut(q));
                    float cx = size * (Mathf.Lerp(0f, 0.42f, FistsOut(q)) - 0.17f * k) - r * 0.93f;
                    float open = FistsSnap((own + 1.2f) / 3.2f), eaten = KMath.Smooth01((q - 0.3f) / 0.7f);
                    float thick = scale * 0.19f * (1f - 0.6f * q * q) * left;
                    float lo = Mathf.Lerp(a0, a0 + 30f, eaten), hi = Mathf.Lerp(a0 + 24f, a1, open) - (a1 - a0 - 36f) * eaten;
                    if (hi - lo < 3f || thick <= 0.002f) continue;
                    float line = FistsLine * Mathf.Clamp01(thick / 0.03f);
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float l = layer == 0 ? line : 0f;
                        Color c = layer == 0 ? FistsInk : layer == 1 ? k == 0 ? FistsBody : FistsGrey : k == 0 && q < 0.6f ? FistsWhite : FistsBone;
                        rib.Break();
                        for (int i = 0; i <= seg; i++)
                        {
                            float s = i / (float)seg, w = thick * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.66f))), 0.8f);
                            float a = (Mathf.Lerp(lo, hi, s) * Mathf.Deg2Rad + (i == 0 ? -l : i == seg ? l : 0f) / r * 1.8f) * horn;
                            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                            float outer = layer == 2 ? r - w * 0.06f : r + l, inner = layer == 2 ? r - w * 0.42f : r - w - l;
                            rib.Add(f.At(cx + cos * outer, sin * outer), f.At(cx + cos * inner, sin * inner), c, c);
                        }
                        rib.Break();
                    }
                }
            });
        }

        // =====================================================================================
        //  THE CONTACT
        // =====================================================================================
        /// <summary>The knuckle star: four hard points, the long one along the blow, each frame narrower. Three frames and it is gone.</summary>
        public void FistsStar(Vector2 at, Vector2 dir, float facing, float size, FistsBreath breath, float lean = 14f)
        {
            var f = new FistsFrame(at, dir, facing, breath).Turned(lean);
            FistsPiece("FistsStar", FistsTop, 3f, breath, (rib, t, left) => FistsStarShape(rib, f, t, size * left));
            // the light of it, in the colour of bone
            if (GameFeel.reduceFlash) return;
            Dyn("FistsStarLight", AddHDR(1.6f), FistsTop + 1, 3f / 60f, true, (rib, u) =>
                rib.AddSoftBlob(at, size * (0.52f - 0.22f * u), size * (0.52f - 0.22f * u), FistsBone.WithA(0.42f * (1f - u)), 0f));
        }

        static void FistsStarShape(Ribbon rib, in FistsFrame f, float t, float size)
        {
            if (size <= 0.02f) return;
            int frame = Mathf.Clamp((int)(t + 0.25f), 0, 2);
            float reach = frame == 0 ? 1f : frame == 1 ? 1.12f : 1.2f, waist = frame == 0 ? 0.2f : frame == 1 ? 0.12f : 0.055f;
            for (int layer = 0; layer < 3; layer++)
            {
                Color c = layer == 0 ? FistsInk : layer == 1 ? FistsBone : FistsWhite;
                float tip = layer == 0 ? 0.04f : 0f, rim = layer == 0 ? 0.017f : 0f, inner = size * waist * (layer == 2 ? 0.5f : 1f) + rim;
                for (int i = 0; i < 4; i++)
                {
                    float length = size * (i == 0 ? 1f : 0.62f) * reach * (layer == 2 ? 0.62f : 1f) + tip;
                    var arm = f.Turned(i * 90f);
                    float w = inner * 0.7071f;
                    rib.AddTriangle(arm.At(length, 0f), arm.At(w, w), arm.At(w, -w), c, c, c);
                    rib.AddTriangle(arm.At(0f, 0f), arm.At(w, -w), arm.At(w, w), c, c, c);
                }
            }
        }

        /// <summary>
        /// The ring that cracks outwards round the blow after contact: six angular splinters, the near three before the fighters, the far three in shade behind them. They
        /// shorten and turn thin as they go. A heavy blow has only the far half: before the two its plates are enough.
        /// </summary>
        public void FistsRing(Fighter f, Vector2 at, Vector2 dir, float size, float frames, FistsBreath breath, bool whole = true)
        {
            var frame = new FistsFrame(at, dir, f.facing, breath);
            float seed = FistsSeed();
            for (int half = whole ? 0 : 1; half < 2; half++)
            {
                bool near = half == 0;
                FistsPiece("FistsRing", near ? FistsFront : BehindBoth(f, FistsUnder), frames, breath, (rib, t, left) =>
                {
                    float q = t / frames, r = size * Mathf.Lerp(0.36f, 0.86f, FistsSnap((q + 0.06f) * 0.8f)), thick = size * 0.1f * (1f - KMath.Smooth01(q)) * left;
                    float own = near ? seed : seed + 5f;
                    for (int i = 0; i < 3; i++)
                    {
                        float centre = (near ? 180f : 0f) + (i - 1) * 58f + (Hash(i, own) - 0.5f) * 16f;
                        float span = 27f * Mathf.Lerp(1f, 0.45f, KMath.Smooth01(q * 1.1f)) * Mathf.Lerp(0.75f, 1f, Hash(i + 4, own));
                        FistsArc(rib, frame, centre, span, r * Mathf.Lerp(0.95f, 1.12f, Hash(i + 8, own) * KMath.Smooth01(q * 2f)), 0.42f, thick, 4,
                            near ? q < 0.4f ? FistsWhite : FistsBone : FistsGrey, false);
                    }
                });
            }
        }

        /// <summary>The air cracks, once: <paramref name="count"/> jagged lines from the contact, one ahead over the foe, one down, the third back past Kage.</summary>
        public void FistsCracks(Vector2 at, Vector2 dir, float facing, float size, int count, float frames, FistsBreath breath)
        {
            var f = new FistsFrame(at, dir, facing, breath);
            float seed = FistsSeed(), ahead = dir.y > 0.5f * dir.magnitude ? -1f : 1f;          // over a blow that goes up they lean away from Kage
            FistsPiece("FistsCracks", FistsOver, frames, breath, (rib, t, left) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float lean = (i == 0 ? 42f : i == 1 ? -70f : 118f) * ahead + (Hash(i, seed) - 0.5f) * 22f;
                    FistsCrack(rib, f.Turned(lean), t, frames - i, size * (i == 0 ? 1f : i == 1 ? 0.78f : 0.7f), seed + i * 3f, left);
                }
            });
        }

        /// <summary>Splinters of bone thrown along the blow: fast at first, then slow and falling, tumbling, thin at the end.</summary>
        public void FistsChips(Vector2 at, Vector2 dir, float facing, int count, float speed, float frames, float floorY, FistsBreath breath)
        {
            float seed = FistsSeed(), way = KMath.Ang(dir.sqrMagnitude > 1e-6f ? dir : new Vector2(facing, 0f));
            FistsPiece("FistsChips", FistsOver, frames, breath, (rib, t, left) =>
            {
                if (t < 4f) return;                 // the star and the plates have opened by then
                float s = t / 60f, q = t / frames;
                for (int i = 0; i < count; i++)
                {
                    float a = way + (Hash(i, seed) - 0.42f) * 84f * (facing < 0f ? -1f : 1f), v = speed * Mathf.Lerp(0.45f, 1f, Hash(i + 11, seed));
                    Vector2 p = Thrown(at, KMath.Dir(a) * v + Vector2.up * 0.8f, s, 5.5f, 7f, floorY + 0.02f);
                    float big = Mathf.Lerp(0.05f, 0.085f, Hash(i + 23, seed)) * (1f - q * q) * left, spin = Hash(i + 31, seed) * 360f + t * Mathf.Lerp(9f, 21f, Hash(i + 5, seed));
                    var f = new FistsFrame(p, KMath.Dir(spin), 1f);
                    FistsWedge(rib, f, -big * 0.5f, big * 0.5f * Mathf.Abs(Mathf.Cos(t * 0.33f + i)), big * 1.7f, i % 3 == 0 ? FistsGrey : FistsBone);
                }
            });
        }

        /// <summary>
        /// A blow on a guard: no star. The plate meets the guard flat and splits on it; its halves slide up and down it and curl back at him, with a few short points.
        /// </summary>
        public void FistsSlap(Vector2 at, Vector2 dir, float facing, float size, float frames, FistsBreath breath)
        {
            var f = new FistsFrame(at, dir, facing, breath);
            FistsPiece("FistsSlap", FistsFront, frames, breath, (rib, t, left) =>
            {
                float q = t / frames, go = FistsSnap((t + 0.8f) / 5f), keep = 1f - KMath.Smooth01((q - 0.45f) / 0.55f);
                float half = size * 0.31f * Mathf.Lerp(0.6f, 1f, go), thick = size * 0.115f * (1f - KMath.Smooth01(q) * 0.8f) * left;
                for (int s = -1; s <= 1; s += 2)
                    FistsPlate(rib, f.Moved(-size * 0.2f * KMath.Smooth01(q * 1.2f), s * size * Mathf.Lerp(0.2f, 0.46f, go)).Turned(s * Mathf.Lerp(4f, 34f, KMath.Smooth01(q * 1.3f))),
                        0f, half * (s > 0 ? 1f : 0.82f), half * Mathf.Lerp(0.06f, 0.5f, q), thick, keep, FistsGrey, q < 0.5f ? FistsWhite : FistsBone);
                float p = t / 7f;
                if (p >= 1f) return;
                for (int i = 0; i < 3; i++)
                    FistsWedge(rib, f.Turned(180f + (i - 1) * 40f), size * Mathf.Lerp(0.16f, 0.36f, FistsOut(p)), size * 0.035f * (1f - p) * left, size * 0.2f * (1f - p * p), FistsWhite);
            });
        }

        // =====================================================================================
        //  THE PARRY
        // =====================================================================================
        /// <summary>
        /// The palm's flat clap, before his hands at <paramref name="at"/>: a disc of pressure from its edge, slammed open in two frames. The large plate goes on to the
        /// attacker, a small one stays at his palm, a perfect parry sends a third after the first. Two points spring forward off the rim. Nothing of it goes back over Kage.
        /// </summary>
        public void FistsClap(Vector2 at, float facing, float size, int plates, float frames, FistsBreath breath)
        {
            var f = new FistsFrame(at, new Vector2(facing, 0f), facing, breath);
            FistsPiece("FistsClap", FistsFront, frames, breath, (rib, t, left) =>
            {
                for (int i = 0; i < plates; i++)
                {
                    float late = i == 2 ? 2.5f : 0f, own = t - late, q = own / (frames - late);
                    if (own < 0f || q >= 1f) continue;
                    float scale = i == 0 ? 0.62f : i == 1 ? 1f : 0.7f, open = FistsSnap((own + 1f) / 3f), go = FistsOut((q - 0.08f) / 0.92f);
                    float x = size * (i == 0 ? 0.03f * go : i == 1 ? 0.1f + 0.4f * go : 0.06f + 0.22f * go);
                    float half = size * 0.5f * scale * open, bow = half * Mathf.Lerp(0.05f, 0.5f, KMath.Smooth01(q * 1.2f));
                    FistsPlate(rib, f, x, half, bow, size * 0.13f * scale * (1f - 0.8f * KMath.Smooth01(q)) * left, 1f - KMath.Smooth01((q - 0.45f) / 0.55f),
                        i == 0 ? FistsGrey : FistsBody, FistsWhite, i == 0 ? -1f : 1f);
                }
                float p = t / 7f;
                if (p >= 1f) return;
                for (int s = -1; s <= 1; s += 2)
                    FistsWedge(rib, f.Moved(size * 0.16f, 0f).Turned(s * 62f), size * Mathf.Lerp(0.5f, 0.68f, FistsOut(p)), size * 0.045f * (1f - 0.6f * p) * left, size * 0.24f * (1f - p * p), FistsWhite);
            });
        }

        /// <summary>A perfect parry's edge catching the light: a thin bone glow along the disc for three frames. Nothing with flashes reduced.</summary>
        public void FistsEdgeLight(Vector2 at, Vector2 toward, float facing, float size)
        {
            if (GameFeel.reduceFlash) return;
            var f = new FistsFrame(at, toward, facing);
            Dyn("FistsEdgeLight", AddHDR(1.8f), FistsTop + 1, 4f / 60f, true, (rib, u) =>
            {
                Color hot = FistsBone.WithA(0.6f * (1f - u)), clear = FistsBone.WithA(0f);
                float half = size * 0.66f, w = size * 0.11f * (1f - 0.5f * u);
                for (int s = -1; s <= 1; s += 2)
                {
                    rib.Break();
                    for (int i = 0; i <= 10; i++)
                    {
                        float y = -1f + 0.2f * i, ww = w * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                        rib.Add(f.At(s * ww, y * half), f.At(0f, y * half), clear, hot);
                    }
                    rib.Break();
                }
            });
        }

        /// <summary>Iron Guard locks: the air before his forearms is pressed into a wall, a tall plate and a shorter one behind it that stand where they are and flatten.</summary>
        public void FistsBrace(Vector2 at, float facing, float size, float frames, FistsBreath breath)
        {
            var f = new FistsFrame(at, new Vector2(facing, 0f), facing);
            FistsPiece("FistsBrace", FistsFront, frames, breath, (rib, t, left) =>
            {
                float q = t / frames;
                for (int k = 0; k < 2; k++)
                {
                    float open = FistsSnap((t + 1f - k * 1.5f) / 4f), half = size * (k == 0 ? 0.36f : 0.52f) * open;
                    FistsPlate(rib, f, size * ((k == 0 ? 0.12f : 0.3f) + 0.08f * FistsOut(q)), half, half * Mathf.Lerp(0.6f, 0.06f, KMath.Smooth01(q * 1.5f)),
                        size * (k == 0 ? 0.08f : 0.12f) * (1f - KMath.Smooth01((q - 0.15f) / 0.85f)) * left, 1f - KMath.Smooth01((q - 0.45f) / 0.55f), k == 0 ? FistsGrey : FistsBody, FistsWhite);
                }
            });
        }

        // =====================================================================================
        //  THE FEET
        // =====================================================================================
        /// <summary>
        /// Dust at a foot, in one outline: lobes thrown along <paramref name="way"/> (0: to both sides, a ring from the side), round where they are kicked up; they run out along
        /// the floor and lie down into streaks. Behind both fighters.
        /// </summary>
        public void FistsDust(Fighter f, Vector2 foot, float way, float size, int lobes, float frames, FistsBreath breath = null, float wait = 0f)
        {
            float seed = FistsSeed();
            FistsPiece("FistsDust", BehindBoth(f, FistsUnder - 10), frames + wait, breath, (rib, t, left) =>
            {
                t -= wait;
                if (t < 0f) return;
                const int seg = 10;
                float q = t / frames, run = FistsOut(q * 1.2f), pop = FistsSnap(q * 2.4f), lie = KMath.Smooth01((q - 0.22f) / 0.78f);
                float flat = Mathf.Pow(Mathf.Max(0f, 1f - lie), 0.8f) * left, few = Mathf.Lerp(1.65f, 1f, Mathf.InverseLerp(3f, 9f, lobes));
                // all the ink, then all the grey, then all the light: the lobes are one cloud
                for (int layer = 0; layer < 3; layer++)
                    for (int i = 0; i < lobes; i++)
                    {
                        float h = Hash(i, seed), s = way == 0f ? i % 2 == 1 ? 1f : -1f : way * (i % 4 == 3 ? -0.4f : 1f);
                        float far = size * Mathf.Lerp(0.16f, 1f, way == 0f ? (i / 2 + h) / (lobes * 0.5f) : (i + h) / lobes);
                        float big = size * Mathf.Lerp(0.15f, 0.24f, Hash(i + 5, seed)) * (1.1f - 0.5f * far / size) * few;
                        float rx = big * Mathf.Lerp(0.5f, 1f, pop) * Mathf.Lerp(1f, 1.25f, lie), ry = big * Mathf.Lerp(0.5f, 0.95f, pop) * flat;
                        if (ry < 0.004f) continue;
                        float x = foot.x + s * far * run, y = foot.y + ry * 0.72f + size * 0.1f * Hash(i + 7, seed) * run * (1f - lie) + 0.01f;
                        float l = layer == 0 ? 0.012f * Mathf.Clamp01(ry / 0.02f) : 0f;
                        if (layer == 2) { x -= s * rx * 0.1f; y += ry * 0.16f; rx *= 0.72f; ry *= 0.7f; }
                        Color c = layer == 0 ? FistsInk : layer == 1 ? FistsGrey : FistsBody;
                        rib.Break();
                        for (int k = 0; k <= seg; k++)
                        {
                            float a = Mathf.PI * k / seg, px = x + Mathf.Cos(a) * (rx + l), up = Mathf.Sin(a) * (ry + l), low = foot.y - l * 0.5f;
                            rib.Add(new Vector2(px, Mathf.Max(low, y + up)), new Vector2(px, Mathf.Max(low, y - up)), c, c);
                        }
                        rib.Break();
                    }
            });
        }

        /// <summary>A disc of pressure lying on the floor, seen from the side: it slaps open, lifts off the boards and its rim curls down.</summary>
        public void FistsFloorDisc(Fighter f, Vector2 floor, float size, float frames, FistsBreath breath, bool behind = false, float wait = 0f)
        {
            var frame = new FistsFrame(floor, Vector2.up, f.facing);
            FistsPiece("FistsFloorDisc", behind ? BehindBoth(f, FistsUnder) : FistsFloor + 4, frames + wait, breath, (rib, t, left) =>
            {
                t -= wait;
                if (t < 0f) return;
                float q = t / frames, half = size * Mathf.Lerp(0.3f, 1f, FistsSnap(q * 1.3f + 0.06f));
                FistsPlate(rib, frame, size * Mathf.Lerp(0.07f, 0.24f, FistsOut(q)), half, size * Mathf.Lerp(0.02f, 0.17f, KMath.Smooth01(q * 1.3f)), size * 0.1f * (1f - KMath.Smooth01(q)) * left,
                    1f - KMath.Smooth01((q - 0.4f) / 0.6f), behind ? FistsGrey : FistsBody, behind ? FistsBone : FistsWhite);
            });
        }

        /// <summary>
        /// A fist driven into the floor: a disc that slaps open on the boards, dust to both sides behind the two, the star standing on the boards and two cracks
        /// thrown up out of it.
        /// </summary>
        public void FistsStomp(Fighter f, Vector2 floor, float size, FistsBreath breath, bool star = true)
        {
            FistsFloorDisc(f, floor, size * 0.85f, 13f, breath);
            FistsDust(f, floor, 0f, size * 1.15f, 10, 22f, breath);
            if (star) FistsStar(floor + Vector2.up * (size * 0.27f), Vector2.up, f.facing, size * 0.42f, breath, 0f);
            float seed = FistsSeed();
            var frame = new FistsFrame(floor + Vector2.up * 0.05f, new Vector2(f.facing, 0f), f.facing);
            FistsPiece("FistsCracks", FistsOver, 11f, breath, (rib, t, left) =>
            {
                FistsCrack(rib, frame.Turned(28f), t, 11f, size * 0.62f, seed, left);
                FistsCrack(rib, frame.Turned(150f), t, 10f, size * 0.55f, seed + 4f, left);
            });
        }

        /// <summary>
        /// What a dash leaves behind: one plate of air he has gone through, standing across his way, that falls in on itself. <paramref name="way"/> is the way he goes, 1 or -1.
        /// </summary>
        public void FistsWake(Fighter f, Vector2 at, float way, float half, float frames, FistsBreath breath)
        {
            var frame = new FistsFrame(at, new Vector2(way, 0f), way);
            FistsPiece("FistsWake", BehindBoth(f, FistsUnder), frames, breath, (rib, t, left) =>
            {
                float q = t / frames;
                FistsPlate(rib, frame, half * 0.5f * FistsOut(q), half * Mathf.Lerp(0.8f, 1f, FistsSnap(q * 2f)), half * Mathf.Lerp(0.62f, 0.08f, KMath.Smooth01(q * 1.2f)),
                    half * 0.2f * (1f - KMath.Smooth01(q)) * left, 1f - KMath.Smooth01((q - 0.3f) / 0.7f), FistsGrey, FistsBone);
            });
        }

        // =====================================================================================
        //  THE FINISHERS
        // =====================================================================================
        /// <summary>
        /// The last blow's great plate behind the two, in shade: the whole push of it seen from the edge, as wide as a man is tall. It starts at the blow, runs its own width along
        /// <paramref name="dir"/>, flattens and breaks from its ends within half a second.
        /// </summary>
        public void FistsGreatPlate(Fighter f, Vector2 at, Vector2 dir, float half, FistsBreath breath, float bowed = 0.6f)
        {
            const float frames = 26f;
            var frame = new FistsFrame(at, dir, f.facing, breath);
            FistsPiece("FistsGreatPlate", BehindBoth(f, FistsUnder + 10), frames, breath, (rib, t, left) =>
            {
                for (int k = 0; k < 2; k++)
                {
                    float own = t - k * 2.5f, q = own / (frames - k * 2.5f);
                    if (own < 0f || q >= 1f) continue;
                    float scale = k == 0 ? 1f : 0.66f;
                    FistsPlate(rib, frame, half * (Mathf.Lerp(0.05f, 0.95f, FistsOut(q * 1.1f)) - 0.24f * k), half * scale * Mathf.Lerp(0.4f, 1f, FistsSnap(q * 1.5f + 0.05f)),
                        half * scale * Mathf.Lerp(bowed, 0.05f, KMath.Smooth01(q * 1.3f)), half * scale * 0.17f * (1f - KMath.Smooth01((q - 0.12f) / 0.88f)) * left,
                        1f - KMath.Smooth01((q - 0.45f) / 0.55f), FistsGrey, FistsBody);
                }
            });
        }
    }
}
