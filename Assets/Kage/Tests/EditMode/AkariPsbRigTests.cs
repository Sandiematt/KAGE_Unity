using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.U2D.Animation;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's side-profile PSB rig (<see cref="AkariPsbRig"/>, drawn by <see cref="AkariPsbMotion"/>): the look on the untouched gameplay
    /// skeleton, both hands and fans, an overhead raise under the capelet, her cloth in wind, gusts and blows, the rig's tint, ghost, shade and
    /// knockout, and the painted seams and soles through her motion.
    /// </summary>
    public class AkariPsbRigTests
    {
        const float Dt = 1f / 60f;
        static AkariPsbRig Psb => AkariPsbRig.Load();
        static RigDef Definition() => CharacterCatalog.PartSet(Akari.Id).Build(CharacterCatalog.Get(Akari.Id));

        static readonly string[] Cloth = { "Hair_Back", "Coat_Back", "Dress_Skirt", "Scarf" };

        /// <summary>One Akari on her own: a fighter (for her state and move) and her rig, nothing else in the scene.</summary>
        sealed class Lone : System.IDisposable
        {
            public readonly GameObject root;
            public readonly Fighter fighter;
            public readonly FighterRig rig;
            public readonly Dictionary<string, MeshRenderer> rs;
            public AkariPsbMotion Paint => (AkariPsbMotion)rig.Painting;

            public Lone(string name)
            {
                root = new GameObject(name);
                fighter = root.AddComponent<Fighter>();
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                rig = visual.AddComponent<FighterRig>();
                rig.Build(Definition(), 0);
                rs = rig.Renderers.ToDictionary(r => r.name);
            }

            public void Step(Pose pose, Vector2 velocity, int frames, int firstFrame = -1)
            {
                for (int i = 0; i < frames; i++)
                {
                    if (firstFrame >= 0) fighter.moveFrame = firstFrame + i;
                    rig.Apply(pose);
                    rig.Secondary(Dt, velocity);
                }
            }

            /// <summary>A bind point of the PSB carried by the joint it rides.</summary>
            public Vector2 At(string joint, Vector2 bind) => Paint.PaintNode(joint).TransformPoint(bind - Psb.Joints[joint].head);

            public Vector2 Head(string joint) => Psb.Joints[joint].head;

            /// <summary>The lowest painted pixel of a boot's sole, carried by its ankle.</summary>
            public float Sole(string boot, string joint) => Psb.Find(boot).sole.Min(p => At(joint, p).y);

            public Vector2[] Tips() => Paint.Chains.SelectMany(c => Enumerable.Range(0, c.Seams).Select(s => c.Drawn(s).Last())).ToArray();

            public void Dispose() => Object.DestroyImmediate(root);
        }

        /// <summary>The subject alone on a green screen (exact green is background; painted pixels, even a soft edge, are not).</summary>
        sealed class Shot : System.IDisposable
        {
            public const int Size = 768;
            const int Layer = 30;
            readonly Camera cam;
            readonly RenderTexture rt;
            readonly Texture2D image;
            readonly RenderTexture previous;
            readonly FighterRig rig;
            public Color32[] pixels;
            public string pose;

            public Shot(Lone a, Vector2 centre, float halfHeight)
            {
                rig = a.rig;
                previous = RenderTexture.active;
                rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
                image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                var go = new GameObject("Shot camera");
                go.transform.SetParent(a.root.transform, false);
                cam = go.AddComponent<Camera>();
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.green;
                cam.orthographic = true;
                cam.orthographicSize = halfHeight;
                cam.aspect = 1f;
                cam.transform.position = new Vector3(centre.x, centre.y, -10f);
                cam.targetTexture = rt;
            }

            public float PixelsPerMetre => Size / (2f * cam.orthographicSize);

            public void Take(string name)
            {
                pose = name;
                foreach (var r in rig.Renderers) r.gameObject.layer = Layer;
                cam.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                pixels = image.GetPixels32();
                RenderTexture.active = previous;
            }

            public Vector2 Px(Vector2 world) => (Vector2)cam.WorldToViewportPoint(world) * Size;

            public static bool Background(Color32 p) => p.r == 0 && p.g == 255 && p.b == 0;

            /// <summary>No background within <paramref name="radius"/> metres of the segment a..b (world): a seam that has material on both sides.</summary>
            public void Seam(string what, Vector2 a, Vector2 b, float radius)
            {
                Vector2 from = Px(a), to = Px(b), ray = to - from;
                float width = radius * PixelsPerMetre;
                // the outermost half pixel is the rasteriser's: a silhouette edge brushing the span is not a crack
                float inner = Mathf.Max(.5f, width - .5f);
                Vector2 lo = Vector2.Min(from, to) - Vector2.one * width, hi = Vector2.Max(from, to) + Vector2.one * width;
                for (int y = Mathf.Max(0, Mathf.FloorToInt(lo.y)); y < Size && y <= hi.y; y++)
                    for (int x = Mathf.Max(0, Mathf.FloorToInt(lo.x)); x < Size && x <= hi.x; x++)
                    {
                        Vector2 point = new(x + .5f, y + .5f);
                        float t = Mathf.Clamp01(Vector2.Dot(point - from, ray) / Mathf.Max(1e-5f, ray.sqrMagnitude));
                        if ((point - from - ray * t).sqrMagnitude > inner * inner) continue;
                        if (Background(pixels[y * Size + x])) Assert.Fail($"{pose}: {what} open at {x},{y}");
                    }
            }

            public int Count(System.Func<Color32, bool> match) => pixels.Count(match);

            public void Dispose()
            {
                RenderTexture.active = previous;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }

        /// <summary>The PSB chain of a cloth piece's seam.</summary>
        static string SeamName(string piece, int seam) => piece switch
        {
            "hair" => seam == 0 ? "HairA" : "HairB",
            "coat" => seam == 0 ? "CoatA" : "CoatB",
            "dress" => "Skirt" + (char)('A' + seam),
            "scarf" => "Scarf",
            _ => throw new System.ArgumentOutOfRangeException(nameof(piece)),
        };

        static float Bottom(MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => r.transform.TransformPoint(v).y);

        static float Spread(Dictionary<string, MeshRenderer> rs, string side) =>
            Vector2.Angle(rs[side + "_guard0"].transform.TransformVector(Vector3.right), rs[side + "_guard1"].transform.TransformVector(Vector3.right));

        /// <summary>The painted joints of her body (the PSB's own bones): each seam runs from one piece, through the joint, into the next.</summary>
        static void BodySeams(Shot shot, Lone a)
        {
            const float r = .006f;
            Vector2 L(string j, string toward, float t) => Vector2.Lerp(a.Head(j), a.Head(toward), t);
            Vector2 Tail(string j, float t) => Vector2.Lerp(Psb.Joints[j].head, Psb.Joints[j].tail, t);
            shot.Seam("neck", a.At("Chest", L("Head", "Chest", .12f)), a.At("Head", Tail("Head", .15f)), r);
            shot.Seam("waist", a.At("Hips", L("LegNU", "Hips", .6f)), a.At("Chest", Tail("Chest", .2f)), r);
            shot.Seam("shoulder", a.At("Chest", L("ArmNU", "Head", .2f)), a.At("ArmNU", L("ArmNU", "ArmNL", .25f)), r);
            foreach (bool far in new[] { false, true })
            {
                string s = far ? "F" : "N";
                string upper = "Arm" + s + "U", fore = "Arm" + s + "L", hand = "Hand" + s;
                shot.Seam(fore + " elbow", a.At(upper, L(fore, upper, .2f)), a.At(fore, L(fore, hand, .2f)), r);
                shot.Seam(hand + " wrist", a.At(fore, L(hand, fore, .15f)), a.At(hand, Vector2.Lerp(a.Head(hand), Psb.Grips[hand].grip, .3f)), r);
                string thigh = "Leg" + s + "U", shin = "Leg" + s + "L", foot = "Foot" + s;
                shot.Seam(thigh + " hip", a.At("Hips", L(thigh, "Hips", .4f)), a.At(thigh, L(thigh, shin, .2f)), r);
                // Follow both pieces through the actual hinge. In a high step the chord between
                // points a fifth of the way down these longer bones cuts across the air inside the knee.
                Vector2 knee = a.At(shin, a.Head(shin));
                shot.Seam(shin + " thigh to knee", a.At(thigh, L(shin, thigh, .2f)), knee, r);
                shot.Seam(shin + " knee to shin", knee, a.At(shin, L(shin, foot, .2f)), r);
                shot.Seam(foot + " ankle", a.At(shin, L(foot, shin, .2f)), a.At(foot, a.Head(foot) + Vector2.down * .02f), r);
            }
        }

        // ------------------------------------------------------------------------------------------------ the look

        [Test]
        public void TheLookIsThePsbRigOnTheUntouchedGameplaySkeleton()
        {
            var def = Definition();
            var reference = KageModel.Skeleton("reference");
            CollectionAssert.AreEqual(reference.pivot, def.pivot, "the gameplay joints are the shared skeleton's");
            CollectionAssert.AreEqual(reference.parent, def.parent);
            Assert.AreEqual(reference.hurt.Count, def.hurt.Count, "the hurt circles are the shared skeleton's");

            string[] order =
            {
                "Hair_Back", "Arm_Far_Upper", "Arm_Far_Fore", "Hand_Far", "Leg_Far_Upper", "Leg_Far_Lower", "Boot_Far",
                "Coat_Back", "Leg_Near_Upper", "Leg_Near_Lower", "Boot_Near", "Dress_Skirt", "Scarf", "Torso_Full", "Head", "Eye",
                "Arm_Near_Upper", "Pauldron_Capelet", "Arm_Near_Fore", "Hand_Near",
            };
            var painted = def.parts.Where(p => p.texture != null).OrderBy(p => p.order).ToArray();
            CollectionAssert.AreEqual(order, painted.Select(p => p.name), "the PSB's layers, back to front");
            Assert.That(painted.All(p => p.texture == Psb.Texture && p.mesh != null && !p.rim), "one textured mesh per layer, its own rim painted");
            Assert.AreEqual(PartRole.Eye, painted.First(p => p.name == "Eye").role);
            Assert.Greater(painted.First(p => p.name == "Eye").glow, 1f, "her eye glows");
            int Of(string n) => def.parts.First(p => p.name == n).order;
            Assert.AreEqual(Of("Head") - 1, Of(AkariPartSet.Crown));
            Assert.AreEqual(def.parts.Count, def.parts.Select(p => p.order).Distinct().Count(), "each part has its own paint slot");
            foreach (bool near in new[] { false, true })
            {
                string side = near ? AkariFans.Near : AkariFans.Far, s = near ? "Near" : "Far";
                var fan = def.parts.Where(p => p.name.StartsWith(side + "_")).ToArray();
                Assert.AreEqual(AkariFans.Pieces, fan.Length, side);
                Assert.That(fan.All(p => p.bone == (near ? B.HandN : B.HandF)), side + " rides its own hand");
                Assert.That(fan.All(p => p.order > Of("Arm_" + s + "_Fore") && p.order < Of("Hand_" + s)), side + " in its socket: over its forearm, under its fist");
            }
            var soft = def.parts.Where(p => p.soft == SoftKind.Chain).ToArray();
            CollectionAssert.AreEquivalent(new[] { "fanN_ribbon", "fanN_tassel0", "fanN_tassel1", "fanF_ribbon", "fanF_tassel0", "fanF_tassel1" },
                soft.Select(p => p.name), "the rig's own chains are the fans' hangings; her cloth is the painting's");
            Assert.That(soft.All(p => p.angleSprings != null && p.angleSprings.Length == p.chains.Count));

            var prefab = Resources.Load<GameObject>(AkariPsbRig.PrefabResource);
            Assert.AreEqual(order.Length, prefab.GetComponentsInChildren<SpriteSkin>(true).Length, "every layer skinned in the SpriteSkin prefab");
            var resolvers = prefab.GetComponentsInChildren<SpriteResolver>(true);
            CollectionAssert.AreEquivalent(new[] { "Hand_Near", "Hand_Far" }, resolvers.Select(r => r.GetCategory()));
            foreach (var layer in new[] { "Hand_Near", "Hand_Far" })
                CollectionAssert.AreEquivalent(new[] { AkariPsbMotion.Grip, AkariPsbMotion.Open }, Psb.Find(layer).labels.Keys);

            using var a = new Lone("Akari rig");
            Assert.IsInstanceOf<AkariPsbMotion>(a.rig.Painting);
            var pieces = a.Paint.Chains.ToDictionary(c => c.name, c => c.Seams);
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["hair"] = 2, ["coat"] = 2, ["dress"] = 3, ["scarf"] = 1 }, pieces);
        }

        [Test]
        public void TheOpeningSaluteGivesWayToTheGuardOfTheLastCut()
        {
            using var a = new Lone("Akari guards");
            AkariFight.Register();
            Vector2 Hold(FState state)
            {
                a.fighter.state = state;
                a.Step(PoseLib.Stance(), Vector2.zero, 90);
                return a.rs["fanN_pivot"].transform.position - a.Paint.PaintNode("Chest").position;
            }

            var opening = Hold(FState.Intro);
            Assert.Greater(a.Paint.PaintNode("FootF").localScale.x, 0f, "rear boot stays forward in the poised stance");
            Assert.Less(Spread(a.rs, "fanN"), 45f, "near blade stays closed before combat");
            Assert.Less(Spread(a.rs, "fanF"), 25f, "far blade stays shut before combat");
            var middle = Hold(FState.Idle);
            Assert.Greater(middle.y - opening.y, .3f, "combat start lifts the blade from her hip into guard");
            Assert.Greater(Spread(a.rs, "fanN"), 105f, "near blade snaps open when combat starts");
            Assert.Greater(Spread(a.rs, "fanF"), 100f, "far blade snaps open when combat starts");
            a.fighter.move = AkariFight.Fan2DiagDown;
            Hold(FState.Attack);
            var low = Hold(FState.Idle);
            a.fighter.move = AkariFight.Fan4DiagUp;
            Hold(FState.Attack);
            var high = Hold(FState.Idle);
            Assert.Greater(middle.y - low.y, .06f, "falling cut settles low");
            Assert.Greater(high.y - middle.y, .1f, "launcher settles high");
            Assert.Greater(Vector2.Distance(opening, high), .08f, "high guard differs from the opening");
            var nextRound = Hold(FState.Intro);
            Assert.Less(Vector2.Distance(nextRound, opening), .06f);
            Assert.Less(Spread(a.rs, "fanN"), 45f, "next round folds the blade back shut");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void GuardKeepsBothHandsInFrontOfTheTorso(float facing)
        {
            using var a = new Lone("Akari forward guard");
            a.rig.SetFacing(facing, true);
            foreach (var state in new[] { FState.Idle, FState.Walk, FState.Blockstun, FState.Crouch })
            {
                a.fighter.state = state;
                var pose = state == FState.Blockstun ? PoseLib.Block() : PoseLib.Stance();
                for (int i = 0; i < 75; i++)
                {
                    a.Step(pose, Vector2.zero, 1);
                    var near = a.rs["Hand_Near"].bounds;
                    var far = a.rs["Hand_Far"].bounds;
                    var torso = a.rs["Torso_Full"].bounds;
                    Assert.Greater((near.center.x - torso.center.x) * facing, .12f, "near hand forward in " + state);
                    Assert.Greater((far.center.x - torso.center.x) * facing, .12f, "far hand forward in " + state);
                    Assert.Greater(Vector2.Distance(near.center, far.center), .14f, "hands separated in " + state);
                }
            }
        }

        [Test]
        public void BothHandsAreVisibleApartAndShowTheirPaintings()
        {
            using var a = new Lone("Akari hands");
            a.fighter.state = FState.Idle;
            a.Step(PoseLib.Stance(), Vector2.zero, 90);
            var near = a.rs["Hand_Near"];
            var far = a.rs["Hand_Far"];
            Assert.True(near.enabled && far.enabled);
            Assert.Greater(Vector2.Distance(near.bounds.center, far.bounds.center), .14f, "one fist each side, apart");
            Assert.AreEqual(AkariPsbMotion.Grip, a.Paint.HandLabel(true), "near hand grips its fan");
            Assert.AreEqual(AkariPsbMotion.Grip, a.Paint.HandLabel(false), "far hand grips its fan");

            using (var shot = new Shot(a, new Vector2(0f, .85f), 1.2f))
            {
                var block = new MaterialPropertyBlock();
                static bool Magenta(Color32 p) => p.r > 200 && p.g < 70 && p.b > 200;
                foreach (var hand in new[] { near, far })
                {
                    // the hand alone, then in the whole painting: how much of it the rest of her leaves in view
                    hand.GetPropertyBlock(block);
                    var kept = new MaterialPropertyBlock();
                    hand.GetPropertyBlock(kept);
                    block.SetColor("_FlashColor", Color.magenta);
                    block.SetFloat("_Flash", 1f);
                    hand.SetPropertyBlock(block);
                    var others = a.rig.Renderers.Where(r => r != hand && r.enabled).ToArray();
                    foreach (var r in others) r.enabled = false;
                    shot.Take(hand.name + " alone");
                    int alone = shot.Count(Magenta);
                    foreach (var r in others) r.enabled = true;
                    shot.Take(hand.name + " in view");
                    int seen = shot.Count(Magenta);
                    hand.SetPropertyBlock(kept);
                    Assert.Greater(alone, 60, hand.name + " is painted");
                    Assert.Greater(seen, alone * .5f, hand.name + " is in view");
                }
            }

            // a guard closes both fists on their fans
            a.fighter.state = FState.Blockstun;
            a.Step(PoseLib.Block(), Vector2.zero, 10);
            foreach (bool n in new[] { true, false })
            {
                Assert.AreEqual(AkariPsbMotion.Grip, a.Paint.HandLabel(n));
                var mesh = a.rs[n ? "Hand_Near" : "Hand_Far"].GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(Psb.Find(n ? "Hand_Near" : "Hand_Far").labels[AkariPsbMotion.Grip].bind.Length, mesh.vertexCount, "the grip painting drawn");
            }
        }

        [Test]
        public void AnOverheadRaiseLiftsThePauldronAndKeepsTheShoulderClosed()
        {
            using var a = new Lone("Akari overhead");
            var f = a.fighter;
            var move = new MoveDef("raise", "raise", 400);
            move.hits.Add(new HitWindow { from = 0, to = 400, strikeVector = StrikeVector.HighOverhead });
            f.move = move;
            f.state = FState.Attack;
            var capelet = a.rs["Pauldron_Capelet"].GetComponent<MeshFilter>().sharedMesh;
            var bind = Psb.Find("Pauldron_Capelet").skin.bind;
            var tris = capelet.triangles;
            static float Area(Vector3 p, Vector3 q, Vector3 r) => ((q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x)) * .5f;

            float best = -999f;
            using var shot = new Shot(a, new Vector2(0f, .95f), 1f);
            for (int frame = 0; frame <= 180; frame++)
            {
                f.moveFrame = frame;
                // the gameplay fist sweeps from by her hip to high over her head, past the arm's reach so the arm runs straight
                float angle = Mathf.Lerp(-80f, 75f, Mathf.Clamp01(frame / 150f));
                Vector2 shoulder = a.rig.transform.InverseTransformPoint(a.rig.Bone(B.ArmNU).position);
                Vector2 goal = shoulder + 1.2f * KMath.Dir(angle);
                var pose = PoseLib.Stance();
                pose.HandN(goal.x, goal.y);
                a.rig.Apply(pose);
                a.rig.Secondary(Dt, Vector2.zero);
                float raise = a.Paint.NearArmRaise;
                best = Mathf.Max(best, raise);
                Assert.That(a.Paint.PauldronLift, Is.EqualTo(Mathf.Clamp(AkariPsbMotion.PauldronShare * raise, AkariPsbMotion.PauldronLow, AkariPsbMotion.PauldronHigh)).Within(.5f),
                    $"the pauldron takes its share of the raise at {frame}");
                if (frame % 12 != 0 && frame != 180) continue;

                // the capelet's mesh bunches and stretches with the arm but never folds over or tears
                var now = capelet.vertices;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    float before = Area(bind[tris[t]], bind[tris[t + 1]], bind[tris[t + 2]]);
                    if (Mathf.Abs(before) < 1e-7f) continue;
                    float ratio = Area(now[tris[t]], now[tris[t + 1]], now[tris[t + 2]]) / before;
                    Assert.That(ratio, Is.InRange(.1f, 4f), $"capelet triangle {t / 3} at raise {raise:F0}");
                }
                // and the shoulder under it stays covered: chest, capelet and arm leave no hole round the joint
                shot.Take($"raise {raise:F0}");
                Vector2 joint = a.At("ArmNU", a.Head("ArmNU"));
                shot.Seam("shoulder disc", joint + Vector2.left * .018f, joint + Vector2.right * .018f, .018f);
                shot.Seam("collar to arm", a.At("Chest", Vector2.Lerp(a.Head("ArmNU"), a.Head("Head"), .2f)),
                    a.At("ArmNU", Vector2.Lerp(a.Head("ArmNU"), a.Head("ArmNL"), .3f)), .006f);
            }
            Assert.GreaterOrEqual(best, 120f, "the near arm rose 120 degrees off her chest");
        }

        // ------------------------------------------------------------------------------------------------ cloth

        [Test]
        public void MemoryBladeCutMatchesItsSourceAndSharesTheSpriteJoints()
        {
            var cut = SvgRigData.Load(AkariPartSet.OutfitResource);
            Assert.AreEqual(cut.hash, cut.InputHash(System.IO.Path.Combine(Application.dataPath, "..")));
            using var a = new Lone("Akari SVG mounts");
            foreach (var p in cut.parts)
            {
                var renderer = a.rs[p.name];
                Assert.AreSame(a.Paint.PaintNode(p.bone.ToString()), renderer.transform.parent, p.name);
                Assert.IsNotEmpty(cut.regions[p.region].polys, p.name);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void NewPanelsStaySewnOnInWindAndFoldAtTheFloor(int phase)
        {
            using var a = new Lone("Akari wind");
            a.fighter.rig = a.rig;
            AkariFight.EnterPhase(a.fighter, phase);
            var pieces = a.rig.def.parts.Where(p => p.soft == SoftKind.Flow && a.rs[p.name].gameObject.activeSelf).ToArray();
            Assert.AreEqual(phase == 1 ? 4 : 6, pieces.Length);
            Vector3[] Points(PartDef p) => a.rs[p.name].GetComponent<MeshFilter>().sharedMesh.vertices;
            var bind = pieces.ToDictionary(p => p, Points);
            var pinned = pieces.ToDictionary(p => p, p =>
            {
                var root = p.flowRoot - a.Head(p.bone.ToString());
                return Enumerable.Range(0, bind[p].Length).OrderBy(i => Vector2.Distance(bind[p][i], root)).First();
            });
            a.rig.wind = Wind.Blowing(new Vector2(-3.5f, .3f), .9f, 53);
            a.Step(PoseLib.Stance(), Vector2.zero, 60);
            foreach (var p in pieces)
            {
                var now = Points(p);
                Assert.Less(Vector3.Distance(now[pinned[p]], bind[p][pinned[p]]), .001f, p.name + " seam");
                Assert.Greater(now.Zip(bind[p], Vector3.Distance).Max(), .005f, p.name + " catches wind");
            }
            a.rig.SetFacing(-1, true);
            a.rig.SwingGust(new Vector2(5, -2));
            a.rig.wind = Wind.Blowing(new Vector2(0, -5));
            a.Step(PoseLib.Crouch(), Vector2.zero, 40);
            foreach (var p in pieces)
            {
                Assert.That(Points(p).All(v => float.IsFinite(v.x) && float.IsFinite(v.y)), p.name);
                Assert.GreaterOrEqual(Bottom(a.rs[p.name]), a.rig.groundY - .001f, p.name);
            }
        }

        [Test]
        public void WindASwingGustAndABlowDeflectTheClothAboveTheFloor()
        {
            using var a = new Lone("Akari cloth");
            var ground = a.rig.groundY;
            void Floor(string when)
            {
                foreach (var c in a.Paint.Chains)
                    for (int s = 0; s < c.Seams; s++)
                        foreach (var p in c.Drawn(s))
                            Assert.GreaterOrEqual(p.y, ground - .001f, $"{c.name} through the floor {when}");
            }
            void Run(Pose pose, int frames, string when)
            {
                for (int i = 0; i < frames; i++)
                {
                    a.rig.Apply(pose);
                    a.rig.Secondary(Dt, Vector2.zero);
                    Floor(when + " " + i);
                }
            }
            var pieces = a.Paint.Chains.ToArray();
            int[] first = new int[pieces.Length];
            for (int i = 1; i < pieces.Length; i++) first[i] = first[i - 1] + pieces[i - 1].Seams;
            float Moved(Vector2[] from, Vector2[] to, int piece, Vector2 dir) =>
                Enumerable.Range(first[piece], pieces[piece].Seams).Max(k => Vector2.Dot(to[k] - from[k], dir));

            Run(PoseLib.Stance(), 90, "settling");
            var calm = a.Tips();

            a.rig.wind = Wind.Blowing(new Vector2(3f, 0f), 0f, 7);
            Run(PoseLib.Stance(), 60, "in the wind");
            var windy = a.Tips();
            for (int i = 0; i < pieces.Length; i++)
            {
                Assert.Greater(Moved(calm, windy, i, Vector2.right), .01f, pieces[i].name + " blown downwind");
            }

            a.rig.wind = Wind.Calm;
            Run(PoseLib.Stance(), 120, "calming");
            calm = a.Tips();
            a.rig.SwingGust(new Vector2(-6f, 0f));
            Run(PoseLib.Stance(), 6, "in the gust");
            var gust = a.Tips();
            foreach (string n in new[] { "hair", "coat", "dress", "scarf" })
                Assert.Greater(Moved(calm, gust, System.Array.FindIndex(pieces, c => c.name == n), Vector2.left), .004f, n + " swept by the swing's gust");

            Run(PoseLib.Stance(), 120, "after the gust");
            var skirt = a.rs["Dress_Skirt"].GetComponent<MeshFilter>().sharedMesh;
            var still = skirt.vertices;
            calm = a.Tips();
            a.rig.Impulse(new Vector2(0f, 6f));
            for (int i = 0; i < 3; i++)
            {
                a.rig.Apply(PoseLib.Stance());
                a.rig.Secondary(0f, Vector2.zero);   // hit-stop: nothing moves, the blow is held
            }
            var held = skirt.vertices;
            Assert.Less(Enumerable.Range(0, still.Length).Max(i => (held[i] - still[i]).magnitude), 1e-5f, "the cloth holds still through hit-stop");
            Run(PoseLib.Stance(), 4, "after the blow");
            var jolted = a.Tips();
            Assert.Greater(Enumerable.Range(0, pieces.Length).Max(i => Moved(calm, jolted, i, Vector2.up)), .005f, "the held blow lands on the next tick");

            // crouched low in a downdraft, the hem lies on the floor and never under it: no painted pixel below the floor line
            // (a mesh's clear margin round its paint may dip under; it draws nothing)
            a.rig.wind = Wind.Blowing(new Vector2(0f, -4f), 1f, 11);
            Run(PoseLib.Crouch(), 90, "crouched");
            using (var shot = new Shot(a, new Vector2(0f, .6f), .9f))
            {
                shot.Take("crouched in a downdraft");
                int below = Mathf.FloorToInt(shot.Px(new Vector2(0f, ground - .004f)).y);
                for (int y = 0; y < Mathf.Min(below, Shot.Size); y++)
                    for (int x = 0; x < Shot.Size; x++)
                        if (!Shot.Background(shot.pixels[y * Shot.Size + x])) Assert.Fail($"paint under the floor at {x},{y} (floor row {below})");
            }

            // reset: every link back on its painted line, carried by its joint
            a.rig.ResetSoft();
            foreach (var c in a.Paint.Chains)
                for (int s = 0; s < c.Seams; s++)
                {
                    string seam = SeamName(c.name, s);
                    var (parent, points) = Psb.Chains[seam];
                    var drawn = c.Drawn(s);
                    for (int j = 0; j < points.Length; j++)
                        Assert.Less(Vector2.Distance(drawn[j], a.At(parent, points[j])), 1e-3f, $"{seam} point {j} after the reset");
                }
        }

        [Test]
        public void TheSameWindAndBlowsDrawTheSameFrames()
        {
            Vector3[][] Run()
            {
                using var a = new Lone("Akari determinism");
                a.rig.wind = Wind.Blowing(new Vector2(2f, .3f), 1f, 73);
                for (int i = 0; i < 120; i++)
                {
                    if (i == 30) a.rig.Impulse(new Vector2(3f, -2f));
                    if (i == 50) a.rig.SwingGust(new Vector2(-5f, 1f));
                    if (i == 70) a.rig.SetFacing(-1f, true);
                    a.rig.Apply(i < 60 ? PoseLib.Stance() : PoseLib.RunCycle(i / 60f, new Pose()));
                    a.rig.Secondary(Dt, i < 60 ? Vector2.zero : Vector2.right * 4.6f);
                }
                return Cloth.Concat(new[] { "Torso_Full", "Head", "Pauldron_Capelet" })
                    .Select(n => a.rs[n].GetComponent<MeshFilter>().sharedMesh.vertices).ToArray();
            }
            var one = Run();
            var two = Run();
            for (int m = 0; m < one.Length; m++)
                for (int v = 0; v < one[m].Length; v++)
                    Assert.Less((one[m][v] - two[m][v]).sqrMagnitude, 1e-12f, $"mesh {m} vertex {v}");
        }

        [Test]
        public void EveryClothRootStaysSewnOnThroughAFlipAndABlow()
        {
            using var a = new Lone("Akari seams");
            a.rig.Apply(PoseLib.Stance());
            var pieces = a.Paint.Chains.ToArray();
            bool[] swayed = new bool[pieces.Length];
            var rest = a.Tips();
            for (int frame = 0; frame < 120; frame++)
            {
                if (frame == 36) a.rig.SetFacing(-1f, true);
                if (frame == 50) a.rig.Impulse(new Vector2(3f, -2f));
                if (frame == 72) a.rig.wind = Wind.Blowing(new Vector2(2f, .3f), 1f, 73);
                a.rig.Secondary(Dt, Vector2.zero);
                var tips = a.Tips();
                int k = 0;
                for (int i = 0; i < pieces.Length; i++)
                {
                    var c = pieces[i];
                    for (int s = 0; s < c.Seams; s++, k++)
                    {
                        var (parent, points) = Psb.Chains[SeamName(c.name, s)];
                        var drawn = c.Drawn(s);
                        foreach (var p in drawn) Assert.False(float.IsNaN(p.x) || float.IsInfinity(p.y), c.name + " nonfinite at " + frame);
                        if (frame < 36 && (tips[k] - rest[k]).sqrMagnitude > 1e-6f) swayed[i] = true;
                        Assert.Less(Vector2.Distance(drawn[0], a.At(parent, points[0])), .002f, c.name + " root sewn on at " + frame);
                    }
                }
                foreach (var n in Cloth)
                    Assert.That(a.rs[n].GetComponent<MeshFilter>().sharedMesh.vertices.All(v => !float.IsNaN(v.x) && !float.IsNaN(v.y)), n);
            }
            Assert.That(swayed, Is.All.True, "every piece sways in the stance");
        }

        // ------------------------------------------------------------------------------------------------ the rig's side

        [Test]
        public void TintAlphaVisibilityOrderAndAGhostWorkOnThePainting()
        {
            using var a = new Lone("Akari tint");
            a.Step(PoseLib.Stance(), Vector2.zero, 20);
            var painted = a.rig.def.parts.Where(p => p.texture != null).ToArray();
            var block = new MaterialPropertyBlock();
            foreach (var p in painted)
                Assert.AreSame(Psb.Texture, a.rs[p.name].sharedMaterial.GetTexture("_MainTex"), p.name + " drawn in the PSB's paint");

            a.rig.SetAlpha(.4f);
            a.rig.Flash(Color.white, .8f);
            foreach (var p in painted)
            {
                a.rs[p.name].GetPropertyBlock(block);
                Assert.That(block.GetVector("_Color").w, Is.EqualTo(.4f).Within(1e-4f), p.name + " alpha");
                Assert.That(block.GetFloat("_Flash"), Is.EqualTo(p.role == PartRole.Eye ? 0f : .8f).Within(1e-4f), p.name + " flash (her eye unflashed)");
            }
            a.rig.SetAlpha(1f);

            a.rig.SetVisible(false);
            Assert.That(a.rig.Renderers.All(r => !r.enabled), "hidden");
            a.rig.SetVisible(true);
            Assert.That(a.rig.Renderers.All(r => r.enabled), "shown");

            var before = a.rig.Renderers.ToDictionary(r => r, r => r.sortingOrder);
            a.rig.SetBaseOrder(a.rig.baseOrder + 200);
            foreach (var kv in before) Assert.AreEqual(kv.Value + 200, kv.Key.sortingOrder, kv.Key.name);

            var ghost = a.rig.Snapshot(Color.red, 50);
            try
            {
                var copies = ghost.GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name);
                foreach (var p in painted)
                {
                    var live = a.rs[p.name].GetComponent<MeshFilter>().sharedMesh;
                    var copy = copies[p.name].GetComponent<MeshFilter>().sharedMesh;
                    if (p.skinned) Assert.AreNotSame(live, copy, p.name + " frozen in a copy");
                    Assert.AreSame(Psb.Texture, copies[p.name].sharedMaterial.GetTexture("_MainTex"), p.name + " ghost paint");
                }
                var frozen = Cloth.ToDictionary(n => n, n => copies[n].GetComponent<MeshFilter>().sharedMesh.vertices);
                a.rig.wind = Wind.Blowing(new Vector2(4f, 0f), 1f, 3);
                a.Step(PoseLib.RunCycle(.3f, new Pose()), Vector2.right * 4f, 30);
                foreach (var n in Cloth)
                    CollectionAssert.AreEqual(frozen[n], copies[n].GetComponent<MeshFilter>().sharedMesh.vertices, n + " ghost stays still");
            }
            finally { Object.DestroyImmediate(ghost); }
        }

        // knock-outs from the usual blow to a launch, a steep pop and low shoves: each ragdoll falls its own way (a seated fold, a sprawl)
        [TestCase(1.4f, .8f)]
        [TestCase(3.4f, 2.8f)]
        [TestCase(.5f, 1.9f)]
        [TestCase(2.6f, .2f)]
        [TestCase(2.6f, .3f)]
        [TestCase(2.8f, .2f)]
        [TestCase(3.2f, .2f)]
        [TestCase(1.2f, .3f)]
        public void AShadeAndAKnockoutDrawThePsbPaintingAboveTheFloor(float kbX, float kbY)
        {
            var root = new GameObject("Akari PSB fight");
            var previousMode = Physics2D.simulationMode;
            var previousClock = GameFeel.ManualClock;
            try
            {
                var fight = new FightBuilder(root.transform, 4242, manualClock: true);
                fight.AddGround();
                var akari = fight.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
                var kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var context = fight.Build(); context.SimulateVisuals = true; context.Begin();
                akari.ResetForRound(4, -1); akari.BeginFight();
                kage.ResetForRound(-7, 1); kage.BeginFight();
                void Step(int frames) { for (int i = 0; i < frames; i++) fight.Loop.StepHeadless(); }
                Step(30);
                var paint = akari.rig.Painting as AkariPsbMotion;
                Assert.NotNull(paint, "the fight draws her PSB painting");

                var shade = AkariShade.Make(akari, AkariShade.Kind.Clone, akari.Pos + Vector2.left * 1.6f, akari.facing, 600, 1f);
                var drawn = shade.GetComponentsInChildren<MeshRenderer>();
                Assert.GreaterOrEqual(drawn.Count(r => r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex") && r.sharedMaterial.GetTexture("_MainTex") == Psb.Texture), Psb.Layers.Count,
                    "a shade is her PSB painting, frozen");
                Assert.That(drawn.Where(r => r.name == "Torso_Full").Select(r => r.bounds.center.x).Single(), Is.EqualTo(akari.Pos.x - 1.6f).Within(.6f), "at the shade's place");

                akari.health = 1f;
                var blow = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(kbX, kbY) };
                akari.ReceiveHit(new HitInfo { attacker = kage, w = blow, dmg = blow.dmg,
                    kb = new Vector2(blow.kb.x * Mathf.Sign(akari.Pos.x - kage.Pos.x), blow.kb.y), contact = akari.Pos + Vector2.up, moveId = "test", window = -1 });
                Assert.AreEqual(FState.KO, akari.state);
                bool fell = false;
                string[] body = { "Torso_Full", "Head", "Leg_Near_Upper", "Leg_Near_Lower", "Boot_Near", "Leg_Far_Upper", "Leg_Far_Lower", "Boot_Far" };
                var rs = akari.rig.Renderers.ToDictionary(r => r.name);
                float scale = Mathf.Abs(akari.rig.transform.lossyScale.y);
                for (int i = 0; i < 200; i++)
                {
                    Step(1);
                    if (akari.FallBody(B.Hips) == null) continue;
                    fell = true;
                    if (i < 30) continue;   // the painting eases onto the bodies over its first frames
                    float ground = akari.rig.groundY;
                    foreach (var n in body)
                        Assert.GreaterOrEqual(Bottom(rs[n]), ground - .03f * scale, $"{n} through the floor at {i}");
                    // her fans fold and lie on the floor beside her fists, never through it
                    foreach (var r in rs.Values.Where(r => r.name.StartsWith("fan") && r.enabled && !r.name.Contains("ribbon") && !r.name.Contains("tassel")))
                        if (Bottom(r) < ground - .02f * scale)
                        {
                            var hand = rs[r.name.StartsWith(AkariFans.Near) ? "Hand_Near" : "Hand_Far"].bounds;
                            string sh = r.name.StartsWith(AkariFans.Near) ? "ArmNU" : "ArmFU";
                            B hiddenHand = r.name.StartsWith(AkariFans.Near) ? B.HandN : B.HandF, hiddenSh = r.name.StartsWith(AkariFans.Near) ? B.ArmNU : B.ArmFU;
                            Assert.Fail($"{r.name} through the floor at {i}: bottom {Bottom(r):F3} ground {ground:F3}; painted fist {hand.min.y:F3}..{hand.max.y:F3} at {hand.center}, " +
                                $"shoulder {paint.PaintNode(sh).position}, chest {paint.PaintNode("Chest").position}, hips {paint.PaintNode("Hips").position}; " +
                                $"hidden fist {akari.rig.Bone(hiddenHand).position}, shoulder {akari.rig.Bone(hiddenSh).position}, hips {akari.rig.Bone(B.Hips).position}; " +
                                $"rig {akari.rig.transform.position} x{akari.rig.transform.lossyScale}, fan at {r.bounds.center} {r.bounds.size}");
                        }
                    Vector2 painted = paint.PaintNode("Hips").position, hidden = akari.rig.Bone(B.Hips).position;
                    Vector2 offset = (Vector2)akari.rig.Bone(B.Hips).TransformVector(Psb.Joints["Hips"].head - akari.rig.def.pivot[(int)B.Hips]);
                    // within a hand of the bodies: the painting is lifted clear of the floor by its own outline, not the bodies' capsules
                    Assert.Less(Vector2.Distance(painted, hidden + offset), .2f * scale, $"the painting lies where her bodies fell at {i}");
                }
                Assert.True(fell, "she fell as a ragdoll");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Physics2D.simulationMode = previousMode;
                GameFeel.ManualClock = previousClock;
            }
        }

        // ------------------------------------------------------------------------------------------------ motion

        [Test]
        public void BothFansStayInTheirFistsOffTheFloorAndSnapOpenOnTheirCutsThroughTheWaltz()
        {
            using var a = new Lone("Akari waltz");
            AkariAbilities.Register();
            var move = AkariAbilities.PetalWaltzMove;
            a.fighter.move = move;
            a.fighter.state = FState.Attack;
            var start = PoseLib.Stance();
            var pose = new Pose();
            float gathered = 999f, flung = 0f, closing = 0f;
            int torso = a.rs["Torso_Full"].sortingOrder;
            for (int i = 0; i <= move.total + 20; i++)
            {
                if (i == move.total) a.fighter.state = FState.Idle;
                a.fighter.moveFrame = Mathf.Min(i, move.total);
                if (i < move.total) { move.Evaluate(a.rig.def, i, start, pose); a.rig.Apply(pose); }
                else a.rig.Apply(PoseLib.Stance());
                a.rig.Secondary(Dt, Vector2.zero);
                foreach (bool near in new[] { false, true })
                {
                    string side = near ? AkariFans.Near : AkariFans.Far, hand = near ? "HandN" : "HandF";
                    Vector2 pivot = a.rs[side + "_pivot"].transform.position;
                    Assert.Less(Vector2.Distance(a.At(hand, Psb.Grips[hand].fanPivot), pivot), .002f, $"{side} pivot in its fist at {i}");
                    var fist = a.rs[near ? "Hand_Near" : "Hand_Far"].bounds;
                    fist.Expand(.06f);
                    Assert.True(fist.Contains(new Vector3(pivot.x, pivot.y, fist.center.z)), $"{side} pivot within its painted fist at {i}");
                    foreach (var r in a.rs.Values.Where(r => r.name.StartsWith(side + "_") && !r.name.Contains("ribbon") && !r.name.Contains("tassel")))
                        Assert.That(Bottom(r), Is.GreaterThanOrEqualTo(a.rig.groundY - .003f), $"{r.name} below the floor at {i}");
                }
                foreach (var name in new[] { "Arm_Far_Upper", "Arm_Far_Fore", "Hand_Far", "fanF_pivot" })
                    Assert.Less(a.rs[name].sortingOrder, torso, $"{name} behind her chest at frame {i}");
                Assert.Greater(a.rs["Hand_Near"].sortingOrder, torso);
                if (i == 9) gathered = Mathf.Max(Spread(a.rs, "fanN"), Spread(a.rs, "fanF"));
                if (i == 19)
                {
                    flung = Spread(a.rs, "fanN");
                    Assert.Greater(a.rs["Hand_Far"].bounds.center.x, a.rs["Torso_Full"].bounds.center.x,
                        "far fist stays poised in front during the lead cut");
                }
                if (i == 28)
                    Assert.Greater(a.rs["Hand_Near"].bounds.min.y, a.rs["Hand_Far"].bounds.max.y,
                        "the waiting lead hand clears the backhand");
                if (i == 49) closing = Mathf.Min(Spread(a.rs, "fanN"), Spread(a.rs, "fanF"));
            }
            Assert.Less(gathered, 75f, "both fans gathered shut in the wind-up");
            Assert.Greater(flung, 115f, "lead fan open on the horizontal cut");
            Assert.Greater(closing, 115f, "both fans open on the closing cut");
        }

        [Test]
        public void StandingRunningAndLandingPlantThePaintedSoles()
        {
            using var a = new Lone("Akari soles");
            a.fighter.state = FState.Idle;
            a.Step(PoseLib.Stance(), Vector2.zero, 30);
            Assert.That(a.Sole("Boot_Near", "FootN"), Is.EqualTo(a.rig.groundY).Within(.006f), "near sole at rest");
            Assert.That(a.Sole("Boot_Far", "FootF"), Is.EqualTo(a.rig.groundY).Within(.006f), "far sole at rest");
            var gait = new Pose();
            a.fighter.state = FState.Run;
            int near = 0, far = 0;
            for (int frame = 0; frame < 60; frame++)
            {
                PoseLib.RunCycle(frame / 60f, gait);
                a.rig.Apply(gait);
                a.rig.Secondary(Dt, Vector2.right * 4.6f);
                if (gait.target[(int)Limb.LegN].y <= .1301f) { Assert.That(a.Sole("Boot_Near", "FootN"), Is.EqualTo(a.rig.groundY).Within(.004f), "near contact " + frame); near++; }
                if (gait.target[(int)Limb.LegF].y <= .1301f) { Assert.That(a.Sole("Boot_Far", "FootF"), Is.EqualTo(a.rig.groundY).Within(.004f), "far contact " + frame); far++; }
            }
            Assert.That(Mathf.Min(near, far), Is.Positive);
            a.rig.Apply(PoseLib.PreLand());
            a.fighter.state = FState.Land;
            a.rig.Secondary(Dt, Vector2.zero);
            Assert.That(a.Sole("Boot_Near", "FootN"), Is.EqualTo(a.rig.groundY).Within(.004f), "near sole lands");
            Assert.That(a.Sole("Boot_Far", "FootF"), Is.EqualTo(a.rig.groundY).Within(.004f), "far sole lands");
        }

        [Test]
        public void TheDashSweepsBothFansBackHalfOpenLikeWings()
        {
            using var a = new Lone("Akari dash");
            a.fighter.state = FState.Dash;
            a.Step(PoseLib.DashFwd(), Vector2.right * 9f, 40);
            foreach (string side in new[] { AkariFans.Near, AkariFans.Far })
            {
                Assert.That(Spread(a.rs, side), Is.InRange(40f, 100f), side + " half open");
                var fan = a.rs[side + "_pivot"].transform.parent;
                Vector2 axis = fan.TransformVector(Vector3.right).normalized;
                Assert.Less(axis.x, -.6f, side + " trails behind");
                Assert.Less(fan.position.y, a.rs[side == AkariFans.Near ? "Arm_Near_Upper" : "Arm_Far_Upper"].transform.parent.position.y, side + " below its shoulder");
            }
        }

        [Test]
        public void EachFanIsInItsOwnFistFromTheFirstFrameAndTheNearLeafClearsHerFace()
        {
            using var a = new Lone("Akari first frame");
            void Check(string when)
            {
                foreach (bool near in new[] { false, true })
                {
                    string side = near ? AkariFans.Near : AkariFans.Far, hand = near ? "HandN" : "HandF";
                    Vector2 pivot = a.rs[side + "_pivot"].transform.position;
                    Assert.Less(Vector2.Distance(a.At(hand, Psb.Grips[hand].fanPivot), pivot), .002f, $"{side} in its fist {when}");
                    Assert.Greater(pivot.y, a.rig.groundY + .3f, $"{side} held up, not at her feet {when}");
                }
                Assert.Greater(Vector2.Distance(a.rs["fanN_pivot"].transform.position, a.rs["fanF_pivot"].transform.position), .14f, "one fan in each hand, apart " + when);
                Vector2 face = a.At("Head", Psb.Face);
                Vector2 at = a.rs["fanN_pivot"].transform.position, to = face - at;
                Vector2 g0 = a.rs["fanN_guard0"].transform.TransformVector(Vector3.right), g1 = a.rs["fanN_guard1"].transform.TransformVector(Vector3.right);
                bool between = Vector2.Angle(to, g0) + Vector2.Angle(to, g1) <= Vector2.Angle(g0, g1) + .5f;
                Assert.False(between && to.magnitude < AkariFans.Radius * 1.05f, "the near leaf covers her face " + when);
            }
            Check("before the first tick");
            a.Step(PoseLib.Stance(), Vector2.zero, 40);
            Check("at rest");
        }

        [Test]
        public void EveryRendererStaysWithinThePaintedReachThroughATurn()
        {
            using var a = new Lone("Akari turn");
            var names = a.rig.def.parts.Select(p => p.name).ToHashSet();
            for (int i = 0; i < 48; i++)
            {
                if (i == 18) a.rig.SetFacing(-1f, true);
                a.Step(PoseLib.Stance(), Vector2.zero, 1);
                Vector2 centre = a.At("Chest", Vector2.Lerp(a.Head("Chest"), a.Head("Head"), .5f));
                foreach (var r in a.root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled) continue;
                    Assert.That(names, Does.Contain(r.name.Replace("_Rim", "")), "only Akari's own painting draws");
                    var b = r.bounds;
                    float reach = r.name.StartsWith("fan") ? 2.1f : 1.65f;
                    Vector2 far = new(Mathf.Abs(b.center.x - centre.x) + b.extents.x, Mathf.Abs(b.center.y - centre.y) + b.extents.y);
                    Assert.Less(far.magnitude, reach, $"{r.name} frame {i}");
                }
            }
        }

        [Test]
        public void PaintedSeamsAreClosedAtRestRunApexAttackAndTurn()
        {
            using var a = new Lone("Akari silhouette");
            var f = a.fighter;
            f.move = new MoveDef("review", "review", 44);
            f.move.hits.Add(new HitWindow { from = 13, to = 17, strikeVector = StrikeVector.Mid });
            using var shot = new Shot(a, new Vector2(0f, .85f), 1.2f);
            void Inspect(string pose) { shot.Take(pose); BodySeams(shot, a); }

            f.state = FState.Idle;
            a.Step(PoseLib.Stance(), Vector2.zero, 36); Inspect("rest");
            f.state = FState.Run;
            a.Step(PoseLib.RunCycle(1.2f, new Pose()), Vector2.right * 4.6f, 12); Inspect("run");
            f.state = FState.Air;
            a.Step(PoseLib.JumpApex(), Vector2.zero, 6); Inspect("apex");
            f.state = FState.Attack;
            a.Step(PoseLib.Crouch(), Vector2.zero, 15, 0); Inspect("sweep");
            a.Step(PoseLib.Crouch(), Vector2.zero, 4, 15);
            a.rig.SetFacing(-1f, true);
            a.Step(PoseLib.Crouch(), Vector2.zero, 3, 19); Inspect("turn");
            f.state = FState.Idle;
            a.Step(PoseLib.Stance(), Vector2.zero, 60); Inspect("turn settled");
        }
    }
}
