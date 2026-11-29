using UnityEngine;

namespace Kage
{
    /// <summary>Rock a drawn prop about its physical attachment, in the coordinates of its parallax layer.</summary>
    public sealed class SceneryMotion : MonoBehaviour
    {
        Vector2 _pivot;
        Vector3 _rest;
        float _degrees, _frequency, _phase, _elapsed;

        public static void Hinge(Transform part, Vector2 pivot, float degrees, float period, float phase)
        {
            var motion = part.gameObject.AddComponent<SceneryMotion>();
            motion._rest = part.localPosition;
            motion._pivot = pivot;
            motion._degrees = degrees;
            motion._frequency = Mathf.PI * 2f / period;
            motion._phase = phase;
            motion.Tick(0f);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            float phase = _elapsed * _frequency + _phase;
            float swing = 0.76f * Mathf.Sin(phase) + 0.24f * Mathf.Sin(phase * 2.37f + 0.4f);
            var rotation = Quaternion.Euler(0f, 0f, _degrees * swing);
            transform.localRotation = rotation;
            transform.localPosition = (Vector3)_pivot + rotation * (_rest - (Vector3)_pivot);
        }
    }
}
