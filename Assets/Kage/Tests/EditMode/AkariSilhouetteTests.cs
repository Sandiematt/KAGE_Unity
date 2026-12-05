using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    public class AkariSilhouetteTests
    {
        const int Size = 768;
        const int SubjectLayer = 30;

        [Test]
        public void PaintedSeamsAreClosedAtRestRunApexAttackAndTurn()
        {
            var root = new GameObject("Painted silhouette");
            var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            try
            {
                var fighter = root.AddComponent<Fighter>();
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var rig = visual.AddComponent<FighterRig>();
                rig.Build(AkariPartSet.BuildSvg(), 0);   // the SVG cut's seams (her PSB look: AkariPsbRigTests)
                var definition = rig.def;
                float pixelScale = SvgRigData.Load(AkariPartSet.Resource).fitK / KageModel.RefScale;
                var rs = rig.Renderers.ToDictionary(r => r.name);
                foreach (var r in rs.Values) r.gameObject.layer = SubjectLayer;
                var cameraObject = new GameObject("Silhouette camera");
                cameraObject.transform.SetParent(root.transform, false);
                var cam = cameraObject.AddComponent<Camera>();
                cam.cullingMask = 1 << SubjectLayer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.green;
                cam.orthographic = true;
                cam.orthographicSize = 2.05f;
                cam.aspect = 1f;
                cam.transform.position = new Vector3(0, 1.15f, -10f);
                cam.targetTexture = rt;
                fighter.move = new MoveDef("review", "review", 44);
                fighter.move.hits.Add(new HitWindow { from = 13, to = 17, strikeVector = StrikeVector.Mid });

                void Inspect(string pose)
                {
                    cam.Render();
                    RenderTexture.active = rt;
                    image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                    var pixels = image.GetPixels32();
                    var exterior = FloodFromBorder(pixels);
                    Vector2 Screen(Vector3 world) => (Vector2)cam.WorldToViewportPoint(world) * Size;
                    Vector2 Point(string part, float x, float y)
                    {
                        var mount = rs[part].transform.parent;
                        return Screen(mount.TransformPoint(new Vector2(-x, -y) * pixelScale));
                    }

                    // Compare every enclosed clear pixel to the complete posed figure. Use
                    // the paint paths (even-odd fill), independently of the mesh triangles.
                    // This retains transparent spaces framed by a bow, hair or crossed limbs.
                    foreach (var part in definition.parts)
                    {
                        var r = rs[part.name];
                        var verts = r.GetComponent<MeshFilter>().sharedMesh.vertices;
                        var screen = verts.Select(v => Screen(r.transform.TransformPoint(v))).ToArray();
                        int first = 0;
                        foreach (var (loop, _) in part.polys)
                        {
                            CheckFill(pixels, exterior, screen, first, loop.Length, pose, part.name);
                            first += loop.Length;
                        }
                    }
                    // These spans describe where the painting has material on both sides
                    // of a moving seam. The bow loops, spaces between windswept locks,
                    // and space enclosed by a bent arm and the shaft are open to the air
                    // in the owner's painting. They lie outside the anatomical silhouette.
                    void Seam(string a, Vector2 start, string b, Vector2 end, float radius)
                    {
                        Vector2 from = Point(a, start.x, start.y), to = Point(b, end.x, end.y);
                        Vector2 ray = to - from;
                        float width = radius * pixelScale * Size / (2f * cam.orthographicSize);
                        Vector2 lo = Vector2.Min(from, to) - Vector2.one * width;
                        Vector2 hi = Vector2.Max(from, to) + Vector2.one * width;
                        for (int y = Mathf.Max(0, Mathf.FloorToInt(lo.y)); y < Size && y <= hi.y; y++)
                            for (int x = Mathf.Max(0, Mathf.FloorToInt(lo.x)); x < Size && x <= hi.x; x++)
                            {
                                Vector2 point = new(x + .5f, y + .5f);
                                float t = Mathf.Clamp01(Vector2.Dot(point - from, ray) / Mathf.Max(.00001f, ray.sqrMagnitude));
                                // as in CheckFill, the outermost half pixel of the span is left to the
                                // rasteriser: a panel's silhouette edge passing the rim is not a crack
                                float inner = Mathf.Max(.5f, width - .5f);
                                if ((point - from - ray*t).sqrMagnitude > inner*inner) continue;
                                int i = y*Size + x;
                                if (Background(pixels[i]))
                                    Assert.Fail($"{pose}: {a}/{b} {(exterior[i] ? "open seam" : "enclosed background")} at {x},{y}");
                            }
                    }
                    // Offsets in source pixels relative to each piece's painted pivot (the arms turn at the shoulder under the
                    // pauldron, art 714,598, and the fist at the wrist, art 617,599).
                    Seam("head", new(-28,-40), "torso", new(20,-216), 5);
                    Seam("torso", new(13,-152), "torso", new(-28,-31), 11);
                    Seam("torso", new(-32,-43), "dress", new(-10,-125), 12);
                    Seam("torso", new(9,-27), "coat", new(43,-127), 8);
                    Seam("dress", new(-38,-127), "dress", new(-30,-73), 5);
                    Seam("pauldron", new(-29,-150), "arm_up", new(-24,17), 5);
                    foreach (bool far in new[] { false, true })
                    {
                        string upper = far ? "arm_up_far" : "arm_up";
                        string fore = far ? "fore_far" : "fore";
                        string fist = far ? "fist_far" : "fist";
                        Seam(upper, new(-105,83), fore, new(1,-3), 5);
                        Seam(fore, new(24,-94), fist, new(15,-15), 4);
                        string leg = far ? "leg_back_" : "leg_front_";
                        Seam(leg+"up", new(0,0), leg+"low", new(0,0), 3);
                        Seam(leg+"low", new(0,0), far ? "boot_back" : "boot_front", new(0,0), 3);
                    }
                }

                void Step(Pose pose, Vector2 v, int frames, int firstFrame = 0)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        fighter.moveFrame = firstFrame + i;
                        rig.Apply(pose);
                        rig.Secondary(1f / 60f, v);
                    }
                }

                fighter.state = FState.Idle;
                Step(PoseLib.Stance(), Vector2.zero, 36); Inspect("rest");
                fighter.state = FState.Run;
                Step(PoseLib.RunCycle(1.2f, new Pose()), Vector2.right*4.6f, 12); Inspect("run");
                fighter.state = FState.Air;
                Step(PoseLib.JumpApex(), Vector2.zero, 6); Inspect("apex");
                fighter.state = FState.Attack;
                Step(PoseLib.Crouch(), Vector2.zero, 15); Inspect("sweep");
                // Facing is locked through a move's blows and may flip in its recovery
                // (Fighter.FacingLocked): play the sweep past its last blow, turn while still
                // crouched, then rise into the stance.
                Step(PoseLib.Crouch(), Vector2.zero, 4, 15);
                rig.SetFacing(-1f, true);
                Step(PoseLib.Crouch(), Vector2.zero, 3, 19); Inspect("turn");
                fighter.state = FState.Idle;
                // a second after the turn the hair and coat have swung through their widest arc
                Step(PoseLib.Stance(), Vector2.zero, 60); Inspect("turn settled");
                cam.targetTexture = null;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(image);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        static void CheckFill(Color32[] pixels, bool[] exterior, Vector2[] vertices, int first, int count,
            string pose, string part)
        {
            if (count < 3) return;
            Vector2 lo = vertices[first], hi = lo;
            for (int i = first+1; i < first+count; i++)
            {
                lo = Vector2.Min(lo, vertices[i]);
                hi = Vector2.Max(hi, vertices[i]);
            }
            for (int y = Mathf.Max(0, Mathf.FloorToInt(lo.y)); y < Size && y <= hi.y; y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(lo.x)); x < Size && x <= hi.x; x++)
                {
                    int k = y*Size+x;
                    if (exterior[k] || !Background(pixels[k])) continue;
                    float px = x+.5f, py = y+.5f;
                    bool inside = false;
                    Vector2 a = vertices[first+count-1];
                    for (int i = first; i < first+count; i++)
                    {
                        Vector2 b = vertices[i];
                        if ((a.y > py) != (b.y > py) && px < (b.x-a.x)*(py-a.y)/(b.y-a.y)+a.x)
                            inside = !inside;
                        a = b;
                    }
                    if (!inside) continue;
                    // A pixel centre within half a pixel of the painted edge is decided by the
                    // rasteriser's tie and sub-pixel snapping rules (a hair-thin spike of an
                    // outline), not by a seam; a real gap is wider than that.
                    float edge = float.MaxValue;
                    a = vertices[first+count-1];
                    for (int i = first; i < first+count; i++)
                    {
                        Vector2 b = vertices[i], ab = b - a, p = new(px, py);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
                        edge = Mathf.Min(edge, (p - a - ab*t).sqrMagnitude);
                        a = b;
                    }
                    if (edge > .25f) Assert.Fail($"{pose}: enclosed background inside {part} at {x},{y}");
                }
        }

        static bool Background(Color32 p) => p.r == 0 && p.g == 255 && p.b == 0;

        static bool[] FloodFromBorder(Color32[] pixels)
        {
            var visited = new bool[pixels.Length];
            var queue = new Queue<int>();
            void Visit(int i)
            {
                if (visited[i] || !Background(pixels[i])) return;
                visited[i] = true;
                queue.Enqueue(i);
            }
            for (int i = 0; i < Size; i++)
            {
                Visit(i); Visit((Size-1)*Size+i); Visit(i*Size); Visit(i*Size+Size-1);
            }
            for (int count = 0; count < pixels.Length && queue.Count > 0; count++)
            {
                int i = queue.Dequeue();
                if (i % Size > 0) Visit(i-1);
                if (i % Size < Size-1) Visit(i+1);
                if (i >= Size) Visit(i-Size);
                if (i < pixels.Length-Size) Visit(i+Size);
            }
            return visited;
        }
    }
}
