using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    // Two reusable silhouettes in local metres. Blossoms are part of the same mesh as
    // the wood, so even the far grove needs no animation, particle system or flower objects.
    static class SpringCherry
    {
        static readonly Color Bark = KMath.Hex("#552037"), Rim = KMath.Hex("#994056");
        static readonly Mesh[] Trees = new Mesh[2];

        public static void Plant(BackdropCanvas c, BackdropLayer layer, float x, float y,
            float scale, int variant, bool mirror, int order)
        {
            if (Trees[variant] == null) Trees[variant] = Draw(variant);
            var tree = MeshKit.MakeRenderer("FloweringCherry", c.Layer(layer), Trees[variant],
                MeshKit.Alpha, BackdropCanvas.OrderOf(layer) + order).transform;
            tree.localPosition = new Vector3(x, y);
            tree.localScale = new Vector3(mirror ? -scale : scale, scale, 1f);
        }

        static Mesh Draw(int variant)
        {
            var shapes = new List<(Vector2[], Color)>();
            var rng = new System.Random(431 + variant);
            float R() => (float)rng.NextDouble();
            var deep = KMath.Hex(variant == 0 ? "#b63464" : "#ce5071");
            var pink = KMath.Hex(variant == 0 ? "#ea5484" : "#ff89a3");
            var light = KMath.Hex(variant == 0 ? "#ff9bb5" : "#ffbed0");
            var cream = KMath.Hex("#ffe1dc");
            Vector2 Point(float x, float y) => new(x + variant * (0.27f * Mathf.Sin(1.7f * y) - 0.09f * y), y);

            // Use the same bend for each fork and its blossom clusters.
            void Bough(params (float x, float y, float w)[] joints)
            {
                for (int i = 1; i < joints.Length; i++)
                {
                    var (ax, ay, aw) = joints[i - 1];
                    var (bx, by, bw) = joints[i];
                    Vector2 a = Point(ax, ay), b = Point(bx, by);
                    Vector2 n = Vector2.Perpendicular((b - a).normalized);
                    Vector2 foot = ay == 0 ? Vector2.left : n;
                    shapes.Add((new[] { a - foot * aw, a + foot * aw, b + n * bw, b - n * bw }, Bark));
                    shapes.Add((Ellipse(b, bw, bw, 9), Bark));
                    if (aw > 0.045f && ay > 0)
                        shapes.Add((new[] { a + n * aw, a + n * aw * 0.7f, b + n * bw }, Rim));
                }
            }
            Bough((0,0,.34f), (.12f,.26f,.18f), (.06f,.69f,.14f), (.25f,1.26f,.125f),
                (.16f,1.64f,.103f), (.35f,2.01f,.08f), (.32f,2.38f,.062f), (.61f,2.93f,.026f), (.58f,3.33f,.008f));
            Bough((.09f,.38f,.12f), (-.24f,.09f,.048f), (-.63f,0,.006f));
            Bough((.2f,1.37f,.09f), (-.22f,1.81f,.063f), (-.94f,2.02f,.041f), (-1.36f,2.31f,.02f), (-2.02f,2.29f,.004f));
            Bough((-.76f,1.96f,.035f), (-1.05f,2.48f,.023f), (-1.43f,2.81f,.008f));
            Bough((.33f,2.25f,.06f), (-.24f,2.61f,.039f), (-.58f,3.19f,.009f));
            Bough((-.24f,2.61f,.026f), (-.64f,2.64f,.018f), (-.91f,2.89f,.004f));
            Bough((.23f,1.73f,.07f), (.76f,1.91f,.05f), (1.06f,2.28f,.032f), (1.63f,2.45f,.008f));
            Bough((.45f,2.62f,.044f), (.99f,2.75f,.026f), (1.35f,3.12f,.006f));
            Bough((.79f,1.96f,.028f), (1.29f,1.93f,.017f), (1.55f,2.04f,.005f));
            Bough((-.2f,1.82f,.033f),(-.28f,2.24f,.021f),(-.57f,2.58f,.006f));
            Bough((-.28f,2.24f,.018f),(-.16f,2.47f,.009f),(-.2f,2.68f,.004f));
            Bough((-.95f,2.02f,.024f),(-1.41f,1.99f,.013f),(-1.61f,2.12f,.004f));
            Bough((.12f,.78f,.051f),(.48f,1.14f,.028f),(.58f,1.46f,.013f),(.88f,1.6f,.004f));
            Bough((.48f,1.14f,.016f),(.89f,1.24f,.01f),(1.1f,1.43f,.005f));
            Bough((.86f,2.05f,.02f),(.81f,2.31f,.016f),(.56f,2.64f,.004f));

            void Cluster(float x, float y, float size)
            {
                Vector2 p = Point(x, y);
                // Scalloped edges, dark undersides and a broken band of sunlit flowers.
                for (int i = 0; i < 32; i++)
                {
                    float a = i * 2.4f, d = Mathf.Sqrt(R());
                    var offset = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * .56f);
                    float r = size * (.19f + .22f * R());
                    var at = p + size * offset;
                    shapes.Add((Ellipse(at, r, r * .86f, 9), i < 15 || offset.y < -.25f ? deep : pink));
                }
                for (int i = 0; i < 47; i++)
                {
                    float a = R() * Mathf.PI * 2, d = Mathf.Sqrt(R());
                    float dy = Mathf.Sin(a) * d;
                    var at = p + size * new Vector2(Mathf.Cos(a) * d * 1.17f, dy * .68f + .05f);
                    float r = size * (.045f + .115f * R());
                    float sun = R() + dy * .48f;
                    Color col = sun > .98f ? cream : sun > .54f ? light : sun > .05f ? pink : deep;
                    if (i % 4 != 0) shapes.Add((Ellipse(at, r, r * .89f, 7), col));
                    else
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            float angle = a + k * Mathf.PI * .4f;
                            var tip = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r * .66f;
                            shapes.Add((Ellipse(tip, r * .54f, r * .54f, 6), col));
                        }
                        shapes.Add((Ellipse(at, r * .24f, r * .24f, 6), deep));
                    }
                }
            }
            Cluster(-1.91f,2.28f,.37f); Cluster(-1.44f,2.44f,.42f);
            Cluster(-1.34f,2.87f,.48f); Cluster(-.92f,2.62f,.31f);
            Cluster(-.76f,3.16f,.55f); Cluster(-.25f,2.93f,.4f);
            Cluster(1.55f,2.03f,.29f); Cluster(1.49f,2.51f,.46f);
            Cluster(1.24f,2.97f,.54f); Cluster(.82f,2.68f,.33f);
            Cluster(.52f,3.32f,.62f); Cluster(.02f,3.42f,.47f);
            Cluster(.87f,1.62f,.14f); Cluster(1.1f,1.46f,.086f);
            Cluster(-1.54f,2.05f,.12f); Cluster(-.25f,2.53f,.14f);
            // Low clumps at the roots break up the straight line of the paving.
            for (int i = 0; i < 95; i++)
            {
                float x = 1.84f*R() - .92f;
                float h = (.36f - .31f*Mathf.Abs(x)) * (.2f + .8f*R());
                float u = x + (R()-.5f)*.23f;
                var blade = new Vector2[] { new(x-.024f,0), new(x+.023f,0), new(u,h) };
                shapes.Add((blade, i%3==0 ? Rim : Bark));
                if (i%6==0) shapes.Add((Ellipse(new(u,h),.024f,.022f,6), i%12==0 ? cream : pink));
            }
            return MeshKit.PolyMultiShared(shapes, Vector2.zero, "Spring cherry");
        }
    }
}
