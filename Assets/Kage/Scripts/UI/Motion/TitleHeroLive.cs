using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// Layered Title-screen hero presenter: renders the feathered static scene (<c>ui_hero_bg</c>) completely still
    /// behind Kage, and animates ONLY the cut-out Kage character (<c>ui_hero_char</c>) with a subdivided Live2D mesh
    /// (heroic breathing, billowing crimson scarf, wind-swept hair tips, and flowing flared coat hem) plus character-only
    /// details (eye gleam &amp; natural blink, subtle katana pommel glint). Respects reduced motion (<see cref="UiClock.Animate"/>).
    /// </summary>
    [AddComponentMenu("")]
    public sealed class TitleHeroLive : MonoBehaviour
    {
        // Exact landmark coordinates measured on ui_hero_char.png (866 x 1100), normalized (u: 0..1 left-right, v: 0..1 top-bottom)
        const float EyeU = 0.5902f, EyeV = 0.3723f;
        const float PommelU = 0.735f, PommelV = 0.548f;

        TitleHeroMesh charMesh;
        RectTransform eyeRoot, eyeLid, glintRt;
        RadialGlow eyeGlow;
        Graphic glintGfx;
        float width, height;

        public static RectTransform Build(Transform parent, string bgTexName, string charTexName, float x, float y, float w, float h)
        {
            var rt = Ui.Node(parent, "HeroLive", x, y, w, h);
            var live = rt.gameObject.AddComponent<TitleHeroLive>();
            var bgTex = Ui.Tex(bgTexName);
            var charTex = Ui.Tex(charTexName);
            live.Init(rt, bgTex, charTex != null ? charTex : Ui.Tex("ui_hero"), w, h);
            return rt;
        }

        void Init(RectTransform root, Texture2D bgTex, Texture2D charTex, float w, float h)
        {
            width = w;
            height = h;

            // 1. Static feathered background layer (moon, torii, hills, maple branch, lake — stays 100% still)
            if (bgTex != null)
            {
                bgTex.wrapMode = TextureWrapMode.Clamp;
                var bgRt = Ui.Node(root, "HeroBg", 0, 0, w, h);
                var bgImg = bgRt.gameObject.AddComponent<RawImage>();
                bgImg.texture = bgTex;
                bgImg.raycastTarget = false;
            }

            // 2. Animated character-only subdivided Live2D mesh (Kage + scarf only)
            if (charTex != null) charTex.wrapMode = TextureWrapMode.Clamp;
            var meshRt = Ui.Node(root, "HeroChar", 0, 0, w, h);
            charMesh = meshRt.gameObject.AddComponent<TitleHeroMesh>();
            charMesh.raycastTarget = false;
            charMesh.SetTexture(charTex);

            // 3. Live eye gleam + natural blink shutter synced with Kage's breathing
            eyeRoot = Ui.Node(root, "EyeFx", EyeU * w, EyeV * h, 24f, 24f);
            eyeRoot.pivot = new Vector2(0.5f, 0.5f);
            eyeRoot.anchoredPosition = new Vector2(EyeU * w, -EyeV * h);
            eyeGlow = Ui.Glow(eyeRoot, 12f, 12f, 14f, Ui.A(Color.white, 0.24f), 2.0f);
            eyeLid = Ui.Box(eyeRoot, 2f, 4f, 18f, 14f, Ui.Hex("#070606"), "BlinkLid").rectTransform;
            eyeLid.pivot = new Vector2(0.5f, 1f);
            eyeLid.anchoredPosition = new Vector2(12f, -5f);
            eyeLid.localRotation = Quaternion.Euler(0f, 0f, 14f);
            eyeLid.localScale = new Vector3(1f, 0f, 1f);

            // 4. Subtle metallic 4-point star glint on Kage's katana pommel
            var glintNode = Ui.Node(root, "PommelGlint", PommelU * w, PommelV * h, 20f, 20f);
            glintNode.pivot = new Vector2(0.5f, 0.5f);
            glintNode.anchoredPosition = new Vector2(PommelU * w, -PommelV * h);
            glintRt = glintNode;
            glintGfx = Ui.Shape(glintNode, 0, 0, 20, 20, Star4(10f, 10f, 9f, 2f), Ui.Hex("#fff3d1"), null, null, false, "Star");
            glintGfx.color = Color.clear;

            Tick(UiClock.Animate ? UiClock.Now : 0f, UiClock.Animate);
        }

        void Update()
        {
            if (charMesh == null) return;
            bool anim = UiClock.Animate;
            Tick(anim ? UiClock.Now : 0f, anim);
        }

        void Tick(float t, bool animate)
        {
            charMesh.SetTime(t, animate);

            // The eye and the pommel go where the mesh carries the picture under them, to the pixel
            Vector2 eyeBy = charMesh.Carries(EyeU, EyeV), pommelBy = charMesh.Carries(PommelU, PommelV);

            if (eyeRoot != null)
            {
                eyeRoot.anchoredPosition = new Vector2(EyeU * width + eyeBy.x, -(EyeV * height + eyeBy.y));
                float pulse = animate ? 0.18f + 0.16f * (0.5f + 0.5f * Mathf.Sin(t * 2.1f)) : 0.14f;
                float blink = 0f;
                if (animate)
                {
                    float cyc = Mathf.Repeat(t + 1.8f, 5.4f);
                    if (cyc < 0.15f) blink = Mathf.Sin(cyc / 0.15f * Mathf.PI);
                }
                eyeLid.localScale = new Vector3(1f, blink, 1f);
                eyeGlow.color = Ui.A(Color.white, pulse * (1f - 0.85f * blink));
            }

            if (glintRt != null)
            {
                glintRt.anchoredPosition = new Vector2(PommelU * width + pommelBy.x, -(PommelV * height + pommelBy.y));
                float glint = 0f;
                if (animate)
                {
                    float cyc = Mathf.Repeat(t + 0.9f, 4.6f);
                    if (cyc < 0.55f) glint = Mathf.Sin(cyc / 0.55f * Mathf.PI);
                }
                glintRt.localRotation = Quaternion.Euler(0f, 0f, t * 28f);
                glintRt.localScale = Vector3.one * (0.45f + 0.65f * glint);
                glintGfx.color = Ui.A(Ui.Hex("#fff3d1"), 0.85f * glint);
            }
        }

        static Vector2[] Star4(float cx, float cy, float outer, float inner)
        {
            var pts = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                float r = (i % 2 == 0) ? outer : inner;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }
    }

    /// <summary>
    /// Subdivided 56 x 72 Live2D mesh graphic for the cut-out Kage character (<c>ui_hero_char.png</c>):
    /// animates ONLY Kage (breathing, billowing crimson scarf, wind-swept hair spikes, and flowing flared coat hem)
    /// while his boots stay planted and the background layer behind him remains completely motionless.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class TitleHeroMesh : MaskableGraphic
    {
        const int Cols = 56, Rows = 72;
        const int VertCount = (Cols + 1) * (Rows + 1);

        [SerializeField] Texture2D tex;
        [SerializeField] float time;
        [SerializeField] bool animate;
        bool weightsReady;

        /// <summary>A place on the picture, 0 to 1 with y down, and how far each motion moves it.</summary>
        struct Weights
        {
            public float u, y, breath, scarf, scarfDist, hair, coat;
        }

        // Precomputed per-vertex coords and smooth character-only weights
        readonly Weights[] weights = new Weights[VertCount];

        public override Texture mainTexture { get { return tex != null ? tex : s_WhiteTexture; } }

        public void SetTexture(Texture2D t)
        {
            tex = t;
            if (!weightsReady) BuildWeights();
            SetAllDirty();
        }

        public void SetTime(float t, bool isAnimated)
        {
            if (!isAnimated && !animate) return;
            time = t;
            animate = isAnimated;
            SetVerticesDirty();
        }

        void BuildWeights()
        {
            weightsReady = true;
            for (int r = 0; r <= Rows; r++)
            {
                float y = r / (float)Rows; // 0 = top, 1 = bottom
                for (int c = 0; c <= Cols; c++) weights[r * (Cols + 1) + c] = WeightsAt(c / (float)Cols, y);
            }
        }

        static Weights WeightsAt(float u, float y)
        {
            var w = new Weights { u = u, y = y };

            // 1. Heroic upper-body breathing (head, collar, chest, shoulders, arms; pinned strictly to 0 at boots/lower legs)
            // Ramps smoothly upward from waist (y=0.60) so the whole upper body breathes naturally as one
            float upperBody = Smooth(0.66f, 0.44f, y);
            float onTorso = Smooth(0.24f, 0.10f, Mathf.Abs(u - 0.56f));
            w.breath = upperBody * onTorso;

            // 2. Flowing crimson scarf tails (from collar knot (0.62, 0.435) out to trailing tips (0.955, 0.63))
            float dA = DistSeg(u, y, 0.625f, 0.435f, 0.775f, 0.455f, out float tA);
            float dB = DistSeg(u, y, 0.775f, 0.455f, 0.950f, 0.585f, out float tB);
            float dC = DistSeg(u, y, 0.640f, 0.435f, 0.740f, 0.395f, out float tC);
            float dScarf = Mathf.Min(dA, Mathf.Min(dB, dC));
            float along = dA <= dB && dA <= dC ? tA * 0.48f
                        : dB <= dC ? 0.48f + tB * 0.52f
                        : tC * 0.38f;
            float rightOfCollar = Smooth(0.610f, 0.675f, u);
            float scarfBand = Smooth(0.115f, 0.030f, dScarf);
            w.scarfDist = along;
            w.scarf = scarfBand * rightOfCollar * Mathf.Pow(Mathf.Clamp01(along * 1.15f), 0.85f);

            // 3. Spiky hair wind rustle (u: 0.46..0.75, y: 0.23..0.37; pinned near face/eye)
            float hx = (u - 0.595f) / 0.165f;
            float hy = (y - 0.300f) / 0.085f;
            float hField = Smooth(1.0f, 0.25f, Mathf.Sqrt(hx * hx + hy * hy));
            float awayFromEye = Smooth(0.045f, 0.125f, Vector2.Distance(new Vector2(u, y), new Vector2(0.565f, 0.372f)));
            w.hair = hField * awayFromEye;

            // 4. Flared kimono coat skirt & hanging crimson tassels (y: 0.56..0.89; pinned at waist & zero at boots)
            float coatY = Smooth(0.555f, 0.69f, y) * Smooth(0.905f, 0.840f, y);
            float halfW = Mathf.Lerp(0.12f, 0.30f, Mathf.Clamp01((y - 0.54f) / 0.30f));
            float coatX = Smooth(halfW + 0.06f, halfW * 0.50f, Mathf.Abs(u - 0.535f));
            float hemBias = 0.45f + 0.55f * Mathf.Clamp01((y - 0.58f) / 0.26f);
            w.coat = coatY * coatX * hemBias;
            return w;
        }

        /// <summary>How full his chest is and how the wind stands at the moment on show. The breath is the one he has in a fight (<see cref="IdleBreath"/>): in, slower out, and a rest.</summary>
        (float breath, float gust) Air => (IdleBreath.Full(time / IdleBreath.Calm), 0.5f * Mathf.Sin(time * 0.85f) + 0.5f * Mathf.Sin(time * 1.45f + 1.1f));

        /// <summary>Pixels the picture under a place (0 to 1, y down) is carried by now, x right and y down.</summary>
        public Vector2 Carries(float u, float y) => animate ? Offset(WeightsAt(u, y), time, Air) : Vector2.zero;

        static Vector2 Offset(in Weights w, float t, (float breath, float gust) air)
        {
            float dx = 0f, dy = 0f;
            // Breathing: heroic chest/shoulder lift & subtle breadth expansion
            if (w.breath > 0.001f)
            {
                dy -= 4.2f * air.breath * w.breath;
                dx += (w.u - 0.56f) * 12.0f * air.breath * w.breath;
            }

            // Scarf: silky travelling S-wave blowing freely across the static moon
            if (w.scarf > 0.001f)
            {
                float ph = w.scarfDist * 9.0f - t * 3.2f;
                dy += (Mathf.Sin(ph) * 12.5f + Mathf.Sin(ph * 1.85f + 0.8f) * 4.0f) * w.scarf;
                dx += (Mathf.Cos(ph * 0.85f) * 5.8f + air.gust * 6.5f) * w.scarf;
            }

            // Hair spikes: crisp wind sway
            if (w.hair > 0.001f)
            {
                dx += (Mathf.Sin(t * 2.4f - w.y * 15f) * 4.6f + air.gust * 2.8f) * w.hair;
                dy += Mathf.Cos(t * 2.0f - w.u * 11f) * 2.6f * w.hair;
            }

            // Flared kimono coat hem & tassels: fluid cloth billowing
            if (w.coat > 0.001f)
            {
                float ph = t * 2.0f - w.y * 11.0f - w.u * 4.0f;
                dx += (Mathf.Sin(ph) * 8.5f + air.gust * 4.5f) * w.coat;
                dy += Mathf.Cos(ph * 0.9f + 0.5f) * 2.8f * w.coat;
            }
            return new Vector2(dx, dy);
        }

        static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float DistSeg(float px, float py, float ax, float ay, float bx, float by, out float proj)
        {
            float vx = bx - ax, vy = by - ay;
            float lenSq = vx * vx + vy * vy;
            proj = lenSq > 1e-6f ? Mathf.Clamp01(((px - ax) * vx + (py - ay) * vy) / lenSq) : 0f;
            float cx = ax + vx * proj, cy = ay + vy * proj;
            float dx = px - cx, dy = py - cy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!weightsReady) BuildWeights();

            Rect r = rectTransform.rect;
            float w = r.width, h = r.height;
            if (w <= 0.1f || h <= 0.1f) return;

            var air = Air;
            Color32 col32 = color;

            var vert = UIVertex.simpleVert;
            vert.color = col32;

            for (int row = 0; row <= Rows; row++)
            {
                for (int col = 0; col <= Cols; col++)
                {
                    ref readonly var at = ref weights[row * (Cols + 1) + col];
                    Vector2 by = animate ? Offset(at, time, air) : Vector2.zero;
                    vert.position = new Vector3(r.xMin + at.u * w + by.x, r.yMax - (at.y * h + by.y), 0f);
                    vert.uv0 = new Vector2(at.u, 1f - at.y);
                    vh.AddVert(vert);
                }
            }

            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Cols; col++)
                {
                    int a = row * (Cols + 1) + col;
                    int b = a + 1;
                    int c = a + (Cols + 1);
                    int d = c + 1;
                    vh.AddTriangle(a, b, d);
                    vh.AddTriangle(a, d, c);
                }
            }
        }
    }
}
