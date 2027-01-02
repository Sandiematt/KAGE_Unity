using UnityEngine;

namespace Kage
{
    public sealed partial class AbyssalEclipseScene
    {
        readonly (float x, float time, float power)[] _rings = new (float, float, float)[10];
        int _nextRing;

        internal void Ripple(float x, float strength) =>
            _rings[_nextRing++ % _rings.Length] = (x, Age, Mathf.Clamp01(strength));

        void TrackSteps(Fighter f, ref float lastX, ref bool wasAir)
        {
            float x = f.Pos.x;
            bool air = f.Pos.y > .15f;
            if (wasAir && !air)
            {
                Ripple(x, .85f);
                lastX = x;
            }
            else if (!air && Mathf.Abs(x - lastX) >= .48f)
            {
                Ripple(x, .58f);
                lastX = x;
            }
            wasAir = air;
        }

        // Black and violet mirror anchored at y = 0 (the exact deck) so the floor never drifts on camera moves.
        void Mirror()
        {
            var r = _sea;
            r.Begin();

            float w = _wide + .25f;
            float fire = 1f - _dim;

            // Deep glossy obsidian-violet mirror surface below y = 0.
            Band(r, -2.10f, -.46f, Abyss, MirrorMid);
            Band(r, -.46f, -.08f, MirrorMid, Indigo);
            Band(r, -.08f, 0f, Indigo, MirrorEdge);

            // Soft reflection of the bruised violet horizon just under the floor line.
            r.Break();
            r.Add(new Vector2(-w, -.060f), new Vector2(w, -.060f), Necrotic.WithA(0f), Necrotic.WithA(0f));
            r.Add(new Vector2(-w, 0f), new Vector2(w, 0f), Amethyst.WithA(.36f), Amethyst.WithA(.36f));

            // Reflected eclipse in the dark mirror directly beneath the sky eclipse.
            float rx = .40f, ry = .21f;
            Vector2 refCenter = new(0f, -.25f);
            r.AddSoftBlob(refCenter, rx * 1.26f, ry * 1.32f, Necrotic.WithA(.34f * (.22f + .78f * fire)), .42f, 24);
            if (fire > .03f)
            {
                // Soft reflected corona ring around the black oval in the liquid glass.
                Arc(r, refCenter, rx + .028f, .036f, 0f, Tau, 48, Amethyst.WithA(.42f * fire), ry / rx);
                Arc(r, refCenter, rx + .010f, .012f, 0f, Tau, 48, Orchid.WithA(.46f * fire), ry / rx);
            }
            Arc(r, refCenter, rx, rx, 0f, Tau, 48, Color.black.WithA(.78f), ry / rx);

            // Shimmering violet slivers of the eclipse corona broken across the mirror surface.
            const int slivers = 60;
            for (int i = 0; i < slivers; i++)
            {
                float u = H(i, 7f);
                float depth = .018f + u * .52f;
                float spread = .24f + .56f * Mathf.Sin(Mathf.Clamp01(u * 1.35f) * Mathf.PI);
                float sway = .034f * Mathf.Sin(Age * 1.25f + i * 1.7f);
                float x = (H(i, 19f) - .5f) * 2f * spread + sway;
                float halfLen = (.024f + .095f * H(i, 37f)) * (.42f + .58f * fire);
                float thick = (.0024f + .0045f * H(i, 43f)) * (1f - .42f * u);
                float a = (.54f * (1f - u * .80f)) * (.26f + .74f * fire);
                Color c = i % 4 == 0 ? Orchid.WithA(a * .92f) : i % 2 == 0 ? Amethyst.WithA(a) : Necrotic.WithA(a);
                Line(r, new Vector2(x - halfLen, -depth), new Vector2(x + halfLen, -depth), thick, c, .35f);
            }

            // Crisp reflected hairline arc of the eclipse rim when dimmed (Tenfold Eclipse).
            if (_dim > .05f)
                Arc(r, refCenter, rx + .005f, .005f, 0f, Tau, 48, Amethyst.WithA((.48f + .25f * _flare) * _dim), ry / rx);

            // Faint subtle wave shimmer along the far edge of the deck.
            for (int i = 0; i < 64; i++)
            {
                float x = -w + (2f * w * i) / 64f;
                float wave = Mathf.Sin(x * 9f + Age * 1.8f) * Mathf.Sin(x * 17f - Age * 2.9f);
                float h = .004f + .024f * H(i, 53f) * Mathf.Abs(wave);
                Line(r, new Vector2(x, -h), new Vector2(x, h * .55f), .0038f, Amethyst.WithA(.38f));
            }

            // CLEAR BRIGHT FLOOR LINE right at y = 0 so the player always reads the exact deck.
            r.Break();
            r.Add(new Vector2(-w, -.018f), new Vector2(w, -.018f), Amethyst.WithA(0f), Amethyst.WithA(0f));
            r.Add(new Vector2(-w, 0f), new Vector2(w, 0f), Amethyst.WithA(.60f), Amethyst.WithA(.60f));
            r.Add(new Vector2(-w, .012f), new Vector2(w, .012f), Amethyst.WithA(0f), Amethyst.WithA(0f));
            Line(r, new Vector2(-w, 0f), new Vector2(w, 0f), .0095f, Amethyst.WithA(.95f));
            Line(r, new Vector2(-w, 0f), new Vector2(w, 0f), .0045f, Orchid);

            r.End();
        }

