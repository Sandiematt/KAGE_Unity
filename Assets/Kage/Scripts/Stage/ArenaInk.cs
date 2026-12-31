using UnityEngine;
using Kage.Rules;
using static Kage.Silhouettes;
using Faces = System.Collections.Generic.List<(UnityEngine.Vector2[], UnityEngine.Color)>;

namespace Kage
{
    /// <summary>The playable pieces of one encounter, back to front in one mesh. All coordinates are metres on the road.</summary>
    static class ArenaInk
    {
        static readonly Color Ink = KMath.Hex("#282333"), Gold = KMath.Hex("#E8C766"),
            Wood = KMath.Hex("#915638"), Grain = KMath.Hex("#CF9252"), Rope = KMath.Hex("#BC9460"),
            Iron = KMath.Hex("#514B59"), Steel = KMath.Hex("#A59C92"), Stone = KMath.Hex("#81756F"),
            Brace = KMath.Hex("#A68153"), Suspension = KMath.Hex("#84715B");

        /// <summary>Returns the picture of each deck by itself, so that one that breaks can go (SAN-339).</summary>
        public static GameObject[] Draw(Transform parent, StretchArena arena)
        {
            var faces = new Faces();
            var marks = new Faces();
            var decks = new GameObject[arena.Ledges.Length];
            foreach (var l in arena.Ledges)
            {
                float a = (float)l.From, b = (float)l.To, y = (float)l.Top;
                if (l.Look == "scaffold") Scaffold(faces, a, b, y);
                if (l.Look == "hanging")
                {
                    // Light, unmarked suspension chains disappear above the view. Only marked chains take a climber.
                    Chain(faces, a + .19f, y, y + 12f, false);
                    Chain(faces, b - .19f, y, y + 12f, false);
                }
            }
            foreach (var c in arena.Climbs)
            {
                float x = (float)c.X, foot = (float)c.Foot, y = (float)c.Onto.Top;
                float hook = Mathf.Clamp(x, (float)c.Onto.From + .12f, (float)c.Onto.To - .12f);
                faces.Add((Rect(Mathf.Min(hook, x) - .07f, y - .2f, Mathf.Max(hook, x) + .07f, y - .08f), Iron));
                if (c.Look == "studs") Studs(faces, x, foot, y);
                else Chain(faces, x, foot, y, true);

                int count = Mathf.Max(1, Mathf.RoundToInt((y - foot) / 1.55f));
                for (int i = 0; i < count; i++)
                    ClimbMark(marks, x, Mathf.Lerp(foot, y, (i + .5f) / count));
            }
            Picture("Frames", faces, marks, -941);
            for (int n = 0; n < decks.Length; n++)
            {
                var l = arena.Ledges[n];
                (faces, marks) = (new Faces(), new Faces());
                float a = (float)l.From, b = (float)l.To, y = (float)l.Top;
                if (l.Look == "stone") Masonry(faces, a, b, y);
                else Plank(faces, a, b, y, l.Look == "hanging");

                // A continuous lip at the true collision height, with a drop stamp on each length of deck.
                marks.Add((Rect(a, y - .07f, b, y), Ink));
                marks.Add((Rect(a + .02f, y - .052f, b - .02f, y - .012f), Gold));
                int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2.25f));
                for (int i = 0; i < count; i++) DropMark(marks, Mathf.Lerp(a, b, (i + .5f) / count), y);
                decks[n] = Picture("Deck " + l.Id, faces, marks, -940);
            }
            return decks;

