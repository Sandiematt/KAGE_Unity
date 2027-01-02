using System;
using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The game's one load, run behind the opening splash (<see cref="GameFlow"/>, <see cref="SplashPanel.BeginLoad"/>): every font, picture,
    /// sound and voice is read, and every look of Kage, every foe, every stage's world and the menus are built once, shown for a frame under
    /// the splash, and put away. The first build of each is the slow one (its outlines are triangulated, its textures go to the graphics
    /// card, its shaders compile); what it leaves in the caches makes the next one quick enough to happen under the ink wipe, so no
    /// later screen needs a loading screen. Kage's sheets are too large to stay: the Armory's one set is read here so that his armour and hair
    /// are drawn on him once, and is let go again. The Armory reads it anew in the background (<see cref="StudioSprites"/>).
    /// On a phone or in a browser (<see cref="PlatformQuality.PreloadWorlds"/> off) it reads the pictures, the sounds and the shaders and builds the menus:
    /// the looks, fighters and stages would hold the splash for longer than they save, and their caches take memory the game has better use for there.
    /// </summary>
    public static class GamePreload
    {
        /// <summary>One piece of the load: what it does, and what puts it away once it has been drawn (null: nothing to put away).</summary>
        public readonly struct Step
        {
            public readonly string Name;
            /// <summary>How long it takes next to the others (about milliseconds in the Editor, 2026-12-16): its share of the bar.</summary>
            public readonly float Weight;
            public readonly Func<Action> Run;
            public Step(string name, float weight, Func<Action> run) { Name = name; Weight = weight; Run = run; }
        }

        /// <summary>The sounds and effects the load read, held for the run: Unity unloads an asset nothing refers to when a scene changes.</summary>
        static readonly List<UnityEngine.Object> Held = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Held.Clear();

        /// <summary>
        /// The sprite sets every session needs right from startup: Kage's equipped weapon, his plain katana set (lender for
        /// non-katana weapons and bare hands), and his bare set (used by Armory armor/headwear previews, fists and sword breaks).
        /// Everywhere, a phone and a browser included: the two of his own ship with the game (the KageCore group), and his weapon's is the one download the
        /// splash waits for. Every other set comes when it is needed.
        /// </summary>
        public static List<string> StartupSets(SaveData save)
        {
            var list = new List<string>(3);
            void Add(string id) { if (!string.IsNullOrEmpty(id) && !list.Contains(id)) list.Add(id); }
            string equipped = save == null ? null : GameRules.HeldWeapon(save);
            Add(equipped == null ? KageCharacter.Id : (SpriteRoster.KageSet(equipped) ?? KageCharacter.Id));
            Add(KageCharacter.Id);
            Add(SpriteRoster.KageBare);
            return list;
        }

        /// <summary>
        /// What the splash reads on top of <see cref="StartupSets"/> on a desktop: Raikon's set, once the way to him is open. It is the largest of all, and his fight opened with a second and a half
        /// of reading (the owner, 2026-12-29). It stays in the session's cache like any other. A phone and a browser have no room to keep it, and read it behind the loading bar.
        /// </summary>
        public static List<string> AheadSets(SaveData save)
        {
            var list = new List<string>();
            if (PlatformQuality.Constrained || save == null) return list;
            foreach (var stage in GameRules.Stages)
                if (stage.Enemy == Raikon.Id && !stage.ComingSoon && GameRules.IsStageUnlocked(save, stage.Id)) { list.Add(Raikon.Id); break; }
            return list;
        }

        /// <summary>
        /// Everything to load, in order, for the player with <paramref name="save"/>. What is built goes under <paramref name="parent"/>;
        /// <paramref name="panels"/> are the flow's screens and overlays that can be drawn from the title.
        /// When <paramref name="sessionSprites"/> is supplied, Kage's bare set is read into and kept resident in that session cache
        /// instead of being unloaded at the end of the splash.
        /// </summary>
        public static List<Step> Plan(Transform parent, SaveData save, IEnumerable<FlowPanel> panels = null) =>
            Plan(parent, save, panels, sessionSprites: null);

        public static List<Step> Plan(Transform parent, SaveData save, IEnumerable<FlowPanel> panels, StageSprites sessionSprites)
        {
            var steps = new List<Step>
            {
                new("pictures", 400f, () => { Ui.LoadAll(); return null; }),
                new("sounds", 250f, () => { Hold(Resources.LoadAll<AudioClip>("Audio/SFX")); return null; }),
                new("voices", 170f, () => { Hold(Resources.LoadAll<AudioClip>("Audio/Voice")); return null; }),
                new("effects", 60f, () => { AkariAttackEffects.Load(); KageInk.Load(); WeaponAccents.Load(); _ = KageDresser.Ready; return Shaders(parent); }),
            };
            if (PlatformQuality.PreloadWorlds) AddWorlds(steps, parent, save, sessionSprites);
            if (panels != null)
                foreach (var p in panels)
                    steps.Add(new Step(p.Root.name, 40f, () => { p.Show(); return p.Hide; }));
            return steps;
        }

        /// <summary>Every look of Kage, every fighter and every stage, each built once.</summary>
        static void AddWorlds(List<Step> steps, Transform parent, SaveData save, StageSprites sessionSprites)
        {
            // what Kage can wear and carry, so the loadout and the Armory put it on at once; a few to a step, since each step waits for a frame
            var looks = new List<(ArmoryTab tab, string id)>();
            foreach (var a in JsTables.Armors) looks.Add((ArmoryTab.Armor, a.Id));
            foreach (string id in Hairstyles.Ids) looks.Add((ArmoryTab.Hairstyles, id));
            foreach (var w in JsTables.AllWeapons)
                if (WeaponFamilies.FamilyIdOf(w.Id) != null) looks.Add((ArmoryTab.Weapons, w.Id));
            StageSprites studio = null;
            StageSprites armoryBank = sessionSprites;
            steps.Add(new Step("armory", 250f, () =>
            {
                if (armoryBank == null) studio = armoryBank = new StageSprites();
                armoryBank.EnsureLoaded(SpriteRoster.KageBare);
                return null;
            }));
            for (int i = 0; i < looks.Count; i += LooksPerStep)
            {
                var some = looks.GetRange(i, Mathf.Min(LooksPerStep, looks.Count - i));
                steps.Add(new Step(string.Join(" ", some.ConvertAll(l => l.id)), 120f, () =>
                {
                    // his gear as the galleries draw it; what has no gear file, and every weapon, on the rig the fights hide under his sprites
                    var worn = some.FindAll(l => HasGear(l.tab, l.id));
                    var rest = some.FindAll(l => !worn.Contains(l));
                    return Stand(parent, rest.ConvertAll(l => KageCharacter.Def(ArmoryView.PreviewSave(save, l.tab, l.id))),
                        worn.ConvertAll(l => ArmoryWorld.Unarmed(ArmoryView.PreviewSave(save, l.tab, l.id))), armoryBank);
                }));
            }
            // after the last of them is put away (only unload when no session cache keeps kage_bare resident)
            steps.Add(new Step("armory-away", 5f, () => { studio?.Clear(); return null; }));
            // Warm the rigs for every wave. Only the chosen stage should bring in sheets.
            foreach (string id in CharacterCatalog.Ids)
            {
                var def = CharacterCatalog.Get(id);
                if ((def.flags & CharacterFlags.NonFighter) == 0 && def.echoOf == null) steps.Add(new Step(id, 60f, () => Stand(parent, new List<CharacterDef> { def })));
            }
            foreach (var st in GameRules.Stages)
            {
                if (st.ComingSoon) continue;
                string id = st.Id;
                steps.Add(new Step(id, 80f, () => World(parent, id, save)));
            }
        }

        const int LooksPerStep = 8;

        /// <summary>An armour, a hairstyle or a helmet that is made for his sprites (Resources/Kage/Gear, docs/adr/0016). The trophy armours are not.</summary>
        static bool HasGear(ArmoryTab tab, string id) =>
            tab != ArmoryTab.Weapons && Resources.Load<TextAsset>((tab == ArmoryTab.Armor ? GearModel.ArmorFolder : GearModel.HeadFolder) + id) != null;

        /// <summary>
        /// Runs the steps, one per <c>MoveNext</c>; <c>Current</c> is the share of the load done. What a step built stays until the next
        /// <c>MoveNext</c>, so a caller that waits a frame in between has it drawn once. A step that throws is logged and the load goes on:
        /// the game can still build that piece when it is needed.
        /// </summary>
        public static IEnumerator<float> Run(IReadOnlyList<Step> steps)
        {
            float total = 0f, done = 0f;
            foreach (var s in steps) total += s.Weight;
            foreach (var s in steps)
            {
                Action putAway = null;
                try { putAway = s.Run(); }
                catch (Exception e) { Debug.LogException(new InvalidOperationException("preload: " + s.Name, e)); }
                done += s.Weight;
                yield return done / total;
                try { putAway?.Invoke(); }
                catch (Exception e) { Debug.LogException(new InvalidOperationException("preload: " + s.Name, e)); }
            }
        }

        static void Hold(UnityEngine.Object[] assets) => Held.AddRange(assets);

        static Action PutAway(GameObject go) => () => { if (go != null) UnityEngine.Object.DestroyImmediate(go); };

        static GameObject Holder(Transform parent)
        {
            var go = new GameObject("Preload");
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Fighters built as a fight builds them: <paramref name="defs"/> on their part sets, <paramref name="drawn"/> from <paramref name="sprites"/>.</summary>
        static Action Stand(Transform parent, List<CharacterDef> defs, List<CharacterDef> drawn = null, StageSprites sprites = null)
        {
            var go = Holder(parent);
            try
            {
                var vfx = new GameObject("VFX");
                vfx.transform.SetParent(go.transform, false);
                vfx.AddComponent<Vfx>();
                var fight = new FightBuilder(go.transform, 1, manualClock: false);
                fight.Context.SpriteFighters = false;
                foreach (var def in defs) fight.Spawn(def, 1, new ScriptedInput());
                fight.Context.SpriteFighters = sprites != null;         // read as each one is spawned
                fight.Context.StageSprites = sprites;
                if (drawn != null) foreach (var def in drawn) fight.Spawn(def, 1, new ScriptedInput());
            }
            catch { UnityEngine.Object.DestroyImmediate(go); throw; }
            return PutAway(go);
        }

        /// <summary>A stage's world in its tableau, with the HUD it shows once the fight begins.</summary>
        static Action World(Transform parent, string stageId, SaveData save)
        {
            var w = StageWorld.Create(parent, stageId, save, sprites: null, spriteFighters: false);
            w.Hud.gameObject.SetActive(true);
            return PutAway(w.gameObject);
        }

        /// <summary>A square in each of the game's own shaders, so they compile here and not at the first blow that uses one.</summary>
        static Action Shaders(Transform parent)
        {
            var go = Holder(parent);
            var meshes = go.AddComponent<MeshOwner>();
            var mats = new List<Material>();
            foreach (var shader in Resources.LoadAll<Shader>("Kage"))
            {
                var quad = MeshKit.Quad(1f, 1f, Color.white);
                meshes.meshes.Add(quad);
                var mat = new Material(shader);
                mats.Add(mat);
                MeshKit.MakeRenderer(shader.name, go.transform, quad, mat, 0);
                Held.Add(shader);
            }
            return () =>
            {
                UnityEngine.Object.DestroyImmediate(go);
                foreach (var m in mats) UnityEngine.Object.DestroyImmediate(m);
            };
        }
    }
}
