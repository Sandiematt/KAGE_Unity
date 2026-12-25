using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>The Hollow Mimic's reflections (<see cref="Faults"/>): the round mirror it holds up, and Kage's own shape where his blow is caught and where it comes back to him.</summary>
    public partial class Vfx
    {
        // ---------------------------------------------------------------------------------------------- a figure in the cracks

        /// <summary>
        /// The drawing of a fighter as it stood at one moment, flat violet in two tones and cut into slats. It is copied once and cut anew every frame while the slats
        /// slide. The copy keeps a trace of the drawing's own light and dark, so Kage's eyes and scarf are still his.
        /// </summary>
        sealed class CrackedImage : Fx
        {
            struct Corner { public Vector2 p, uv; }

            const float Flat = 0.7f;
            static readonly Corner[] P = new Corner[8], Q = new Corner[8];

            readonly List<Corner> _shape = new();                // three to a triangle, metres from his feet, facing right
            readonly Mesh[] _mesh = new Mesh[2];
            readonly List<Vector3>[] _v = { new(), new() };
            readonly List<Vector2>[] _uv = { new(), new() };
            readonly List<Color>[] _c = { new(), new() };
            readonly List<int>[] _t = { new(), new() };

            internal Faults cracks;
            /// <summary>Where its feet stand now, the way it faces and its size.</summary>
            internal Vector2 at;
            internal float face = 1f, size = 1f;
            /// <summary>Where it set off from.</summary>
            internal Vector2 start;
            /// <summary>Kept, and nothing of it drawn.</summary>
            internal bool hidden;
            /// <summary>Moves it on: <see cref="Fx.t"/> is its age in seconds. False ends it.</summary>
            internal System.Func<CrackedImage, bool> step;

            /// <summary>Copies what is drawn of <paramref name="who"/> now. Null when nothing is.</summary>
            internal static CrackedImage Of(Fighter who, int order, Color light, Color dark)
            {
                var root = who.rig.Snapshot(light, order, silhouette: true);
                var drawn = root.GetComponentsInChildren<MeshRenderer>();
                if (drawn.Length == 0) { MeshKit.DestroySafe(root); return null; }
                var image = new CrackedImage { go = root };
                Vector2 feet = who.Sprites != null ? who.Sprites.Stands : who.Pos;
                float facing = who.Sprites != null ? who.Sprites.Facing : who.facing;
                foreach (var r in drawn)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var points = mesh.vertices;
                    var uv = mesh.uv;
                    foreach (int i in mesh.triangles)
                    {
                        Vector2 p = (Vector2)r.transform.TransformPoint(points[i]) - feet;
                        image._shape.Add(new Corner { p = new Vector2(p.x * facing, p.y), uv = i < uv.Length ? uv[i] : default });
                    }
                }
                // a picture is one renderer that holds its sheet; the many of a skeleton have no texture and become one flat shape
                var block = new MaterialPropertyBlock();
                bool picture = drawn.Length == 1 && who.Sprites != null;
                if (picture) drawn[0].GetPropertyBlock(block);
                if (!root.TryGetComponent<MeshOwner>(out var owner)) owner = root.AddComponent<MeshOwner>();
                for (int i = 0; i < 2; i++)
                {
                    var mesh = image._mesh[i] = new Mesh { name = "MimicImage" };
                    mesh.MarkDynamic();
                    owner.meshes.Add(mesh);
                    // Kage in his gear is copied with a material of his own (KageDresser.Copy)
                    var r = MeshKit.MakeRenderer(i == 0 ? "Light" : "Dark", root.transform, mesh, picture ? drawn[0].sharedMaterial : MeshKit.Alpha, order + i);
                    block.SetColor(MeshKit.PropFlashColor, i == 0 ? light : dark);
                    block.SetFloat(MeshKit.PropFlash, picture ? Flat : 1f);
                    r.SetPropertyBlock(block);
                    if (picture) StageSprites.KeepWhileDrawn(r, who.Sprites.Set.Whole);
                }
                foreach (var r in drawn) r.enabled = false;
                return image;
            }

            public override void Tick(float u)
            {
                if (go == null || step == null || !step(this)) { life = Mathf.Min(life, t); return; }
                for (int i = 0; i < 2; i++) { _v[i].Clear(); _uv[i].Clear(); _c[i].Clear(); _t[i].Clear(); }
                for (int i = 0; !hidden && i + 2 < _shape.Count; i += 3) Cut(_shape[i], _shape[i + 1], _shape[i + 2]);
                for (int i = 0; i < 2; i++)
                {
                    var mesh = _mesh[i];
                    mesh.Clear();
                    if (_v[i].Count == 0) continue;
                    mesh.SetVertices(_v[i]);
                    mesh.SetUVs(0, _uv[i]);
                    mesh.SetColors(_c[i]);
                    mesh.SetTriangles(_t[i], 0);
                }
            }

            void Cut(Corner a, Corner b, Corner c)
            {
                Vector2 Stand(Vector2 p) => at + new Vector2(p.x * face, p.y) * size;
                (a.p, b.p, c.p) = (Stand(a.p), Stand(b.p), Stand(c.p));
                float qa = cracks.Across(a.p), qb = cracks.Across(b.p), qc = cracks.Across(c.p);
                int first = cracks.Slat(Mathf.Min(qa, Mathf.Min(qb, qc))), last = Mathf.Min(cracks.Slat(Mathf.Max(qa, Mathf.Max(qb, qc))), first + 40);
                for (int k = first; k <= last; k++)
                {
                    if (!cracks.Span(k, 0.014f, out float from, out float to)) continue;
                    (P[0], P[1], P[2]) = (a, b, c);
                    int n = Clip(P, 3, Q, from, 1f);
                    n = Clip(Q, n, P, -to, -1f);
                    if (n < 3) continue;
                    int tone = k & 1, start = _v[tone].Count;
                    Vector2 shift = cracks.Shift(k);
                    for (int i = 0; i < n; i++)
                    {
                        _v[tone].Add(P[i].p + shift);
                        _uv[tone].Add(P[i].uv);
                        _c[tone].Add(Color.white);
                        if (i < 2) continue;
                        _t[tone].Add(start); _t[tone].Add(start + i - 1); _t[tone].Add(start + i);
                    }
                }
            }

            int Clip(Corner[] from, int n, Corner[] into, float edge, float sign)
            {
                int m = 0;
                for (int i = 0; i < n && m < into.Length - 1; i++)
                {
                    Corner a = from[i], b = from[(i + 1) % n];
                    float qa = cracks.Across(a.p) * sign - edge, qb = cracks.Across(b.p) * sign - edge;
                    if (qa >= 0f) into[m++] = a;
                    if (qa >= 0f == qb >= 0f) continue;
                    float t = qa / (qa - qb);
                    into[m++] = new Corner { p = Vector2.Lerp(a.p, b.p, t), uv = Vector2.Lerp(a.uv, b.uv, t) };
                }
                return m;
            }
        }

        const float MimicSlats = 0.27f;                      // metres between the cracks of a figure
        const float MimicBehind = 0.66f, MimicTall = 1.1f;   // Kage's shape stands out past its mane, metres behind it and too big

        CrackedImage MimicImage(Fighter f, Fighter who, float life, int behind, Color light, Color dark, System.Func<CrackedImage, bool> step)
        {
            if (who == null || who.rig == null || !MimicRoom(f, 3)) return null;
            var image = CrackedImage.Of(who, BehindBoth(f, behind), light, dark);
            if (image == null) return null;
            image.go.transform.SetParent(transform, true);
            image.life = life;
            image.step = step;
            image.at = who.Sprites != null ? who.Sprites.Stands : who.Pos;
            image.face = who.facing;
            image.cracks = new Faults(image.at + Vector2.up, f.facing, MimicSlats);
            _live.Add(image);
            Marks(f).live.Add((image, 3));
            image.Tick(0f);
            return image;
        }

        /// <summary><paramref name="q"/> of the way from a whole figure to nothing: the slats fly along their cracks and thin out.</summary>
        static bool MimicBreak(CrackedImage image, float q, float slip)
        {
            if (q >= 1f) return false;
            q = Mathf.Max(0f, q);
            image.cracks.slip = 0.02f + slip * KMath.Apply(Ease.OutExpo, q);
            image.cracks.gap = MimicSlats * 1.4f * q * q;
            return true;
        }

        /// <summary>
        /// Kage meets himself. The mirror or its crossed crescents caught his blow, and for a quarter of a second his own shape, as he struck, stands behind the Mimic the wrong
        /// way round and goes to pieces. It keeps the picture: when Yours lands, he is struck by it (<see cref="MimicReturn"/>).
        /// </summary>
        void MimicReflect(Fighter f)
        {
            const float Shown = 16f, Kept = 80f;              // frames: an answer to a plain parry comes up to 14 + 18 after it, and hit-stops lie between
            var marks = Marks(f);
            MimicStop(marks.image);
            marks.returned = false;
            float back = -1f;
            marks.image = MimicImage(f, f.opponent, Kept / 60f + 0.3f, 14, MimicBody, MimicDeep, image =>
            {
                float t = image.t * 60f;
                if (back < 0f && marks.returned) back = image.t;
                if (back >= 0f) return MimicStrikesToo(f, image, (image.t - back) * 60f);
                image.hidden = t >= Shown;
                if (image.hidden) return t < Kept;
                image.at = MimicStands(f) - new Vector2(f.facing * MimicBehind, 0f);
                image.face = f.facing;
                image.size = MimicTall;
                image.cracks.MoveTo(image.at + Vector2.up);
                return MimicBreak(image, (t - 2f) / (Shown - 2f) * 0.99f, 0.36f);
            });
        }

        /// <summary>
        /// Yours has landed, on him or on his guard: his own shape comes through the Mimic behind the two crescents and breaks on them. Not before, and not at all for a miss: a
        /// windup has only the light on its blades.
        /// </summary>
        void MimicReturn(Fighter f)
        {
            var marks = Marks(f);
            if (marks.image != null && marks.image.t < marks.image.life)
            {
                marks.returned = true;
                return;
            }
            float begun = -1f;
            marks.image = MimicImage(f, f.opponent, 0.4f, 14, MimicBody, MimicDeep, image =>
            {
                if (begun < 0f) begun = image.t;
                return MimicStrikesToo(f, image, (image.t - begun) * 60f);
            });
        }

        static Vector2 MimicStands(Fighter f) => f.Sprites != null ? f.Sprites.Stands : f.Pos;

        static bool MimicStrikesToo(Fighter f, CrackedImage image, float t)
        {
            image.hidden = false;
            if (t < 1f || image.face != f.facing)
            {
                image.start = MimicStands(f) - new Vector2(f.facing * MimicBehind, 0f);
                image.face = f.facing;
                image.size = MimicTall;
            }
            image.at = image.start + new Vector2(image.face * 0.34f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 8f)), 0f);
            image.cracks.MoveTo(image.at + Vector2.up);
            return MimicBreak(image, (t - 1f) / 9f, 0.24f);
        }

        /// <summary>It turned his blow aside with its crescents. The mirror flashes where the blades met, over the shared crimson of a foe's parry.</summary>
        internal void MimicParry(Fighter f, Vector2 at)
        {
            MimicReflect(f);
            MimicShatter(f, at, 0.9f);
        }

        /// <summary>It is no longer where it looks to be: the deck it sets off from cracks like glass, flat and no wider than its stance.</summary>
        internal void MimicLeave(Fighter f)
        {
            var m = f.move;
            int entry = f.StateEntries;
            var at = new Vector2(MimicStands(f).x, f.rig.groundY + 0.03f);
            var cracks = new Faults(at, f.facing, 0.15f, 28f);
            MimicPiece(f, "MimicLeave", Order - 12, 0.3f, false, 1, (rib, now) =>
            {
                if (!MimicPlaying(f, m, entry)) return false;
                float u = now / 0.3f, reach = 0.5f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u * 1.5f)), half = 0.045f * (1f - u * u);
                cracks.slip = 0.13f * KMath.Apply(Ease.OutExpo, u);
                cracks.gap = 0.09f * u * u;
                cracks.Sliver(rib, at, new Vector2(1f, 0f), reach, reach, half, MimicInk, -0.01f, 0.012f, 0.5f);
                cracks.Sliver(rib, at, new Vector2(1f, 0f), reach, reach, half, MimicDeep, 0.006f, 0f, 0.5f);
                cracks.Sliver(rib, at, new Vector2(1f, 0f), reach * 0.85f, reach * 0.85f, half * 0.4f, MimicLit, 0.006f, 0f, 0.5f);
                return true;
            });
        }

        // ---------------------------------------------------------------------------------------------- the mirror

        const float MirrorWide = 0.095f, MirrorHigh = 0.32f, MirrorTilt = -9f;

        /// <summary>
        /// The round mirror ahead of its crossed crescents, seen from the edge. Its slats close over five frames, on the frame it begins to catch, and it is gone on the
        /// frame it stops: while it is there and whole, a light blow from the front comes back.
        /// </summary>
        internal void MimicHoldMirror(Fighter f)
        {
            var m = f.move;
            if (m == null) return;
            var marks = Marks(f);
            int entry = f.StateEntries;
            float from = f.MoveTime;
            Vector2 held = default;
            var cracks = new Faults(f.Pos, f.facing, 0.17f, 50f);
            MimicPiece(f, "MimicMirror", MimicFront - 2, m.total / 60f, false, 4, (rib, now) =>
            {
                if (!MimicPlaying(f, m, entry) || f.MoveTime >= m.counterTo + 1) return false;
                float t = f.MoveTime - from, q = Mathf.Clamp01(t / 5f);
                // the arms bring it up and drop away from under it: once it stands, it stands
                if (q < 1f || held == default) held = MimicMirrorAt(f) - MimicStands(f);
                marks.mirror = MimicStands(f) + held;
                cracks.MoveTo(marks.mirror);
                cracks.slip = 0.025f + 0.32f * (1f - q) * (1f - q);
                cracks.gap = 0.010f + 0.05f * (1f - q);
                // the light runs over it once, slowly
                MimicGlass(rib, cracks, marks.mirror, f.facing, 1f, MimicLit, MimicDeep.WithA(0.62f), MimicPale, Mathf.Lerp(-0.05f, 0.05f, Mathf.Clamp01(t / 22f)));
                return true;
            });
        }

        static Vector2 MimicMirrorAt(Fighter f) => (MimicHand(f, true) + MimicHand(f, false)) * 0.5f + new Vector2(f.facing * 0.27f, 0.03f);

        static void MimicGlass(Ribbon rib, Faults cracks, Vector2 c, float face, float size, Color rim, Color glass, Color sheen, float light)
        {
            float x = MirrorWide * size, y = MirrorHigh * size, tilt = MirrorTilt * face;
            // rings and not discs under it: the glass lets the road through
            MimicRim(rib, cracks, c, x + 0.03f, y + 0.03f, 0.018f, tilt, MimicInk, -0.01f);
            MimicRim(rib, cracks, c, x + 0.012f, y + 0.012f, 0.024f, tilt, rim, 0.006f);
            cracks.Oval(rib, c, x - 0.012f, y - 0.012f, tilt, glass, 0.006f);
            if (sheen.a <= 0f) return;
            cracks.Sheen(rib, c, x - 0.03f, y - 0.03f, tilt, face * (0.03f + light) * size, 0.02f * size, 0.05f * face, rim, 0.006f);
            cracks.Sheen(rib, c, x - 0.03f, y - 0.03f, tilt, face * (light - 0.022f) * size, 0.007f * size, 0.05f * face, sheen, 0.006f);
        }

        static void MimicRim(Ribbon rib, Faults cracks, Vector2 c, float rx, float ry, float width, float tilt, Color colour, float crack)
        {
            const int n = 26;
            Vector2 a = default, b = default;
            for (int i = 0; i <= n; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / n);
                Vector2 outer = c + KMath.Rot(new Vector2(d.x * rx, d.y * ry), tilt), inner = c + KMath.Rot(new Vector2(d.x * (rx - width), d.y * (ry - width)), tilt);
                if (i > 0) cracks.Cut(rib, a, outer, inner, b, colour, crack);
                (a, b) = (outer, inner);
            }
        }

        /// <summary>It caught a blow: white for two frames, then its slats shoot apart.</summary>
        internal void MimicShatter(Fighter f, Vector2 at, float size)
        {
            float face = f.facing;
            var cracks = new Faults(at, face, 0.17f * size, 50f);
            MimicPiece(f, "MimicShatter", Order + 56, 10f / 60f, true, 5, (rib, now) =>
            {
                float t = now * 60f, q = Mathf.Clamp01((t - 1f) / 9f);
                cracks.slip = (0.025f + 0.34f * KMath.Apply(Ease.OutExpo, q)) * size;
                cracks.gap = (0.01f + 0.2f * q * q) * size;
                bool white = t < 2f;
                if (white) cracks.Oval(rib, at, (MirrorWide - 0.01f) * size, (MirrorHigh - 0.01f) * size, MirrorTilt * face, MimicInk, -0.03f);
                MimicGlass(rib, cracks, at, face, size, white ? MimicHot : MimicLit, white ? MimicHot : MimicBody, white ? default : MimicPale, 0.01f);
                return true;
            });
        }

        internal void MimicCaught(Fighter f, Vector2 at)
        {
            var marks = Marks(f);
            MimicShatter(f, (marks.mirror - at).sqrMagnitude < 0.8f * 0.8f ? marks.mirror : at, 1.3f);
            MimicSparks(f, at, new Vector2(f.facing, 0.4f), 5, 40f);
            MimicReflect(f);
        }

        /// <summary>Nobody touched it. It goes dull, its slats come loose and drop: it stands open now.</summary>
        internal void MimicSpent(Fighter f)
        {
            float face = f.facing;
            MimicNow(f);
            Vector2 at = MimicMirrorAt(f), held = Marks(f).mirror;
            if ((held - at).sqrMagnitude < 1f) at = held;
            var cracks = new Faults(at, face, 0.17f, 50f);
            MimicPiece(f, "MimicSpent", MimicFront - 2, 0.3f, false, 2, (rib, now) =>
            {
                float q = now / 0.3f;
                Vector2 c = at + Vector2.down * (0.42f * q * q);
                cracks.MoveTo(c);
                cracks.slip = 0.025f + 0.1f * KMath.Apply(Ease.OutExpo, q);
                cracks.gap = 0.01f + 0.19f * q * q;
                MimicGlass(rib, cracks, c, face, 1f, MimicAshLit, MimicAshDark, default, 0f);
                return true;
            });
        }
    }
}