        // Small ribbon redrawn every frame: fighter ripples and grounded reflections on the mirror deck.
        void Ripples()
        {
            TrackSteps(Kage, ref _left, ref _kageAir);
            TrackSteps(Foe, ref _right, ref _foeAir);

            var r = _ripples;
            r.Begin();

            // Subtle dark pools directly beneath both fighters on the mirror so they sit visibly on the floor.
            FighterPool(r, Kage);
            FighterPool(r, Foe);

            for (int k = 0; k < _rings.Length; k++)
            {
                var (wx, time, power) = _rings[k];
                float t = (Age - time) * .82f;
                if (power <= 0f || t < 0f || t >= 1f) continue;
                float sx = (wx - Root.position.x - View.center.x) / _scale;
                if (Mathf.Abs(sx) > _wide + .8f) continue;
                var p = new Vector2(sx, -.012f);
                float fade = (1f - t) * (1f - t) * power;
                for (int i = 0; i < 3; i++)
                {
                    float radius = (Mathf.Sqrt(t) * (1.05f + .95f * power) - .24f * i) / _scale;
                    if (radius <= .005f) continue;
                    Color c = i == 0 ? Orchid.WithA(fade * .85f) : Amethyst.WithA(fade * (.72f - .16f * i));
                    Arc(r, p, radius, .012f - .002f * i, 0f, Tau, 36, c, .11f);
                }
            }
            r.End();
        }

        void FighterPool(Ribbon r, Fighter f)
        {
            if (f == null) return;
            float sx = (f.Pos.x - Root.position.x - View.center.x) / _scale;
            if (Mathf.Abs(sx) > _wide + .5f) return;
            float height = Mathf.Max(0f, f.Pos.y);
            float scale = Mathf.Clamp01(1f - height * .28f);
            if (scale <= .05f) return;
            float rx = (.42f / _scale) * scale;
            float ry = rx * .16f;
            r.AddSoftBlob(new Vector2(sx, -.014f), rx, ry, Abyss.WithA(.55f * scale), .4f, 14);
            Arc(r, new Vector2(sx, -.010f), rx * 1.05f, .0036f, 0f, Tau, 24, Amethyst.WithA(.42f * scale), .14f);
        }

