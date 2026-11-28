using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A clue lying on the road (SAN-143, GLOSSARY: clue): a small prop at its road position with a soft glow that pulses to be noticed.
    /// The recording is a small machine on a broken table with a blinking violet light; the photograph leans on a toppled crate; the note
    /// lies on the ground under a stone. Once the clue has been opened the glow goes out and the prop stays where it lies. The prompt over it
    /// is the HUD's (<see cref="ClueHint"/>). Cosmetic only: no collider, no gameplay. <see cref="Tick"/> advances it (Update calls it; tests
    /// and edit-mode renders call it directly).
    /// </summary>
    public sealed class ClueProp : MonoBehaviour
    {
        /// <summary>Draw order: behind the actors and the fighters, in front of the backdrop (as the Survivor's fire).</summary>
        public const int SortOrder = 700;

        public StretchClue Clue { get; private set; }
        /// <summary>The clue has been opened: its glow is out.</summary>
        public bool Opened { get; private set; }
        /// <summary>How strongly the glow shows, 0 out to 1.</summary>
        public float GlowStrength { get; private set; } = 1f;

        Transform _glow, _light;
        MeshRenderer _glowR, _lightR;
        float _time;
        Color _tint;

        static readonly Color Black = KMath.Hex("#06040a"), Wood = KMath.Hex("#2b2019"), WoodLit = KMath.Hex("#4a3828"), Iron = KMath.Hex("#2a2630"), IronLit = KMath.Hex("#4a4452"),
            Paper = KMath.Hex("#d8cba6"), PaperDeep = KMath.Hex("#b9a97d"), Stone = KMath.Hex("#454a50"), Violet = KMath.Hex("#9b6bff"), Warm = KMath.Hex("#e8c987");

        /// <summary>Builds the prop of <paramref name="clue"/> at its road position, on the ground at <paramref name="groundY"/>.</summary>
        public static ClueProp Build(Transform parent, StretchClue clue, float groundY = 0f)
        {
            var go = new GameObject("Clue_" + clue.Id);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((float)clue.X, groundY, 0f);
            var p = go.AddComponent<ClueProp>();
            p.Clue = clue;
            p.Draw();
            p.Tick(1f / 60f);
            return p;
        }

        void Draw()
        {
            float glowY;
            switch (Clue.Kind)
            {
                case ClueKind.Recording: _tint = Violet; glowY = Table(); break;
                case ClueKind.Photograph: _tint = Warm; glowY = Crate(); break;
                default: _tint = Warm; glowY = Note(); break;
            }
            // the glow over the object: a soft pool that breathes, and a small bright core
            _glow = Node("Glow");
            _glow.localPosition = new Vector3(0f, glowY, 0f);
            _glowR = MeshKit.MakeRenderer("GlowMesh", _glow, MeshKit.Disc(Vector2.zero, 0.5f, _tint.WithA(0.34f), _tint.WithA(0f), 28, 1f, 0.9f), MeshKit.Additive, SortOrder + 12);
            _light = Node("Light");
            _light.localPosition = new Vector3(0f, glowY, 0f);
            _lightR = MeshKit.MakeRenderer("LightMesh", _light, MeshKit.Disc(Vector2.zero, 0.07f, Color.white.WithA(0.85f), _tint.WithA(0f), 16), MeshKit.Additive, SortOrder + 13);
        }

        /// <summary>The recording: a small machine on a broken table. Returns the glow's height.</summary>
        float Table()
        {
            // the table, one leg snapped so it leans
            Poly("TopTable", new[] { new Vector2(-0.46f, 0.5f), new Vector2(0.46f, 0.5f), new Vector2(0.44f, 0.56f), new Vector2(-0.44f, 0.54f) }, WoodLit, 0);
            Poly("LegL", new[] { new Vector2(-0.4f, 0f), new Vector2(-0.34f, 0f), new Vector2(-0.35f, 0.5f), new Vector2(-0.41f, 0.5f) }, Wood, -1);
            Poly("LegR", new[] { new Vector2(0.34f, 0f), new Vector2(0.4f, 0f), new Vector2(0.39f, 0.3f), new Vector2(0.33f, 0.5f) }, Wood, -1);
            Poly("Leaning", new[] { new Vector2(0.4f, 0.3f), new Vector2(0.52f, 0f), new Vector2(0.45f, 0f), new Vector2(0.37f, 0.27f) }, Wood, -1);
            // the machine
            Poly("Body", new[] { new Vector2(-0.2f, 0.56f), new Vector2(0.2f, 0.56f), new Vector2(0.21f, 0.62f), new Vector2(0.19f, 0.8f), new Vector2(-0.19f, 0.8f), new Vector2(-0.21f, 0.62f) }, Iron, 1);
            Poly("Lip", new[] { new Vector2(-0.19f, 0.78f), new Vector2(0.19f, 0.78f), new Vector2(0.19f, 0.8f), new Vector2(-0.19f, 0.8f) }, IronLit, 2);
            // two reels on the left, a speaker grille on the right, a handle over the top
            Poly("Handle", new[] { new Vector2(-0.15f, 0.8f), new Vector2(-0.14f, 0.865f), new Vector2(0.06f, 0.865f), new Vector2(0.07f, 0.8f), new Vector2(0.055f, 0.8f), new Vector2(0.05f, 0.85f), new Vector2(-0.13f, 0.85f), new Vector2(-0.135f, 0.8f) }, IronLit, 2);
            foreach (float x in new[] { -0.12f, -0.02f })
            {
                MeshKit.MakeRenderer("Reel", transform, MeshKit.Disc(new Vector2(x, 0.715f), 0.05f, IronLit, Wood, 14), MeshKit.Alpha, SortOrder + 3);
                MeshKit.MakeRenderer("Hub", transform, MeshKit.Disc(new Vector2(x, 0.715f), 0.015f, Color.black, Color.black, 8), MeshKit.Alpha, SortOrder + 4);
            }
            MeshKit.MakeRenderer("Grille", transform, MeshKit.Disc(new Vector2(0.115f, 0.7f), 0.06f, KMath.Hex("#1c1822"), Black, 16), MeshKit.Alpha, SortOrder + 3);
            for (int i = -1; i <= 1; i++) Poly("Slot", new[] { new Vector2(0.075f, 0.7f + i * 0.02f), new Vector2(0.155f, 0.7f + i * 0.02f), new Vector2(0.155f, 0.706f + i * 0.02f), new Vector2(0.075f, 0.706f + i * 0.02f) }, Color.black, 4);
            Poly("Screen", new[] { new Vector2(-0.17f, 0.585f), new Vector2(0.17f, 0.585f), new Vector2(0.17f, 0.63f), new Vector2(-0.17f, 0.63f) }, KMath.Hex("#06040a"), 3);
            Poly("Wave", new[] { new Vector2(-0.15f, 0.605f), new Vector2(-0.1f, 0.62f), new Vector2(-0.05f, 0.597f), new Vector2(0.0f, 0.623f), new Vector2(0.06f, 0.6f), new Vector2(0.15f, 0.61f), new Vector2(0.15f, 0.614f), new Vector2(0.06f, 0.606f), new Vector2(0.0f, 0.627f), new Vector2(-0.05f, 0.603f), new Vector2(-0.1f, 0.626f), new Vector2(-0.15f, 0.609f) }, Violet, 4);
            Poly("Crack", new[] { new Vector2(0.05f, 0.8f), new Vector2(0.035f, 0.74f), new Vector2(0.06f, 0.7f), new Vector2(0.045f, 0.64f), new Vector2(0.052f, 0.64f), new Vector2(0.066f, 0.7f), new Vector2(0.043f, 0.745f), new Vector2(0.058f, 0.8f) }, Color.black, 5);
            return 0.9f;
        }

        /// <summary>The photograph: leaning on a toppled crate.</summary>
        float Crate()
        {
            Poly("Crate", new[] { new Vector2(-0.3f, 0f), new Vector2(0.3f, 0f), new Vector2(0.28f, 0.34f), new Vector2(-0.31f, 0.36f) }, Wood, 0);
            Poly("Slat1", new[] { new Vector2(-0.3f, 0.11f), new Vector2(0.3f, 0.11f), new Vector2(0.3f, 0.125f), new Vector2(-0.3f, 0.125f) }, WoodLit, 1);
            Poly("Slat2", new[] { new Vector2(-0.3f, 0.23f), new Vector2(0.29f, 0.23f), new Vector2(0.29f, 0.245f), new Vector2(-0.3f, 0.245f) }, WoodLit, 1);
            // the photograph, tilted, its picture sepia
            Poly("PhotoBorder", new[] { new Vector2(-0.12f, 0.34f), new Vector2(0.14f, 0.38f), new Vector2(0.11f, 0.58f), new Vector2(-0.15f, 0.54f) }, Paper, 2);
            Poly("PhotoPicture", new[] { new Vector2(-0.1f, 0.37f), new Vector2(0.115f, 0.405f), new Vector2(0.095f, 0.54f), new Vector2(-0.125f, 0.51f) }, KMath.Hex("#8a7a5f"), 3);
            foreach (float x in new[] { -0.065f, 0.0f, 0.06f })
                Poly("Figure", new[] { new Vector2(x - 0.015f, 0.38f + x * 0.2f), new Vector2(x + 0.015f, 0.385f + x * 0.2f), new Vector2(x + 0.012f, 0.49f + x * 0.2f), new Vector2(x - 0.012f, 0.487f + x * 0.2f) }, Wood, 4);
            return 0.6f;
        }

        /// <summary>The note: folded paper on the ground under a stone.</summary>
        float Note()
        {
            Poly("Paper", new[] { new Vector2(-0.2f, 0.01f), new Vector2(0.18f, 0f), new Vector2(0.22f, 0.05f), new Vector2(0.17f, 0.095f), new Vector2(-0.16f, 0.085f), new Vector2(-0.23f, 0.04f) }, Paper, 0);
            Poly("Fold", new[] { new Vector2(0f, 0f), new Vector2(0.01f, 0f), new Vector2(0.02f, 0.09f), new Vector2(0.005f, 0.09f) }, PaperDeep, 1);
            Poly("Ink", new[] { new Vector2(-0.14f, 0.06f), new Vector2(-0.02f, 0.065f), new Vector2(-0.02f, 0.07f), new Vector2(-0.14f, 0.066f) }, Wood, 1);
            MeshKit.MakeRenderer("Stone", transform, MeshKit.Disc(new Vector2(0.21f, 0.06f), 0.07f, KMath.Hex("#5c5a55"), Stone, 12, 1.2f, 0.85f), MeshKit.Alpha, SortOrder + 3);
            return 0.25f;
        }

        /// <summary>The clue was opened (or had been, on a replay): its glow goes out.</summary>
        public void SetOpened(bool opened)
        {
            Opened = opened;
            if (opened) GlowStrength = 0f;
            Paint();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _time += dt;
            GlowStrength = Mathf.MoveTowards(GlowStrength, Opened ? 0f : 1f, dt / 0.6f);
            Paint();
        }

        void Paint()
        {
            // breathes slowly; the light's core blinks faster, like the recording's lamp
            float breath = 0.78f + 0.22f * Mathf.Sin(_time * 2.6f);
            float blink = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(_time * 4.1f));
            _glow.localScale = Vector3.one * (0.9f + 0.5f * breath) * (0.5f + 0.5f * GlowStrength);
            SetAlpha(_glowR, GlowStrength * breath);
            SetAlpha(_lightR, GlowStrength * (Clue.Kind == ClueKind.Recording ? blink : breath));
        }

        static MaterialPropertyBlock _mpb;

        static void SetAlpha(MeshRenderer r, float a)
        {
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            r.SetPropertyBlock(_mpb);
            r.enabled = a > 0.005f;
        }

        void Poly(string name, Vector2[] pts, Color c, int order) =>
            MeshKit.MakeRenderer(name, transform, MeshKit.Poly(pts, c, name), MeshKit.Alpha, SortOrder + order);

        Transform Node(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }
    }
}
