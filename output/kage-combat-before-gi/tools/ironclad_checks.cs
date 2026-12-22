// Run in Prototype Play Mode with unity command script eval --file. Swaps Order Ironclad in and steps the
// arena directly at fixed rates, so no keyboard and no real time is involved. Swaps the dummy back at the end.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Kage;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena || arena.Fighting) throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
var type = typeof(CombatArena);
var brain = typeof(HeavyFoe);
object Get(string n) => type.GetField(n, Any).GetValue(arena);
void Set(string n, object v) => type.GetField(n, Any).SetValue(arena, v);
void Foe(string n, object v) => brain.GetField(n, Any).SetValue(arena.foe, v);
object FoeGet(string n) => brain.GetField(n, Any).GetValue(arena.foe);
var tick = type.GetMethod("Tick", Any);
var foe = arena.foe;
var clips = foe.view.Clips;
void Step(float dt = 1 / 60f, int axis = 0) => tick.Invoke(arena, new object[] { dt, axis });
float X() => (float)Get("x");
bool Until(Func<bool> done, float dt = 1 / 60f, int frames = 900)
{
    for (int i = 0; i < frames && !done(); i++) Step(dt);
    return done();
}
var log = new StringBuilder();
bool all = true;
void Check(bool ok, string label) { all &= ok; log.AppendLine((ok ? "PASS " : "FAIL ") + label); }
var table = foe.attacks;
var random = UnityEngine.Random.state;
UnityEngine.Random.InitState(7);
arena.enabled = false;
float block = foe.blockChance;
try
{
    string[] ids = "Idle Walk Run Block HitRecoil Death ironclad.sunder cleaver.slam cleaver.charge cleaver.kick".Split(' ');
    Check(ids.All(clips.ContainsKey) && clips.Values.All(c => c.travel.Length == c.drawings.Length && c.fps is >= 12 and <= 15),
        $"{clips.Count} clips, with travel");
    Check("Idle Walk Run Death".Split(' ').All(i => clips[i].drawings.Length > clips[i].frameCount) && table.All(a => clips[a.clip].drawings.Length == clips[a.clip].frameCount),
        "Steps and falls have in-betweens, attacks are stepped");

    // Both fighters stand apart, and the foe does only what a case asks.
    void Place(float kage, float at, bool passive = true)
    {
        type.GetMethod("Warp", Any).Invoke(arena, new object[] { kage });
        foe.Meet(CombatArena.Size);
        foe.Place(at, kage);
        Set("wake", 0f);
        foe.attacks = passive ? new HeavyFoe.Attack[0] : table;
        foe.blockChance = 0;
        Set("blows", 0);
    }
    void Order(string clip)
    {
        Foe("attack", table.First(a => a.clip == clip));
        brain.GetMethod("Play", Any).Invoke(foe, new object[] { clip });
    }
    type.GetMethod("Swap", Any).Invoke(arena, null);
    Check(arena.Fighting && foe.gameObject.activeSelf && !arena.dummy.gameObject.activeSelf, "The swap brings him in and the dummy out");

    // Stalking: he closes in, then holds his distance.
    foreach (float dt in new[] { 1 / 30f, 1 / 144f })
    {
        Place(-2, 3.4f);
        float from = foe.X;
        for (float t = 0; t < .7f; t += dt) Step(dt);
        bool walked = foe.State == "Walk";
        float speed = (from - foe.X) / .7f;
        Until(() => foe.State == "Idle", dt);
        float gap = foe.X - X();
        Check(walked && speed is > 1.6f and < 3.2f && gap > foe.Spacing - .02f && gap < foe.Spacing + .4f, $"Stalks at {speed:F1} units/s and stops {gap:F2} away at dt {dt:F3}");
    }
    // A planted boot stays put: the drawing's lowest edge follows the source stride exactly.
    Check(Mathf.Abs(clips["Walk"].stride - 2.82f) < .05f, $"One walk cycle carries him {clips["Walk"].stride:F2} units");

    foreach (var a in table)
    {
        var clip = clips[a.clip];
        float windup = clip.strikes[0] / (float)clip.fps;
        Check(windup >= .6f, $"{a.clip} telegraphs for {windup:F2} s");
        foreach (float dt in new[] { 1 / 60f, .1f })
        {
            Place(-.6f, 1.3f);
            Order(a.clip);
            float at = -1, clock = 0;
            for (; clock < 2 && foe.State == a.clip; clock += dt)
            {
                Step(dt);
                if (at < 0 && arena.Move == "Hit") at = clock;
            }
            Check(at >= windup - 2 * dt && (int)Get("blows") == 1, $"{a.clip} hits once, {at:F2} s in, at dt {dt:F2} ({Get("blows")} blows)");
        }
        Place(-2.6f, 1.6f);
        Order(a.clip);
        Until(() => foe.State != a.clip);
        Check((int)Get("blows") == 0, $"{a.clip} misses from {foe.X - X():F1} away");
        // Held guard, then a late press.
        Place(-.6f, 1.2f);
        Order(a.clip);
        Set("guardHeld", true);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => (bool)FoeGet("landed") || foe.State != a.clip);
        Check(arena.Move == "Guard" && foe.State == a.clip, $"{a.clip} is guarded ({arena.Move})");
        Place(-.6f, 1.2f);
        Order(a.clip);
        Until(() => foe.Frame == clip.strikes[0] - 1 && (float)FoeGet("elapsed") > .5f / clip.fps);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => arena.Move == "Parry" || foe.State != a.clip);
        Check(arena.Move == "Parry" && foe.State == "HitRecoil", $"{a.clip} is parried and he reels ({arena.Move}, {foe.State})");
    }

    // Kage's blows.
    var painted = new MaterialPropertyBlock();
    float White() { foe.view.body.GetPropertyBlock(painted); return painted.GetFloat("_Flash"); }
    void Cut(string id = "LightCut1")
    {
        type.GetMethod("Begin", Any).Invoke(arena, new object[] { id, 0 });
        int before = arena.Hits, was = foe.Health;
        Until(() => arena.Hits > before || foe.Health < was || arena.Move != id);
    }
    Place(-.6f, 1.2f);
    int hits = arena.Hits;
    Cut();
    Check(arena.Hits == hits + 1 && White() == 1 && foe.State == "HitRecoil" && foe.Health == foe.health - 1, $"A cut flashes him white and staggers him ({foe.State}, {foe.Health})");
    float dug = foe.X;
    Until(() => foe.State != "HitRecoil");
    Check(foe.X > dug + .1f, $"The recoil slides him {foe.X - dug:F2} back");
    Place(-.6f, 1.2f);
    Order("ironclad.sunder");
    Until(() => foe.Frame == clips["ironclad.sunder"].strikes[0] - 2);
    foe.Take(1, X());
    Check(foe.State == "ironclad.sunder" && White() == 1, "A committed swing flashes but goes through");
    Place(-.6f, 1.2f);
    brain.GetMethod("Block", Any).Invoke(foe, null);
    Until(() => foe.Frame > 3);
    hits = arena.Hits;
    Cut();
    Check(arena.Hits == hits && foe.Health == foe.health && foe.State == "Block", $"His block stops a cut ({foe.State})");
    Place(-.6f, 1.2f);
    int landed = 0;
    while (landed < 8 && foe.Take(1, X())) landed++;
    Check(landed == 3 && foe.State == "Block", $"He blocks after {landed} staggers in a row");

    Place(-.6f, 1.2f);
    Foe("left", 1);
    Cut();
    Check(foe.Dead, "The last blow drops him");
    bool lies = Until(() => foe.Frame == clips["Death"].frameCount - 1);
    int over = arena.Hits;
    Cut();
    Check(lies && foe.Dead && arena.Hits == over && foe.Health <= 0, "He lies still and takes no more hits");
    Check(Until(() => !foe.Dead) && foe.Health == foe.health, "He stands up again at full health");

    // Nobody overlaps: standing, walking into each other, through a whole swing with Kage at the wall, and on his return.
    float wall = (float)type.GetProperty("Limit", Any).GetValue(arena);
    foreach (var a in table)
    {
        Place(-wall, -wall + foe.Spacing + .1f);
        Order(a.clip);
        float closest = 9;
        Until(() => { closest = Mathf.Min(closest, Mathf.Abs(foe.X - X())); return foe.State != a.clip; });
        Check(closest >= foe.Core - .02f, $"{a.clip} against the wall never comes closer than {closest:F2} (core {foe.Core:F2})");
    }
    Place(-1, 1.6f);
    float nearest = 9;
    for (int i = 0; i < 180; i++) { Step(1 / 60f, 1); nearest = Mathf.Min(nearest, foe.X - X()); }
    Check(nearest >= foe.Core - .02f, $"Kage walking into him stops {nearest:F2} away");
    foreach (float at in new[] { -wall, 0, wall })
    {
        Place(at, 0);
        Foe("left", 1);
        foe.Take(1, X());
        Until(() => foe.Dead);
        type.GetField("x", Any).SetValue(arena, foe.X);
        Until(() => !foe.Dead);
        Check(Mathf.Abs(foe.X - X()) > foe.Spacing + .3f, $"He returns {Mathf.Abs(foe.X - X()):F2} away from Kage standing on him");
    }

    // Mercy: nothing lands on a downed Kage, and the foe backs off until he has his guard again.
    Place(-.4f, 1.4f, false);
    foe.blockChance = 0;
    type.GetMethod("Begin", Any).Invoke(arena, new object[] { "Death", 0 });
    int swings = 0;
    string doing = null;
    float farthest = 0;
    bool stood = false;
    for (int i = 0; i < 400; i++)
    {
        Step();
        if (foe.State != doing) { doing = foe.State; if (foe.Attacking) swings++; }
        farthest = Mathf.Max(farthest, foe.X - X());
        if (arena.Move == null && (float)Get("wake") <= 0) { stood = true; break; }
    }
    Check(stood && swings == 0 && (int)Get("blows") == 0 && farthest > foe.Spacing + 1, $"He gives a downed Kage {farthest:F2} units and starts {swings} swings");
    Place(-.4f, 1.4f);
    Order("ironclad.sunder");
    Until(() => foe.Frame == clips["ironclad.sunder"].strikes[0] - 1);
    type.GetMethod("Begin", Any).Invoke(arena, new object[] { "Death", 0 });
    Until(() => foe.State != "ironclad.sunder");
    Check(arena.Move == "Death" && (int)Get("blows") == 0, "A swing already on its way passes over him");

    // The brain on its own, against a Kage who only stands there.
    Place(-1.5f, 3.4f, false);
    foe.blockChance = 1;
    var seen = new Dictionary<string, int>();
    string last = null;
    float sum = 0, tapped = -9;
    for (float t = 0; t < 60; t += 1 / 60f)
    {
        Step();
        if (foe.State != last) { last = foe.State; seen[last] = seen.GetValueOrDefault(last) + 1; }
        sum += Mathf.Abs(foe.X) > 5.01f ? 1 : 0;
        // A cut every couple of seconds, thrown when he stands free to answer it.
        if (t - tapped > 2 && arena.Move == null && (foe.State is "Idle" or "Walk") && foe.X - X() < 2.5f && (tapped = t) >= 0) type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.J, 0 });
    }
    Check(table.All(a => seen.GetValueOrDefault(a.clip) > 0) && seen.GetValueOrDefault("Block") > 0 && seen.GetValueOrDefault("Walk") > 0 && sum == 0,
        "One minute of AI: " + string.Join(", ", seen.Select(s => $"{s.Key} {s.Value}")));

    // Sprite only: nothing but his own two renderers.
    Check(foe.GetComponentsInChildren<Renderer>(true).Length == 1 && foe.GetComponentsInChildren<ParticleSystem>(true).Length == 0, "No effects on him");
}
catch (Exception e) { Check(false, e.ToString()); }
finally
{
    foe.attacks = table;
    foe.blockChance = block;
    UnityEngine.Random.state = random;
    if (arena.Fighting) type.GetMethod("Swap", Any).Invoke(arena, null);
    type.GetMethod("Warp", Any).Invoke(arena, new object[] { -.83f });
    arena.enabled = true;
}
log.AppendLine(all ? "ALL PASS" : "FAILURES");
File.WriteAllText("Temp/kage-ironclad-checks.txt", log.ToString());
return log.ToString();
