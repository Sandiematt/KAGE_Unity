using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What bursts out of Akari while she attacks, and at no other time (the owner, 2026-12-30: calm between her blows, but the blows must be felt): tall flames that rise with a windup and leap as it lands, rings of
    /// light that go out from what struck, and lightning in her second and third phase. Between attacks there is only the low aura of AkariAura.cs. It is gone about four tenths of a second after her last blow.
    /// </summary>
    public sealed partial class AkariAura
    {
        static readonly Color[] Ink = { KMath.Hex("#5E1238"), KMath.Hex("#4E061C"), KMath.Hex("#2C020E") };
        static readonly Color[] Body = { KMath.Hex("#C2357A"), KMath.Hex("#C4123F"), KMath.Hex("#A00A2A") };
        static readonly Color[] Core = { KMath.Hex("#FFE0F0"), KMath.Hex("#FF8AA6"), KMath.Hex("#FF4660") };
        /// <summary>Half the width of the flames and their height, metres.</summary>
        static readonly Vector2[] Size = { new(0.95f, 2.9f), new(1.05f, 3.3f), new(1.25f, 3.7f) };

        const int Columns = 8, Rows = 12;
        static readonly int PlaceId = Shader.PropertyToID("_Place"), LeanId = Shader.PropertyToID("_Lean"), InkId = Shader.PropertyToID("_Ink"), BodyId = Shader.PropertyToID("_Body"),
            RimId = Shader.PropertyToID("_Rim"), CoreId = Shader.PropertyToID("_Core");

        /// <summary>How much a windup alone brings up, and how long it takes to go out, seconds.</summary>
        const float FuryOfWindup = 0.72f, FuryDies = 0.42f;
        /// <summary>Seconds the rings of light of a blow take to go out.</summary>
        const float ShockLasts = 0.34f;

        MeshRenderer _fire;
        Material _burns;
        Mesh _card;
        Bead _feet;
        float _lean, _fury, _shock = 9f, _shockSize;
        AkariLimb _shockLimb;
        Vector2 _shockAt;

        /// <summary>How hard she is attacking now, 0 to 1. 0 between her attacks.</summary>
        public float Fury => _fury;

        void Rouse(float amount) => _fury = Mathf.Max(_fury, Mathf.Clamp01(amount));

        /// <summary>A blow has opened: light goes out from what strikes, wider for a heavy one.</summary>
        void Shocks(HitWindow w, bool heavy)
        {
            Rouse(1f);
            (_shock, _shockSize) = (0f, heavy ? 1.15f : 0.75f);
            if (!AkariBody.Strikes(w, out _shockLimb, out bool both)) _shockLimb = AkariLimb.FrontFist;
            else if (!both) _shockLimb = AkariBody.Really(_f, w, _shockLimb);
        }

        void RunFury(float dt)
        {
            _fury = Mathf.Max(_fury - dt / FuryDies, FuryOfWindup * _pull);
            _shock += dt;
        }

        void Quench() => (_fury, _shock) = (0f, 9f);

        void Kindle()
        {
            var kit = AkariAttackEffects.Library;
            var shader = Resources.Load<Shader>("Kage/KageAkariFlames");
            if (kit == null || kit.flames == null || shader == null) return;
            _burns = new Material(shader) { name = "Akari's flames", mainTexture = kit.flames, hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 };
            _card = Card();
            _fire = MeshKit.MakeRenderer("AkariAuraFlames", _root.transform, _card, _burns, FightBuilder.FoeSortOrder - 44);
        }

        void PutOut()
        {
            MeshKit.DestroySafe(_card);
            MeshKit.DestroySafe(_burns);
            _fire = null;
        }

        /// <summary>A card one unit wide to each side and one high. Its texture coordinates are in metres.</summary>
        static Mesh Card()
        {
            var v = new Vector3[(Columns + 1) * (Rows + 1)];
            var uv = new Vector2[v.Length];
            var t = new int[Columns * Rows * 6];
            for (int y = 0, k = 0; y <= Rows; y++)
                for (int x = 0; x <= Columns; x++, k++)
                    uv[k] = v[k] = new Vector3((x / (float)Columns * 2f - 1f) * 2.2f, y / (float)Rows * 4.4f - 0.12f);
            for (int y = 0, k = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * (Columns + 1) + x;
                    (t[k++], t[k++], t[k++], t[k++], t[k++], t[k++]) = (a, a + Columns + 1, a + 1, a + 1, a + Columns + 1, a + Columns + 2);
                }
            var m = new Mesh { name = "AkariFlames", vertices = v, uv = uv, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        void Flames(float dt, bool gone, bool placed)
        {
            if (_fire == null) return;
            Vector2 deck = AkariBody.Deck(_f), hips = AkariBody.Hips(_f);
            // in the air the flames come with her
            Vector2 feet = new(deck.x, deck.y + Mathf.Max(0f, hips.y - deck.y - 1.5f));
            if (!placed || (_feet.at - feet).sqrMagnitude > 4f) _feet.Put(feet);
            _feet.Follow(feet, 3f, dt);
            _feet.at.y = Mathf.Max(_feet.at.y, deck.y);
            _lean = KMath.Damp(_lean, Mathf.Clamp(-_feet.way.x * 0.22f, -1.3f, 1.3f), 8f, dt);
            float whole = gone ? 0f : KMath.Smooth01(Mathf.Clamp01(_fury * 1.5f)) * _grown * _alive;
            _fire.enabled = whole > 0.03f;
            if (!_fire.enabled) return;
            Vector2 size = _level <= 1f ? Vector2.Lerp(Size[0], Size[1], _level) : Vector2.Lerp(Size[1], Size[2], _level - 1f);
            size *= new Vector2(1f - 0.14f * _pull + 0.14f * _flare, 0.8f + 0.2f * _fury + 0.16f * _flare + 0.1f * _lift);
            _fire.transform.position = _feet.at;
            _burns.SetVector(PlaceId, new Vector4(size.x, size.y, whole * (0.9f + 0.1f * _flare), _t));
            _burns.SetVector(LeanId, new Vector4(_lean, _pull, _flare, 0f));
            _burns.SetColor(InkId, Of(Ink));
            _burns.SetColor(BodyId, Of(Body));
            _burns.SetColor(RimId, Of(Edge) * (1f + 0.5f * _flare));
            _burns.SetColor(CoreId, Of(Core) * (0.8f + 0.6f * _flare));
        }

        /// <summary>The light that goes out from a blow, and the lightning off her rings.</summary>
        void PaintFury(AkariStage s, float whole)
        {
            Color body = Of(Body), edge = Of(Edge), core = Of(Core);
            if (_shock < ShockLasts)
            {
                if (_shock < 0.05f) _shockAt = AkariBody.At(_f, _shockLimb);
                for (int k = 0; k < 3; k++)
                {
                    float q = Mathf.Clamp01((_shock - 0.045f * k) / (ShockLasts - 0.09f));
                    if (q <= 0f || q >= 1f) continue;
                    float r = Mathf.Lerp(0.14f, _shockSize * (1f - 0.18f * k), KMath.Apply(Ease.OutCubic, q)), a = whole * (1f - q) * (1f - 0.2f * k), thick = 0.022f * (1f - 0.6f * q);
                    const int Steps = 30;
                    for (int i = 0; i <= Steps; i++) AkariDraw.P[i] = _shockAt + KMath.Dir(360f * i / Steps) * r;
                    AkariDraw.Hard(s.behind.under, AkariDraw.P, 0, Steps, thick * 1.7f, thick * 1.7f, body.WithA(0.8f * a), body.WithA(0.8f * a));
                    AkariDraw.Hard(s.behind.light, AkariDraw.P, 0, Steps, thick, thick, core.WithA(a), core.WithA(a));
                    AkariDraw.Soft(s.behind.glow, AkariDraw.P, 0, Steps, 0.11f, 0.11f, edge.WithA(0.4f * a), edge.WithA(0.4f * a));
                }
            }
            if (Phase == 0 || _fury < 0.5f) return;
            // in the second phase one bolt at a time jumps between her rings, in the third they fall from the arch to the deck
            Vector2 deck = AkariBody.Deck(_f);
            int bolts = Phase == 1 ? 1 : 3, rings = Phase == 1 ? 4 : Ten;
            for (int k = 0; k < bolts; k++)
            {
                float beat = _t * 2.4f + k * 0.37f, on = Mathf.Repeat(beat, 1f), turn = Mathf.Floor(beat) + k * 17f;
                if (on > 0.42f) continue;
                int from = (int)(AkariDraw.Hash(3, turn) * rings);
                if (_there[from] < 0.6f) continue;
                Vector2 a = _rings[from].at, b;
                if (Phase == 1)
                {
                    int to = (from + 1 + (int)(AkariDraw.Hash(5, turn) * 2.99f)) % 4;
                    if (_there[to] < 0.6f) continue;
                    b = _rings[to].at;
                }
                else b = new Vector2(a.x + Mathf.Sign(a.x - _heart.at.x) * (0.2f + 0.5f * AkariDraw.Hash(5, turn)), deck.y + 0.03f);
                float strong = whole * _fury * (1f - on * 1.6f);
                AkariDraw.Bolt(s.behind, a, b, 0.012f, 0.15f, edge, core, strong, _t, turn, 14f, 1);
                if (Phase == 2) AkariDraw.DeckGlow(s.deck, b, 0.4f, edge, 0.8f * strong);
            }
        }
    }
}
