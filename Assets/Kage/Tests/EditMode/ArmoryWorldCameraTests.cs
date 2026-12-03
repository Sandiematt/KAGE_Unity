using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>The Armory's camera has a view before its screen picks a framing: a load draws a frame in between.</summary>
    public sealed class ArmoryWorldCameraTests
    {
        [Test]
        public void TheCameraHasAViewBeforeTheScreenPicksAFraming()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var go = new GameObject("ArmoryWorldCameraTest");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                var world = go.AddComponent<ArmoryWorld>();
                typeof(ArmoryWorld).GetField("cam", Private).SetValue(world, cam);
                typeof(ArmoryWorld).GetMethod("LateUpdate", Private).Invoke(world, null);
                Assert.Greater(cam.orthographicSize, 0.1f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
