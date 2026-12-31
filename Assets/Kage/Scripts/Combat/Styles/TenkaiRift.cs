using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai's rift, beside the hook that keeps it (<see cref="Fighter.StylePlace"/>): once a frame it has the fighter look after his rift, which closes when he falls (<see cref="Fighter.KeepRift"/>), and in a
    /// fight that is shown it draws the sign of it. A tear stands in the air where the breach landed, black on its gold side and white on the other, with a mark on the floor under it as
    /// wide as the Closing Cut strikes. It narrows as its time runs out and blinks at the end. Plain on purpose: the drawn effects are the weapon's own (TenkaiFx), and once they show the
    /// rift the drawing here can go. The first part has to stay.
    /// </summary>
    public sealed class TenkaiRift : MonoBehaviour, ILateTick
    {
        /// <summary>Metres: how high the tear is, how wide when it is new and just before it goes, and how thick the mark on the floor.</summary>
        const float High = 1.15f, Wide = 0.4f, Narrow = 0.1f, Mark = 0.07f;
        /// <summary>The share of its time in which it blinks, and seconds to open and to go.</summary>
        const float Last = 0.3f, In = 0.05f, Out = 0.08f;
        const int Across = 48, Up = 128, LineAcross = 64, LineUp = 8;

        static Sprite _tear, _line;

        Fighter _who;
        FightContext _ctx;
        SpriteRenderer _sign, _floor;
        Vector2 _at;
        float _shown, _left;

        /// <summary>Asked by every breach as it begins. One for a fighter, and it is in the late ticks of his fight once.</summary>
        internal static void Watch(Fighter self)
        {
            if (self == null || self.ctx == null) return;
            if (!self.TryGetComponent(out TenkaiRift rift)) rift = self.gameObject.AddComponent<TenkaiRift>();
            rift._who = self;
            rift.enabled = true;
            if (rift._ctx == self.ctx) return;
            rift._ctx = self.ctx;
            self.ctx.LateTicks.Add(rift);
        }

        /// <summary>After the hits of a frame, so that a fall and the rift go together. Nothing here depends on what is drawn.</summary>
        public void LateTick()
        {
            if (this != null && _who != null && _who.ctx == _ctx) _who.KeepRift();
        }

        void LateUpdate()
        {
            if (_who == null || !_who.PresentsCombat || Vfx.I == null) { Hide(); return; }
            bool on = _who.RiftSeen(out var at, out float left);
            if (on) (_at, _left) = (at, left);
            _shown = Mathf.Clamp01(_shown + (on ? Time.deltaTime / In : -Time.deltaTime / Out));
            if (_shown <= 0f) { Hide(); return; }
            if (_sign == null) (_sign, _floor) = (Make("TenkaiRift", Tear(), 60), Make("TenkaiRiftFloor", Line(), 59));
            _sign.enabled = _floor.enabled = true;

            bool blink = on && _left < Last && Mathf.Repeat(_left / Last * 4f, 1f) < 0.4f;
            float alpha = blink ? 0.35f : 1f, floor = _who.FloorAt(_at.x, _at.y);
            _sign.transform.position = _at;
            _sign.transform.localScale = new Vector3(Mathf.Lerp(Narrow, Wide, _left) * _shown, High * (0.4f + 0.6f * _shown) * Across / Up, 1f);
            _sign.color = new Color(1f, 1f, 1f, alpha);
            _floor.transform.position = new Vector2(_at.x, floor + 0.02f);
            _floor.transform.localScale = new Vector3(2f * TenkaiMoves.CloseWide * _left, Mark * LineAcross / LineUp, 1f);
            _floor.color = new Color(1f, 1f, 1f, 0.8f * alpha * _shown);
        }

        void Hide()
        {
            _shown = 0f;
            if (_sign != null) _sign.enabled = false;
            if (_floor != null) _floor.enabled = false;
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (_sign != null) Destroy(_sign.gameObject);
            if (_floor != null) Destroy(_floor.gameObject);
        }

        SpriteRenderer Make(string called, Sprite picture, int order)
        {
            var r = new GameObject(called).AddComponent<SpriteRenderer>();
            r.gameObject.layer = gameObject.layer;
            r.transform.SetParent(Vfx.I.transform, false);
            r.sharedMaterial = MeshKit.Alpha;
            r.sortingOrder = Vfx.Order + order;
            r.sprite = picture;
            return r;
        }

        /// <summary>A lens on its end, one unit wide and high: ink round it, gold down its left edge, white down its right, black between.</summary>
        static Sprite Tear() => _tear != null ? _tear : _tear = Paint("TenkaiTear", Across, Up, (x, y) =>
        {
            float half = 1f - y * y, edge = 3f / Across;                      // how wide the lens is at this height
            float wave = 0.09f * Mathf.Sin(y * 9f) * half;                    // a torn edge, not a cut one
            float d = half - Mathf.Abs(x - wave);
            if (d <= 0f) return Color.clear;
            var c = KMath.Hex("#0a0610");
            if (d < 0.34f) c = Color.Lerp(x < wave ? KMath.Hex("#ffc63f") : KMath.Hex("#fbfaff"), c, Mathf.Clamp01((d - 0.26f) / 0.08f));
            if (d < 0.1f) c = KMath.Hex("#150f1c");
            c.a = Mathf.Clamp01(d / edge);
            return c;
        });

        /// <summary>The mark on the floor: a gold line, bright in its middle.</summary>
        static Sprite Line() => _line != null ? _line : _line = Paint("TenkaiLine", LineAcross, LineUp, (x, y) =>
        {
            var c = Color.Lerp(KMath.Hex("#ffc63f"), Color.white, 1f - Mathf.Abs(x) * 2.5f);
            c.a = Mathf.Clamp01((1f - Mathf.Abs(x)) * 5f) * Mathf.Clamp01((1f - Mathf.Abs(y)) * 3f);
            return c;
        });

        static Sprite Paint(string called, int wide, int high, System.Func<float, float, Color> at)
        {
            var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { name = called, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var dots = new Color[wide * high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++) dots[y * wide + x] = at((x + 0.5f) / wide * 2f - 1f, (y + 0.5f) / high * 2f - 1f);
            picture.SetPixels(dots);
            picture.Apply(false, true);
            // one unit wide and high / wide units high: the renderer's scale makes up for the second
            var s = Sprite.Create(picture, new Rect(0f, 0f, wide, high), new Vector2(0.5f, 0.5f), wide);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
