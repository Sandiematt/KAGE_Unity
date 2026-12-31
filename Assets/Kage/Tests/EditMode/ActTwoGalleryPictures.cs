using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The pictures of one character of Act II or an Act I sub-boss (<see cref="ActTwoGalleryRender"/>), all taken on one stage with one fight:
    /// filmstrips of his effects, moments of his fight, his blows with where they land, his change of phase, his states and his clips.
    /// </summary>
    internal sealed partial class ActTwoGalleryPictures : IDisposable
    {
        const int StripWidth = 480, StripHeight = 270, Wide = 640, High = 360;

        public sealed class Options
        {
            public string folder;
            public string backdrop = "stage";
            /// <summary>Move ids or names, empty for the ones worth a picture.</summary>
            public string[] moves = Array.Empty<string>();
            /// <summary>Moments asked for by name: tsugumi.lunge@25:left:guard:close, ward.shut@0:caught, parry@3 (<see cref="Shots"/>).</summary>
            public string[] shots = Array.Empty<string>();
            public string[] clips = Array.Empty<string>();
            /// <summary>More rows of a filmstrip: "guard" and "miss".</summary>
            public string[] rows = Array.Empty<string>();
            /// <summary>This share of the moves, 1 of 1 for all.</summary>
            public int part = 1, parts = 1;
            /// <summary>More than one is photographed: a move asked for that he doesn't have is another's.</summary>
            public bool several;
        }

        readonly string _id, _name;
        readonly Options _o;
        readonly ActTwoGalleryStage _stage;
        readonly List<GalleryMove> _all;
        readonly Dictionary<MoveDef, ActTwoGalleryTake> _takes = new();
        /// <summary>Files written, for the log.</summary>
        public readonly List<string> Written = new();
        /// <summary>What could not be photographed, and why.</summary>
        public readonly List<string> Failed = new();

        public ActTwoGalleryPictures(string id, string stage, Options options)
        {
            (_id, _name, _o) = (id, FileName(id), options);
            _stage = new ActTwoGalleryStage(stage, options.backdrop);
            try
            {
                _stage.Enter(id);
                _stage.Effects = false;
                _all = GalleryMove.Of(Foe);
                _stage.Effects = true;
                Debug.Log($"[Act2 gallery] {id} on {stage}: {_all.Count} moves, drawn {(Foe.Sprites != null ? "from " + Foe.Sprites.Set.name + ", " + Foe.Sprites.Set.Clips.Count + " clips" : "by his part set, there is no sprite set yet")}");
            }
            catch { _stage.Dispose(); throw; }
        }

        public void Dispose() => _stage.Dispose();

        Fighter Foe => _stage.Foe;
        int Phases => Foe.Phases?.Count ?? 1;

        /// <summary>The name his files begin with: Tsugumi, HollowWard.</summary>
        public static string FileName(string id) => string.Concat(id.Split('_').Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1)));

        string In(params string[] path)
        {
            string file = Path.Combine(new[] { _o.folder }.Concat(path).ToArray());
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
            return file;
        }

        static string Metres(float m) => m.ToString("0.00", CultureInfo.InvariantCulture) + " m";
        static string Safe(string id) => string.Concat(id.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-'));

        ActTwoGalleryTake Take(GalleryMove m)
        {
            if (!_takes.TryGetValue(m.move, out var take)) _takes[m.move] = take = ActTwoGalleryTake.Find(_stage, m);
            return take;
        }

        /// <summary>One picture that fails leaves the others.</summary>
        void Each<T>(IEnumerable<T> of, Func<T, string> name, Action<T> draw)
        {
            foreach (var one in of)
                try { draw(one); }
                catch (Exception e)
                {
                    Failed.Add($"{_id}, {name(one)}: {e.Message}");
                    Debug.LogError($"[Act2 gallery] {_id}, {name(one)}: {e}");
                    _stage.Effects = true;
                }
        }

        List<GalleryMove> Asked(Func<IEnumerable<GalleryMove>> otherwise)
        {
            var found = new List<GalleryMove>();
            foreach (string name in _o.moves)
            {
                var m = _all.FirstOrDefault(a => a.move.id == name)
                    ?? _all.FirstOrDefault(a => GalleryMove.Named(a.move, name))
                    ?? (Foe.AbilityMove(name) is { } ab ? _all.FirstOrDefault(a => a.move == ab) : null);
                if (m != null) found.Add(m);
                else if (!_o.several) Failed.Add($"{_id} has no move {name}. He has {string.Join(", ", _all.Select(a => a.move.id))}");
            }
            if (_o.moves.Length == 0) found.AddRange(otherwise());
            return found.Where((_, i) => i % _o.parts == _o.part - 1).ToList();
        }

        void Shot(int width, int height, string file)
        {
            var shot = _stage.Shoot(width, height);
            File.WriteAllBytes(file, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Written.Add(file);
        }

        // ------------------------------------------------------------------------------------------------ filmstrips

        /// <summary>
        /// A filmstrip of every move with a cue: at the fight's distance, then close, and last with the move broken off by a blow, to see that its effects go.
        /// A mini-boss gets one of every blow: his style plays cues of its own on them. Into a stance that catches, Kage strikes a light blow while it is open. A move
        /// that throws or lays something has a row more, in which Kage is far off and it ends by itself.
        /// </summary>
        public void Strips() => Each(Asked(() =>
        {
            bool Shows(GalleryMove m) => m.move.cues.Count > 0 || m.Casts || m.Catches;
            var plain = _all.Where(m => !Shows(m) && m.Strikes && !m.move.isThrow).ToList();
            if (Foe.Phases == null || !_all.Any(Shows)) return _all.Where(Shows).Concat(plain);
            // of the blows that only have a contact, the lightest and the heaviest
            var by = plain.OrderBy(m => m.move.hits.Max(h => h.dmg)).ToList();
            return _all.Where(Shows).Concat(by.Take(1)).Concat(by.Skip(1).Reverse().Take(1));
        }), m => m.move.id, Strip);

        void Strip(GalleryMove m)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var take = Take(m);
            var moments = take.Moments(take.Meets.Count > 2 || take.Catch >= 0 ? 18 : 12);
            using var sheet = new ActTwoGallerySheet(6, StripWidth, StripHeight, "");
            var close = new List<(Texture2D, string)>();
            int next = 0, seen = -1, mostEffects = 0, mostParticles = 0;
            take.Run(_stage, -1f, take.Plainly, i =>
            {
                var (effects, particles) = _stage.Alive;
                (mostEffects, mostParticles) = (Mathf.Max(mostEffects, effects), Mathf.Max(mostParticles, particles));
                if (moments[next] != i) return true;
                string text = $"f{i + 1} {take.Beat(i)}  {At(m)}  [{effects} fx, {particles} pt]{take.Played(seen, i)}";
                _stage.Game();
                sheet.Add(_stage.Shoot(StripWidth, StripHeight), text);
                close.Add((_stage.ShootClose(StripWidth, StripHeight), "close " + text));
                seen = i;
                return ++next < moments.Count;
            });
            sheet.Row();
            foreach (var (shot, text) in close) sheet.Add(shot, text);
            sheet.Row();
            if (_o.rows.Contains("guard")) Row(m, take, Against.Guards, "guarded", take.Moments(6), sheet);
            if (m.Casts || _o.rows.Contains("miss"))
            {
                var far = ActTwoGalleryTake.Missing(_stage, m);
                Row(m, far, Against.Away, "missed", far.Made >= 0 ? far.Flight(6) : far.Moments(6), sheet);
            }
            BrokenOff(m, take, sheet);
            sheet.Title = $"{Foe.Character.displayName}: {m.move.display} ({m.move.id}), {m.move.total} frames{(m.phase > 0 ? ", phase " + (m.phase + 1) : "")}, from {Metres(take.Apart)}" +
                          $"{(take.Catch >= 0 ? $", catches Kage's {take.Blow.display} on f{take.Catch + 1}" : take.Meets.Count == 0 && (m.Strikes || m.Casts) ? ", met nobody" : "")}. At most {mostEffects} effects, {mostParticles} particles. 60 frames a second, hit-stop counted";
            Written.AddRange(sheet.Save(In("strips", _name, Safe(m.move.id) + ".png")));
            Debug.Log($"[Act2 gallery] {_id} strip {m.move.id}: from {Metres(take.Apart)}, cues {string.Join(" ", take.Cues.Select(c => $"{ActTwoGalleryTake.Short(c.id)}@{c.at + 1}"))}, " +
                      $"{(take.Catch >= 0 ? $"catches {take.Blow.id} {take.Catch + 1}, " : "")}strikes {take.Strike + 1}, meets {string.Join(" ", take.Meets.Select(x => x + 1))}, over {take.End + 1}; {clock.Elapsed.TotalSeconds:0.0} s");
        }

        // The move he plays and its own frame, which an effect goes by.
        string At(GalleryMove m) => !Foe.IsAttacking ? Foe.state.ToString().ToLowerInvariant() : Foe.move == m.move ? $"{Foe.moveFrame}/{Foe.move.total}" : $"{Foe.move.id} {Foe.moveFrame}/{Foe.move.total}";

        void Row(GalleryMove m, ActTwoGalleryTake take, Against against, string name, List<int> moments, ActTwoGallerySheet sheet)
        {
            int next = 0;
            take.Run(_stage, -1f, against, i =>
            {
                if (moments[next] != i) return true;
                if (against == Against.Away) _stage.Flight(); else _stage.Close();
                var (effects, particles) = _stage.Alive;
                sheet.Add(_stage.Shoot(StripWidth, StripHeight), $"{name} f{i + 1}  {At(m)}  [{effects} fx, {particles} pt]");
                return ++next < moments.Count;
            });
            sheet.Row();
        }

        // Kage's blow comes late in the windup, when everything that gathers is there.
        void BrokenOff(GalleryMove m, ActTwoGalleryTake take, ActTwoGallerySheet sheet)
        {
            int strike = take.Strike >= 0 ? take.Strike : take.End / 2, first = take.Cues.Count > 0 ? take.Cues.Min(c => c.at) : 0;
            int at = Mathf.Max(2, Mathf.Max(first + 3, strike - 4)), broke = -1;
            // the blow is a heavy one: it goes through a stance that catches only light ones, and has to come before another one opens
            if (m.Catches) at = Mathf.Max(2, m.move.counterLightOnly ? take.Opens + 2 : take.Opens - 2);
            var after = new[] { 1, 4, 9, 18, 34 };
            int next = 0;
            void Add(string text)
            {
                var (effects, particles) = _stage.Alive;
                _stage.Close();
                sheet.Add(_stage.Shoot(StripWidth, StripHeight), $"{text}  {At(m)}  [{effects} fx, {particles} pt]");
            }
            take.Run(_stage, -1f, Against.Breaks, i =>
            {
                if (i == at - 1) Add($"broken off: f{i + 1}, before the blow");
                if (i < at) return true;
                if (broke < 0 && !Foe.IsAttacking) broke = i;
                if (broke < 0 && i < at + 40) return true;
                if (broke < 0) { Add("a heavy blow does not stop him"); return false; }
                if (i < broke + after[next] - 1) return true;
                Add($"broken off +{i - broke + 1}");
                return ++next < after.Length;
            }, breakAt: at);
            sheet.Row();
        }

        // ------------------------------------------------------------------------------------------------ moments of the fight

        /// <summary>His fight in full-size pictures, facing left and right, and all of them together on one sheet.</summary>
        public void Fight()
        {
            int number = 0;
            using var sheet = new ActTwoGallerySheet(3, Wide, High, $"{Foe.Character.displayName} against Kage: the full-size pictures are beside this one");
            void Keep(string name, string text)
            {
                _stage.Game();
                Shot(1920, 1080, In("fight", $"{_name}-{++number:D2}-{Safe(name)}.png"));
                sheet.Add(_stage.Shoot(Wide, High), $"{number:D2}  {text}");
            }
            void Stance(int phase, float face)
            {
                _stage.Place(2.3f, face, phase, settle: 26);
                for (int i = 0; i < 2; i++) _stage.Step();       // an aura stands where he was before until it is drawn again: Raikon's outline did
                string name = phase == 0 ? "stance" : "second-stance";
                Keep(name, phase == 0 ? "stance" : $"stance of phase {phase + 1}");
            }
            void Moment(GalleryMove m, float face, Against against, params (string name, Func<ActTwoGalleryTake, int> when)[] moments)
            {
                if (m == null) return;
                var take = Take(m);
                var due = moments.Select(x => (x.name, at: Mathf.Max(1, x.when(take)))).OrderBy(x => x.at).ToList();
                take.Run(_stage, face, against == Against.Stands ? take.Plainly : against, i =>
                {
                    while (due.Count > 0 && due[0].at <= i)
                    {
                        Keep(due[0].name, $"{m.move.display}: {due[0].name}{(face > 0f ? ", facing right" : "")}  {At(m)}");
                        due.RemoveAt(0);
                    }
                    return due.Count > 0;
                });
            }
            int Lands(ActTwoGalleryTake t) => t.Meets.Count > 0 ? t.Meets[0] : Mathf.Max(0, t.Strike);
            int LandsLast(ActTwoGalleryTake t) => t.Meets.Count > 0 ? t.Meets[^1] : Mathf.Max(0, t.LastStrike);

            var own = Signatures(0);
            GalleryMove Own(int i) => own.Count == 0 ? null : own[i % own.Count];
            var cast = _all.FirstOrDefault(m => m.Casts && !m.move.isThrow);
            var last = Phases > 1 ? Signatures(Phases - 1).OrderByDescending(m => m.move.total).FirstOrDefault() : null;

            Each(new (string name, Action take)[]
            {
                ("the stance", () => Stance(0, -1f)),
                ("the first signature", () => Moment(Own(0), -1f, Against.Stands, ("windup", t => t.Strike - 2), ("contact", t => Lands(t) + 1))),
                ("the second signature", () => Moment(Own(1), 1f, Against.Stands, ("contact", t => Lands(t) + 2))),
                ("a guarded blow", () => Moment(Own(2), -1f, Against.Guards, ("guarded", t => Lands(t) + 1))),
                ("what he throws or lays", () => Moment(cast, 1f, Against.Stands, ("cast", t => t.Meets.Count > 0 ? (t.Strike + t.Meets[0]) / 2 : t.Strike + 5))),
                ("Kage's blow", () => Struck(1f, () => Keep("struck", "Kage's heavy blow lands"))),
                ("the second stance", () => { if (Phases > 1) Stance(Phases - 1, 1f); }),
                ("the greatest of his arts", () => Moment(last, -1f, Against.Stands, ("art-windup", t => t.Strike - 3), ("art-contact", t => LandsLast(t) + 1))),
                ("a stance that catches", () => Moment(_all.FirstOrDefault(m => m.Catches && !m.enters), 1f, Against.Stands,
                    ("caught", t => t.Catch >= 0 ? t.Catch + 1 : t.Opens + 3), ("answered", t => t.Catch >= 0 ? LandsLast(t) + 1 : t.Opens + 8))),
            }, x => x.name, x => x.take());
            Written.AddRange(sheet.Save(In($"{_name}-fight.png")));
        }

        /// <summary>His own techniques that strike, those of the phase first: abilities, else the longest of his blows.</summary>
        List<GalleryMove> Signatures(int phase)
        {
            var abilities = new HashSet<MoveDef>(Foe.AbilityIds.Select(Foe.AbilityMove).Where(m => m != null));
            var strikes = _all.Where(m => m.phase == phase && m.Strikes && !m.move.isThrow && !m.Catches).ToList();
            var own = strikes.Where(m => abilities.Contains(m.move) || m.enters).ToList();
            own.AddRange(strikes.Except(own).Where(m => !m.move.airborne).OrderByDescending(m => m.move.total).Take(3));
            return own;
        }

        void Struck(float face, Action keep)
        {
            var hero = _stage.Hero;
            var cut = hero.moves.All.Where(m => !m.airborne && !m.isThrow && m.hits.Count > 0 && m.hits[0].sword).OrderByDescending(m => m.hits[0].dmg).First();
            int met = -1, now = 0;
            Action<Fighter, Fighter, HitResult> landed = (by, _, _) => { if (by == hero && met < 0) met = now; };
            _stage.Met += landed;
            try
            {
                _stage.Place(1.35f, face);
                hero.StartMove(cut);
                for (now = 0; now < 120; now++)
                {
                    _stage.Step();
                    if (met >= 0 && now >= met + 2) break;
                }
                keep();
            }
            finally { _stage.Met -= landed; }
        }

        // ------------------------------------------------------------------------------------------------ moments asked for

        /// <summary>
        /// The moments named with -shots, full size: a move and its own frame, such as tsugumi.lunge@25. A frame past the end of the move counts on after it. With
        /// colons what else is wanted:
        /// <list type="bullet">
        /// <item>"caught": Kage strikes a light blow into the stance, and the frames are those of the screen since it was caught: 0 is the catch, 18 in the answer.</item>
        /// <item>"miss": Kage is further off than anything flies, so what is thrown passes and ends by itself. "guard": he guards.</item>
        /// <item>"left" or "right": the way the foe faces. "close": the camera on him. "phase2", "phase3": in that phase, whatever earlier one the move is from.</item>
        /// </list>
        /// parry@3 and block@3 are no moves: Kage's light blow three frames after the foe parried it, or took it on his guard.
        /// </summary>
        public void Shots() => Each(_o.shots, s => s, asked =>
        {
            var parts = asked.Split(':');
            var at = parts[0].Split('@');
            foreach (string part in parts.Skip(1))
                if (part is not ("caught" or "miss" or "guard" or "left" or "right" or "close" or "phase2" or "phase3")) throw new ArgumentException($"\"{part}\" is nothing a moment can be asked for");
            if (at.Length != 2 || !int.TryParse(at[1], out int frame)) throw new ArgumentException("it is a name, an @ and a frame, such as tsugumi.lunge@25");
            float face = parts.Contains("right") ? 1f : -1f;
            int asks = parts.Contains("phase3") ? 2 : parts.Contains("phase2") ? 1 : 0;
            if (asks >= Phases) throw new ArgumentException($"{_id} has {Phases} phases");
            void Keep(string text, bool far = false)
            {
                if (parts.Contains("close")) _stage.Close(); else if (far) _stage.Flight(); else _stage.Game();
                Shot(1920, 1080, In("shots", $"{_name}-{Safe(asked)}.png"));
                Debug.Log($"[Act2 gallery] {_id} shot {asked}: {text}");
            }

            if (at[0] is "parry" or "block")
            {
                bool kept = false;
                bool done = ActTwoGalleryTake.Defends(_stage, asks, face, at[0] == "parry", i =>
                {
                    if (i < frame) return true;
                    Keep($"{i} frames after Kage's blow met his {(at[0] == "parry" ? "parry" : "guard")}, {Foe.state}");
                    kept = true;
                    return false;
                });
                if (!done || !kept) throw new InvalidOperationException($"none of Kage's light blows met his {(at[0] == "parry" ? "parry" : "guard")}");
                return;
            }

            var m = _all.FirstOrDefault(a => a.move.id == at[0])
                ?? _all.FirstOrDefault(a => GalleryMove.Named(a.move, at[0]))
                ?? (Foe.AbilityMove(at[0]) is { } ab ? _all.FirstOrDefault(a => a.move == ab) : null);
            if (m == null && _o.several) { Debug.Log($"[Act2 gallery] {asked} is no moment of {_id}"); return; }
            if (m == null) throw new ArgumentException($"no move of {_id}. He has {string.Join(", ", _all.Select(a => a.move.id))}");
            bool later = asks > m.phase;
            if (later) m = new GalleryMove { move = m.move, phase = asks };
            bool caught = parts.Contains("caught");
            if (caught && !m.Catches) throw new ArgumentException($"{m.move.id} catches nothing. These do: {string.Join(", ", _all.Where(a => a.Catches).Select(a => a.move.id))}");
            var take = later ? ActTwoGalleryTake.Find(_stage, m) : Take(m);
            if (caught && take.Catch < 0) throw new InvalidOperationException("it caught none of Kage's light blows");
            var against = caught ? Against.Strikes : parts.Contains("guard") ? Against.Guards : parts.Contains("miss") ? Against.Away : Against.Stands;
            int past = 0;
            bool shown = false;
            take.Run(_stage, face, against, i =>
            {
                bool playing = Foe.IsAttacking && Foe.move == m.move;
                if (!playing && i > 0) past++;
                if ((caught ? i - take.Catch : playing ? Foe.moveFrame : m.move.total + past) < frame) return true;
                Keep($"frame {i + 1} of the screen, {At(m)}{(caught ? $", {i - take.Catch} after the catch" : "")}", against == Against.Away);
                shown = true;
                return false;
            });
            if (!shown) throw new InvalidOperationException("the move was over before that frame");
        });

        // ------------------------------------------------------------------------------------------------ blows

        /// <summary>
        /// Every blow on the frame its drawn weapon or limb is furthest out, as the fight's camera sees it. The red cross is where the hit point gets to, the
        /// blue one where the drawing strikes.
        /// </summary>
        public void Blows()
        {
            using var sheet = new ActTwoGallerySheet(4, Wide, High,
                $"{Foe.Character.displayName}: every blow. Red: where the blow lands. {(Foe.Sprites != null ? "Blue: where the drawing strikes" : "No sprite set yet, so there is no drawn contact")}");
            Transform red = _stage.Cross(new Color(1f, .1f, .08f), false), blue = _stage.Cross(new Color(.2f, .62f, 1f), true);
            red.gameObject.SetActive(false);
            blue.gameObject.SetActive(false);
            _stage.Plain = true;
            try
            {
                Each(Asked(() => _all.Where(m => m.Strikes)), m => m.move.id, m =>
                {
                    var hits = m.move.hits;
                    var far = hits.Select(_ => float.MinValue).ToArray();
                    var drawn = far.ToArray();
                    var lands = new Vector2[hits.Count];
                    var frame = hits.Select(_ => -1).ToArray();
                    _stage.Effects = false;
                    ActTwoGalleryTake.Play(_stage, m, 3f, -1f, Against.Stands, i =>
                    {
                        if (Foe.move != m.move) return false;
                        for (int k = 0; k < hits.Count; k++)
                        {
                            if (Foe.moveFrame < hits[k].from || Foe.moveFrame > hits[k].to) continue;
                            Vector2 tip = ActTwoGalleryTake.Tip(Foe, hits[k]) - Foe.Pos;
                            if (tip.x * Foe.facing > far[k]) (far[k], lands[k]) = (tip.x * Foe.facing, tip);
                            float reach = Foe.Sprites != null ? (Foe.Sprites.Contact.x - Foe.Pos.x) * Foe.facing : tip.x * Foe.facing;
                            if (reach > drawn[k]) (drawn[k], frame[k]) = (reach, Foe.moveFrame);
                        }
                        return true;
                    });
                    // the same again, stopping at each of them
                    var due = Enumerable.Range(0, hits.Count).Where(k => frame[k] >= 0).OrderBy(k => frame[k]).ToList();
                    if (due.Count == 0) { ActTwoGalleryStage.Notes.Add($"no picture of the blow {m.move.id}: from where it was begun it ended before its blow"); _stage.Effects = true; return; }
                    ActTwoGalleryTake.Play(_stage, m, 3f, -1f, Against.Stands, i =>
                    {
                        while (due.Count > 0 && (Foe.move != m.move || Foe.moveFrame >= frame[due[0]]))
                        {
                            int k = due[0];
                            due.RemoveAt(0);
                            red.position = Foe.Pos + lands[k];
                            red.gameObject.SetActive(true);
                            blue.gameObject.SetActive(Foe.Sprites != null);
                            if (Foe.Sprites != null) blue.position = Foe.Sprites.Contact;
                            _stage.Game();
                            string picture = Foe.Sprites != null
                                ? $"  {Foe.Sprites.Clip.id} {Foe.Sprites.Exposure:F1}, hit {Metres(far[k])}, drawn {Metres(drawn[k])}, slid {Metres(Foe.Sprites.Slide)}" : $", hit {Metres(far[k])}";
                            sheet.Add(_stage.Shoot(Wide, High), $"{m.move.id}{(hits.Count > 1 ? $" {k + 1}/{hits.Count}" : "")} f{Foe.moveFrame}{picture}");
                            red.gameObject.SetActive(false);
                            blue.gameObject.SetActive(false);
                        }
                        return due.Count > 0;
                    });
                    _stage.Effects = true;
                });
                Written.AddRange(sheet.Save(In($"{_name}-blows.png")));
            }
            finally
            {
                _stage.Plain = false;
                _stage.Effects = true;
                Object.DestroyImmediate(red.gameObject);
                Object.DestroyImmediate(blue.gameObject);
            }
        }

        // ------------------------------------------------------------------------------------------------ the change of phase

        /// <summary>
        /// Each change of phase in twelve moments, from the blow that brings it on until he can act again: as the fight's camera sees it, then close. In the
        /// campaign a few lines are spoken between the first moment and the second.
        /// </summary>
        public void PhaseChanges()
        {
            if (Phases < 2) { Debug.Log($"[Act2 gallery] {_id} has one phase, so no picture of a change"); return; }
            const int Moments = 12;
            Each(Enumerable.Range(1, Phases - 1), p => $"the change to phase {p + 1}", p =>
            {
                var cues = new List<(int at, string id)>();
                int now = 0, over = -1, strikes = -1, longest = 420;
                // Everything once with nothing shown, to know how long it takes, and again with the pictures.
                void Change(Func<int, bool> each)
                {
                    _stage.Heal = true;
                    _stage.Place(2.6f, -1f, p - 1, settle: 20);
                    _stage.Heal = false;
                    try
                    {
                        for (int i = 0; i < longest; i++)
                        {
                            if (i == 2) Foe.health = Foe.maxHealth * Foe.Phases.Boss.phases[p].at - .5f;
                            _stage.Step();
                            if (!each(i)) return;
                        }
                    }
                    finally { _stage.Heal = true; }
                }
                Action<string, Fighter> cue = (id, owner) => { if (owner == Foe) cues.Add((now, id)); };
                _stage.Effects = false;
                _stage.Cue += cue;
                try
                {
                    Change(i =>
                    {
                        now = i + 1;
                        if (strikes < 0 && Foe.Phases.Index >= p && Foe.IsAttacking && Foe.move.hits.Any(w => Foe.moveFrame >= w.from)) strikes = i;
                        if (over < 0 && i > 6 && Foe.Phases.Index >= p && !Foe.IsAttacking && Foe.ForcedMove == null) over = i;
                        return over < 0 || i < over + 4;
                    });
                }
                finally { _stage.Cue -= cue; _stage.Effects = true; }
                if (over < 0) over = longest - 40;

                var chosen = new List<int> { 1, 4 };
                void Want(int at, int apart) { if (at > 0 && at < over + 34 && chosen.Count < Moments && chosen.All(c => Mathf.Abs(c - at) >= apart)) chosen.Add(at); }
                Want(over + 24, 4);
                Want(over - 2, 4);
                Want(strikes, 3);
                foreach (var (at, _) in cues) if (chosen.Count < Moments - 3) Want(at + 2, 5);
                while (chosen.Count < Moments)
                {
                    chosen.Sort();
                    int widest = Enumerable.Range(1, chosen.Count - 1).OrderByDescending(i => chosen[i] - chosen[i - 1]).First();
                    if (chosen[widest] - chosen[widest - 1] < 2) break;
                    chosen.Add((chosen[widest] + chosen[widest - 1]) / 2);
                }
                chosen.Sort();

                var phase = Foe.Phases.Boss.phases[p];
                using var sheet = new ActTwoGallerySheet(4, Wide, High,
                    $"{Foe.Character.displayName}, phase {p + 1}: {phase.name}. {(phase.enterMove != null ? $"{phase.enterMove.display} ({phase.enterMove.id})" : "no entry move")}, {over + 1} frames until he can act");
                var close = new List<(Texture2D, string)>();
                int next = 0, seen = -1;
                Change(i =>
                {
                    if (chosen[next] != i) return true;
                    var (effects, particles) = _stage.Alive;
                    string played = string.Join(", ", cues.Where(c => c.at > seen && c.at <= i).Select(c => ActTwoGalleryTake.Short(c.id)).Distinct());
                    string doing = Foe.IsAttacking ? $"{Foe.move.id} {Foe.moveFrame}/{Foe.move.total}" : Foe.state.ToString().ToLowerInvariant();
                    string text = $"f{i + 1}  {doing}  [{effects} fx, {particles} pt]{(played == "" ? "" : "  < " + played)}";
                    _stage.Game();
                    sheet.Add(_stage.Shoot(Wide, High), text);
                    close.Add((_stage.ShootClose(Wide, High), "close " + text));
                    seen = i;
                    return ++next < chosen.Count;
                });
                sheet.Row();
                foreach (var (shot, text) in close) sheet.Add(shot, text);
                Written.AddRange(sheet.Save(In($"{_name}-phase{p + 1}.png")));
            });
        }
    }
}
