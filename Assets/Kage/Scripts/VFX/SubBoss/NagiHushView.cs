using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What has to be seen of the hush (SAN-345): its ground and its two edges, the ripples at his feet that show how loud he is, and the mark where the last noise was. The fight can be won without
    /// sound because of it. It keeps the time and asks <see cref="NagiHush"/>; <see cref="Vfx.HushGround"/> and its neighbours draw (Vfx.NagiQuiet.cs). Nothing here is told by its colour alone:
    /// <list type="bullet">
    /// <item><b>Quiet</b>: one small thin ring. <b>Between</b>: two, wider. <b>Heard</b>: three thick ones, a stride wide, with strokes leaping up from them.</item>
    /// <item><b>The mark</b> stands only while he is lost: a small bell over a ring, so it is no ripple. It shrinks as it grows old, and is white while Dead Calm is on its way to it.</item>
    /// <item><b>The edge</b> is a line upright on the deck. It comes apart into dashes for a second before the hush lifts.</item>
    /// </list>
    /// </summary>
    public sealed class NagiHushView : MonoBehaviour
    {
        internal static readonly Color InkLine = KMath.Hex("#15201C"), Bronze = KMath.Hex("#5FC7A0"), Grey = KMath.Hex("#D9DED6"), Amber = KMath.Hex("#F2B33D"), Red = KMath.Hex("#E5402E"),
            Pale = KMath.Hex("#FFFFFF");

        NagiHush _of;
        Ribbon _ground, _signs;
        float _t, _open, _run;

        internal static NagiHushView Make(NagiHush of, Transform under)
        {
            var v = new GameObject("Hush").AddComponent<NagiHushView>();
            v.transform.SetParent(under, false);
            v._of = of;
            // the ground lies behind both of them, the signs over their feet
            v._ground = new Ribbon("Hush ground", v.transform, MeshKit.Alpha, FightBuilder.FoeSortOrder - 20);
            v._signs = new Ribbon("Hush signs", v.transform, MeshKit.Alpha, Vfx.Order - 40);
            return v;
        }

        void OnDestroy()
        {
            if (_ground != null) Destroy(_ground.mesh);
            if (_signs != null) Destroy(_signs.mesh);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _t += dt;
            _open = Mathf.MoveTowards(_open, _of.Lies ? 1f : 0f, dt * (_of.Lies ? 1.7f : 4f));
            _ground.Begin();
            _signs.Begin();
            if (_open > 0f && _of.Nagi != null)
            {
                float deck = _of.Nagi.Floor + 0.02f, half = _of.Half * _open;
                Vfx.HushGround(_ground, _of.Middle - half, _of.Middle + half, deck, _open, _t, _of.Flickers);
                if (_of.KageInside) Ripples(_of.Kage, deck, dt);
                if (_of.Lost && _of.Lies) Marked(new Vector2(_of.Mark, deck));
            }
            _ground.End();
            _signs.End();
        }

        void Ripples(Fighter kage, float deck, float dt)
        {
            var t = Tuning.Get<NagiTuning>();
            int loud = _of.Noise > t.found ? 2 : _of.Noise >= t.lost ? 1 : 0;
            _run = Mathf.Repeat(_run + dt * (loud switch { 2 => 1.9f, 1 => 1.1f, _ => 0.5f }), 1f);
            Vfx.HushRipples(_signs, new Vector2(kage.Pos.x, deck), loud, _run);
        }

        void Marked(Vector2 at)
        {
            var nagi = _of.Nagi;
            bool struck = nagi.IsAttacking && nagi.move != null && nagi.move.id == NagiAbilities.DeadCalm;
            Vfx.HushPlace(_signs, at, Mathf.Clamp01(_of.LostFor / 240f), _t, struck);
        }
    }
}
