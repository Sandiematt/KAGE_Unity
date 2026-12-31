using UnityEngine;

namespace Kage
{
    public sealed partial class TetsuganFx
    {
        static readonly Color Coal = KMath.Hex("#110e16"), Broken = KMath.Hex("#514554"),
            Ridge = KMath.Hex("#ac928b"), Fissure = KMath.Hex("#f13c27");

        // Unequal faces of flint meeting on a diagonal. Only the split and the chipped
        // upper rim catch light. The silhouette stays broad right to the end.
        static void Facet(Ribbon r, Vector2 center, Vector2 along, Vector2 across, float heat)
        {
            Vector2 a = center - along + across * .32f;
            Vector2 b = center - along * .28f + across;
            Vector2 c = center + along + across * .57f;
            Vector2 d = center + along * .69f - across * .88f;
            Vector2 e = center - along * .44f - across * .68f;
            r.AddTriangle(a, b, e, Coal, Broken, Coal);
            r.AddTriangle(b, c, e, Broken, Coal, Coal);
            r.AddTriangle(c, d, e, Coal, Coal, Coal);
            r.AddTriangle(a, b, b - across * .24f, Broken, Ridge, Ridge);
            Vector2 bend = center + along * .15f - across * .15f;
            var red = Color.Lerp(Broken, Fissure, heat);
            r.AddTriangle(b, bend, bend + along * .24f, red, red, red);
            r.AddTriangle(bend + along * .24f, bend, d, red, red, red);
        }

        void Set(Ribbon r, Vector2 grip, Vector2 cap, int frame)
        {
            Vector2 d = Axis(cap - grip), n = Across(d);
            float beat = .5f + .5f * Mathf.Cos(frame * .57f);
            // Two jaws close across the last band, exposing the hot seam between them.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 lip = cap + s * n * (.15f + .04f * beat);
                Facet(r, lip - .09f * d, .157f * d, s * n * .099f, 1f);
                Strip(r, lip - .22f * d, lip + .03f * d, .022f, .011f, Fissure);
            }
            Vector2 mid = Vector2.Lerp(grip, cap, .59f);
            Strip(r, mid, mid + d * .095f + n * .067f, .011f, .024f, Fissure);
            Strip(r, mid + d * .095f + n * .067f, cap, .024f, .008f, Look.col);
        }

        void Wake(Ribbon r, int from, float scale, bool driving)
        {
            Vector2 last = path[0].tip;
            // The flat end is still legible on a head-on strike where successive
            // projections of the cap coincide. A short split follows the moving band.
            Vector2 barrel = Axis(last - path[0].grip);
            if ((last.x - Kage.Pos.x) * Facing > .28f)
                Facet(r, last - barrel * .08f, barrel * (.083f * scale), Across(barrel) * (.18f * scale), .96f);
            for (int i = 1; i < count && i <= 5 && path[i].frame >= from; i++)
            {
                var p = path[i];
                Vector2 travel = last - p.tip;
                if (travel.sqrMagnitude < .004f) continue;
                Vector2 d = Axis(p.tip - p.grip), n = Across(d);
                float k = scale * (1f - i * .147f);
                // Separate broken faces follow the sampled barrel, never bridging a fast
                // swing with a solid curve. Keep them off the mask on the return.
                Vector2 at = Vector2.Lerp(p.grip, p.tip, driving ? .94f : .79f);
                if ((at.x - Kage.Pos.x) * Facing > .25f || at.y < Kage.Pos.y + 1.12f)
                {
                    Facet(r, at, d * (.245f * k), n * (.183f * k), 1f - i * .16f);
                    if (!driving)
                        Facet(r, at - d * (.32f * k) + n * (.078f * k), d * (.106f * k), -n * (.113f * k), .48f);
                }
                last = p.tip;
            }
        }

        void Break(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            float floor = Kage.Floor;
            Beat("Tetsugan fracture", 8, (r, u) =>
            {
                float t = Out(u);
                for (int i = 0; i < 7; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f;
                    float along = i * .109f - .13f;
                    Vector2 away = d * along + n * (s * (.12f + .054f * (i % 3)));
                    Vector2 p = at + size * (.32f + .94f * t) * away - Vector2.up * (.22f * u * u);
                    float h = size * (.148f - .011f * i) * (1f - u * u);
                    p.y = Mathf.Max(floor + h, p.y);
                    Vector2 axis = Axis(d + n * (s * (.14f + t * (i % 3))));
                    Facet(r, p, axis * (1.31f * h), Across(axis) * (s * h), 1f - u);
                }
            });
        }

        void Dust(Vector2 at, float dir, float size)
        {
            Beat("Tetsugan grit", 8, (r, u) =>
            {
                float t = Out(u);
                for (int i = 0; i < 5; i++)
                {
                    float h = size * (1f - u * u) * (.062f + .041f * (i % 2));
                    Vector2 p = at + new Vector2(dir * size * (.12f + .165f * i) * t, h * .66f);
                    r.AddSoftBlob(p, size * (.096f + .146f * t), h, new Color(.29f, .22f, .24f, .68f * (1f - u)));
                    Facet(r, p + Vector2.up * h, Vector2.right * (.48f * h), Vector2.up * (.29f * h), 0f);
                }
            });
        }
    }
}
