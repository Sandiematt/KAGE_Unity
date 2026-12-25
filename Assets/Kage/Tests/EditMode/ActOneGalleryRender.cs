using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The gallery of Act I's sprite fighters (SAN-196): one picture with a panel for each of them, in the order they come up, standing beside Kage in
    /// the stage where he first meets them, all at one scale. It also writes the index of every proof sheet beside it (README.md). Run it again
    /// whenever a character changed: <c>python Tools/kage_test.py . ActOneGalleryRender gallery</c>. Written to <c>KAGE_REVIEW_DIR</c>, else
    /// Screenshots/review/act1-sprites.
    /// </summary>
    [Explicit("Renders the gallery. Requires a graphics device.")]
    public class ActOneGalleryRender
    {
        const int W = 640, H = 480, Columns = 4;
        const float Apart = 1.9f, Size = 1.62f, Middle = 1.3f;

        GameObject _root;
        RenderTexture _rt, _active;
        SimulationMode2D _mode;

        [SetUp] public void SetUp() { _mode = Physics2D.simulationMode; _active = RenderTexture.active; }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            RenderTexture.active = _active;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Screenshots", "review", "act1-sprites");
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>Act II's own sprite fighters have a gallery to themselves (ActTwoGalleryRender).</summary>
        static readonly string[] ActTwos = { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id, HollowWard.Id, HollowMimic.Id };

        /// <summary>Every character with sprites but Act II's own, and the stage where he first appears.</summary>
        static List<(string id, string stage)> Cast()
        {
            var cast = new List<(string id, string stage)>();
            void Add(string id, string stage)
            {
                if (id != KageCharacter.Id && !ActTwos.Contains(id) && SpriteRoster.Get(id) != null && cast.All(c => c.id != id)) cast.Add((id, stage));
            }
            foreach (var stage in GameRules.Stages)
            {
                var road = StretchData.FromStage(stage.Id);
                if (road == null) Add(stage.Enemy, stage.Id);
                else foreach (var e in road.Encounters) foreach (var wave in e.Waves) foreach (string id in wave) Add(id, stage.Id);
            }
            return cast;
        }

        static string Title(string id, string name) => id == HollowTutorial.Id ? name + " (tutorial)" : name;

        [Test]
        public void Gallery()
        {
            var cast = Cast();
            var drawn = Resources.LoadAll<SpriteFighterSet>(SpriteRoster.Folder.TrimEnd('/')).Select(s => s.name);
            CollectionAssert.IsSubsetOf(drawn.Where(id => !SpriteRoster.IsKages(id)).Except(ActTwos), cast.Select(c => c.id), "a sprite set nobody meets in the campaign");
            var bare = CharacterCatalog.Get(KageCharacter.Id);
            bare.weaponId = bare.family = WeaponFamilies.Fists;
            bare.displayName = "Kage, bare hands";
            var panels = new List<Texture2D> { Panel(bare, GameRules.Stages[0].Id) };
            panels.AddRange(cast.Select(c => Panel(CharacterCatalog.Get(c.id), c.stage)));

            int rows = (panels.Count + Columns - 1) / Columns;
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            sheet.SetPixels32(new Color32[Columns * W * rows * H]);
            for (int i = 0; i < panels.Count; i++) sheet.SetPixels32(i % Columns * W, (rows - 1 - i / Columns) * H, W, H, panels[i].GetPixels32());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir(), "Act1-gallery.png"), sheet.EncodeToPNG());
            foreach (var t in panels) Object.DestroyImmediate(t);
            Object.DestroyImmediate(sheet);
            Index(cast);
        }

        Texture2D Panel(CharacterDef foe, string stage)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Gallery");
            var world = new GameObject("Stage").transform;
            world.SetParent(_root.transform, false);
            _rt ??= new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var eye = new GameObject("Eye");
            eye.transform.SetParent(_root.transform, false);
            var rig = eye.AddComponent<CameraRig>();
            var cam = rig.cam = eye.AddComponent<Camera>();
            cam.orthographic = true;
            cam.targetTexture = _rt;
            cam.aspect = W / (float)H;
            var fight = new FightBuilder(world, 196, manualClock: true);
            fight.Context.SpriteFighters = fight.Context.SimulateVisuals = true;
            float x = 0f;
            var road = StretchData.FromStage(stage);
            if (road == null) Assert.IsTrue(BossArena.TryBuild(world, rig, foe.id), foe.id);
            else
            {
                StretchRoad.Build(world, road, fight.Context.Bounds, rig);
                x = (float)road.Encounters[0].X;
                fight.Context.Bounds.Set(x - 7f, x + 7f);
            }
            var kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var other = fight.Spawn(foe, 1, new ScriptedInput());
            fight.Build().Begin();
            kage.ResetForRound(x - Apart / 2f, 1f);
            other.ResetForRound(x + Apart / 2f, -1f);
            kage.BeginFight();
            other.BeginFight();
            for (int i = 0; i < 20; i++) fight.Loop.StepHeadless();
            Assert.IsNotNull(kage.Sprites, "Kage is drawn from sprites");
            Assert.IsNotNull(other.Sprites, foe.id + " is drawn from sprites");

            var name = new GameObject("Name").AddComponent<TextMesh>();
            name.transform.SetParent(_root.transform, false);
            name.transform.position = new Vector3(x, Middle + Size - .06f, 0f);
            name.text = Title(foe.id, foe.displayName);
            name.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            name.fontSize = 60;
            name.characterSize = .028f;
            name.anchor = TextAnchor.UpperCenter;
            var letters = name.GetComponent<MeshRenderer>();
            letters.sharedMaterial = name.font.material;
            letters.sortingOrder = 9001;
            MeshKit.MakeRenderer("Band", _root.transform, MeshKit.PolyShared(new[]
            {
                new Vector2(x - 4f, Middle + Size - .27f), new Vector2(x + 4f, Middle + Size - .27f), new Vector2(x + 4f, Middle + Size), new Vector2(x - 4f, Middle + Size),
            }, new Color(0f, 0f, 0f, .6f), "Band"), MeshKit.Alpha, 9000);

            rig.useOverride = true;
            rig.overrideSize = Size;
            rig.overrideCenter = new Vector2(x, Middle);
            rig.Snap();
            cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply();
            Debug.Log($"[Gallery] {foe.id} in {stage}, {other.Sprites.Clip.id}");
            return shot;
        }

        /// <summary>The index: one row a character, with whatever pictures of his there are. Files are named after his character file, the catalog id in capitals.</summary>
        static void Index(List<(string id, string stage)> cast)
        {
            string dir = Dir();
            var files = Directory.GetFiles(dir, "*.png").Select(Path.GetFileName).OrderBy(f => f, System.StringComparer.Ordinal).ToList();
            var used = new HashSet<string> { "Act1-gallery.png" };
            string Link(string file, string text)
            {
                if (!files.Contains(file)) return "none yet";
                used.Add(file);
                return $"[{text}]({file})";
            }
            string Row(string name, string who, string where) =>
                $"| {name} | {where} | {Link(who + ".png", "every clip")} | {Link(who + "-blows.png", "blows")} | {Link(who + "-beside-Kage.png", "beside Kage")} |";

            var s = new StringBuilder();
            s.Append("# Act I sprite fighters: the pictures\n\n");
            s.Append("Written by `ActOneGalleryRender`. Make the gallery and this page again after a change, from the project folder:\n\n");
            s.Append("```\npython Tools/kage_test.py . ActOneGalleryRender gallery\n```\n\n");
            s.Append("![Everyone beside Kage, at one scale](Act1-gallery.png)\n\n");
            s.Append("**Every clip** is the proof sheet: each drawing of each animation. **Blows** shows each attack at its furthest, with a red cross where the hit lands. **Beside Kage** shows the character on a stage in several states. What to look at in play is in [the playtest guide](../../../docs/act1-playtest-guide.md).\n\n");
            s.Append("| Character | First met in | Proof sheet | Blows | On a stage |\n| --- | --- | --- | --- | --- |\n");
            foreach (var (id, stage) in cast)
            {
                if (id == HollowTutorial.Id) { s.Append($"| {Title(id, CharacterCatalog.Get(id).displayName)} | {GameRules.Stage(stage).Name} | drawn as the Hollow Shade | | |\n"); continue; }
                s.Append(Row(CharacterCatalog.Get(id).displayName, string.Concat(id.Split('_').Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1))), GameRules.Stage(stage).Name)).Append('\n');
            }
            var rest = files.Where(f => !used.Contains(f)).ToList();
            var kage = rest.Where(f => f.StartsWith("Kage")).ToList();
            s.Append("\n## Kage\n\nHis 28 approved clips are the Prototype's, unchanged. These show what was added.\n\n");
            foreach (string f in kage) s.Append($"- [{Path.GetFileNameWithoutExtension(f).Replace('-', ' ')}]({f})\n");
            s.Append("\n## Other pictures\n\n");
            foreach (string f in rest.Except(kage)) s.Append($"- [{Path.GetFileNameWithoutExtension(f).Replace('-', ' ')}]({f})\n");
            File.WriteAllText(Path.Combine(dir, "README.md"), s.ToString());
        }
    }
}
