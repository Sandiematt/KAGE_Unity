using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The Armory's armour, hairstyle and helmet tabs as the player sees them, for <see cref="KageGallery"/>: the game's own screen (<see cref="ArmoryScreen"/>) over
    /// its own studio (<see cref="ArmoryWorld"/>), with an item selected. The save is made for the pictures, and nothing is written to the player's.
    /// </summary>
    internal sealed class KageGalleryArmory : IDisposable
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const float Dt = KageGalleryStage.Dt;

        readonly GameObject _root;
        readonly ArmoryWorld _world;
        readonly FlowController _flow;
        readonly ArmoryScreen _screen;
        readonly Camera _cam;
        readonly RenderTexture _target;
        readonly Dictionary<Type, MethodInfo> _tickers = new();
        float _time;

        /// <summary>
        /// The armours, hairstyles and helmets that were named, each selected in its tab; with none named, every hairstyle and helmet, and of the armours the first
        /// and the last, which are the two ends of the row, and four weapons. A weapon of the second phase that was named is shown in its phase and in the merchant's
        /// catalogue, after the two phases as a player finds them before the merchant has come.
        /// </summary>
        public static void Draw(KageGalleryOptions o, KageGalleryFiles files)
        {
            var second = o.weapons.Where(w => GameRules.PhaseOf(w) == WeaponPhase.Second).ToArray();
            if (second.Length > 0) { Phases(o, files, second); return; }
            using var armory = new KageGalleryArmory(o.width, o.height);
            var wanted = new List<(ArmoryTab tab, string id)>();
            // the armours that are rewards of the road are never listed there
            var armors = o.armors.Where(a => a is not (null or "ikazuchi_do" or "shiden_yoroi")).ToArray();
            if (o.armorsNamed.Length == 0 && armors.Length > 1) armors = new[] { armors[0], armors[^1] };
            if (o.armorsNamed.Length == 0) wanted.AddRange(new[] { "mumei", "tsubame", "onikiri", "mizuchi" }.Select(w => (ArmoryTab.Weapons, w)));      // Kage with the weapon, since 2026-12-29
            wanted.AddRange(armors.Select(a => (ArmoryTab.Armor, a)));
            wanted.AddRange(o.hairs.Select(h => (Hairstyles.HelmetTier(h) == null ? ArmoryTab.Hairstyles : ArmoryTab.Helmets, h)));
            using var sheet = new ActTwoGallerySheet(3, o.TileWidth, o.TileHeight, "The Armory");
            foreach (var (tab, id) in wanted)
                files.Try($"the Armory, {tab}, {id}", () =>
                {
                    armory.Select(tab, id);
                    var shot = armory.Shoot();
                    sheet.Add(KageGalleryFiles.Smaller(shot, o.Smaller), $"{tab}: {id}");
                    files.Save(shot, "armory", $"{tab.ToString().ToLowerInvariant()}-{id}.png");
                });
            files.Save(sheet, "armory", "armory.png");
        }

        static void Phases(KageGalleryOptions o, KageGalleryFiles files, string[] weapons)
        {
            using var sheet = new ActTwoGallerySheet(3, o.TileWidth, o.TileHeight, "The two phases");
            void Add(KageGalleryArmory from, string name, string caption)
            {
                var shot = from.Shoot();
                sheet.Add(KageGalleryFiles.Smaller(shot, o.Smaller), caption);
                files.Save(shot, "armory", name + ".png");
            }
            files.Try("the Armory before the merchant", () =>
            {
                using var early = new KageGalleryArmory(o.width, o.height);
                early.Open(WeaponPhase.First, null);
                Add(early, "phase-first", "first phase");
                early.Open(WeaponPhase.Second, null);
                Add(early, "phase-second-closed", "second phase, not open yet");
            });
            var met = GameRules.DefaultSave(false);
            foreach (var stage in GameRules.Stages)
            {
                met.cleared[stage.Id] = true;
                if (stage.Id == GameRules.PreludeStageId) break;
            }
            met.coins = 2600;
            using var late = new KageGalleryArmory(o.width, o.height, met);
            foreach (string id in weapons)
                files.Try($"the Armory's second phase, {id}", () => { late.Open(WeaponPhase.Second, id); Add(late, "phase-second-" + id, "second phase: " + id); });
            late._flow.Back();
            if (!late._flow.OpenCatalogue(WeaponPhase.Second, "The Merchant's Catalogue", () => { })) throw new InvalidOperationException("the catalogue did not open");
            foreach (string id in weapons)
                files.Try($"the catalogue, {id}", () => { late.Open(WeaponPhase.Second, id); Add(late, "catalogue-" + id, "catalogue: " + id); });
            files.Save(sheet, "armory", "phases.png");
        }

        /// <summary>The Weapons tab at a phase, with this weapon selected if one is named.</summary>
        void Open(WeaponPhase phase, string id)
        {
            var armory = _flow.Armory;
            if (armory.Tab != ArmoryTab.Weapons) armory.SelectTab(ArmoryTab.Weapons);
            armory.SelectPhase(phase);
            if (armory.Phase != phase) throw new InvalidOperationException("the phase did not open");
            if (id == null) { Redraw("phase"); return; }
            Select(ArmoryTab.Weapons, id);
        }

        KageGalleryArmory(int width, int height, SaveData save = null)
        {
            _root = new GameObject("Gallery Armory");
            _target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            UiClock.Skip = true;            // no entrances: every screen as it stands
            Vfx before = Vfx.I;
            try
            {
                _world = ArmoryWorld.Create(_root.transform);
                foreach (var vfx in _world.GetComponentsInChildren<Vfx>()) Call(vfx, "Awake");
                _cam = Camera.main;
                _cam.targetTexture = _target;
                _cam.aspect = width / (float)height;
                // GameFlow is only there for the screen to ask it things. Its own start would open the player's save.
                var flow = _root.AddComponent<GameFlow>();
                _flow = new FlowController(save ?? GameRules.DefaultSave(false), _ => { });
                typeof(GameFlow).GetProperty("Controller", Any).SetValue(flow, _flow);
                typeof(GameFlow).GetProperty("ArmoryWorld", Any).SetValue(flow, _world);

                // In play this canvas is an overlay, which no camera draws: here the studio's camera draws it after everything in the studio.
                var canvas = new GameObject("FlowCanvas", typeof(RectTransform)).AddComponent<Canvas>();
                canvas.transform.SetParent(_root.transform, false);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 32000;
                float scale = Mathf.Min(width / 1600f, height / 900f);
                canvas.scaleFactor = scale;
                var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
                stage.SetParent(canvas.transform, false);
                stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
                stage.sizeDelta = new Vector2(1600f, 900f);
                typeof(GameFlow).GetProperty("Stage", Any).SetValue(flow, stage);
                // the scaler goes by the size of the player's window, which there is none of
                foreach (var scaler in _world.GetComponentsInChildren<CanvasScaler>(true))
                {
                    var back = scaler.GetComponent<Canvas>();
                    Object.DestroyImmediate(scaler);
                    back.scaleFactor = scale;
                }
                Canvas.ForceUpdateCanvases();
                _screen = new ArmoryScreen(flow, stage);
                if (!_flow.OpenArmory()) throw new InvalidOperationException("the Armory did not open");
                _screen.Show();
            }
            catch { Dispose(); throw; }
            finally { Vfx.I = before; }
        }

        /// <summary>Opens the tab with this item selected, and gives cloth and hair a second to hang as they do.</summary>
        void Select(ArmoryTab tab, string id)
        {
            var armory = _flow.Armory;
            if (armory.Tab != tab) armory.SelectTab(tab);
            armory.Select(id);
            if (armory.SelectedId != id) throw new InvalidOperationException("the tab doesn't list it");
            Redraw("tile:" + id);
            if (_world.Fighters.Count == 0) throw new InvalidOperationException("nobody stands in the studio");
        }

        void Redraw(string focus)
        {
            // what the last build left behind, which the screen would have destroyed later: nothing is destroyed later in edit mode
            foreach (var parent in new Transform[] { _screen.Root, _world.BackRoot })
                for (int i = parent.childCount - 1; i >= 0; i--) Object.DestroyImmediate(parent.GetChild(i).gameObject);
            _screen.Rebuild(focus);
            // the screen itself stands him in the studio in play only
            if (_world.BackRoot != null) Call(_screen, "Fighters", _world, _flow.Armory.View, _flow.Save);
            for (int i = 0; i < 70; i++) Step();
        }

        // A frame of the studio: Kage breathes and hangs in his gear, and the camera stands where the screen has asked it to.
        void Step()
        {
            _time += Dt;
            foreach (var f in _world.Fighters)
            {
                f.PoseOutput(0f, Dt, _time);
                Call(f, "DrawSprites", Dt, Dt);
                KageGalleryStage.Burn(f, Dt);
            }
            foreach (var part in _world.GetComponentsInChildren<MonoBehaviour>())
                if (part != null && Ticker(part.GetType()) is { } tick) tick.Invoke(part, new object[] { Dt });
            Call(_world, "LateUpdate");
        }

        // What moves by itself in play has a Tick with the time in it. The fighters, their rigs and the effects are moved above or stand still here.
        MethodInfo Ticker(Type type)
        {
            if (_tickers.TryGetValue(type, out var tick)) return tick;
            bool moves = type.Assembly == typeof(Vfx).Assembly && type != typeof(Fighter) && type != typeof(FighterRig) && type != typeof(FightLoop) && type != typeof(Vfx) &&
                         (type.GetMethod("Update", Any, null, Type.EmptyTypes, null) ?? type.GetMethod("LateUpdate", Any, null, Type.EmptyTypes, null)) != null;
            return _tickers[type] = moves ? type.GetMethod("Tick", Any, null, new[] { typeof(float) }, null) : null;
        }

        Texture2D Shoot()
        {
            // the studio's camera leaves out the UI's layer
            foreach (var t in _screen.Root.root.GetComponentsInChildren<Canvas>(true).SelectMany(c => c.GetComponentsInChildren<Transform>(true))) t.gameObject.layer = 0;
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            var before = RenderTexture.active;
            RenderTexture.active = _target;
            var shot = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0, false);
            shot.Apply(false);
            RenderTexture.active = before;
            return shot;
        }

        static void Call(object of, string name, params object[] args)
        {
            var method = of.GetType().GetMethods(Any).FirstOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length) ?? throw new MissingMethodException(of.GetType().Name, name);
            method.Invoke(of, args);
        }

        public void Dispose()
        {
            UiClock.Reset();
            if (_cam != null) _cam.targetTexture = null;
            // it lets go of its sheets when it goes, which Unity does not ask of it in edit mode
            if (_world != null) try { Call(_world, "OnDestroy"); } catch (Exception e) { Debug.LogWarning($"{KageGallery.Tag}the studio's end: {e.InnerException ?? e}"); }
            if (_cam != null) Object.DestroyImmediate(_cam.gameObject);
            if (_root != null) Object.DestroyImmediate(_root);
            if (_target != null) { _target.Release(); Object.DestroyImmediate(_target); }
        }
    }
}
