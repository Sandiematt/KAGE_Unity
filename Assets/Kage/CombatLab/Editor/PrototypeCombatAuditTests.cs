using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kage;
using Kage.CombatLab;

namespace Kage.CombatLab.Editor
{
    public sealed class PrototypeCombatAuditTests
    {
        static SpriteFighterSet LoadSet(string path)
        {
            var set = AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(path);
            Assert.IsNotNull(set, $"Missing SpriteFighterSet at {path}");
            return set;
        }

        [Test]
        public void T1_ManifestContract_KageAndRosterShareStandard()
        {
            var kage = LoadSet("Assets/Kage/CombatLab/KageCombat.asset");
            var ironclad = LoadSet("Assets/Kage/CombatLab/OrderIronclad.asset");

            var ironcladProblems = SpriteClips.Problems(ironclad.Library);
            var kageProblems = SpriteClips.Problems(kage.Library);

            Debug.Log($"[Audit T1] Ironclad problems ({ironcladProblems.Count}): {string.Join("; ", ironcladProblems)}");
            Debug.Log($"[Audit T1] Kage problems ({kageProblems.Count}): {string.Join("; ", kageProblems)}");

            Assert.That(ironcladProblems, Is.Empty, "OrderIronclad manifest has contract problems");
            Assert.That(kageProblems, Is.Empty,
                $"KageCombat manifest violates shared SpriteClips contract ({kageProblems.Count} issues): " +
                string.Join(" | ", kageProblems.Take(8)));
        }

        [Test]
        public void T2_AssemblyBoundary_RuntimeCanReferenceSpriteView()
        {
            var runtimeAsm = typeof(FighterRig).Assembly;
            var combatLabAsm = typeof(SpriteFighterView).Assembly;
            bool canReference = runtimeAsm == combatLabAsm ||
                runtimeAsm.GetReferencedAssemblies().Any(r => r.Name == combatLabAsm.GetName().Name);

            Debug.Log($"[Audit T2] FighterRig asm={runtimeAsm.GetName().Name}, SpriteFighterView asm={combatLabAsm.GetName().Name}, canReference={canReference}");

            Assert.IsTrue(canReference,
                $"Kage.Runtime ({runtimeAsm.GetName().Name}) CANNOT reference SpriteFighterView/SpriteFighterSet in {combatLabAsm.GetName().Name}. " +
                "Main game cannot consume Prototype sprite pipeline until SpriteClips/SpriteFighterSet/SpriteFighterView move into Kage.Runtime (or a shared asmdef).");
        }

