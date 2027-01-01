using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's moves with a weapon, and the moments between two fighters that a sheet of hits is made of: his blows landing and guarded, the weapon's traits,
    /// his parries, a dash and a landing. Each is played, not posed: the foe strikes and guards as in a fight.
    /// </summary>
    internal sealed class KageGalleryScenes : IDisposable
    {
        /// <summary>A moment. <see cref="play"/> plays it and calls what it is given on every frame from the one it is about (0) until that returns false; it says whether the moment came.</summary>
        public sealed class Scene
        {
            public string name, text;
            public KageView view = KageView.Both;
            public int[] frames = { 0, 2, 4, 8, 16 };
            public Func<float, Func<int, bool>, bool> play;
        }

        readonly KageGalleryStage _s;
        readonly Dictionary<MoveDef, KageGalleryTake> _takes = new();
        List<Scene> _scenes;
        // what the last blow that met anybody came to
        Fighter _by;
        HitResult _result;
        int _met;

        public KageGalleryScenes(KageGalleryStage stage)
        {
            _s = stage;
            _s.Met += Note;
        }

        public void Dispose() => _s.Met -= Note;

        void Note(Fighter by, Fighter to, HitResult result)
        {
            if (result != HitResult.Whiff) (_by, _result, _met) = (by, result, _met + 1);
        }

        Fighter Kage => _s.Kage;
        Fighter Foe => _s.Foe;
        WeaponStyle Style => Kage.Style;
        /// <summary>Bare hands: his fists and feet are the weapon.</summary>
        bool Bare => !Kage.HasBlade;

        public KageGalleryTake Take(MoveDef move)
        {
            if (!_takes.TryGetValue(move, out var take)) _takes[move] = take = KageGalleryTake.Find(_s, move);
            return take;
        }

        // ------------------------------------------------------------------------------------------------ his moves

        List<MoveDef> _moves, _own;

        /// <summary>Every move he has with this weapon, by the buttons that lead to it and then the ones no button was found for.</summary>
        public List<MoveDef> Moves => _moves ??= Reached().Concat(Kage.moves.All).Append(Style?.riposte).Where(m => m != null).Distinct().ToList();

        /// <summary>
        /// The moves that are this weapon's own: its blade's, what it throws and its stances, as far as a button leads to them, and everything its style adds
        /// to the family. Bare hands have all their blows. What is left out for want of a button is in the log.
        /// </summary>
        public List<MoveDef> Own()
        {
            if (_own != null) return _own;
            var reached = new HashSet<MoveDef>(Reached());
            if (Style?.riposte != null) reached.Add(Style.riposte);
            var family = new HashSet<MoveDef>(_s.Fight.MoveSets.Kage.Get(Kage.Family.id).All);
            bool Weapons(MoveDef m) => Bare ? m.hits.Count > 0 || m.HasProjectile || m.counterFrom >= 0 : m.hits.Any(h => h.sword) || m.HasProjectile || m.extraThrows.Count > 0 || m.counterFrom >= 0;
            var own = Moves.Where(Weapons).ToList();
            var lost = own.Where(m => !reached.Contains(m) && family.Contains(m)).ToList();
            if (lost.Count > 0) Debug.Log($"{KageGallery.Tag}{Kage.WeaponId}: no button of his leads to {string.Join(", ", lost.Select(m => m.id))}. -moves photographs them all the same");
            return _own = own.Except(lost).ToList();
        }

        /// <summary>What his buttons select on the ground, in the air, running and out of a dash, and what follows from each.</summary>
        List<MoveDef> Reached()
        {
            var found = new List<MoveDef>();
            void Add(MoveDef m)
            {
                if (m == null || found.Contains(m)) return;
                found.Add(m);
                foreach (var next in m.chain.Values) Add(next);
                foreach (var next in new[] { m.then, m.onContact, m.counterAnswer, m.braceAnswer }) Add(next);
                if (m.counterFrom >= 0 && m.counterAnswer == null) Add(Kage.moves.counterSlash);
            }
            const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var dashes = typeof(Fighter).GetField("_dashDir", Own);
            var (state, dash) = (Kage.state, dashes?.GetValue(Kage));
            try
            {
                foreach (var from in new[] { FState.Idle, FState.Run, FState.Dash })
                {
                    Kage.state = from;
                    dashes?.SetValue(Kage, from == FState.Dash ? 1 : 0);
                    foreach (var button in new[] { Btn.S, Btn.P, Btn.K, Btn.X })
                        foreach (bool air in new[] { false, true })
                            foreach (int dy in new[] { 0, 1, -1 })
                                foreach (int fwd in new[] { 0, 1, -1 })
                                    if (!air || from == FState.Idle) Add(Kage.moves.Select(button, fwd, dy, air, Kage));
                }
            }
            finally
            {
                Kage.state = state;
                dashes?.SetValue(Kage, dash);
            }
            return found;
        }

        public MoveDef Named(string name)
        {
            bool Same(string a) => string.Equals(a, name, StringComparison.OrdinalIgnoreCase);
            return Moves.FirstOrDefault(m => Same(m.id)) ?? Moves.FirstOrDefault(m => Same(m.display) || Same(m.display.Replace(" ", "")) || Same(m.id.Substring(m.id.LastIndexOf('.') + 1)));
        }

        static bool Heavy(MoveDef m) => m.hits.Any(h => h.heavy || h.launch || h.knockdown);
        IEnumerable<MoveDef> Ground => Own().Where(m => m.hits.Count > 0 && !m.airborne && !m.isThrow && m.counterFrom < 0 && m != Style?.riposte);

        /// <summary>His plain blow, the first of its button's string, or his lightest where that one is heavy already.</summary>
        public MoveDef Light()
        {
            var plain = Kage.moves.Select(Bare ? Btn.P : Btn.S, 0, 0, false, Kage);
            if (plain != null && !Heavy(plain)) return plain;
            return Ground.OrderBy(Heavy).ThenBy(m => m.hits.Max(h => h.dmg)).First();
        }

        public MoveDef HeavyBlow() => Ground.OrderByDescending(Heavy).ThenByDescending(m => m.hits.Max(h => h.dmg)).First();

        // ------------------------------------------------------------------------------------------------ playing a moment

        /// <summary>Steps until <paramref name="began"/> holds after a frame, then shows that frame (0) and those after it. False when it never does.</summary>
        bool From(Func<bool> began, Func<int, bool> each, int patience = 180)
        {
            for (int i = 0; i < patience; i++)
            {
                _s.Step();
                if (!began()) continue;
                for (int k = 0; each(k) && k < 400; k++) _s.Step();
                return true;
            }
            return false;
        }

        /// <summary>Whether it comes at all, found out with nothing drawn.</summary>
        bool Comes(Func<Func<int, bool>, bool> play)
        {
            bool shown = _s.Effects;
            _s.Effects = false;
            try { return play(_ => false); }
            finally { _s.Effects = shown; }
        }

        /// <summary>One of his blows until it comes to <paramref name="want"/>.</summary>
        bool Blow(MoveDef move, float apart, float face, HitResult want, Func<int, bool> each, bool guards = false)
        {
            _s.Place(apart, face, settle: guards ? 26 : 14, foeHolds: guards ? "G" : "");
            _met = 0;
            Kage.StartMove(move);
            return From(() => _met > 0 && _by == Kage && _result == want, each, move.total + 60);
        }

        /// <summary>
        /// The same blow again and again, the foe back in its place each time, until one has landed that <paramref name="done"/> accepts: momentum that has grown, a
        /// mark that is spent.
        /// </summary>
        /// <param name="anew">The foe is on its feet again for each, with nothing left on it of the last one.</param>
        bool Again(MoveDef move, float apart, float face, int most, bool anew, Func<int, bool> done, Func<int, bool> each)
        {
            _s.Place(apart, face);
            for (int blow = 1; blow <= most; blow++)
            {
                if (anew) _s.FoeAgain(apart);
                else KageGalleryStage.Put(Foe, Kage.Pos.x + face * apart);
                _met = 0;
                Kage.StartMove(move);
                if (!From(() => _met > 0 && _by == Kage && _result == HitResult.Hit, _ => false, move.total + 40)) return false;
                if (done(blow))
                {
                    for (int k = 0; each(k) && k < 400; k++) _s.Step();
                    return true;
                }
                for (int i = 0; i < 12; i++) _s.Step();
            }
            return false;
        }

        /// <summary>The foe strikes, and Kage presses Guard <paramref name="early"/> frames before the blow is there.</summary>
        bool Defend(int early, float face, Func<bool> began, Func<int, bool> each)
        {
            var blow = _s.FoesBlow() ?? throw new InvalidOperationException($"no light blow of {Foe.CharacterId}'s reaches him");
            _s.Place(blow.apart, face);
            var keys = new ScriptedInput();
            if (blow.lands > early) keys.Add(blow.lands - early);
            Kage.input = keys.Add(KageGalleryStage.Forever, buttons: "G");
            _met = 0;
            Foe.StartMove(blow.move);
            return From(began, each, blow.lands + 20);
        }

        /// <summary>He takes a blow on his guard and answers out of it with the Weapon button, which is his style's riposte then.</summary>
        bool Riposte(float face, Func<int, bool> each)
        {
            Kage.meter = 100f;
            if (!Defend(30, face, () => _met > 0 && _by == Foe && _result is HitResult.Blocked or HitResult.Parried, _ => false)) return false;
            Kage.input = new ScriptedInput().Add(KageGalleryStage.Forever, buttons: "S");
            return From(() => Kage.move == Style.riposte && _by == Kage && _result == HitResult.Hit, each, 90);
        }

        bool Parry(bool perfect, float face, Func<int, bool> each)
        {
            var t = Tuning.Get<ParryTuning>();
            foreach (int early in perfect ? new[] { 1, 2, 0, 3 } : new[] { t.windowFrames - 1, t.windowFrames - 2, t.perfectFrames + 2, t.windowFrames })
            {
                bool Play(Func<int, bool> show) => Defend(early, face, () => _met > 0 && _by == Foe && _result == HitResult.Parried && Kage.LastParryPerfect == perfect, show);
                if (Comes(Play)) return Play(each);
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the moments

        public List<Scene> All => _scenes ??= Build();

        List<Scene> Build()
        {
            var all = new List<Scene>();
            void Add(string name, string text, Func<float, Func<int, bool>, bool> play, KageView view = KageView.Both, params int[] frames)
            {
                var scene = new Scene { name = name, text = text, play = play, view = view };
                if (frames.Length > 0) scene.frames = frames;
                all.Add(scene);
            }
            MoveDef light = Light(), heavy = HeavyBlow();
            Add("light", $"light, {light.display}", (face, each) => Blow(light, Take(light).Apart, face, HitResult.Hit, each));
            Add("heavy", $"heavy, {heavy.display}", (face, each) => Blow(heavy, Take(heavy).Apart, face, HitResult.Hit, each));
            Add("guarded", "guarded", (face, each) =>
            {
                // not every blow is stopped by a standing guard
                foreach (var move in Ground.OrderByDescending(m => m == light))
                    if (Comes(show => Blow(move, Take(move).Apart, face, HitResult.Blocked, show, true))) return Blow(move, Take(move).Apart, face, HitResult.Blocked, each, true);
                return false;
            });
            Traits(Add, light, heavy);
            Add("parry", "parry", (face, each) => Parry(false, face, each));
            Add("perfect", "perfect parry", (face, each) => Parry(true, face, each));
            Add("dash", "dash", (face, each) =>
            {
                _s.Place(6.5f, face);
                Kage.input = new ScriptedInput().Add(40, fwd: 1, dash: true);
                return From(() => Kage.state == FState.Dash, each, 20);
            }, KageView.Kage, 1, 4, 8, 12, 18);
            Add("landing", "landing", (face, each) =>
            {
                _s.Place(6.5f, face);
                Kage.input = new ScriptedInput().Add(20, dy: 1);
                return From(() => Kage.state == FState.Land, each);
            }, KageView.Kage, 0, 2, 5, 9, 14);
            return all;
        }

        delegate void Adder(string name, string text, Func<float, Func<int, bool>, bool> play, KageView view = KageView.Both, params int[] frames);

        /// <summary>What only this weapon does (docs/weapon-styles.md), as its style says it has it. The plain katana, the Yari and the bare hands have nothing of the kind.</summary>
        void Traits(Adder add, MoveDef light, MoveDef heavy)
        {
            var s = Style;
            if (s == null) return;
            if (s.HasMomentum)
                add("tempo", "momentum at its most", (face, each) => Again(light, Take(light).Apart, face, 16, true, _ => Kage.Momentum >= s.tempoMax - .001f, each));
            if (s.HasRiposte)
                add("riposte", $"riposte, {s.riposte.display}", Riposte);
            if (s.echoes is { Length: > 0 } && Moves.FirstOrDefault(m => m.id == s.echoes[0].moveId) is { } drawn)
                add("echo", $"silent cut after {drawn.display}", (face, each) =>
                {
                    bool waits = false;
                    _s.Place(Take(drawn).Apart, face);
                    Kage.StartMove(drawn);
                    return From(() =>
                    {
                        bool opens = waits && Kage.PendingSilentCuts == 0;
                        waits |= Kage.PendingSilentCuts > 0;
                        return opens;
                    }, each);
                });
            if (s.guardCrushChip > 0f)
                add("crush", "guard crushed", (face, each) =>
                {
                    foreach (var move in Ground.Where(m => m.hits[0].sword).OrderByDescending(m => m == heavy).ThenByDescending(Heavy))
                        if (Comes(show => Blow(move, Take(move).Apart, face, HitResult.Blocked, show, true))) return Blow(move, Take(move).Apart, face, HitResult.Blocked, each, true);
                    return false;
                });
            if (s.HasSweetSpot)
                add("tip", $"the point, {light.display}", (face, each) =>
                {
                    // the furthest that it still lands
                    for (float apart = Take(light).Apart + .6f; apart > .8f; apart -= .06f)
                        if (Comes(show => Blow(light, apart, face, HitResult.Hit, show))) return Blow(light, apart, face, HitResult.Hit, each);
                    return false;
                });
            if (s.HasHook)
            {
                add("hook", "hooked", (face, each) => Again(light, Take(light).Apart, face, 1, false, _ => true, each));
                add("reap", "reaped, the mark spent", (face, each) => Again(light, Take(light).Apart, face, 3, false, n => n > 1 && !Foe.Hooked, each));
            }
            if (Kage.moves is NisshokuMoves crescents)
            {
                add("charged", "both charges in hand", (face, each) =>
                {
                    _s.Place(2.4f, face);
                    Kage.FillCharge();
                    return From(() => true, each);
                }, KageView.Kage, 1, 6, 12, 20, 30);
                foreach (var both in new[] { crescents.eclipse, crescents.corona })
                    add(both == crescents.eclipse ? "total" : "total-corona", $"Total Eclipse, {both.display}", (face, each) =>
                    {
                        _s.Place(Take(both).Apart, face);
                        Kage.FillCharge();
                        Kage.StartMove(both);
                        return From(() => Kage.move == both && Kage.moveFrame >= both.hits[0].from, each);
                    }, KageView.Both, 0, 6, 12, 15, 18, 22);
            }
            if (Kage.moves is NisshokuMoves moon)
            {
                add("moon-out", "the moon out there", (face, each) => { _s.Place(2.2f, face); Kage.StartMove(moon.orbit); return From(() => Kage.MoonAway, each); }, KageView.Both, 0, 6, 14, 26, 40, 60);
                add("moon-flare", "the sun alone", (face, each) => { _s.Place(1.2f, face); Kage.LetMoonGo(new Vector2(Kage.Pos.x + face * 2f, Kage.Pos.y + 1f)); Kage.StartMove(moon.press); return From(() => Kage.move == moon.press && Kage.moveFrame >= 4, each); }, KageView.Both, 0, 5, 9, 11, 14, 22);
                add("implosion", "Total Eclipse out of his hands", (face, each) => { _s.Place(2.3f, face); Kage.LetMoonGo(new Vector2(Kage.Pos.x + face * 2.9f, Kage.Pos.y + 1f)); Kage.StartMove(moon.implode); return From(() => Kage.move == moon.implode && Kage.moveFrame >= 6, each); }, KageView.Both, 0, 4, 8, 10, 11, 13, 16, 22);
            }
            if (Kage.moves is RyujinMoves sea)
            {
                bool Sent(float apart, float face) { _s.Place(apart, face); Kage.StartMove(sea.harpoon); return true; }
                add("harpoon", "thrown through him, and the lightning", (face, each) => Sent(2.6f, face) && From(() => Kage.TridentAway, each), KageView.Both, 0, 4, 9, 20, 46, 56);
                MoveDef sent = null;
                bool After(MoveDef next, int wait)
                {
                    if (sent != next && Kage.Trident == TridentIs.Planted && Kage.TridentAge >= wait) Kage.StartMove(sent = next);
                    return sent == next && Kage.move == next;
                }
                add("recall", "called back through him, and the fork", (face, each) => { sent = null; return Sent(2.6f, face) && From(() => After(sea.recall, 24), each); }, KageView.Both, 0, 5, 9, 14, 22, 32, 44);
                add("blink", "there with the lightning", (face, each) => { sent = null; return Sent(3f, face) && From(() => After(sea.blink, 20), each); }, KageView.Both, 0, 4, 9, 14, 17, 22, 30);
            }
            if (Kage.moves is TenkaiMoves sky)
                add("sever", "two rifts, and the Sever through both", (face, each) =>
                {
                    _s.Place(1.5f, face);
                    Kage.OpenRift(1.2f);
                    Kage.OpenRift(2.8f);
                    Kage.StartMove(sky.sever);
                    return From(() => Kage.move == sky.sever && Kage.moveFrame >= 4, each);
                }, KageView.Both, 0, 14, 26, 28, 30, 33, 40);
            if (s.HasQuake)
                foreach (var quake in s.quakes)
                    if (Moves.FirstOrDefault(m => m.id == quake.moveId) is { } smash)
                    {
                        add(quake.Equals(s.quakes[0]) ? "quake" : "quake-" + smash.id, $"quake, {smash.display}", (face, each) =>
                        {
                            _s.Place(Take(smash).Apart, face);
                            Kage.StartMove(smash);
                            return From(() => Kage.move == smash && Kage.moveFrame >= quake.frame, each);
                        });
                    }
        }
    }
}
