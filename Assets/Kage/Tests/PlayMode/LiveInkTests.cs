using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class LiveInkTests
    {
        // Unlike EditMode, AddComponent calls Awake immediately. The stroke pool, orders and materials
        // must all be set before Awake builds the meshes. Drive the same draw pass as LateUpdate.
        [Test]
        public void ARealCrossSlashHasTwoMovingBladesAndBothMaterials()
        {
            var root = new GameObject("Live ink");
            var previous = Vfx.I;
            var mode = Physics2D.simulationMode;
            float dt = Time.fixedDeltaTime;
            try
            {
                root.AddComponent<Vfx>();
                var builder = new FightBuilder(root.transform, 61, manualClock: false);
                builder.Context.SpriteFighters = true;
                var def = CharacterCatalog.Get(KageCharacter.Id);
                def.weaponId = "tsubame";
                def.family = WeaponFamilies.Twin;
                var kage = builder.Spawn(def, 0, 0f, 1f, null);
                kage.BeginFight();
                var move = kage.moves.All.Single(m => m.id == "twin.crossSlash");
                kage.StartMove(move);
                var draw = typeof(Fighter).GetMethod("DrawSprites", BindingFlags.Instance | BindingFlags.NonPublic);
                Vector3[] first = null;
                bool moved = false;
                for (int i = 0; i <= move.hits[0].to; i++)
                {
                    kage.Tick();
                    kage.PoseOutput(0, 1f / 60, i / 60f);
                    draw.Invoke(kage, new object[] { 1f / 60, 1f / 60 });
                    var ink = root.GetComponentInChildren<InkImpact>();
                    if (ink == null) continue;
                    var layers = ink.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
                    var cores = layers.Where(r => r.name.StartsWith("Bloom core")).ToArray();
                    Assert.AreEqual(2, cores.Length);
                    Assert.IsNotNull(ink.radiance);
                    Assert.IsTrue(cores.All(r => r.sharedMaterial == ink.radiance && r.sortingOrder > kage.Sprites.Body.sortingOrder));
                    Assert.IsNotNull(ink.ink);
                    Assert.AreEqual(2, layers.Count(r => r.sharedMaterial == ink.ink && r.name.StartsWith("Ink edge")));
                    var vertices = cores[0].GetComponent<MeshFilter>().sharedMesh.vertices;
                    first ??= vertices;
                    moved |= !first.SequenceEqual(vertices);
                }
                Assert.IsTrue(moved, "the live trail changes shape through the cut");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Vfx.I = previous;
                Physics2D.simulationMode = mode;
                Time.fixedDeltaTime = dt;
            }
        }
    }
}
