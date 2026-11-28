using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Checkpoint Row (SAN-145 rework): the Order's name is painted on its banners, down the tall war banners and across the long banner under
    /// each checkpoint's crossbar, on road 2 and in Garan's arena; the words sit on the cloth, in front of it, behind the fighters.
    /// </summary>
    public class CheckpointRowTests
    {
        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        CameraRig Rig()
        {
            _root = new GameObject("CheckpointRow");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            return cam;
        }

        static string Flat(string s) => string.Join(" ", s.Split('\n'));

        [Test]
        public void The_orders_name_is_painted_on_the_banners_along_road_two()
        {
            var rig = Rig();
            StretchRoad.Build(_root.transform, StretchData.FromId("act1.stretch2"), new StageBounds(), rig);
            var words = _root.GetComponentsInChildren<TextMesh>(true);
            Assert.GreaterOrEqual(words.Length, 4, "on banner after banner down the road");
            Assert.IsTrue(words.All(w => Flat(w.text) == CheckpointRowBackdrop.OrderName), "the Order's name, nothing else");
            Assert.IsTrue(words.Any(w => w.text.Contains("\n")), "stacked down the tall war banners");
            Assert.IsTrue(words.Any(w => !w.text.Contains("\n")), "in one line across a checkpoint's long banner");
            var banners = _root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Banners");
            foreach (var w in words)
            {
                var r = w.GetComponent<MeshRenderer>();
                Assert.AreEqual(banners.transform.parent, w.transform.parent, "painted on the cloth: it moves with it");
                Assert.Greater(r.sortingOrder, banners.sortingOrder, "in front of the cloth");
                Assert.Less(r.sortingOrder, FightBuilder.FoeSortOrder, "behind the fighters");
                Assert.IsNotNull(w.font, "in a real face");
                Assert.IsEmpty(w.GetComponentsInChildren<Collider2D>(true));
            }
        }

        [Test]
        public void Garans_arena_carries_the_name_too()
        {
            var rig = Rig();
            Assert.IsTrue(BossArena.TryBuildForStage(_root.transform, rig, "act1.sub2"));
            var words = _root.GetComponentsInChildren<TextMesh>(true);
            Assert.IsNotEmpty(words);
            Assert.IsTrue(words.All(w => Flat(w.text) == CheckpointRowBackdrop.OrderName));
        }
    }
}