        [Test]
        public void T3_HeavyFoe_AllAttacksWired_AndKickUsesContactAnchor()
        {
            var ironclad = LoadSet("Assets/Kage/CombatLab/OrderIronclad.asset");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Prototype.unity", OpenSceneMode.Additive);
            try
            {
                var foe = scene.GetRootGameObjects()
                    .Select(r => r.GetComponentInChildren<HeavyFoe>(true))
                    .FirstOrDefault(f => f != null);
                Assert.IsNotNull(foe, "HeavyFoe not found in Prototype.unity");

                var manifestAttacks = ironclad.Clips.Values
                    .Where(c => SpriteClips.IsAttack(c.id) && c.sources == null)      // the drawn ones: the game cuts its splices together, the sandbox has no use for them
                    .Select(c => c.id)
                    .ToList();
                var wiredAttacks = (foe.attacks ?? Array.Empty<HeavyFoe.Attack>())
                    .Select(a => a.clip)
                    .ToHashSet();
                var unwired = manifestAttacks.Where(id => !wiredAttacks.Contains(id)).ToList();

                // The kick must land with the foot (contact), not with the hammer hauled back behind him (Blade_Tip).
                var kick = ironclad.Clips["cleaver.kick"];
                int strike = kick.strikes[0];
                var tip = SpriteFighterView.Anchor(kick, kick.frames[strike].Blade_Tip, Vector2.zero, 1f);
                var contact = SpriteFighterView.Anchor(kick, kick.frames[strike].contact, Vector2.zero, 1f);
                var (footHits, hammerHits) = KickReach(ironclad, strike, contact, tip);

                Debug.Log($"[Audit T3] Manifest attacks: [{string.Join(", ", manifestAttacks)}] | Wired: [{string.Join(", ", wiredAttacks)}] | Unwired: [{string.Join(", ", unwired)}]");
                Debug.Log($"[Audit T3] cleaver.kick @ strike {strike}: Blade_Tip=({tip.x:F2},{tip.y:F2}) vs contact=({contact.x:F2},{contact.y:F2}); Reaches at the foot={footHits}, at the hammer={hammerHits}");

                Assert.That(unwired, Is.Empty,
                    $"Rendered attack clip(s) exist in OrderIronclad.asset but are NOT wired in Prototype HeavyFoe.attacks: {string.Join(", ", unwired)}");
                Assert.IsTrue(footHits, $"HeavyFoe.Reaches() misses Kage standing at the kicking foot ({contact.x:F2}) of cleaver.kick.");
                Assert.IsFalse(hammerHits, $"HeavyFoe.Reaches() hits Kage behind him, where only the hammer ({tip.x:F2}) is, during cleaver.kick.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Asks HeavyFoe.Reaches() on the strike of cleaver.kick: Kage at the foot, then Kage in the air by the hammer.</summary>
        static (bool foot, bool hammer) KickReach(SpriteFighterSet ironclad, int strike, Vector2 contact, Vector2 tip)
        {
            var go = new GameObject("AuditKickFoe");
            var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(go.transform);
            try
            {
                var view = go.AddComponent<SpriteFighterView>();
                view.set = ironclad;
                view.body = bodyGo.GetComponent<SpriteRenderer>();
                var box = go.AddComponent<BoxCollider2D>();
                var foe = go.AddComponent<HeavyFoe>();
                foe.view = view;
                foe.hurtbox = box;
                foe.attacks = new[] { new HeavyFoe.Attack { clip = "cleaver.kick", far = contact.x, weight = 1, push = 7 } };
                foe.Meet(CombatArena.Size);
                foe.Place(0f, 1.8f);
                const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(HeavyFoe).GetField("attack", Any).SetValue(foe, foe.attacks[0]);
                typeof(HeavyFoe).GetMethod("Play", Any).Invoke(foe, new object[] { "cleaver.kick" });
                typeof(HeavyFoe).GetProperty("Frame").SetValue(foe, strike);
                return (foe.Reaches(new Vector2(contact.x, 0f)), foe.Reaches(new Vector2(tip.x - .2f, tip.y - 2f)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void T4_HeavyFoe_Reaches_ChecksOverheadHeightAndAiFarRange()
        {
            var ironclad = LoadSet("Assets/Kage/CombatLab/OrderIronclad.asset");
            var go = new GameObject("AuditFoe");
            var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(go.transform);
            try
            {
                var view = go.AddComponent<SpriteFighterView>();
                view.set = ironclad;
                view.body = bodyGo.GetComponent<SpriteRenderer>();
                var box = go.AddComponent<BoxCollider2D>();
                var foe = go.AddComponent<HeavyFoe>();
                foe.view = view;
                foe.hurtbox = box;
                foe.attacks = new[]
                {
                    new HeavyFoe.Attack { clip = "ironclad.sunder", far = 2.6f, weight = 1, push = 9 },
                    new HeavyFoe.Attack { clip = "cleaver.slam", far = 2.5f, weight = 1, push = 8 },
                    new HeavyFoe.Attack { clip = "cleaver.charge", far = 2.5f, weight = .7f, push = 11, around = true }
                };
                foe.Meet(CombatArena.Size);
                foe.Place(0f, 1.8f);

                // Measure actual reach vs AI 'far' trigger distance
                var issues = new List<string>();
                foreach (var a in foe.attacks)
                {
                    var c = ironclad.Clips[a.clip];
                    int s = c.strikes[0];
                    var tip = SpriteFighterView.Anchor(c, c.frames[s].Blade_Tip, Vector2.zero, 1f);
                    float maxReachWithBody = tip.x + 0.35f; // HeavyFoe.BodyHalf = 0.35f
                    Debug.Log($"[Audit T4] {a.clip}: Blade_Tip=({tip.x:F2},{tip.y:F2}), maxReach={maxReachWithBody:F2}, AI.far={a.far:F2}");
                    if (a.far > maxReachWithBody + 0.25f)
                        issues.Add($"{a.clip}: AI starts at far={a.far:F2} but strike reach is only {maxReachWithBody:F2}");
                }

                // Check overhead height: put foe on strike exposure of ironclad.sunder and test airborne Kage at y=1.35 (inside weapon arc!)
                const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
                var sunder = ironclad.Clips["ironclad.sunder"];
                typeof(HeavyFoe).GetField("attack", Any).SetValue(foe, foe.attacks[0]);
                typeof(HeavyFoe).GetMethod("Play", Any).Invoke(foe, new object[] { "ironclad.sunder" });
                typeof(HeavyFoe).GetProperty("Frame").SetValue(foe, sunder.strikes[0]);
                var tipSunder = SpriteFighterView.Anchor(sunder, sunder.frames[sunder.strikes[0]].Blade_Tip, Vector2.zero, 1f);
                var tipBefore = SpriteFighterView.Anchor(sunder, sunder.frames[sunder.strikes[0] - 1].Blade_Tip, Vector2.zero, 1f);
                bool hitsLowJump = foe.Reaches(new Vector2(1.2f, 1.35f));

                Debug.Log($"[Audit T4] ironclad.sunder overhead arc tipY: pre={tipBefore.y:F2} -> strike={tipSunder.y:F2}; Reaches(y=1.35)={hitsLowJump}");
                if (!hitsLowJump && Mathf.Max(tipBefore.y, tipSunder.y) > 1.5f)
                    issues.Add($"ironclad.sunder swings overhead through y={Mathf.Max(tipBefore.y, tipSunder.y):F2} but hardcoded Clear=1.25f makes it whiff against feet.y=1.35");

                Assert.That(issues, Is.Empty, string.Join(" | ", issues));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void T5_OrderIronclad_SpriteTiming_Vs_RuntimeMoveDefs()
        {
            var ironcladSet = LoadSet("Assets/Kage/CombatLab/OrderIronclad.asset");
            var def = CharacterCatalog.Get(OrderIronclad.Id);
            Assert.IsNotNull(def, "OrderIronclad CharacterDef missing");

            var runtimeMoves = new Dictionary<string, MoveDef>();
            foreach (var m in new MoveSets().For(def).All) runtimeMoves[m.id] = m;
            foreach (var abId in def.abilities)
            {
                var ab = AbilityCatalog.Get(abId);
                if (ab?.move != null) runtimeMoves[ab.move.id] = ab.move;
            }

            var drifts = new List<string>();
            foreach (var clip in ironcladSet.Clips.Values.Where(c => SpriteClips.IsAttack(c.id) && c.sources == null))
            {
                // the first of his moves the clip shows: its own, else the first it names
                var move = new[] { clip.id }.Concat(clip.moves ?? Array.Empty<string>()).Select(id => runtimeMoves.TryGetValue(id, out var m) ? m : null).FirstOrDefault(m => m != null);
                if (move == null)
                {
                    drifts.Add($"{clip.id}: no matching runtime MoveDef");
                    continue;
                }
                float spriteWindup = clip.strikes[0] / (float)clip.fps;
                float spriteTotal = clip.frameCount / (float)clip.fps;
                float moveRate = Mathf.Max(0.1f, def.moveRate);
                float rtWindup = (move.hits.Count > 0 ? move.hits[0].from : 0) / (60f * moveRate);
                float rtTotal = move.total / (60f * moveRate);
                float windupDelta = spriteWindup - rtWindup;
                float totalDelta = spriteTotal - rtTotal;

                Debug.Log($"[Audit T5] {clip.id}: sprite(windup={spriteWindup:F2}s, total={spriteTotal:F2}s) vs runtime(windup={rtWindup:F2}s, total={rtTotal:F2}s) | delta=({windupDelta:+0.00;-0.00}s, {totalDelta:+0.00;-0.00}s)");
                if (Mathf.Abs(windupDelta) > 0.12f)
                    drifts.Add($"{clip.id}: strike timing drifts by {windupDelta:+0.00;-0.00}s (sprite {spriteWindup:F2}s vs runtime MoveDef {rtWindup:F2}s)");
            }

            Assert.That(drifts, Is.Empty,
                "Sprite strike timing diverges from real game MoveDef frame data (hitboxes will fire out of sync with sprites when integrated): " +
                string.Join(" | ", drifts));
        }

        [Test]
        public void T6_HeavyFoe_ZeroStartupAutoBlock_OnFourthConsecutiveHit()
        {
            var ironclad = LoadSet("Assets/Kage/CombatLab/OrderIronclad.asset");
            var go = new GameObject("AuditBlockFoe");
            var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(go.transform);
            try
            {
                var view = go.AddComponent<SpriteFighterView>();
                view.set = ironclad;
                view.body = bodyGo.GetComponent<SpriteRenderer>();
                var box = go.AddComponent<BoxCollider2D>();
                var foe = go.AddComponent<HeavyFoe>();
                foe.view = view;
                foe.hurtbox = box;
                foe.attacks = Array.Empty<HeavyFoe.Attack>();
                foe.Meet(CombatArena.Size);
                foe.Place(2f, 0f);

                bool h1 = foe.Take(1, 0f);
                bool h2 = foe.Take(1, 0f);
                bool h3 = foe.Take(1, 0f);
                string stateBefore4th = foe.State;
                bool h4 = foe.Take(1, 0f);
                string stateAfter4th = foe.State;

                Debug.Log($"[Audit T6] Hits: h1={h1}, h2={h2}, h3={h3} (state={stateBefore4th}), h4={h4} (state={stateAfter4th})");
                Assert.IsFalse(h4 && stateBefore4th == "HitRecoil", "Sanity");
                // Flag the architectural finding: 4th hit auto-blocks instantly OUT OF HitRecoil with 0 startup!
                Assert.IsTrue(h4 || stateBefore4th == "Block",
                    $"HeavyFoe auto-blocked the 4th hit with 0 startup frames directly out of '{stateBefore4th}' (no guard startup, and CombatArena plays zero clash spark/hitstop on block).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
