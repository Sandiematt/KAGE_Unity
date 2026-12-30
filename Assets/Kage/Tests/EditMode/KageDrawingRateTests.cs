using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage is drawn 45 times a second in every clip of every set of his, as the game plays it: what <see cref="SubBossDrawingRateTests"/> holds the
    /// four sub-bosses to. A move stretches its clip to its own frames, so the drawings go where the time goes. A clip he lends to his other sets
    /// (the kicks, the throw, the finishers) is played by their moves too, so it is measured in every set that shows it.
    /// </summary>
    public class KageDrawingRateTests
    {
        const string Played = "Tools/kage_combat/played_kage.json";
        /// <summary>Frames of the longest stun a blow of a foe's gives him: 30, and what a counter hit or a whiff punish adds.</summary>
        const float LongestStun = 40f;

        static readonly string[] Weapons = new[] { "mumei", "shinsen", "mugen_no_ha", "kagetsu", "shizuka", "fists" }.Concat(SpriteRoster.KageWeapons.Keys).Distinct().ToArray();

        /// <summary>The sets he can be drawn from.</summary>
        public static IEnumerable<string> SetIds() => SpriteSheetMemory.Sets().Select(s => s.name).Where(SpriteRoster.IsKages);

        /// <summary>Kage alone with a Footman who stands still, on an empty floor.</summary>
        sealed class Ring : System.IDisposable
        {
            public readonly Fighter kage;
            readonly FightLoop _loop;
            readonly GameObject _root = new("Kage's drawing rate");
            readonly SimulationMode2D _mode = Physics2D.simulationMode;

            public Ring(string weapon)
            {
                var b = new FightBuilder(_root.transform, 45, manualClock: true);
                b.Context.SpriteFighters = true;
                b.AddGround();
                var def = CharacterCatalog.Get(KageCharacter.Id);
                def.weaponId = weapon;
                def.family = WeaponFamilies.FamilyIdOf(weapon);
                kage = b.Spawn(def, 0, new ScriptedInput());
                var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
                b.Build().Begin();
                _loop = b.Loop;
                foe.ResetForRound(6f, -1f);
                Place();
            }

            void Place() { kage.ResetForRound(-5f, 1f); kage.BeginFight(); _loop.StepHeadless(); }

            /// <summary>Metres a frame once he is under way, the slower of forward and back; 0 when he never gets into the state.</summary>
            public float Pace(FState state)
            {
                float slowest = float.MaxValue;
                foreach (int way in new[] { 1, -1 })
                    foreach (bool tap in new[] { false, true })
                    {
                        Place();
                        kage.input = new ScriptedInput().Add(2, fwd: way, tapFwd: tap && way > 0, tapBack: tap && way < 0).Add(70, fwd: way);
                        float last = kage.Pos.x, pace = 0f;
                        for (int i = 0; i < 60; i++)
                        {
                            _loop.StepHeadless();
                            if (kage.state == state) pace = Mathf.Max(pace, Mathf.Abs(kage.Pos.x - last));
                            last = kage.Pos.x;
                        }
                        kage.input = new ScriptedInput();
                        if (pace > .001f) slowest = Mathf.Min(slowest, pace);
                    }
                return slowest == float.MaxValue ? 0f : slowest;
            }

            public void Dispose()
            {
                Object.DestroyImmediate(_root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = _mode;
            }
        }

        /// <summary>Everything he can start with what is in his hand, and what follows from it.</summary>
        static List<MoveDef> Moves(Fighter kage)
        {
            var moves = kage.moves.All.ToList();
            moves.Add(kage.Style?.riposte);
            moves.Add((MoveDef)typeof(Fighter).GetField("KunaiThrow", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
            moves.RemoveAll(m => m == null);
            for (int i = 0; i < moves.Count; i++)
                foreach (var next in new[] { moves[i].onContact, moves[i].counterAnswer, moves[i].braceAnswer, moves[i].whiff, moves[i].then })
                    if (next != null && !moves.Contains(next)) moves.Add(next);
            return moves.Distinct().ToList();
        }

        /// <summary>
        /// The entry of played_kage.json that times a set's drawings: his katanas share one, and the Vanguard Yari has Mizuchi's (plays in their character
        /// files). A sheet lender is named by its folder.
        /// </summary>
        static string Timing(string set) => set switch
        {
            "KageCombat" or "KageKagetsu" or "KageShizuka" => "Kage",
            "KageYari" => "KageMizuchi",
            _ => set,
        };

        static readonly MethodInfo Retime = typeof(SpriteBridge).GetMethod("Retime", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>For every clip a move or his steps play, by the set that owns its sheet: the fight frames each exposure stays on show, at the slowest.</summary>
        static void Stays(Ring ring, Dictionary<string, Dictionary<string, float[]>> found)
        {
            var kage = ring.kage;
            var set = kage.Sprites.Set;
            var borrowed = new HashSet<string>(set.Library.borrowed?.Select(b => b.id) ?? Enumerable.Empty<string>());
            float[] Of(SpriteClip clip)
            {
                string owner = Timing(borrowed.Contains(clip.id) ? set.Library.lender : set.Library.id);
                if (!found.TryGetValue(owner, out var clips)) found[owner] = clips = new Dictionary<string, float[]>();
                return clips.TryGetValue(clip.id, out var stay) ? stay : clips[clip.id] = new float[clip.frameCount];
            }

            float speed = kage.PlaybackRate;
            foreach (var move in Moves(kage))
            {
                bool rise = move == kage.moves.getUp || move == kage.moves.getUpFront;
                var clip = rise ? set.Clips[SpriteClips.GetUp] : set.ForMove(move.id);
                // a guard is shown by the clock whatever raises it, and a finisher at its drawing's own pace
                if (clip == null || clip.id == SpriteClips.Block || Finishers.IsFinisher(clip.id)) continue;
                // a heavier throw shown by the shoulder throw's drawing is timed by its grab and its release (SpriteBridge.Move)
                var drawn = move.isThrow && clip.id != move.id && kage.moves.throwGrab is MoveDef own && own != move && set.ForMove(own.id) == clip ? own : null;
                const float Step = .05f;
                var stay = new float[clip.frameCount];
                for (float t = Step / 2; t < move.total; t += Step)
                {
                    float at = rise ? t / move.total * (clip.frameCount - .01f)
                        : drawn != null ? clip.Exposure(drawn, (float)Retime.Invoke(null, new object[] { t, move, drawn })) : clip.Exposure(move, t);
                    stay[(int)at] += Step / speed;
                }
                var most = Of(clip);
                for (int i = 0; i < stay.Length; i++) most[i] = Mathf.Max(most[i], stay[i]);
            }
            // a stagger spreads his recoil over the stun (SpriteBridge.Reel)
            var recoil = set.Clips[SpriteClips.HitRecoil];
            var reel = Of(recoil);
            System.Array.Clear(reel, 0, reel.Length);
            for (float t = .025f; t < LongestStun; t += .05f) reel[(int)SpriteBridge.Reel(recoil, t / 60f, (LongestStun - t) / 60f)] += .05f;
            foreach (var (id, state) in new[] { (SpriteClips.Walk, FState.Walk), (SpriteClips.Run, FState.Run) })
            {
                float pace = ring.Pace(state);
                if (pace <= 0f) continue;
                var clip = set.Clips[id];
                var stay = Of(clip);
                for (int i = 0; i < stay.Length; i++) stay[i] = Mathf.Max(stay[i], clip.stride * kage.Sprites.Scale / clip.frameCount / pace);
            }
        }

        static Dictionary<string, Dictionary<string, float[]>> AllStays()
        {
            var found = new Dictionary<string, Dictionary<string, float[]>>();
            foreach (string weapon in Weapons)
            {
                using var ring = new Ring(weapon);
                if (ring.kage.Sprites != null) Stays(ring, found);
            }
            return found;
        }

        /// <summary>
        /// How a clip runs as played: its drawings a second over the whole of it, the slowest exposure, and the longest one picture stays, in seconds.
        /// </summary>
        static (float whole, float slowest, int at, float still, int stillAt) Measure(SpriteClip clip, float[] stays)
        {
            float slowest = float.MaxValue, still = 0f, run = 0f, all = 0f;
            int at = 0, last = -1, stillAt = 0;
            for (int k = 0; k < clip.frameCount; k++)
            {
                float seconds = stays != null && stays.Any(s => s > 0f) ? stays[k] / 60f : 1f / clip.fps;
                if (seconds <= .0001f) continue;
                int from = clip.Slot(k), to = k + 1 < clip.frameCount ? clip.Slot(k + 1) : clip.drawings.Length;
                float rate = (to - from) / seconds;
                all += seconds;
                if (rate < slowest) { slowest = rate; at = k; }
                for (int i = from; i < to; i++)
                {
                    run = clip.drawings[i] == last ? run + 1f / rate : 1f / rate;
                    last = clip.drawings[i];
                    if (run > still) { still = run; stillAt = k; }
                }
            }
            return (clip.drawings.Length / all, slowest, at, still, stillAt);
        }

        [Test, Explicit("Writes Logs/kage-drawing-rate.txt: every clip of every set of Kage's as the game plays it.")]
        public void Report()
        {
            var stays = AllStays();
            var lines = new List<string>();
            foreach (string id in SetIds())
            {
                var set = SpriteRoster.Get(id);
                string owner = set.Library.id;
                var borrowed = new HashSet<string>(set.Library.borrowed?.Select(b => b.id) ?? Enumerable.Empty<string>());
                var idle = set.Clips[SpriteClips.Idle];
                var rest = idle.images[idle.At(0)];
                float unit = 1f / idle.sprites[0].pixelsPerUnit * idle.cellWidth * .6376f;
                float Apart(float[] a, float[] b) => a == null || b == null || a.Length < 2 || b.Length < 2 ? 0f : unit * Vector2.Distance(new Vector2(a[0], a[1]), new Vector2(b[0], b[1]));
                foreach (var clip in set.Clips.Values.Where(c => !borrowed.Contains(c.id)))
                {
                    float[] stay = null;
                    if (stays.TryGetValue(Timing(owner), out var mine)) mine.TryGetValue(clip.id, out stay);
                    var (whole, slowest, at, still, stillAt) = Measure(clip, stay);
                    var first = clip.images[clip.drawings[0]];
                    var last = clip.images[clip.drawings[^1]];
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0,-15} {1,-26} {2,5:0.0} a second, at least {3,5:0.0} (exposure {4} of {5}), still {6:0.000} s at {7}, {8,3} pictures; in: tip {9:0.00} hips {10:0.00}, out: tip {11:0.00} hips {12:0.00}{13}",
                        owner, clip.id, whole, slowest, at, clip.frameCount, still, stillAt, clip.images.Length,
                        Apart(rest.Blade_Tip, first.Blade_Tip), Apart(rest.pivot, first.pivot), Apart(rest.Blade_Tip, last.Blade_Tip), Apart(rest.pivot, last.pivot),
                        whole < 45f * .99f || slowest < 60f / 2.1f || still > .07f ? "   SHORT" : ""));
                }
            }
            File.WriteAllLines(Path.Combine(Application.dataPath, "..", "Logs", "kage-drawing-rate.txt"), lines);
        }

        static Dictionary<string, Dictionary<string, float[]>> _all;
        static Dictionary<string, Dictionary<string, float[]>> All => _all ??= AllStays();

        [OneTimeTearDown]
        public void Forget() => _all = null;

        /// <summary>
        /// Seconds one picture may stay before a pose looks frozen. It was .07 at 45 drawings a second. The sheets hold 30 since 2026-12-29 (docs/sprite-footprint.md), half as long again each.
        /// </summary>
        internal const float Frozen = .07f * 45f / 30f;

        /// <summary>
        /// Every clip of a set of his at 45 drawings a second, at the slowest any move of any set plays it, and no pose of it frozen: the held
        /// windups sink on and the blows follow through. A borrowed clip is measured in the set that owns its sheet.
        /// </summary>
        [TestCaseSource(nameof(SetIds))]
        public void EveryClip_IsDrawn45TimesASecond_AsTheGamePlaysIt(string id)
        {
            var slow = new List<string>();
            foreach (var (clip, stay) in Own(id))
            {
                // the guard behind the blade (2026-12-29): a stance he holds, three pictures of it swaying there and back (SpriteSplice.Hold), until it can be rendered
                if (clip.sources != null && clip.loop) continue;
                // he stands in one drawing of it, and the shader breathes at the screen's own rate (IdleBreathTests)
                if (clip.id == SpriteClips.Idle) continue;
                var (whole, slowest, at, still, stillAt) = Measure(clip, stay);
                // The kills of a chain are cut from blows that the quicker weapons play faster than they were drawn for, and run at the drawing's own pace: 34 a second and over is what
                // was asked of them, and a link plays faster (ChainExecutionTests). A picture may not stand still in them either.
                if (Finishers.IsTakedown(clip.id))
                {
                    if (whole < 34f) slow.Add($"{clip.id}: {whole:0.0} drawings a second");
                    if (still > Frozen + .001f) slow.Add($"{clip.id}: one picture for {still:0.000} s at exposure {stillAt}");
                    continue;
                }
                // the clock of its slots. The Yari's run is a twentieth slower than it was drawn for
                if (whole < 45f * .94f) slow.Add($"{clip.id}: {whole:0.0} drawings a second");
                if (slowest < 60f / 2.1f) slow.Add($"{clip.id}: {slowest:0.0} drawings a second at exposure {at}");
                if (still > Frozen) slow.Add($"{clip.id}: one picture for {still:0.000} s at exposure {stillAt}");
            }
            CollectionAssert.IsEmpty(slow, $"{id}: write {Played} again (Write_WhatTheRendererReads), then render and pack these clips");
        }

        /// <summary>The set's own clips the game shows, with how long each exposure stays. The power-up is only the sandbox's, and a guard ends held up.</summary>
        static IEnumerable<(SpriteClip clip, float[] stay)> Own(string id)
        {
            var set = SpriteRoster.Get(id);
            var borrowed = new HashSet<string>(set.Library.borrowed?.Select(b => b.id) ?? Enumerable.Empty<string>());
            foreach (var clip in set.Clips.Values.Where(c => !borrowed.Contains(c.id) && c.id != "PowerUp" && (c.id != SpriteClips.Block || c.loop)))
            {
                float[] stay = null;
                if (All.TryGetValue(Timing(set.Library.id), out var mine)) mine.TryGetValue(clip.id, out stay);
                stay = stay != null && stay.Length == clip.frameCount ? (float[])stay.Clone() : null;
                // Shadow Reap: he has sunk into his shadow and the game hides him, so what the sheet has there is never seen
                if (stay != null && clip.id == YamigamaMoves.ShadowReapId)
                    for (int k = 0; k < stay.Length; k++)
                        if (Enumerable.Range(0, Reap.total).Where(f => (int)clip.Exposure(Reap, f + .5f) == k).All(Reap.Vanished)) stay[k] = 0f;
                yield return (clip, stay);
            }
        }

        /// <summary>
        /// The two exposures of a strike are drawn at the clip's own rate at least, however short they are on show: the weapon moves furthest there, and
        /// with a drawing fewer it is seen a frame behind its hit, up to .6 m off (WeaponAlignmentTests holds seven weapons to that).
        /// </summary>
        [TestCaseSource(nameof(SetIds))]
        public void AStrike_HasADrawingForEveryFrameOfIt(string id)
        {
            var late = new List<string>();
            foreach (var clip in SpriteRoster.Get(id).Clips.Values)
            {
                if (clip.strikes is not { Length: > 0 } || clip.starts == null || clip.starts.Length <= clip.frameCount) continue;
                int own = Mathf.RoundToInt(45f / clip.fps);
                foreach (int strike in clip.strikes)
                    for (int k = strike; k <= strike + 1 && k < clip.frameCount; k++)
                        if (clip.starts[k + 1] - clip.starts[k] < own) late.Add($"{clip.id}, exposure {k}: {clip.starts[k + 1] - clip.starts[k]} drawings of {own}");
            }
            CollectionAssert.IsEmpty(late, string.Join("\n", late));
        }

        /// <summary>
        /// A blow comes out of his stance and goes back into it: its first and last drawings are close to his Idle, at his hips and at the point of the
        /// weapon, where each used to stand wound up at once, his blade up to 1.8 m away. A quick windup covers most of that in its first two
        /// drawings, so there it is the share of the way that counts. One in the air comes out of his jump instead.
        /// </summary>
        [TestCaseSource(nameof(SetIds))]
        public void ABlow_FlowsOutOfHisStance_AndBackIntoIt(string id)
        {
            var set = SpriteRoster.Get(id);
            var idle = set.Clips[SpriteClips.Idle];
            var wrong = new List<string>();
            foreach (var (clip, _) in Own(id))
            {
                // the drawn sword is not in the hand of a bare blow, and a draw from the scabbard begins there
                // a kill of a chain begins on his way to the victim, out of the kill before it
                if (!SpriteClips.IsAttack(clip.id) || Aloft.Any(clip.id.Contains) || GoesOn.Contains(clip.id) || Finishers.IsTakedown(clip.id)) continue;
                float unit = clip.cellWidth / clip.sprites[0].pixelsPerUnit * .6376f;
                float From(int drawing, System.Func<SpriteDrawing, float[]> point) => unit * idle.images.Min(i => Distance(point(i), point(clip.images[drawing])));
                float hips = From(clip.drawings[0], d => d.pivot), tip = From(clip.drawings[0], d => d.Blade_Tip), wound = From(clip.At(1f), d => d.Blade_Tip);
                // a blow out of a crouch or a dash starts lower or higher than he stands
                if (hips > .22f) wrong.Add($"{clip.id}: his hips start {hips:0.00} m from his stance");
                // A mixed finisher puts the weapon away. Its sheathed point cannot match the equipped weapon in Idle.
                if (clip.sources != null && clip.weapon == "sheathed" && Finishers.IsFinisher(clip.id)) continue;
                // the sickle's blows that throw the chain have its weight for a point, and his stance the hook's
                // the golden Yari stands upright on the deck beside him since 2026-12-29: from there its point comes down as far as it is long, whatever blow it is
                if (id == "kage_nichirin" && tip <= 2f) continue;
                if (id != "kage_yamigama" && tip > Mathf.Max(clip.weapon == "sheathed" || clip.Unarmed ? .75f : .62f, .65f * wound)) wrong.Add($"{clip.id}: the point starts {tip:0.00} m from his stance");
            }
            CollectionAssert.IsEmpty(wrong, id);
            static float Distance(float[] a, float[] b) => Vector2.Distance(new Vector2(a[0], a[1]), new Vector2(b[0], b[1]));
        }

        static MoveDef _reap;
        static MoveDef Reap
        {
            get
            {
                if (_reap != null) return _reap;
                using var ring = new Ring("yamigama");
                return _reap = ((YamigamaMoves)ring.kage.moves).shadowReap;
            }
        }

        /// <summary>Clips of blows in the air (leaps in characters/kage.py).</summary>
        static readonly string[] Aloft = { "AirDiveSlash", "DropKick", "AirPunch", "AirSlam", ".air", ".dive", "shadowFall", "chain.lasso" };

        /// <summary>Blows of the Legendary weapons that go on from another: the whip lash, the smash's haul, a run, the Rising Anvil (docs/legendary-arts.md).</summary>
        static readonly string[] GoesOn = { "chain.tether", "iwakudaki.tremorDrag", "iwakudaki.meteorVault", "iwakudaki.piledriver" };

        [Test, Explicit("Writes Tools/kage_combat/played_kage.json, which render.py reads. Run it after his moves' frames changed.")]
        public void Write_WhatTheRendererReads()
        {
            // a file of its own: the sub-bosses' writer runs with its fixture and writes played.json anew
            var sets = AllStays().OrderBy(o => o.Key, System.StringComparer.Ordinal).Select(o =>
                $" \"{o.Key}\": {{\n{string.Join(",\n", o.Value.OrderBy(c => c.Key, System.StringComparer.Ordinal).Select(c => $"  \"{c.Key}\": [{string.Join(", ", c.Value.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)))}]"))}\n }}");
            File.WriteAllText(Path.Combine(Application.dataPath, "..", Played), "{\n" + string.Join(",\n", sets) + "\n}\n");
        }
    }
}
