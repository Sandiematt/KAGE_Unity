using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Raikon redrawn on the SVG rig pipeline (SAN-71 redesign; the Husk's HollowHuskSvgTests with Raikon's table). Seams: the cut
    /// file <c>Resources/Art/SvgRig/Raikon.txt</c> (<see cref="SvgRigData"/>), the catalog's <c>raikon</c> entry → his
    /// <see cref="IPartSet.Build"/> → the <see cref="RigDef"/>, and that rig built on a real <see cref="FighterRig"/>. The independent
    /// sources of truth are the owner's files (their hash), Kage's own skeleton (<c>KageModel.Build(Look.Kage)</c>), the trace's seven
    /// colours, the hit line of SAN-107 and the ticket's split of rigid and moving parts.
    /// </summary>
    public class RaikonSvgTests
    {
        const string Id = "raikon";

        static SvgRigData Data => SvgRigData.Load(RaikonPartSet.Resource);

        static RigDef Rig()
        {
            var c = CharacterCatalog.Get(Id);
            return CharacterCatalog.PartSet(c.partSet).Build(c);
        }

        static PartDef Part(RigDef r, string name)
        {
            var p = r.parts.SingleOrDefault(q => q.name == name);
            Assert.IsNotNull(p, "no part " + name);
            return p;
        }

        static IEnumerable<Vector2> Drawn(PartDef p) => p.polys.SelectMany(q => q.pts);

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // ---- the cut ----

        [Test]
        public void TheCutIsFreshForTheSvgThePaintingTheConfigAndTheTool()
        {
            var d = Data;
            foreach (var (_, path) in d.sources)
                Assert.IsTrue(File.Exists(Path.Combine(ProjectRoot, path)), "missing input " + path);
            Assert.IsTrue(d.sources.Any(s => s.path == "Tools/raikon_art/original/Raikon.svg"), "cut from the owner's SVG");
            Assert.IsTrue(d.sources.Any(s => s.path == "Tools/raikon_art/original/Raikon.png"), "silhouette, hair, fur and face tones from the owner's painting");
            Assert.IsTrue(d.sources.Any(s => s.path == "Tools/svg_art/svg_rig.py"), "by the shared SVG rig tool");
            Assert.AreEqual(d.hash, d.InputHash(ProjectRoot), "the cut is stale: run  python Tools/svg_art/svg_rig.py Tools/raikon_art/rig.json");
        }

        [Test]
        public void EveryCutPolygonIsClosedSimpleAndBiggerThanASpeck()
        {
            var d = Data;
            Assert.Greater(d.speck, 0f);
            int n = 0;
            foreach (var r in d.regions.Values)
                foreach (var (tone, pts) in r.polys)
                {
                    string what = r.name + " " + tone + " #" + n++;
                    Assert.IsTrue(d.tones.Contains(tone), what + ": unknown tone");
                    Assert.GreaterOrEqual(pts.Length, 3, what);
                    float area = Mathf.Abs(MeshKit.SignedArea(pts));
                    Assert.GreaterOrEqual(area, d.speck * 0.5f, what + ": a speck");
                    for (int i = 0; i < pts.Length; i++)
                        Assert.Greater((pts[i] - pts[(i + 1) % pts.Length]).magnitude, 0.01f, what + ": repeated point " + i);
                    Assert.IsFalse(SmoothShapeTests.SelfCrosses(pts, out int a, out int b), what + ": edge " + a + " crosses edge " + b);
                    var tris = MeshKit.Triangulate(pts);
                    float sum = 0f;
                    for (int i = 0; i < tris.Count; i += 3) sum += Mathf.Abs(MeshKit.SignedArea(new[] { pts[tris[i]], pts[tris[i + 1]], pts[tris[i + 2]] }));
                    Assert.AreEqual(area, sum, area * 0.01f + 0.05f, what + ": the triangles do not cover the shape");
                }
            Assert.Greater(n, 1500, "the trace's shading planes, finely cut: not a few blocks");
        }

        // ---- the character ----

        [Test]
        public void RaikonIsInTheCatalogWithHisJsBuildScaleAndTheTachi()
        {
            var def = CharacterCatalog.Get(Id);
            Assert.IsNotNull(def);
            Assert.AreEqual("raikon", def.partSet);
            Assert.AreEqual(1.24f, def.bodyScale, 1e-4f);
            Assert.AreEqual(WeaponFamilies.Tachi, def.family);
            Assert.AreEqual(RaikonPartSet.PaintedBladeLength, def.bladeLength, "his hit line is still his painted blade (SAN-107)");
        }

        [Test]
        public void ArtNeverMovesAGameplayJoint()
        {
            var kage = KageModel.Build(KageModel.Look.Kage);
            var r = Rig();
            for (int i = 0; i < (int)B.COUNT; i++)
            {
                Assert.AreEqual(kage.pivot[i], r.pivot[i], ((B)i) + " pivot");
                Assert.AreEqual(kage.parent[i], r.parent[i], ((B)i) + " parent");
            }
            Assert.AreEqual(kage.hurt.Count, r.hurt.Count);
            for (int i = 0; i < kage.hurt.Count; i++)
            {
                Assert.AreEqual(kage.hurt[i].bone, r.hurt[i].bone);
                Assert.AreEqual(kage.hurt[i].local, r.hurt[i].local);
                Assert.AreEqual(kage.hurt[i].radius, r.hurt[i].radius);
            }
            Assert.AreEqual(kage.fistLocal, r.fistLocal);
            Assert.AreEqual(kage.footTipLocal, r.footTipLocal);
            Assert.AreEqual(kage.heelLocal, r.heelLocal);
            Assert.AreEqual(kage.hiltLocal, r.hiltLocal);
            Assert.AreEqual(kage.bladeBindAngle, r.bladeBindAngle);
            Assert.AreEqual(kage.bladeBaseLocal, r.bladeBaseLocal);
            Assert.AreEqual(kage.bladeTipLocal, r.bladeTipLocal);
        }

        [Test]
        public void RaikonStandsOnTheGroundAndIsAsTallAsTheSkeletonAllows()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in Rig().parts)
                foreach (var v in Drawn(p)) { lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); }
            Assert.AreEqual(0f, lo, 0.03f, "boot soles on the ground");
            Assert.That(hi, Is.InRange(1.95f, 2.6f), "top of the hat's bow and the ponytail");
        }

        static readonly (string part, B bone)[] Bones =
        {
            ("Hat", B.Head), ("Head", B.Head), ("Eye", B.Head), ("Ponytail", B.Head), ("Ribbons", B.Head),
            ("Tassel1", B.Head), ("Tassel2", B.Head), ("Tassel3", B.Head),
            ("Torso", B.Chest), ("Fur", B.Chest), ("Cape", B.Chest), ("Rope", B.Chest), ("ChestTassel", B.Chest),
            ("Skirt", B.Hips), ("Apron", B.Hips), ("Cord", B.Hips), ("Hem", B.Hips),
            ("SodeN", B.ArmNU), ("ArmN_Upper", B.ArmNU), ("ArmN_Fore", B.ArmNL), ("HandN", B.HandN),
            ("SodeF", B.ArmFU), ("ArmF_Upper", B.ArmFU), ("ArmF_Fore", B.ArmFL), ("HandF", B.HandF),
            ("ThighN", B.LegNU), ("ShinN", B.LegNL), ("BootN", B.FootN),
            ("ThighF", B.LegFU), ("ShinF", B.LegFL), ("BootF", B.FootF),
            ("Tachi_Hilt", B.Sword), ("Tachi_Blade", B.Sword),
        };

        [Test]
        public void EveryPartRidesTheBoneItsPieceBelongsTo()
        {
            var rig = Rig();
            foreach (var (part, bone) in Bones) Assert.AreEqual(bone, Part(rig, part).bone, part);
            CollectionAssert.AreEquivalent(Bones.Select(b => b.part), rig.parts.Select(p => p.name), "exactly these parts");
            // Both forearms and fists come forward with the tachi. The far shoulder stays behind the chest.
            foreach (var p in rig.parts.Where(q => q.bone is B.ArmFL or B.ArmNL or B.HandF or B.HandN or B.Sword))
                Assert.IsTrue(p.swordLayer, p.name + " is on the sword layer");
            // drawn where its bone is: each limb part holds its bone's pivot or lies within a hand's width of it
            foreach (var name in new[] { "ThighN", "ShinN", "BootN", "ArmN_Upper", "ArmN_Fore", "HandN", "HandF", "Head", "Torso", "Skirt" })
            {
                var p = Part(rig, name);
                Vector2 pivot = rig.pivot[(int)p.bone];
                bool inside = p.polys.Any(q => Inside(q.pts, pivot));
                float near = Drawn(p).Min(v => (v - pivot).magnitude);
                Assert.IsTrue(inside || near < 0.12f, name + " is drawn away from its bone (" + near + ")");
            }
            // the rope belt sits at the waist, across the trunk
            var belt = Drawn(Part(rig, "Rope")).ToArray();
            Assert.IsTrue(belt.Min(v => v.y) < rig.pivot[(int)B.Chest].y + 0.05f && belt.Max(v => v.y) > rig.pivot[(int)B.Chest].y, "the belt is at the waist");
            Assert.IsTrue(belt.Min(v => v.x) < rig.pivot[(int)B.Chest].x && belt.Max(v => v.x) > rig.pivot[(int)B.Chest].x, "the belt crosses the trunk");
        }

        // ---- rigid from the SVG, moving parts flow as Kage's hair does ----

        static readonly (string name, ChainFeel feel)[] Soft =
        {
            ("Cape", SoftPresets.Cape), ("Ponytail", SoftPresets.Hair), ("Ribbons", SoftPresets.Strip), ("Fur", SoftPresets.Fur),
            ("Tassel1", SoftPresets.Tassel), ("Tassel2", SoftPresets.Tassel), ("Tassel3", SoftPresets.Tassel),
            ("ChestTassel", SoftPresets.Tassel), ("Cord", SoftPresets.Tassel),
            ("Apron", SoftPresets.Tails), ("Hem", SoftPresets.Tails), ("Skirt", SoftPresets.Plates),
        };

        [Test]
        public void HairCapeTasselsFurSkirtAndHangingClothAreOnSpringChainsAndTheArmourIsRigid()
        {
            var rig = Rig();
            foreach (var (name, feel) in Soft)
            {
                var p = Part(rig, name);
                Assert.AreEqual(SoftKind.Flow, p.soft, name + " flows as Kage's hair does");
                Assert.IsTrue(p.chains == null || p.chains.Count == 0, name + ": no chains drawn by hand");
                // tied on at the piece itself: its root lies on (or within a hand's width of) what is drawn
                float near = Drawn(p).Min(v => (v - p.flowRoot).magnitude);
                Assert.Less(near, 0.12f, name + " is tied on away from its own drawing (" + near + ")");
                Assert.AreEqual(feel, p.chainFeel, name + " uses its preset");
                Assert.IsNull(p.rimPts, p.name + ": a soft part carries its painted outline, not a fixed rim that would not bend");
            }
            CollectionAssert.AreEquivalent(Soft.Select(s => s.name), rig.parts.Where(p => p.soft != SoftKind.None).Select(p => p.name),
                "the hat, head, armour, sode, arms, hands, belt, legs, boots and tachi do not hang");
            Assert.IsFalse(rig.scarf);
            Assert.IsFalse(rig.softCoat, "no Kage coat cloth");
        }

        [Test]
        public void ItIsPaintedInItsCutsOwnColours()
        {
            var rig = Rig();
            var style = RaikonArt.Style;
            // the trace's seven, then the re-cut's graphite, oxide, vermilion, copper and copper light (rig.json's paint colours)
            var trace = new[] { "#010000", "#1E1218", "#39222A", "#8A6C73", "#D2B5B7", "#F9EEEF", "#C7181F",
                                "#363843", "#751C2B", "#F4534A", "#C17A58", "#F1B994" }.Select(KMath.Hex).ToList();
            CollectionAssert.IsSubsetOf(Data.tones, style.tones.Keys, "every tone the cut paints with has a colour");
            CollectionAssert.AreEquivalent(trace, style.tones.Values, "the style is the trace's palette, colour for colour");
            var far = trace.Select(style.far).ToList();
            foreach (var p in rig.parts)
            {
                Assert.IsNotNull(p.polys, p.name + " is cut from the trace");
                Assert.IsNotEmpty(p.polys, p.name);
                var allowed = Data.parts.Single(s => s.name == p.name).far ? far : trace;
                foreach (var (_, col) in p.polys)
                    Assert.IsTrue(allowed.Contains(col), p.name + " has a colour outside its palette: " + col);
            }
            Assert.AreEqual(RaikonArt.Rim, rig.rimColor, "the crimson back-light");
            Assert.AreEqual(RaikonArt.EyeGlow, Part(rig, "Eye").glow, 1e-6f, "the red eye glows");
            Assert.AreEqual(PartRole.Eye, Part(rig, "Eye").role);
            Assert.AreEqual(RaikonArt.BladeGlow, Part(rig, "Tachi_Blade").glow, 1e-6f, "the tachi glows");
            // far parts are one step darker along the trace's palette, never lighter
            for (int i = 0; i < trace.Count; i++)
                Assert.LessOrEqual(far[i].grayscale, trace[i].grayscale + 1e-6f, "far is darker: " + trace[i]);
        }

        [Test]
        public void TheFaceHatHairAndFurCarryThePaintingsDetail()
        {
            var rig = Rig();
            var style = RaikonArt.Style;
            int Count(string part, params string[] tones) => Part(rig, part).polys.Count(q => tones.Any(t => style.tones[t] == q.col));
            // the face is the painting's: a black profile with its lit edge (the trace merges it with the canvas)
            Assert.Greater(Count("Head", "Mauve", "Pale", "Cloth", "Crimson"), 3, "the face's lit profile");
            // the hair and fur are strands, not the trace's black specks: after the base layer (the outline, in ink, cut cell by cell)
            // come the tone islands; an ink island under 30 SVG px^2 is a speck (the trace's hair had dozens)
            var ink = style.tones["Ink"];
            float speck = 30f * (0.688f / 400f) * (0.688f / 400f);
            foreach (var part in new[] { "Ponytail", "Fur" })
            {
                var polys = Part(rig, part).polys;
                int k0 = polys.FindIndex(q => q.col != ink);
                Assert.Greater(k0, 0, part + ": its outline first");
                int specks = polys.Skip(k0).Count(q => q.col == ink && Mathf.Abs(MeshKit.SignedArea(q.pts)) < speck);
                Assert.Less(specks, 10, part + " has no black specks");
                float light = polys.Where(q => q.col == style.tones["Pale"] || q.col == style.tones["White"]).Sum(q => Mathf.Abs(MeshKit.SignedArea(q.pts)));
                Assert.Greater(light, 0f, part + " is white");
            }
            Assert.Greater(Count("Hat", "Crimson"), 10, "the hat's red veins and brim");
        }

        [Test]
        public void TheFarArmIsTheSwordArmAndCarriesItsOwnShoulderPlate()
        {
            var data = Data;
            foreach (var (part, region) in new[] { ("ArmF_Upper", "ArmN_Upper"), ("SodeF", "SodeN"), ("ArmF_Fore", "ArmN_Fore"), ("ThighF", "ThighN"), ("ShinF", "ShinN"), ("BootF", "BootN") })
            {
                var spec = data.parts.Single(p => p.name == part);
                Assert.AreEqual(region, spec.region, part + " is the near piece");
                Assert.IsTrue(spec.far, part + " one step darker");
            }
            var hand = data.parts.Single(p => p.name == "HandF");
            Assert.AreEqual("Gauntlet", hand.region, "the sword hand uses the complete glove, clear of the apron");
            Assert.IsTrue(hand.far);
            CollectionAssert.IsSubsetOf(new[] { "Graphite", "Crimson", "Vermilion" },
                data.regions[hand.region].polys.Select(p => p.tone), "the plate and its lit trim distinguish the far fist");
            var near = data.parts.Single(p => p.name == "HandN");
            Assert.AreEqual(hand.region, near.region, "the free glove must not carry a fragment of the hilt");
            Assert.IsFalse(near.far);
            var rig = Rig();
            Assert.Less(Part(rig, "SodeF").order, Part(rig, "Torso").order, "the far sode is behind the trunk");
            Assert.Less(Part(rig, "ArmF_Upper").order, Part(rig, "SodeF").order + 1);
        }

        [Test]
        public void TheTachiIsThePaintedBladeOnTheSwordBoneAndItsTipEndsTheHitLine()
        {
            var rig = Rig();
            Assert.AreEqual(B.HandF, rig.parent[(int)B.Sword], "the sword bone hangs from the hand");
            Vector2 pivot = rig.pivot[(int)B.Sword];
            Vector2 baseAt = pivot + rig.bladeBaseLocal;
            Vector2 along = (rig.bladeTipLocal - rig.bladeBaseLocal).normalized;
            // the painted tip, the furthest drawn point along the blade's axis, is where the hit line ends
            float tip = Drawn(Part(rig, "Tachi_Blade")).Max(v => Vector2.Dot(v - baseAt, along));
            Assert.AreEqual(RaikonPartSet.PaintedBladeLength, tip, 0.015f, "the drawn tip on the end of the hit line");
            // and the blade lies on the hit line: its middle within the blade's breadth
            float mid = RaikonPartSet.PaintedBladeLength * 0.5f;
            Vector2 m = baseAt + along * mid;
            Assert.Less(Drawn(Part(rig, "Tachi_Blade")).Min(v => (v - m).magnitude), 0.03f, "the blade runs along the hit line");
            // Fighter.ApplyGrip uses the heavy grip for Raikon. The rear fist can slide all
            // the way to the pommel, along the handle axis (before the blade curves).
            var hilt = Part(rig, "Tachi_Hilt");
            Vector2 axis = KMath.Dir(rig.bladeBindAngle);
            for (int i = 0; i <= 12; i++)
            {
                float offset = Mathf.Lerp(Pose.HeavySpacing, Pose.HeavyPommel, i / 12f);
                Assert.IsTrue(hilt.polys.Any(q => Inside(q.pts, pivot + axis * offset)), $"no handle under rear fist at {offset}");
            }
        }

        // ---- on a real rig: the limbs stay joined in every pose ----

        static readonly (string a, string b, B joint)[] Joints =
        {
            ("ThighN", "ShinN", B.LegNL), ("ShinN", "BootN", B.FootN),
            ("ThighF", "ShinF", B.LegFL), ("ShinF", "BootF", B.FootF),
            ("ArmN_Upper", "ArmN_Fore", B.ArmNL), ("ArmN_Fore", "HandN", B.HandN),
            ("ArmF_Upper", "ArmF_Fore", B.ArmFL), ("ArmF_Fore", "HandF", B.HandF),
            ("SodeN", "ArmN_Upper", B.ArmNU), ("Skirt", "ThighN", B.LegNU),
        };

        static readonly (string name, System.Func<Pose> make)[] Poses =
        {
            ("bind", PoseLib.Ref), ("stance", PoseLib.Stance), ("crouch", PoseLib.Crouch), ("guard", PoseLib.Block),
            ("hurt high", PoseLib.HurtHigh), ("hurt body", PoseLib.HurtBody), ("deep landing", PoseLib.LandDeep),
            ("dash", PoseLib.DashFwd), ("tumble", PoseLib.Tumble), ("lying", PoseLib.Lie),
        };

        static Vector2[] Triangles(GameObject rig, string part)
        {
            var mf = rig.GetComponentsInChildren<MeshFilter>().First(m => m.name == part);
            var v = mf.sharedMesh.vertices;
            var t = mf.sharedMesh.triangles;
            var r = new Vector2[t.Length];
            for (int i = 0; i < t.Length; i++) r[i] = mf.transform.TransformPoint(v[t[i]]);
            return r;
        }

        static bool Covered(Vector2[] tris, Vector2 q)
        {
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                Vector2 a = tris[i], b = tris[i + 1], c = tris[i + 2];
                float d1 = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
                float d2 = (c.x - b.x) * (q.y - b.y) - (c.y - b.y) * (q.x - b.x);
                float d3 = (a.x - c.x) * (q.y - c.y) - (a.y - c.y) * (q.x - c.x);
                if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return true;
            }
            return false;
        }

        [Test]
        public void NeighbouringLimbPiecesOverlapAtEveryJointInEveryPose()
        {
            var go = new GameObject("RaikonRig");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                rig.Build(Rig(), 1000);
                const float R = 0.025f;      // 10 reference px round the joint: no background may show there
                var gaps = new List<string>();
                foreach (var (pose, make) in Poses)
                {
                    rig.Apply(make());
                    foreach (var (a, b, joint) in Joints)
                    {
                        var ta = Triangles(go, a);
                        var tb = Triangles(go, b);
                        Vector2 j = rig.Bone(joint).position;
                        for (int k = 0; k <= 16; k++)
                        {
                            Vector2 q = k == 16 ? j : j + R * new Vector2(Mathf.Cos(k * Mathf.PI / 8f), Mathf.Sin(k * Mathf.PI / 8f));
                            if (!Covered(ta, q) && !Covered(tb, q)) { gaps.Add($"{pose}: {a} / {b} (sample {k})"); break; }
                        }
                    }
                }
                Assert.IsEmpty(gaps, "background shows at a joint:\n" + string.Join("\n", gaps));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void BendingTheKneesDoesNotCarryBlocksOfTheCoatWithTheLegs()
        {
            var d = Rig();
            // Measure from the bone segment, including its ends. An offcut that hides under
            // the skirt at rest sticks out past the kneecap when the shin turns.
            void Check(string name, B end, float radius)
            {
                var part = Part(d, name);
                Vector2 start = d.pivot[(int)part.bone], axis = d.pivot[(int)end] - start;
                float Distance(Vector2 v)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(v - start, axis) / axis.sqrMagnitude);
                    return (v - start - t * axis).magnitude;
                }
                Assert.Less(Drawn(part).Max(Distance), radius, name);
            }
            Check("ThighN", B.LegNL, 0.10f);
            Check("ThighF", B.LegFL, 0.10f);
            Check("ShinN", B.FootN, 0.09f);
            Check("ShinF", B.FootF, 0.09f);
        }

        [Test]
        public void TheFarShoulderStaysBehindTheChestAndBothHandsStayOverTheHilt()
        {
            var go = new GameObject("RaikonRig");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                rig.Build(Rig(), FightBuilder.FoeSortOrder);
                int Order(string name) => rig.Renderers.Single(r => r.name == name).sortingOrder;
                foreach (bool attack in new[] { false, true })
                {
                    rig.SetSwordFront(attack);
                    Assert.Less(Order("SodeF"), Order("Torso"), "second shoulder emblem over the chest");
                    Assert.Less(Order("ArmF_Upper"), Order("Torso"));
                    Assert.Greater(Order("Tachi_Hilt"), Order("ArmN_Fore"), "the handle must connect the fists over the bracer");
                    Assert.Greater(Order("Tachi_Hilt"), Order("Rope"), "handle hidden behind the belt");
                    Assert.Greater(Order("Tachi_Blade"), Order("Apron"));
                    Assert.Greater(Order("HandF"), Order("Tachi_Hilt"));
                    Assert.Greater(Order("HandN"), Order("Tachi_Hilt"));
                    foreach (string sleeve in new[] { "ArmF_Fore", "ArmN_Fore", "SodeN" })
                    {
                        Assert.Greater(Order("HandF"), Order(sleeve), "the crossing arm hides the sword fist");
                        Assert.Greater(Order("HandN"), Order(sleeve), "the rear glove must clear the sleeve");
                    }
                    if (attack) Assert.Greater(Order("ArmF_Fore"), Order("Hat"), "overhead cut");
                    Assert.Less(rig.Renderers.Max(r => r.sortingOrder), FightBuilder.PlayerSortOrder,
                        "Raikon's weapon and hands must stay behind the player");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void BothGlovesCoverTheirGripPoints()
        {
            var d = Rig();
            void Check(string name, Vector2 centre)
            {
                var glove = Part(d, name);
                // The joint underlay alone can cover the grip while the painted glove is off the handle.
                var painted = glove.polys.Skip(Data.parts.Single(p => p.name == name).under.Count).ToArray();
                for (int k = 0; k < 16; k++)
                {
                    Vector2 q = centre + KMath.Dir(k * 22.5f) * 0.025f;
                    Assert.IsTrue(painted.Any(p => Inside(p.pts, q)), $"{name} grip sample {k}");
                }
            }
            Check("HandF", d.pivot[(int)B.Sword]);
            Check("HandN", d.pivot[(int)B.HandN] + d.fistLocal);
        }

        [Test]
        public void TheGlovesStayApartThroughCutsHiltStrikesAndPalmRecovery()
        {
            var go = new GameObject("RaikonGrip");
            try
            {
                var d = Rig();
                var rig = go.AddComponent<FighterRig>();
                rig.Build(d, FightBuilder.FoeSortOrder);
                var tachi = (TachiMoves)new MoveSets().Get(WeaponFamilies.Tachi);
                var moves = new[] { tachi.cut1, tachi.cut2, tachi.overhead, tachi.pommel, tachi.lowPommel,
                    tachi.hiltRise, tachi.kick, tachi.pushKick, tachi.lowKick, tachi.heelDrop, tachi.airHilt,
                    RaikonAscendant.StaticPalm, RaikonAscendant.SkySplitter, RaikonAscendant.LowSweep,
                    RaikonAscendant.CrimsonFlash, RaikonAscendant.PommelKick, RaikonAscendant.RaijinCoil,
                    RaikonAscendant.TempestWheel, RaikonAscendant.SheatheCross, RaikonAscendant.BlinkFlurry3 };
                var parts = rig.Renderers.ToDictionary(r => r.name);
                Vector2 Point(string name, Vector2 local) =>
                    go.transform.InverseTransformPoint(parts[name].transform.TransformPoint(local));
                Vector2 Joint(B bone) => go.transform.InverseTransformPoint(rig.Bone(bone).position);
                var p = new Pose();
                foreach (float facing in new[] { -1f, 1f })
                {
                    rig.SetFacing(facing);
                    foreach (var move in moves)
                    {
                        var start = PoseLib.Stance();
                        rig.SetSwordFront(move.swordFront);
                        for (int i = 0; i <= move.total * 2; i++)
                        {
                            float frame = i * .5f;
                            move.Evaluate(d, frame, start, p);
                            p.GripSpan(Pose.HeavySpacing, Pose.HeavyPommel);
                            rig.Apply(p);
                            Vector2 lead = Point("HandF", d.BindLocal(B.Sword));
                            Vector2 rear = Point("HandN", d.fistLocal);
                            string at = $"{move.id} frame {frame} facing {facing}";
                            Assert.Less(Vector2.Distance(lead, Joint(B.Sword)), .001f, at);
                            Assert.Greater(Vector2.Distance(lead, rear), .20f, at);
                            foreach (string side in new[] { "N", "F" })
                            {
                                bool near = side == "N";
                                Vector2 elbow = Point("Arm" + side + "_Upper", d.BindLocal(near ? B.ArmNL : B.ArmFL));
                                Vector2 wrist = Point("Arm" + side + "_Fore", d.BindLocal(near ? B.HandN : B.HandF));
                                Assert.Less(Vector2.Distance(elbow, Point("Arm" + side + "_Fore", Vector2.zero)), .001f, at);
                                Assert.Less(Vector2.Distance(wrist, Point("Hand" + side, Vector2.zero)), .001f, at);
                            }
                            Vector2 axis = (Point("Tachi_Blade", d.bladeBaseLocal) - lead).normalized;
                            Vector2 normal = Vector2.Perpendicular(axis);
                            if (!p.grip && Vector2.Dot(rear - lead, axis) > .15f)
                                Assert.Greater(Mathf.Abs(Vector2.Dot(rear - lead, normal)), .14f, at + " fist on edge");
                            Vector2 eye = Point("Eye", new Vector2(.05f, .145f)) - lead;
                            if (Vector2.Dot(eye, axis) > .2f && Mathf.Abs(Vector2.Dot(eye, normal)) < .05f)
                                Assert.Less(parts["Tachi_Blade"].sortingOrder, parts["Eye"].sortingOrder, at + " steel over face");
                            if (move == tachi.cut1 || move == RaikonAscendant.SkySplitter)
                            {
                                Assert.Greater(Vector2.Dot(lead - rear, axis), .20f, at + " rear fist behind guard");
                                Assert.Less(Mathf.Abs(Vector2.Dot(lead - rear, normal)), .001f, at);
                            }
                            if (move == RaikonAscendant.StaticPalm && frame >= 25f && frame <= 29f)
                            {
                                Assert.Greater(rear.x - lead.x, .4f, at + " punching arm in front");
                                Assert.Less(parts["Tachi_Blade"].sortingOrder, parts["ArmN_Fore"].sortingOrder, at);
                                Vector2 contact = go.transform.InverseTransformPoint(rig.Bone(B.HandN).TransformPoint(d.fistLocal));
                                Assert.Less(Vector2.Distance(rear, contact), .001f, at + " fist on hit point");
                            }
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SheathingKeepsTheGripForTheDrawAndHidesItForAThrownBlade()
        {
            var go = new GameObject("RaikonSheath");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                rig.Build(Rig(), FightBuilder.FoeSortOrder);
                var parts = rig.Renderers.ToDictionary(r => r.name);
                rig.SetSheathed(true, holdHilt: true);
                Assert.IsFalse(parts["Tachi_Blade"].enabled);
                Assert.IsTrue(parts["Tachi_Hilt"].enabled);
                rig.SetSwordVisible(false);
                Assert.IsFalse(parts["Tachi_Hilt"].enabled);
                rig.SetSwordVisible(true);
                rig.SetSheathed(true);
                Assert.IsFalse(parts["Tachi_Hilt"].enabled);
                rig.SetSheathed(false);
                Assert.IsTrue(parts["Tachi_Hilt"].enabled);
                Assert.IsTrue(parts["Tachi_Blade"].enabled);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBackIsCoveredWhenTheSleeveLiftsAway()
        {
            var d = Rig();
            var back = Part(d, "Cape").polys.Concat(Part(d, "Torso").polys).ToArray();
            // Sample the strip behind the elbow from belt to shoulder, without the moving arm.
            for (int k = 0; k <= 8; k++)
            {
                Vector2 q = d.pivot[(int)B.Chest] + new Vector2(-0.10f, k * 0.025f);
                Assert.IsTrue(back.Any(p => Inside(p.pts, q)), $"open back at sample {k}");
            }
        }

        [Test]
        public void ShoulderPauldronsStayAnchoredAndCleanlyCutWhenTheShoulderBends()
        {
            var rigDef = Rig();
            var style = RaikonArt.Style;
            var sode = Part(rigDef, "SodeN");
            // SodeN hugs the pauldron's black/crimson lacquer without slicing white/mauve fur off the mantle.
            foreach (var (_, col) in sode.polys)
            {
                Assert.AreNotEqual(style.tones["White"], col, "SodeN must not include mantle fur (White)");
                Assert.AreNotEqual(style.tones["Pale"], col, "SodeN must not include mantle fur (Pale)");
                Assert.AreNotEqual(style.tones["Mauve"], col, "SodeN must not include mantle fur (Mauve)");
            }

            var go = new GameObject("RaikonRig");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                rig.Build(rigDef, 1000);
                var sodeN = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == "SodeN").transform;
                var sodeF = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == "SodeF").transform;
                var chest = rig.Bone(B.Chest);

                foreach (float deg in new[] { 0f, 35f, 90f, 135f, 175f, -175f, -75f, -45f })
                {
                    rig.Apply(new Pose().ArmN(deg, 25f).ArmF(deg, 25f));
                    float relN = Mathf.DeltaAngle(chest.eulerAngles.z, sodeN.eulerAngles.z);
                    float relF = Mathf.DeltaAngle(chest.eulerAngles.z, sodeF.eulerAngles.z);
                    Assert.That(relN, Is.InRange(-22.5f, 36.5f), $"SodeN stays damped on shoulder at ArmNU={deg}");
                    Assert.That(relF, Is.InRange(-22.5f, 36.5f), $"SodeF stays damped on shoulder at ArmFU={deg}");
                    // The shoulder joint itself stays covered by SodeN through extreme bends.
                    var tris = Triangles(go, "SodeN");
                    Assert.IsTrue(Covered(tris, rig.Bone(B.ArmNU).position), $"SodeN covers ArmNU pivot at {deg}");
                }

                // Continuous across +/-180 deg (no sudden flip when an arm swings past straight overhead).
                rig.Apply(new Pose().ArmN(178f, 0f));
                float aPos = Mathf.DeltaAngle(chest.eulerAngles.z, sodeN.eulerAngles.z);
                rig.Apply(new Pose().ArmN(-178f, 0f));
                float aNeg = Mathf.DeltaAngle(chest.eulerAngles.z, sodeN.eulerAngles.z);
                Assert.Less(Mathf.Abs(aPos - aNeg), 5f, "SodeN transitions smoothly across +-180 deg");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- on a real rig: the soft parts with the body's motion and in the wind ----

        static Vector2 Mean(GameObject go, string part)
        {
            var v = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == part).sharedMesh.vertices;
            Vector2 s = Vector2.zero;
            foreach (var p in v) s += (Vector2)p;
            return s / v.Length;
        }

        static GameObject Run(Wind wind, int frames = 150, float speed = 0f, int walkFrames = 0, bool setWind = true)
        {
            var go = new GameObject("RaikonRig");
            var rig = go.AddComponent<FighterRig>();
            rig.Build(Rig(), 1000);
            if (setWind) rig.wind = wind;
            rig.Apply(PoseLib.Stance());
            rig.ResetSoft();
            const float dt = 1f / 60f;
            for (int i = 0; i < frames; i++)
            {
                float v = i < walkFrames ? speed : 0f;
                go.transform.position += new Vector3(v * dt, 0f, 0f);
                rig.Apply(PoseLib.Stance());
                rig.Secondary(dt, new Vector2(v, 0f));
            }
            return go;
        }

        [Test]
        public void TheSoftPartsSwingWithAWalkAndAStopAndTheArmourDoesNot()
        {
            // a standing rig and a walking one stepped together; for each part, the furthest any vertex got from the standing one's
            var still = Run(Wind.Calm, 1);
            var moved = Run(Wind.Calm, 1);
            var most = new Dictionary<string, float>();
            try
            {
                var names = Bones.Select(b => b.part).ToList();
                const float dt = 1f / 60f;
                for (int i = 0; i < 60; i++)
                {
                    float v = i < 30 ? 3f : 0f;
                    moved.transform.position += new Vector3(v * dt, 0f, 0f);
                    foreach (var (go, speed) in new[] { (still, 0f), (moved, v) })
                    {
                        var rig = go.GetComponent<FighterRig>();
                        rig.Apply(PoseLib.Stance());
                        rig.Secondary(dt, new Vector2(speed, 0f));
                    }
                    foreach (var part in names)
                    {
                        var a = still.GetComponentsInChildren<MeshFilter>().First(m => m.name == part).sharedMesh.vertices;
                        var b = moved.GetComponentsInChildren<MeshFilter>().First(m => m.name == part).sharedMesh.vertices;
                        float d = a.Select((p, k) => (p - b[k]).magnitude).Max();
                        most[part] = Mathf.Max(most.TryGetValue(part, out var m0) ? m0 : 0f, d);
                    }
                }
                float Moved(string part) => most[part];
                Assert.Greater(Moved("Cape"), 0.03f, "the cape's hem swings with the walk and the stop");
                Assert.Greater(Moved("Ponytail"), 0.02f, "the ponytail swings");
                Assert.Greater(Moved("Apron"), 0.01f, "the apron panels swing");
                Assert.Greater(Moved("Hem"), 0.01f, "the coat panels swing");
                Assert.Greater(Moved("Skirt"), 0f, "the haidate swings with the hips");
                Assert.Less(Moved("Skirt"), Moved("Cape"), "the heavy plated haidate swings less than the cape");
                foreach (var t in new[] { "Tassel1", "Tassel2", "Tassel3", "ChestTassel", "Cord", "Ribbons" })
                    Assert.Greater(Moved(t), 0.003f, t + " swings");
                Assert.Greater(Moved("Fur"), 0f, "the fur ruffles");
                Assert.Less(Moved("Fur"), Moved("Cape"), "the stiff fur moves less than the cape");
                foreach (var r in new[] { "Hat", "Torso", "SodeN", "Tachi_Blade" })
                    Assert.AreEqual(0f, Moved(r), 1e-6f, r + " is rigid");
            }
            finally { Object.DestroyImmediate(still); Object.DestroyImmediate(moved); }
        }

        [Test]
        public void TheCapeHairAndRibbonsStreamInTheWindAndCalmIsRepeatableAndTheSameAsUnset()
        {
            var calm = Run(Wind.Calm);
            var calm2 = Run(Wind.Calm);
            var unset = Run(Wind.Calm, setWind: false);
            var blow = Run(Wind.Blowing(new Vector2(-8f, 0f)));     // a head wind (the fighter faces right): it streams the cloth back
            try
            {
                foreach (var (part, _) in Soft)
                {
                    Assert.AreEqual(Mean(calm, part), Mean(calm2, part), part + ": the same every run");
                    Assert.AreEqual(Mean(unset, part), Mean(calm, part), part + ": calm is no wind at all");
                }
                float Back(string part) => Mean(calm, part).x - Mean(blow, part).x;
                Assert.Greater(Back("Cape"), 0.02f, "the cape streams back");
                Assert.Greater(Back("Ponytail"), 0.01f, "the ponytail streams back");
                Assert.Greater(Back("Ribbons"), 0.002f, "the ribbons flutter back");
                Assert.Greater(Back("Apron"), 0.003f, "the apron lifts");
                Assert.Greater(Back("Fur"), 0f, "the fur stirs");
                Assert.Less(Back("Fur"), Back("Cape"), "the fur moves less than the cape");
            }
            finally
            {
                Object.DestroyImmediate(calm); Object.DestroyImmediate(calm2); Object.DestroyImmediate(unset); Object.DestroyImmediate(blow);
            }
        }

        [Test]
        public void NoFlowingRegionIsLeftRigidOrMergedIntoARigidPiece()
        {
            // the flowing pieces of the trace: hair, ribbons, tassels, fur, cape, apron, skirt and coat panels
            var flowing = new[] { "Ponytail", "Ribbons", "Tassel1", "Tassel2", "Tassel3", "Fur", "ChestTassel", "Cord", "Cape", "Apron", "Skirt", "Hem" };
            var data = Data;
            foreach (var name in flowing)
            {
                var spec = data.parts.SingleOrDefault(p => p.region == name);
                Assert.IsNotNull(spec, name + " is drawn by a part of its own");
                Assert.IsNotNull(spec.soft, name + " flows");
                Assert.IsEmpty(spec.chains, name + ": the config draws no chains, the flow is built in code");
            }
            // and no rigid part draws a flowing region (the hat, head, torso and legs cut the hair and cloth out)
            foreach (var p in data.parts.Where(p => p.soft == null))
                CollectionAssert.DoesNotContain(flowing, p.region, p.name + " is rigid but draws a flowing region");
        }

        [Test]
        public void HangingPiecesAreTiedAtTheTopAndThePonytailAtItsKnot()
        {
            var rig = Rig();
            foreach (var name in new[] { "Cape", "Tassel1", "Tassel2", "Tassel3", "ChestTassel", "Cord", "Apron", "Hem", "Skirt" })
            {
                var p = Part(rig, name);
                float top = Drawn(p).Max(v => v.y), bottom = Drawn(p).Min(v => v.y);
                Assert.Greater(p.flowRoot.y, top - (top - bottom) * 0.1f, name + " hangs from its top edge");
            }
            var tail = Part(rig, "Ponytail");
            Assert.Less((tail.flowRoot - rig.pivot[(int)B.Head]).magnitude, 0.6f, "the ponytail is tied on at the head");
        }

        [Test]
        public void EverySoftPartSwaysAtRestLikeKagesHairAndTheArmourStaysStill()
        {
            // a fighter standing still in calm air: Kage's hair never stops waving, nor do Raikon's pieces
            var go = Stood(out var rig);
            try
            {
                var meshes = Bones.Select(b => b.part).ToDictionary(n => n, n => go.GetComponentsInChildren<MeshFilter>().First(m => m.name == n).sharedMesh);
                var at = meshes.ToDictionary(kv => kv.Key, kv => kv.Value.vertices);
                var most = meshes.Keys.ToDictionary(n => n, n => 0f);
                // one whole wave (2 pi / 1.2 = 5.2 s): a shorter look can catch a piece as it turns back, nearly still
                for (int i = 0; i < 320; i++)
                {
                    rig.Apply(PoseLib.Stance()); rig.Secondary(1f / 60f, Vector2.zero);
                    if (i % 8 != 7) continue;
                    foreach (var n in at.Keys) most[n] = Mathf.Max(most[n], meshes[n].vertices.Select((v, k) => (v - at[n][k]).magnitude).Max());
                }
                float Moved(string n) => most[n];
                foreach (var (name, _) in Soft) Assert.Greater(Moved(name), 0.002f, name + " sways while he stands still");
                Assert.Greater(Moved("Cape"), Moved("Skirt"), "the light cape waves more than the heavy haidate");
                foreach (var r in new[] { "Hat", "Torso", "SodeN", "Tachi_Blade", "BootN" }) Assert.AreEqual(0f, Moved(r), 1e-6f, r + " is rigid");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static GameObject Stood(out FighterRig rig)
        {
            var go = new GameObject("RaikonRig");
            rig = go.AddComponent<FighterRig>();
            rig.Build(Rig(), 1000);
            rig.Apply(PoseLib.Stance());
            rig.ResetSoft();
            for (int i = 0; i < 90; i++) { rig.Apply(PoseLib.Stance()); rig.Secondary(1f / 60f, Vector2.zero); }
            return go;
        }

        [Test]
        public void EverySoftPartWhipsOnAHitAndALandingAndTheArmourDoesNot()
        {
            var still = Stood(out var a);
            var hit = Stood(out var b);
            try
            {
                Assert.AreEqual(Soft.Length, b.SoftPartCount, "every soft part is driven by the rig");
                b.Impulse(new Vector2(-6f, 3f));       // a blow from the right: flung back towards the attacker and up
                var most = new Dictionary<string, float>();
                for (int i = 0; i < 20; i++)
                {
                    foreach (var r in new[] { a, b }) { r.Apply(PoseLib.Stance()); r.Secondary(1f / 60f, Vector2.zero); }
                    foreach (var part in Bones.Select(x => x.part))
                    {
                        var va = still.GetComponentsInChildren<MeshFilter>().First(m => m.name == part).sharedMesh.vertices;
                        var vb = hit.GetComponentsInChildren<MeshFilter>().First(m => m.name == part).sharedMesh.vertices;
                        float d = va.Select((p, k) => (p - vb[k]).magnitude).Max();
                        most[part] = Mathf.Max(most.TryGetValue(part, out var m0) ? m0 : 0f, d);
                    }
                }
                foreach (var (name, _) in Soft) Assert.Greater(most[name], 1e-4f, name + " whips on the hit");
                foreach (var r in new[] { "Hat", "Torso", "SodeN", "Tachi_Blade", "BootN" }) Assert.AreEqual(0f, most[r], 1e-6f, r + " is rigid");
            }
            finally { Object.DestroyImmediate(still); Object.DestroyImmediate(hit); }
        }

        [Test]
        public void AnImpulseWaitsOutHitStopAndTheClothNeverFallsThroughTheFloor()
        {
            var go = Stood(out var rig);
            try
            {
                var before = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Cape").sharedMesh.vertices;
                rig.Impulse(new Vector2(0f, -8f), 1.4f);
                rig.Secondary(0f, Vector2.zero);         // hit-stop: nothing moves yet
                var held = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Cape").sharedMesh.vertices;
                CollectionAssert.AreEqual(before, held, "the jolt is held through hit-stop");
                // lying on the floor with a hard landing: every soft part's chain stays above groundY
                rig.Apply(PoseLib.Lie());
                for (int i = 0; i < 120; i++)
                {
                    if (i % 30 == 0) rig.Impulse(new Vector2(0f, -8f), 1.4f);
                    rig.Apply(PoseLib.Lie());
                    rig.Secondary(1f / 60f, Vector2.zero);
                }
                float Low(string part)
                {
                    var mf = go.GetComponentsInChildren<MeshFilter>().First(m => m.name == part);
                    return mf.sharedMesh.vertices.Min(v => mf.transform.TransformPoint(v).y);
                }
                // the floor, or the lowest rigid piece if the lying pose itself dips under it; a vertex may hang a cloth's width
                // off its chain, which is what lies on the floor
                float floor = Mathf.Min(rig.groundY, Bones.Select(b => b.part).Where(p => Soft.All(s => s.name != p)).Min(Low));
                foreach (var (name, _) in Soft)
                    Assert.Greater(Low(name), floor - 0.12f, name + " drapes on the floor, not through it");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static bool Inside(Vector2[] poly, Vector2 q)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }
    }
}