            GameObject Picture(string name, Faces drawn, Faces over, int order)
            {
                if (drawn.Count == 0 && over.Count == 0) return null;
                var art = SceneryInk.Draw(drawn, .017f);
                art.AddRange(over);
                return MeshKit.MakeRenderer(name, parent, MeshKit.PolyMultiShared(art, Vector2.zero, name), MeshKit.Alpha, order).gameObject;
            }
        }

        // Stencilled gold on ink, never a light or a pulse. Two rising chevrons for Up;
        // a single descending chevron through a broken bar for Down + jump.
        static void ClimbMark(Faces p, float x, float y)
        {
            p.Add((new Vector2[] { new(x - .18f, y - .18f), new(x - .18f, y + .09f), new(x, y + .21f),
                new(x + .18f, y + .09f), new(x + .18f, y - .18f), new(x, y - .11f) }, Ink));
            for (int i = 0; i < 2; i++)
            {
                float h = y + .085f - i * .12f;
                p.Add((new Vector2[] { new(x - .13f, h - .08f), new(x, h + .01f), new(x + .13f, h - .08f),
                    new(x + .13f, h - .015f), new(x, h + .075f), new(x - .13f, h - .015f) }, Gold));
            }
        }

        static void DropMark(Faces p, float x, float y)
        {
            p.Add((new Vector2[] { new(x - .22f, y - .06f), new(x + .22f, y - .06f), new(x + .22f, y - .21f),
                new(x, y - .35f), new(x - .22f, y - .21f) }, Ink));
            p.Add((Rect(x - .175f, y - .15f, x - .065f, y - .11f), Gold));
            p.Add((Rect(x + .065f, y - .15f, x + .175f, y - .11f), Gold));
            p.Add((Rect(x - .025f, y - .25f, x + .025f, y - .095f), Gold));
            p.Add((new Vector2[] { new(x - .115f, y - .17f), new(x, y - .235f), new(x + .115f, y - .17f),
                new(x + .115f, y - .23f), new(x, y - .30f), new(x - .115f, y - .23f) }, Gold));
        }

        static void Plank(Faces p, float a, float b, float y, bool hanging)
        {
            p.Add((Rect(a + .05f, y - .25f, b - .04f, y - .14f), hanging ? Iron : Ink));
            p.Add((new Vector2[] { new(a, y), new(b, y), new(b, y - .145f), new(b - .14f, y - .19f),
                new(a + .24f, y - .2f), new(a, y - .17f) }, Wood));
            int boards = Mathf.CeilToInt((b - a) / 1.3f);
            for (int i = 0; i < boards; i++)
            {
                float l = Mathf.Lerp(a, b, i / (float)boards), r = Mathf.Lerp(a, b, (i + 1f) / boards);
                p.Add((new Vector2[] { new(l + .03f, y - .104f), new(r - .04f, y - .09f), new(l + .16f, y - .128f) }, Grain));
                p.Add((new Vector2[] { new(r, y - .145f), new(r - .33f, y - .15f), new(r - .09f, y - .166f) }, Ink));
            }
            foreach (float x in new[] { a + .19f, b - .19f })
            {
                p.Add((Rect(x - .09f, y - .28f, x + .09f, y), Iron));
                if (hanging) p.Add((Ellipse(new(x, y - .15f), .045f, .045f, 8), Steel));
                else for (int i = -1; i <= 1; i++)
                    p.Add((Line(new(x + .05f * i - .025f, y - .25f), new(x + .05f * i + .025f, y), .032f), Rope));
            }
        }

        static void Masonry(Faces p, float a, float b, float y)
        {
            int blocks = Mathf.CeilToInt((b - a) / .84f);
            p.Add((Rect(a + .04f, y - .28f, b - .04f, y), Ink));
            for (int i = 0; i < blocks; i++)
            {
                float l = Mathf.Lerp(a, b, i / (float)blocks), r = Mathf.Lerp(a, b, (i + 1f) / blocks);
                float baseY = y - .33f - .025f * (i % 3);
                p.Add((new Vector2[] { new(l, y), new(r - .015f, y), new(r - .02f, baseY + .08f), new(r - .105f, baseY),
                    new(l + .06f, baseY), new(l, baseY + .055f) }, i % 2 == 0 ? Stone : Color.Lerp(Stone, Iron, .35f)));
                p.Add((new Vector2[] { new(l + .02f, y - .07f), new(l + .08f, y - .07f), new(l + .03f, baseY + .09f) }, Steel));
                p.Add((new Vector2[] { new(r - .14f, baseY), new(r - .24f, baseY + .13f), new(r - .19f, baseY) }, Iron));
            }
        }

        static void Scaffold(Faces p, float a, float b, float y)
        {
            int bays = Mathf.CeilToInt((b - a) / 3.3f), tiers = Mathf.CeilToInt(y / 2.4f);
            float bay = (b - a - .38f) / bays;
            for (int i = 0; i <= bays; i++)
            {
                float x = a + .19f + bay * i;
                for (int j = 0; j < tiers; j++)
                {
                    float lo = y * j / tiers, hi = y * (j + 1) / tiers;
                    if (i < bays)
                    {
                        p.Add((Line(new(x, lo), new(x + bay, hi), .075f), Brace));
                        p.Add((Line(new(x + bay, lo), new(x, hi), .075f), Brace));
                    }
                    p.Add((Rect(x - .064f, lo, x + .064f, hi), Wood));
                    p.Add((Rect(x - .085f, lo, x + .085f, lo + .115f), Iron));
                    p.Add((Rect(x - .09f, lo + .075f, x + .09f, lo + .10f), Rope));
                }
            }
        }

        static void Studs(Faces p, float x, float foot, float y)
        {
            int courses = Mathf.CeilToInt((y - foot) / .36f);
            for (int i = 0; i < courses; i++)
            {
                float lo = Mathf.Lerp(foot, y, i / (float)courses), hi = Mathf.Lerp(foot, y, (i + 1f) / courses);
                float side = i % 2 == 0 ? -1f : 1f;
                p.Add((Rect(x - .26f, lo, x + .26f, hi), i % 2 == 0 ? Stone : Steel));
                var pin = new Vector2(x + side * .24f, (lo + hi) / 2f);
                p.Add((Rect(pin.x - .135f, pin.y - .055f, pin.x + .135f, pin.y + .055f), Iron));
                p.Add((Ellipse(pin, .081f, .084f, 6), Ink));
                p.Add((Ellipse(pin + new Vector2(-.012f, .014f), .047f, .045f, 6), Gold));
            }
        }

        static void Chain(Faces p, float x, float foot, float y, bool climb)
        {
            float w = climb ? .073f : .043f, pen = climb ? .045f : .028f;
            Color iron = climb ? Iron : Suspension;
            int links = Mathf.Max(1, Mathf.RoundToInt((y - foot) / .3f));
            for (int i = 0; i < links; i++)
            {
                float lo = Mathf.Lerp(foot, y, i / (float)links), hi = Mathf.Lerp(foot, y, (i + 1f) / links);
                float h = (hi - lo) * .72f;
                p.Add((Rect(x - w, lo, x + w, lo + pen), iron));
                p.Add((Rect(x - w, lo + h - pen, x + w, lo + h), iron));
                p.Add((Rect(x - w, lo, x - w + pen, lo + h), iron));
                p.Add((Rect(x + w - pen, lo, x + w, lo + h), iron));
                p.Add((Rect(x - pen * .65f, lo + h - pen, x + pen * .65f, hi), iron));
                if (climb) p.Add((Rect(x - w, lo + h * .5f, x - w + .022f, lo + h), Gold));
            }
        }
    }
}
