using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Kage;
using Kage.CombatLab;

namespace Kage.CombatLab.Editor
{
    /// <summary><see cref="SpriteClip.Exposure"/>: a sprite clip played by a game move's frames.</summary>
    public sealed class SpritePhaseTests
    {
        static SpriteClip Clip(int count, params int[] strikes) => new() { id = "test", frameCount = count, strikes = strikes };

        static MoveDef Move(int total, params (int from, int to)[] windows)
        {
            var move = new MoveDef("test", "Test", total);
            foreach (var (from, to) in windows) move.hits.Add(new HitWindow { from = from, to = to });
            return move;
        }

        static bool Active(MoveDef move, int frame) => move.hits.Any(h => frame >= h.from && frame <= h.to);

        static int Showing(SpriteClip clip, MoveDef move, float frame) => (int)clip.Exposure(move, frame);

        // Never backwards, never past the clip, live in every window and nowhere before the first or after the last.
        static void Follows(SpriteClip clip, MoveDef move)
        {
            string label = $"{move.id} on {clip.id}";
            float last = 0;
            for (float frame = 0; frame <= move.total + 4; frame += .25f)
            {
                float at = clip.Exposure(move, frame);
                Assert.GreaterOrEqual(at, last, $"{label} runs backwards at frame {frame}");
                Assert.Less(at, clip.frameCount, $"{label} runs past the clip at frame {frame}");
                last = at;
            }
            if (move.hits.Count == 0 || clip.strikes.Length == 0) return;
            int first = move.hits.Min(h => h.from), end = move.hits.Max(h => h.to);
            Assert.AreEqual(clip.strikes[0], clip.Exposure(move, first), $"{label} does not strike at frame {first}");
            for (int frame = 0; frame <= move.total; frame++)
            {
                bool live = clip.Live(Showing(clip, move, frame));
                if (Active(move, frame)) Assert.IsTrue(live, $"{label}: frame {frame} is active, the picture is not");
                else if (frame < first && clip.strikes[0] > 0 || frame > end) Assert.IsFalse(live, $"{label}: the picture strikes at frame {frame}");
            }
        }

        [Test]
        public void OneWindow_OneStrike_MapsTheThreePhases()
        {
            var clip = Clip(15, 7);
            var move = Move(58, (28, 33));
            Follows(clip, move);
            Assert.AreEqual(0, clip.Exposure(move, 0));
            Assert.AreEqual(3.5f, clip.Exposure(move, 14), .001f);
            Assert.AreEqual(6, Showing(clip, move, 27));
            Assert.AreEqual(7, clip.Exposure(move, 28));
            Assert.AreEqual(8, Showing(clip, move, 33));
            Assert.AreEqual(9, clip.Exposure(move, 34), .001f);
            Assert.AreEqual(14, Showing(clip, move, 58));
        }

        [Test]
        public void SeveralWindows_OnSeveralStrikes_EachShowsItsOwn()
        {
            var clip = Clip(20, 4, 9, 14);
            var move = Move(60, (10, 14), (24, 28), (40, 45));
            Follows(clip, move);
            Assert.AreEqual(9, clip.Exposure(move, 24));
            Assert.AreEqual(14, clip.Exposure(move, 40));
            for (int frame = 0; frame <= move.total; frame++)
                Assert.AreEqual(Active(move, frame), clip.Live(Showing(clip, move, frame)), $"frame {frame}");
        }

        [Test]
        public void MoreWindows_ThanStrikes_JoinsTheClosest()
        {
            // Listed out of order: the two windows 2 frames apart become one.
            var clip = Clip(20, 4, 12);
            var move = Move(60, (40, 44), (10, 12), (15, 18));
            Follows(clip, move);
            Assert.AreEqual(12, clip.Exposure(move, 40));
            var one = Clip(12, 5);
            Follows(one, move);
        }

        [Test]
        public void TouchingWindows_KeepTheirStrikes_AndOverlappingOnesShare()
        {
            var clip = Clip(20, 4, 12);
            var touching = Move(40, (10, 14), (15, 20));
            Follows(clip, touching);
            Assert.AreEqual(12, clip.Exposure(touching, 15));
            // One window, so it plays both strikes.
            var overlapping = Move(40, (10, 16), (15, 20));
            Follows(clip, overlapping);
            Assert.Less(Showing(clip, overlapping, 15), 12);
        }

        [Test]
        public void OneWindow_OnAMultiStrikeClip_PlaysEveryStrike()
        {
            var clip = Clip(20, 4, 9, 14);
            var move = Move(50, (12, 29));
            Follows(clip, move);
            var shown = new HashSet<int>();
            for (int frame = 12; frame <= 29; frame++) shown.Add(Showing(clip, move, frame));
            CollectionAssert.AreEquivalent(new[] { 4, 5, 9, 10, 14, 15 }, shown);
        }

        [Test]
        public void AdjacentStrikes_AndAStrikeOnTheLastExposure_StayInOrder()
        {
            var clip = Clip(10, 2, 4, 6);
            Follows(clip, Move(40, (8, 40)));
            var move = Move(40, (8, 10), (20, 22), (30, 32));
            float last = 0;
            for (float frame = 0; frame <= 40; frame += .25f)
            {
                float at = clip.Exposure(move, frame);
                Assert.GreaterOrEqual(at, last, $"frame {frame}");
                last = at;
            }
            var end = Clip(8, 7);
            var late = Move(30, (20, 24));
            for (int frame = 20; frame <= 30; frame++) Assert.AreEqual(7, Showing(end, late, frame));
        }

        [Test]
        public void NoHits_RunsTheWholeClipOverTheMove()
        {
            var clip = Clip(16, 8);
            var move = Move(40);
            Follows(clip, move);
            Assert.AreEqual(0, clip.Exposure(move, 0));
            Assert.AreEqual(8, clip.Exposure(move, 20), .001f);
            Assert.AreEqual(15, Showing(clip, move, 40));
        }

        [Test]
        public void WindowFromFrameZero_StartsOnTheStrike()
        {
            var clip = Clip(12, 5);
            var move = Move(30, (0, 6));
            Follows(clip, move);
            Assert.AreEqual(5, clip.Exposure(move, 0));
        }

        [Test]
        public void OrderIronclad_EveryMoveOfHisAndTheSunder_StrikeWithTheirHitWindows()
        {
            var set = AssetDatabase.LoadAssetAtPath<SpriteFighterSet>("Assets/Kage/CombatLab/OrderIronclad.asset");
            Assert.IsNotNull(set, "OrderIronclad.asset");
            var def = CharacterCatalog.Get(OrderIronclad.Id);
            var moves = new Dictionary<string, MoveDef>();
            foreach (var move in new MoveSets().For(def).All) moves[move.id] = move;
            foreach (var id in def.abilities)
                if (AbilityCatalog.Get(id)?.move is MoveDef move) moves[move.id] = move;

            int checkedMoves = 0;
            foreach (var clip in set.Clips.Values.Where(c => SpriteClips.IsAttack(c.id) && c.sources == null))      // the drawn ones
            {
                var shows = new[] { clip.id }.Concat(clip.moves ?? new string[0]).ToList();
                Assert.IsTrue(shows.Any(moves.ContainsKey), $"{clip.id} shows no move of his");
                foreach (string id in shows)
                {
                    if (!moves.TryGetValue(id, out var move)) continue;
                    Follows(clip, move);
                    checkedMoves++;
                }
            }
            Assert.AreEqual(7, checkedMoves, "moves found for the clips");
        }
    }
}
