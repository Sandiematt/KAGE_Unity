using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Thunder for Raikon's storm (docs/raikon-ascendant-vfx.md, "Thunder pass" and "The storm, drawn to match him"): lightning that has a source and a floor. A bolt from above falls
    /// out of a <see cref="ThunderCloud"/> that gathered first (the anticipation), strikes (<see cref="Stroke"/>), splashes along the deck (<see cref="StrikeSplash"/>) and lights the backdrop.
    /// <c>power</c> 0..3 is the boss phase: the same effect grows per phase (more forks, more tongues, longer cracks); it never changes shape or colour.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The storm cloud's three flat values, dark against the red sky: the cloud, the lighter face of its lumps, the light on their crests.</summary>
        public static readonly Color CloudDark = new(0.10f, 0.03f, 0.07f, 1f);
        public static readonly Color CloudBody = new(0.21f, 0.08f, 0.13f, 1f);
        public static readonly Color CloudLit = new(0.40f, 0.15f, 0.2f, 1f);
        /// <summary>The standing aura's red: deeper than the bolt crimson, so the bolts still name the element.</summary>
        public static readonly Color AuraRed = new(1f, 0.06f, 0.09f, 1f);

        /// <summary>The backdrop flash's order: over the location's mid layer (-2700), under its floor (-1250) and everything in the fight.</summary>
        public const int BackdropFlashOrder = -2540;

        /// <summary>Raised with each environment flash (peak, life): the location's wet surfaces flash with it (SAN-148). Cosmetic listeners only.</summary>
        public static event System.Action<float, float> BackdropFlashed;

        const float Tau = Mathf.PI * 2f;

        // ------------------------------------------------------------------------------------------------ the view
        /// <summary>The camera the fight is seen through: the owner's fight camera, else the main camera, else any camera.</summary>
        public static Camera ViewCam(Fighter owner = null)
        {
            if (owner != null && owner.ctx != null && owner.ctx.Camera != null && owner.ctx.Camera.cam != null) return owner.ctx.Camera.cam;
            var m = Camera.main;
            if (m != null) return m;
            return Camera.allCamerasCount > 0 ? Camera.allCameras[0] : null;
        }

        /// <summary>The world rectangle the camera shows (a 12 x 6 m box round the arena without one).</summary>
        public static Rect ViewRect(Camera cam)
        {
            if (cam == null || !cam.orthographic) return Rect.MinMaxRect(-6f, -1f, 6f, 5f);
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector3 p = cam.transform.position;
            return Rect.MinMaxRect(p.x - w, p.y - h, p.x + w, p.y + h);
        }

        /// <summary>The height of a storm cloud's base: just inside the top of the view, so a cloud is always seen gathering.</summary>
        public static float CloudBaseY(Camera cam) => Mathf.Clamp(ViewRect(cam).yMax - 0.95f, 2.4f, 7f);

        // ------------------------------------------------------------------------------------------------ shapes
        /// <summary>A soft ellipse: flat colour out to <paramref name="solid"/> of the radius, then a fade to alpha 0 at the rim (a cloud puff, a glow).</summary>
        public static void SoftBlob(Ribbon rib, Vector2 c, float rx, float ry, Color col, float solid = 0.5f, int seg = 16) =>
            rib.AddSoftBlob(c, rx, ry, col, solid, seg);

        /// <summary>A polyline as a soft ribbon (bright centre, clear edges), <paramref name="w0"/> wide at its first point and <paramref name="w1"/> at its last.</summary>
        public static void SoftLine(Ribbon rib, List<Vector2> p, float w0, float w1, Color c) => PolyStrip(rib, p, w0, w1, c, true);

        /// <summary>Calls <paramref name="act"/> after <paramref name="seconds"/> of fight time (a second branch, a re-strike); dropped if the Vfx goes first.</summary>
        public void After(float seconds, System.Action act)
        {
            if (act == null) return;
            _live.Add(new DelayFx { life = Mathf.Max(0.001f, seconds), act = act });
        }

        sealed class DelayFx : Fx
        {
            public System.Action act;
            public override void Tick(float u) { }
            public override void Kill()
            {
                if (t >= life) act?.Invoke();
                act = null;
            }
        }

        // ------------------------------------------------------------------------------------------------ light
        /// <summary>
        /// The column of light a strike leaves between the cloud and the floor: a soft additive band (bright along the stroke, clear at its edges, thinning
        /// towards the top) under the stroke envelope, so it flashes with the main strike and again with the return stroke. Gone with the bolt.
        /// </summary>
        public void LightPillar(Vector2 ground, Vector2 top, float halfWidth, float life, Color col, int order = Order + 38)
        {
            Dyn("LightPillar", AddHDR(1.8f), order, life, false, (rib, u) =>
            {
                float e = StrokeEnvelope(u);
                if (e <= 0.01f) return;
                float w = halfWidth * (0.7f + 0.3f * e);
                const int seg = 8;
                for (int half = 0; half < 2; half++)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float s = i / (float)seg;
                        Vector2 m = Vector2.Lerp(ground, top, s);
                        Color cc = col.WithA(col.a * e * 0.5f * (1f - s * s * 0.75f)), ce = col.WithA(0f);
                        if (half == 0) rib.Add(m + Vector2.left * w, m, ce, cc);
                        else rib.Add(m, m + Vector2.right * w, cc, ce);
                    }
                }
            });
        }

        /// <summary>
        /// The environment flash of a strike: the whole backdrop (sky, far city, roofs; not the floor, not the fighters) lit crimson-white, brightest at
        /// the top, under the stroke envelope. It follows the camera for its life. Never a full-screen white: the finisher keeps the only white frame.
        /// </summary>
        public void BackdropFlash(float peak, float life, Camera cam = null)
        {
            if (peak <= 0f) return;
            BackdropFlashed?.Invoke(peak, life);
            // Bolts that fall within a few frames of each other share one flash: added up they washed the whole sky out.
            if (_skyFlash != null && _skyFlash.t < 0.12f) return;
            _skyFlash = Dyn("BackdropFlash", AddHDR(1.3f), BackdropFlashOrder, life, false, (rib, u) =>
            {
                float e = StrokeEnvelope(u) * peak;
                if (e <= 0.003f) return;
                var r = ViewRect(cam != null ? cam : ViewCam());
                Color top = new(1f, 0.42f, 0.46f, e), low = new(1f, 0.3f, 0.32f, e * 0.2f);
                rib.Add(new Vector2(r.xMin - 1f, -0.3f), new Vector2(r.xMin - 1f, r.yMax + 1f), low, top);
                rib.Add(new Vector2(r.xMax + 1f, -0.3f), new Vector2(r.xMax + 1f, r.yMax + 1f), low, top);
            });
        }

        DynFx _skyFlash;

        // ------------------------------------------------------------------------------------------------ the floor
        /// <summary>
        /// The deck cracks open round <paramref name="p"/>: <paramref name="n"/> crooked cracks of very unlike length, broad at the middle and running to a point, some with a branch (the deck is
        /// seen nearly from the side: wide in x, flat in y). White-hot for the 4 frames they run, then crimson light in a black crack that narrows until the crack alone is left, and that closes from
        /// its far end. <paramref name="ember"/>: no white heat, only a dull glow, for the form without lightning.
        /// </summary>
        public void GroundCracks(Vector2 p, float reach, int n, float life = 0.7f, bool ember = false)
        {
            if (n <= 0) return;
            const int Leg = 7, Twig = 3, One = Leg + Twig;
            var way = new Vector2[n * One];
            var broad = new float[n];
            float turn = Random.Range(0f, 360f);
            for (int k = 0; k < n; k++)
            {
                Vector2 d = KMath.Dir(turn + (k + Random.Range(0.1f, 0.9f)) * 360f / n);
                float len = reach * Random.Range(0.3f, 1f);
                Vector2 end = p + new Vector2(d.x * len, d.y * len * 0.15f + 0.01f);
                Zigzag(way, k * One, Leg, p + Vector2.up * 0.01f, end, 0.035f);
                int root = Random.Range(2, 5);
                Zigzag(way, k * One + Leg, Twig, way[k * One + root], way[k * One + root] + new Vector2(d.x * len * 0.3f, Random.Range(-0.07f, 0.07f)), 0.015f);
                broad[k] = Random.Range(0.018f, 0.032f);
            }
            void Draw(Ribbon rib, float share, float from, float to, float edge, Color c)
            {
                if (share <= 0f) return;
                for (int k = 0; k < n; k++)
                {
                    Crooked(rib, way, k * One, Leg, broad[k] * share, 0f, from, to, edge, c);
                    if (k % 2 == 0) Crooked(rib, way, k * One + Leg, Twig, broad[k] * share * 0.6f, 0f, 0f, to, edge * 0.7f, c);
                }
            }
            Dyn("GroundCracks", MeshKit.Alpha, Order - 24, life * 1.3f, false, (rib, u) =>
            {
                float t = u * life * 1.3f, run = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.25f + t * 15f)), heat = 1f - Mathf.Clamp01(t / life);
                float shut = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.45f) / 0.55f));
                Draw(rib, 1f, 0f, run * shut, 0.012f, BloodBlack);
                Draw(rib, 0.75f * heat, 0f, run * Mathf.Min(shut, heat * 1.4f), 0f, ember ? Color.Lerp(BloodBlack, Crimson, 0.65f) : t < 4 / 60f ? HotWhite : Crimson);
            });
        }

        // ------------------------------------------------------------------------------------------------ strikes
        /// <summary>
        /// A bolt from <paramref name="top"/> (a cloud's base) onto <paramref name="ground"/>: one stroke leads (<see cref="Stroke"/>), splits along the deck where it lands (<see cref="StrikeSplash"/>), and
        /// the deck cracks under it. Sparks, dust and stone go up, the backdrop is lit and the camera kicked. <paramref name="feedback"/> scales the screen feedback alone (shake, flashes), for
        /// several strikes landing together: 0 for none. <paramref name="behind"/>: it falls behind both fighters, so that the storm round him never covers his outline.
        /// </summary>
        public void ThunderStrike(Vector2 ground, Vector2 top, float scale = 1f, int power = 1, float feedback = 1f, bool behind = false)
        {
            power = Mathf.Clamp(power, 0, 3);
            float pw = 1f + 0.18f * power, lean = Mathf.Clamp((ground.x - top.x) * 1.2f, -1f, 1f);
            int order = behind ? BehindFighters : StrokeOrder;
            Stroke(top, ground, 0.062f * scale * pw, 2 + power, order);
            StrikeSplash(ground, 0.95f * scale * pw, power, lean, order);
            if (!behind) GroundCracks(ground, (0.75f + 0.2f * power) * scale, 3 + power, 0.4f + 0.06f * power);
            for (int i = 0; i < 6 + 3 * power; i++)
                Emit(_sparks, ground + Vector2.up * 0.05f, KMath.Dir(Random.Range(20f, 160f)) * Random.Range(2.5f, 8f) * scale, Random.Range(0.025f, 0.045f), Random.Range(0.25f, 0.5f), i % 3 == 0 ? Color.white : Crimson);
            CelDust(ground, 1f, 0.9f * scale, 3);
            CelDust(ground, -1f, 0.9f * scale, 3);
            if (feedback <= 0f) return;
            BackdropFlash((0.1f + 0.05f * power) * Mathf.Max(0.5f, feedback), 0.3f);
            StrikeFeedback(scale, power, feedback);
        }

        /// <summary>What a strike does to the screen: the shake and the faint red flash.</summary>
        public void StrikeFeedback(float scale, int power, float feedback)
        {
            GameFeel.Shake((0.3f + 0.08f * power) * scale * feedback);
            GameFeel.Flash(new Color(1f, 0.55f, 0.55f, (0.1f + 0.03f * power) * feedback), 0.12f);
        }

        /// <summary>
        /// Lightning on one of Raikon's landed or guarded blows, by phase: short forks thrown out of the contact along the blow and one against it, and crimson sparks. Nothing at power 0: his first
        /// form has no lightning. On unscaled time, so it blooms through the hit-stop. It comes on top of the contact's own shards (<see cref="CutFlare"/>).
        /// </summary>
        public void ThunderImpact(Vector2 p, Vector2 dir, int power, bool heavy)
        {
            power = Mathf.Clamp(power, 0, 3);
            if (power == 0) return;
            float k = (1f + 0.2f * power) * (heavy ? 1.25f : 1f);
            float a0 = dir.sqrMagnitude > 1e-6f ? KMath.Ang(dir) : 0f;
            int n = power == 1 ? 2 : 3;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = KMath.Dir(a0 + (i % 2 == 0 ? 1f : -1f) * Random.Range(25f, 70f) + (i == 2 ? 180f : 0f));
                float len = Random.Range(0.3f, 0.55f) * k;
                Bolt(p, p + d * len, 0.02f * k, Random.Range(0.1f, 0.16f), Crimson, 5, len * 0.16f, 0, true);
            }
            for (int i = 0; i < 4 + 2 * power; i++)
                Emit(_sparks, p, KMath.Dir(a0 + Random.Range(-60f, 60f)) * Random.Range(3f, 8f) * k, Random.Range(0.025f, 0.04f), Random.Range(0.2f, 0.4f),
                    i % 3 == 0 ? Color.white : Crimson);
        }

        /// <summary>
        /// A slam's thunder (Kesa-Giri's cleave, Raijin Arc, the rush's slam, the flurry's dive): the floor cracks open from the blade's foot, shards and dust go up; from power 1 thorns of
        /// lightning tear out of the cracks ahead of him, leaning the way he faces, one behind. <paramref name="bare"/>: dust and the kick alone, where a bolt from above already does the rest.
        /// </summary>
        public void SlamThunder(Vector2 p, int power, float face, bool bare = false)
        {
            power = Mathf.Clamp(power, 0, 3);
            CelDust(p, face, 1f);
            CelDust(p, -face, 0.7f, 3);
            GameFeel.Shake(0.12f + 0.06f * power);
            if (bare) return;
            GroundCracks(p, 0.7f + 0.3f * power, 3 + power, 0.5f + 0.08f * power, ember: power == 0);
            FloorBurst(p, face, 0.85f + 0.15f * power, power == 0 ? Ash : Crimson, power == 0 ? 0f : 0.5f);
            if (power > 0)
            {
                Vector2 ahead = p + new Vector2(face * (0.2f + 0.12f * power), 0.02f);
                Thorns(ahead, 0.55f + 0.2f * power, 1 + power, face > 0f ? 78f : 102f, face > 0f ? 22f : 158f, 0.034f, 0.12f + 0.08f * power);
                Thorns(p - new Vector2(face * 0.15f, -0.02f), 0.45f + 0.1f * power, 1, face > 0f ? 112f : 68f, face > 0f ? 140f : 40f, 0.028f);
            }
            for (int i = 0; i < 6 + 3 * power; i++)
                Emit(_sparks, p + Vector2.up * 0.04f, new Vector2(Random.Range(-2.5f, 2.5f) + face * 1.5f, Random.Range(1.5f, 5f)), 0.03f, Random.Range(0.25f, 0.5f),
                    i % 3 == 0 ? Color.white : power == 0 ? Metal : Crimson);
        }
    }
}
