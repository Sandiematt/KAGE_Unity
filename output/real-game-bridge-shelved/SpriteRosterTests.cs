using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The sprite roster's contract: every fighter that Tools/kage_combat renders for the game has the standard clips,
    /// shows each of his moves, and strikes on the frame his move does.
    /// </summary>
    public class SpriteRosterTests
    {
        const string Roster = "Assets/Kage/Art/Sprites/Roster";

        static IEnumerable<string> Characters() => Directory.GetDirectories(Roster)
            .SelectMany(d => Directory.GetFiles(d, "*_anims.json"))
            .Select(f => JsonUtility.FromJson<SpriteManifest>(File.ReadAllText(f)).character)
            .Where(c => !string.IsNullOrEmpty(c));

        static SpriteFighterSet Set(string id)
        {
            var set = Resources.Load<SpriteFighterSet>("Sprites/" + id);
            Assert.IsNotNull(set, $"no set for {id}: run Kage > Sprites > Build Roster");
            return set;
        }

        static List<MoveDef> MovesOf(string id)
        {
            var c = CharacterCatalog.Get(id);
            var moves = new MoveSets().Get(WeaponFamilies.FamilyIdOf(c.weaponId) ?? c.family).All.ToList();
            foreach (string ability in c.abilities) if (AbilityCatalog.Get(ability)?.move is MoveDef m) moves.Add(m);
            return moves.Where(m => m != null).Distinct().ToList();
        }

        [Test]
        public void TheRendererAndTheGameAgreeOnTheClipIds()
        {
            string contract = File.ReadAllText("Tools/kage_combat/contract.py");
            foreach (string id in SpriteClips.Required) StringAssert.Contains($"'{id}'", contract);
            Assert.AreEqual(3, SpriteClips.Required.Length - 3, "three loops and three reactions, as in contract.py");
        }

        [TestCaseSource(nameof(Characters))]
        public void AFighterKeepsTheContract(string id)
        {
            var set = Set(id);
            CollectionAssert.IsEmpty(SpriteClips.Problems(set.Library));
            Assert.AreEqual(id, set.Character);
            Assert.IsNotNull(CharacterCatalog.Get(id));
            Assert.AreEqual(set.Clips.Values.Sum(c => c.images.Length), set.sprites.Length);
        }

        [TestCaseSource(nameof(Characters))]
        public void EveryMoveHasAPictureAndClipsNameRealMoves(string id)
        {
            var set = Set(id);
            var moves = MovesOf(id);
            Assert.Greater(moves.Count, 8);
            foreach (var move in moves.Where(m => m.hits.Count > 0))
            {
                var clip = set.ForMove(move.id) ?? SpriteTiming.Closest(move, set.Clips.Values);
                Assert.IsNotNull(clip, move.id);
                if (move.hits[0].points[0] is HitPoint.FootN or HitPoint.FootF)
                    Assert.AreEqual("kick", clip.attackType, move.id + " strikes with a foot");
            }
            var known = moves.Select(m => m.id).ToHashSet();
            foreach (var clip in set.Clips.Values)
            {
                if (SpriteClips.IsAttack(clip.id)) Assert.IsTrue(known.Contains(clip.id), $"{clip.id} is not a move of {id}");
                foreach (string move in clip.moves) Assert.IsTrue(known.Contains(move), $"{clip.id} names {move}, which is not a move of {id}");
            }
        }

        [TestCaseSource(nameof(Characters))]
        public void ThePictureStrikesOnTheFrameTheMoveDoes(string id)
        {
            var set = Set(id);
            foreach (var move in MovesOf(id).Where(m => m.hits.Count > 0))
            {
                var clip = set.ForMove(move.id) ?? SpriteTiming.Closest(move, set.Clips.Values);
                if (!SpriteClips.IsAttack(clip.id)) continue;
                int strike = clip.strikes[0], open = move.hits[0].from;
                Assert.Less(SpriteTiming.Attack(move, clip, open - .02f), strike, move.id + " strikes early");
                Assert.AreEqual(strike, SpriteTiming.Attack(move, clip, open), .001f, move.id);
                Assert.IsTrue(clip.Live((int)SpriteTiming.Attack(move, clip, move.hits[0].to)), move.id + " ends its strike early");
                float last = -1;
                for (float t = 0; t <= move.total + 2; t += .25f)
                {
                    float at = SpriteTiming.Attack(move, clip, t);
                    Assert.GreaterOrEqual(at, last, move.id + " runs backwards");
                    Assert.Less(at, clip.frameCount);
                    last = at;
                }
            }
        }

        [TestCaseSource(nameof(Characters))]
        public void OnlyStepsAndFallsHaveInBetweens(string id)
        {
            foreach (var clip in Set(id).Clips.Values)
            {
                bool smooth = clip.id is SpriteClips.Idle or SpriteClips.Walk or SpriteClips.Run or SpriteClips.Death;
                Assert.AreEqual(smooth ? Mathf.CeilToInt(clip.frameCount * 24f / clip.fps) : clip.frameCount, clip.drawings.Length, clip.id);
            }
        }
    }
}
