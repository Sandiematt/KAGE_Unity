using System;
using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;
using Faces = System.Collections.Generic.List<(UnityEngine.Vector2[], UnityEngine.Color)>;

namespace Kage
{
    /// <summary>Rolling: the keg on its side with its fuse alight, seen from its end.</summary>
    public enum ArenaPropState { Whole, Broken, Burning, Rolling }

    /// <summary>Pictures only. The pickup, carrier or projectile owns the returned transform and decides when to change it.</summary>
    public static class ArenaPropArt
    {
        static readonly Color Ink = KMath.Hex("#282333"), Gold = KMath.Hex("#E8C766"),
            Cedar = KMath.Hex("#AC633D"), Pine = KMath.Hex("#DE9950"), Iron = KMath.Hex("#514B59"),
            Paper = KMath.Hex("#FFE9A0"), Vermilion = KMath.Hex("#B7472A"), Lacquer = KMath.Hex("#712E30"),
            Glaze = KMath.Hex("#517678"), Light = KMath.Hex("#A3C5AE");
        static readonly Dictionary<(string, ArenaPropState), Mesh> Pictures = new();

        /// <summary>
        /// "crate", "lantern", "jar" or "keg". Burning is the keg with its fuse alight.
        /// Local origin at the picture's centre, size in metres including its ink. Stand it at floor + size.y / 2.
        /// </summary>
        public static (Transform root, Vector2 size) Build(string kind, ArenaPropState state, Transform parent = null)
        {
            if (state is ArenaPropState.Burning or ArenaPropState.Rolling && kind != "keg")
                throw new ArgumentException("Only the powder keg has a fuse.", nameof(state));
            if (!Pictures.TryGetValue((kind, state), out var mesh) || mesh == null)
            {
                var p = new Faces();
                bool broken = state == ArenaPropState.Broken;
                switch (kind)
                {
                    case "crate": Crate(p, broken); break;
                    case "lantern": Lantern(p, broken); break;
                    case "jar": Jar(p, broken); break;
                    case "keg" when state == ArenaPropState.Rolling: KegEnd(p); break;
                    case "keg": Keg(p, broken, state == ArenaPropState.Burning); break;
                    default: throw new ArgumentException("Unknown arena prop: " + kind, nameof(kind));
                }
                var art = SceneryInk.Draw(p, .018f);
                Vector2 lo = art[0].Item1[0], hi = lo;
                foreach (var (points, _) in art)
                    foreach (var v in points) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                mesh = MeshKit.PolyMultiShared(art, (lo + hi) * .5f, kind + " " + state);
                Pictures[(kind, state)] = mesh;
            }
            var body = MeshKit.MakeRenderer(mesh.name, parent, mesh, MeshKit.Alpha, -500);
            return (body.transform, mesh.bounds.size);
        }

        static void Crate(Faces p, bool broken)
        {
            if (broken)
            {
                p.Add((new Vector2[] { new(-.31f, 0), new(-.32f, .31f), new(-.19f, .14f), new(-.13f, .25f),
                    new(-.06f, .07f), new(.06f, .2f), new(.14f, .04f), new(.29f, .13f), new(.28f, 0) }, Cedar));
                p.Add((Line(new(-.39f, .035f), new(.12f, .11f), .065f), Pine));
                p.Add((Line(new(.13f, .24f), new(.4f, .03f), .07f), Pine));
                p.Add((Ellipse(new(-.29f, .05f), .019f, .019f, 6), Ink));
                return;
            }
            p.Add((Rect(-.31f, 0, .31f, .56f), Cedar));
            for (int i = -1; i <= 1; i++)
                p.Add((Rect(i * .13f - .01f, .06f, i * .13f + .01f, .5f), Ink));
            p.Add((Line(new(-.25f, .49f), new(.25f, .07f), .08f), Pine));
            p.Add((Line(new(-.25f, .07f), new(.25f, .49f), .08f), Pine));
            foreach (float x in new[] { -.27f, .27f }) p.Add((Rect(x - .04f, 0, x + .04f, .56f), Pine));
            foreach (float y in new[] { .04f, .52f })
            {
                p.Add((Rect(-.32f, y - .04f, .32f, y + .04f), Pine));
                foreach (float x in new[] { -.27f, .27f }) p.Add((Ellipse(new(x, y), .022f, .022f, 6), Ink));
            }
            p.Add((Rect(-.31f, .53f, .31f, .56f), Gold));
        }

        static void Lantern(Faces p, bool broken)
        {
            if (broken)
            {
                p.Add((new Vector2[] { new(-.14f, .02f), new(-.2f, .17f), new(-.04f, .09f), new(.02f, .18f),
                    new(.06f, .08f), new(.18f, .2f), new(.14f, .02f) }, Vermilion));
                p.Add((Line(new(-.24f, .19f), new(.17f, .05f), .024f), Ink));
                p.Add((Line(new(.12f, .06f), new(.34f, .025f), .046f), Iron));
            }
            else
            {
                p.Add((Ellipse(new(0, .26f), .215f, .25f), Vermilion));
                p.Add((Ellipse(new(-.025f, .26f), .15f, .214f), Gold));
                p.Add((Ellipse(new(-.035f, .27f), .084f, .175f), Paper));
                for (int i = -2; i <= 2; i++)
                {
                    float y = .26f + i * .076f, w = .213f - i * i * .011f;
                    p.Add((Rect(-w, y - .009f, w, y + .009f), Lacquer));
                }
                p.Add((Line(new(-.09f, .5f), new(0, .61f), .026f), Ink));
                p.Add((Line(new(.09f, .5f), new(0, .61f), .026f), Ink));
                p.Add((Rect(-.14f, .46f, .14f, .52f), Ink));
                p.Add((Rect(-.125f, .49f, .125f, .51f), Gold));
            }
            p.Add((Rect(-.14f, 0, .14f, .057f), Ink));
        }

