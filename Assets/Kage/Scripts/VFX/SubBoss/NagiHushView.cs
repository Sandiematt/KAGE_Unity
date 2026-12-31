using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What has to be seen of the hush, drawn plainly (SAN-345): its two edges, the ripples at his feet that show how loud he is, and the mark where the last noise was. The fight can be won without
    /// sound because of it. Nothing here is told by its colour alone:
    /// <list type="bullet">
    /// <item><b>Quiet</b>: one small thin ring. <b>Between</b>: two, wider. <b>Heard</b>: three thick ones, a stride wide, that run outward.</item>
    /// <item><b>The mark</b> stands only while he is lost, and has a stem, so it is no ripple. It shrinks as it grows old.</item>
    /// <item><b>The edge</b> is a line upright on the deck with a level one at its foot. It flickers for a second before the hush lifts.</item>
    /// </list>
    /// Every line has an ink line under it, for the pale sky and the pale deck.
    /// </summary>
    public sealed class NagiHushView : MonoBehaviour
    {
        internal static readonly Color InkLine = KMath.Hex("#15201C"), Bronze = KMath.Hex("#5FC7A0"), Grey = KMath.Hex("#D9DED6"), Amber = KMath.Hex("#F2B33D"), Red = KMath.Hex("#E5402E"),
            Pale = KMath.Hex("#FFFFFF");
        const float High = 2.7f, Flat = 0.22f;

        NagiHush _of;
        NagiLines _lines;
        float _t, _open, _run;

        internal static NagiHushView Make(NagiHush of, Transform under)
        {
            var v = new GameObject("Hush").AddComponent<NagiHushView>();
            v.transform.SetParent(under, false);
            v._of = of;
            v._lines = NagiLines.On(v.transform, "Hush", -40);
            return v;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            _open = Mathf.MoveTowards(_open, _of.Lies ? 1f : 0f, dt * (_of.Lies ? 1.7f : 4f));
            _lines.Begin();
            if (_open > 0f && _of.Nagi != null)
            {
                float deck = _of.Nagi.Floor + 0.02f;
                Edge(_of.Middle - _of.Half * _open, deck, -1f);
                Edge(_of.Middle + _of.Half * _open, deck, 1f);
                if (_of.KageInside) Ripples(_of.Kage, deck, dt);
                if (_of.Lost && _of.Lies) Marked(_of.Mark, deck);
            }
            _lines.End();
        }

        void Edge(float x, float deck, float away)
        {
            float a = _open;
            if (_of.Flickers) a *= Mathf.Repeat(_t * 9f, 1f) < 0.5f ? 0.25f : 1f;
            const int steps = 9;
            for (int i = 0; i < steps; i++)
            {
                float u = i / (float)steps, v = (i + 1) / (float)steps, fade = a * (1f - u * u);
                Vector2 p = new(x, deck + High * u), q = new(x, deck + High * v);
                _lines.Line(p, q, 0.030f, InkLine, fade * 0.75f);
                _lines.Line(p, q, 0.012f, Bronze, fade);
            }
            // the water lies level inside: short lines on the deck that stop at the edge
            for (int i = 0; i < 3; i++)
            {
                float from = 0.06f + 0.05f * i, y = deck + 0.03f + 0.05f * i;
                _lines.Line(new Vector2(x - away * from, y), new Vector2(x - away * (0.75f - 0.18f * i), y), 0.022f, InkLine, a * 0.6f);
                _lines.Line(new Vector2(x - away * from, y), new Vector2(x - away * (0.75f - 0.18f * i), y), 0.009f, Bronze, a);
            }
        }

        void Ripples(Fighter kage, float deck, float dt)
        {
            float loud = _of.Noise;
            var t = Tuning.Get<NagiTuning>();
            bool heard = loud > t.found, near = !heard && loud >= t.lost;
            int rings = heard ? 3 : near ? 2 : 1;
            float wide = heard ? 1.05f : near ? 0.62f : 0.30f, thick = heard ? 0.034f : near ? 0.020f : 0.010f;
            var paint = heard ? Red : near ? Amber : Grey;
            _run = Mathf.Repeat(_run + dt * (heard ? 1.9f : near ? 1.1f : 0.5f), 1f);
            var at = new Vector2(kage.Pos.x, deck + 0.02f);
            for (int i = 0; i < rings; i++)
            {
                float u = rings == 1 ? 0.75f + 0.25f * Mathf.Sin(_run * Mathf.PI * 2f) : (i + _run) / rings;
                float r = Mathf.Lerp(0.16f, wide, u), a = rings == 1 ? 0.8f : 1f - u * u * 0.8f;
                _lines.Ring(at, r, r * Flat, 0f, thick + 0.016f, InkLine, a * 0.85f);
                _lines.Ring(at, r, r * Flat, 0f, thick, paint, a);
            }
        }

        /// <summary>Where the last noise was: a flat ring with a stem over it, like a bell mark on a map. White while Dead Calm is on its way to it.</summary>
        void Marked(float x, float deck)
        {
            float old = Mathf.Clamp01(_of.LostFor / 240f), size = Mathf.Lerp(1f, 0.55f, old), beat = 0.5f + 0.5f * Mathf.Sin(_t * 6f);
            var nagi = _of.Nagi;
            bool struck = nagi.IsAttacking && nagi.move != null && nagi.move.id == NagiAbilities.DeadCalm;
            var paint = struck ? Pale : Bronze;
            var at = new Vector2(x, deck + 0.02f);
            float r = 0.34f * size, top = 0.62f * size + 0.05f * beat;
            _lines.Ring(at, r, r * Flat, 0f, 0.036f, InkLine, 0.9f);
            _lines.Ring(at, r, r * Flat, 0f, 0.018f, paint, 1f);
            _lines.Line(at, at + new Vector2(0f, top), 0.034f, InkLine, 0.9f);
            _lines.Line(at, at + new Vector2(0f, top), 0.016f, paint, 1f);
            _lines.Ring(at + new Vector2(0f, top + 0.07f), 0.07f * size, 0.07f * size, 0f, 0.030f, InkLine, 0.9f);
            _lines.Ring(at + new Vector2(0f, top + 0.07f), 0.07f * size, 0.07f * size, 0f, 0.014f, paint, 1f);
        }
    }
}
