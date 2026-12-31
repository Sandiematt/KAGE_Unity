using UnityEngine;
using static Kage.Silhouettes;
using Faces = System.Collections.Generic.List<(UnityEngine.Vector2[], UnityEngine.Color)>;

namespace Kage
{
    /// <summary>
    /// What fell off Gonryu, lying where it fell: a picture on the floor and nothing else, so nobody trips over it. It takes over from his drawing of the phase change on the frame that lets the boards go
    /// (<see cref="GonryuAbilities.Entry"/>; fallen in Tools/kage_combat/characters/gonryu_arts.py), stays through "The Broken Gate", and is cleared as his first phase opens: on a
    /// retry, or on a new round. With the stage it goes too.
    /// </summary>
    public sealed class GonryuBoards : MonoBehaviour
    {
        static readonly Color Ink = KMath.Hex("#060404"), Iron = KMath.Hex("#302D32"), Lit = KMath.Hex("#5A5560"), Dark = KMath.Hex("#1C1A1E"), Gold = KMath.Hex("#DAA03A"), Shine = KMath.Hex("#F6D88C"),
            Wood = KMath.Hex("#583923");
        /// <summary>Under everything that moves, over the floor, as the pieces of a broken crate lie (<see cref="ArenaPropArt"/>).</summary>
        const int Order = -500;

        static Mesh _picture;
        Fighter _of;

        /// <summary>The frame his drawing lets go of them. Nothing in a fight nobody looks at.</summary>
        internal static void Lay(Fighter f)
        {
            if (f == null || !f.PresentsCombat || !Application.isPlaying) return;
            Clear(f);
            var at = new GameObject("Gonryu's boards").AddComponent<GonryuBoards>();
            at._of = f;
            at.transform.SetParent(f.transform.parent, false);
            at.transform.position = new Vector3(f.Pos.x, 0f, 0f);
            at.transform.localScale = new Vector3(f.facing >= 0f ? 1f : -1f, 1f, 1f);
            if (_picture == null) _picture = Draw();
            MeshKit.MakeRenderer("Boards", at.transform, _picture, MeshKit.Alpha, Order);
        }

        internal static void Clear(Fighter f)
        {
            foreach (var b in FindObjectsByType<GonryuBoards>(FindObjectsInactive.Include))
                if (b._of == f || b._of == null) MeshKit.DestroySafe(b.gameObject);
        }

        void LateUpdate()
        {
            if (_of == null) MeshKit.DestroySafe(gameObject);
        }

        // ---------------------------------------------------------------- the picture, metres ahead of where he stood. The places are those of his drawing (LIE in gonryu_parts.py).
        static Mesh Draw()
        {
            var p = new Faces();
            Leaf(p, -1.78f, .88f);
            Leaf(p, 1.90f, .90f);
            Breast(p, -1.02f, false);
            Breast(p, 1.12f, true);
            Cap(p, -2.42f);
            foreach (var (x, w) in new[] { (1.52f, .44f), (-.56f, .48f), (2.40f, .40f), (.52f, .42f), (-1.36f, .42f), (-2.04f, .38f) }) Hip(p, x, w);
            return MeshKit.PolyMultiShared(SceneryInk.Draw(p, .014f), Vector2.zero, "Gonryu's boards");
        }

        /// <summary>One leaf of the gate on its back: a bent slab seen from its edge, gold at both ends, its studs up.</summary>
        static void Leaf(Faces p, float x, float wide)
        {
            float a = x - wide / 2f, b = x + wide / 2f;
            p.Add((new Vector2[] { new(a, 0f), new(b, 0f), new(b, .075f), new(x, .105f), new(a, .075f) }, Dark));
            p.Add((new Vector2[] { new(a, .062f), new(b, .062f), new(b, .10f), new(x, .135f), new(a, .10f) }, Iron));
            foreach (float s in new[] { -.24f, .24f })
            {
                p.Add((new Vector2[] { new(x + s - .06f, .112f), new(x + s + .06f, .112f), new(x + s + .055f, .155f), new(x + s - .055f, .155f) }, Lit));
                p.Add((Ellipse(new(x + s, .16f), .034f, .024f, 10), Gold));
            }
            foreach (float e in new[] { a, b }) p.Add((Rect(e - .028f, 0f, e + .028f, .112f), Gold));
            p.Add((Ellipse(new(x, .15f), .075f, .03f, 12), Gold));
        }

        /// <summary>Half of the breast on its side, open to us: upright boards, the studded strap, the gold rim.</summary>
        static void Breast(Faces p, float x, bool barred)
        {
            p.Add((new Vector2[] { new(x - .27f, 0f), new(x + .27f, 0f), new(x + .25f, .20f), new(x + .12f, .33f), new(x - .10f, .35f), new(x - .25f, .22f) }, Iron));
            for (int i = -1; i <= 1; i++) p.Add((Line(new(x + i * .13f, .02f), new(x + i * .11f, .29f), .012f), Ink));
            p.Add((new Vector2[] { new(x - .285f, .035f), new(x + .285f, .035f), new(x + .28f, .105f), new(x - .28f, .105f) }, Lit));
            for (int i = -2; i <= 2; i++) p.Add((Ellipse(new(x + i * .115f, .07f), .024f, .024f, 10), Gold));
            p.Add((Line(new(x - .25f, .225f), new(x - .09f, .355f), .03f), Gold));
            p.Add((Line(new(x - .09f, .355f), new(x + .125f, .335f), .03f), Gold));
            if (!barred) return;
            p.Add((Line(new(x - .12f, .20f), new(x + .19f, .17f), .062f), Wood));
            foreach (float s in new[] { -.05f, .12f }) p.Add((Rect(x + s - .02f, .13f, x + s + .02f, .24f), Gold));
        }

        /// <summary>The iron cap, rolled onto its beam.</summary>
        static void Cap(Faces p, float x)
        {
            p.Add((new Vector2[] { new(x - .20f, 0f), new(x + .16f, 0f), new(x + .23f, .11f), new(x + .17f, .24f), new(x + .02f, .31f), new(x - .13f, .27f), new(x - .23f, .14f) }, Iron));
            for (int i = 0; i < 3; i++) p.Add((Line(new(x + .01f, .30f), new(x - .13f + i * .12f, .03f), .012f), Ink));
            p.Add((Line(new(x - .21f, .10f), new(x + .20f, .055f), .05f), Lit));
            for (int i = 0; i < 4; i++) p.Add((Ellipse(new(x - .15f + i * .10f, .093f - i * .011f), .018f, .018f, 8), i == 1 ? Shine : Gold));
        }

        static void Hip(Faces p, float x, float wide)
        {
            float a = x - wide / 2f, b = x + wide / 2f;
            p.Add((Rect(a, 0f, b, .062f), Iron));
            p.Add((Rect(a, .04f, b, .062f), Lit));
            p.Add((Rect(b - .04f, 0f, b + .012f, .078f), Gold));
            foreach (float s in new[] { .62f, .78f }) p.Add((Ellipse(new(Mathf.Lerp(a, b, s), .068f), .02f, .016f, 8), Gold));
        }
    }
}