        static void Jar(Faces p, bool broken)
        {
            if (broken)
            {
                p.Add((new Vector2[] { new(-.15f, 0), new(-.24f, .22f), new(-.09f, .12f), new(-.015f, .25f),
                    new(.04f, .07f), new(.19f, .14f), new(.14f, 0) }, Glaze));
                p.Add((new Vector2[] { new(.2f, .01f), new(.31f, .18f), new(.38f, .07f) }, Light));
                p.Add((Line(new(-.38f, .03f), new(-.19f, .11f), .058f), Ink));
                p.Add((Line(new(-.37f, .045f), new(-.2f, .116f), .024f), Gold));
                return;
            }
            p.Add((new Vector2[] { new(-.13f, 0), new(-.23f, .15f), new(-.25f, .29f), new(-.21f, .39f),
                new(-.1f, .46f), new(-.1f, .52f), new(.1f, .52f), new(.1f, .46f), new(.21f, .39f),
                new(.25f, .29f), new(.23f, .15f), new(.13f, 0) }, Glaze));
            p.Add((new Vector2[] { new(-.21f, .28f), new(-.175f, .38f), new(-.06f, .42f), new(-.14f, .32f), new(-.17f, .18f) }, Light));
            p.Add((Rect(-.238f, .29f, .238f, .323f), Gold));
            p.Add((Rect(-.23f, .248f, .23f, .27f), Ink));
            p.Add((Rect(-.14f, .49f, .14f, .55f), Ink));
            p.Add((Rect(-.12f, .515f, .12f, .54f), Gold));
        }

        static void Keg(Faces p, bool broken, bool burning)
        {
            if (broken)
            {
                p.Add((new Vector2[] { new(-.2f, 0), new(-.3f, .22f), new(-.14f, .12f), new(-.1f, .22f),
                    new(.02f, .055f), new(.14f, .13f), new(.22f, 0) }, Lacquer));
                p.Add((Line(new(.17f, .27f), new(.35f, .025f), .082f), Vermilion));
                p.Add((Line(new(-.34f, .03f), new(-.07f, .12f), .065f), Iron));
                p.Add((Line(new(.06f, .06f), new(.39f, .034f), .065f), Ink));
                return;
            }
            p.Add((new Vector2[] { new(-.205f, 0), new(-.26f, .22f), new(-.26f, .36f), new(-.205f, .58f),
                new(.205f, .58f), new(.26f, .36f), new(.26f, .22f), new(.205f, 0) }, Lacquer));
            p.Add((Rect(-.17f, .02f, .09f, .56f), Vermilion));
            p.Add((Rect(-.12f, .02f, -.09f, .56f), Cedar));
            foreach (float y in new[] { .09f, .49f })
            {
                p.Add((Rect(-.252f, y - .04f, .252f, y + .04f), Ink));
                p.Add((Rect(-.24f, y, .24f, y + .024f), Gold));
            }
            // A flame painted on the staves, and a real wick curling out of the bung.
            p.Add((new Vector2[] { new(0, .18f), new(-.092f, .23f), new(-.08f, .34f), new(-.04f, .29f),
                new(.015f, .41f), new(.09f, .28f), new(.072f, .21f) }, Paper));
            p.Add((Rect(-.065f, .56f, .065f, .615f), Ink));
            p.Add((Line(new(0, .59f), new(.045f, .708f), .037f), Ink));
            p.Add((Line(new(.036f, .7f), new(.135f, .654f), .037f), Ink));
            if (!burning) return;
            p.Add((Ellipse(new(.14f, .66f), .063f, .061f, 8), Vermilion));
            p.Add((Ellipse(new(.14f, .66f), .037f, .035f, 8), Paper));
            p.Add((Line(new(.19f, .685f), new(.25f, .715f), .02f), Vermilion));
            p.Add((Line(new(.19f, .635f), new(.24f, .615f), .022f), Gold));
        }

        /// <summary>Its lid, and the wick burning beside the middle of it, so that it is seen to turn. The same all round: it stands on its rim however it lies.</summary>
        static void KegEnd(Faces p)
        {
            p.Add((Ellipse(Vector2.zero, .252f, .252f, 20), Ink));
            p.Add((Ellipse(Vector2.zero, .236f, .236f, 20), Gold));
            p.Add((Ellipse(Vector2.zero, .208f, .208f, 20), Lacquer));
            p.Add((Rect(-.185f, -.06f, .185f, .05f), Vermilion));
            p.Add((Rect(-.198f, -.066f, .198f, -.052f), Ink));
            p.Add((Rect(-.198f, .046f, .198f, .06f), Ink));
            p.Add((Line(new(.01f, .02f), new(.075f, .09f), .034f), Ink));
            p.Add((Ellipse(new(.09f, .105f), .056f, .055f, 8), Vermilion));
            p.Add((Ellipse(new(.09f, .105f), .032f, .031f, 8), Paper));
        }
    }
}
