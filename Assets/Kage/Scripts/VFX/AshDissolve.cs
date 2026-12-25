using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow family's end (SAN-159, <see cref="CharacterFlags.AshDissolve"/>): a knocked-out Hollow does not lie where it fell. After a
    /// beat on the floor its body goes to violet ash: the rig fades out while motes and ash lift off the chest, hips, head and hands and drift
    /// up. Presentation only, started by <c>Fighter.KnockOut</c>; nothing in the fight reads it. The next round's reset puts the rig's alpha back.
    /// <para>A component on the fighter, so it ticks with the scene's time (the KO slow-motion stretches it). <see cref="Tick"/> is public so
    /// a review render can drive it by hand in edit mode, where Update does not run.</para>
    /// </summary>
    public sealed class AshDissolve : MonoBehaviour
    {
        /// <summary>Seconds the body lies whole before it starts to go.</summary>
        public const float Delay = 0.35f;
        /// <summary>Seconds from the first fading to nothing left.</summary>
        public const float Life = 1.3f;

        static readonly B[] Sources = { B.Chest, B.Hips, B.Head, B.ArmNU, B.LegNU, B.LegFU, B.HandN };

        Fighter _f;
        float _t;
        /// <summary>The picture the ash comes off, and its corners.</summary>
        Sprite _drawn;
        Vector2[] _outline;

        /// <summary>How far through the dissolve it is: 0 whole, 1 gone.</summary>
        public float Progress => Mathf.Clamp01((_t - Delay) / Life);

        /// <summary>Starts (or restarts) the dissolve on a knocked-out fighter.</summary>
        public static AshDissolve Begin(Fighter f)
        {
            if (f == null || f.rig == null) return null;
            var a = f.GetComponent<AshDissolve>();
            if (a == null) a = f.gameObject.AddComponent<AshDissolve>();
            a._f = f;
            a._t = 0f;
            a.enabled = true;
            return a;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (_f == null || _f.rig == null || _f.state != FState.KO) { enabled = false; return; }      // a new round got it up again: leave it whole
            _t += dt;
            float p = Progress;
            float eased = p * p * (3f - 2f * p);
            _f.rig.SetAlpha(1f - eased);
            if (_t < Delay) return;
            var v = Vfx.I;
            if (v != null && p < 1f)
            {
                // the ash thins as the body does: a few motes a tick, more in the middle of the dissolve
                int n = Mathf.RoundToInt(Mathf.Lerp(1f, 4f, Mathf.Sin(p * Mathf.PI)));
                // the ash of Act II's sprite fighters, and of Kage in his gear, comes off their picture: the hidden bones do not lie quite where they are drawn
                var picture = _f.Sprites != null && (_f.Sprites.Dressed || SpriteRoster.IsActTwos(_f.CharacterId)) ? _f.Sprites.Body : null;
                var drawn = picture != null ? picture.sprite : null;
                if (drawn != _drawn) (_drawn, _outline) = (drawn, drawn != null ? drawn.vertices : null);      // a new array each time it is asked for
                var outline = _outline;
                for (int i = 0; i < n; i++)
                {
                    var src = Sources[Random.Range(0, Sources.Length)];
                    Vector2 at = outline is { Length: > 1 }
                        ? (Vector2)picture.transform.TransformPoint(Vector2.Lerp(outline[Random.Range(0, outline.Length)], outline[Random.Range(0, outline.Length)], Random.value))
                        : _f.rig.World(src, Vector2.zero) + Random.insideUnitCircle * 0.14f;
                    var vel = new Vector2(Random.Range(-0.25f, 0.35f), Random.Range(0.35f, 1.1f));
                    Color tint = Random.value < 0.5f ? HollowPalette.Glow : HollowPalette.Violet;
                    v.Puff(at, vel, tint.WithA(Random.Range(0.45f, 0.85f)), Random.Range(0.05f, 0.12f), Random.Range(0.7f, 1.3f));
                }
            }
            if (p >= 1f) enabled = false;
        }
    }
}
