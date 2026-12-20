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
        public Mesh openFan, closedFan, hannyaMask, haloCrown;
        public Mesh wheel, oniFangs, bloodSunEye, lotusBloom, tornadoFunnel, slashArc, spikePillar, fanDart, petalShard;
        public Material nearFan, farFan, nearClosed, farClosed, maskInk, wheelInk, petalInk;

        static AkariAttackEffects _library;
        internal static AkariAttackEffects Library { get { Load(); return _library; } }

        /// <summary>Loads the effects and their textures (the splash's preload does, so her first attack doesn't wait for them).</summary>
        public static void Load()
        {
            if (_library == null) _library = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
        }

        public static void PhaseCut(Vector2 at, int phase, float size, float facing)
        {
            if (!Library || phase < 0 || phase > 3) return;
            Vfx.I?.AkariRelease(at, phase, size, facing);
            if (_library.phaseCuts != null && phase < _library.phaseCuts.Length)
                Impact(_library.phaseCuts[phase], at, Vector3.one * size, Face(facing));
        }

        public static void Hellwheel(Vector2 at, float facing, int phase = 2)
        {
            if (!Library) return;
            Vfx.I?.AkariHellwheel(at, facing, phase, _library);
            Impact(_library.hellwheel, at, Vector3.one * .93f, Face(facing));
        }

        static Quaternion Face(float facing) => facing < 0f ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;

        static EffekseerHandle? Impact(EffekseerEffectAsset effect, Vector2 at, Vector3 size, Quaternion rotation)
        {
            if (!effect || !EffekseerSystem.IsValid || !Vfx.I) return null;
            var handle = EffekseerSystem.PlayEffect(effect, at);
            handle.SetRotation(rotation);
            handle.SetScale(size);
            handle.SetAllColor(new Color(1f, .84f, .65f, GameFeel.reduceFlash ? .28f : .8f));
            Vfx.I.AkariImpactCore(handle);
            return handle;
        }

        public static void BloodSun(Vector2 at, Fighter owner)
        {
            var director = AkariDirector.Peek(owner);
            if (director == null || !director.RequiemActive || !Library) return;
            director.ClearBloodSun();
            var stopEye = Vfx.I?.AkariSun(at);
            var core = Impact(_library.bloodSun, at, new Vector3(1f, .8f, 1f), Quaternion.identity);
            director.StopBloodSun = () =>
            {
                stopEye?.Invoke();
                if (core is EffekseerHandle handle && EffekseerSystem.IsValid && handle.exists) handle.Stop();
            };
        }

        public static void Gust(Vector2 at, Vector2 direction, float size, int phase = 0)
        {
            if (!Library) return;
            Vfx.I?.AkariCrescent(at, direction, size, phase);
            Impact(_library.fanGust, at, Vector3.one * size,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        public static void Fracture(Vector2 at, float halfWidth, int phase = 2, Transform follow = null)
        {
            if (!Library) return;
            Vfx.I?.AkariLotus(at, phase, 1.55f * halfWidth, .45f, follow, Vector2.up * .18f, true);
            Impact(_library.faultBloom, at, Vector3.one * halfWidth * .82f, Quaternion.identity);
        }
    }
}
