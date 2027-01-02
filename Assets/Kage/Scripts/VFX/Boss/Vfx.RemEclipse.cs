using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What is round Corrupted Rem in his last phase (docs/act4-sprite-moves/corrupted_rem.md): the black arch behind his head, whose three eyes look at Kage and never all shut together, and the light that his breast
    /// draws in. The change into it, and the domain behind everything (<see cref="AbyssalEclipse"/>), which is opened and shut by what he is doing and by nobody else.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemEclipse()
        {
            RmOn(C.EclipsePrays, "siphon_fold", (v, f, _, _) => v.RemDraws(f, 50, .9f));
            RmOn(C.EclipseSilence, null, (_, f, _, _) => { GameFeel.Flash(RmInk.WithA(.72f), .9f); GameFeel.SlowMo(.45f, .18f); });
            RmOn(C.EclipseOpens, "finale_start", (v, f, _, _) =>
            {
                AbyssalEclipse.Open(f);
                v.RemShock(f);
                v.RemDeckRing(f, f.Pos.x, 4.6f, .8f, RmLight);
                v.RemDeckRing(f, f.Pos.x, 2.8f, .6f, RmSoft);
                GameFeel.Shake(.6f);
            });
            RmOn(C.EclipseRoars, "phase3_roar", (v, f, _, _) =>
            {
                AbyssalEclipse.Flare(f, 1f, 40);
                AbyssalEclipse.Crack(f);
                v.RemRoar(f, 20);
            });
            RmOn(C.EclipseHangs, "phase3_hang", (_, f, _, _) => AbyssalEclipse.Blink(f));
        }

        /// <summary>Everything runs in to his breast for so many frames of the move: short strokes that start out of nothing and end in the black.</summary>
        internal void RemDraws(Fighter f, int frames, float far)
        {
            var m = f.move;
            float began = f.MoveTime;
            Track("RemDraws", MeshKit.Alpha, Order + 40, 4f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > began + frames) return false;
                float t = f.MoveTime - began, all = Mathf.Min(1f, t / 12f) * Mathf.Clamp01((began + frames - f.MoveTime) / 6f);
                Vector2 c = Chest(f);
                for (int i = 0; i < 16; i++)
                {
                    float u = Mathf.Repeat(t / 26f + TkDie(i * 7), 1f), a = 360f * TkDie(i * 13 + (int)(t / 26f + TkDie(i * 7)) * 31), from = far * (.7f + .9f * TkDie(i * 5));
                    Vector2 d = KMath.Dir(a + 50f * u), n = new(-d.y, d.x);
                    float at = Mathf.Lerp(from, .12f, u * u), len = .10f + .26f * u;
                    Vector2 p = c + d * at, q = c + d * (at + len) - n * (.10f * u);
                    float w = .020f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.1f)) * all;
                    Brush.Splinter(r, q, p, .03f, w + .010f * all, .4f, RmInk);
                    Brush.Splinter(r, q, p, .03f, w, .4f, i % 3 == 0 ? RmSoft : i % 3 == 1 ? RmLight : RmMid);
                }
                return true;
            });
        }

        /// <summary>He roars: rings that are not quite round go out from his head, and the picture shakes with them.</summary>
        internal void RemRoar(Fighter f, int frames)
        {
            var m = f.move;
            float began = f.MoveTime, last = -99f;
            Track("RemRoar", MeshKit.Alpha, Order + 39, 2f, (r, _) =>
            {
                float t = f.MoveTime - began;
                if (!Playing(f, m) || t > frames + 16f) return false;
                if (t < frames && t - last > 4f) { last = t; GameFeel.Shake(.16f); GameFeel.Punch(.05f); }
                Vector2 c = Eyes(f) + new Vector2(f.facing * .12f, -.05f);
                for (int i = 0; i < 6; i++)
                {
                    float u = (t - i * 4f) / 16f;
                    if (u <= 0f || u >= 1f || i * 4f > frames) continue;
                    float radius = .25f + 3.1f * TkQuick(u), w = .050f * (1f - u);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * 51.4f + 23f * i, more = 1f + .09f * (TkDie(i * 11 + k) - .5f);
                        RmHoop(r, c, radius * more, w * (.6f + .7f * TkDie(k + i * 3)), i % 2 == 0 ? RmLight : RmMid, .82f, a, a + 38f + 10f * TkDie(k * 5 + i));
                    }
                }
                return true;
            });
        }

        /// <summary>An eye: dark round it, the violet of its white, rays, and the black in the middle. <paramref name="open"/> 0 to 1, <paramref name="look"/>: where it looks, at most one long.</summary>
        static void RmEye(Ribbon r, Vector2 c, float tilt, float wide, float open, Vector2 look, float blaze)
        {
            if (wide < .01f) return;
            Vector2 along = KMath.Dir(tilt), up = new(-along.y, along.x);
            void Lens(float sx, float sy, Color col)
            {
                r.Break();
                const int k = 14;
                for (int i = 0; i <= k; i++)
                {
                    float t = i / (float)k * 2f - 1f, h = Mathf.Pow(Mathf.Max(0f, 1f - t * t), 1.4f) * wide * .62f * sy * Mathf.Max(.03f, open);
                    Vector2 p = c + along * (t * wide * sx);
                    r.Add(p + up * h, p - up * h, col, col);
                }
                r.Break();
            }
            Lens(1.46f, 1.34f, RmMid); Lens(1.24f, 1.18f, RmInk); Lens(1f, 1f, RmMid); Lens(.90f, .86f, RmLight);
            if (open < .25f) return;
            float s = wide * .50f * Mathf.Min(1f, open * 1.3f);
            Vector2 p0 = c + Vector2.ClampMagnitude(look, 1f) * (wide * .26f);
            TkHoop(r, p0, s * .5f, s * .5f, RmInk);
            TkHoop(r, p0, s * .44f, s * .44f, RmSoft);
            TkHoop(r, p0, s * .30f, s * .30f, blaze > .5f ? RmSoft : RmLight);
            TkHoop(r, p0, s * .17f, s * .17f, RmInk);
            if (blaze <= .02f) return;
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = KMath.Dir(tilt + i * 45f);
                Brush.Splinter(r, c + d * wide * .7f, c + d * wide * (1.1f + 1.6f * blaze * (i % 2 == 0 ? 1f : .55f)), 0f, wide * .10f * blaze, .3f, i % 2 == 0 ? RmSoft : RmLight);
            }
        }

        sealed partial class RemPresence
        {
            Transform _arch;
            MeshRenderer _archR;
            float _halo, _blaze;
            readonly float[] _lid = { 1f, 1f, 1f }, _shut = new float[3];
            Vector2 _haloAt;
            int _blinks;
            bool _domain;

            /// <summary>The arch is one mesh, put together from its outlines once, the first time he is seen in it.</summary>
            void BuildArch()
            {
                _arch = new GameObject("RemHalo").transform;
                _arch.SetParent(_go.transform, false);
                var parts = new List<CombineInstance>();
                void Of(float[][] rings, Color c)
                {
                    foreach (var ring in rings)
                    {
                        var pts = new Vector2[ring.Length / 2];
                        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(ring[i * 2], ring[i * 2 + 1]);
                        parts.Add(new CombineInstance { mesh = MeshKit.PolyShared(pts, c, "RemHaloPart"), transform = Matrix4x4.identity });
                    }
                }
                Of(RemHaloShape.Arch, RmInk); Of(RemHaloShape.Fold, KMath.Hex("#241D27")); Of(RemHaloShape.Reflection, RmDark); Of(RemHaloShape.Accent, KMath.Hex("#30163E")); Of(RemHaloShape.Glint, RmMid);
                var mesh = new Mesh { name = "RemHalo" };
                mesh.CombineMeshes(parts.ToArray(), true, false);
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(4f, 4f, 1f));
                _archR = MeshKit.MakeRenderer("Arch", _arch, mesh, MeshKit.Alpha, FightBuilder.FoeSortOrder - 6);
                if (_go.TryGetComponent(out MeshOwner owner)) owner.meshes.Add(mesh);
            }

            /// <summary>Nothing of it is there before the roar of the change, and it goes out with him.</summary>
            partial void Halo(bool there)
            {
                float entry = At(A.EclipseDomain);
                bool has = there && RemLook.Phase(_f) == A.Eclipse && (entry < 0f || entry >= 96f) && !_f.Kneeling && At(A.TenfoldBroken) < 0f;
                Domain(entry);
                _halo = _f.Vanished ? 0f : Mathf.MoveTowards(_halo, has ? 1f : 0f, _dt * (has ? 2.6f : 5f));
                if (_halo <= .01f) { if (_archR != null) _archR.enabled = false; return; }
                if (_arch == null) BuildArch();

                float face = _f.facing, grow = TkQuick(_halo);
                Vector2 eyes = Eyes(_f), want = eyes + new Vector2(-face * .12f, -.055f);
                // it hangs a little after his head, as if it followed him of its own will
                _haloAt = (_haloAt - want).sqrMagnitude > .8f ? want : Vector2.Lerp(_haloAt, want, 1f - Mathf.Exp(-16f * _dt));
                Vector2 at = _haloAt + new Vector2(0f, .018f * Mathf.Sin(_time * 1.7f));
                float turn = 2.2f * Mathf.Sin(_time * .9f), size = Mathf.Lerp(.35f, 1f, grow);
                _arch.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
                _arch.localScale = new Vector3(face * size, size, 1f);
                _archR.enabled = true;

                // a great cast: all three blaze
                bool casts = At(A.FivefoldVerdict) >= 0f || At(A.TenfoldBeats) >= 0f || At(A.VoidThreads) >= 48f || At(A.EclipseCollapse) >= 90f || entry >= 96f && entry < 120f;
                _blaze = Mathf.MoveTowards(_blaze, casts ? 1f : 0f, _dt * 4f);
                Vector2 him = _f.opponent != null && _f.opponent.rig != null ? Chest(_f.opponent) : at + new Vector2(face, 0f);
                var rot = Quaternion.Euler(0f, 0f, turn);
                for (int i = 0; i < 3; i++)
                {
                    var e = RemHaloShape.Eyes[i];
                    Vector2 p = at + (Vector2)(rot * new Vector3(e[0] * face * size, e[1] * size, 0f));
                    // one of them shuts now and then, never two at once
                    if (_shut[i] > 0f) _shut[i] -= _dt;
                    else if (_blaze < .1f && _blinks % 3 == i && TkDie((int)(_time * 2f) * 19 + i) > .82f) { _shut[i] = .16f; _blinks++; }
                    _lid[i] = Mathf.MoveTowards(_lid[i], _shut[i] > .05f ? 0f : 1f, _dt * 14f);
                    RmEye(_behind, p, (e[2] + (face < 0f ? 0f : 0f)) * face + turn, .066f * size, _lid[i] * grow, (him - p).normalized, _blaze);
                }
            }

            /// <summary>The domain is there as long as he is in his last phase and stands. A jump into that phase (the dev arena) opens it at once.</summary>
            void Domain(float entry)
            {
                bool should = RemLook.Phase(_f) == A.Eclipse && _f.state != FState.KO && _f.health > 0f && (entry < 0f || entry >= 74f);
                if (should && !AbyssalEclipse.IsOpen(_f)) { if (entry < 0f && _f.PresentsCombat) AbyssalEclipse.Open(_f, true); }
                else if (!should && (_domain || RemLook.Phase(_f) != A.Eclipse && entry < 0f && AbyssalEclipse.IsOpen(_f))) AbyssalEclipse.Close(_f, RemLook.Phase(_f) != A.Eclipse);
                _domain = AbyssalEclipse.IsOpen(_f) && should;
            }
        }
    }
}
