using Effekseer;
using UnityEngine;

namespace Kage
{
    /// <summary>Effekseer accents layered over the existing attack silhouettes at release.</summary>
    public sealed class AkariAttackEffects : ScriptableObject
    {
        public EffekseerEffectAsset fanGust;
        public EffekseerEffectAsset faultBloom;
        public EffekseerEffectAsset hellwheel;
        public EffekseerEffectAsset bloodSun;
        public EffekseerEffectAsset[] phaseCuts;

        static AkariAttackEffects _library;

        /// <summary>Loads the effects and their textures (the splash's preload does, so her first attack doesn't wait for them).</summary>
        public static void Load()
        {
            if (_library == null) _library = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
        }

        static bool Ready()
        {
            if (!EffekseerSystem.IsValid) return false;
            Load();
            return _library != null;
        }

        public static void PhaseCut(Vector2 at, int phase, float size, float facing)
        {
            if (!Ready() || _library.phaseCuts == null || phase < 0 || phase >= _library.phaseCuts.Length) return;
            Cut(_library.phaseCuts[phase], at, size, facing);
        }

        public static void Hellwheel(Vector2 at, float facing)
        {
            if (Ready()) Cut(_library.hellwheel, at, .93f, facing);
        }

        static void Cut(EffekseerEffectAsset effect, Vector2 at, float size, float facing)
        {
            if (effect == null) return;
            var handle = EffekseerSystem.PlayEffect(effect, at);
            if (facing < 0f) handle.SetRotation(Quaternion.Euler(0f, 180f, 0f));
            handle.SetScale(Vector3.one * size);
        }

        public static void BloodSun(Vector2 at, Fighter owner)
        {
            var director = AkariDirector.Peek(owner);
            if (director == null || !director.RequiemActive || !Ready() || _library.bloodSun == null) return;
            director.ClearBloodSun();
            var handle = EffekseerSystem.PlayEffect(_library.bloodSun, at);
            handle.SetScale(new Vector3(1f, .8f, 1f));
            director.StopBloodSun = () => { if (EffekseerSystem.IsValid && handle.exists) handle.Stop(); };
        }

        public static void Gust(Vector2 at, Vector2 direction, float size)
        {
            if (!Ready() || _library.fanGust == null) return;
            var handle = EffekseerSystem.PlayEffect(_library.fanGust, at);
            handle.SetRotation(Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            handle.SetScale(Vector3.one * size);
        }

        public static void Fracture(Vector2 at, float halfWidth)
        {
            if (!Ready() || _library.faultBloom == null) return;
            var handle = EffekseerSystem.PlayEffect(_library.faultBloom, at);
            handle.SetScale(Vector3.one * halfWidth * .82f);
        }
    }
}
