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
            void Check(Mesh mesh, int low, int high)
            {
                Assert.That(mesh, Is.Not.Null);
                Assert.That(mesh.triangles.Length / 3, Is.InRange(low, high), mesh.name);
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.bounds.size.z, Is.GreaterThan(.01f));
            }
            foreach (var hero in heroes) Check(hero, 2000, 5000);
            Assert.That(lib.closedFan.bounds.min.z, Is.GreaterThan(0f));
            Assert.That(lib.closedFan.bounds.max.x, Is.InRange(AkariFans.Radius, 1.15f * AkariFans.Radius));
            Assert.That(lib.farClosed.GetFloat("_Dusk"), Is.GreaterThan(lib.nearClosed.GetFloat("_Dusk")));
            Assert.That(lib.maskInk.mainTexture, Is.Not.Null);
            Assert.That(lib.openFan.bounds.min.z, Is.GreaterThan(0f));
            Assert.That(lib.openFan.bounds.max.x, Is.InRange(AkariFans.Radius, 1.15f * AkariFans.Radius));
            Assert.That(lib.nearFan.mainTexture, Is.Not.Null);
            Assert.That(lib.farFan.GetFloat("_Dusk"), Is.GreaterThan(lib.nearFan.GetFloat("_Dusk")));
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
