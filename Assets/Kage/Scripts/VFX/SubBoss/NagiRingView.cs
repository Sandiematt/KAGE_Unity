using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A ring of Nagi's bell in flight, drawn plainly (SAN-345): one open line in the green of the bronze with an ink line outside it, so it stands on a pale sky, and two thinner echoes behind. Its
    /// shape says which it is: flat on the deck with ripples ahead of it, upright at the breast, tilted like a brow. One that is on its way back to Nagi has a white line inside and its echoes on the
    /// other side. They are nothing like Akari's iron rings, which are solid, spiked, and gold on black.
    /// <para>It rides its projectile and goes with it. The effects ticket may put its own under the same cues (<see cref="NagiCues"/>).</para>
    /// </summary>
    public sealed class NagiRingView : MonoBehaviour
    {
        Projectile _of;
        NagiLines _lines;
        string _id;
        float _t;

        /// <summary>The flight cue of every ring: <c>follow</c> is its projectile.</summary>
        internal static void Play(Vector2 pos, in CueArgs a)
        {
            if (a.follow == null) return;
            var v = new GameObject("Bell ring").AddComponent<NagiRingView>();
            v.transform.SetParent(a.follow, false);
            v._of = a.follow.GetComponent<Projectile>();
            v._lines = NagiLines.On(v.transform, "Bell ring", 30);
        }

        void LateUpdate()
        {
            if (_of == null || _of.Def == null) return;
            _id ??= _of.Def.id;
            _t += Time.deltaTime;
            float way = _of.Dir, born = Mathf.Clamp01(_t / 0.12f);
            bool back = _id is NagiRings.BackId or NagiRings.NoteBackId;
            var height = _of.Tag is NagiRings.Ring ring ? ring.height : NagiRings.Height.Mid;
            _lines.Begin();
            var at = _of.Position;
            for (int echo = 2; echo >= 0; echo--)
            {
                float behind = echo * (height == NagiRings.Height.Man ? 0.34f : 0.20f) * born, size = (1f - echo * 0.13f) * Mathf.Lerp(0.55f, 1f, born), a = echo == 0 ? 1f : 0.55f - 0.2f * echo;
                Draw(height, at - new Vector2(way * behind, 0f), size, way, echo == 0 ? 0.026f : 0.012f, a, back && echo == 0);
            }
            if (height == NagiRings.Height.Low)
                for (int k = 1; k <= 3; k++)
                {
                    float u = Mathf.Repeat(_t * 2.4f + k * 0.33f, 1f), x = at.x + way * (0.40f + 0.45f * u), half = 0.16f * (1f - u);
                    var p = new Vector2(x - half, at.y - 0.12f);
                    _lines.Line(p, p + new Vector2(half * 2f, 0f), 0.024f, NagiHushView.InkLine, 0.7f * (1f - u));
                    _lines.Line(p, p + new Vector2(half * 2f, 0f), 0.010f, NagiHushView.Bronze, 1f - u);
                }
            _lines.End();
        }

        void Draw(NagiRings.Height height, Vector2 at, float size, float way, float half, float alpha, bool his)
        {
            var (rx, ry, lean) = height switch
            {
                NagiRings.Height.Low => (0.44f, 0.115f, 0f),
                NagiRings.Height.Mid => (0.15f, 0.40f, 0f),
                NagiRings.Height.High => (0.36f, 0.13f, 24f * way),
                _ => (0.42f, 1.72f, 0f),
            };
            (rx, ry) = (rx * size, ry * size);
            _lines.Ring(at, rx + half, ry + half, lean, half * 1.25f, NagiHushView.InkLine, alpha * 0.95f);
            _lines.Ring(at, rx, ry, lean, half, NagiHushView.Bronze, alpha);
            if (his) _lines.Ring(at, rx * 0.86f, ry * 0.90f, lean, half * 0.55f, NagiHushView.Pale, alpha);
        }
    }
}
