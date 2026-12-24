using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant's close-quarters set (docs/raikon-ascendant-vfx.md, "Close-quarters set", 2026-12-01; drawn flat to match his sprites since
    /// SAN-210). These are frequent effects: each one is short (under a third of a second), sits on the striking blade or limb, and never covers the
    /// whole of the foe. The shape is the same in every phase; the material grows with it: phase 1 has steel, air and warm metal, phase 2 adds crimson arcs,
    /// and phase 3 a forked bolt and an arc into the floor.
    /// <list type="bullet">
    /// <item><see cref="CloseCrescent"/> with <see cref="CloseKind.Blade"/>: what a close cut sheds. The cut itself is the blade's own trail (<see cref="RaikonBladeTrail"/>).</item>
    /// <item><see cref="CloseCrescent"/> with <see cref="CloseKind.Limb"/>: the close kick, a short sharp streak on the boot's own path, with dust when low.</item>
    /// <item><see cref="CloseRam"/>: the close ram (hilt, fist, palm, elbow), a cone of hard shards behind one bow of force.</item>
    /// </list>
    /// Nothing here uses a tell's shape: no four-point star, no horizontal lens streak, and no crackle round his body.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The close-quarters crescent's material: the blade's crimson cut, or a kick's pale air.</summary>
        public enum CloseKind { Blade, Limb }

        /// <summary>The striking part's live world segment: <paramref name="inner"/> at the hand or knee, <paramref name="outer"/> at the tip or toe. False once the blow is over.</summary>
        public delegate bool StrikeSampler(out Vector2 inner, out Vector2 outer);

        /// <summary>An effect stops following its blow after this many seconds or this many metres of path (a dash-cut must not shed over the whole arena).</summary>
        public const float CloseMaxOpen = 0.4f, CloseMaxPath = 2.6f;

        static CutPath.Style KickStyle(int phase) => new()
        {
            width = 0.13f, thrust = 0.8f, length = 0.95f, life = 0.12f, core = 0.5f, body = phase == 0 ? Shear : Crimson, echo = phase == 0 ? Shear : Crimson,
        };

        /// <summary>
        /// The streak of a close blow on the real path of the blade or boot, while <paramref name="sample"/> returns it: <paramref name="lead"/> is the swing that
        /// led into the window, oldest first. Each place on it is gone 7 frames after the blow passed there, so nothing is left hanging when the limb is back.
        /// <paramref name="shape"/> false draws no streak, only what the blow sheds: his drawn blade leaves its own cut. <paramref name="floorY"/> is the floor under
        /// the fighters, for a low kick's dust and the phase-3 floor arc.
        /// </summary>
        public void CloseCrescent(StrikeSampler sample, CloseKind kind, int phase, float floorY, List<(Vector2 inner, Vector2 outer)> lead = null, bool shape = true)
        {
            if (sample == null || !sample(out var a, out var b)) return;
            bool blade = kind == CloseKind.Blade;
            var go = new GameObject(blade ? "CloseCut" : "CloseKick");
            go.transform.SetParent(transform, false);
            phase = Mathf.Clamp(phase, 0, 2);
            var fx = new CloseCrescentFx
            {
                go = go, v = this, sample = sample, blade = blade, phase = phase, floorY = floorY, seed = Random.value, shape = shape,
                style = blade ? RaikonBladeTrail.StyleOf(phase) : KickStyle(phase), life = CloseMaxOpen + 0.3f, unscaled = false,
                ink = new Ribbon("CloseInk", go.transform, MeshKit.Alpha, Order + 22),
                hot = new Ribbon("CloseHot", go.transform, AddHDR(2.6f), Order + 24),
            };
            if (Application.isPlaying) go.AddComponent<MeshOwner>().meshes.AddRange(new[] { fx.ink.mesh, fx.hot.mesh });
            _live.Add(fx);
            if (lead != null)
                for (int i = 0; i < lead.Count; i++) fx.path.Add(lead[i].inner, lead[i].outer, (i - lead.Count) / 60f);
            fx.Put(a, b);
            fx.Tick(0f);
        }

        /// <summary>
        /// The close ram: a blunt blow (the hilt, a fist, the palm, an elbow) at <paramref name="at"/> driving along <paramref name="dir"/>. Five hard shards punch out
        /// in a narrow cone and fly apart behind one bow of force that runs ahead of them; sparks go along the blow. 9 frames in all. From phase 2 (index 1) two
        /// arcs fork ahead, in phase 3 a short bolt runs on.
        /// </summary>
        public void CloseRam(Vector2 at, Vector2 dir, int phase, float scale = 1f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            phase = Mathf.Clamp(phase, 0, 2);
            float s = Mathf.Max(0.3f, scale), baseA = KMath.Ang(d);
            var shards = new Shard[5];
            for (int i = 0; i < shards.Length; i++)
            {
                float side = i - 2f;
                shards[i] = new Shard { angle = baseA + side * 15f + Random.Range(-4f, 4f), reach = (0.62f - 0.11f * Mathf.Abs(side)) * s * Random.Range(0.9f, 1.1f), half = (0.05f - 0.009f * Mathf.Abs(side)) * s };
            }
            Burst("CloseRam", at - d * 0.04f, shards, phase == 0 ? Shear : Crimson, 8 / 60f, false, 0.6f, Order + 26);
            ForceBow(at, d, 0.5f * s, 0.34f * s, phase == 0 ? Shear : Crimson);
            for (int i = 0; i < 7; i++)
            {
                Vector2 v = KMath.Dir(baseA + Random.Range(-32f, 32f)) * Random.Range(2.5f, 6f) * s;
                Spark(at, v, i % 3 == 0 ? Color.white : phase == 0 ? Metal : Crimson, 0.024f, Random.Range(0.16f, 0.3f));
            }
            if (phase >= 1)
            {
                Arc(at, at + KMath.Rot(d, 24f) * 0.5f * s, 0.12f, 0.016f);
                Arc(at, at + KMath.Rot(d, -24f) * 0.5f * s, 0.12f, 0.016f);
            }
            if (phase >= 2) Bolt(at + d * 0.1f, at + d * 0.85f * s + n * Random.Range(-0.15f, 0.15f), 0.026f, 0.2f, Crimson, 9, -1f, 2);
        }

        /// <summary>
        /// A pressure front: an open, squashed bow facing <paramref name="dir"/> that opens from <paramref name="r0"/> to <paramref name="r1"/> and runs
        /// on ahead of where it started while it thins. It is <paramref name="squash"/> as deep along the blow as it is wide across it, and sweeps
        /// <paramref name="sweepDeg"/> round the front. It is open at the back: a broken arc, not a full ring. With <paramref name="dark"/> it is
        /// alpha-blended: the blood-black backing.
        /// </summary>
        public void PressureArc(Vector2 c, Vector2 dir, float r0, float r1, float w0, Color col, float life, float squash = 0.45f, float sweepDeg = 210f, float k = 2.2f,
            bool dark = false)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            Dyn("PressureArc", dark ? MeshKit.Alpha : AddHDR(k), dark ? Order + 17 : Order + 21, life, false, (rib, u) =>
            {
                float e = KMath.Apply(Ease.OutExpo, u);
                float r = Mathf.Lerp(r0, r1, e), w = w0 * (1f - KMath.Apply(Ease.InQuad, u));
                Vector2 cc = c + d * r * 0.55f;
                const int seg = 22;
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg;
                    float a = Mathf.Lerp(-sweepDeg, sweepDeg, s) * 0.5f * Mathf.Deg2Rad;
                    Vector2 dl = d * (Mathf.Cos(a) * squash) + n * Mathf.Sin(a);
                    Color ce = col.WithA(col.a * Mathf.Sin(s * Mathf.PI) * (1f - u));
                    rib.Add(cc + dl * (r + w * 0.5f), cc + dl * Mathf.Max(0f, r - w * 0.5f), dark ? ce : ce.WithA(0f), ce);
                }
            });
        }

        /// <summary>The live close blow: follows its blade or limb while the window runs, then fades from where it began (see <see cref="CloseCrescent"/>).</summary>
        sealed class CloseCrescentFx : Fx
        {
            public Vfx v;
            public StrikeSampler sample;
            public bool blade, shape;
            public int phase;
            public float floorY, seed;
            public Ribbon ink, hot;
            public CutPath.Style style;
            public readonly CutPath path = new();
            float _nextShed;
            bool _closed;

            /// <summary>The next place of the blade or boot. When it turns back the blow is over.</summary>
            public void Put(Vector2 a, Vector2 b)
            {
                if (!path.Add(a, b, t)) { Close(); return; }
                if (t < _nextShed || path.Count < 2 || path.LastTime < t) return;
                _nextShed = t + 1f / 30f;
                Shed(b, path.Way.normalized);
            }

            public override void Tick(float u)
            {
                if (!_closed)
                {
                    if (t < CloseMaxOpen && path.Travel < CloseMaxPath && sample != null && sample(out var a, out var b)) Put(a, b);
                    else Close();
                }
                ink.Begin(); hot.Begin();
                if (shape) path.Draw(ink, hot, t, style, floorY + 0.02f, 0f, seed);
                ink.End(); hot.End();
            }

            /// <summary>Every other frame of the sweep: air and metal off the edge, a crimson arc from phase 2; dust under a low boot.</summary>
            void Shed(Vector2 at, Vector2 way)
            {
                if (blade)
                {
                    v.Spark(at, way * Random.Range(3f, 5.5f) + Random.insideUnitCircle * 0.6f, Random.value < 0.35f ? Color.white : phase == 0 ? Metal : Crimson, 0.022f, 0.16f);
                    if (phase >= 1) v.Arc(at, at + way * 0.3f + Random.insideUnitCircle * 0.08f, 0.09f, 0.014f);
                    return;
                }
                if (at.y - floorY < 0.4f) v.CelDust(new Vector2(at.x, floorY), way.x < 0f ? -1f : 1f, 0.6f, 3);
                if (phase >= 1) v.Arc(at - way * 0.25f, at + Random.insideUnitCircle * 0.05f, 0.08f, 0.013f);
            }

            /// <summary>The blow ended: sparks snap on past the point, and the storm with them.</summary>
            void Close()
            {
                _closed = true;
                life = t + style.life + 1f / 60f;
                path.End(t);
                if (path.Count < 2) return;
                Vector2 o = path.Tip, way = path.Way.normalized;
                if (!blade)
                {
                    if (phase >= 2 && o.y - floorY < 0.6f) v.Arc(o, new Vector2(o.x + way.x * 0.4f, floorY + 0.02f), 0.14f, 0.018f);
                    return;
                }
                for (int i = 0; i < 4; i++)
                    v.Spark(o, way * Random.Range(2.5f, 5.5f) + Random.insideUnitCircle, i % 2 == 0 ? Color.white : phase == 0 ? Metal : Crimson, 0.024f, Random.Range(0.16f, 0.28f));
                if (phase >= 2)
                {
                    v.Bolt(o, o + way * 0.8f + Random.insideUnitCircle * 0.2f, 0.026f, 0.2f, Crimson, 9, -1f, 2);
                    if (o.y - floorY < 1.7f) v.Arc(o, new Vector2(o.x + way.x * 0.3f, floorY + 0.02f), 0.14f, 0.018f);
                }
            }
        }
    }
}
