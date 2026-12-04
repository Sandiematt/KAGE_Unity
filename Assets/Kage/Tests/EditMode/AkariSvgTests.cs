using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class AkariSvgTests
    {
        static RigDef Definition() => CharacterCatalog.PartSet(Akari.Id).Build(CharacterCatalog.Get(Akari.Id));

        [Test]
        public void CutMatchesTheOwnersTraceAndTheGameRig()
        {
            var data = SvgRigData.Load(AkariPartSet.Resource);
            Assert.AreEqual(data.hash, data.InputHash(Path.Combine(Application.dataPath, "..")));
            Assert.That(data.sources.Select(s => s.path), Does.Contain("Tools/akari_art/original/Akari.svg"));
            var def = Definition();
            Assert.AreEqual(1.16f,CharacterCatalog.Get(Akari.Id).bodyScale);
            var reference = KageModel.Skeleton("reference");
            CollectionAssert.AreEqual(reference.pivot,def.pivot);
            CollectionAssert.AreEqual(reference.parent,def.parent);
            var soft = def.parts.Where(p => p.soft == SoftKind.Chain).ToArray();
            CollectionAssert.AreEquivalent(new[]{"hair","coat","scarf","dress","ribbon"},soft.Select(p=>p.name));
            Assert.AreEqual(10,soft.Sum(p=>p.chains.Count));
            foreach (var p in soft)
            {
                Assert.AreEqual(p.chains.Count,p.angleSprings.Length,p.name);
                Assert.That(p.chains.All(c=>c.Length == 5),p.name);
            }
            foreach (var p in data.parts) Assert.That(data.regions[p.region].polys, Is.Not.Empty, p.name);
        }

        [Test]
        public void EverySeamSwaysAndStaysAttachedThroughAFlipAndAnImpulse()
        {
            var go = new GameObject("Akari motion");
            try
            {
                var rig = go.AddComponent<FighterRig>();
                var d = Definition();
                rig.Build(d,0);
                rig.Apply(PoseLib.Stance());
                var renderers = rig.Renderers.ToDictionary(r=>r.name);
                var soft = d.parts.Where(p=>p.soft == SoftKind.Chain).ToArray();
                Mesh Surface(string name) => renderers[name].GetComponent<MeshFilter>().sharedMesh;
                var before = soft.ToDictionary(p=>p.name,p=>Surface(p.name).vertices);
                var pinned = soft.ToDictionary(p=>p.name,p=>p.chains.Select(c =>
                {
                    Vector2 root = c[0]-(Vector2)renderers[p.name].transform.parent.localPosition;
                    var vertices = before[p.name];
                    int nearest = Enumerable.Range(0,vertices.Length).OrderBy(i=>((Vector2)vertices[i]-root).sqrMagnitude).First();
                    return nearest;
                }).ToArray());
                bool[] swayed = new bool[soft.Length];
                for (int frame = 0; frame < 120; frame++)
                {
                    if (frame == 36) rig.SetFacing(-1,true);
                    if (frame == 50) rig.Impulse(new Vector2(3,-2));
                    if (frame == 72) rig.wind = Wind.Blowing(new Vector2(2,.3f),1f,73);
                    rig.Secondary(1f/60,Vector2.zero);
                    for (int j = 0; j < soft.Length; j++)
                    {
                        string n = soft[j].name;
                        var vertices = Surface(n).vertices;
                        float max = 0;
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            float dist = (vertices[i]-before[n][i]).sqrMagnitude;
                            if (float.IsNaN(dist) || float.IsInfinity(dist)) Assert.Fail(n+" nonfinite at frame "+frame);
                            max = Mathf.Max(max,dist);
                        }
                        if (frame < 36 && max > .000001f) swayed[j] = true;
                        foreach (int i in pinned[n]) Assert.Less((vertices[i]-before[n][i]).magnitude,.055f,n+" root");
                    }
                    Assert.AreEqual(renderers["fist"].transform.position,renderers["weapon"].transform.position);
                    Assert.AreSame(renderers["blade"].transform.parent,renderers["weapon"].transform.parent);
                }
                Assert.That(swayed, Is.All.True);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
