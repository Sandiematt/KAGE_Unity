using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    public class AkariMeshTests
    {
        [Test]
        public void Tripo_meshes_have_sockets_normals_uvs_and_runtime_materials()
        {
            var lib = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
            var heroes = new[] { lib.openFan, lib.closedFan, lib.hannyaMask, lib.haloCrown };
            var effects = new[] { lib.wheel, lib.oniFangs, lib.bloodSunEye, lib.lotusBloom, lib.tornadoFunnel,
                lib.slashArc, lib.spikePillar, lib.fanDart, lib.petalShard };
            void Check(Mesh mesh, int low, int high)
            {
                Assert.That(mesh, Is.Not.Null);
                Assert.That(mesh.triangles.Length / 3, Is.InRange(low, high), mesh.name);
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.bounds.size.z, Is.GreaterThan(.01f));
            }
            foreach (var hero in heroes) Check(hero, 2000, 5000);
            foreach (var effect in effects)
            {
                if (effect == lib.petalShard) Check(effect, 1, 199);
                else Check(effect, 500, 3500);
            }
            foreach (var hazard in new[] { lib.spikePillar, lib.tornadoFunnel })
            {
                Assert.That(hazard.bounds.min.y, Is.EqualTo(0).Within(.001f));
                Assert.That(hazard.bounds.max.y, Is.EqualTo(1).Within(.001f));
                Assert.That(hazard.bounds.size.x, Is.LessThanOrEqualTo(1));
            }
            Assert.That(lib.closedFan.bounds.min.z, Is.GreaterThan(0f));
            Assert.That(lib.closedFan.bounds.max.x, Is.InRange(AkariFans.Radius, 1.15f * AkariFans.Radius));
            Assert.That(lib.farClosed.GetFloat("_Dusk"), Is.GreaterThan(lib.nearClosed.GetFloat("_Dusk")));
            Assert.That(lib.maskInk.mainTexture, Is.Not.Null);
            Assert.That(lib.petalInk.shader, Is.EqualTo(lib.wheelInk.shader));
            Assert.That(lib.openFan.bounds.min.z, Is.GreaterThan(0f));
            Assert.That(lib.openFan.bounds.max.x, Is.InRange(AkariFans.Radius, 1.15f * AkariFans.Radius));
            Assert.That(lib.nearFan.mainTexture, Is.Not.Null);
            Assert.That(lib.farFan.GetFloat("_Dusk"), Is.GreaterThan(lib.nearFan.GetFloat("_Dusk")));
            Assert.That(lib.wheelInk.GetTexture("_NoiseTex").name, Is.EqualTo("T_NoiseTile02"));
        }

        [TestCase("KageAkariToon3D")]
        [TestCase("KageAkariVfxMesh3D")]
        public void Both_materials_draw_in_the_fighter_queue(string name)
        {
            var shader = Resources.Load<Shader>("Kage/" + name);
            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.renderQueue, Is.EqualTo((int)UnityEngine.Rendering.RenderQueue.Transparent));
            var mat = new Material(shader);
            try
            {
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Assert.That(shader.isSupported);
                    Assert.That(mat.SetPass(0));
                }
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            }
            finally { Object.DestroyImmediate(mat); }
        }
    }
}
