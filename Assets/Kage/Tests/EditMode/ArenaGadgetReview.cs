using System;
using System.Collections.Generic;
using System.IO;
using Kage.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The bombs and flamethrowers of the arenas in pictures (ArenaThings.Gadgets.cs), Screenshots/review/arena-gadgets. Through Tools/kage_unity.py with -executeMethod Kage.Tests.ArenaGadgetReview.Render -quit.
    /// Kage does what each strip says; the log has the frames from his press to the thing in his hands and out of them again.
    /// </summary>
    public static class ArenaGadgetReview
    {
        const string Dir = "Screenshots/review/arena-gadgets";
        const int W = 640, H = 360;
        static readonly System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

        sealed class Told : IInputSource
        {
            public Func<FrameInput> Tell = () => default;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => Tell();
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            Strip("bomb", 1215f, 2.55f, (s, things, step) =>
            {
                // he walks up to it, takes it, throws it at once; the foe is where it comes down
                int pressed = -1, held = -1, flew = -1, at = 0;
                var k = s.Hero;
                ((Told)k.input).Tell = () =>
                {
                    if (pressed < 0 && k.ThingInReach == null) return new FrameInput { dx = 1 };
                    if (pressed < 0) { pressed = at; return new FrameInput { p = true }; }
                    return pressed >= 0 && at == pressed + 1 ? new FrameInput { s = true, dx = 1 } : default;
                };
                for (; at < 420; at++)
                {
                    step();
                    if (held < 0 && k.Thing != null) held = at;
                    if (held >= 0 && flew < 0 && k.Thing == null) { flew = at; Debug.Log($"GADGET press {pressed}, in his hands {held - pressed} frames later, out of them {flew - pressed} frames after the press"); }
                    if (held >= 0 && (at == held || at == flew || flew > 0 && (at - flew) is 8 or 40 or 90 or 130 or 150 or 164 or 168 or 172 or 180 or 196)) return_(s);
                    if (flew > 0 && at - flew > 196) break;
                }
            });
            Strip("flamer", 690f, 3.1f, (s, things, step) =>
            {
                int pressed = -1, flew = -1, at = 0;
                var k = s.Hero;
                ((Told)k.input).Tell = () =>
                {
                    if (flew >= 0) return default;
                    if (k.Thing != null) return new FrameInput { p = true, dx = 1 };
                    if (k.ThingInReach != null && pressed < 0) { pressed = at; return new FrameInput { p = true }; }
                    return pressed < 0 ? new FrameInput { dx = 1 } : default;
                };
                for (; at < 400; at++)
                {
                    bool had = k.Thing != null;
                    step();
                    if (had && k.Thing == null && flew < 0) flew = at;
                    if (flew >= 0 && (at - flew) is 2 or 20 or 40 or 50 or 58 or 80 or 120 or 150 && flew >= 0) return_(s);
                    if (flew >= 0 && at - flew > 170) break;
                }
            }, "low");
            Strip("spout", 1500f, 3.1f, (s, things, step) =>
            {
                for (int at = 0; at < 380; at++)
                {
                    step();
                    if (at is 176 or 196 or 218 or 232 or 240 or 262 or 300 or 332) return_(s);
                }
            });
        }

        /// <summary>A road's session ticks them; here the stage does.</summary>
        sealed class Ledges : ILateTick
        {
            public FightContext ctx;
            static readonly System.Reflection.MethodInfo Tick = typeof(ArenaFloors).GetMethod("Tick", Any);
            public void LateTick() => Tick.Invoke(ctx.Floors, new object[] { ctx });
        }

        static List<Texture2D> _tiles;
        static void return_(ActTwoGalleryStage s) => _tiles.Add(s.Shoot(W, H));

        static void Strip(string name, float px, float size, Action<ActTwoGalleryStage, ArenaThings, Action> play, string ledge = null)
        {
            _tiles = new List<Texture2D>();
            using var s = new ActTwoGalleryStage("dev.arena");
            var road = s.Road;
            s.Ground((float)road.Encounters[0].Gate - 13f, (float)road.Encounters[0].Gate);
            var floors = s.Fight.Floors = ArenaFloors.Build(s.Hero.transform.parent, road);
            s.Fight.LateTicks.Add(new Ledges { ctx = s.Fight });
            typeof(Fighter).GetField("ShownByHand", Any).SetValue(null, true);
            var things = s.Fight.Things = ArenaThings.Build(s.Fight, s.Hero.transform.parent, road);
            var foe = s.Enter(OrderGuard.Id);
            s.Effects = true;
            float x = (float)JsUnits.PxToMetres(px), y = ledge == null ? 0f : 1.72f;
            void Stand(Fighter f, float at, float up, float face, IInputSource input) { s.Stand(f, at, face, input); f.rb.position = new Vector2(at, up + .02f); f.transform.position = new Vector3(at, up + .02f, 0f); }
            Stand(s.Hero, x, y, 1f, new Told());
            Stand(foe, x + (name == "spout" ? -1.4f : name == "flamer" ? 6.1f : 4.6f), 0f, -1f, s.Still(foe));
            s.Look(new Vector2(x + (name == "spout" ? -1f : name == "flamer" ? 3.6f : 2.4f), size * .78f), size);
            s.Rig.Snap();
            play(s, things, () => { s.Step(); things.Tick(0); });
            int across = 4, down = (_tiles.Count + across - 1) / across;
            if (_tiles.Count == 0) { Debug.LogError("GADGET nothing came of " + name); return; }
            var sheet = new Texture2D(W * across, H * down, TextureFormat.RGB24, false);
            for (int i = 0; i < _tiles.Count; i++)
            {
                sheet.SetPixels32(W * (i % across), H * (down - 1 - i / across), W, H, _tiles[i].GetPixels32());
                Object.DestroyImmediate(_tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log($"GADGET {name}: {_tiles.Count} pictures");
            foreach (var note in ActTwoGalleryStage.Notes) Debug.LogWarning("GADGET " + note);
        }
    }
}
