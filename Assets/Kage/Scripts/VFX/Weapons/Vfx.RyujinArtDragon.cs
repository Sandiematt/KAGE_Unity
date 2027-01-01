using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sovereign of Ryūjin's rage art: a dragon's head as high as a gate, straight on, its left the mirror of its right. Behind both fighters but for its fangs, which shut over the foe. Its parts are
    /// made once, and only moved (<see cref="RyujinStorm.Skull"/>). It has no body, no neck and no way to go: it is the storm looking down.
    /// </summary>
    public partial class Vfx
    {
        sealed class RyujinHead : Fx
        {
            readonly StormCast _c;
            readonly Transform _mane, _mouth, _skull, _jaw, _upper, _lower;
            readonly MeshRenderer[] _all;
            readonly MaterialPropertyBlock _block = new();
            bool _shown = true;

            internal RyujinHead(StormCast c, Transform parent)
            {
                (_c, life, unscaled) = (c, 60f, true);
                go = new GameObject("Storm Sovereign");
                go.transform.SetParent(parent, false);
                int behind = c.behind;
                // cached and shared: nothing is cut up again for the next one
                _mane = Part("Mane", RyujinStorm.Mane, behind - 9);
                _mouth = Part("Mouth", RyujinStorm.Mouth, behind - 8);
                _jaw = Part("Jaw", RyujinStorm.Jaw, behind - 7);
                _skull = Part("Skull", RyujinStorm.Skull, behind - 6);
                _lower = Part("Lower fangs", RyujinStorm.LowerFangs, Order + 30);
                _upper = Part("Upper fangs", RyujinStorm.UpperFangs, Order + 31);
                _all = go.GetComponentsInChildren<MeshRenderer>();
                Show(false);

                Transform Part(string name, System.Collections.Generic.List<(Vector2[], Color)> shapes, int order) =>
                    MeshKit.MakeRenderer(name, go.transform, MeshKit.PolyMultiShared(shapes, Vector2.zero, name), MeshKit.Alpha, order).transform;
            }

            void Show(bool on)
            {
                if (_shown == on) return;
                _shown = on;
                foreach (var r in _all) r.enabled = on;
            }

            public override void Tick(float u)
            {
                if (_c.over || _c.Left <= 0f) { Show(false); life = Mathf.Min(life, t); return; }
                float here = _c.Here * _c.Left;
                Show(here > .01f);
                if (!_shown) return;
                float open = _c.Jaws, size = _c.Size, apart = .62f * open;
                go.transform.position = _c.Head(Vector2.zero);
                go.transform.localScale = new Vector3(size, size, 1f);
                _skull.localPosition = _upper.localPosition = new Vector3(0f, apart, 0f);
                _jaw.localPosition = _lower.localPosition = new Vector3(0f, -apart, 0f);
                // the jaw comes at the viewer as it falls open
                _jaw.localScale = _lower.localScale = new Vector3(1f + .05f * open, 1f + .1f * open, 1f);
                _mouth.localScale = new Vector3(1f, 1f + 1.05f * open, 1f);
                _mane.localPosition = new Vector3(0f, apart * .55f, 0f);
                _mane.localScale = new Vector3(1f + .012f * Mathf.Sin(_c.clock * 5f) + .03f * _c.heat, 1f + .016f * Mathf.Sin(_c.clock * 4.1f + 1f) + .03f * _c.heat, 1f);
                // dark as the cloud it comes out of until the lightning falls on it
                float lit = Mathf.Lerp(.5f, .86f, RyujinStorm.Ease01(StormSovereignArt.Awakes + 6, StormSovereignArt.Shocks[0], _c.frame)) + .4f * _c.heat * RyujinStorm.Light;
                _block.SetVector(MeshKit.PropColor, new Vector4(lit, lit, lit, here));
                foreach (var r in _all) r.SetPropertyBlock(_block);
            }
        }
    }
}
