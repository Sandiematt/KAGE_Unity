using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The falls of every drawn foe, frame by frame (SpriteFall.cs, falls.py). The owner's rule (2026-12-24): he falls straight. They used to fold in half in
    /// the air, some onto their faces, and Kage's finishers left them curled up in a ball on their necks, half in the deck.
    /// </summary>
    public class FoeFallTests
    {
        public enum Route { Knockdown, Launch, HighLaunch, Juggle, FromBehind, KnockOut, KnockOutInTheAir }

        struct Shot
        {
            public FState state;
            public string clip;
            public float exposure, x, y, hips, low, lean, size;
            public bool Falling => state is FState.Launched or FState.Down or FState.KO;
        }

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        public static IEnumerable<string> Foes() => new[]
        {
            global::Kage.Kuroe.Id, global::Kage.Garan.Id, global::Kage.Hisame.Id, global::Kage.Shiden.Id, OrderIronclad.Id, OrderShieldbearer.Id, OrderChainthrower.Id,
            OrderFootman.Id, OrderRunner.Id, HollowShade.Id, HollowFlicker.Id, HollowHusk.Id, global::Kage.Raikon.Id,
        };

        (FightLoop loop, Fighter kage, Fighter foe) Fight(string id)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Foe falls");
            var b = new FightBuilder(_root.transform, 174, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
            b.Build().Begin();
            kage.ResetForRound(-1.5f, 1f);
            foe.ResetForRound(1.5f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            for (int i = 0; i < 20; i++) b.Loop.StepHeadless();
            Assert.IsNotNull(foe.Sprites, id + " is drawn");
            return (b.Loop, kage, foe);
        }

        static void Hit(Fighter foe, Fighter kage, float x, float y, float dmg = 1f, bool launch = true)
        {
            var w = new HitWindow { dmg = (int)dmg, level = HitLevel.Mid, stun = 20, kb = new Vector2(Mathf.Abs(x), y), launch = launch, knockdown = !launch, heavy = true };
            foe.ReceiveHit(new HitInfo { attacker = kage, w = w, dmg = (int)dmg, kb = new Vector2(x, y), contact = foe.Pos + Vector2.up, moveId = "test", window = -1 });
        }

        static Shot Now(Fighter foe)
        {
            var view = foe.Sprites;
            var clip = view.Clip;
            var image = clip.images[clip.At(view.Exposure)];
            float unit = view.Scale / clip.sprites[0].pixelsPerUnit, faces = view.Body.transform.lossyScale.x < 0f ? -1f : 1f;
            Vector2 stands = view.Body.transform.parent.position;
            return new Shot
            {
                state = foe.state, clip = SpriteClips.Base(clip.id), exposure = view.Exposure, x = stands.x, y = stands.y, size = Mathf.Abs(foe.transform.lossyScale.y),
                lean = image.neck is { Length: 2 } n ? Mathf.Atan2(image.pivot[0] - n[0], n[1] - image.pivot[1]) * Mathf.Rad2Deg : 0f,
                hips = SpriteFighterView.Anchor(clip, image.pivot, stands, faces, view.Scale).y,
                low = stands.y + (2 - image.anchor[1] * image.rect[3]) * unit,
            };
        }

        List<Shot> Play(string id, Route route)
        {
            var (loop, kage, foe) = Fight(id);
            foe.health = foe.maxHealth;
            var shots = new List<Shot> { Now(foe) };
            void Step(int n = 1) { for (int i = 0; i < n; i++) { loop.StepHeadless(); shots.Add(Now(foe)); } }
            switch (route)
            {
                case Route.Knockdown: Hit(foe, kage, 2f, -1f, launch: false); break;
                case Route.Launch: Hit(foe, kage, 2f, 5.5f); break;
                case Route.HighLaunch: Hit(foe, kage, 3f, 8f); break;
                case Route.Juggle: Hit(foe, kage, 2f, 5.5f); Step(22); Hit(foe, kage, 1.5f, 4f); break;
                case Route.FromBehind: Hit(foe, kage, -2f, 5f); break;
                case Route.KnockOut: foe.health = 1f; Hit(foe, kage, 2f, 1f, 50f, false); break;
                case Route.KnockOutInTheAir: Hit(foe, kage, 2f, 6f); Step(18); foe.health = 1f; Hit(foe, kage, 2f, 2f, 50f); break;
            }
            for (int i = 0; i < 300; i++)
            {
                Step();
                if (foe.move != null && (foe.move == foe.moves.getUp || foe.move == foe.moves.getUpFront)) break;
            }
            return shots;
        }

        /// <summary>
        /// By every route: his hips go with the body, never by a jump; he only ever goes further over, until he is level on his back; and he lies on the deck,
        /// not above it and not in it.
        /// </summary>
        [Test]
        public void HeFallsStraight_OverBackwards_AndLiesFlat([ValueSource(nameof(Foes))] string id)
        {
            var wrong = new List<string>();
            foreach (Route route in System.Enum.GetValues(typeof(Route)))
            {
                var shots = Play(id, route);
                Assert.IsTrue(shots.Any(s => s.Falling), $"{id} {route}: he falls");
                float furthest = 0f;
                int blows = 0;
                for (int i = 1; i < shots.Count; i++)
                {
                    var (a, b) = (shots[i - 1], shots[i]);
                    if (!b.Falling) { furthest = 0f; continue; }
                    string at = $"{route} frame {i} ({b.state} {b.clip} {b.exposure:0.0}): ";
                    if (Mathf.Abs(b.hips - a.hips) > .2f * b.size) wrong.Add(at + $"his hips jump {b.hips - a.hips:0.00} m");
                    if (Mathf.Abs(b.x - a.x) > .3f) wrong.Add(at + $"he jumps {b.x - a.x:0.00} m along the deck");
                    if (b.low < -.16f * b.size) wrong.Add(at + $"he is {-b.low:0.00} m through the deck");
                    if (b.lean < furthest - 16f)
                    {
                        if (!(route is Route.Juggle or Route.KnockOutInTheAir && ++blows <= 2)) wrong.Add(at + $"he comes back up from {furthest:0} to {b.lean:0} degrees");
                        furthest = b.lean;
                    }
                    furthest = Mathf.Max(furthest, Mathf.Min(90f, b.lean));
                }
                var end = shots.Last(s => s.state is FState.Down or FState.KO);
                if (end.lean is < 78f or > 104f) wrong.Add($"{route}: he ends leaning {end.lean:0} degrees, not flat on his back");
                if (end.hips > .38f * end.size) wrong.Add($"{route}: his hips lie {end.hips:0.00} m up");
                if (Mathf.Abs(end.y) > .05f) wrong.Add($"{route}: he lies {end.y:0.00} m off the deck");
            }
            CollectionAssert.IsEmpty(wrong, id);
        }

        /// <summary>The launch ends on the pose the landing goes on from, and he gets up from the one he lies in; a stance of his has all of it too.</summary>
        [Test]
        public void TheClipsOfAFall_MeetOnTheSamePoses([ValueSource(nameof(Foes))] string id)
        {
            var whole = SpriteRoster.Get(id);
            foreach (var set in id == global::Kage.Garan.Id ? new[] { whole, whole.InStance(global::Kage.Garan.CleaverStance) } : new[] { whole })
            {
                var (launched, death, rise) = (set.Clips[SpriteClips.Launched], set.Clips[SpriteClips.Death], set.Clips[SpriteClips.GetUp]);
                Same(launched.images[launched.drawings[^1]], death.images[death.At(.648f * (death.frameCount - .01f))], "the launch and the landing");
                Same(death.images[death.drawings[^1]], rise.images[rise.drawings[0]], "lying and getting up");
                if (set.Clips.TryGetValue(SpriteClips.KnockOutLoser, out var felled)) Same(death.images[death.drawings[^1]], felled.images[felled.drawings[^1]], "lying, felled");
            }

            void Same(SpriteDrawing a, SpriteDrawing b, string what)
            {
                foreach (var (name, p, q, most) in new[] { ("hips", a.pivot, b.pivot, .03f), ("neck", a.neck, b.neck, .04f), ("the weapon's point", a.Blade_Tip, b.Blade_Tip, .12f) })
                    Assert.Less(Vector2.Distance(new Vector2(p[0], p[1]), new Vector2(q[0], q[1])), most, $"{id}, {what}: {name}");
            }
        }

        /// <summary>
        /// Straight: from the moment he is well over, trunk and legs lie in one line. A body that folds is short and tall in its picture, so the picture of
        /// one lying flat is at least twice as long as it is high, his weapon apart.
        /// </summary>
        [Test]
        public void NoFall_EndsCurledUp([ValueSource(nameof(Foes))] string id)
        {
            var whole = SpriteRoster.Get(id);
            foreach (string clip in new[] { SpriteClips.Death, SpriteClips.KnockOutLoser })
            {
                if (!whole.Clips.TryGetValue(clip, out var fall)) continue;
                var last = fall.images[fall.drawings[^1]];
                Assert.Greater(last.rect[2], last.rect[3] * 2f, $"{id} {clip}: {last.rect[2]} wide, {last.rect[3]} high");
                float lean = Mathf.Atan2(last.pivot[0] - last.neck[0], last.neck[1] - last.pivot[1]) * Mathf.Rad2Deg;
                Assert.That(lean, Is.InRange(78f, 104f), $"{id} {clip}: level on his back");
            }
        }
    }
}
