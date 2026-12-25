using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Kage.Tests
{
    /// <summary>
    /// What a redesign must leave alone (SAN-196): Raikon, Akari, the young pair and Kage's weapon families. Act II's sub-bosses, the Hollow Ward and the
    /// Hollow Mimic were on the list until they got fights of their own (SAN-214). It writes their data (moves,
    /// abilities, phases, AI, looks, cues), fights played frame by frame from a seed, and pictures, to Logs/unchanged-(KAGE_LABEL). Run it on two
    /// commits and compare the folders with Tools/kage_unchanged.py. It uses nothing newer than c1851176, so the file can be copied into a tree at
    /// that commit. Only fields that differ from their default are written: a new, unused setting on a shared class changes nothing.
    /// </summary>
    [Explicit("Writes a dump to compare with another commit's. The pictures need a graphics device.")]
    public class UnchangedReport
    {
        static readonly string[] OffLimits =
        {
            Raikon.Id, Akari.Id, YoungKage.Id, YoungRem.Id,
        };

        static IEnumerable<string> Weapons => WeaponFamilies.PlayableWeapons();

        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        GameObject _root;
        Scene _world;
        SimulationMode2D _mode;
        RenderTexture _rt, _active;

        [SetUp] public void SetUp() { _mode = Physics2D.simulationMode; _active = RenderTexture.active; }

        [TearDown]
        public void TearDown()
        {
            End();
            RenderTexture.active = _active;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void End()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            if (_world.IsValid()) EditorSceneManager.ClosePreviewScene(_world);
            _world = default;
        }

        static string Folder(string part)
        {
            string label = Environment.GetEnvironmentVariable("KAGE_LABEL");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "unchanged-" + (string.IsNullOrEmpty(label) ? "now" : label), part));
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>A fight in a physics world of its own, with the sprite fighters on where this commit has them, as in play.</summary>
        FightBuilder Begin(int seed, bool visuals)
        {
            End();
            Random.InitState(seed);
            _root = new GameObject("Unchanged");
            _world = EditorSceneManager.NewPreviewScene();
            SceneManager.MoveGameObjectToScene(_root, _world);
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            typeof(FightContext).GetMethod("UseOwnScene", Any).Invoke(b.Context, new object[] { _world });
            typeof(FightContext).GetField("SpriteFighters", Any)?.SetValue(b.Context, true);
            b.Context.SimulateVisuals = visuals;
            b.AddGround();
            return b;
        }

        static CharacterDef Armed(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        // ---------------------------------------------------------------------------------------------- data

        [Test]
        public void Data()
        {
            string dir = Folder("data");
            foreach (string id in OffLimits)
            {
                var b = Begin(1, false);
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var ai = new AIInputSource { level = 1f };
                var f = b.Spawn(CharacterCatalog.Get(id), 1, ai);
                b.Build();
                var d = new Dump();
                d.Section("character", f.Character);
                d.Section("moves " + f.moves.GetType().Name, f.moves);
                d.Section("boss", f.Character.bossId == null ? null : BossCatalog.Get(f.Character.bossId));
                foreach (string a in f.Character.abilities) d.Section("ability " + a, AbilityCatalog.Get(a));
                d.Section("ai", ai);
                d.Section("rig", f.def);
                File.WriteAllText(Path.Combine(dir, id + ".txt"), d.ToString());
            }
            End();
            var sets = new MoveSets();
            foreach (string w in Weapons)
            {
                var d = new Dump();
                var family = WeaponFamilies.Get(WeaponFamilies.FamilyIdOf(w));
                d.Section("family", family);
                d.Section("style", WeaponStyles.Of(w));
                d.Section("moves", sets.Get(family.id, WeaponStyles.Of(w)));
                File.WriteAllText(Path.Combine(dir, "weapon-" + w + ".txt"), d.ToString());
            }
            foreach (string id in new[] { WeaponFamilies.Katana, WeaponFamilies.Fists, WeaponFamilies.Twin, WeaponFamilies.Spear, WeaponFamilies.Chain, WeaponFamilies.Cleaver, WeaponFamilies.Tachi })
            {
                var d = new Dump();
                d.Section("moves", sets.Get(id));
                File.WriteAllText(Path.Combine(dir, "family-" + id + ".txt"), d.ToString());
            }
            var cues = new Dump();
            var players = (IDictionary)typeof(EffectCues).GetField("Players", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            foreach (string id in players.Keys.Cast<string>().OrderBy(k => k, StringComparer.Ordinal)) cues.Section(id, players[id]);
            File.WriteAllText(Path.Combine(dir, "cues.txt"), cues.ToString());
        }

        /// <summary>Writes an object as text: every field that isn't its type's default, by name, and each object once.</summary>
        sealed class Dump
        {
            readonly StringBuilder _s = new();
            readonly Dictionary<object, int> _seen = new(new Same());

            sealed class Same : IEqualityComparer<object>
            {
                bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
                int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
            }

            public override string ToString() => _s.ToString();

            public void Section(string title, object o) { _s.Append("== ").Append(title).Append('\n'); Write("", o, 1); }

            static string Clean(string name) => Regex.Replace(name, @"\d+", "N");

            void Line(int depth, string name, string text) => _s.Append(' ', depth * 2).Append(name).Append(name == "" ? "" : ": ").Append(text).Append('\n');

            void Write(string name, object o, int depth)
            {
                switch (o)
                {
                    case null: Line(depth, name, "none"); return;
                    case Fighter: return;
                    case string s: Line(depth, name, '"' + s + '"'); return;
                    case float f: Line(depth, name, f.ToString("R", CultureInfo.InvariantCulture)); return;
                    case double f: Line(depth, name, f.ToString("R", CultureInfo.InvariantCulture)); return;
                    case Vector2 v: Line(depth, name, Vec(v.x, v.y)); return;
                    case Vector3 v: Line(depth, name, Vec(v.x, v.y, v.z)); return;
                    case Vector4 v: Line(depth, name, Vec(v.x, v.y, v.z, v.w)); return;
                    case Color c: Line(depth, name, Vec(c.r, c.g, c.b, c.a)); return;
                    case Object u: Line(depth, name, u == null ? "none" : u.GetType().Name + " " + u.name); return;
                    case Type t: Line(depth, name, t.FullName); return;
                }
                var type = o.GetType();
                if (type.IsPrimitive || type.IsEnum || o is decimal) { Line(depth, name, Convert.ToString(o, CultureInfo.InvariantCulture)); return; }
                if (o is Delegate d)
                {
                    foreach (var one in d.GetInvocationList())
                    {
                        Line(depth, name, "-> " + Clean((one.Method.DeclaringType?.FullName ?? "") + "." + one.Method.Name));
                        if (one.Target != null && one.Target.GetType().Name.Contains("DisplayClass")) Write("with", one.Target, depth + 1);
                    }
                    return;
                }
                if (!type.IsValueType)
                {
                    if (_seen.TryGetValue(o, out int first)) { Line(depth, name, Name(o) + " (above)"); return; }
                    _seen[o] = _seen.Count;
                }
                if (o is IDictionary map)
                {
                    Line(depth, name, $"map of {map.Count}");
                    foreach (var k in map.Keys.Cast<object>().OrderBy(k => Name(k), StringComparer.Ordinal)) Write(Name(k), map[k], depth + 1);
                    return;
                }
                if (o is IEnumerable many)
                {
                    var all = many.Cast<object>().ToList();
                    Line(depth, name, $"list of {all.Count}");
                    foreach (var one in all) Write("-", one, depth + 1);
                    return;
                }
                Line(depth, name, Clean(type.Name) + " " + Name(o));
                for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                    foreach (var f in t.GetFields(Any | BindingFlags.DeclaredOnly).OrderBy(f => f.Name, StringComparer.Ordinal))
                    {
                        var value = f.GetValue(o);
                        if (value == null || value is Fighter || f.FieldType.IsValueType && value.Equals(Activator.CreateInstance(f.FieldType))) continue;
                        Write(f.Name, value, depth + 1);
                    }
            }

            static string Vec(params float[] v) => "(" + string.Join(", ", v.Select(x => x.ToString("R", CultureInfo.InvariantCulture))) + ")";

            static string Name(object o) => o switch
            {
                MoveDef m => m.id,
                AbilityDef a => a.id,
                string or Enum => o.ToString(),
                _ => o.GetType().IsPrimitive ? Convert.ToString(o, CultureInfo.InvariantCulture) : "",
            };
        }

        // ---------------------------------------------------------------------------------------------- fights

        /// <summary>Kage at random from a seed: he walks, jumps, guards, dodges and presses everything.</summary>
        sealed class Wild : IInputSource
        {
            readonly System.Random _r;
            FrameInput _held;
            int _left;

            public Wild(int seed) => _r = new System.Random(seed);
            public void Sample() { }

            public FrameInput Poll(Fighter self)
            {
                if (self.meter > 99f) self.meter = 99f;     // a full bar was a rage art at c1851176, and is not one now
                var o = _held;
                if (_left-- > 0) return o;
                var foe = self.opponent;
                int to = foe != null && foe.Pos.x < self.Pos.x ? -1 : 1;
                bool near = foe == null || Mathf.Abs(foe.Pos.x - self.Pos.x) < 1.6f;
                _held = default;
                _left = 3 + _r.Next(near ? 9 : 16);
                double what = _r.NextDouble();
                if (what < .25) { _held.guard = true; _held.dy = _r.NextDouble() < .3 ? -1 : 0; return _held; }
                _held.dx = near ? _r.Next(3) - 1 : to;
                if (what < .5 && !near) return _held;
                o = _held;
                o.dy = _r.NextDouble() < .25 ? -1 : 0;
                switch (_r.Next(near ? 10 : 14))
                {
                    case 0: case 1: case 2: o.s = true; break;
                    case 3: case 4: o.p = true; break;
                    case 5: case 6: o.k = true; break;
                    case 7: case 8: o.x = true; break;
                    case 9: o.jump = true; o.dy = 1; break;
                    case 10: o.dash = true; break;
                }
                return o;       // pressed for one frame, the direction held on
            }
        }

        static IEnumerable<object[]> Fights()
        {
            var weapons = Weapons.ToList();
            foreach (string w in weapons) yield return new object[] { Raikon.Id, w, 1 };
            for (int i = 1; i < OffLimits.Length; i++)
                for (int seed = 1; seed <= 3; seed++)
                    yield return new object[] { OffLimits[i], weapons[(i * 3 + seed * 4) % weapons.Count], seed };
        }

        [Test]
        public void EveryFight()
        {
            string dir = Folder("fights");
            int seconds = int.TryParse(Environment.GetEnvironmentVariable("KAGE_SECONDS"), out int n) ? n : 45;
            foreach (var one in Fights()) Fight(dir, (string)one[0], (string)one[1], (int)one[2], seconds * 60);
        }

        void Fight(string dir, string foeId, string weapon, int seed, int frames)
        {
            var log = new StringBuilder();
            var b = Begin(seed * 77, false);
            var kage = b.Spawn(Armed(weapon), 0, new Wild(seed));
            var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, new AIInputSource { level = 1.1f });
            b.Build().Begin();
            kage.ResetForRound(-1.8f, 1f); kage.BeginFight();
            foe.ResetForRound(1.8f, -1f); foe.BeginFight();
            var fields = typeof(CombatEvent).GetFields(Any).Where(f => f.FieldType != typeof(Fighter)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
            int frame = 0;
            void Saw(CombatEvent e) => log.Append(frame).Append(" EVENT ").Append(string.Join(" ", fields.Select(f => f.Name.TrimStart('<').Split('>')[0] + "=" + Text(f.GetValue(e))))).Append('\n');
            void Cue(string id, Vector2 at, in CueArgs a) =>
                log.Append(frame).Append($" CUE {id} {Text(at)} by={a.owner?.FighterId} dir={Text(a.dir)} scale={Text(a.scale)} seconds={Text(a.seconds)} size={Text(a.size)}\n");
            b.Context.Events.Published += Saw;
            EffectCues.Played += Cue;
            try
            {
                for (; frame < frames && foe.state != FState.KO; frame++)
                {
                    b.Loop.StepHeadless();
                    // Kage never falls, so the whole of the foe's kit has its time; the foe falls slowly, through every phase
                    if (kage.state != FState.KO) kage.health = kage.maxHealth;
                    foreach (var f in new[] { kage, foe })
                        log.Append(frame).Append($" {f.FighterId} {f.state} {f.move?.id}:{f.moveFrame} at={Text(f.Pos)} v={Text(f.rb.linearVelocity)} hp={Text(f.health)} rage={Text(f.meter)} pose={Pose(f)}\n");
                }
            }
            finally
            {
                EffectCues.Played -= Cue;
                b.Context.Events.Published -= Saw;
            }
            File.WriteAllText(Path.Combine(dir, $"{foeId}-{weapon}-{seed}.txt"), log.ToString());
        }

        /// <summary>The whole skeleton in one number: every bone's place.</summary>
        static string Pose(Fighter f)
        {
            uint h = 2166136261;
            foreach (var bone in f.rig.bones)
                if (bone != null)
                {
                    Vector3 p = bone.position;
                    foreach (float x in new[] { p.x, p.y }) foreach (byte y in BitConverter.GetBytes(x)) h = (h ^ y) * 16777619;
                }
            return h.ToString("x8");
        }

        static string Text(object o) => o switch
        {
            null => "",
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            Vector2 v => v.x.ToString("R", CultureInfo.InvariantCulture) + "," + v.y.ToString("R", CultureInfo.InvariantCulture),
            _ => Convert.ToString(o, CultureInfo.InvariantCulture),
        };

        // ---------------------------------------------------------------------------------------------- pictures

        /// <summary>Twice over: what differs between the two is noise, not a change (a hanging charm swings a pixel further).</summary>
        [Test]
        public void Pictures([Values("pictures", "pictures-again")] string part)
        {
            string dir = Folder(part);
            const int W = 480, H = 360;
            _rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            foreach (string id in OffLimits)
            {
                var b = Begin(5, true);
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var foe = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                b.Build().Begin();
                var eye = new GameObject("Eye");
                eye.transform.SetParent(_root.transform, false);
                var cam = eye.AddComponent<Camera>();
                cam.scene = _world;
                cam.orthographic = true;
                cam.orthographicSize = 1.7f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.45f, .47f, .5f);
                cam.targetTexture = _rt;
                cam.aspect = W / (float)H;
                void Place()
                {
                    kage.ResetForRound(-5f, 1f); kage.BeginFight();
                    foe.ResetForRound(1.5f, -1f); foe.BeginFight();
                    foe.input = new ScriptedInput();
                }
                void Step(int n) { for (int i = 0; i < n; i++) b.Loop.StepHeadless(); }
                void Take(string name)
                {
                    // Kage is meant to look different, and a foe who steps through him brings him into the picture
                    foreach (var r in kage.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
                    if (kage.rig.scarf != null) foreach (var r in kage.rig.scarf.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
                    eye.transform.position = new Vector3(foe.Pos.x, 1.35f, -10f);
                    cam.Render();
                    RenderTexture.active = _rt;
                    var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
                    shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    shot.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"{id}-{name}.png"), shot.EncodeToPNG());
                    Object.DestroyImmediate(shot);
                }
                Place(); Step(20); Take("idle");
                Place(); foe.input = new ScriptedInput().Add(60, fwd: 1); Step(24); Take("walk");
                Place(); foe.input = new ScriptedInput().Add(60, buttons: "G"); Step(30); Take("guard");
                foreach (string a in foe.Character.abilities)
                {
                    var m = AbilityCatalog.Get(a).move;
                    if (m == null) continue;
                    Place(); Step(5); foe.StartMove(m); Step(m.hits.Count > 0 ? m.hits[0].from : m.total / 2); Take("ability-" + a.Replace('.', '_'));
                }
                Place();
                foe.ReceiveHit(new HitInfo { attacker = kage, w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true }, dmg = 1, kb = new Vector2(2f, 5.5f), contact = foe.Pos + Vector2.up, moveId = "test", window = -1 });
                Step(12); Take("launched"); Step(60); Take("down");
            }
        }
    }
}
