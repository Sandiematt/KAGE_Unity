using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// No sprite foe flickers (the owner's report of 2026-12-24: Kuroe did). She was never hidden, tinted or drawn out of order. Her stances held the brush
    /// in different places: 24 degrees standing, 53 walking, 98 on guard, and she shifts a step or raises her guard for a moment about once a second. Each time the
    /// two-metre brush leapt a metre in one frame and back a moment later. So this follows what is drawn, frame by frame, through real fights, and the weapon
    /// may only leap in a blow.
    /// </summary>
    public class SpriteFlickerTests
    {
        static readonly string[] Ids =
        {
            Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, OrderIronclad.Id, OrderShieldbearer.Id, HollowHusk.Id, HollowShade.Id, HollowFlicker.Id, OrderFootman.Id,
            OrderRunner.Id, OrderChainthrower.Id, Raikon.Id,
        };
        static readonly HashSet<string> Stances = new() { SpriteClips.Idle, SpriteClips.Walk, SpriteClips.Block };

        /// <summary>Metres the weapon's point may move against the body in one frame while he stands, steps or guards. Kuroe's moved up to 1.5. Garan's
        /// empty hands set the limit: they swing .60 from his stance into his stride.</summary>
        const float Leap = .65f;
        /// <summary>The same between two neighbouring drawings of a clip that is no blow. Her staff went 3.8 as she was launched, 3.4 as she got up and 1.7 as she fell.</summary>
        const float Neighbours = 1.6f;

        readonly struct Frame
        {
            public readonly string clip;
            public readonly Vector2 point;
            public readonly bool blow;
            public Frame(string clip, Vector2 point, bool blow) { this.clip = clip; this.point = point; this.blow = blow; }
        }

        [TestCaseSource(nameof(Ids))]
        public void Nothing_Flickers_InARealFight(string id)
        {
            var found = new List<string>();
            int leaps = 0, returns = 0, frames = 0;
            foreach (var (plan, seed) in new[] { ("S", 90), ("PPKS", 91), ("mixed", 92) })
            {
                var root = new GameObject("Flicker");
                var mode = Physics2D.simulationMode;
                try
                {
                    var b = new FightBuilder(root.transform, seed, manualClock: true);
                    b.Context.SpriteFighters = true;
                    b.AddGround();
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, plan == "mixed" ? new BossSpamReport.Mixer(seed) : new BossSpamReport.Spammer(plan));
                    var foe = b.Spawn(CharacterCatalog.Get(id), 1, new AIInputSource { level = .6f });
                    b.Build().Begin();
                    kage.ResetForRound(-1.5f, 1f); kage.BeginFight();
                    foe.ResetForRound(1.5f, -1f); foe.BeginFight();
                    var block = new MaterialPropertyBlock();
                    int order = foe.Sprites.Body.sortingOrder;
                    var past = new List<Frame>();
                    int ran = 99;       // frames his running drawings have been on show
                    for (int i = 0; i < 60 * 24; i++)
                    {
                        b.Loop.StepHeadless();
                        kage.health = kage.maxHealth;
                        foe.health = i < 60 * 12 ? foe.maxHealth : foe.maxHealth * .45f;       // the second half in his second phase
                        var sprites = foe.Sprites;
                        string where = $"{plan}, frame {i}, {foe.state} {(foe.IsAttacking ? foe.move.id : "")} {sprites.Clip.id} {sprites.Exposure:0.0}";
                        sprites.Body.GetPropertyBlock(block);
                        // Raikon goes up into his storm in Zenith Guillotine and is nowhere until he falls
                        bool gone = !sprites.Body.enabled || block.GetVector(MeshKit.PropColor).w < 1f;
                        if (gone && !foe.Vanished) found.Add(where + ": he is not solid");
                        if (foe.Vanished && !gone) found.Add(where + ": he is out of sight and still drawn");
                        if (sprites.Body.sortingOrder != order) found.Add(where + ": his place in the drawing order changed");
                        if (sprites.Body.sprite == null || sprites.Body.sprite.rect.width < 8f) found.Add(where + ": an empty drawing");
                        frames++;

                        string clip = SpriteClips.Base(sprites.Clip.id);
                        if (clip == SpriteClips.Run) ran = past.Count > 0 && past[^1].clip == SpriteClips.Run ? ran + 1 : 1;
                        else if (past.Count > 0 && past[^1].clip == SpriteClips.Run && Stances.Contains(clip) && ran < 6) found.Add($"{where}: his run was on show for {ran} frames");
                        var now = new Frame(clip, (sprites.Weapon(1f) - (Vector2)sprites.Body.transform.parent.position) * new Vector2(sprites.Facing, 1f),
                            foe.IsAttacking || !Stances.Contains(clip));
                        if (past.Count > 0 && !now.blow && !past[^1].blow)
                        {
                            float moved = Vector2.Distance(now.point, past[^1].point);
                            if (moved > Leap)
                            {
                                leaps++;
                                found.Add($"{where}: the weapon leaps {moved:0.00} m from {past[^1].clip} to {clip}");
                            }
                            // away and back within a quarter of a second, in two leaps
                            for (int k = past.Count - 2; k >= Mathf.Max(1, past.Count - 15); k--)
                                if (moved > Leap && Vector2.Distance(past[k].point, past[k - 1].point) > Leap && Vector2.Distance(past[k - 1].point, now.point) < .25f) { returns++; break; }
                        }
                        past.Add(now);
                    }
                }
                finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = mode; }
            }
            Debug.Log($"[Flicker] {id}: {leaps} leaps between stances and {returns} there and back in {frames / 60} s");
            Assert.IsEmpty(found, string.Join("\n", found.Take(12)));
        }

        /// <summary>His steps, his guard, his falls and his rise hold together from one drawing to the next.</summary>
        [TestCaseSource(nameof(Ids))]
        public void NoDrawing_StandsApartFromItsNeighbours(string id)
        {
            var set = SpriteRoster.Get(id);
            float scale = 1.9f / 2.98f * CharacterCatalog.Get(id).bodyScale * SpriteClips.KageSize / set.Size;
            var found = new List<string>();
            foreach (var clip in set.Clips.Values.Where(c => !SpriteClips.IsAttack(c.id)))
            {
                Vector2 Point(int slot, bool off)
                {
                    var image = clip.images[clip.drawings[slot % clip.drawings.Length]];
                    return SpriteFighterView.Anchor(clip, off ? image.Off_Tip : image.Blade_Tip, default, 1f, scale);
                }
                int last = clip.loop ? clip.drawings.Length : clip.drawings.Length - 1;
                bool two = clip.images[0].Off_Tip is { Length: 2 };
                // a parry is cut together (SpriteSplices): the guard that catches the blow, and with no picture between them the beat that throws it off
                bool Snaps(int i) => SpriteClips.Base(clip.id) == "Parry" && clip.sources != null &&
                    clip.sources[clip.drawings[i]].clip != clip.sources[clip.drawings[(i + 1) % clip.drawings.Length]].clip;
                for (int i = 0; i < last; i++)
                    for (int hand = 0; hand < (two ? 2 : 1); hand++)
                    {
                        float moved = Vector2.Distance(Point(i, hand == 1), Point(i + 1, hand == 1));
                        if (moved > Neighbours && !Snaps(i)) found.Add($"{clip.id}, drawing {i} to {i + 1}: {(hand == 1 ? "the left hand's weapon" : "the weapon")} leaps {moved:0.00} m");
                    }
            }
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        /// <summary>Kuroe walks with the brush where she stands with it: she shifts her feet too often for a carry of its own.</summary>
        [Test]
        public void Kuroe_WalksWithTheBrushWhereSheHoldsIt()
        {
            var set = SpriteRoster.Get(Kuroe.Id);
            var idle = set.Clips[SpriteClips.Idle];
            float scale = 1.9f / 2.98f * Kuroe.BodyScale * SpriteClips.KageSize / set.Size;
            Vector2 held = SpriteFighterView.Anchor(idle, idle.images[idle.At(0)].Blade_Tip, default, 1f, scale);
            foreach (var image in set.Clips[SpriteClips.Walk].images)
                Assert.Less(Vector2.Distance(held, SpriteFighterView.Anchor(idle, image.Blade_Tip, default, 1f, scale)), .4f);
        }
    }
}
