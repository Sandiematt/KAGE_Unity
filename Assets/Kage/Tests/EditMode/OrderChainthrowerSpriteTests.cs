using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What no shared test covers for the Chainthrower's drawings: the chain runs unbroken from his hand to the sickle and to the
    /// weight, and his casts hit nothing along a chain that isn't drawn.
    /// </summary>
    public class OrderChainthrowerSpriteTests
    {
        const string Folder = "Assets/Kage/Art/Sprites/Roster/OrderChainthrower/";
        const byte Opaque = 128;

        readonly Dictionary<string, (Color32[] pixels, int width)> _sheets = new();

        (Color32[] pixels, int width) Sheet(SpriteClip clip)
        {
            if (_sheets.TryGetValue(clip.fileName, out var found)) return found;
            var texture = new Texture2D(2, 2);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(Folder + clip.fileName)), clip.fileName);
            found = (texture.GetPixels32(), texture.width);
            Object.DestroyImmediate(texture);
            return _sheets[clip.fileName] = found;
        }

        // A manifest point, in parts of a cell with the feet at (.5, .15), as a pixel inside the drawing's crop.
        static Vector2 InCrop(SpriteClip clip, SpriteDrawing image, float[] uv) => new(
            image.anchor[0] * image.rect[2] + (uv[0] - .5f) * clip.cellWidth,
            image.anchor[1] * image.rect[3] + (uv[1] - .15f) * clip.cellHeight);

        bool Solid(SpriteClip clip, SpriteDrawing image, int x, int y)
        {
            if (x < 0 || y < 0 || x >= image.rect[2] || y >= image.rect[3]) return false;
            var (pixels, width) = Sheet(clip);
            return pixels[(image.rect[1] + y) * width + image.rect[0] + x].a >= Opaque;
        }

        bool Near(SpriteClip clip, SpriteDrawing image, Vector2 at, float radius, System.Func<int, int, bool> also = null)
        {
            int r = Mathf.CeilToInt(radius);
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > radius * radius) continue;
                    int px = Mathf.RoundToInt(at.x) + x, py = Mathf.RoundToInt(at.y) + y;
                    if (Solid(clip, image, px, py) && (also == null || also(px, py))) return true;
                }
            return false;
        }

        /// <summary>Every opaque pixel joined to the hips.</summary>
        bool[] Body(SpriteClip clip, SpriteDrawing image)
        {
            int w = image.rect[2], h = image.rect[3];
            var reached = new bool[w * h];
            var open = new Stack<int>();
            void Take(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h || reached[y * w + x] || !Solid(clip, image, x, y)) return;
                reached[y * w + x] = true;
                open.Push(y * w + x);
            }
            Vector2 hips = InCrop(clip, image, image.pivot);
            for (int r = 0; r < 40 && open.Count == 0; r++)
                for (int y = -r; y <= r && open.Count == 0; y++)
                    for (int x = -r; x <= r && open.Count == 0; x++)
                        Take(Mathf.RoundToInt(hips.x) + x, Mathf.RoundToInt(hips.y) + y);
            while (open.Count > 0)
            {
                int at = open.Pop();
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        Take(at % w + x, at / w + y);
            }
            return reached;
        }

        [Test]
        public void TheChainRunsUnbrokenToTheSickleAndTheWeightInEveryDrawing()
        {
            var set = SpriteRoster.Get(OrderChainthrower.Id);
            Assert.IsNotNull(set);
            var broken = new List<string>();
            foreach (var clip in set.Clips.Values.Where(c => c.sources == null))      // a splice shows pictures of these (SpriteSplice)
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var image = clip.images[i];
                    var body = Body(clip, image);
                    foreach (var (name, uv) in new[] { ("sickle", image.Blade_Tip), ("weight", image.Off_Hilt) })
                        if (!Near(clip, image, InCrop(clip, image, uv), 14f, (x, y) => body[y * image.rect[2] + x]))
                            broken.Add($"{clip.id} drawing {i}: the {name} is not joined to him");
                }
            Assert.IsEmpty(broken, string.Join("\n", broken));
        }

        static readonly string[] Casts = { "chainthrower.lash", "chainthrower.snare" };

        [Test]
        public void ACastHitsOnlyWhereItsChainIsDrawn()
        {
            var mode = Physics2D.simulationMode;
            var root = new GameObject("Chainthrower cast");
            try
            {
                var b = new FightBuilder(root.transform, 7, manualClock: true);
                b.Context.SpriteFighters = true;
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var foe = b.Spawn(CharacterCatalog.Get(OrderChainthrower.Id), 1, new ScriptedInput());
                var context = b.Build();
                context.Begin();
                var snare = AbilityCatalog.Get(OrderChainthrower.SnareId).move;
                var lash = ((OrderChainthrowerMoves)foe.moves).lash;
                var report = new List<string>();
                var wrong = new List<string>();
                foreach (var move in new[] { lash, snare })
                {
                    kage.ResetForRound(-8f, 1f);
                    foe.ResetForRound(4f, -1f);
                    foe.BeginFight();
                    b.Loop.StepHeadless();
                    foe.StartMove(move);
                    int sampled = 0;
                    for (int i = 0; i < move.total * 3 && foe.move == move; i++)
                    {
                        b.Loop.StepHeadless();
                        foreach (var w in move.hits.Where(w => foe.move == move && foe.moveFrame >= w.from && foe.moveFrame <= w.to))
                        {
                            Assert.IsTrue(w.chainWhip, move.id);
                            Assert.IsTrue(foe.TryChainWhipWorld(0f, out var hand, out var end, out var bend, out _), move.id);
                            var clip = foe.Sprites.Clip;
                            var image = clip.images[clip.At(foe.Sprites.Exposure)];
                            float pixel = foe.Sprites.Scale / clip.sprites[0].pixelsPerUnit;       // metres a sheet pixel covers
                            // where the drawing on show stands, slid as it is
                            Vector2 feet = foe.Sprites.Contact - SpriteFighterView.Anchor(clip, image.contact, Vector2.zero, foe.facing, foe.Sprites.Scale);
                            for (int k = 0; k <= 8; k++)
                            {
                                Vector2 point = Fighter.ChainBezier(hand, bend, end, Mathf.Lerp(w.bladeFrom, w.bladeTo, k / 8f));
                                Vector2 off = point - feet;
                                var uv = new[]
                                {
                                    .5f + off.x * foe.facing / (pixel * clip.cellWidth),
                                    .15f + off.y / (pixel * clip.cellHeight),
                                };
                                sampled++;
                                if (!Near(clip, image, InCrop(clip, image, uv), Reach / pixel))
                                    wrong.Add($"{move.id} frame {foe.moveFrame}: the chain hits {off.x * foe.facing:0.00} m ahead, {off.y:0.00} m up, where nothing is drawn");
                            }
                        }
                    }
                    Assert.Greater(sampled, 0, move.id + " never struck");
                    report.Add($"{move.id}: {sampled} points of the live chain lie on the drawing");
                }
                Debug.Log(string.Join("\n", report));
                Assert.IsEmpty(wrong, string.Join("\n", wrong.Distinct()));
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        const float Reach = .22f;       // metres between a point of the gameplay chain and the drawn one
    }
}
