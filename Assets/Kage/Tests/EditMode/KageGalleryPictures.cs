using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kage.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The pictures of Kage with one weapon (<see cref="KageGallery"/>), all taken on one stage with one foe: filmstrips of his moves, contacts, single moments,
    /// his rage art and the HUD. The finisher has a stage of its own, and so has the lineup of his gear (KageGalleryLineup.cs).
    /// </summary>
    internal sealed partial class KageGalleryPictures : IDisposable
    {
        const int StripFrames = 12;

        readonly string _weapon, _name;
        readonly KageGalleryOptions _o;
        readonly KageGalleryFiles _files;
        readonly KageGalleryStage _stage;
        readonly KageGalleryScenes _scenes;

        public KageGalleryPictures(string weapon, KageGalleryOptions options, KageGalleryFiles files)
        {
            (_weapon, _o, _files) = (weapon, options, files);
            _name = NameOf(weapon);
            _stage = On(weapon, options, options.foe ?? OrderFootman.Id);
            try { _scenes = new KageGalleryScenes(_stage); }
            catch { _stage.Dispose(); throw; }
        }

        public void Dispose()
        {
            _scenes.Dispose();
            _stage.Dispose();
        }

        Fighter Kage => _stage.Kage;
        Fighter Foe => _stage.Foe;

        static KageGalleryStage On(string weapon, KageGalleryOptions o, string foe) =>
            new(weapon, o.Armor, o.Hair, o.stage ?? KageGalleryStage.Home(foe), foe, o.backdrop);

        static string NameOf(string weapon) => weapon == "fists" ? "Bare hands" : JsTables.Weapon(weapon)?.Name ?? weapon;
        static string Metres(float m) => m.ToString("0.00", CultureInfo.InvariantCulture) + " m";

        /// <summary>What a tile says under it of the effects on it.</summary>
        string InTheAir { get { var (effects, particles) = _stage.Alive; return $"[{effects} fx, {particles} pt]"; } }

        /// <summary>A picture of this moment at a sheet's size.</summary>
        Texture2D Tile() => _stage.Shoot(_o.TileWidth, _o.TileHeight);

        ActTwoGallerySheet Sheet(int columns, string title = "") => new(columns, _o.TileWidth, _o.TileHeight, title);

        /// <summary>This moment at full size in a file of its own, and smaller on the sheet.</summary>
        static void Keep(KageGalleryStage stage, KageGalleryOptions o, KageGalleryFiles files, ActTwoGallerySheet sheet, string text, params string[] path)
        {
            var shot = stage.Shoot(o.width, o.height);
            sheet.Add(KageGalleryFiles.Smaller(shot, o.Smaller), text);
            files.Save(shot, path);
        }

        // ------------------------------------------------------------------------------------------------ strips

        /// <summary>A filmstrip of each move: twelve frames of the screen from the windup to what is left in the air, the foe where the blow lands.</summary>
        public void Strips()
        {
            List<MoveDef> moves;
            if (_o.moves.Length == 0) moves = _scenes.Own();
            else if (_o.moves.Contains("all")) moves = _scenes.Moves.Where(m => m.hits.Count > 0 || m.HasProjectile || m.counterFrom >= 0 || m.isThrow).ToList();
            else moves = _o.moves.Select(Asked).Where(m => m != null).ToList();
            foreach (var move in moves) _files.Try($"{_weapon}, strip of {move.id}", () => Strip(move));
        }

        // Of several weapons one has the move and another doesn't, which is no failure.
        MoveDef Asked(string name)
        {
            var move = _scenes.Named(name);
            if (move != null) return move;
            string has = $"{_weapon} has no move {name}. It has {string.Join(", ", _scenes.Moves.Select(m => m.id))}";
            if (_o.weapons.Length == 1) _files.Failed.Add(has);
            else Debug.Log(KageGallery.Tag + has);
            return null;
        }

        void Strip(MoveDef move)
        {
            var take = _scenes.Take(move);
            var moments = take.Moments(StripFrames);
            using var sheet = Sheet(4);
            int next = 0;
            take.Play(_stage, 1f, i =>
            {
                if (moments[next] != i) return true;
                _stage.Look(KageView.Both);
                sheet.Add(Tile(), $"f{i + 1} {take.Beat(i)}  {KageGalleryTake.At(Kage)}  {InTheAir}");
                return ++next < moments.Count;
            });
            sheet.Title = $"{_name}: {move.display} ({move.id}), {move.total} frames, from {Metres(take.Apart)}" +
                          $"{(take.Catch >= 0 ? $", catches a blow on f{take.Catch + 1}" : move.counterFrom >= 0 ? ", caught nothing" : move.hits.Count > 0 && take.Meets.Count == 0 ? ", met nobody" : "")}";
            _files.Save(sheet, "strips", _weapon, move.id + ".png");
        }

        // ------------------------------------------------------------------------------------------------ hits

        /// <summary>A row for each contact, trait and parry, a dash and a landing, and each of them once at full size.</summary>
        public void Hits()
        {
            var scenes = _scenes.All;
            using var sheet = Sheet(scenes.Max(s => s.frames.Length), $"{_name}: contacts, + frames of the screen since they met");
            foreach (var scene in scenes)
            {
                _files.Try($"{_weapon}, {scene.name}", () =>
                {
                    int next = 0;
                    bool came = scene.play(1f, i =>
                    {
                        if (scene.frames[next] != i) return true;
                        string text = $"{scene.text} +{i}  {KageGalleryTake.At(Kage)}  {InTheAir}";
                        _stage.Look(scene.view);
                        // at full size the one after the flash, when the body of the effect is there
                        if (next == 1) Keep(_stage, _o, _files, sheet, text, "hits", _weapon, scene.name + ".png");
                        else sheet.Add(Tile(), text);
                        return ++next < scene.frames.Length;
                    });
                    if (!came) throw new InvalidOperationException("it never came to that");
                });
                sheet.Row();
            }
            _files.Save(sheet, "hits", _weapon + ".png");
        }

        // ------------------------------------------------------------------------------------------------ single frames

        /// <summary>The frames named with -shots, at full size.</summary>
        public void Shots()
        {
            foreach (var moment in _o.shots) _files.Try($"{_weapon}, {moment.name}@{string.Join(" ", moment.frames)}", () => Shot(moment));
        }

        void Shot(KageGalleryMoment moment)
        {
            var due = moment.frames.Distinct().OrderBy(f => f).ToList();
            float face = moment.how.Contains("left") ? -1f : 1f;
            string how = string.Concat(moment.how.Select(h => "-" + h));

            // Takes what is due by now, and says whether anything is left. Without a view the camera is where the fight has it.
            bool Due(KageGalleryStage stage, int now, KageView? view = null)
            {
                while (due.Count > 0 && due[0] <= now)
                {
                    if (moment.how.Contains("close")) { stage.Follow = false; stage.Look(KageView.Close); }
                    else if (view is { } wanted) stage.Look(wanted);
                    _files.Save(stage.Shoot(_o.width, _o.height), "shots", $"{_weapon}-{moment.name}-{due[0]:D3}{how}.png");
                    due.RemoveAt(0);
                }
                return due.Count > 0;
            }

            if (moment.name is "art" or "artkill") PlayArt(moment.name == "artkill", face, i => Due(_stage, i));
            else if (moment.name == "finisher")
            {
                using var arena = On(_weapon, _o, _o.foe ?? Garan.Id);
                PlayFinisher(arena, _o, face, i => Due(arena, i));
            }
            else if (_scenes.All.FirstOrDefault(s => s.name == moment.name) is { } scene)
            {
                if (!scene.play(face, i => Due(_stage, i, scene.view))) throw new InvalidOperationException("it never came to that");
            }
            else
            {
                var move = Asked(moment.name);
                if (move == null) return;
                int past = 0;
                _scenes.Take(move).Play(_stage, face, i =>
                {
                    bool playing = Kage.IsAttacking && Kage.move == move;
                    if (!playing && i > 0) past++;
                    return Due(_stage, playing ? Kage.moveFrame : move.total + past, KageView.Both);
                }, moment.how.Contains("guard"), moment.how.Contains("miss"));
            }
            if (due.Count > 0) throw new InvalidOperationException($"it was over before frame {string.Join(", ", due)}");
        }

        // ------------------------------------------------------------------------------------------------ the HUD

        /// <summary>The screen of a fight with the Rage bar half full and full, and, with <paramref name="medals"/>, his medal in every armour and with every head.</summary>
        public void Screen(bool medals)
        {
            var hud = _stage.Hud(_o.width, _o.height);
            try
            {
                foreach (var (meter, name) in new[] { (45f, _weapon), (100f, _weapon + "-full") })
                    _files.Try($"{_weapon}, the screen", () =>
                    {
                        _stage.Place(2.4f);
                        Kage.meter = meter;
                        for (int i = 0; i < 40; i++) _stage.Step();
                        _files.Save(_stage.Shoot(_o.width, _o.height), "hud", name + ".png");
                    });
                if (!medals) return;
                const int Size = 384;
                using var sheet = new ActTwoGallerySheet(7, Size, Size, "The medal in the HUD");
                _stage.Place(2.4f);
                foreach (var (armor, hair) in _o.armors.Select(a => (a, _o.Hair)).Concat(_o.hairs.Select(h => (_o.Armor, h))))
                    _files.Try($"the medal, {armor ?? "no armour"}, {hair}", () =>
                    {
                        _stage.Wear(armor, hair);
                        for (int i = 0; i < 12; i++) _stage.Step();
                        sheet.Add(hud.Medal(Size), $"{armor ?? "no armour"}, {hair}");
                    });
                _files.Save(sheet, "hud", "medals.png");
            }
            finally
            {
                _stage.HudOff();
                _stage.Wear(_o.Armor, _o.Hair);
            }
        }

        // ------------------------------------------------------------------------------------------------ the rage art

        const int ArtFrames = 16;
        /// <summary>What the art does with nothing drawn: the frames its blows fall on and what each takes, and the one it is over on.</summary>
        List<(int at, float took)> _blows;
        int _artOver;

        /// <summary>The rage art in sixteen frames, once on a foe that outlives it and once on one that its last blow kills.</summary>
        public void Art()
        {
            if (Kage.Style is not { legendary: true }) { Debug.Log($"{KageGallery.Tag}{_weapon} has no rage art: only the Legendary weapons do"); return; }
            RehearseArt();
            foreach (bool kill in new[] { false, true })
                _files.Try($"{_weapon}, rage art{(kill ? ", with a kill" : "")}", () =>
                {
                    var moments = ArtMoments();
                    string which = kill ? _weapon + "-kill" : _weapon;
                    using var sheet = Sheet(4, $"{_name}: the rage art{(kill ? ", and its last blow kills" : "")}. Frames of the screen, {_artOver + 1} until he can act");
                    int next = 0;
                    PlayArt(kill, 1f, i =>
                    {
                        if (moments[next] != i) return true;
                        Keep(_stage, _o, _files, sheet, $"f{i + 1}  {KageGalleryTake.At(Kage)}  {InTheAir}", "art", $"{which}-{next + 1:D2}.png");
                        return ++next < moments.Count;
                    });
                    _files.Save(sheet, "art", which + ".png");
                });
        }

        void RehearseArt()
        {
            if (_blows != null) return;
            var blows = new List<(int, float)>();
            int over = -1;
            float usual = Foe.maxHealth, left = 100000f;
            _stage.Effects = false;
            _stage.Heal = false;
            try
            {
                bool came = StartArt(1f, left, i =>
                {
                    if (Foe.health < left - .01f) blows.Add((i, left - Foe.health));
                    left = Foe.health;
                    if (over < 0 && Kage.state != FState.Ultimate) over = i;
                    return over < 0 || i < over + 4;
                });
                if (!came) throw new InvalidOperationException($"Special + Down with a full bar began no rage art: he is in {KageGalleryTake.At(Kage)}");
                if (blows.Count == 0) throw new InvalidOperationException("no blow of the rage art reached the foe");
            }
            finally
            {
                _stage.EndArt();
                _stage.Effects = true;
                _stage.Heal = true;
                Foe.maxHealth = Foe.health = usual;
            }
            (_blows, _artOver) = (blows, over < 0 ? 400 : over);
        }

        /// <summary>Kage a step from the foe with a full bar, and the buttons pressed. <paramref name="each"/> has 0 for the first frame of the art. False when none began.</summary>
        bool StartArt(float face, float foeHealth, Func<int, bool> each)
        {
            _stage.Place(1.7f, face);
            Foe.maxHealth = Foe.health = foeHealth;
            Kage.meter = 100f;
            Kage.input = new ScriptedInput().Add(1, dy: -1, buttons: "X").Add(KageGalleryStage.Forever);
            for (int i = 0; i < 20; i++)
            {
                _stage.Step();
                if (Kage.state != FState.Ultimate) continue;
                for (int k = 0; each(k) && k < 900; k++) _stage.Step();
                return true;
            }
            return false;
        }

        /// <summary>The art as the player sees it: the camera's own way with it, and the HUD, on which its name, its word and the breaking glass are.</summary>
        void PlayArt(bool kill, float face, Func<int, bool> each)
        {
            RehearseArt();
            float all = _blows.Sum(b => b.took), usual = Foe.maxHealth;
            int last = _blows[^1].at;
            _stage.Hud(_o.width, _o.height);
            _stage.Follow = true;
            _stage.Heal = false;
            try
            {
                // it falls to the last blow, or keeps a good part of what it had
                bool came = StartArt(face, kill ? Mathf.Max(1f, all - _blows[^1].took * .5f) : all * 1.8f, i =>
                {
                    bool more = each(i);
                    // broken glass is made of the last picture there was, so from the last blow on there is one of every frame
                    if (more && kill && i >= last - 1) Object.DestroyImmediate(_stage.Shoot(_o.width, _o.height));
                    return more;
                });
                if (!came) throw new InvalidOperationException("the rage art did not begin");
            }
            finally
            {
                _stage.EndArt();
                _stage.Heal = true;
                Foe.maxHealth = Foe.health = usual;
            }
        }

        List<int> ArtMoments()
        {
            int first = _blows[0].at, last = _blows[^1].at;
            var chosen = new List<int>();
            void Want(int at, int apart = 3) { if (at >= 0 && chosen.Count < ArtFrames && chosen.All(c => Mathf.Abs(c - at) >= apart)) chosen.Add(at); }
            Want(4);
            foreach (int after in new[] { 1, 8, 24, 48, -4 }) Want(last + after);
            Want(first / 2);
            Want(first + 1);
            foreach (var (at, _) in _blows) if (chosen.Count < ArtFrames - 3) Want(at + 2, 6);
            KageGalleryTake.Fill(chosen, ArtFrames);
            return chosen;
        }

        // ------------------------------------------------------------------------------------------------ the finisher

        const int FinisherFrames = 20;

        /// <summary>The weapon's finisher on a sub-boss in his arena, each blow and what comes of it, as the player sees it; the knock-out also at full size.</summary>
        public static void Finisher(string weapon, KageGalleryOptions o, KageGalleryFiles files)
        {
            using var stage = On(weapon, o, o.foe ?? Garan.Id);
            using var sheet = new ActTwoGallerySheet(5, o.TileWidth, o.TileHeight, "");
            var moments = new List<int>();
            int next = 0;
            bool knockedOut = false;
            var played = PlayFinisher(stage, o, 1f, i =>
            {
                if (i < moments[next]) return true;
                bool now = !knockedOut && stage.Foe.state == FState.KO;
                string text = $"{i}  {KageGalleryTake.At(stage.Kage)}, foe {stage.Foe.state.ToString().ToLowerInvariant()}";
                if (now) { knockedOut = true; Keep(stage, o, files, sheet, text, "finisher", weapon + "-knockout.png"); }
                else
                {
                    var shot = stage.Shoot(o.width, o.height);
                    sheet.Add(KageGalleryFiles.Smaller(shot, o.Smaller), text);
                    Object.DestroyImmediate(shot);
                }
                while (next < moments.Count && moments[next] <= i) next++;
                return next < moments.Count;
            }, finisher =>
            {
                int total = finisher.move.total;
                moments.AddRange(new[] { 4, finisher.knockOut + 1, finisher.knockOut + 12, total, total + 40 });
                foreach (int blow in finisher.blows) if (moments.Count < FinisherFrames && moments.All(m => Mathf.Abs(m - blow - 1) > 2)) moments.Add(blow + 1);
                KageGalleryTake.Fill(moments, FinisherFrames);
            });
            sheet.Title = $"{NameOf(weapon)}: {played.move.display} ({played.id}) on {stage.Foe.Character.displayName}, {played.move.total} frames; blows on {string.Join(", ", played.blows)}, knocked out on {played.knockOut}";
            files.Save(sheet, "finisher", weapon + ".png");
        }

        /// <summary>
        /// Brings the foe to its last sliver of health and has Kage strike, which the finisher takes the place of. <paramref name="each"/> has the finisher's own frame, which
        /// counts on after its end; <paramref name="begin"/> is told which it is before that.
        /// </summary>
        static FinisherDef PlayFinisher(KageGalleryStage stage, KageGalleryOptions o, float face, Func<int, bool> each, Action<FinisherDef> begin = null)
        {
            stage.Hud(o.width, o.height);
            stage.Follow = true;
            stage.Heal = false;
            stage.Place(1.8f, face);
            var kage = stage.Kage;
            stage.Foe.health = stage.Foe.maxHealth * Finishers.LowHealth * .5f;
            kage.StartMove(kage.moves.Select(kage.HasBlade ? Btn.S : Btn.P, 0, 0, false, kage));
            var finisher = kage.Finisher ?? throw new InvalidOperationException($"no finisher began on {stage.Foe.CharacterId}: only a mini-boss and a sub-boss get one");
            begin?.Invoke(finisher);
            int past = 0;
            for (int i = 0; i < 1600; i++)
            {
                stage.Step();
                bool playing = kage.IsAttacking && kage.move == finisher.move;
                if (!playing) past++;
                if (!each(playing ? kage.moveFrame : finisher.move.total + past)) break;
            }
            return finisher;
        }
    }
}
