using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    // Capture after the gameplay camera, cloth, and interpolated combat poses have updated.
    [DefaultExecutionOrder(10000)]
    public sealed class RaikonGameplayReview : MonoBehaviour
    {
        public System.Action record;
        void LateUpdate() => record?.Invoke();
    }

    public class RaikonGameplayTests
    {
        static IEnumerable<MoveDef> Kit(CharacterDef def)
        {
            // Include the chained, counter and phase-only moves absent from the ability slots.
            var extra = typeof(RaikonAscendant).GetFields()
                .Where(f => f.IsStatic && f.FieldType == typeof(MoveDef))
                .Select(f => (MoveDef)f.GetValue(null));
            var moves = new MoveSets().Get(WeaponFamilies.Tachi).All
                .Concat(def.abilities.Select(id => AbilityCatalog.Get(id)?.move))
                .Concat(extra).Append(RaikonAbilities.RedlineForPhase(2))
                .Append(RaikonAbilities.SecondWaveSwing(.25f)).Where(m => m != null).ToList();
            return moves.Concat(moves.Select(m => m.counterAnswer)).Concat(moves.Select(m => m.onContact))
                .Where(m => m != null).GroupBy(m => m.id).Select(g => g.First());
        }

        static int Phase(MoveDef m)
        {
            bool Matches(string id) => AbilityCatalog.Get(id)?.move == m;
            if (m == RaikonAscendant.FinalOverload) return 3;
            if (RaikonAscendant.Phase3Adds.Any(Matches) || m == RaikonAscendant.Ascension ||
                m == RaikonAscendant.BlinkFlurry2 || m == RaikonAscendant.BlinkFlurry3) return 2;
            if (RaikonAscendant.Phase2Adds.Any(Matches) || m == RaikonAscendant.StormKindling ||
                m.id.EndsWith(".storm", System.StringComparison.Ordinal) || m == RaikonAscendant.ArcAnchorRecall) return 1;
            return 0;
        }

        [UnityTest, Timeout(900000), Explicit("Render every Raikon attack on the Gate Bridge using a graphics-enabled PlayMode run.")]
        public IEnumerator Capture()
        {
            const int w = 1280, h = 720;
            string dir = Path.Combine(Application.dataPath, "../Logs/raikon-gameplay");
            Directory.CreateDirectory(dir);
            var previous = RenderTexture.active;
            var rt = new RenderTexture(w,h,24) { antiAliasing = 2 };
            var shot = new Texture2D(w,h,TextureFormat.RGB24,false);
            var world = new GameObject("Gate Bridge");
            float step = Time.captureDeltaTime, scale = Time.timeScale;
            var def = CharacterCatalog.Get(Raikon.Id);
            var kit = Kit(def).ToArray();
            File.WriteAllLines(Path.Combine(dir,"kit.txt"),kit.Select(m => m.id + " " + m.total));
            using var log = new StreamWriter(Path.Combine(dir,"frames.csv")) { AutoFlush = true };
            using var data = new BinaryWriter(File.Open(Path.Combine(dir,"parts.bin"),FileMode.Create,FileAccess.Write,FileShare.Read));
            int index = 0;
            try
            {
                Time.captureDeltaTime = 1f/60;
                rt.Create();
                var rig = new GameObject("Gameplay camera").AddComponent<CameraRig>();
                rig.transform.SetParent(world.transform);
                var cam = rig.cam = rig.gameObject.AddComponent<Camera>();
                cam.orthographic = true;
                cam.enabled = false;
                cam.targetTexture = rt;
                cam.aspect = w/(float)h;
                var capture = world.AddComponent<RaikonGameplayReview>();
                world.AddComponent<Vfx>();
                Assert.IsTrue(BossArena.TryBuild(world.transform,rig,Raikon.Id));
                var played = new HashSet<MoveDef>();
                foreach (var m in kit.Concat(kit.Where(x => x.onContact != null || x.airborne)))
                {
                    var root = new GameObject(m.id);
                    root.transform.SetParent(world.transform);
                    var b = new FightBuilder(root.transform, 107, manualClock:false);
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id),0,new ScriptedInput().Add(2000));
                    var boss = b.Spawn(def,1,new ScriptedInput().Add(2000));
                    var ctx = b.Build();
                    ctx.Camera = rig;
                    ctx.Begin();
                    bool miss = !played.Add(m);
                    string label = miss ? m.id + ".miss" : m.id;
                    float gap = miss ? 5f : m.isThrow ? .85f :
                        m == RaikonAscendant.TsubaPress || m == RaikonAscendant.TsubaPressStorm ? 1.1f :
                        m.id.StartsWith("tachi.") ? 1.55f : 2.55f;
                    kage.ResetForRound(-gap/2,1);
                    boss.ResetForRound(gap/2,-1);
                    kage.BeginFight();
                    boss.BeginFight();
                    kage.health = kage.maxHealth = 100000f;
                    boss.meter = 100;
                    int phase = Phase(m);
                    if (phase != 0) boss.Phases.JumpTo(phase);
                    RaikonStorm.Enter(boss,phase);
                    rig.targets.Add(kage.rig.Bone(B.Hips));
                    rig.targets.Add(boss.rig.Bone(B.Hips));
                    rig.Snap();
                    for (int i=0;i<10;i++) { GameFeel.Tick(); yield return null; }
                    if (m.airborne)
                    {
                        boss.rb.position += Vector2.up * 1.25f;
                        boss.rb.linearVelocity = Vector2.up * (miss ? 10f : 3f);
                        yield return null;
                    }
                    Renderer[] parts = boss.Sprites != null ? new Renderer[] { boss.Sprites.Body } : boss.rig.Renderers.ToArray();
                    if (index == 0)
                    {
                        data.Write(parts.Length);
                        foreach (var r in parts) data.Write(r.name);
                    }
                    boss.StartMove(m);
                    capture.record = () =>
                    {
                        cam.Render();
                        RenderTexture.active = rt;
                        shot.ReadPixels(new Rect(0,0,w,h),0,0,false);
                        RenderTexture.active = previous;
                        File.WriteAllBytes(Path.Combine(dir,$"{index:D5}.jpg"),shot.EncodeToJPG(96));
                        Vector3 center = cam.WorldToViewportPoint(boss.rig.Bone(B.Hips).position);
                        var pose = boss.rig.current;
                        log.WriteLine(System.FormattableString.Invariant($"{index},{label},{ctx.Clock.Frame},{boss.move?.id},{boss.moveFrame},{boss.state},{center.x*w},{(1-center.y)*h},{pose.grip},{pose.gripSpacing},{boss.rig.SwordVisible},{boss.facing},{kage.state}"));
                        foreach (var r in parts)
                        {
                            var t = r.transform;
                            Vector2 o = cam.WorldToViewportPoint(t.position);
                            Vector2 x = (Vector2)cam.WorldToViewportPoint(t.TransformPoint(Vector3.right))-o;
                            Vector2 y = (Vector2)cam.WorldToViewportPoint(t.TransformPoint(Vector3.up))-o;
                            data.Write(r.enabled && r.gameObject.activeInHierarchy ? r.sortingOrder : int.MinValue);
                            data.Write(x.x*w); data.Write(y.x*w); data.Write(o.x*w);
                            data.Write(-x.y*h); data.Write(-y.y*h); data.Write((1-o.y)*h);
                        }
                        index++;
                    };
                    int recovery = 0;
                    for (int i=0;i<m.total*3+90 && recovery<7;i++)
                    {
                        GameFeel.Tick();
                        yield return null;
                        if (boss.state != FState.Attack) recovery++;
                    }
                    capture.record = null;
                    rig.targets.Clear();
                    Object.DestroyImmediate(root);
                    yield return null;
                }
            }
            finally
            {
                Time.captureDeltaTime = step;
                Time.timeScale = scale;
                RenderTexture.active = previous;
                Object.DestroyImmediate(world);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(shot);
            }
        }
    }
}
