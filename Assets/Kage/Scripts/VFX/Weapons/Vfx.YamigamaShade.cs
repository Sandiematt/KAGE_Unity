using System;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kage in ink: his own picture as he stands there, dressed, drawn black with a violet line, orchid eyes and a lit scythe
    /// (Resources/Kage/Weapons/YamigamaInk.shader). His dash dissolves into it, the shadow-step goes down in it, and the Requiem's clones are made of it.
    /// </summary>
    public partial class Vfx
    {
        static Shader _inkShader;
        static Material _inkMaterial;
        static readonly int InkRect = Shader.PropertyToID("_Rect"), InkSize = Shader.PropertyToID("_Size"), InkRim = Shader.PropertyToID("_Rim"),
            InkGlow = Shader.PropertyToID("_Glow"), InkEye = Shader.PropertyToID("_Eye"), InkLine = Shader.PropertyToID("_Ink"), InkWay = Shader.PropertyToID("_Way");

        static Material InkMaterial
        {
            get
            {
                if (_inkMaterial != null) return _inkMaterial;
                if (_inkShader == null) _inkShader = Resources.Load<Shader>("Kage/Weapons/YamigamaInk");
                return _inkMaterial = _inkShader != null ? new Material(_inkShader) { name = "Yamigama ink", renderQueue = 3000 } : null;
            }
        }

        /// <summary>One picture of his in ink. Null-safe: a fighter without a drawing gives none, and nothing is shown.</summary>
        sealed class InkPicture
        {
            GameObject _root;
            Mesh _quad;
            MeshRenderer _r;
            readonly MaterialPropertyBlock _block = new();
            Vector2 _feet, _size, _low, _eye;
            Vector2 _hand;
            float _facing;
            bool _hasEye;

            // ---- what it shows ----
            public Vector2 at;
            public float facing = 1f, floor = float.NaN, eaten, alpha = 1f, eyes = 1f, line = .01f, scarf = 1f, rim = .95f;
            public bool fromTop, edgesAlone;
            public Vector2 way;
            public float seed = 1f;
            /// <summary>Metres ahead of his feet where the picture ends: a clone's own chain is drawn by <see cref="RequiemChain"/>, not by his.</summary>
            public float reach = 9f;

            public bool There => _root != null;
            /// <summary>The fist that throws the chain, in the world, where this picture stands.</summary>
            public Vector2 Hand => at + new Vector2((_hand.x - _feet.x) * _facing * facing, _hand.y - _feet.y);

            /// <summary>Takes the picture he shows now. <paramref name="margin"/>: metres round it that ink may stream into.</summary>
            public bool Take(Fighter kage, Transform under, int order, float margin)
            {
                if (kage == null || kage.rig == null || kage.Sprites == null || InkMaterial == null) return false;
                var root = kage.rig.Snapshot(Color.black, order, silhouette: true);
                var r = root.GetComponentInChildren<MeshRenderer>();
                var block = new MaterialPropertyBlock();
                if (r != null) r.GetPropertyBlock(block);
                var picture = r != null ? block.GetTexture(MeshKit.PropMainTex) : null;
                var shape = r != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (picture == null || shape == null || shape.vertexCount == 0) { MeshKit.DestroySafe(root); return false; }
                Drop();
                (_root, _r) = (root, r);
                root.transform.SetParent(under, true);

                // where the picture lies in its texture, from the mesh that shows it
                Vector3[] vertices = shape.vertices;
                Vector2[] uvs = shape.uv;
                Vector2 low = vertices[0], high = vertices[0], from = uvs[0], to = uvs[0];
                for (int i = 1; i < vertices.Length; i++)
                {
                    low = Vector2.Min(low, vertices[i]); high = Vector2.Max(high, vertices[i]);
                    from = Vector2.Min(from, uvs[i]); to = Vector2.Max(to, uvs[i]);
                }
                Vector2 span = high - low;
                Vector3 scale = r.transform.lossyScale;
                _size = new Vector2(span.x * Mathf.Abs(scale.x), span.y * Mathf.Abs(scale.y));
                Vector2 edge = new(margin / Mathf.Max(1e-4f, _size.x), margin / Mathf.Max(1e-4f, _size.y));
                _quad = new Mesh
                {
                    name = "Yamigama ink",
                    vertices = new Vector3[] { low - span * edge, new(high.x + span.x * edge.x, low.y - span.y * edge.y), high + span * edge, new(low.x - span.x * edge.x, high.y + span.y * edge.y) },
                    uv = new Vector2[] { -edge, new(1f + edge.x, -edge.y), Vector2.one + edge, new(-edge.x, 1f + edge.y) },
                    colors = new[] { Color.white, Color.white, Color.white, Color.white },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                };
                _quad.RecalculateBounds();
                r.GetComponent<MeshFilter>().sharedMesh = _quad;
                r.sharedMaterial = InkMaterial;
                _block.Clear();
                _block.SetTexture(MeshKit.PropMainTex, picture);
                _block.SetVector(InkRect, new Vector4(from.x, from.y, to.x, to.y));

                _feet = kage.Sprites.Stands;
                _facing = Mathf.Sign(scale.x);
                _low = r.transform.TransformPoint(low);
                _hasEye = kage.Sprites.Point(SpritePoint.Eyes, out var eye, out _);
                if (!_hasEye) eye = _feet + new Vector2(.18f * _facing, 1.45f);
                Vector2 on = r.transform.InverseTransformPoint(eye);
                _eye = new Vector2((on.x - low.x) / span.x, (on.y - low.y) / span.y);
                Vector2 grip = kage.SeenWeapon(0f);
                bool cast = (kage.SeenWeapon(1f) - grip).sqrMagnitude > .85f * .85f;
                _hand = cast ? grip : kage.Sprites.Point(SpritePoint.HandL, out var fist, out _) ? fist : _feet + new Vector2(.42f * _facing, 1.2f);
                reach = cast ? Mathf.Max(.5f, Mathf.Abs(grip.x - _feet.x) + .09f) : 9f;
                Show();
                return true;
            }

            public void Show()
            {
                if (_root == null) return;
                float turn = _facing * Mathf.Sign(facing);          // 1: as he stands, -1: mirrored about his feet
                _root.transform.position = new Vector3(at.x - turn * _feet.x, at.y - _feet.y, 0f);
                _root.transform.localScale = new Vector3(turn, 1f, 1f);
                float low = at.y + (_low.y - _feet.y), deck = float.IsNaN(floor) ? -9f : (floor - low) / _size.y;
                float ahead = reach > 5f ? 9f : ((_feet.x - _low.x) * _facing + reach) / _size.x;
                _block.SetVector(InkSize, new Vector4(_size.x, _size.y, deck, ahead));
                _block.SetVector(InkRim, new Vector4(.55f, .08f, 1.7f, rim));
                _block.SetVector(InkGlow, new Vector4(.42f, .06f, 1.3f, rim > 0f ? .9f : 0f));
                _block.SetVector(InkEye, new Vector4(_eye.x, _eye.y, _hasEye ? .09f : .3f, eyes));
                _block.SetVector(InkLine, new Vector4(line, eaten, seed, scarf));
                // the picture's own x runs the way he faces
                _block.SetVector(InkWay, new Vector4(way.x * Mathf.Sign(facing), way.y, fromTop ? 1f : 0f, edgesAlone ? 1f : 0f));
                _block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
                _r.SetPropertyBlock(_block);
            }

            public void Drop()
            {
                if (_quad != null) MeshKit.DestroySafe(_quad);
                if (_root != null) MeshKit.DestroySafe(_root);
                (_root, _quad, _r) = (null, null, null);
            }
        }

        /// <summary>An ink picture on the effects' clock. <see cref="run"/> moves it each frame and says whether it is still there.</summary>
        sealed class InkPictureFx : Fx
        {
            public readonly InkPicture picture = new();
            public Func<InkPicture, float, bool> run;
            float _made;                // seconds it was made for: a broken-off move cuts its life short and it runs through the rest faster
            public override void Tick(float u)
            {
                if (_made <= 0f) _made = life;
                if (run(picture, u * _made * 60f)) picture.Show();
                else { picture.Drop(); t = life; }
            }
            public override void Kill() => picture.Drop();
        }

        /// <summary>The dash of the reaper, or the frames in which he comes up out of the ink.</summary>
        internal sealed class ReaperVeil
        {
            /// <summary>He is still at it. False, and it closes on him.</summary>
            public bool on = true;
            /// <summary>The way he goes, 1 or -1.</summary>
            public float dir;
        }

        /// <summary>
        /// His dash: he dissolves at the edges into ink that streams off behind him, and when he stops it runs back in and closes on him.
        /// </summary>
        internal ReaperVeil ReaperDash(Fighter kage, float dir)
        {
            var veil = new ReaperVeil { dir = dir };
            float stopped = -1f, taken = -9f;
            Vector2 from = default;
            var fx = new InkPictureFx { life = 1.2f, maker = _maker };
            fx.run = (p, f) =>
            {
                if (kage == null || kage.Sprites == null) return false;
                if (veil.on && f > 50f) veil.on = false;
                if (!veil.on && stopped < 0f) stopped = f;
                float home = stopped < 0f ? 0f : Mathf.Clamp01((f - stopped) / 7f);
                if (home >= 1f) return false;
                if (f - taken >= 2.9f)
                {
                    if (!p.Take(kage, transform, kage.rig.baseOrder + 4, .68f)) return false;
                    (taken, from) = (f, kage.transform.position);
                }
                p.at = kage.Sprites.Stands;
                if (((Vector2)kage.transform.position - from).sqrMagnitude > 4f) p.at = kage.transform.position;
                p.facing = kage.Sprites.Facing;
                float open = Reap.OutCubic((f + 1f) / 6f) * (1f - Reap.InQuad(home));
                p.way = new Vector2(-veil.dir * .62f * open, 0f);
                p.eaten = .34f * open;
                (p.edgesAlone, p.eyes, p.scarf, p.line, p.rim) = (true, 0f, 0f, .008f, .9f);
                p.seed = Mathf.Floor(f / 3f) * 2.3f;
                return true;
            };
            _live.Add(fx);
            fx.Tick(0f);
            Reap.Draw(this, "ReaperDashTears", 40f, false, ink =>
            {
                if (stopped < 0f) return;
                float g = ink.f - stopped;
                if (g > 11f || kage == null) { ink.End(); return; }
                Reap.Tears(ink, ChestOf(kage), .62f, g, 8, 7, 11f, 1.1f, 40);
            });
            return veil;
        }

        /// <summary>He goes down into the pool under him: his picture in ink, sunk through the deck in seven frames.</summary>
        internal void ReaperSink(Fighter kage)
        {
            Vector2 at = kage.Sprites != null ? kage.Sprites.Stands : kage.Pos;
            float facing = kage.Sprites != null ? kage.Sprites.Facing : kage.facing;
            var fx = new InkPictureFx { life = 10f / 60f, maker = _maker };
            if (!fx.picture.Take(kage, transform, kage.rig.baseOrder + 4, 0f)) return;
            fx.run = (p, f) =>
            {
                (p.at, p.facing, p.floor) = (at + Vector2.down * (1.7f * Reap.InQuad((f - 1f) / 7f)), facing, at.y + .01f);
                return f < 9f;
            };
            _live.Add(fx);
            fx.Tick(0f);
        }

        /// <summary>He stands up out of the ink: it covers him whole and falls off him from the edges in.</summary>
        internal void ReaperRise(Fighter kage, float frames)
        {
            float taken = -9f;
            var fx = new InkPictureFx { life = (frames + 1f) / 60f, maker = _maker };
            fx.run = (p, f) =>
            {
                if (kage == null || kage.Sprites == null || f >= frames) return false;
                if (f - taken >= 1.9f)
                {
                    if (!p.Take(kage, transform, kage.rig.baseOrder + 4, 0f)) return false;
                    taken = f;
                }
                (p.at, p.facing) = (kage.Sprites.Stands, kage.Sprites.Facing);
                p.eaten = Reap.InQuad(f / frames) * .98f;
                return true;
            };
            _live.Add(fx);
            fx.Tick(0f);
        }

        // =====================================================================================
        //  THE POOL AND THE ASH
        // =====================================================================================
        /// <summary>Behind every fighter and over the deck (KageInk.Behind is 800).</summary>
        const int PoolOrder = 806;

        /// <summary>A pool of ink on the deck: it opens like an eye, lies <paramref name="life"/> seconds in all, and closes the same way.</summary>
        public void InkPool(Vector2 at, float halfWidth, float life) => Note(Reap.Pool(this, () => at, halfWidth, life));

        /// <summary>The same under something that moves: <paramref name="at"/> is read each frame.</summary>
        public void InkPool(Func<Vector2> at, float halfWidth, float life) => Note(Reap.Pool(this, at, halfWidth, life));

        static partial class Reap
        {
            public static Ink Pool(Vfx on, Func<Vector2> where, float W, float seconds)
            {
                float life = seconds * 60f, lid = Mathf.Min(11f, life * .4f);
                return Draw(on, "InkPool", life, false, ink =>
                {
                    float f = ink.f, open = OutBack((f + 1f) / lid) * (1f - InCubic((f - life + lid) / lid));
                    if (open <= .01f) return;
                    Vector2 at = where();
                    float wide = W * (.55f + .45f * Mathf.Min(1f, open)), high = W * .2f * open, lit = Mathf.Min(1f, open);
                    var rim = ink.On(PoolOrder - Order, 1.2f);
                    var body = ink.On(PoolOrder - Order + 1);
                    var edge = ink.On(PoolOrder - Order + 3, 1.7f);
                    Color violet = Reaper.WithA(.55f), black = Void.WithA(.98f), hot = Orchid.WithA(.95f);
                    for (int i = 0; i <= 40; i++)
                    {
                        float x = i / 20f - 1f, y = Mathf.Pow(Mathf.Max(0f, 1f - x * x), .8f), wave = 1f + .1f * Mathf.Sin(x * 9f + f * .22f) * (1f - Mathf.Abs(x));
                        rim.Add(at + new Vector2(x * wide * 1.1f, y * high * 1.1f * wave), at - new Vector2(-x * wide * 1.1f, y * high * .9f * wave), violet, violet);
                        body.Add(at + new Vector2(x * wide, y * high * wave), at - new Vector2(-x * wide, y * high * .82f * wave), black, black);
                        float w = (.0045f + .006f * (1f - Mathf.Abs(x))) * Mathf.Min(1f, W / .5f);
                        edge.Add(at + new Vector2(x * wide, y * high * wave + w), at + new Vector2(x * wide, y * high * wave - w), hot, hot);
                    }
                    // rings that run inwards
                    var ring = ink.On(PoolOrder - Order + 2, 1.2f);
                    for (int q = 0; q < 2; q++)
                    {
                        float u = Mathf.Repeat(f / 26f + q * .5f, 1f), k = .92f * (1f - u), fade = Hump(u) * .85f * lit;
                        ring.Break();
                        for (int i = 0; i <= 40; i++)
                        {
                            float a = i * 9f * Mathf.Deg2Rad, x = Mathf.Cos(a), y = Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 1f : .82f);
                            ring.Add(at + new Vector2(x * wide * k, y * high * k), at + new Vector2(x * wide * Mathf.Max(0f, k - .045f), y * high * Mathf.Max(0f, k - .07f)),
                                Reaper.WithA(fade * .8f), Orchid.WithA(fade * .35f));
                        }
                    }
                });
            }

            /// <summary>Ash: flat black scraps with a violet edge that let go from the top, turn over and fall in to the middle of the deck.</summary>
            public static void Flakes(Ink ink, Vector2 at, float W, float H, float f, int n, int seed, float life, int order)
            {
                if (f <= 0f || f >= life) return;
                for (int pass = 0; pass < 2; pass++)
                {
                    var scrap = ink.On(order + pass);
                    float grow = pass == 0 ? 1.3f : 1f;
                    for (int i = 0; i < n; i++)
                    {
                        float h = Rand(seed * 71 + i * 13), h2 = Rand(seed * 37 + i * 19 + 3), h3 = Rand(seed * 59 + i * 23 + 7), wait = (1f - h2) * .45f;
                        float u = Mathf.Clamp01((f / life - wait) / (1f - wait));
                        if (u <= 0f || u >= 1f) continue;
                        Vector2 p = at + new Vector2((h - .5f) * W * (1f - .55f * u) + .05f * Mathf.Sin(u * 9f + h * 6f), H * h2 * (1f - u * u * .9f) + .02f);
                        float s = (.016f + .024f * h3) * (1f - .6f * u) * grow;
                        Vector2 d = KMath.Dir(h * 360f + u * 340f * (h3 - .5f)), x = d * (s * 1.5f), y = Across(d) * (s * (.25f + .75f * Mathf.Abs(Mathf.Cos(u * 11f + h * 5f))));
                        Color c = pass == 0 ? Reaper.WithA(1f - u) : Void.WithA(1f - Smooth((u - .8f) / .2f));
                        scrap.Tri(p - x, p + y, p + x, c, c, c);
                        scrap.Tri(p - x, p + x, p - y, c, c, c);
                    }
                }
            }
        }
    }
}
