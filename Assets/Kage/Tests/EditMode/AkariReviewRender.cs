using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    [Explicit("Writes Akari portrait, motion strips and web comparison to KAGE_REVIEW_DIR")]
    public class AkariReviewRender
    {
        /// <summary>Holds the guard button down (the scripted input's fallback once its queue runs out).</summary>
        sealed class HoldGuard : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new() { guard = true };
        }

        [Test]
        public void RenderTheMemoryBlade()
        {
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR") ??
                Path.Combine(Application.dataPath,"../Temp/akari-review");
            Directory.CreateDirectory(dir);
            var root = new GameObject("Akari review");
            var previousMode = Physics2D.simulationMode;
            var previousRT = RenderTexture.active;
            var previousClock = GameFeel.ManualClock;
            var images = new List<Texture2D>();
            try
            {
                var fight = new FightBuilder(root.transform,4242,manualClock:true);
                fight.AddGround();
                var input = new ScriptedInput();
                var akari = fight.Spawn(CharacterCatalog.Get(Akari.Id),1,input);
                var kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id),0,new ScriptedInput());
                // Moving the opponent across the camera to trigger facing also brought
                // the tip of Kage's sword into the right edge. Isolate the subject at capture.
                const int subjectLayer = 30;
                foreach (var renderer in akari.rig.Renderers) renderer.gameObject.layer = subjectLayer;
                var context = fight.Build(); context.Begin();
                akari.ResetForRound(4,-1); akari.BeginFight();
                kage.ResetForRound(-7,1); kage.BeginFight();
                var cameraObject = new GameObject("Review camera");
                cameraObject.transform.SetParent(root.transform,false);
                var camera = cameraObject.AddComponent<Camera>();
                camera.cullingMask = 1 << subjectLayer;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(70,104,70,255);

                void Step(int frames) { for (int i=0; i<frames; i++) fight.Loop.StepHeadless(); }
                Texture2D Capture(int w,int h,Vector2 centre,float halfHeight)
                {
                    var rt = RenderTexture.GetTemporary(w,h,24);
                    try
                    {
                        camera.targetTexture = rt;
                        camera.aspect = w/(float)h;
                        camera.orthographicSize = halfHeight;
                        camera.transform.position = new Vector3(centre.x,centre.y,-10);
                        camera.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(w,h,TextureFormat.RGB24,false);
                        images.Add(tex);
                        tex.ReadPixels(new Rect(0,0,w,h),0,0);
                        tex.Apply();
                        return tex;
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        RenderTexture.active = previousRT;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
                void Save(string name,Texture2D tex) => File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                // the hidden gameplay skeleton (bone pivot to bone pivot) drawn over a capture, to read a painting against its bodies:
                // the trunk yellow, the near arm cyan, the far arm blue, the near leg white, the far leg orange, a ring at the head
                void Bones(Texture2D tex,Vector2 centre,float halfHeight)
                {
                    float scale = tex.height*.5f/halfHeight;
                    Vector2 Px(Vector3 world) => new Vector2(tex.width*.5f,tex.height*.5f) + ((Vector2)world-centre)*scale;
                    void Dot(Vector2 p,Color c,int r)
                    {
                        for (int dy=-r; dy<=r; dy++) for (int dx=-r; dx<=r; dx++)
                        {
                            int x = Mathf.RoundToInt(p.x)+dx, y = Mathf.RoundToInt(p.y)+dy;
                            if (x>=0 && y>=0 && x<tex.width && y<tex.height) tex.SetPixel(x,y,c);
                        }
                    }
                    Color Of(B b) => b switch
                    {
                        B.ArmNU or B.ArmNL or B.HandN => Color.cyan,
                        B.ArmFU or B.ArmFL or B.HandF => new Color(.2f,.4f,1f),
                        B.LegNU or B.LegNL or B.FootN => Color.white,
                        B.LegFU or B.LegFL or B.FootF => new Color(1f,.55f,0f),
                        _ => Color.yellow,
                    };
                    for (int i=1; i<(int)B.COUNT; i++)
                    {
                        var bone = (B)i;
                        var parent = akari.rig.def.parent[i];
                        if (parent==B.Root || bone is B.CoatN or B.CoatF or B.Sword) continue;
                        Vector2 a = Px(akari.rig.Bone(parent).position), b = Px(akari.rig.Bone(bone).position);
                        int n = Mathf.CeilToInt((b-a).magnitude)+1;
                        for (int s=0; s<=n; s++) Dot(Vector2.Lerp(a,b,s/(float)n),Of(bone),1);
                        Dot(b,Color.red,2);
                    }
                    Vector2 h = Px(akari.rig.Bone(B.Head).position);
                    for (int s=0; s<64; s++) Dot(h+12f*new Vector2(Mathf.Cos(s*.0982f),Mathf.Sin(s*.0982f)),Color.yellow,0);
                    string Turn(B b)
                    {
                        Vector3 up = akari.rig.transform.InverseTransformVector(akari.rig.Bone(b).TransformVector(Vector3.up));
                        Vector3 at = akari.rig.transform.InverseTransformPoint(akari.rig.Bone(b).position);
                        return $"{b} ({at.x:F2},{at.y:F2}) {Mathf.Atan2(-up.x,up.y)*Mathf.Rad2Deg:F0}";
                    }
                    Debug.Log($"[ko-bones] state {akari.state} " + string.Join(" | ",
                        new[]{B.Hips,B.Chest,B.Head,B.LegNU,B.LegNL,B.FootN,B.LegFU,B.LegFL,B.FootF}.Select(Turn)));
                }
                void Strip(string name,int[] offsets,Action<int> before = null,Func<float> centreX = null,bool bones = false)
                {
                    const int w=600,h=440;
                    var sheet = new Texture2D(w*offsets.Length,h,TextureFormat.RGB24,false); images.Add(sheet);
                    int col=0;
                    for (int frame=0; frame<=offsets[^1]; frame++)
                    {
                        before?.Invoke(frame);
                        if (frame==offsets[col])
                        {
                            // Fix the ground line across each strip, with headroom for a fan raised overhead.
                            float y = name == "jump" ? 1.95f : name == "dash" ? 1.65f : 1.46f;
                            float halfHeight = name == "jump" ? 2.25f : 1.85f;
                            var centre = new Vector2(centreX?.Invoke() ?? akari.Pos.x,y);
                            var tex = Capture(w,h,centre,halfHeight);
                            if (bones) Bones(tex,centre,halfHeight);
                            sheet.SetPixels32(col*w,0,w,h,tex.GetPixels32());
                            if (++col==offsets.Length) break;
                        }
                        Step(1);
                    }
                    sheet.Apply(); Save(name,sheet);
                }

                // standalone (no fighter: a portrait, a story actor): both fans in their fists from the first frame, before any tick,
                // then the shared stance (its one-hilt grip read as her own rest), then a pose of the gameplay hands of its own
                var lone = new GameObject("Akari standalone");
                lone.transform.SetParent(root.transform,false);
                lone.transform.position = new Vector3(40f,0f,0f);
                lone.transform.localScale = Vector3.one*Akari.BodyScale;
                var loneRig = lone.AddComponent<FighterRig>();
                loneRig.Build(CharacterCatalog.PartSet(Akari.Id).Build(CharacterCatalog.Get(Akari.Id)),0);
                loneRig.groundY = 0f;
                foreach (var renderer in loneRig.Renderers) renderer.gameObject.layer = subjectLayer;
                var loneSheet = new Texture2D(600*3,440,TextureFormat.RGB24,false); images.Add(loneSheet);
                void Lone(int col) => loneSheet.SetPixels32(col*600,0,600,440,Capture(600,440,new Vector2(40f,1.46f),1.85f).GetPixels32());
                Lone(0);
                loneRig.Apply(PoseLib.Stance());
                for (int i=0; i<30; i++) loneRig.Secondary(1f/60f,Vector2.zero);
                Lone(1);
                loneRig.Apply(PoseLib.JumpApex());
                for (int i=0; i<30; i++) loneRig.Secondary(1f/60f,Vector2.zero);
                Lone(2);
                loneSheet.Apply(); Save("standalone",loneSheet);
                Object.DestroyImmediate(lone);

                Step(35);
                Strip("idle",new[]{0,12,24,36,48,60});
                // her cloth in the weather: a steady breeze into her face (hair and coat stream back), then a gust from behind her
                akari.rig.wind = Wind.Blowing(new Vector2(-2.6f*akari.facing,.2f),1f,19);
                Strip("wind",new[]{0,12,24,30,34,40,52},frame=>{ if (frame==29) akari.rig.SwingGust(new Vector2(6f*akari.facing,0f)); });
                akari.rig.wind = Wind.Calm;
                Step(60);
                var face = akari.rig.Renderers;
                foreach (var r in face) if (r.name=="Head")
                    Save("portrait",Capture(1024,1024,(Vector2)r.bounds.center+new Vector2(-.06f,-.18f),.58f));
                // Match the original pixel scale and sole line so stance height can be compared directly.
                var original = new Texture2D(2,2); images.Add(original);
                string reference = Path.Combine(Application.dataPath,"../Tools/akari_art/original/game_reassembled.png");
                Assert.True(original.LoadImage(File.ReadAllBytes(reference)));
                Bounds bounds = default;
                bool first=true;
                foreach (var r in akari.rig.Renderers)
                    if (r.enabled) { if (first) { bounds=r.bounds; first=false; } else bounds.Encapsulate(r.bounds); }
                float metresPerPixel = SvgRigData.Load(AkariPartSet.Resource).fitK
                    * Mathf.Abs(akari.rig.transform.lossyScale.y) / KageModel.RefScale;
                float comparisonHalfHeight = original.height * .5f * metresPerPixel;
                // Sole of the back boot in the reassembled 1198 x 1313 reference.
                float centreY = akari.Pos.y + 1272f * metresPerPixel - comparisonHalfHeight;
                var posed = Capture(original.width, original.height, new Vector2(bounds.center.x, centreY), comparisonHalfHeight);
                var pair = new Texture2D(original.width*2,original.height,TextureFormat.RGB24,false); images.Add(pair);
                pair.SetPixels32(0,0,original.width,original.height,original.GetPixels32());
                pair.SetPixels32(original.width,0,original.width,original.height,posed.GetPixels32());
                pair.Apply(); Save("web-and-unity",pair);

                input.Add(60,fwd:1);
                Step(32); Assert.AreEqual(FState.Run,akari.state);
                Strip("run",new[]{0,4,8,12,18,26});
                Step(35);
                input.Add(12,dy:1);
                bool rose=false, apex=false, landed=false;
                Strip("jump",new[]{0,5,11,17,23,30,37,44},frame=>{
                    rose |= akari.state==FState.Air && akari.rb.linearVelocity.y>1;
                    apex |= rose && akari.state==FState.Air && akari.rb.linearVelocity.y<=1;
                    landed |= apex && akari.Grounded;
                });
                Assert.True(rose && apex && landed,"jump passed rise, apex and landing");
                Step(18); input.Add(1,buttons:"S");
                Step(1); Assert.True(akari.IsAttacking);
                int hit = akari.move.hits[0].from;
                Strip("attack",new[]{0,Math.Max(1,hit-3),hit,hit+2,hit+6,hit+14});
                Step(50);
                // the four-cut fan string, each fan snapping open on its own cut (a far-fan cut across her chest brings the far fist
                // in front of her body)
                input.Add(1,buttons:"S").Add(8).Add(1,buttons:"S").Add(8).Add(1,buttons:"S").Add(10).Add(1,buttons:"S");
                Step(1); Assert.True(akari.IsAttacking);
                Strip("string1",new[]{0,3,5,8,11,14,17,20});
                Strip("string2",new[]{3,6,9,12,15,18,24,34});
                Step(40);
                // the Petal Waltz: horizontal cut, backhand, rising scoop, twin descending cut
                // started directly: her ability slots follow her phase's kit, which moves the waltz between slots
                AkariAbilities.Register();
                akari.StartMove(AkariAbilities.PetalWaltzMove);
                Step(1); Assert.AreEqual(AkariAbilities.PetalWaltzId,akari.move?.id);
                Strip("waltz1",new[]{0,8,13,17,21,25,29});
                Strip("waltz2",new[]{4,8,12,16,20,24,30,40});
                Step(30);
                // the guard: both fans crossed open as a shield
                input.fallback = new HoldGuard();
                Strip("guard",new[]{0,3,6,10,16,26});
                input.fallback = null;
                Step(30);
                input.Add(1,fwd:1,dash:true); Step(1); Assert.AreEqual(FState.Dash,akari.state);
                Strip("dash",new[]{0,3,6,10,14,21});
                Step(18);
                float initial = akari.facing;
                Strip("turn",new[]{0,2,4,7,13,24},frame=>{
                    if (frame==2) kage.ResetForRound(akari.Pos.x-3f*initial,initial);
                });
                Assert.AreEqual(-initial,akari.facing);
                Step(30);
                // knocked out: the painting follows the fallen bodies down and lies on the floor, never through it
                akari.health = 1f;
                var blow = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(1.4f,.8f) };
                akari.ReceiveHit(new HitInfo { attacker = kage, w = blow, dmg = blow.dmg,
                    kb = new Vector2(blow.kb.x*Mathf.Sign(akari.Pos.x-kage.Pos.x),blow.kb.y), contact = akari.Pos+Vector2.up, moveId = "review", window = -1 });
                Assert.AreEqual(FState.KO,akari.state);
                Strip("ko",new[]{4,18,40,70,100,140,200},centreX: () => akari.rig.Bone(B.Hips).position.x);
                // the same fall again with the ragdoll's bodies drawn over the painting
                akari.ResetForRound(akari.Pos.x,akari.facing); akari.BeginFight();
                Step(30);
                akari.health = 1f;
                akari.ReceiveHit(new HitInfo { attacker = kage, w = blow, dmg = blow.dmg,
                    kb = new Vector2(blow.kb.x*Mathf.Sign(akari.Pos.x-kage.Pos.x),blow.kb.y), contact = akari.Pos+Vector2.up, moveId = "review", window = -1 });
                Assert.AreEqual(FState.KO,akari.state);
                Strip("ko-bones",new[]{4,18,40,70,100,140,200},centreX: () => akari.rig.Bone(B.Hips).position.x,bones: true);
            }
            finally
            {
                RenderTexture.active = previousRT;
                foreach (var image in images) Object.DestroyImmediate(image);
                Object.DestroyImmediate(root);
                Physics2D.simulationMode = previousMode;
                GameFeel.ManualClock = previousClock;
            }
        }
    }
}
