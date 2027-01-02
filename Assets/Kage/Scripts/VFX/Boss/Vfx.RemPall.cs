using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;

namespace Kage
{
    public partial class Vfx
    {
        sealed partial class RemPresence
        {
            float _pall;

            /// <summary>
            /// What lies over the plain stage in the second phase: a bruise that comes down from the top and in from the sides, with rags of ink along its lower edge. The band the two of them fight in stays as light as
            /// it was. It comes with the word of the change, goes when his domain opens, and is no layer of the stage: it is drawn over the backdrop and under every fighter.
            /// </summary>
            partial void Pall()
            {
                float entry = At(A.AriseEntry), leaves = At(A.EclipseDomain);
                bool there = RemLook.Phase(_f) == A.Arise && (entry < 0f || entry >= 54f) && _f.state != FState.KO || leaves >= 0f && leaves < 74f;
                _pall = Mathf.MoveTowards(_pall, there ? 1f : 0f, _dt * (there ? 1.1f : 2.2f));
                var cam = _pall > .01f ? Camera.main : null;
                if (cam == null || !cam.orthographic) return;
                float half = cam.orthographicSize, wide = half * cam.aspect, x = cam.transform.position.x, top = cam.transform.position.y + half + .5f, floor = Floor(_f);
                float breath = .5f + .5f * Mathf.Sin(_time * .8f), low = floor + 2.75f + .14f * breath;
                if (top <= low) return;
                Color dark = Color.Lerp(RmInk, RmDark, .55f).WithA(.80f * _pall), mid = RmDark.WithA(.52f * _pall), none = RmDark.WithA(0f);
                float seam = Mathf.Lerp(low, top, .45f);
                // down from the top in two steps, flat as the rest of it is
                _sky.Break();
                _sky.Add(new Vector2(x - wide - 1f, top), new Vector2(x - wide - 1f, seam), dark, mid);
                _sky.Add(new Vector2(x + wide + 1f, top), new Vector2(x + wide + 1f, seam), dark, mid);
                _sky.Break();
                _sky.Add(new Vector2(x - wide - 1f, seam), new Vector2(x - wide - 1f, low), mid, none);
                _sky.Add(new Vector2(x + wide + 1f, seam), new Vector2(x + wide + 1f, low), mid, none);
                // in from the sides
                for (int s = -1; s <= 1; s += 2)
                {
                    float edge = x + s * (wide + .2f), inner = x + s * wide * .68f;
                    _sky.Break();
                    _sky.Add(new Vector2(edge, low), new Vector2(inner, low), RmDark.WithA(.46f * _pall), none);
                    _sky.Add(new Vector2(edge, floor), new Vector2(inner, floor), RmDark.WithA(.34f * _pall), none);
                }
                // rags that hang out of it and sway. They belong to the stage and not to the picture's edge
                float first = Mathf.Floor((x - wide) / .9f) * .9f;
                for (float at = first; at < x + wide + .9f; at += .9f)
                {
                    int seed = Mathf.RoundToInt(at * 11f);
                    float deep = (.45f + .75f * TkDie(seed)) * _pall, sway = .10f * Mathf.Sin(_time * .9f + seed);
                    RmTalon(_sky, new Vector2(at, seam + .35f), new Vector2(at + .2f + sway, seam - deep), .20f + .16f * TkDie(seed + 3), .05f, seed, .35f, Color.Lerp(RmInk, RmDark, .4f).WithA(.50f * _pall));
                }
            }
        }
    }
}
