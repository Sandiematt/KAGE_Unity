using UnityEngine;

namespace Kage
{
    public sealed partial class AkariAura
    {
        MeshRenderer _hannya, _innerCrest, _outerCrest;
        MaterialPropertyBlock _lacquer;

        void BuildCrests()
        {
            _lacquer ??= new MaterialPropertyBlock();
            var kit = AkariAttackEffects.Library;
            if (!kit) return;
            if (kit.hannyaMask && kit.maskInk)
                _hannya = MeshKit.MakeRenderer("Akari_HannyaMask", _root.transform, kit.hannyaMask, kit.maskInk, DreadOrder + 7);
            if (kit.haloCrown && kit.wheelInk)
            {
                _innerCrest = MeshKit.MakeRenderer("Akari_HaloCrown", _root.transform, kit.haloCrown, kit.wheelInk, DreadOrder + 4);
                _outerCrest = MeshKit.MakeRenderer("Akari_RequiemCrown", _root.transform, kit.haloCrown, kit.wheelInk, DreadOrder + 3);
            }
            HideCrests();
        }

        void HideCrests()
        {
            if (_hannya) _hannya.enabled = false;
            if (_innerCrest) _innerCrest.enabled = false;
            if (_outerCrest) _outerCrest.enabled = false;
        }

        void TurnCrests(Vector2 head, float radius, float alpha)
        {
            if (!_innerCrest || _phase < 1 || _ring < .01f || Dimmed || _f.Vanished) return;
            float reveal = _ring * alpha;
            float rock = Mathf.Sin(_t * 1.8f);
            void Ring(MeshRenderer ring, float size, float turn, float tilt, float weight)
            {
                var tr = ring.transform;
                tr.position = new Vector3(head.x, head.y, 1.6f);
                tr.localScale = Vector3.one * size;
                tr.localRotation = Quaternion.Euler(tilt, rock * 18, turn);
                _lacquer.SetColor("_PhaseDark", AkariFight.PhaseDark[_phase]);
                _lacquer.SetColor("_PhaseBase", AkariFight.PhaseBase[_phase]);
                _lacquer.SetColor("_PhaseHigh", Color.Lerp(AkariFight.PhaseHigh[_phase], Pollen, .72f));
                _lacquer.SetVector(MeshKit.PropColor, new Vector4(1, 1, 1, weight * reveal));
                ring.SetPropertyBlock(_lacquer);
                ring.enabled = true;
            }
            Ring(_innerCrest, radius * 1.18f, _turn, 12 + rock * 6, .86f);
            if (_phase == 3 || _haloOn)
                Ring(_outerCrest, radius * (1.42f + .09f * Halo), -_turn * 2f, -18 + rock * 7, .56f);
        }

        void RaiseMask(Vector2 centre, float size, float alpha, float wake)
        {
            float rise = _shiftT < 0 ? 1 : KMath.Apply(Ease.OutCubic, Mathf.Clamp01(_shiftT / .52f));
            var tr = _hannya.transform;
            tr.position = new Vector3(centre.x, centre.y + size * (.18f - .72f * (1 - rise)), .8f);
            tr.localRotation = Quaternion.Euler((1 - rise) * 32, 7 * Mathf.Sin(_t * 2), 2 * Mathf.Sin(_t));
            tr.localScale = Vector3.one * (size * (1.95f + .24f * wake));
            _lacquer.SetVector(MeshKit.PropColor, new Vector4(.94f, .83f, .84f, Mathf.Pow(alpha, .45f) * rise));
            _lacquer.SetFloat("_Hannya", 1);
            _hannya.SetPropertyBlock(_lacquer);
            _hannya.enabled = !_f.Vanished;
        }
    }
}
