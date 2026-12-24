using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A red bolt striking the Gate Bridge's deck (SAN-152): on the middle of the bridge as Raikon steps forward in his intro, and on Raikon
    /// himself as he vanishes after his after-scene. A jagged red bolt with a white core from far above, a flare where it lands, and the wet
    /// stone and the puddles flashing with it (<see cref="FlashFx"/>). Drawn in front of the parapet and the gates, behind the fighters.
    /// Cosmetic: its own clock; <see cref="Tick"/> advances it. In play the stage world also plays Raikon's Skyfall strike over it.
    /// </summary>
    public sealed class BridgeStrike : MonoBehaviour
    {
        /// <summary>How long a strike shows: on, a flicker, the return stroke, then it fades (seconds).</summary>
        public const float Seconds = 0.55f;

        Transform _bolt;
        MeshRenderer _core, _glow, _flare;
        readonly List<FlashFx> _flashes = new();
        float _age = 99f;
        static MaterialPropertyBlock _mpb;

        /// <summary>How many times it has struck.</summary>
        public int Strikes { get; private set; }

        /// <summary>Where it last struck (x on the deck).</summary>
        public float LastX { get; private set; }

        /// <summary>How bright the bolt is now, 0..1.</summary>
        public float Level { get; private set; }

        public static BridgeStrike Build(Transform layer, int order, int seed)
        {
            var go = new GameObject("BridgeStrike");
            go.transform.SetParent(layer, false);
            var s = go.AddComponent<BridgeStrike>();
            var bolt = new GameObject("Bolt").transform;
            bolt.SetParent(go.transform, false);
            s._bolt = bolt;
            var cores = new List<(Vector2[], Color)>();
            var glows = new List<(Vector2[], Color)>();
            uint r = (uint)(seed * 747796405 + 12345);
            float Rand(float lo, float hi) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return Mathf.Lerp(lo, hi, (r & 0xFFFFFF) / (float)0x1000000); }
            // from 9 m up down to the deck, wandering
            var pts = new List<Vector2> { new(Rand(-0.6f, 0.6f), 9f) };
            for (int i = 1; i <= 16; i++) pts.Add(new Vector2(i == 16 ? 0f : pts[i - 1].x * 0.7f + Rand(-0.35f, 0.35f), 9f - 9f * i / 16f));
            void Channel(List<Vector2> p, float w0, float w1, float a)
            {
                for (int i = 0; i < p.Count - 1; i++)
                {
                    float w = Mathf.Lerp(w0, w1, i / (float)(p.Count - 1));
                    cores.Add((Silhouettes.Line(p[i], p[i + 1], w), new Color(1f, 0.95f, 0.93f, a)));
                    glows.Add((Silhouettes.Line(p[i], p[i + 1], w * 5f), new Color(1f, 0.22f, 0.2f, 0.45f * a)));
                }
            }
            Channel(pts, 0.05f, 0.09f, 1f);
            for (int f = 0; f < 3; f++)
            {
                int at = 3 + f * 4;
                var br = new List<Vector2> { pts[at] };
                float side = f % 2 == 0 ? 1f : -1f;
                for (int i = 1; i <= 4; i++) br.Add(br[i - 1] + new Vector2(side * Rand(0.15f, 0.35f), -Rand(0.3f, 0.55f)));
                Channel(br, 0.03f, 0.01f, 0.7f);
            }
            s._glow = MeshKit.MakeRenderer("Glow", bolt, MeshKit.PolyMulti(glows, Vector2.zero, "StrikeGlow"), MeshKit.Additive, order);
            s._core = MeshKit.MakeRenderer("Core", bolt, MeshKit.PolyMulti(cores, Vector2.zero, "StrikeCore"), MeshKit.Alpha, order + 1);
            s._flare = MeshKit.MakeRenderer("Flare", bolt, MeshKit.Disc(Vector2.zero, 1f, new Color(1f, 0.45f, 0.4f, 0.85f), new Color(1f, 0.2f, 0.2f, 0f), 32, 1.8f, 0.6f), MeshKit.Additive, order + 2);
            bolt.gameObject.SetActive(false);
            return s;
        }

        /// <summary>The deck's flashes that catch each strike.</summary>
        public void Lights(FlashFx f) { if (f != null) _flashes.Add(f); }

        /// <summary>Strikes the deck at <paramref name="x"/> (layer-local, the deck is world-fixed); <paramref name="instant"/>: over at once (a skip).</summary>
        public void StrikeAt(float x, bool instant = false)
        {
            Strikes++;
            LastX = x;
            _bolt.localPosition = new Vector3(x, 0.02f, 0f);
            _age = instant ? Seconds : 0f;
            foreach (var f in _flashes) if (!instant) f.Trigger(1f);
            Apply();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f || _age >= Seconds) return;
            _age += dt;
            Apply();
        }

        void Apply()
        {
            float a = _age;
            Level = a >= Seconds ? 0f : a < 0.06f ? 1f : a < 0.1f ? 0.2f : a < 0.18f ? 1f : Mathf.Max(0f, 1f - (a - 0.18f) / (Seconds - 0.18f));
            _bolt.gameObject.SetActive(Level > 0f);
            if (Level <= 0f) return;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in new[] { _core, _glow, _flare })
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(1f, 1f, 1f, Level));
                r.SetPropertyBlock(_mpb);
            }
        }
    }

    /// <summary>
    /// The access token Raikon throws at Kage's feet in his after-scene (SAN-152): a cracked metal badge with a pale glow, a stage prop
    /// ("token"): "hidden", "thrown" (lying on the wet stone where <see cref="PlaceAt"/> put it), "taken" (Kage has picked it up).
    /// </summary>
    public sealed class AccessToken : StageProp
    {
        public const string PropId = "token", Hidden = "hidden", Thrown = "thrown", Taken = "taken";

        string _state = Hidden;

        public override string Id => PropId;
        public override string State => _state;

        public static AccessToken Build(Transform layer, int order)
        {
            var go = new GameObject("AccessToken");
            go.transform.SetParent(layer, false);
            var t = go.AddComponent<AccessToken>();
            Color metal = KMath.Hex("#8E8A80"), dark = KMath.Hex("#3E3B36"), glow = KMath.Hex("#E8C15C");
            MeshKit.MakeRenderer("Glow", go.transform, MeshKit.Disc(new Vector2(0f, 0.05f), 0.32f, glow.WithA(0.55f), glow.WithA(0f), 24, 1.4f, 0.5f), MeshKit.Additive, order);
            var badge = new List<(Vector2[], Color)>
            {
                (Silhouettes.Ellipse(new Vector2(0f, 0.04f), 0.13f, 0.045f, 18), dark),
                (Silhouettes.Ellipse(new Vector2(0f, 0.05f), 0.11f, 0.035f, 18), metal),
                (Silhouettes.Line(new Vector2(-0.06f, 0.035f), new Vector2(0.03f, 0.065f), 0.008f), dark),      // the crack
                (Silhouettes.Ellipse(new Vector2(0.02f, 0.05f), 0.03f, 0.012f, 10), glow),
            };
            MeshKit.MakeRenderer("Badge", go.transform, MeshKit.PolyMulti(badge, Vector2.zero, "Token"), MeshKit.Alpha, order + 1);
            go.SetActive(false);
            return t;
        }

        /// <summary>Where it lies on the deck (x).</summary>
        public void PlaceAt(float x) => transform.localPosition = new Vector3(x, 0f, 0f);

        public override void SetState(string state, bool instant)
        {
            if (state != Hidden && state != Thrown && state != Taken) return;
            _state = state;
            gameObject.SetActive(state == Thrown);
        }
    }

    /// <summary>
    /// The Gate Bridge's story props that need the fighters (SAN-152): "strike" ("center": a bolt on the middle of the bridge; "foe": on
    /// Raikon, as he vanishes), "token" ("thrown": at Kage's feet), "raikon" ("sparks", "wrap": his blade's sparks and the lightning round him,
    /// effects of the fight that need its <see cref="Vfx"/>). The stage world and the tests both hand prop cues here before the generic props.
    /// </summary>
    public static class GateBridgeStaging
    {
        public const string StrikeProp = "strike", RaikonProp = "raikon";

        /// <summary>Handles <paramref name="prop"/> under <paramref name="root"/>; false when it isn't one of these.</summary>
        public static bool OnProp(Transform root, string prop, string state, bool instant, Fighter kage, Fighter foe)
        {
            switch (prop)
            {
                case StrikeProp:
                {
                    var s = root.GetComponentInChildren<BridgeStrike>(true);
                    float x = state == "foe" && foe != null ? RaikonAnchors.Point(foe, CombatLab.SpritePoint.Chest, foe.Pos).x : 0f;
                    s?.StrikeAt(x, instant);
                    if (!instant && Vfx.I != null) EffectCues.Play(RaikonAbilities.SkyStrikeCue, new Vector2(x, 0f), new CueArgs { owner = foe, size = new Vector2(1.2f, 4f) });
                    return true;
                }
                case AccessToken.PropId:
                {
                    var t = root.GetComponentInChildren<AccessToken>(true);
                    if (t == null) return true;
                    if (state == AccessToken.Thrown && kage != null) t.PlaceAt(kage.Pos.x + kage.facing * 0.55f);
                    t.SetState(state, instant);
                    return true;
                }
                case RaikonProp:
                    if (instant || foe == null || Vfx.I == null) return true;
                    if (state == "sparks") for (int i = 0; i < 6; i++) EffectCues.Play(RaikonAbilities.BladeChargeCue, foe.Pos + Vector2.up * 0.4f, new CueArgs { owner = foe });
                    else if (state == "wrap") EffectCues.Play(RaikonAbilities.StormMantleCue, foe.Pos, new CueArgs { owner = foe, follow = foe.transform, seconds = 1.2f });
                    return true;
            }
            return false;
        }
    }
}
