// Run in Prototype Play Mode with unity command script eval --file. Steps the arena
// directly at a fixed rate, so every distance is tested in about a second.
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena) throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
var type = typeof(CombatArena);
object Get(string n) => type.GetField(n, Any).GetValue(arena);
void Set(string n, object v) => type.GetField(n, Any).SetValue(arena, v);
var tick = type.GetMethod("Tick", Any);
var begin = type.GetMethod("Begin", Any);
var pose = type.GetMethod("Pose", Any);
float post = ((Vector3)Get("rest")).x;
float X() => (float)Get("x");
void Step(float dt, int axis = 0) => tick.Invoke(arena, new object[] { dt, axis });
void Idle(float x)
{
    Set("queued", null);
    for (int i = 0; i < 90; i++) Step(1 / 60f);
    Set("x", x);
    Set("side", x <= post ? -1f : 1f);
    Set("facing", x <= post ? 1 : -1);
    Physics2D.SyncTransforms();
    pose.Invoke(arena, null);
}
var log = new StringBuilder();
bool all = true;
void Check(bool ok, string label) { all &= ok; log.AppendLine((ok ? "PASS " : "FAIL ") + label); }

string[] ground = { "Horizontal", "Shield", "SwordFight", "Thrust", "Boxing", "Martelo", "Chapa" };
foreach (string move in ground)
{
    // Open space: travel happens on the strike frame, settles fast and matches at 30 and 144 fps.
    float[] travel = new float[2];
    float early = 0, windup = 0;
    for (int r = 0; r < 2; r++)
    {
        float rate = r == 0 ? 30 : 144;
        Idle(-4.8f);
        begin.Invoke(arena, new object[] { move });
        float strikeTime = -1, clock = 0;
        while (arena.Move != null)
        {
            Step(1 / rate);
            clock += 1 / rate;
            if (strikeTime < 0 && arena.Frame >= 4) { strikeTime = clock; }
            if (arena.Move != null && arena.Frame < 4) windup = Mathf.Max(windup, X() + 4.8f);
            if (strikeTime >= 0 && clock <= strikeTime + .1f) early = X() + 4.8f;
        }
        travel[r] = X() + 4.8f;
    }
    Check(windup == 0 && travel[0] > .4f && early > travel[1] * .6f && Mathf.Abs(travel[0] - travel[1]) < .03f,
        $"{move} lunges {travel[1]:F2} units, {early / travel[1]:P0} within 100 ms, windup {windup:F2}");

    // Sweep the start distance. A visible overlap must always count, and a hit needs reach.
    float farthest = 0, limb = 0;
    var clip = ((System.Collections.Generic.Dictionary<string, CombatClip>)Get("clips"))[move];
    for (int f = clip.activeStartFrame; f <= clip.activeEndFrame; f++)
        limb = Mathf.Max(limb, (clip.frames[f].contact[0] - .5f) * 5.12f + travel[1] + .22f + arena.dummy.size.x / 2);
    int misses = 0, multiple = 0, phantom = 0, tested = 0;
    foreach (int from in new[] { -1, 1 })
    for (float gap = 1.1f; gap < 5.6f; gap += .1f)
    {
        float x = post + from * gap;
        if (Mathf.Abs(x) > 4.9f) continue;
        Idle(x);
        int before = arena.Hits;
        bool seen = false;
        begin.Invoke(arena, new object[] { move });
        while (arena.Move != null)
        {
            Step(1 / 60f);
            if (arena.Move == null) break;
            if (arena.Frame >= 4 && arena.effects.Touches(arena.dummy, Vector2.zero, false, out _)) seen = true;
        }
        int hits = arena.Hits - before;
        tested++;
        if (seen && hits == 0) misses++;
        if (hits > 1) multiple++;
        if (hits > 0) farthest = Mathf.Max(farthest, gap);
        if (hits > 0 && !seen && gap > limb) phantom++;
    }
    Check(misses == 0 && multiple == 0 && phantom == 0 && farthest > 1.5f,
        $"{move} hits from up to {farthest:F1} units, {misses} visible misses and {phantom} unseen hits in {tested} starts");
}

// Body separation: walk into the post from both sides, then try to stand in it.
foreach (int from in new[] { -1, 1 })
{
    Idle(post + from * 2.5f);
    float closest = 9;
    for (int i = 0; i < 180; i++) { Step(1 / 60f, -from); closest = Mathf.Min(closest, (X() - post) * from); }
    for (int i = 0; i < 40; i++) Step(1 / 60f);
    float settled = (X() - post) * from;
    Check(closest > .8f && settled > 1.05f, $"Walking in from {(from < 0 ? "left" : "right")} stops at {closest:F2}, settles at {settled:F2}");
}
Idle(post);
float jump = 0, last = X();
for (int i = 0; i < 60; i++) { Step(1 / 60f); jump = Mathf.Max(jump, Mathf.Abs(X() - last)); last = X(); }
Check(Mathf.Abs(X() - post) > 1.05f && jump < .4f, $"Overlap eases apart, largest step {jump:F2}");

// Rolls pass through from contact and never strand Kage inside.
foreach (int from in new[] { -1, 1 })
{
    Idle(post + from * 1.1f);
    int before = arena.Hits;
    Set("queued", "Roll");
    Step(1 / 60f, -from);
    while (arena.Move != null) Step(1 / 60f, -from);
    Check((X() - post) * -from > 1 && arena.Hits == before, $"Roll from {(from < 0 ? "left" : "right")} exits {(X() - post) * -from:F2} beyond");
}
int stuck = 0;
for (float gap = 1.1f; gap < 4.2f; gap += .1f)
{
    Idle(post - gap);
    Set("queued", "Roll");
    Step(1 / 60f, 1);
    while (arena.Move != null) Step(1 / 60f, 1);
    for (int i = 0; i < 20; i++) Step(1 / 60f);
    if (Mathf.Abs(X() - post) < 1.05f) stuck++;
}
Check(stuck == 0, $"{stuck} of 31 roll distances end inside the post");
// A slow machine may cross the whole strike in one frame.
foreach (string move in ground)
{
    Idle(post - 1.56f);
    int before = arena.Hits;
    begin.Invoke(arena, new object[] { move });
    for (int i = 0; i < 12; i++) Step(.25f);
    Check(arena.Hits == before + 1, $"{move} lands once at 4 fps");
}
Idle(-.78f);
File.WriteAllText("Temp/kage-range-checks.txt", log + (all ? "ALL PASS\n" : "FAILURES\n"));
return log.ToString();
