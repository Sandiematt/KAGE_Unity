using UnityEngine;

namespace Kage
{
    /// <summary>Sun disc in a fork of swept gold feathers. All facets share the polearm's grip axis.</summary>
    static class NichirinVisual
    {
        public const float Tip = SpearMoves.BladeLength + 0.08f;

        public static void Attach(FighterRig rig) =>
            Draw((name, pts, color, role, sub, rim, glow) => rig.AddFamilyPart(name, pts, color, role, sub, rim, glow));

        /// <summary>The glaive part by part in its axis frame: onto a rig's Sword bone, or into a planted prop (<see cref="FinisherProp"/>).</summary>
        public static void Draw(WeaponPart add)
        {
            var bronze = KMath.Hex("#95401a");
            var amber = KMath.Hex("#e48a1e");
            var gold = KMath.Hex("#ffca42");
            var light = KMath.Hex("#fff5b3");
            var ink = KMath.Hex("#311921");

            void Facet(string name, Color c, int order, params Vector2[] points) =>
                add("Nichirin_" + name, points, c, PartRole.Metal, order, order == 0);
            void Band(float x0, float x1, float half, Color c, int order) =>
                Facet("Band", c, order, new(x0,-half), new(x1,-half), new(x1,half), new(x0,half));
            void Disc(float r, Color c, int order)
            {
                var points = new Vector2[24];
                for (int i = 0; i < points.Length; i++) points[i] = new Vector2(0.97f, 0) + KMath.Dir(15 * i) * r;
                Facet("Sun", c, order, points);
            }

            Band(-0.78f, 1f, 0.019f, bronze, 0);
            Band(-0.78f, 1f, 0.014f, gold, 1);
            Facet("Gleam", light, 2, new(-0.73f,0.012f), new(0.94f,0.004f), new(0.94f,0.014f));
            foreach (float x in new[] { -0.72f, -0.52f, -0.13f, 0.14f, 0.55f, 0.79f })
            {
                Band(x - 0.031f, x + 0.031f, 0.023f, ink, 3);
                Band(x - 0.009f, x + 0.009f, 0.026f, gold, 4);
            }
            Facet("Tail", amber, 0, new(-0.92f,0), new(-0.8f,-0.045f), new(-0.74f,0), new(-0.8f,0.045f));
            Facet("TailLit", light, 1, new(-0.92f,0), new(-0.75f,0), new(-0.8f,0.045f));

            Facet("Blade_Flame", amber, 0, new(0.93f,0), new(1.05f,-0.069f), new(1.22f,-0.094f),
                new(1.38f,-0.077f), new(Tip,0), new(1.35f,0.012f), new(1.16f,0.071f), new(1.07f,0.054f));
            Facet("Blade_Face", gold, 1, new(0.99f,0), new(1.25f,-0.04f), new(Tip,0),
                new(1.35f,0.012f), new(1.16f,0.071f));
            Facet("Blade_Edge", light, 2, new(1.05f,-0.069f), new(1.22f,-0.094f), new(1.38f,-0.077f),
                new(Tip,0), new(1.36f,-0.045f), new(1.22f,-0.063f));
            Facet("Blade_Inlay", bronze, 2, new(1.02f,0), new(1.16f,-0.024f), new(1.39f,-0.01f), new(1.15f,0.013f));
            for (int s = -1; s <= 1; s += 2)
            {
                Facet("Wing", gold, 0, new(0.81f,0), new(0.92f,s*0.084f), new(1.16f,s*0.157f),
                    new(1.045f,s*0.069f), new(0.99f,0));
                Facet("Feather", light, 1, new(0.9f,s*0.068f), new(1.16f,s*0.157f), new(1.01f,s*0.077f));
                Facet("Ray", amber, 0, new(0.96f,s*0.03f), new(0.75f,s*0.097f), new(0.895f,0));
            }
            Disc(0.092f, bronze, 2);
            Disc(0.081f, gold, 3);
            Disc(0.064f, ink, 4);
            Disc(0.043f, amber, 5);
            Facet("Star", light, 6, new(0.89f,0), new(0.953f,-0.016f), new(0.97f,-0.071f),
                new(0.987f,-0.016f), new(1.05f,0), new(0.987f,0.016f), new(0.97f,0.071f), new(0.953f,0.016f));
        }
    }
}
