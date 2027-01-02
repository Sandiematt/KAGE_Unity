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
            /// What lies over the plain stage in the second phase: a bruise that comes down from the top and in from the sides, with threads of ink that hang out of its lower edge. The band the two of them fight in stays as light as
            /// it was. It comes with the word of the change, goes when his domain opens, and is no layer of the stage: it is drawn over the backdrop and under every fighter.
            /// </summary>
            partial void Pall()
            {
                float entry = At(A.AriseEntry), leaves = At(A.EclipseDomain);
                bool there = RemLook.Phase(_f) == A.Arise && (entry < 0f || entry >= 54f) && _f.state != FState.KO || leaves >= 0f && leaves < 74f;
                _pall = Mathf.MoveTowards(_pall, there ? 1f : 0f, _dt * (there ? 1.1f : 2.2f));
                if (_pall <= .01f) return;
                // in the stage's own places, so that no shake and no zoom of the camera shows where it ends
                float floor = _f.Floor, left = _f.StageLeft - 7f, right = _f.StageRight + 7f, breath = .5f + .5f * Mathf.Sin(_time * .8f), low = floor + 2.55f + .12f * breath, seam = floor + 3.7f, top = floor + 12f;
                Color dark = Color.Lerp(RmInk, RmDark, .62f).WithA(.90f * _pall), none = RmDark.WithA(0f);
                _sky.Break();
                _sky.Add(new Vector2(left, top), new Vector2(left, seam), dark, dark);
                _sky.Add(new Vector2(right, top), new Vector2(right, seam), dark, dark);
                _sky.Break();
                _sky.Add(new Vector2(left, seam), new Vector2(left, low), dark, none);
                _sky.Add(new Vector2(right, seam), new Vector2(right, low), dark, none);
                // in from both ends of the stage
                for (int s = -1; s <= 1; s += 2)
                {
                    float wall = s < 0 ? _f.StageLeft : _f.StageRight, edge = s < 0 ? left : right;
                    _sky.Break();
                    _sky.Add(new Vector2(edge, seam), new Vector2(edge, floor), RmDark.WithA(.62f * _pall), RmDark.WithA(.62f * _pall));
                    _sky.Add(new Vector2(wall, seam), new Vector2(wall, floor), RmDark.WithA(.62f * _pall), RmDark.WithA(.62f * _pall));
                    _sky.Add(new Vector2(wall - s * 2.6f, seam), new Vector2(wall - s * 2.6f, floor), none, none);
                }
                // threads of ink that hang out of it, thin and long, and wind a little
                for (float at = Mathf.Floor(left + 5f); at < right - 5f; at += .8f)
                {
                    int seed = Mathf.RoundToInt(at * 13f);
                    float k = TkDie(seed), length = (.35f + 1.05f * k * k) * _pall;
                    Vector2 root = new(at + .5f * (TkDie(seed + 2) - .5f), seam + .25f);
                    RmStrand(_sky, root, Vector2.down, .25f + length, .05f, _time * 1.1f + seed, .020f + .026f * TkDie(seed + 5), Color.Lerp(RmInk, RmDark, .45f).WithA(.95f * _pall));
                }
            }
        }
    }
}