        // Plain purple Hollow Point stage breaking like glass radially from under Rem outward (~40 frames).
        static readonly Color StageTop = ActLook.HollowPoint.SkyTop;
        static readonly Color StageLow = ActLook.HollowPoint.SkyMid;
        static readonly Color StageFloor = ActLook.HollowPoint.Ground;
        static readonly Color StageFloorTop = KMath.Hex("#695282");
        const int Rays = 16;

        static Vector2 ShardCorner(int i, int j)
        {
            if (j == 0) return default;
            int n = i % Rays;
            float a = (n + .42f * H(n, 7f) + .22f * H(n + j * Rays, 11f)) * Tau / Rays;
            return Dir(a) * (.115f * j * j + .11f * H(n + j * Rays, 47f));
        }

        void Shatter(float t)
        {
            var r = _break;
            r.Begin();

            // Originates from under Rem and breaks outward across the plain purple stage.
            Vector2 p = Sees(Foe.Pos + Vector2.up * .32f);
            float crackWave = Mathf.Clamp01(t / .16f);

            for (int i = 0; i < Rays; i++)
                for (int j = 0; j < 6; j++)
                {
                    var a = ShardCorner(i, j);
                    var b = ShardCorner(i + 1, j);
                    var c = ShardCorner(i, j + 1);
                    var d = ShardCorner(i + 1, j + 1);
                    var centre = (a + b + c + d) * .25f;
                    float seed = H(i + j * Rays, 13f);
                    // Radial break outward from under Rem, completing cleanly by ~40-44 frames (~0.70 s).
                    float delay = .09f + .034f * j + .055f * seed;
                    float u = Mathf.Clamp01((t - delay) / .42f);
                    if (u >= 1f) continue;

                    float tilt = (seed - .5f) * 5.2f * u;
                    float thin = Mathf.Cos(u * (2.2f + seed * 4.8f));
                    var xAxis = Dir(tilt);
                    var yAxis = Side(xAxis) * thin;
                    var at = p + centre + (centre * .55f + new Vector2(seed - .5f, .28f)) * u + Vector2.down * (u * u * 4.2f);
                    Vector2 Tip(Vector2 v) => at + (xAxis * (v.x - centre.x) + yAxis * (v.y - centre.y)) * (1f - u * .62f);

                    Color Pane(Vector2 v)
                    {
                        float vy = v.y + p.y;
                        Color col = vy < _ground
                            ? Color.Lerp(StageFloor, StageFloorTop, Mathf.Clamp01((vy - (_ground - .6f)) / .6f))
                            : Color.Lerp(StageLow, StageTop, Mathf.Clamp01((vy - _ground) / 1.4f));
                        float alpha = Mathf.Clamp01((t - .03f) * 20f) * (1f - u);
                        return col.WithA(alpha);
                    }

                    r.Break();
                    r.Add(Tip(a), Tip(b), Pane(a), Pane(b));
                    r.Add(Tip(c), Tip(d), Pane(c), Pane(d));

                    float edgeVis = Mathf.Clamp01(crackWave * 6.5f - j) * (1f - u);
                    if (edgeVis <= .01f) continue;
                    Color edge = Color.Lerp(Abyss, Orchid, Mathf.Clamp01(u * 4.5f + .35f)).WithA(edgeVis);
                    Line(r, Tip(a), Tip(c), .0085f, edge, .4f);
                    Line(r, Tip(a), Tip(b), .0050f, edge);
                }

            // Brief dark abyssal breach expanding from under Rem as the glass gives way.
            if (t < .32f)
            {
                float radius = .01f + .76f * crackWave * crackWave;
                float a = Mathf.Clamp01((.32f - t) / .14f);
                Arc(r, p, radius, radius, 0f, Tau, 64, Abyss.WithA(a * .92f));
                Arc(r, p, radius + .009f, .010f, 0f, Tau, 64, Amethyst.WithA(a));
                Arc(r, p, radius + .003f, .0035f, 0f, Tau, 64, Orchid.WithA(a * .85f));
            }
            r.End();
        }
    }
}
