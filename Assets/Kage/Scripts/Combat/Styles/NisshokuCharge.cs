using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sign that Nisshoku holds its charge (<see cref="Fighter.StyleCharge"/>): a small eclipse over his head, a black disc with the moon's silver sickle round it. It is there from the
    /// frame a moon blow lands until the charge is spent or lost, and goes in a few frames. Plain on purpose: the drawn effects are the weapon's own (NisshokuFx), and once they show the
    /// charge this can go. It only draws, and only in a fight that is shown.
    /// </summary>
    public sealed class NisshokuCharge : MonoBehaviour
    {
        /// <summary>How far over his eyes it hangs and how wide it is, metres.</summary>
        const float Above = 0.42f, Wide = 0.27f;
        /// <summary>Seconds to appear and to go.</summary>
        const float In = 0.1f, Out = 0.12f;
        const int Pixels = 64;

        static Sprite _eclipse;

        Fighter _who;
        SpriteRenderer _sign;
        float _shown, _age;

        /// <summary>Asked by every moon blow after it may have landed: the sign goes up when there is a charge.</summary>
        public static void Show(Fighter self)
        {
            if (self == null || self.StyleCharge <= 0 || !self.PresentsCombat || Vfx.I == null) return;
            if (!self.TryGetComponent(out NisshokuCharge sign)) sign = self.gameObject.AddComponent<NisshokuCharge>();
            sign._who = self;
            sign.enabled = true;
        }

        void LateUpdate()
        {
            bool on = _who != null && _who.StyleCharge > 0;
            _age += Time.deltaTime;
            _shown = Mathf.Clamp01(_shown + (on ? Time.deltaTime / In : -Time.deltaTime / Out));
            if (!on && _shown <= 0f) { enabled = false; return; }
            if (_sign == null) Make();
            _sign.enabled = true;
            float breath = Mathf.Sin(_age * Mathf.PI * 1.6f), size = Wide * (0.6f + 0.4f * _shown + 0.04f * breath);
            _sign.transform.position = Over() + Vector2.up * (0.015f * breath);
            _sign.transform.localScale = new Vector3(size, size, 1f);
            _sign.color = new Color(1f, 1f, 1f, _shown);
        }

        /// <summary>Over his drawn eyes, so that it goes down with him into a crouch.</summary>
        Vector2 Over()
        {
            if (_who == null) return _sign.transform.position;
            Vector2 eyes = _who.Sprites != null && _who.Sprites.Point(SpritePoint.Eyes, out var at, out _) ? at : _who.Pos + Vector2.up * 1.5f;
            return new Vector2(_who.Pos.x + (eyes.x - _who.Pos.x) * 0.5f, eyes.y + Above);
        }

        void Make()
        {
            _sign = new GameObject("NisshokuCharge").AddComponent<SpriteRenderer>();
            _sign.gameObject.layer = gameObject.layer;
            _sign.transform.SetParent(Vfx.I.transform, false);
            _sign.sharedMaterial = MeshKit.Alpha;
            _sign.sortingOrder = Vfx.Order + 60;
            _sign.sprite = Eclipse();
        }

        void OnDisable()
        {
            _shown = 0f;
            if (_sign != null) _sign.enabled = false;
        }

        void OnDestroy()
        {
            if (_sign != null) Destroy(_sign.gameObject);
        }

        /// <summary>One metre wide: an ink rim, a silver sickle on the left, thin at its horns, and the black disc that covers the rest.</summary>
        static Sprite Eclipse()
        {
            if (_eclipse != null) return _eclipse;
            var picture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { name = "NisshokuEclipse", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color ink = KMath.Hex("#14122a"), silver = KMath.Hex("#f3f7ff"), shade = KMath.Hex("#05050a");
            var dots = new Color[Pixels * Pixels];
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    var p = new Vector2((x + 0.5f) / Pixels * 2f - 1f, (y + 0.5f) / Pixels * 2f - 1f);
                    float edge = 1.5f * 2f / Pixels;
                    var c = ink;
                    c = Color.Lerp(c, silver, Inside(p, Vector2.zero, 0.84f, edge));
                    c = Color.Lerp(c, shade, Inside(p, new Vector2(0.2f, 0.04f), 0.7f, edge));
                    c.a = Inside(p, Vector2.zero, 0.97f, edge);
                    dots[y * Pixels + x] = c;
                }
            picture.SetPixels(dots);
            picture.Apply(false, true);
            _eclipse = Sprite.Create(picture, new Rect(0f, 0f, Pixels, Pixels), new Vector2(0.5f, 0.5f), Pixels);
            _eclipse.hideFlags = HideFlags.HideAndDontSave;
            return _eclipse;
        }

        static float Inside(Vector2 p, Vector2 centre, float radius, float edge) => Mathf.Clamp01((radius - (p - centre).magnitude) / edge + 0.5f);
    }
}
