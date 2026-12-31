using UnityEngine;
using static Kage.Silhouettes;
using Faces = System.Collections.Generic.List<(UnityEngine.Vector2[], UnityEngine.Color)>;

namespace Kage
{
    /// <summary>
    /// The scabbard Soma threw away: a picture on the deck and nothing else, so nobody trips over it. It takes over from his drawing on the frame his hand lets go of it
    /// (<see cref="SomaAbilities.Entry"/>), slides along the deck to where it stops, and lies there for all of "Two Breaths". It is cleared as his first phase opens: on a retry, or on a new round.
    /// With the stage it goes too. Gonryu's boards are made the same way (<see cref="GonryuBoards"/>).
    /// </summary>
    public sealed class SomaScabbard : MonoBehaviour
    {
        static readonly Color Ink = KMath.Hex("#060404"), Lacquer = KMath.Hex("#281F1E"), Shine = KMath.Hex("#625048"), Lemon = KMath.Hex("#EAD46A"), Deep = KMath.Hex("#C6AA46"), Iron = KMath.Hex("#423E40"),
            Wood = KMath.Hex("#AA8654");
        /// <summary>Under everything that moves, over the floor.</summary>
        const int Order = -500;
        /// <summary>Metres ahead of his feet: his hand lets go of it here, and here it stops. And the seconds in between.</summary>
        const float From = 1.0f, To = 4.3f, Slides = 0.55f;

        static Mesh _picture;
        Fighter _of;
        float _start, _way, _age;

        /// <summary>The frame his hand lets go. Nothing in a fight nobody looks at.</summary>
        internal static void Lay(Fighter f)
        {
            if (f == null || !f.PresentsCombat || !Application.isPlaying) return;
            Clear(f);
            var at = new GameObject("Soma's scabbard").AddComponent<SomaScabbard>();
            at._of = f;
            at._start = f.Pos.x;
            at._way = f.facing >= 0f ? 1f : -1f;
            at.transform.SetParent(f.transform.parent, false);
            if (_picture == null) _picture = Draw();
            MeshKit.MakeRenderer("Scabbard", at.transform, _picture, MeshKit.Alpha, Order);
            at.Place();
        }

        internal static void Clear(Fighter f)
        {
            foreach (var s in FindObjectsByType<SomaScabbard>(FindObjectsInactive.Include))
                if (s._of == f || s._of == null) MeshKit.DestroySafe(s.gameObject);
        }

        void LateUpdate()
        {
            if (_of == null) { MeshKit.DestroySafe(gameObject); return; }
            if (_age >= Slides) return;
            _age += Time.deltaTime;
            Place();
        }

        /// <summary>It turns over itself on the way, flat on the stone: from the side that is a shape that shortens and grows long again, twice.</summary>
        void Place()
        {
            float t = Mathf.Clamp01(_age / Slides), gone = 1f - (1f - t) * (1f - t);
            transform.position = new Vector3(_start + _way * Mathf.Lerp(From, To, gone), 0f, 0f);
            transform.localScale = new Vector3(_way * Mathf.Cos(gone * Mathf.PI * 4f) * (t < 1f ? 1f : Mathf.Sign(Mathf.Cos(gone * Mathf.PI * 4f))), 1f, 1f);
        }

        /// <summary>The scabbard on its side, 1.55 m long, a little bent, its mouth toward him: lacquer with one long light on it, two lemon bands, iron at both ends, the pale wood in its slit.</summary>
        static Mesh Draw()
        {
            const float half = .775f, thick = .052f;
            var p = new Faces();
            float Bow(float u) => .012f + .055f * u * u;            // the end stands a finger's breadth off the stone
            Vector2 At(float u, float side) => new(Mathf.Lerp(-half, half, u), Bow(u) + thick * (1f + side) * (1f - .12f * u));
            Vector2[] Strip(float a, float b, float low, float high)
            {
                const int n = 10;
                var r = new Vector2[2 * (n + 1)];
                for (int i = 0; i <= n; i++)
                {
                    float u = Mathf.Lerp(a, b, i / (float)n);
                    r[i] = At(u, low);
                    r[2 * n + 1 - i] = At(u, high);
                }
                return r;
            }
            p.Add((Strip(0f, 1f, -1f, 1f), Lacquer));
            p.Add((Strip(.03f, .47f, .52f, .80f), Wood));
            p.Add((Strip(.04f, .95f, .12f, .34f), Shine));
            foreach (float at in new[] { .11f, .47f })
            {
                p.Add((Strip(at - .022f, at + .022f, -1.12f, 1.12f), Lemon));
                foreach (float s in new[] { -.007f, .007f }) p.Add((Line(At(at + s, -1.05f), At(at + s, 1.05f), .006f), Deep));
            }
            p.Add((Strip(0f, .024f, -1.14f, 1.14f), Iron));
            p.Add((Strip(.955f, 1f, -1.12f, 1.12f), Iron));
            p.Add((Line(At(.955f, -1.1f), At(.955f, 1.1f), .008f), Ink));
            return MeshKit.PolyMultiShared(SceneryInk.Draw(p, .014f), Vector2.zero, "Soma's scabbard");
        }
    }
}
