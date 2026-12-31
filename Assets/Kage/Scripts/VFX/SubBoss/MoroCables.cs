using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Where Moro's two cables run in the drawing that is on show, from the fist to the copper, so that his light has nothing to ride on but the cable he has. The places come out of the tables his drawings
    /// were made from (Resources/Kage/MoroCables.json, written by Tools/kage_combat/moro_cables.py whenever his sheets are packed again). A drawing that is not in it has no light on its cable.
    /// </summary>
    internal static class MoroCables
    {
        [System.Serializable] class File { public int points; public Clip[] clips; }
        [System.Serializable] class Clip { public string id; public bool both; public int[] pictures, places; }

        static File _file;
        static Dictionary<string, Clip> _clips;

        /// <summary>The way of a line, for one drawing. One at a time, on the main thread.</summary>
        internal const int Most = 16;
        static readonly Vector2[] Way = new Vector2[Most];
        static readonly float[] Uv = new float[2];
        static int _n;

        /// <summary>Read ahead of the first blow: when he comes into a fight.</summary>
        internal static void Load()
        {
            if (_clips != null) return;
            _clips = new Dictionary<string, Clip>();
            var text = Resources.Load<TextAsset>("Kage/MoroCables");
            if (text == null) return;
            _file = JsonUtility.FromJson<File>(text.text);
            foreach (var c in _file.clips) _clips[c.id] = c;
        }

        /// <summary>Takes up the way of his great hand's cable, or of the small one's. False when this drawing does not say where it runs.</summary>
        internal static bool Take(Fighter f, bool small)
        {
            _n = 0;
            var s = f.Sprites;
            if (s == null || s.Clip == null) return false;
            Load();
            if (!_clips.TryGetValue(s.Clip.id, out var clip) || small && !clip.both) return false;
            int at = System.Array.IndexOf(clip.pictures, s.Clip.At(s.Exposure));
            if (at < 0) return false;
            Vector2 tip;
            if (!small) tip = ActOnePlaces.Weapon(f, 1f);
            else if (!ActOnePlaces.OffWeapon(f, 1f, out tip)) return false;
            int points = _file.points, start = (at * (clip.both ? 2 : 1) + (small ? 1 : 0)) * points * 2;
            Vector2 stands = s.Stands;
            float facing = s.Facing, scale = s.Scale;
            for (int i = 0; i < points; i++)
            {
                Uv[0] = clip.places[start + i * 2] * .001f;
                Uv[1] = clip.places[start + i * 2 + 1] * .001f;
                Way[_n++] = SpriteFighterView.Anchor(s.Clip, Uv, stands, facing, scale);
            }
            Way[_n++] = tip;
            return true;
        }

        /// <summary>Metres from the fist to the copper.</summary>
        internal static float Length()
        {
            float all = 0f;
            for (int i = 1; i < _n; i++) all += Vector2.Distance(Way[i], Way[i - 1]);
            return all;
        }

        /// <summary>The place <paramref name="run"/> metres from the fist, on a smooth line through the known ones.</summary>
        internal static Vector2 At(float run)
        {
            for (int i = 1; i < _n; i++)
            {
                float step = Vector2.Distance(Way[i], Way[i - 1]);
                if (run <= step || i == _n - 1)
                {
                    float t = step > 1e-4f ? Mathf.Clamp01(run / step) : 1f;
                    Vector2 a = Way[Mathf.Max(0, i - 2)], b = Way[i - 1], c = Way[i], d = Way[Mathf.Min(_n - 1, i + 1)];
                    return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                }
                run -= step;
            }
            return _n > 0 ? Way[_n - 1] : default;
        }

        /// <summary>Where it comes down through a height on its last stretch, counted from the copper up. The copper itself when it nowhere does.</summary>
        internal static Vector2 Over(float height)
        {
            for (int i = _n - 1; i > 0; i--)
                if (Way[i - 1].y >= height && Way[i].y <= height)
                    return Vector2.Lerp(Way[i], Way[i - 1], Mathf.InverseLerp(Way[i].y, Way[i - 1].y, height));
            return _n > 0 ? Way[_n - 1] : default;
        }
    }
}
