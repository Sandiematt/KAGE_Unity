using Effekseer;
using UnityEngine;

namespace Kage
{
    /// <summary>Effekseer accents layered over the existing attack silhouettes at release.</summary>
    public sealed class AkariAttackEffects : ScriptableObject
    {
        public EffekseerEffectAsset fanGust;
        public EffekseerEffectAsset faultBloom;

        static AkariAttackEffects _library;

        public static void Gust(Vector2 at, Vector2 direction, float size)
        {
            if (!EffekseerSystem.IsValid) return;
            if (_library == null) _library = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
            var handle = EffekseerSystem.PlayEffect(_library.fanGust, at);
            handle.SetRotation(Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            handle.SetScale(Vector3.one * size);
        }

        public static void Fracture(Vector2 at, float halfWidth)
        {
            if (!EffekseerSystem.IsValid) return;
            if (_library == null) _library = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
            var handle = EffekseerSystem.PlayEffect(_library.faultBloom, at);
            handle.SetScale(Vector3.one * halfWidth * .82f);
        }
    }
}
