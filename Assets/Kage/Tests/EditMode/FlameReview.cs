using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The game's fire by itself (Flames.cs), every kind in every paint, over dark and over bright. Through Tools/kage_unity.py with -executeMethod Kage.Tests.FlameReview.Render -quit, into
    /// Screenshots/review/flames.
    /// </summary>
    public static class FlameReview
    {
        const string Dir = "Screenshots/review/flames";
        const int W = 1280, H = 720;

        static void Save(Texture2D shot, string name)
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
        }

        public static void Render()
        {
            foreach (string ground in new[] { "dark", "bright" })
            {
                using var s = new ActTwoGalleryStage("act3.boss", ground);
                s.Hero.gameObject.SetActive(false);
                s.Rig.useOverride = true;
                (s.Rig.overrideCenter, s.Rig.overrideSize) = (new Vector2(0f, 2.6f), 3.4f);
                s.Rig.Snap();
                var root = new GameObject("fires").transform;
                foreach (float clock in new[] { 0f, .18f, .36f })
                {
                    var made = new System.Collections.Generic.List<Ribbon>();
                    Ribbon New(FlamePaint p, bool burst = false) { var r = new Ribbon("fire", root, Flames.Paint(p, burst), Vfx.Order + made.Count); made.Add(r); r.Begin(); return r; }
                    var ember = New(FlamePaint.Ember);
                    Flames.Stand(ember, FlameKind.Pyre, new Vector2(-4.9f, 0f), 2.4f, clock);
                    Flames.Stand(ember, FlameKind.Lick, new Vector2(-3.7f, 0f), 1.3f, clock);
                    Flames.Ground(ember, -3.2f, .6f, 0f, .8f, clock);
                    Flames.Stream(ember, new Vector2(-5.6f, 3.6f), Vector2.right, 3.2f, clock);
                    Flames.Stream(ember, new Vector2(1.2f, 3.6f), Vector2.left, 2.6f, clock + .3f, open: .6f);
                    var sun = New(FlamePaint.Sun);
                    Flames.Stand(sun, FlameKind.Pyre, new Vector2(1.5f, 0f), 2.2f, clock, lean: .5f);
                    Flames.Start();
                    for (int i = 0; i <= 64; i++) { Vector2 d = KMath.Dir(i * 360f / 64f); Flames.To(new Vector2(3.6f, 3.9f) + d * .8f, d); }
                    Flames.Lay(sun, .55f, clock, tiles: 3f);
                    var gold = New(FlamePaint.Gold);
                    Flames.Stand(gold, FlameKind.Pyre, new Vector2(2.8f, 0f), 2.2f, clock + .5f, flip: true);
                    var deep = New(FlamePaint.Deep);
                    Flames.Stand(deep, FlameKind.Pyre, new Vector2(4.1f, 0f), 2.2f, clock + .8f);
                    Flames.Stand(deep, FlameKind.Pyre, new Vector2(5.2f, 0f), 2.2f, clock + .2f, eaten: .35f);
                    foreach (var r in made) r.End();
                    Save(s.Shoot(W, H), $"kit-{ground}-{Mathf.RoundToInt(clock * 100)}");
                    foreach (var r in made) Object.DestroyImmediate(r.renderer.gameObject);
                }
                var boom = new Ribbon("burst", root, Flames.Paint(FlamePaint.Ember, true), Vfx.Order);
                boom.Begin();
                for (int i = 0; i < 8; i++) Flames.Explode(boom, new Vector2(-4.6f + 3.05f * (i % 4), i < 4 ? 4.2f : 1.2f), 1.3f, .03f + i * .125f);
                boom.End();
                Save(s.Shoot(W, H), "burst-" + ground);
                Object.DestroyImmediate(root.gameObject);
            }
        }
    }
}
