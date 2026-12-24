using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The four sub-bosses of Act I in long, rough fights against a Kage who presses everything: struck, thrown about and broken into their second phase
    /// at any moment, they never hang in a state, leave the stage, lose their drawing or turn their back, and the phase always takes hold. And when one
    /// of them falls, nothing he has thrown can still take the win away.
    /// </summary>
    public class SubBossAuditTests
    {
        static readonly string[] Ids = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id };
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        FightContext _context;
        Fighter _kage, _boss;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Fight(string id, int seed, IInputSource kage, IInputSource boss, float apart = 3f)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Audit");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kage);
            _boss = b.Spawn(CharacterCatalog.Get(id), 1, boss);
            _context = b.Build();
            _context.Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2, 1f);
            _boss.ResetForRound(apart / 2, -1f);
            _kage.BeginFight();
            _boss.BeginFight();
            _loop.StepHeadless();
        }

        static ScriptedInput Rough(int seed, int frames)
        {
            var roll = new System.Random(seed);
            var kage = new ScriptedInput();
            for (int at = 0; at < frames;)
            {
                int n = roll.Next(8, 40);
                at += n;
                switch (roll.Next(10))
                {
                    case 0: kage.Add(n); break;
                    case 1: kage.Add(n, buttons: "G"); break;
                    case 2: kage.Add(1, fwd: 1, dy: 1).Add(n, buttons: "S"); break;
                    case 3: kage.Add(1, tapFwd: true).Add(n); break;
                    case 4: kage.Add(n, fwd: -1); break;
                    case 5: kage.Add(n, buttons: "S"); break;
                    case 6: kage.Add(n, dy: -1, buttons: "K"); break;
                    case 7: kage.Add(n, buttons: "K"); break;
                    default: kage.Add(n, fwd: 1); break;
                }
            }
            return kage;
        }

        [TestCaseSource(nameof(Ids))]
        public void ARoughFight_NeverBreaksHim(string id)
        {
            var wrong = new SortedSet<string>();
            const int Frames = 2700;
            for (int seed = 0; seed < 6; seed++)
            {
                Fight(id, 900 + seed, Rough(seed, Frames), new AIInputSource { level = .5f + .1f * (seed % 4) });
                int breaks = 300 + 170 * seed, same = 0, turned = 0, waiting = 0, late = 0;
                string last = "";
                float lastX = _boss.Sprites.X;
                for (int i = 0; i < Frames; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth;
                    // broken at any moment: while he strikes, reels, flies or lies
                    if (i < breaks) _boss.health = _boss.maxHealth;
                    else if (i == breaks) _boss.health = _boss.maxHealth * .5f;
                    else _boss.health = Mathf.Max(_boss.health, _boss.maxHealth * .2f);
                    string at = $"{_boss.state} {_boss.move?.id} ({_boss.Sprites.Clip?.id})";
                    void Wrong(string what) => wrong.Add($"{what}: {at}");

                    var p = _boss.Pos;
                    if (float.IsNaN(p.x + p.y) || p.x < _context.Bounds.Left - .2f || p.x > _context.Bounds.Right + .2f || p.y < -.1f || p.y > 5f) Wrong($"seed {seed}: off the stage at {p}");
                    string now = $"{_boss.state} {_boss.move?.id} {(_boss.IsAttacking ? _boss.moveFrame : 0)}";
                    same = now == last && _boss.state is not (FState.Idle or FState.Walk or FState.Run or FState.Crouch) ? same + 1 : 0;
                    last = now;
                    if (same > 200) { Wrong($"seed {seed}: stuck"); same = 0; }

                    var clip = _boss.Sprites.Clip;
                    if (clip == null || _boss.Sprites.Body.sprite == null) Wrong("no drawing");
                    else if (_boss.Sprites.Exposure < 0f || _boss.Sprites.Exposure >= clip.frameCount) Wrong("past the end of its clip");
                    if (Mathf.Abs(_boss.Sprites.X - lastX) > .75f) Wrong("the drawing jumps");
                    lastX = _boss.Sprites.X;

                    // on his feet with nothing to do he faces Kage
                    bool free = _boss.state is FState.Idle or FState.Walk && Mathf.Abs(_kage.Pos.x - p.x) > .4f;
                    turned = free && (_kage.Pos.x - p.x) * _boss.facing < 0f ? turned + 1 : 0;
                    if (turned > 20) { Wrong("his back to Kage"); turned = 0; }

                    if (i <= breaks + 2) continue;
                    // a blow's hitstop holds the whole fight for a moment
                    late = _boss.Phases.Index == 1 ? 0 : late + 1;
                    if (late == 30) Wrong($"seed {seed}: the second phase never came");
                    waiting = _boss.Phases.InStance ? 0 : waiting + 1;
                    if (waiting == 300) Wrong($"seed {seed}: he never took the second phase's stance");
                    if (id == Garan.Id && _boss.Phases.InStance && i > breaks + 4 && clip != null && SpriteClips.Stance(clip.id) == null &&
                        (!SpriteClips.IsAttack(clip.id) || GaranAbilities.BareHanded.Any(a => AbilityCatalog.Get(a).move == _boss.move))) Wrong("without the cleaver in his second phase");
                }
            }
            CollectionAssert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>The body the fight strikes at is the hidden skeleton's. Its chest and hips have to be inside the picture, or a cut through him misses.</summary>
        [TestCaseSource(nameof(Ids))]
        public void WhereHeIsStruck_IsWhereHeIsDrawn(string id)
        {
            var far = new Dictionary<string, (int frames, int off, float worst)>();
            for (int seed = 0; seed < 3; seed++)
            {
                Fight(id, 950 + seed, Rough(40 + seed, 2400), new AIInputSource { level = .7f });
                _boss.Phases.JumpTo(seed % 2);
                for (int i = 0; i < 2400; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth;
                    _boss.health = _boss.maxHealth;
                    var clip = _boss.Sprites.Clip.id;
                    var box = _boss.Sprites.Body.bounds;
                    float off = 0f;
                    foreach (var bone in new[] { B.Hips, B.Chest })
                    {
                        Vector2 at = _boss.rig.Bone(bone).position, near = box.ClosestPoint(new Vector3(at.x, at.y, box.center.z));
                        off = Mathf.Max(off, Vector2.Distance(at, near));
                    }
                    // A launched body tumbles about its hips and is drawn lying along the line of its feet, so on the way down the two are a little apart
                    // for every sprite fighter (SpriteBridge). Its hurt circles are wider than that.
                    // His back is drawn on the deck from the first touch, while the body may spring off it once more.
                    float may = _boss.state == FState.Launched || (_boss.state == FState.Down && _boss.stateFrame < 30) ? .35f : .15f;
                    far.TryGetValue(clip, out var seen);
                    far[clip] = (seen.frames + 1, seen.off + (off > may ? 1 : 0), Mathf.Max(seen.worst, off));
                }
            }
            string all = string.Join("\n", far.OrderByDescending(p => p.Value.worst).Select(p => $"{p.Key}: up to {p.Value.worst:0.00} m outside the picture, {p.Value.off} of {p.Value.frames} frames"));
            Debug.Log($"[Hurt body] {id}\n{all}");
            CollectionAssert.IsEmpty(far.Where(p => p.Value.off > 0).Select(p => p.Key), all);
        }

        /// <summary>He falls with a wave in the air or a seal on the floor. Kage has won, and stands.</summary>
        [TestCase(Kuroe.Id, KuroeAbilities.BokusekiWaveId)]
        [TestCase(Kuroe.Id, KuroeAbilities.ThunderRedactionId)]
        [TestCase(Garan.Id, GaranAbilities.QuakeId)]
        [TestCase(Hisame.Id, HisameAbilities.RainGustId)]
        [TestCase(Hisame.Id, HisameAbilities.InazumaStepId)]
        [TestCase(Shiden.Id, ShidenAbilities.RaijinLanceId)]
        public void WhatABeatenBossHasThrown_GoesWithHim(string id, string ability)
        {
            Fight(id, 990, new ScriptedInput(), new ScriptedInput(), 5f);
            _boss.Phases.JumpTo(1);
            _boss.StartMove(AbilityCatalog.Get(ability).move);
            for (int i = 0; i < 120 && _context.Projectiles.Count + _context.Hazards.Count == 0; i++) _loop.StepHeadless();
            Assert.Greater(_context.Projectiles.Count + _context.Hazards.Count, 0, "something is on its way");
            _boss.health = 1f;
            _boss.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 50, kb = new Vector2(2f, 2f), contact = _boss.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 50, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Assert.AreEqual(FState.KO, _boss.state);
            float health = _kage.health;
            for (int i = 0; i < 200; i++) _loop.StepHeadless();
            Assert.AreEqual(0, _context.Projectiles.Count + _context.Hazards.Count);
            Assert.AreEqual(health, _kage.health, "nothing hits a Kage who has won");
        }
    }
}
