using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Proof sheets of the sprite fighters (SAN-170): each one faces Kage on a road of the campaign and is drawn standing, walking, guarding,
    /// striking, struck, launched, lying, rising, knocked out and kneeling, at the fight camera's scale. A second sheet shows every blow on
    /// the frame its hit point is furthest out, with a red cross on the hit point. Written to <c>KAGE_REVIEW_DIR</c>, else the project's Logs/sprites.
    /// </summary>
    [Explicit("Renders the sprite fighters' proof sheets. Requires a graphics device.")]
    public class SpriteFighterReviewRender
    {
        const int W = 960, H = 540, Columns = 3;
        const float Apart = 2.2f;

        static IEnumerable<string> Characters() => Resources.LoadAll<SpriteFighterSet>("Sprites").Select(s => s.name);

        RenderTexture _rt;
        Camera _cam;
        CameraRig _rig;
        FightLoop _loop;
        Fighter _kage, _foe;
        float _x;

        [TestCaseSource(nameof(Characters))]
        public void Render(string id)
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Logs", "sprites");
            Directory.CreateDirectory(dir);
            var mode = Physics2D.simulationMode;
            var active = RenderTexture.active;
            var root = new GameObject("Sprite review");
            var world = new GameObject("Stage").transform;
            var shots = new List<Texture2D>();
            var blows = new List<Texture2D>();
            _rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            try
            {
                _rig = root.AddComponent<CameraRig>();
                _cam = _rig.cam = root.AddComponent<Camera>();
                _cam.orthographic = true;
                _cam.targetTexture = _rt;
                _cam.aspect = W / (float)H;
                var fight = new FightBuilder(world, 170, manualClock: true);
                fight.Context.SpriteFighters = fight.Context.SimulateVisuals = true;
                var road = StretchData.FromStage("act1.stretch4");
                StretchRoad.Build(world, road, fight.Context.Bounds, _rig);
                _x = (float)road.Encounters[0].X;
                fight.Context.Bounds.Set(_x - 7f, _x + 7f);
                _kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                _foe = fight.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                fight.Build().Begin();
                _loop = fight.Loop;

                Place(); Step(20); shots.Add(Shot(dir, id, "1-idle"));
                Place(); _foe.input = new ScriptedInput().Add(60, fwd: 1); Step(24); shots.Add(Shot(dir, id, "2-walk"));
                Place(); _foe.input = new ScriptedInput().Add(60, buttons: "G"); Step(40); shots.Add(Shot(dir, id, "3-guard"));
                var ability = AbilityCatalog.Get(_foe.Character.abilities[0]).move;
                Place(1.7f); _foe.StartMove(ability); Step(ability.hits[0].from - 8); shots.Add(Shot(dir, id, "4-windup"));
                Step(8); shots.Add(Shot(dir, id, "5-strike"));
                Place(); Hit(new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 24, kb = new Vector2(1.5f, 0f), heavy = true }); Step(6); shots.Add(Shot(dir, id, "6-hit"));
                Hit(new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true });
                Step(3); Until(() => _foe.rb.linearVelocity.y <= 0f); Debug.Log($"[Launch] {_foe.state}, feet {_foe.Pos.y:F2} m up"); shots.Add(Shot(dir, id, "7-launched"));
                Until(() => _foe.state == FState.Down); Step(25); shots.Add(Shot(dir, id, "8-down"));
                Until(() => _foe.move == _foe.moves.getUp); Step(_foe.moves.getUp.total / 2); shots.Add(Shot(dir, id, "9-getup"));
                Place(); _foe.health = 1f; Hit(new HitWindow { dmg = 9, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true });
                for (int i = 0; i < 200 && _foe.Sprites.Exposure < 10.5f; i++) _loop.StepHeadless();
                shots.Add(Shot(dir, id, "10-ko-falling"));
                Step(200); Debug.Log($"[Knock-out] lies {_foe.Sprites.X - _x - Apart / 2:F2} m from where he stood"); shots.Add(Shot(dir, id, "11-ko"));
                _foe.StoryKneel(_kage, true); Step(1); shots.Add(Shot(dir, id, "12-kneel"));
                // an afterimage as Vfx.Ghost paints it, a hit's flash half gone, and a body half dissolved
                Place(); Step(10);
                var ghost = _foe.rig.Snapshot(Color.white, _foe.rig.baseOrder - 40, silhouette: true);
                ghost.transform.position += Vector3.right * .5f;
                foreach (var r in ghost.GetComponentsInChildren<MeshRenderer>())
                {
                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block);
                    block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, .55f));
                    block.SetColor(MeshKit.PropFlashColor, _foe.fxMain);
                    block.SetFloat(MeshKit.PropFlash, 1f);
                    r.SetPropertyBlock(block);
                }
                shots.Add(Shot(dir, id, "13-afterimage"));
                Object.DestroyImmediate(ghost);
                _foe.rig.Flash(Color.white, .95f, 14f); Step(1); shots.Add(Shot(dir, id, "14-flash"));
                Step(30); _foe.rig.SetAlpha(.4f); Step(1); shots.Add(Shot(dir, id, "15-fading"));
                _foe.rig.SetAlpha(1f);
                Sheet(shots, Path.Combine(dir, id + "-states.png"));

                var moves = _foe.moves.All.ToList();
                foreach (string a in _foe.Character.abilities) moves.Add(AbilityCatalog.Get(a).move);
                var cross = new GameObject("Hit point").transform;
                cross.SetParent(world, false);
                MeshKit.MakeRenderer("A", cross, MeshKit.PolyShared(Bar(.12f, .015f), Color.red, "A"), MeshKit.Alpha, 9000);
                MeshKit.MakeRenderer("B", cross, MeshKit.PolyShared(Bar(.015f, .12f), Color.red, "B"), MeshKit.Alpha, 9000);
                foreach (var move in moves.Where(m => m != null && m.hits.Count > 0).Distinct())
                {
                    Place(3f);
                    if (move.airborne) _foe.rb.position = _foe.transform.position = new Vector2(_foe.Pos.x, 2.6f);
                    _foe.StartMove(move);
                    // the frame on which the skeleton's weapon is furthest out
                    float far = float.MinValue;
                    Texture2D best = null;
                    for (int i = 0; i < move.total; i++)
                    {
                        _loop.StepHeadless();
                        if (_foe.move != move) break;
                        var w = move.hits[0];
                        if (_foe.moveFrame < w.from || _foe.moveFrame > w.to) continue;
                        Vector2 tip = w.points[0] switch
                        {
                            HitPoint.Blade => _foe.rig.World(B.Sword, _foe.BladeTipLocal),
                            HitPoint.Hilt => _foe.rig.World(B.HandF, _foe.def.hiltLocal),
                            _ => _foe.rig.World(B.FootN, _foe.def.footTipLocal),
                        };
                        if ((tip.x - _foe.Pos.x) * _foe.facing <= far) continue;
                        far = (tip.x - _foe.Pos.x) * _foe.facing;
                        cross.position = tip;
                        if (best != null) Object.DestroyImmediate(best);
                        best = Shot(null, id, move.id);
                    }
                    if (best != null) { blows.Add(best); Debug.Log($"[Blow sheet] {blows.Count}: {move.id}"); }
                }
                Sheet(blows, Path.Combine(dir, id + "-blows.png"));
            }
            finally
            {
                foreach (var t in shots.Concat(blows)) Object.DestroyImmediate(t);
                Object.DestroyImmediate(world.gameObject);
                Object.DestroyImmediate(root);
                RenderTexture.active = active;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        static Vector2[] Bar(float x, float y) => new[] { new Vector2(-x, -y), new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, y) };

        void Place(float apart = Apart)
        {
            _kage.ResetForRound(_x - apart / 2, 1f);
            _foe.ResetForRound(_x + apart / 2, -1f);
            _kage.input = new ScriptedInput();
            _foe.input = new ScriptedInput();
            _kage.BeginFight();
            _foe.BeginFight();
        }

        void Hit(HitWindow w) => _foe.ReceiveHit(new HitInfo { attacker = _kage, w = w, dmg = w.dmg, kb = w.kb, contact = _foe.Pos + Vector2.up, moveId = "test", window = -1 });

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        void Until(System.Func<bool> done) { for (int i = 0; i < 400 && !done(); i++) _loop.StepHeadless(); }

        Texture2D Shot(string dir, string id, string name)
        {
            _rig.useOverride = true;
            _rig.overrideSize = 1.9f;
            _rig.overrideCenter = new Vector2(name.StartsWith("11") ? _foe.Sprites.X : _x, 1.35f);
            _rig.Snap();
            _cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply();
            if (dir != null) File.WriteAllBytes(Path.Combine(dir, $"{id}-{name}.png"), shot.EncodeToPNG());
            return shot;
        }

        static void Sheet(List<Texture2D> shots, string path)
        {
            int rows = (shots.Count + Columns - 1) / Columns;
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < shots.Count; i++) sheet.SetPixels(i % Columns * W, (rows - 1 - i / Columns) * H, W, H, shots[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
