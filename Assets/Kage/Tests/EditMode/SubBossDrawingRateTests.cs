using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kage.CombatLab;
using KageEditor;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A sub-boss is drawn 45 times a second in every clip, as the game plays it (the owner's rule, 2026-12-23), and since 2026-12-24 so is every foe of the
    /// roads: their blows were stepped before. A clip's own rate is not enough: a move
    /// stretches its clip to its own frames (<see cref="SpriteClip.Exposure"/>), most of all in the recovery. So each move is played through
    /// at the slowest speed he has, and every exposure of its clip needs the drawings for the time it is on show. The renderer works out the same times
    /// from the moves in Tools/kage_combat/played.json, which <see cref="SpriteTimingExport"/> writes. His moves, their speeds and his steps are measured here as they are there.
    /// </summary>
    public class SubBossDrawingRateTests
    {
        public const float Rate = 45f;
        /// <summary>The four of Act I and the boss of the act, and the four of Act II.</summary>
        static readonly string[] SubBosses = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Raikon.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id };
        static readonly string[] Road =
        {
            OrderIronclad.Id, OrderShieldbearer.Id, HollowHusk.Id, HollowShade.Id, HollowFlicker.Id, OrderFootman.Id, OrderRunner.Id, OrderChainthrower.Id,
            HollowWard.Id, HollowMimic.Id,
        };
        static readonly string[] Ids = SubBosses.Concat(Road).ToArray();

        /// <summary>One of them alone with Kage on an empty floor, drawn from his set.</summary>
        static SpriteTimingExport.Ring Drawn(string id)
        {
            var ring = new SpriteTimingExport.Ring(id, sprites: true);
            if (ring.him.Sprites != null) return ring;
            ring.Dispose();
            throw new AssertionException($"{id} is not drawn from sprites: no {AddressableSprites.Folder}{id}.asset, or SpriteRoster leaves him to his part set");
        }

        /// <summary>For every clip a move or his steps play: the fight frames each exposure stays on show, at the slowest any of them plays it.</summary>
        static Dictionary<string, float[]> Stays(SpriteTimingExport.Ring ring)
        {
            var him = ring.him;
            var set = him.Sprites.Set;
            var found = new Dictionary<string, float[]>();
            float[] Of(SpriteClip clip) => found.TryGetValue(clip.id, out var stay) ? stay : found[clip.id] = new float[clip.frameCount];

            foreach (var (move, speed) in SpriteTimingExport.Speeds(him))
            {
                bool rise = move == him.moves.getUp || move == him.moves.getUpFront;
                var clips = rise ? set.Clips.Values.Where(c => SpriteClips.Base(c.id) == SpriteClips.GetUp).ToList()
                    : move == him.moves.roll ? set.Clips.Values.Where(c => SpriteClips.Base(c.id) == "Roll").ToList()
                    // and a stance's own drawing of it: he steps back with the weapon as he holds it there (BackStep@second)
                    : set.ForMove(move.id) is { } shown ? set.Clips.Values.Where(c => SpriteClips.Base(c.id) == SpriteClips.Base(shown.id)).ToList() : new List<SpriteClip>();
                foreach (var clip in clips)
                {
                    const float Step = .05f;
                    var stay = new float[clip.frameCount];
                    for (float t = Step / 2; t < move.total; t += Step)
                        stay[(int)(rise ? t / move.total * (clip.frameCount - .01f) : clip.Exposure(move, t))] += Step / speed;
                    var most = Of(clip);
                    for (int i = 0; i < stay.Length; i++) most[i] = Mathf.Max(most[i], stay[i]);
                }
            }
            foreach (var (id, state) in new[] { (SpriteClips.Walk, FState.Walk), (SpriteClips.Run, FState.Run) })
            {
                float pace = SpriteTimingExport.Pace(ring, state);
                if (pace <= 0f) continue;
                foreach (var clip in set.Clips.Values.Where(c => SpriteClips.Base(c.id) == id))
                {
                    var stay = Of(clip);
                    for (int i = 0; i < stay.Length; i++) stay[i] = clip.stride * him.Sprites.Scale / clip.frameCount / pace;
                }
            }
            return found;
        }

        /// <summary>
        /// How a clip runs as played: its drawings a second over the whole of it, the slowest exposure, and the longest one picture stays, in seconds.
        /// </summary>
        static (float whole, float slowest, int at, float still) Measure(SpriteClip clip, float[] stays)
        {
            float slowest = float.MaxValue, still = 0f, run = 0f, all = 0f;
            int at = 0, last = -1;
            for (int k = 0; k < clip.frameCount; k++)
            {
                // a clip played by the clock lasts as long as it says; one a move plays lasts as long as that
                float seconds = stays != null ? stays[k] / 60f : 1f / clip.fps;
                if (seconds <= .0001f) continue;
                int from = clip.Slot(k), to = k + 1 < clip.frameCount ? clip.Slot(k + 1) : clip.drawings.Length;
                float rate = (to - from) / seconds;
                all += seconds;
                if (rate < slowest) { slowest = rate; at = k; }
                for (int i = from; i < to; i++)
                {
                    run = clip.drawings[i] == last ? run + 1f / rate : 1f / rate;
                    last = clip.drawings[i];
                    // a guard that is up stays as it is until it comes down
                    if (k < clip.frameCount - 1 || SpriteClips.Base(clip.id) != SpriteClips.Block) still = Mathf.Max(still, run);
                }
            }
            return (clip.drawings.Length / all, slowest, at, still);
        }

        static List<string> Report(string id, out List<string> slow)
        {
            var lines = new List<string>();
            slow = new List<string>();
            using var ring = Drawn(id);
            var stays = Stays(ring);
            foreach (var clip in ring.him.Sprites.Set.Clips.Values)
            {
                // an attack no move of his plays is never on show: the Shade keeps some of the katana family's
                if (!stays.TryGetValue(clip.id, out var stay) && SpriteClips.IsAttack(clip.id))
                {
                    lines.Add($"{clip.id,-28} is never played");
                    continue;
                }
                var (whole, slowest, at, still) = Measure(clip, stay);
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0,-28} {1,5:0.0} drawings a second as played, at least {2,5:0.0} (exposure {3} of {4}), one picture up to {5:0.000} s, {6} pictures",
                    clip.id, whole, slowest, at, clip.frameCount, still, clip.images.Length));
                // at 45 a second on a screen of 60 frames a drawing stays for one frame or for two, and never for three
                if (whole < Rate * .99f) slow.Add($"{clip.id}: {whole:0.0} drawings a second");
                if (slowest < 60f / 2.1f) slow.Add($"{clip.id}: {slowest:0.0} drawings a second at exposure {at}");
                // nor does a pose freeze: only the pose a clip ends in may stay for an exposure, a fifteenth of a second
                if (still > KageDrawingRateTests.Frozen) slow.Add($"{clip.id}: one picture for {still:0.000} s");
            }
            return lines;
        }

        [TestCaseSource(nameof(Ids))]
        public void EveryClip_IsDrawn45TimesASecond_AsTheGamePlaysIt(string id)
        {
            var lines = Report(id, out var slow);
            Debug.Log($"[Drawing rate] {id}\n" + string.Join("\n", lines));
            CollectionAssert.IsEmpty(slow, $"{id}: write Tools/kage_combat/played.json again (KageEditor.SpriteTimingExport.Write), then render and pack these clips");
        }

        [Test]
        public void ASlowRecovery_GetsTheDrawingsOfItsOwnExposures()
        {
            var clip = new SpriteClip { frameCount = 3, fps = 15, strikes = new[] { 1 }, drawings = new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, starts = new[] { 0, 2, 3, 8 } };
            Assert.AreEqual(new[] { 0, 1, 2, 3, 5, 7 }, new[] { 0f, .5f, 1f, 2f, 2.4f, 2.99f }.Select(clip.Slot).ToArray());
            clip.starts = null;
            Assert.AreEqual(new[] { 0, 2, 5, 7 }, new[] { 0f, 1f, 2f, 2.99f }.Select(clip.Slot).ToArray(), "spread evenly without them");
        }

        /// <summary>
        /// Before a fight he stands on the "Prepare for battle" screen and shows nothing but his idle. It used to run a slow source through in half a
        /// second, so his weapon swung 15 cm twice a second. He breathes: slowly, a few centimetres, his feet where they are.
        /// </summary>
        [TestCaseSource(nameof(SubBosses))]
        public void HisIdle_OnlyBreathes(string id)
        {
            using var ring = Drawn(id);
            foreach (var clip in ring.him.Sprites.Set.Clips.Values.Where(c => SpriteClips.Base(c.id) == SpriteClips.Idle))
            {
                float seconds = clip.frameCount / (float)clip.fps, step = seconds / clip.drawings.Length;
                Assert.GreaterOrEqual(seconds, 2f, clip.id + ": one breath");
                Vector2 At(System.Func<SpriteDrawing, float[]> point, int i) => SpriteFighterView.Anchor(clip, point(clip.images[clip.drawings[i % clip.drawings.Length]]), default, 1f, ring.him.Sprites.Scale);
                foreach (var (name, point, most) in new (string, System.Func<SpriteDrawing, float[]>, float)[]
                    { ("the weapon's point", d => d.Blade_Tip, .06f), ("his grip", d => d.Blade_Hilt, .05f), ("his hips", d => d.pivot, .02f) })
                {
                    var spots = Enumerable.Range(0, clip.drawings.Length + 1).Select(i => At(point, i)).ToList();
                    float wide = spots.Max(p => p.x) - spots.Min(p => p.x), high = spots.Max(p => p.y) - spots.Min(p => p.y);
                    // a drawing that stood for two steps is followed by the way of both (the sheets hold 30 a second, docs/sprite-footprint.md)
                    float quickest = 0f;
                    for (int i = 1, stood = 1; i < spots.Count; i++)
                    {
                        float went = Vector2.Distance(spots[i - 1], spots[i]);
                        if (went <= 0f) { stood = Mathf.Min(stood + 1, 2); continue; }
                        quickest = Mathf.Max(quickest, went / (stood * step));
                        stood = 1;
                    }
                    Debug.Log($"[Idle] {id} {clip.id}, {name}: {100 * wide:0.0} by {100 * high:0.0} cm, at most {100 * quickest:0} cm a second");
                    Assert.Less(Mathf.Max(wide, high), most, $"{clip.id}: {name} sways");
                    Assert.Less(quickest, .15f, $"{clip.id}: {name} jerks (metres a second)");
                }
                Assert.IsTrue(clip.travel.All(t => Mathf.Abs(t) < .001f), clip.id + ": his feet stay where they are");
            }
        }

        [Test, Explicit("Writes Tools/kage_combat/played.json, which render.py reads, and the (game id)_reach.json files, which pack.py reads. Run it after a move's frames or a foe's speed changed.")]
        public void Write_WhatTheRendererReads() => SpriteTimingExport.Write();
    }
}
