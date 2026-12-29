using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage with each weapon that is not a katana, as the player holds it, with the moves of the weapon's own style. A weapon whose set is not
    /// built yet is skipped. Each set names every move, draws every blow while it is live and within the picture's slide of its hit point, and
    /// borrows the clips without the weapon from his own set. What holds for every sprite fighter is in <see cref="SpriteFighterTests"/>.
    /// </summary>
    public class KageWeaponSpriteTests
    {
        static IEnumerable<string> Weapons() => SpriteRoster.KageWeapons.Keys;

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

        static SpriteFighterSet Set(string weapon)
        {
            var set = SpriteRoster.Get(SpriteRoster.KageWeapons[weapon]);
            if (set == null) Assert.Ignore(weapon + " has no sprite set yet");
            return set;
        }

        (FightLoop loop, Fighter kage) Fight(string weapon)
        {
            _root = new GameObject("Kage's weapons");
            var b = new FightBuilder(_root.transform, 189, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            var kage = b.Spawn(def, 0, new ScriptedInput());
            b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new ScriptedInput());
            b.Build().Begin();
            return (b.Loop, kage);
        }

        /// <summary>Everything he can play with it: his style's moves too, the answers that follow, and the kunai, which no set holds.</summary>
        static List<MoveDef> MovesOf(Fighter kage) => SpriteFighterTests.MovesOf(kage)
            .Append((MoveDef)typeof(Fighter).GetField("KunaiThrow", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Distinct().ToList();

        static void Start(Fighter kage, MoveDef move)
        {
            kage.input = SpriteFighterTests.HandsFor(move);
            kage.ResetForRound(-4f, 1f);
            kage.BeginFight();
            if (move.airborne) kage.rb.position = kage.transform.position = new Vector2(-4f, 9f);
            kage.StartMove(move);
        }

        [TestCaseSource(nameof(Weapons))]
        public void NoMove_UsesAFallback(string weapon)
        {
            var set = Set(weapon);
            var (_, kage) = Fight(weapon);
            Assert.AreSame(set, kage.Sprites.Set);
            Assert.IsNotNull(kage.Ink, "his strokes follow the drawn weapon");
            var moves = MovesOf(kage);
            CollectionAssert.IsEmpty(moves.Where(m => m != kage.moves.getUp && m != kage.moves.getUpFront && set.ForMove(m.id) == null).Select(m => m.id),
                "moves with no drawing of their own");
            CollectionAssert.IsEmpty(SpriteClips.Missing(set.Library), "a launch and a get-up too");
            foreach (string state in SpriteClips.Required.Concat(SpriteClips.Later).Concat(new[] { "Crouch", "Jump", "Parry" }))
                Assert.IsTrue(set.Clips.ContainsKey(state), state);
            // SpriteFighterTests plays the family's own moves on the set as well, where his style has others in their place
            var known = moves.Concat(new MoveSets().Get(kage.Family.id).All).Select(m => m.id).ToHashSet();
            CollectionAssert.IsEmpty(set.Clips.Values.SelectMany(c => c.moves ?? new string[0]).Where(m => !known.Contains(m)), "names of no move of his");
        }

        [TestCaseSource(nameof(Weapons))]
        public void EveryBlow_IsDrawnWhileItIsLive_AndWhereItLands(string weapon)
        {
            Set(weapon);
            var (loop, kage) = Fight(weapon);
            var report = new List<string>();
            var wrong = new List<string>();
            foreach (var move in MovesOf(kage).Where(m => m.hits.Count > 0))
            {
                Start(kage, move);
                float lands = float.MinValue, drawn = float.MinValue;
                var struck = new HashSet<HitWindow>();
                for (int i = 0; i < move.total && (i == 0 || kage.move == move); i++)
                {
                    loop.StepHeadless();
                    if (kage.move != move) break;
                    foreach (var w in move.hits.Where(w => kage.moveFrame >= w.from && kage.moveFrame <= w.to))
                    {
                        struck.Add(w);
                        var clip = kage.Sprites.Clip;
                        if (!clip.Live((int)kage.Sprites.Exposure)) wrong.Add($"{move.id} frame {kage.moveFrame}: {clip.id} strikes nothing at {kage.Sprites.Exposure:F1}");
                        lands = Mathf.Max(lands, (SpriteFighterTests.Tip(kage, w).x - kage.Pos.x) * kage.facing);
                        drawn = Mathf.Max(drawn, (kage.Sprites.Contact.x - kage.Pos.x) * kage.facing - kage.Sprites.Slide);
                    }
                }
                report.Add($"{move.id} ({kage.Sprites.Set.ForMove(move.id)?.id}): lands {lands:F2}, drawn {drawn:F2}, drawn-hit {drawn - lands:+0.00;-0.00}");
                if (struck.Count < move.hits.Count) wrong.Add($"{move.id} drew {struck.Count} of {move.hits.Count} blows");
                if (Mathf.Abs(lands - drawn) > SpriteBridge.MaxSlide) wrong.Add($"{move.id} is drawn {drawn - lands:+0.00;-0.00} m from where it lands");
            }
            Debug.Log($"[Weapon reach] {weapon}\n" + string.Join("\n", report));
            CollectionAssert.IsEmpty(wrong, string.Join("\n", report));
        }

        /// <summary>
        /// Kicks, throws and rolls are his own set's sprites, so nothing is in memory twice, and none of his weapon's blows is a katana's. The two weapons drawn
        /// with his old hair on show them as they were before his own sheets went bald (SpriteLent).
        /// </summary>
        [TestCaseSource(nameof(Weapons))]
        public void WhatItBorrows_IsHisOwn_AndShowsNoDrawnKatana(string weapon)
        {
            var set = Set(weapon);
            var his = SpriteRoster.Get(KageCharacter.Id);
            bool haired = SpriteRoster.WithHair.Contains(set.Library.id);
            string folder = "/" + string.Concat(SpriteRoster.KageWeapons[weapon].Split('_').Select(w => char.ToUpperInvariant(w[0]) + w[1..])) + "/";
            float added = 0f;
            foreach (var clip in set.Clips.Values)
            {
                string path = AssetDatabase.GetAssetPath(clip.sprites[0].texture);
                if (path.Contains(folder)) { added += (float)clip.sprites[0].texture.width * clip.sprites[0].texture.height / (1 << 20); continue; }
                StringAssert.Contains(haired ? "/KageLent/" : "/KageCombat/", path, clip.id);
                if (!haired) CollectionAssert.AreEqual(his.Clips[clip.id].sprites, clip.sprites, clip.id + ": his very sprites");
                Assert.AreEqual("sheathed", clip.weapon, clip.id + " would put his katana in his hand");
            }
            Debug.Log($"[Weapon memory] {weapon}: {added:F1} MB of its own as BC7");
        }
    }
}
